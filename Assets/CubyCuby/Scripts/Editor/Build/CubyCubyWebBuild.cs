using KovusPride.Publishing;
using KovusPride.Web.Editor;
using UnityEditor;

namespace CubyCuby.EditorTools
{
    // Builds web con el framework de Kovu's Pride: portfolio y portales.
    public static class CubyCubyWebBuild
    {
        private const string Name = "CubyCuby";
        private static readonly WebGame Game = new WebGame("cubycuby", Name);

        [MenuItem("CUBYCUBY/Build/Web (móvil + PC)", priority = 20)]
        private static void Web() => KovusPrideWebBuild.BuildAndPublish(Game);

        [MenuItem("CUBYCUBY/Build/Web: solo compilar (sin publicar)", priority = 21)]
        private static void Only() => KovusPrideWebBuild.BuildOnly(Game);

        [MenuItem("CUBYCUBY/Build/Web: prueba rápida (solo PC, sin publicar)", priority = 22)]
        private static void Quick() => KovusPrideWebBuild.QuickTest(Game);

        [MenuItem("CUBYCUBY/Build/Web: publicar la última build", priority = 23)]
        private static void Publish() => KovusPrideWebBuild.PublishOnly(Game);

        [MenuItem("CUBYCUBY/Build/itch.io", priority = 100)]
        private static void Itch() => KovusPridePublish.Build(Store.Itch, Name);

        [MenuItem("CUBYCUBY/Build/CrazyGames", priority = 101)]
        private static void CrazyGames() => KovusPridePublish.Build(Store.CrazyGames, Name);

        [MenuItem("CUBYCUBY/Build/GameDistribution", priority = 102)]
        private static void GameDistribution() => KovusPridePublish.Build(Store.GameDistribution, Name);
    }
}
