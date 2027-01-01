using System;
using UnityEngine;
using UnityEngine.UI;

namespace CubyCuby
{
    /// Que trae el juego completo y como conseguirlo en esta tienda. Se redibuja cuando la tienda responde.
    public class Offer
    {
        private readonly Transform canvas;
        private RectTransform root;
        private Action closed;

        public bool IsOpen => root != null;

        public Offer(Transform canvas) => this.canvas = canvas;

        public void Open(Action whenClosed = null)
        {
            if (IsOpen) return;
            closed = whenClosed;
            if (Checkout.Message.Length > 0) Checkout.Say("");
            Draw();
        }

        public void Refresh() { if (IsOpen) Draw(); }

        private void Close()
        {
            UnityEngine.Object.Destroy(root.gameObject);
            root = null;
            Action then = closed;
            closed = null;
            then?.Invoke();
        }

        private void Draw()
        {
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
            root = Ui.Rect("Juego completo", canvas);
            Ui.Stretch(root);
            Image veil = Ui.Picture(root, null, new Color(0.1f, 0.12f, 0.25f, 0.6f), true);
            Ui.Stretch(veil.rectTransform, -300f);
            Image box = Ui.Place(Ui.Panel(root, Ui.Paper, true), 0.5f, 0.5f, 0f, 0f, 960f, 1180f);
            Ui.Across(Ui.Label(box.transform, Lang.Get(Checkout.Full ? "full.thanks" : "full.title"), 76, Ui.Ink), 1f, -48f, 40f, 40f, 130f);

            // Los seis colores del cubo: el que ya se tiene y los que faltan.
            Color[] colors = { Ui.Yellow, new Color32(255, 122, 47, 255), new Color32(255, 79, 154, 255), new Color32(142, 91, 255, 255), new Color32(47, 164, 255, 255), new Color32(53, 208, 127, 255) };
            for (int i = 0; i < colors.Length; i++) Ui.Place(Ui.Panel(box.transform, colors[i]), 0.5f, 1f, (i - 2.5f) * 140f, -196f, 122f, 122f);

            IStore store = Checkout.Store;
            bool external = store != null && store.External;
            Ui.Across(Ui.Label(box.transform, string.Join("\n", Lang.Get("full.list_1"), Lang.Get("full.list_2"), Lang.Get("full.list_3"), Lang.Get(external ? "full.pay_external" : "full.pay")), 38, Ui.Ink), 1f, -350f, 50f, 50f, 330f);

            bool restore = !Checkout.Full && store != null && !external && (store.Open || store.UsesKey);   // con la tienda cerrada, una clave ya comprada sigue valiendo
            if (!Checkout.Full)
            {
                if (store != null && store.Open)
                {
                    string price = store.Price;
                    string label = external ? Lang.Get("full.buy_itch", price) : price.Length > 0 ? Lang.Get("full.buy_price", price) : Lang.Get("full.buy");
                    Ui.Place(Ui.Button(box.transform, label, 56, Ui.Green, Color.white, store.Buy, out _), 0.5f, 0f, 0f, 300f, 780f, 160f);
                }
                else Ui.Place(Ui.Label(box.transform, Lang.Get("full.soon"), 60, Ui.Pink), 0.5f, 0f, 0f, 300f, 780f, 160f);
                string message = Checkout.Message.Length > 0 ? Lang.Get(Checkout.Message) : "";
                Ui.Place(Ui.Label(box.transform, message, 38, Ui.Pink), 0.5f, 0f, 0f, 196f, 860f, 96f);
            }
            if (restore) Ui.Place(Ui.Button(box.transform, Lang.Get(store.UsesKey ? "full.have_key" : "full.restore"), 40, Ui.Soft, Ui.Ink, store.Restore, out _), 0.5f, 0f, -222f, 48f, 420f, 132f);
            Ui.Place(Ui.Button(box.transform, Lang.Get(Checkout.Full ? "full.play" : "ui.close"), restore ? 44 : 52, Checkout.Full ? Ui.Green : Ui.Blue, Color.white, Close, out _), 0.5f, 0f, restore ? 222f : 0f, 48f, restore ? 420f : 620f, 132f);
        }
    }
}
