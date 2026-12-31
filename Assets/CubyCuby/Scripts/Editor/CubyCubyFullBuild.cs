using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace CubyCuby.EditorTools
{
    // Versiones de PAGO del juego (símbolo CUBYCUBY_COMPLETO): todo abierto y sin tienda dentro.
    //   CUBYCUBY > Build > Completo: Windows          → itch.io (descarga de pago) y Steam
    //   CUBYCUBY > Build > Completo: APK para itch.io → en CubyCubyGooglePlayBuild, porque comparte la firma
    // Salida: Builds/Completo/<windows|android>. Al terminar se ofrece subirlas a itch.io con butler en canales
    // OCULTOS: no se ven en la página hasta que se les pone precio y se les quita la marca de oculto.
    public static class CubyCubyFullBuild
    {
        private const string Title = "CUBYCUBY · Juego completo";
        private const string ItchTarget = "alebaena/cubycuby";

        public static string Root(string platform) =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Completo", platform));

        [MenuItem("CUBYCUBY/Build/Completo: Windows (itch.io y Steam)", priority = 60)]
        public static void Windows()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            {
                EditorUtility.DisplayDialog(Title, "Falta el módulo Windows Build Support. Unity Hub > Installs > 6000.2.6f2 > Add modules.", "Vale");
                return;
            }
            bool needsSwitch = EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64;
            if (!EditorUtility.DisplayDialog(Title,
                    "Se va a compilar el JUEGO COMPLETO para Windows, el que se vende. No lo publique gratis." +
                    (needsSwitch ? "\n\nAntes se cambia la plataforma a Windows y Unity reimporta los assets." : ""), "Compilar", "Cancelar")) return;
            if (needsSwitch && !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64)) return;

            string folder = Root("windows");
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Path.Combine(folder, "CubyCuby.exe"),
                target = BuildTarget.StandaloneWindows64,
                extraScriptingDefines = new[] { "CUBYCUBY_COMPLETO" }
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                EditorUtility.DisplayDialog(Title, "La build ha fallado. El detalle está en la consola.", "Vale");
                return;
            }
            foreach (string extra in Directory.GetDirectories(folder, "*DoNotShip*")) Directory.Delete(extra, true);
            foreach (string extra in Directory.GetDirectories(folder, "*DontShip*")) Directory.Delete(extra, true);
            Offer("windows", $"{report.summary.totalSize / (1024f * 1024f):0.0} MB");
        }

        internal static void Offer(string platform, string size)
        {
            string folder = Root(platform);
            Debug.Log($"[Completo] Lista ({size}): {folder}");
            if (EditorUtility.DisplayDialog(Title, $"Juego completo para {platform} listo ({size}).\n\n" +
                    "¿Subirlo ahora a itch.io? Si ya hay uno a la venta, lo sustituye. Si es el primero, se sube oculto hasta que le ponga precio.", "Subir a itch.io", "Solo abrir la carpeta"))
                Push(platform, folder);
            else EditorUtility.RevealInFinder(folder);
        }

        /// Si itch.io ya tiene una build en ese canal. Ante la duda dice que no: asi se sube oculta y nunca se regala el juego.
        private static bool Exists(string butler, string channel)
        {
            var info = new ProcessStartInfo(butler, "status " + channel) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            using var process = Process.Start(info);
            process.ErrorDataReceived += (_, line) => { };
            process.BeginErrorReadLine();
            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return process.ExitCode == 0 && output.Contains(channel.Substring(channel.IndexOf(':') + 1));
        }

        private static void Push(string platform, string folder)
        {
            string butler = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KovusPride", "butler", "butler.exe");
            if (!File.Exists(butler))
            {
                EditorUtility.DisplayDialog(Title, "No está butler en este PC. Se instala solo al subir MASSBOUND o Colorify a itch.io desde Unity. " +
                    "También puede subir la carpeta a mano, comprimida en un zip.", "Vale");
                EditorUtility.RevealInFinder(folder);
                return;
            }
            string channel = $"{ItchTarget}:{platform}-completo";
            try
            {
                // butler solo admite --hidden al crear el canal. Si ya existe, el archivo se sustituye y conserva su precio y su visibilidad.
                bool known = Exists(butler, channel);
                var info = new ProcessStartInfo(butler, $"push {(known ? "" : "--hidden ")}\"{folder}\" {channel} --userversion {PlayerSettings.bundleVersion}.{DateTime.Now:MMddHHmm}")
                { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
                EditorUtility.DisplayProgressBar(Title, "Subiendo a itch.io…", 0.5f);
                using var process = Process.Start(info);
                string errors = "";
                process.ErrorDataReceived += (_, line) => errors += line.Data + "\n";
                process.BeginErrorReadLine();
                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                Debug.Log("[Completo] butler:\n" + output + errors);
                EditorUtility.DisplayDialog(Title, process.ExitCode == 0
                    ? known ? "Sustituido. El archivo conserva su precio y sigue a la venta." : "Subido y oculto. En itch.io: póngale precio al archivo y después quítele la marca «Hide this file»."
                    : "butler no ha podido subirlo. El motivo está en la consola.", "Vale");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }
    }
}
