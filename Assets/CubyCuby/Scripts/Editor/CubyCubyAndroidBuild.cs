using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CubyCuby.EditorTools
{
    // CUBYCUBY > Build > Android: instalar en el móvil (USB)
    // Compila un APK de prueba y lo instala y abre en el Android conectado por USB (como «Build and Run»).
    // Sin marca «Development Build» en pantalla, para poder sacar capturas limpias.
    // CUBYCUBY > Build > Android: APK para publishers
    // El mismo APK, guardado aparte con la versión y la fecha en el nombre (Builds/Android/Publishers), listo para
    // subirlo a Drive y mandar el enlace. Firmado con la clave de depuración de Unity: se instala en cualquier Android
    // con «Instalar apps desconocidas»; para Google Play haría falta un keystore propio.
    // Requisitos: módulo Android Build Support instalado en Unity y el móvil con la depuración USB activada.
    public static class CubyCubyAndroidBuild
    {
        private static string OutputPath =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Android", "CubyCuby.apk"));

        private static string PublishersRoot =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Android", "Publishers"));

        private static string PublishersPath(string publisher) =>
            Path.Combine(PublishersRoot, publisher ?? "Generico",
                $"CubyCuby{(publisher != null ? "-" + publisher : "")}-v{PlayerSettings.bundleVersion}-{System.DateTime.Now:yyyy-MM-dd}.apk");

        [MenuItem("CUBYCUBY/Build/Android: APK para publishers", priority = 39)]
        public static void BuildForPublishers() => Build(run: false, forPublishers: true);

        [MenuItem("CUBYCUBY/Build/Android: instalar en el móvil (USB)", priority = 40)]
        public static void BuildAndRun() => Build(run: true);

        [MenuItem("CUBYCUBY/Build/Android: solo crear el APK", priority = 41)]
        public static void BuildApkOnly() => Build(run: false);

        private static bool CheckAndroidModule()
        {
            if (BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android)) return true;
            EditorUtility.DisplayDialog("CUBYCUBY · Android",
                "Falta el módulo Android Build Support en esta versión de Unity.\n\n" +
                "Unity Hub > Installs > 6000.2.6f2 > Add modules > Android Build Support (con OpenJDK y Android SDK & NDK).", "Vale");
            return false;
        }

        private static bool SwitchToAndroid()
        {
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android) return true;
            if (EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android)) return true;
            Debug.LogError("[AndroidBuild] No se pudo cambiar la plataforma a Android.");
            return false;
        }

        private static void Build(bool run, bool forPublishers = false, string define = null, string publisher = null)
        {
            string outputPath = forPublishers ? PublishersPath(publisher) : OutputPath;
            if (!CheckAndroidModule()) return;

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool ok = EditorUtility.DisplayDialog("CUBYCUBY · Android",
                    "Hay que cambiar la plataforma a Android. Unity reimportará los assets (puede tardar unos minutos).\n\n" +
                    "Al terminar se queda en Android; para la build web, CUBYCUBY > Build > Web vuelve a cambiarla.",
                    "Continuar", "Cancelar");
                if (!ok || !SwitchToAndroid()) return;
            }
            else if (run && !EditorUtility.DisplayDialog("CUBYCUBY · Android",
                         "Conecta el móvil por USB con la depuración USB activada (Ajustes > Opciones de desarrollador) " +
                         "y acepta el aviso «¿Permitir depuración USB?» en el móvil.\n\nLa primera compilación tarda varios minutos.",
                         "Compilar e instalar", "Cancelar"))
                return;

            if (EditorBuildSettings.scenes.All(sc => !sc.enabled))
            {
                EditorUtility.DisplayDialog("CUBYCUBY · Android", "No hay escenas en Build Settings. Ejecuta CUBYCUBY > Setup.", "Vale");
                return;
            }

            var (succeeded, size) = RunBuild(outputPath, define, run);
            if (succeeded)
            {
                if (forPublishers)
                {
                    EditorUtility.DisplayDialog("CUBYCUBY · Android",
                        $"APK listo ({size}):\n{Path.GetFileName(outputPath)}\n\n" +
                        "Se abre la carpeta. Súbelo a Google Drive, compártelo con «Cualquier persona con el enlace» " +
                        "y pega ese enlace en los correos a los publishers.\n\n" +
                        "Unity se queda en Android: CUBYCUBY > Build > Web la devuelve a Web cuando la necesites.", "Vale");
                    EditorUtility.RevealInFinder(outputPath);
                }
                else if (run)
                    EditorUtility.DisplayDialog("CUBYCUBY · Android",
                        $"Instalado y abierto en el móvil ({size}).\n\n" +
                        "Si no se abre: comprueba el cable, la depuración USB y el aviso de permiso en el móvil, " +
                        "o usa «Android: solo crear el APK» y pásalo al móvil a mano.", "Vale");
                else
                    EditorUtility.RevealInFinder(outputPath);
                return;
            }

            EditorUtility.DisplayDialog("CUBYCUBY · Android",
                "La build ha fallado. Causas habituales:\n" +
                "• No hay móvil conectado o no se aceptó la depuración USB (prueba «solo crear el APK»).\n" +
                "• Falta el SDK/NDK de Android (Unity Hub > Add modules).\n" +
                "• Keystore personalizado sin contraseña (Player Settings > Publishing Settings).\n\n" +
                "El detalle está en la consola.", "Vale");
        }

        // Compila sin diálogos (lo usan los botones sueltos y el maestro). Devuelve si salió bien y el tamaño.
        private static (bool succeeded, string size) RunBuild(string outputPath, string define, bool run)
        {
            // Ajustes de la build: IL2CPP + ARM64 (funciona en todos los Android actuales), APK (no AAB)
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.development = false;   // sin marca «Development Build» en las capturas

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = run ? BuildOptions.AutoRunPlayer : BuildOptions.None,
                extraScriptingDefines = define != null ? new[] { define } : new string[0],
            };
            if (options.scenes.Length == 0)
            {
                Debug.LogError("[AndroidBuild] No hay escenas en Build Settings.");
                return (false, null);
            }

            Debug.Log($"[AndroidBuild] Compilando {PlayerSettings.productName} {PlayerSettings.bundleVersion}" +
                      (define != null ? $" con {define}" : "") + $" en {outputPath}…");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                string size = $"{summary.totalSize / (1024f * 1024f):0.0} MB";
                Debug.Log($"[AndroidBuild] APK listo ({size}): {outputPath}");
                return (true, size);
            }
            Debug.LogError($"[AndroidBuild] La build ha fallado ({summary.result}, {summary.totalErrors} errores): {outputPath}");
            return (false, null);
        }
    }
}
