using System;
using UnityEngine;

namespace CubyCuby
{
    /// Lo que cada tienda sabe hacer. Cada build lleva una sola.
    public interface IStore
    {
        /// Se puede comprar ahora mismo: el producto existe y la tienda responde.
        bool Open { get; }
        /// Precio ya con su moneda, o vacio si no se conoce.
        string Price { get; }
        /// La compra se activa con una clave (portfolio).
        bool UsesKey { get; }
        /// La compra se hace en otra pagina y se descarga aparte (itch.io).
        bool External { get; }
        void Start();
        void Buy();
        /// Recupera una compra anterior: en Google Play, preguntando a la tienda; con clave, pidiendola.
        void Restore();
    }

    /// Compra del juego completo con dinero. (Shop es la tienda de dentro del juego, la que gasta aire.)
    ///   Android con CUBYCUBY_GOOGLE → pago unico de Google Play (assembly CubyCuby.GooglePlay)
    ///   Web del portfolio           → clave de licencia comprada en Polar (KeyStore)
    ///   Web de itch.io              → enlace a la descarga de pago (LinkStore)
    ///   CUBYCUBY_COMPLETO           → ya viene completo (Windows y APK de pago)
    ///   Cualquier otra              → demo sin compra
    public static class Checkout
    {
        private const string OwnedKey = "cubycuby.full";

        [Serializable]
        private class Config { public bool itchOpen; public string itchUrl = "", itchPrice = ""; }

        /// El jugador tiene el juego completo. El resto del juego mira Game.Full, que lo copia.
        public static bool Full { get; private set; }
        public static IStore Store { get; private set; }
        /// Cambia la propiedad, el precio o el mensaje.
        public static event Action Changed;
        /// Clave de texto del ultimo mensaje, o vacia.
        public static string Message { get; private set; } = "";
        /// La rellena el assembly de Google Play, que solo existe en Android y en el editor.
        public static Func<IStore> GooglePlay;

        public static bool CanOffer => !Full && Store != null;

        public static void Start(MonoBehaviour host, bool full)
        {
            Message = "";
            Changed = null;
            Store = null;
            Full = full;
            if (Full) return;   // version completa, o prueba desde el editor
            Store = Create(host);
            if (Store == null) return;
            if (!Store.External && PlayerPrefs.GetInt(OwnedKey, 0) == 1) Full = true;   // sin conexion tambien vale
            Store.Start();
        }

        private static IStore Create(MonoBehaviour host)
        {
#if CUBYCUBY_GOOGLE || (UNITY_EDITOR && UNITY_ANDROID)
            return GooglePlay?.Invoke();
#elif KP_STORE_ITCH
            var asset = Resources.Load<TextAsset>("Shop/shop");
            var config = asset != null ? JsonUtility.FromJson<Config>(asset.text) : new Config();
            return new LinkStore(config.itchOpen, config.itchUrl, config.itchPrice);
#elif KP_STORE_CRAZYGAMES || KP_STORE_GAMEDISTRIBUTION || KP_STORE_PLAYGAMA
            return null;   // estos portales no admiten ventas propias
#elif UNITY_WEBGL
            return new KeyStore(host);
#else
            return null;
#endif
        }

        /// La tienda confirma que el jugador tiene el juego completo, o que ha dejado de tenerlo (reembolso).
        public static void SetOwned(bool owned)
        {
            if (Full == owned) return;
            Full = owned;
            PlayerPrefs.SetInt(OwnedKey, owned ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void Say(string key)
        {
            Message = key;
            Changed?.Invoke();
        }

        public static void Refresh() => Changed?.Invoke();

        /// Olvida la compra guardada en este equipo (pruebas). Con Google Play vuelve sola al preguntar a la tienda.
        public static void Forget()
        {
            PlayerPrefs.DeleteKey(OwnedKey);
            KeyStore.Forget();
            PlayerPrefs.Save();
        }
    }

    /// itch.io: el juego completo es una descarga de pago en la misma pagina.
    public class LinkStore : IStore
    {
        private readonly string url;

        public LinkStore(bool open, string url, string price)
        {
            Open = open && url.Length > 0;
            this.url = url;
            Price = price;
        }

        public bool Open { get; }
        public string Price { get; }
        public bool UsesKey => false;
        public bool External => true;
        public void Start() { }
        public void Buy() => Application.OpenURL(url);
        public void Restore() { }
    }
}
