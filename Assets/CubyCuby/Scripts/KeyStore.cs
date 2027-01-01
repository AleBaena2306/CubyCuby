using System;
using System.Collections;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace CubyCuby
{
    /// Portfolio: se paga en Polar, el jugador recibe una clave y el juego la activa a traves de /api/cubycuby del portfolio.
    /// El precio, el enlace de pago y si la tienda esta abierta los decide el servidor: no hay que recompilar para cambiarlos.
    public class KeyStore : IStore
    {
        private const string KeyPref = "cubycuby.key", ActivationPref = "cubycuby.activation";

        [Serializable] private class Info { public bool open; public string price = "", checkout = ""; }
        [Serializable] private class Ask { public string key, activation, device; }
        [Serializable] private class Reply { public bool ok; public string activation = "", error = ""; }

        private readonly MonoBehaviour host;
        private Info info = new Info();
        private bool busy;

        public KeyStore(MonoBehaviour host) => this.host = host;

        public bool Open => info.open;
        public string Price => info.price;
        public bool UsesKey => true;
        public bool External => false;

        public void Start()
        {
            host.StartCoroutine(Get());
            string key = PlayerPrefs.GetString(KeyPref, "");
            if (key.Length > 0) host.StartCoroutine(Check(key, PlayerPrefs.GetString(ActivationPref, ""), silent: true));
        }

        public void Buy()
        {
            if (info.checkout.Length > 0) Application.OpenURL(info.checkout);
            Checkout.Say("pay.key_by_mail");
        }

        public void Restore()
        {
            if (busy) return;
            string key = AskKey(Lang.Get("pay.paste_key"));
            if (string.IsNullOrWhiteSpace(key)) return;
            Checkout.Say("pay.checking");
            host.StartCoroutine(Check(key.Trim(), "", silent: false));
        }

        public static void Forget()
        {
            PlayerPrefs.DeleteKey(KeyPref);
            PlayerPrefs.DeleteKey(ActivationPref);
        }

        private static string Address(string path) => new Uri(new Uri(string.IsNullOrEmpty(Application.absoluteURL) ? "https://alejandrobaenaportfolio.com" : Application.absoluteURL), "/api/cubycuby/" + path).ToString();

        private IEnumerator Get()
        {
            using var request = UnityWebRequest.Get(Address("shop"));
            request.timeout = 10;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success) yield break;   // sin tienda: el juego sigue como demo
            try { info = JsonUtility.FromJson<Info>(request.downloadHandler.text) ?? new Info(); }
            catch (ArgumentException error) { Debug.LogWarning("[CubyCuby] Tienda ilegible: " + error.Message); }
            Checkout.Refresh();
        }

        /// Sin activacion previa, gasta una de las permitidas; con ella, solo comprueba que la clave sigue valiendo.
        private IEnumerator Check(string key, string activation, bool silent)
        {
            busy = true;
            var ask = new Ask { key = key, activation = activation, device = SystemInfo.operatingSystem };
            using var request = new UnityWebRequest(Address("license"), "POST")
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(ask))),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = 15
            };
            request.SetRequestHeader("Content-Type", "application/json");
            yield return request.SendWebRequest();
            busy = false;
            Reply reply = null;
            try { reply = JsonUtility.FromJson<Reply>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (reply == null || reply.error == "server" || (!reply.ok && reply.error.Length == 0))
            {
                if (!silent) Checkout.Say("pay.offline");   // un fallo de red nunca quita lo comprado
                yield break;
            }
            if (reply.ok)
            {
                PlayerPrefs.SetString(KeyPref, key);
                PlayerPrefs.SetString(ActivationPref, reply.activation);
                PlayerPrefs.Save();
                if (!silent) Checkout.Say("");
                Checkout.SetOwned(true);
                yield break;
            }
            if (silent)   // clave anulada, por ejemplo por un reembolso
            {
                PlayerPrefs.DeleteKey(KeyPref);
                PlayerPrefs.DeleteKey(ActivationPref);
                Checkout.SetOwned(false);
            }
            else Checkout.Say(reply.error == "limit" ? "pay.key_limit" : "pay.key_wrong");
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern string CubyCubyAskKey(string message);
        /// El cuadro del navegador deja pegar la clave tambien en el movil, cosa que Unity no permite.
        private static string AskKey(string message) => CubyCubyAskKey(message);
#else
        private static string AskKey(string message) => GUIUtility.systemCopyBuffer;   // en el editor, lo copiado
#endif
    }
}
