using KovusPride.Publishing;
using UnityEditor;

namespace CubyCuby.EditorTools
{
    /// Entrada para compilar sin pantalla desde GitHub Actions (.github/workflows/itch.yml).
    public static class CubyCubyCi
    {
        /// Deja la web para itch.io en Builds/Publish/itch/web. Aqui no se sube nada: lo hace el flujo con butler.
        public static void Itch() => EditorApplication.Exit(KovusPridePublish.Build(Store.Itch, "CubyCuby", askAtEnd: false) ? 0 : 1);
    }
}
