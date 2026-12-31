using System;
using System.Collections.Generic;
using System.IO;
using CubyCuby.Core;
using UnityEditor;
using UnityEngine;
using Progress = CubyCuby.Core.Progress;

namespace CubyCuby.EditorTools
{
    // El Excel de cifras: Balanceo/CubyCuby balanceo.xlsx, en la raiz del proyecto.
    // Al pulsar Play (o al compilar), si el Excel ha cambiado, se pasa a Resources/Balance/balance.txt. Tambien a mano:
    //   CUBYCUBY > Balanceo > Cargar el Excel · Abrir el Excel
    [InitializeOnLoad]
    public static class CubyCubyBalance
    {
        private const string Target = "Assets/CubyCuby/Resources/Balance/balance.txt", Shapes = "Assets/CubyCuby/Resources/Balance/shapes.txt";
        private static string Source => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Balanceo", "CubyCuby balanceo.xlsx"));

        static CubyCubyBalance()
        {
            EditorApplication.playModeStateChanged += change =>
            {
                if (change != PlayModeStateChange.ExitingEditMode || !Load(false)) return;
                Debug.Log("[CubyCuby] El Excel ha cambiado: cifras nuevas cargadas.");
            };
        }

        [MenuItem("CUBYCUBY/Balanceo/Cargar el Excel", priority = 10)]
        private static void LoadNow()
        {
            if (Load(true)) EditorUtility.DisplayDialog("CUBYCUBY · Balanceo", "Cifras cargadas. Pulse Play para probarlas.", "Vale");
        }

        [MenuItem("CUBYCUBY/Balanceo/Abrir el Excel", priority = 11)]
        private static void Open() => EditorUtility.OpenWithDefaultApp(Source);

        /// Devuelve true si ha entrado una hoja nueva. Si el Excel tiene un error, se queda la anterior.
        public static bool Load(bool always)
        {
            if (!File.Exists(Source)) { if (always) Debug.LogError("[CubyCuby] No está el Excel: " + Source); return false; }
            string old = File.Exists(Target) ? File.ReadAllText(Target) : "";
            try
            {
                string text = Workbook.ToSheet(Source);
                if (!always && text == old) return false;
                Check(text);
                File.WriteAllText(Target, text);
                AssetDatabase.ImportAsset(Target, ImportAssetOptions.ForceSynchronousImport);
                return true;
            }
            catch (Exception error) when (error is IOException || error is InvalidDataException || error is System.Xml.XmlException || error is FormatException || error is KeyNotFoundException || error is UnauthorizedAccessException || error is InvalidOperationException)
            {
                Debug.LogError("[CubyCuby] El Excel no se ha cargado y se usan las cifras anteriores. " + error.Message);
                return false;
            }
        }

        /// Monta una partida con la hoja nueva: si falta algo o un tono se solapa, salta aqui con su nombre.
        private static void Check(string text)
        {
            Sheet.Load(text);
            Shape.Load(File.ReadAllText(Shapes));
            var game = new Game(new Progress(), 1) { Full = true };
            foreach (string id in Sheet.Rows("Ajustes")) Sheet.Setting(id);
            foreach (string id in Sheet.Rows("Sellos")) foreach (string column in new[] { "Espera (s)", "Lado inicial", "Lado por nivel", "Niveles", "Precio", "Coste del primer nivel", "Encarece por nivel (multiplica)" }) Sheet.Number("Sellos", id, column);
            foreach (string id in Sheet.Rows("Especiales")) foreach (string column in new[] { "Superficie (respecto al mejor sello)", "Fuerza (multiplica)", "Aire (multiplica)", "Espera (multiplica)", "Carga de habilidad (multiplica)" }) Sheet.Number("Especiales", id, column);
            foreach (string id in Sheet.Rows("Habilidades")) foreach (string column in new[] { "Activa (1 = sí)", "Carga (pulsaciones)", "Potencia inicial", "Potencia por nivel (multiplica)", "Niveles", "Coste del primer nivel", "Encarece por nivel (multiplica)" }) Sheet.Number("Habilidades", id, column);
            foreach (string id in Sheet.Rows("Mejoras")) { foreach (string column in new[] { "Valor inicial", "Valor por nivel", "Niveles", "Coste del primer nivel", "Encarece por nivel (multiplica)" }) Sheet.Number("Mejoras", id, column); game.UpgradeOpen(id); }
        }
    }
}

namespace CubyCuby.EditorTools
{
    /// Las builds llevan siempre las cifras del Excel.
    public class CubyCubyBalanceInBuilds : UnityEditor.Build.IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report) => CubyCubyBalance.Load(false);
    }
}
