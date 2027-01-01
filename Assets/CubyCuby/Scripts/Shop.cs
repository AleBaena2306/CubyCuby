using System;
using System.Collections.Generic;
using CubyCuby.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CubyCuby
{
    /// Hoja que sube desde abajo con tres listas: sellos, habilidades y mejoras.
    public class Shop
    {
        private const float Height = 1010f, Line = 196f;
        private static readonly string[] Titles = { "ui.stamps", "ui.powers", "ui.upgrades" };

        private class Row
        {
            public GameObject Object;
            public Text Name, About, Price;
            public Image Back;
            public Button Button;
            public Func<(string name, string about, string price, bool can, bool marked)> Read;
        }

        private readonly Game game;
        private readonly RectTransform sheet, list;
        private readonly Text title;
        private readonly List<Row> rows = new List<Row>();
        private readonly Action bought, offer;
        private int tab = -1;
        private float shown;

        public bool IsOpen => tab >= 0;

        /// Fila del siguiente sello mientras la lista de sellos esta abierta.
        public Transform NextStamp { get; private set; }

        public Shop(Transform canvas, Game game, Action bought, Action offer)
        {
            this.game = game;
            this.bought = bought;
            this.offer = offer;
            sheet = Ui.Across(Ui.Panel(canvas, Ui.Paper, true), 0f, -Height, 16f, 16f, Height).rectTransform;
            title = Ui.Across(Ui.Label(sheet, "", 62, Ui.Ink), 1f, -18f, 170f, 170f, 96f);
            Ui.Place(Ui.Button(sheet, "×", 70, Ui.Soft, Ui.Ink, Close, out _), 1f, 1f, -24f, -22f, 112f, 104f);

            RectTransform window = Ui.Rect("Ventana", sheet);
            Ui.Stretch(window);
            window.offsetMin = new Vector2(22f, 40f);
            window.offsetMax = new Vector2(-22f, -140f);
            window.gameObject.AddComponent<RectMask2D>();
            var touch = window.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            list = Ui.Rect("Lista", window);
            list.anchorMin = new Vector2(0f, 1f);
            list.anchorMax = Vector2.one;
            list.pivot = new Vector2(0.5f, 1f);
            var scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.content = list;
            scroll.viewport = window;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40f;
            sheet.gameObject.SetActive(false);
        }

        public void Toggle(int index) { if (tab == index) Close(); else Open(index); }

        public void Close() => tab = -1;

        public void Open(int index)
        {
            tab = index;
            sheet.gameObject.SetActive(true);
            sheet.SetAsLastSibling();
            title.text = Lang.Get(Titles[index]);
            foreach (Row row in rows) UnityEngine.Object.Destroy(row.Object);
            rows.Clear();
            if (index == 0) Stamps(); else if (index == 1) Powers(); else Upgrades();
            list.sizeDelta = new Vector2(0f, rows.Count * Line);
            list.anchoredPosition = Vector2.zero;
            Read();
        }

        public void Rebuild() { if (IsOpen) Open(tab); }

        private void Stamps()
        {
            Add(() =>
            {
                string id = game.StampId;
                int level = game.Save.StampLevel, most = Sheet.Whole("Sellos", id, "Niveles"), step = Sheet.Whole("Sellos", id, "Lado por nivel");
                string about = level < most ? Lang.Get("effect.side", game.BaseSide, game.BaseSide + step) : Lang.Get("effect.size", game.BaseSide);
                return (Lang.Get("stamp." + id) + Level(level, most), about, Price(game.StampLevelCost), game.Save.Air >= game.StampLevelCost && game.StampLevelCost >= 0, false);
            }, () => game.BuyStampLevel());
            NextStamp = null;
            if (game.NextStampCost >= 0) NextStamp = Add(() =>
            {
                if (game.NextStampCost < 0) return ("", "", "", false, false);
                string next = Sheet.Rows("Sellos")[game.Save.Stamp + 1];
                return (Lang.Get("ui.new", Lang.Get("stamp." + next)), Lang.Get("effect.side", game.BaseSide, Sheet.Whole("Sellos", next, "Lado inicial")), Price(game.NextStampCost), game.Save.Air >= game.NextStampCost, false);
            }, () => { if (!game.BuyNextStamp()) return false; Rebuild(); return true; });
            if (game.Save.Specials.Count == 0) return;
            Add(() => (Lang.Get("ui.normal"), Lang.Get("stamp." + game.StampId), Lang.Get(game.Save.Special.Length == 0 ? "ui.equipped" : "ui.equip"), game.Save.Special.Length > 0, game.Save.Special.Length == 0), () => { game.Equip(""); return true; });
            foreach (string special in game.Save.Specials)
            {
                string id = special;
                Add(() => (Lang.Get("stamp." + id), Traits(id), Lang.Get(game.Save.Special == id ? "ui.equipped" : "ui.equip"), game.Save.Special != id, game.Save.Special == id), () => { game.Equip(id); return true; });
            }
        }

        /// Lo que cambia un sello especial, con las cifras de la hoja.
        private static string Traits(string id)
        {
            var parts = new List<string>();
            foreach (var (column, key) in new[] { ("Superficie (respecto al mejor sello)", "trait.area"), ("Fuerza (multiplica)", "trait.strength"), ("Aire (multiplica)", "trait.air"), ("Espera (multiplica)", "trait.wait"), ("Carga de habilidad (multiplica)", "trait.charge") })
            {
                double value = Sheet.Number("Especiales", id, column);
                if (Math.Abs(value - 1) > 0.001) parts.Add(Lang.Get(key, Lang.Decimal(value)));
            }
            return string.Join(" · ", parts);
        }

        private void Powers()
        {
            foreach (string each in Sheet.Rows("Habilidades"))
            {
                string id = each;
                if (Sheet.Whole("Habilidades", id, "Activa (1 = sí)") != 1) continue;
                if (game.PowerLevel(id) < 0) { Add(() => (Lang.Get("power." + id), Lang.Get("ui.locked_power"), "?", false, false), () => false); continue; }
                Add(() => (Lang.Get("power." + id), Lang.Get("about." + id), Lang.Get(game.Save.Power == id ? "ui.equipped" : "ui.equip"), game.Save.Power != id, game.Save.Power == id), () => { game.EquipPower(id); return true; });
                Add(() =>
                {
                    int level = game.PowerLevel(id), most = Sheet.Whole("Habilidades", id, "Niveles");
                    string now = Lang.Decimal(Math.Round(Game.PowerAt(id, level), 1)), after = Lang.Decimal(Math.Round(Game.PowerAt(id, level + 1), 1));
                    return ("+ " + Lang.Get("power." + id) + Level(level, most), level < most ? Lang.Get("effect.value", now, after) : now, Price(game.PowerCost(id)), game.PowerCost(id) >= 0 && game.Save.Air >= game.PowerCost(id), false);
                }, () => game.BuyPower(id));
            }
        }

        private void Upgrades()
        {
            foreach (string each in Sheet.Rows("Mejoras"))
            {
                string id = each;
                Add(() =>
                {
                    string about = Lang.Get("about." + id);
                    if (!game.UpgradeOpen(id)) return (Lang.Get("upgrade." + id), about, Lang.Get(game.Full ? "face." + Sheet.Text("Mejoras", id, "Se abre en") : "ui.full_only"), !game.Full && Checkout.CanOffer, false);
                    int level = game.UpgradeLevel(id), most = Sheet.Whole("Mejoras", id, "Niveles");
                    double cost = game.UpgradeCost(id);
                    string change = level < most ? " " + Lang.Get("effect.value", Lang.Decimal(Game.UpgradeAt(id, level)), Lang.Decimal(Game.UpgradeAt(id, level + 1))) : "";
                    return (Lang.Get("upgrade." + id) + Level(level, most), about + change, Price(cost), cost >= 0 && game.Save.Air >= cost, false);
                }, () =>
                {
                    if (game.UpgradeOpen(id)) return game.BuyUpgrade(id);
                    offer();
                    return false;
                });
            }
        }

        private static string Level(int level, int most) => most == 0 ? "" : "  " + Lang.Get("ui.level", level, most);
        private static string Price(double cost) => cost < 0 ? Lang.Get("ui.max") : Lang.Number(cost);

        private Transform Add(Func<(string, string, string, bool, bool)> read, Func<bool> act)
        {
            Image back = Ui.Across(Ui.Panel(list, Ui.Soft), 1f, -rows.Count * Line, 4f, 4f, Line - 16f);
            var row = new Row { Object = back.gameObject, Back = back, Read = read };
            row.Name = Ui.Across(Ui.Label(back.transform, "", 46, Ui.Ink), 1f, -14f, 26f, 330f, 60f);
            row.About = Ui.Across(Ui.Label(back.transform, "", 34, new Color(0.17f, 0.18f, 0.32f, 0.8f)), 1f, -74f, 26f, 330f, 84f);
            row.Button = Ui.Place(Ui.Button(back.transform, "", 44, Ui.Green, Color.white, () => { if (act()) { bought(); Read(); } }, out row.Price), 1f, 0.5f, -22f, 4f, 290f, 126f);
            rows.Add(row);
            return back.transform;
        }

        private void Read()
        {
            foreach (Row row in rows)
            {
                var (name, about, price, can, marked) = row.Read();
                row.Name.text = name;
                row.About.text = about;
                row.Price.text = price;
                row.Button.interactable = can;
                row.Button.image.color = marked ? Ui.Yellow : can ? Ui.Green : Ui.Grey;
                row.Price.color = marked ? Ui.Ink : Color.white;
            }
        }

        public void Update()
        {
            shown = Mathf.MoveTowards(shown, IsOpen ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            if (!sheet.gameObject.activeSelf) return;
            float eased = 1f - (1f - shown) * (1f - shown);
            sheet.anchoredPosition = new Vector2(sheet.anchoredPosition.x, Mathf.Lerp(-Height - 200f, 16f, eased));
            if (shown <= 0f) { sheet.gameObject.SetActive(false); return; }
            if (IsOpen && Time.frameCount % 6 == 0) Read();
        }

        /// Que pestanas tienen algo que se puede comprar ya.
        public static bool[] Affordable(Game game)
        {
            bool Can(double cost) => cost >= 0 && game.Save.Air >= cost;
            bool powers = false, upgrades = false;
            foreach (string id in game.Save.Powers) powers |= Can(game.PowerCost(id));
            foreach (string id in Sheet.Rows("Mejoras")) upgrades |= Can(game.UpgradeCost(id));
            return new[] { Can(game.StampLevelCost) || Can(game.NextStampCost), powers, upgrades };
        }
    }

    /// Opciones: idioma, sonido, sonido de los martillos y vibracion.
    public class Options
    {
        private const float Line = 150f;

        private readonly Transform canvas;
        /// «change» devuelve si las opciones siguen abiertas.
        private readonly (string key, Func<string> state, Func<bool> on, Func<bool> change)[] lines;
        private RectTransform root;

        public bool IsOpen => root != null;

        public Options(Transform canvas, params (string key, Func<string> state, Func<bool> on, Func<bool> change)[] lines) { this.canvas = canvas; this.lines = lines; }

        public void Open()
        {
            Close();
            root = Ui.Rect("Opciones", canvas);
            Ui.Stretch(root);
            Image veil = Ui.Picture(root, null, new Color(0.1f, 0.12f, 0.25f, 0.6f), true);
            Ui.Stretch(veil.rectTransform, -300f);
            veil.gameObject.AddComponent<Button>().onClick.AddListener(Close);
            Image box = Ui.Place(Ui.Panel(root, Ui.Paper, true), 0.5f, 0.5f, 0f, 0f, 940f, 400f + lines.Length * Line);
            Ui.Across(Ui.Label(box.transform, Lang.Get("ui.options"), 76, Ui.Ink), 1f, -40f, 50f, 50f, 110f);
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                float y = -180f - i * Line;
                Ui.Place(Ui.Label(box.transform, Lang.Get(line.key), 50, Ui.Ink), 0f, 1f, 40f, y, 500f, 120f);
                bool on = line.on();
                Ui.Place(Ui.Button(box.transform, line.state(), 48, on ? Ui.Green : Ui.Grey, Color.white, () => { Close(); if (line.change()) Open(); }, out _), 1f, 1f, -44f, y, 320f, 124f);
            }
            Ui.Place(Ui.Button(box.transform, Lang.Get("ui.close"), 52, Ui.Blue, Color.white, Close, out _), 0.5f, 0f, 0f, 46f, 520f, 136f);
        }

        public void Close()
        {
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
            root = null;
        }
    }

    /// Aviso a pantalla completa: fin de la demo y fin del juego.
    public static class Notice
    {
        /// offer: si no es nulo, pone encima un segundo boton, el de conseguir el juego completo.
        public static void Show(Transform canvas, string title, string text, string button, Action closed, string offer = null, Action offered = null)
        {
            RectTransform root = Ui.Rect("Aviso", canvas);
            Ui.Stretch(root);
            Image veil = Ui.Picture(root, null, new Color(0.1f, 0.12f, 0.25f, 0.6f), true);
            Ui.Stretch(veil.rectTransform, -300f);
            Image box = Ui.Place(Ui.Panel(root, Ui.Paper, true), 0.5f, 0.5f, 0f, 0f, 940f, offer != null ? 940f : 780f);
            Ui.Across(Ui.Label(box.transform, title, 88, Ui.Ink), 1f, -56f, 50f, 50f, 180f);
            Ui.Across(Ui.Label(box.transform, text, 50, Ui.Ink), 1f, -250f, 60f, 60f, 290f);
            void Add(string label, Color color, float y, Action then) =>
                Ui.Place(Ui.Button(box.transform, label, 54, color, Color.white, () => { UnityEngine.Object.Destroy(root.gameObject); then?.Invoke(); }, out _), 0.5f, 0f, 0f, y, 620f, 150f);
            Add(button, offer != null ? Ui.Blue : Ui.Green, 64f, closed);
            if (offer != null) Add(offer, Ui.Green, 236f, offered);
        }
    }
}
