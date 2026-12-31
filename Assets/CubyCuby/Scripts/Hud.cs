using System;
using System.Collections.Generic;
using CubyCuby.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CubyCuby
{
    /// Lo que se ve siempre: pulsadores que quedan, aire, tono actual, habilidad y los tres botones de compra.
    public class Hud
    {
        private const int Popups = 10;

        private readonly RectTransform root;
        private readonly Text left, air, tone, hint, whole, power;
        private readonly RectTransform bar, charge;
        private readonly RectTransform hintBox, powerBox;
        private readonly List<(GameObject dot, Text label, string key)> tabs = new List<(GameObject, Text, string)>();
        private readonly List<(Text label, float born)> popups = new List<(Text, float)>();
        private readonly Text next, banner;
        private readonly RectTransform bannerBox;
        private readonly Text shout;
        private readonly Image heat;
        private float shoutAt = -9f, bannerUntil;
        private double shownAir;
        private int nextPopup;

        public Hud(Transform canvas, Action<int> open, Action toggleWhole, Action nextTone, Action language)
        {
            root = Ui.Rect("Marcador", canvas);
            Ui.Stretch(root);

            // Los bordes de la pantalla arden durante la fiebre. Cuelga del lienzo entero, no de la zona segura.
            heat = Ui.Picture(canvas.parent, Shapes.Glow, Color.clear);
            heat.transform.SetAsFirstSibling();
            Ui.Stretch(heat.rectTransform);
            heat.gameObject.SetActive(false);

            for (int i = 0; i < Popups; i++)
            {
                Text label = Ui.Label(root, "", 64, Color.white);
                label.gameObject.AddComponent<Outline>().effectColor = Ui.Ink;
                label.GetComponent<Outline>().effectDistance = new Vector2(3f, -3f);
                Ui.Place(label, 0.5f, 0.5f, 0f, 0f, 420f, 90f);
                label.gameObject.SetActive(false);
                popups.Add((label, -9f));
            }

            Image top = Ui.Across(Ui.Panel(root, Ui.Paper, true), 1f, -24f, 30f, 30f, 232f);
            left = Ui.Across(Ui.Label(top.transform, "", 84, Ui.Ink), 1f, -14f, 170f, 170f, 100f);
            tone = Ui.Across(Ui.Label(top.transform, "", 38, Ui.Ink), 1f, -112f, 170f, 170f, 48f);
            bar = Ui.Bar(top.transform, Ui.Soft, Ui.Yellow, out RectTransform frame);
            Ui.Across(frame, 1f, -168f, 40f, 40f, 34f);
            Ui.Place(Ui.Button(top.transform, "", 34, Ui.Soft, Ui.Ink, language, out Text code), 1f, 1f, -28f, -26f, 116f, 108f);
            languageLabel = code;

            Image purse = Ui.Place(Ui.Panel(root, Ui.Blue), 0.5f, 1f, 0f, -276f, 420f, 108f);
            air = Ui.Label(purse.transform, "", 56, Color.white);
            Ui.Stretch(air.rectTransform, 14f);
            air.rectTransform.offsetMin = new Vector2(14f, 22f);

            Ui.Place(Ui.Button(root, "", 36, Ui.Paper, Ui.Ink, toggleWhole, out whole), 0f, 1f, 30f, -276f, 270f, 108f);
            Ui.Place(Ui.Button(root, "", 36, Ui.Paper, Ui.Ink, nextTone, out next), 1f, 1f, -30f, -276f, 270f, 108f);

            string[] keys = { "ui.stamps", "ui.powers", "ui.upgrades" };
            Color[] colors = { Ui.Pink, Ui.Yellow, Ui.Green };
            for (int i = 0; i < keys.Length; i++)
            {
                int tab = i;
                Button button = Ui.Place(Ui.Button(root, "", 46, colors[i], i == 1 ? Ui.Ink : Color.white, () => open(tab), out Text label), 0.5f, 0f, (i - 1) * 344f, 34f, 328f, 150f);
                Image dot = Ui.Place(Ui.Picture(button.transform, Shapes.Circle, Ui.Paper), 1f, 1f, 6f, 10f, 46f, 46f);
                Ui.Stretch(Ui.Picture(dot.transform, Shapes.Circle, Ui.Pink).rectTransform, 8f);
                tabs.Add((dot.gameObject, label, keys[i]));
            }

            Image box = Ui.Place(Ui.Picture(root, Shapes.Round, new Color(1f, 0.98f, 0.94f, 0.92f)), 0.5f, 0f, 0f, 206f, 560f, 76f);
            powerBox = box.rectTransform;
            charge = Ui.Bar(powerBox, Ui.Soft, Ui.Yellow, out RectTransform chargeFrame);
            Ui.Stretch(chargeFrame, 8f);
            power = Ui.Label(powerBox, "", 38, Ui.Ink);
            Ui.Stretch(power.rectTransform, 12f);

            hintBox = Ui.Place(Ui.Picture(root, Shapes.Round, new Color(0.17f, 0.18f, 0.32f, 0.9f)), 0.5f, 0f, 0f, 304f, 860f, 104f).rectTransform;
            hint = Ui.Label(hintBox, "", 44, Color.white);
            Ui.Stretch(hint.rectTransform, 18f);

            bannerBox = Ui.Place(Ui.Panel(root, Ui.Yellow), 0.5f, 0.5f, 0f, 330f, 900f, 230f).rectTransform;
            banner = Ui.Label(bannerBox, "", 66, Ui.Ink);
            Ui.Stretch(banner.rectTransform, 24f);
            banner.rectTransform.offsetMin = new Vector2(24f, 34f);
            bannerBox.gameObject.SetActive(false);

            shout = Ui.Place(Ui.Label(root, "", 104, Color.white), 0.5f, 0f, 0f, 420f, 900f, 130f);
            var edge = shout.gameObject.AddComponent<Outline>();
            edge.effectColor = Ui.Ink;
            edge.effectDistance = new Vector2(4f, -4f);
            shout.gameObject.SetActive(false);
            Texts();
        }

        private readonly Text languageLabel;

        public Transform Purse => air.transform.parent;
        public Transform Tab(int index) => tabs[index].label.transform.parent;
        public bool HasBanner => bannerBox.gameObject.activeSelf;

        public void Texts()
        {
            foreach (var (_, label, key) in tabs) label.text = Lang.Get(key);
            next.text = Lang.Get("ui.next");
            languageLabel.text = Lang.Current.ToUpperInvariant();
        }

        public void Refresh(Game game, FaceView face, bool wholeCube, bool[] affordable, string hintKey)
        {
            left.text = Lang.Get("ui.left", Lang.Whole(game.Left));
            shownAir = Math.Abs(game.Save.Air - shownAir) < 1 ? game.Save.Air : shownAir + (game.Save.Air - shownAir) * Mathf.Min(1f, Time.deltaTime * 12f);
            air.text = Lang.Number(shownAir) + " " + Lang.Get("ui.air").ToLowerInvariant();
            Tone current = face.Face.Next();
            string name = Lang.Get("face." + face.Face.Id);
            tone.text = current == null ? name : Lang.Get("ui.shade", name, current.Index + 1, face.Face.Tones.Count);
            Ui.Fill(bar, current == null ? 1f : (float)current.Progress);
            whole.text = Lang.Get(wholeCube ? "ui.back" : "ui.cube");
            for (int i = 0; i < tabs.Count; i++) tabs[i].dot.SetActive(affordable[i]);

            bool hasPower = game.Save.Power.Length > 0;
            powerBox.gameObject.SetActive(hasPower && !wholeCube);
            if (hasPower)
            {
                power.text = Lang.Get("power." + game.Save.Power);
                Ui.Fill(charge, game.Fever > 0 ? (float)(game.Fever / Game.PowerAt("fiebre", Math.Max(0, game.PowerLevel("fiebre")))) : (float)game.ChargePart);
                float full = game.Fever > 0 ? 1f : Mathf.InverseLerp(0.75f, 1f, (float)game.ChargePart);
                powerBox.localScale = Vector3.one * (1f + full * 0.05f * (1f + Mathf.Sin(Time.time * 14f)) + 0.25f * Mathf.Clamp01(1f - (Time.time - shoutAt) * 4f));   // late cuando esta a punto y salta al usarse
            }
            bool burning = game.Fever > 0 && !wholeCube;
            heat.gameObject.SetActive(burning);
            if (burning) heat.color = new Color(1f, 0.36f, 0.08f, Mathf.Clamp01((float)game.Fever * 2f) * (0.72f + 0.14f * Mathf.Sin(Time.time * 11f)));
            if (shout.gameObject.activeSelf)
            {
                float age = Time.time - shoutAt;
                if (age > 0.95f) shout.gameObject.SetActive(false);
                shout.transform.localScale = Vector3.one * (age < 0.1f ? Mathf.Lerp(0.3f, 1.25f, age * 10f) : Mathf.Lerp(1.25f, 1f, (age - 0.1f) * 8f));
                Color color = shout.color;
                color.a = Mathf.Clamp01((0.95f - age) * 4f);
                shout.color = color;
            }
            hintBox.gameObject.SetActive(hintKey != null);
            if (hintKey != null) hint.text = Lang.Get(hintKey);

            for (int i = 0; i < popups.Count; i++)
            {
                var (label, born) = popups[i];
                float age = Time.time - born;
                if (!label.gameObject.activeSelf) continue;
                if (age > 0.8f) { label.gameObject.SetActive(false); continue; }
                label.rectTransform.anchoredPosition += Vector2.up * (170f * (1f - age) * Time.deltaTime);
                label.transform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, Mathf.Clamp01(age * 8f));
                Color color = label.color;
                color.a = Mathf.Clamp01((0.8f - age) * 4f);
                label.color = color;
            }
            if (bannerBox.gameObject.activeSelf)
            {
                float remaining = bannerUntil - Time.time;
                bannerBox.localScale = Vector3.one * Mathf.Clamp01(Mathf.Min(remaining * 6f, (2.6f - remaining) * 6f));
                if (remaining <= 0f) bannerBox.gameObject.SetActive(false);
            }
        }

        public void Pop(Vector2 screen, string text, Color color)
        {
            var label = popups[nextPopup].label;
            popups[nextPopup] = (label, Time.time);
            nextPopup = (nextPopup + 1) % popups.Count;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 place);
            label.text = text;
            label.color = color;
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            label.rectTransform.anchoredPosition = place - root.rect.center + Vector2.up * 70f;
            label.gameObject.SetActive(true);
        }

        /// El nombre de la habilidad que salta, en grande sobre su barra.
        public void Shout(string text, Color color)
        {
            shout.text = text;
            shout.color = color;
            shoutAt = Time.time;
            shout.gameObject.SetActive(true);
        }

        public void Banner(string text, Color color)
        {
            banner.text = text;
            banner.color = color == Ui.Yellow || color == Ui.Paper ? Ui.Ink : Color.white;
            bannerBox.GetComponent<Image>().color = color;
            bannerUntil = Time.time + 2.6f;
            bannerBox.localScale = Vector3.zero;
            bannerBox.gameObject.SetActive(true);
        }
    }
}
