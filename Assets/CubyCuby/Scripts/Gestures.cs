using System;
using System.Collections.Generic;
using CubyCuby.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CubyCuby
{
    /// Toque: pulsa. Dos dedos que se separan o se juntan: zoom. Mantener un momento y mover: gira o desplaza.
    /// Mantener quieto: el sello se repite. Con raton: clic, rueda y arrastrar igual que con el dedo.
    public class Gestures : MonoBehaviour
    {
        private const int Mouse = -1;

        private class Finger { public Vector2 Start, Last; public float Began; public bool Dragging, Repeating, Dead; }

        public event Action<Vector2> Tapped, Repeated;
        public event Action<Vector2, Vector2> Dragged;
        public event Action<bool> Held;
        /// Cuanto cambia el zoom, y si es el principio de un gesto nuevo (se habian soltado los dedos o la rueda).
        public event Action<float, bool> Pinched;

        private readonly Dictionary<int, Finger> fingers = new Dictionary<int, Finger>();
        private float pinch, wheelAt = -9f;
        private bool freshPinch;

        private void Update()
        {
            if (Input.touchCount > 0 || HasTouch())
            {
                foreach (Touch touch in Input.touches)
                {
                    if (touch.phase == TouchPhase.Began) Begin(touch.fingerId, touch.position);
                    else if (touch.phase == TouchPhase.Ended) End(touch.fingerId, touch.position);
                    else if (touch.phase == TouchPhase.Canceled) Cancel(touch.fingerId);
                    else Stay(touch.fingerId, touch.position);
                }
                Pinch();
                return;
            }
            Vector2 mouse = Input.mousePosition;
            if (Input.GetMouseButtonDown(0)) Begin(Mouse, mouse);
            else if (Input.GetMouseButton(0)) Stay(Mouse, mouse);
            // Aparte: un clic muy rapido puede empezar y acabar en el mismo fotograma.
            if (Input.GetMouseButtonUp(0)) End(Mouse, mouse);
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) < 0.01f) return;
            bool fresh = Time.unscaledTime - wheelAt > Setting("Controles.PausaRueda");
            wheelAt = Time.unscaledTime;
            if (!OverUi(mouse)) Pinched?.Invoke(Mathf.Pow(0.86f, Mathf.Clamp(wheel, -3f, 3f)), fresh);
        }

        private bool HasTouch() { foreach (int id in fingers.Keys) if (id != Mouse) return true; return false; }

        private void Begin(int id, Vector2 place)
        {
            if (OverUi(place)) return;
            fingers[id] = new Finger { Start = place, Last = place, Began = Time.unscaledTime };
            pinch = 0f;
        }

        private void Stay(int id, Vector2 place)
        {
            if (!fingers.TryGetValue(id, out Finger finger) || finger.Dead) return;
            float held = Time.unscaledTime - finger.Began;
            bool moved = (place - finger.Start).magnitude > Margin;
            if (!finger.Dragging && fingers.Count == 1 && moved && held >= Setting("Controles.MantenerSegundos"))
            {
                finger.Dragging = true;
                finger.Repeating = false;
                finger.Last = place;
                Held?.Invoke(true);
            }
            if (finger.Dragging) Dragged?.Invoke(finger.Last, place);
            else if (!moved && fingers.Count == 1 && held >= Setting("Controles.RepetirDesde")) { finger.Repeating = true; Repeated?.Invoke(place); }
            finger.Last = place;
        }

        private void End(int id, Vector2 place)
        {
            if (!fingers.TryGetValue(id, out Finger finger)) return;
            fingers.Remove(id);
            if (finger.Dragging) { Held?.Invoke(false); return; }
            if (finger.Dead || finger.Repeating) return;
            // Un toque rapido vale aunque el dedo resbale un poco.
            if ((place - finger.Start).magnitude <= Margin * 3f) Tapped?.Invoke(finger.Start);
        }

        private void Cancel(int id)
        {
            if (fingers.TryGetValue(id, out Finger finger) && finger.Dragging) Held?.Invoke(false);
            fingers.Remove(id);
        }

        /// Dos dedos solo son un pellizco si cambia la distancia entre ellos: tocar con los dos pulgares sigue siendo tocar.
        private void Pinch()
        {
            if (fingers.Count != 2) { pinch = 0f; return; }
            var pair = new List<Finger>(fingers.Values);
            float distance = (pair[0].Last - pair[1].Last).magnitude, start = (pair[0].Start - pair[1].Start).magnitude;
            if (!pair[0].Dead)
            {
                if (Mathf.Abs(distance - start) < Margin * 1.5f) return;
                foreach (Finger finger in pair)
                {
                    if (finger.Dragging) Held?.Invoke(false);
                    finger.Dragging = false;
                    finger.Dead = true;
                }
                pinch = distance;
                freshPinch = true;
                return;
            }
            if (pinch > 1f && distance > 1f) { Pinched?.Invoke(pinch / distance, freshPinch); freshPinch = false; }
            pinch = distance;
        }

        private static float Margin => Mathf.Max(4f, Screen.width * Setting("Controles.MargenToque"));
        private static float Setting(string id) => (float)Sheet.Setting(id);

        private static readonly List<RaycastResult> Results = new List<RaycastResult>();

        private static bool OverUi(Vector2 place)
        {
            if (EventSystem.current == null) return false;
            Results.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = place }, Results);
            return Results.Count > 0;
        }

        private void OnApplicationFocus(bool focus) { if (!focus) { fingers.Clear(); Held?.Invoke(false); } }
    }
}
