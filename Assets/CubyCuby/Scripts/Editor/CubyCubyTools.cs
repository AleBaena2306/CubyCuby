using CubyCuby.Core;
using UnityEditor;
using UnityEngine;
using Progress = CubyCuby.Core.Progress;

namespace CubyCuby.EditorTools
{
    // CUBYCUBY > Partida: atajos para probar.
    public static class CubyCubyTools
    {
        private const string FullKey = "cubycuby.test.full", FullMenu = "CUBYCUBY/Partida/Probar versión completa";

        [MenuItem(FullMenu, priority = 30)]
        private static void Full()
        {
            PlayerPrefs.SetInt(FullKey, 1 - PlayerPrefs.GetInt(FullKey, 0));
            PlayerPrefs.Save();
            Debug.Log("[CubyCuby] " + (CubyCubyGame.IsFull ? "Versión completa" : "Demo") + ". Entra la próxima vez que pulse Play.");
        }

        [MenuItem(FullMenu, true)]
        private static bool FullCheck() { Menu.SetChecked(FullMenu, PlayerPrefs.GetInt(FullKey, 0) == 1); return !Application.isPlaying; }

        [MenuItem("CUBYCUBY/Partida/Borrar partida", priority = 31)]
        private static void Clear() { SaveFile.Clear(); Debug.Log("[CubyCuby] Partida borrada."); }

        [MenuItem("CUBYCUBY/Partida/Borrar partida", true)]
        private static bool ClearCheck() => !Application.isPlaying;

        [MenuItem("CUBYCUBY/Partida/Olvidar la compra", priority = 32)]
        private static void Forget() { Checkout.Forget(); Debug.Log("[CubyCuby] Compra y clave olvidadas: el juego vuelve a ser la demo."); }

        [MenuItem("CUBYCUBY/Partida/Olvidar la compra", true)]
        private static bool ForgetCheck() => !Application.isPlaying;

        [MenuItem("CUBYCUBY/Partida/Aire × 10 (con el juego en marcha)", priority = 50)]
        private static void Air() { Progress save = Running().Rules.Save; save.Air = save.Air * 10 + 1000; }

        [MenuItem("CUBYCUBY/Partida/Dejar el tono casi terminado", priority = 51)]
        private static void AlmostTone() { CubyCubyGame game = Running(); Almost(game.Rules.Faces[game.Rules.Save.Face].Next()); game.Redraw(); }

        [MenuItem("CUBYCUBY/Partida/Dejar el color casi terminado", priority = 52)]
        private static void AlmostFace()
        {
            CubyCubyGame game = Running();
            foreach (Tone tone in game.Rules.Faces[game.Rules.Save.Face].Tones) if (!tone.Done) Almost(tone);
            game.Redraw();
        }

        [MenuItem("CUBYCUBY/Partida/Aire × 10 (con el juego en marcha)", true)]
        [MenuItem("CUBYCUBY/Partida/Dejar el tono casi terminado", true)]
        [MenuItem("CUBYCUBY/Partida/Dejar el color casi terminado", true)]
        private static bool RunningCheck() => Application.isPlaying;

        private static CubyCubyGame Running() => Object.FindFirstObjectByType<CubyCubyGame>();

        /// Hunde todo el tono menos lo justo para que falte una pulsacion.
        private static void Almost(Tone tone)
        {
            if (tone == null) return;
            Face face = tone.Face;
            int keep = Mathf.Max(2, Mathf.CeilToInt(tone.Total * 0.06f));
            for (int y = tone.Y; y < tone.Y + tone.Height; y++)
                for (int x = tone.X; x < tone.X + tone.Width; x++)
                {
                    int cell = y * face.Side + x;
                    if (face.Health[cell] <= 0f || tone.Left <= keep) continue;
                    face.Health[cell] = 0f;
                    tone.Left--;
                    face.Left--;
                }
        }
    }
}
