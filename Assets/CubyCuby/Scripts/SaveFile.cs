using System;
using System.IO;
using System.IO.Compression;
using CubyCuby.Core;
using UnityEngine;

namespace CubyCuby
{
    /// Partida guardada: el progreso en JSON y cada cara comprimida (un byte por pulsador).
    /// En movil y ordenador va a un archivo; en la web, a PlayerPrefs, que es lo que el navegador conserva.
    public static class SaveFile
    {
        [Serializable]
        private class Data { public Progress progress; public string[] faces; }

        private static string Place => Path.Combine(Application.persistentDataPath, "cubycuby.json");

        public static Progress Load(out byte[][] faces)
        {
            faces = null;
            string json = Read();
            if (string.IsNullOrEmpty(json)) return new Progress();
            try
            {
                var data = JsonUtility.FromJson<Data>(json);
                if (data == null || data.progress == null || data.progress.Version != Progress.Current) return new Progress();
                faces = Array.ConvertAll(data.faces ?? new string[0], Expand);
                return data.progress;
            }
            catch (Exception error) when (error is ArgumentException || error is FormatException || error is InvalidDataException)
            {
                Debug.LogError("[CubyCuby] Partida guardada ilegible, se empieza de cero: " + error.Message);
                faces = null;
                return new Progress();
            }
        }

        public static void Store(Game game)
        {
            string json = JsonUtility.ToJson(new Data { progress = game.Save, faces = game.Faces.ConvertAll(face => face.Left == face.Total && Untouched(face) ? "" : Squeeze(face.Pack())).ToArray() });
#if UNITY_WEBGL && !UNITY_EDITOR
            PlayerPrefs.SetString("cubycuby.save", json);
            PlayerPrefs.Save();
#else
            try
            {
                // Primero a un archivo aparte: si la app se cierra a mitad, la partida anterior sigue entera.
                File.WriteAllText(Place + ".new", json);
                if (File.Exists(Place)) File.Delete(Place);
                File.Move(Place + ".new", Place);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException) { Debug.LogWarning("[CubyCuby] No se ha podido guardar: " + error.Message); }
#endif
        }

        private static bool Untouched(Face face) { foreach (float health in face.Health) if (health < face.Hardness) return false; return true; }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey("cubycuby.save");
            if (File.Exists(Place)) File.Delete(Place);
            if (File.Exists(Place + ".new")) File.Delete(Place + ".new");
        }

        private static string Read()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return PlayerPrefs.GetString("cubycuby.save", "");
#else
            try { return File.Exists(Place) ? File.ReadAllText(Place) : File.Exists(Place + ".new") ? File.ReadAllText(Place + ".new") : ""; }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException) { return ""; }
#endif
        }

        private static string Squeeze(byte[] data)
        {
            using var memory = new MemoryStream();
            using (var deflate = new DeflateStream(memory, System.IO.Compression.CompressionLevel.Fastest, true)) deflate.Write(data, 0, data.Length);
            return Convert.ToBase64String(memory.ToArray());
        }

        private static byte[] Expand(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            using var memory = new MemoryStream(Convert.FromBase64String(text));
            using var deflate = new DeflateStream(memory, CompressionMode.Decompress);
            using var result = new MemoryStream();
            deflate.CopyTo(result);
            return result.ToArray();
        }
    }
}
