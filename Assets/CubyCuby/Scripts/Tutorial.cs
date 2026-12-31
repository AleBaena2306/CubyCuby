using System;
using System.Collections;
using System.Collections.Generic;
using CubyCuby.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CubyCuby
{
    /// Funde a negro toda la pantalla menos lo que se explica y pone una frase corta encima.
    /// Lo iluminado recibe un Canvas propio mientras dura el paso, asi queda por delante del negro sin moverlo de sitio.
    public class Tutorial : MonoBehaviour, IPointerClickHandler
    {
        public const int Shops = 1, FirstStamp = 2;               // lo ya visto, en Progress.Tutorial
        public const float OverTabs = 280f, OverSheet = 1060f;    // altura de la frase
        private const int Order = 5;
        private const float ReadTime = 0.6f;                      // quien viene tocando deprisa no se salta el paso sin querer

        private Image veil;
        private Text phrase, next;
        private readonly List<Canvas> lit = new List<Canvas>();
        private float shown, target, since, kickAt;
        private bool touched;

        public bool Active => gameObject.activeSelf;

        public static Tutorial Create(Transform canvas)
        {
            RectTransform root = Ui.Rect("Tutorial", canvas);
            Ui.Stretch(root);
            root.gameObject.AddComponent<Canvas>();
            root.gameObject.AddComponent<GraphicRaycaster>();
            var tutorial = root.gameObject.AddComponent<Tutorial>();
            tutorial.veil = Ui.Picture(root, null, Color.clear, true);
            Ui.Stretch(tutorial.veil.rectTransform, -300f);
            tutorial.phrase = Ui.Label(root, "", 68, Color.white);
            tutorial.next = Ui.Place(Ui.Label(root, "", 38, Color.white), 0.5f, 0f, 0f, OverTabs - 66f, 800f, 56f);
            root.gameObject.SetActive(false);
            return tutorial;
        }

        /// Explica algo y espera un toque en cualquier sitio.
        public IEnumerator Say(string text, float height, params Transform[] targets)
        {
            Show(text, height, false, targets);
            while (!touched) yield return null;
        }

        /// Solo deja tocar lo iluminado, y sigue cuando se cumple la condicion.
        public IEnumerator Ask(string text, float height, Func<bool> done, params Transform[] targets)
        {
            Show(text, height, true, targets);
            while (!done()) yield return null;
        }

        public IEnumerator Leave()
        {
            Light(new Transform[0], false);
            target = 0f;
            while (shown > 0f) yield return null;
            gameObject.SetActive(false);
        }

        private void Show(string text, float height, bool press, Transform[] targets)
        {
            gameObject.SetActive(true);
            var canvas = GetComponent<Canvas>();
            canvas.overrideSorting = true;   // Unity lo ignora si el objeto esta apagado
            canvas.sortingOrder = Order;
            phrase.text = text;
            Ui.Place(phrase, 0.5f, 0f, 0f, height, 960f, 190f);
            next.text = press ? "" : Lang.Get("tour.next");
            target = 1f;
            since = Time.unscaledTime;
            kickAt = since + 0.3f;
            touched = false;
            Light(targets, press);
            Paint();
        }

        private void Light(Transform[] targets, bool press)
        {
            for (int i = lit.Count - 1; i >= 0; i--)
            {
                if (lit[i] != null && Array.IndexOf(targets, lit[i].transform) >= 0) continue;
                if (lit[i] != null)
                {
                    // Inmediato: el Canvas no se puede quitar mientras quede su GraphicRaycaster.
                    var touch = lit[i].GetComponent<GraphicRaycaster>();
                    if (touch != null) DestroyImmediate(touch);
                    DestroyImmediate(lit[i]);
                }
                lit.RemoveAt(i);
            }
            foreach (Transform each in targets)
            {
                if (each == null || each.GetComponent<Canvas>() != null) continue;
                var canvas = each.gameObject.AddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = Order + 1;
                if (press) each.gameObject.AddComponent<GraphicRaycaster>();
                lit.Add(canvas);
            }
        }

        public void OnPointerClick(PointerEventData data) { if (Time.unscaledTime - since > ReadTime) touched = true; }

        private void Update()
        {
            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, (float)Sheet.Setting("Tutorial.Fundido")));
            Paint();
            if (target <= 0f || Time.unscaledTime < kickAt) return;
            kickAt = Time.unscaledTime + 1.1f;
            foreach (Canvas each in lit)
            {
                var button = each != null ? each.GetComponentInChildren<PressScale>() : null;
                if (button != null) button.Kick();
            }
        }

        private void Paint()
        {
            float age = Time.unscaledTime - since;
            // El proyecto mezcla en lineal: sin esta curva, un 86 % de negro se ve como un 60 %.
            veil.color = new Color(0f, 0f, 0f, 1f - Mathf.Pow(1f - shown * (float)Sheet.Setting("Tutorial.Oscuridad"), 2.2f));
            phrase.color = new Color(1f, 1f, 1f, shown * Mathf.Clamp01(age * 5f));
            next.color = new Color(1f, 1f, 1f, shown * 0.7f * Mathf.Clamp01((age - ReadTime) * 4f));
        }
    }
}
