using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CubyCuby
{
    /// Piezas de interfaz, en vertical (1080×1920). Todos los textos van centrados y con autoajuste entre un minimo y un maximo.
    public static class Ui
    {
        public static readonly Color Ink = new Color32(43, 45, 82, 255), Paper = new Color32(255, 250, 240, 255), Soft = new Color32(228, 232, 245, 255);
        public static readonly Color Yellow = new Color32(255, 198, 41, 255), Green = new Color32(64, 201, 122, 255), Blue = new Color32(58, 150, 240, 255), Pink = new Color32(255, 92, 158, 255), Grey = new Color32(172, 178, 198, 255);

        private static Font font;
        public static Font Font => font != null ? font : font = Resources.Load<Font>("Fonts/Fredoka-SemiBold");

        public static Action Clicked;

        public static RectTransform CreateCanvas()
        {
            var go = new GameObject("Interfaz");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            var events = new GameObject("Eventos");
            events.AddComponent<EventSystem>();
            events.AddComponent<StandaloneInputModule>();
            var safe = Rect("Zona segura", go.transform);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();
            return safe;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rect, float margin = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * margin;
            rect.offsetMax = Vector2.one * -margin;
        }

        /// Coloca un elemento respecto a un punto de su contenedor (0-1), con ese mismo punto como pivote.
        public static T Place<T>(T element, float anchorX, float anchorY, float x, float y, float width, float height) where T : Component
        {
            var rect = (RectTransform)element.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(anchorX, anchorY);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return element;
        }

        /// Ocupa el ancho del contenedor, con margenes, pegado arriba (1) o abajo (0).
        public static T Across<T>(T element, float anchorY, float y, float left, float right, float height) where T : Component
        {
            var rect = (RectTransform)element.transform;
            rect.anchorMin = new Vector2(0f, anchorY);
            rect.anchorMax = new Vector2(1f, anchorY);
            rect.pivot = new Vector2(0.5f, anchorY);
            rect.offsetMin = new Vector2(left, 0f);
            rect.offsetMax = new Vector2(-right, 0f);
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
            return element;
        }

        public static Image Picture(Transform parent, Sprite sprite, Color color, bool touch = false)
        {
            var image = Rect("Imagen", parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = touch;
            if (sprite != null && sprite.border.sqrMagnitude > 0f) image.type = Image.Type.Sliced;
            return image;
        }

        /// Panel redondeado con un borde inferior mas oscuro, como una pieza hinchada.
        public static Image Panel(Transform parent, Color color, bool touch = false) => Picture(parent, Shapes.Puffy, color, touch);

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var label = Rect("Texto", parent).gameObject.AddComponent<Text>();
            label.font = Font;
            label.text = text;
            label.color = color;
            label.alignment = align;
            label.raycastTarget = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 18;
            label.resizeTextMaxSize = size;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        public static Button Button(Transform parent, string text, int size, Color color, Color textColor, Action action, out Text label)
        {
            Image image = Panel(parent, color, true);
            var button = image.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.disabledColor = new Color(0.8f, 0.8f, 0.84f, 1f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.9f, 1f);
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => { Clicked?.Invoke(); action(); });
            image.gameObject.AddComponent<PressScale>();
            label = Label(image.transform, text, size, textColor);
            Stretch(label.rectTransform, 14f);
            label.rectTransform.offsetMin = new Vector2(14f, 22f);   // el centro de la pieza queda por encima de su borde oscuro
            return button;
        }

        /// Barra redondeada; se rellena con Fill.
        public static RectTransform Bar(Transform parent, Color back, Color color, out RectTransform frame)
        {
            Image outside = Picture(parent, Shapes.Round, back);
            frame = outside.rectTransform;
            var mask = outside.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            Image inside = Picture(outside.transform, Shapes.Round, color);
            RectTransform rect = inside.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0f, 1f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static void Fill(RectTransform bar, float part) => bar.anchorMax = new Vector2(Mathf.Clamp01(part), 1f);
    }

    /// Formas de la interfaz, dibujadas por codigo una vez.
    public static class Shapes
    {
        private const int Size = 128, Radius = 44, Lip = 12;
        private static Sprite round, puffy, circle, glow, gear;

        public static Sprite Round => round != null ? round : round = Draw(0, Radius);
        public static Sprite Puffy => puffy != null ? puffy : puffy = Draw(Lip, Radius);
        public static Sprite Circle => circle != null ? circle : circle = Draw(0, Size / 2);

        /// Rueda dentada de las opciones.
        public static Sprite Gear
        {
            get
            {
                if (gear != null) return gear;
                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float u = x + 0.5f - size * 0.5f, v = y + 0.5f - size * 0.5f, far = Mathf.Sqrt(u * u + v * v);
                        float tooth = Mathf.SmoothStep(0f, 1f, Mathf.Cos(Mathf.Atan2(v, u) * 8f) * 2.2f + 0.5f);
                        float cover = Mathf.Clamp01(Mathf.Lerp(46f, 61f, tooth) - far + 0.5f) * Mathf.Clamp01(far - 20f + 0.5f);
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)(cover * 255f));
                    }
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                return gear = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, 100f);
            }
        }

        /// Transparente en el centro y opaco en los bordes: para tenir la orilla de la pantalla.
        public static Sprite Glow
        {
            get
            {
                if (glow != null) return glow;
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float u = Mathf.Abs((x + 0.5f) / size * 2f - 1f), v = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                        float edge = 1f - (1f - Mathf.Pow(u, 5f)) * (1f - Mathf.Pow(v, 7f));
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)(edge * 255f));
                    }
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                return glow = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, 100f);
            }
        }

        private static Sprite Draw(int lip, int radius)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float whole = Cover(x + 0.5f, y + 0.5f, 0f, radius), front = lip == 0 ? 1f : Cover(x + 0.5f, y + 0.5f, lip, radius);
                    float light = Mathf.Lerp(0.78f, 1f, front);
                    if (lip > 0 && front > 0.99f && y > Size - 14) light = 1f;
                    byte shade = (byte)(light * 255f);
                    pixels[y * Size + x] = new Color32(shade, shade, shade, (byte)(whole * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            float edge = radius >= Size / 2 ? 0f : radius + 2f;
            return Sprite.Create(texture, new Rect(0f, 0f, Size, Size), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, new Vector4(edge, edge + (edge > 0f ? lip : 0f), edge, edge));
        }

        /// Cuanto cubre un pixel un rectangulo redondeado que empieza en «from» por abajo.
        private static float Cover(float x, float y, float from, float radius)
        {
            float half = Size * 0.5f, height = (Size - from) * 0.5f, middle = from + height;
            float r = Mathf.Min(radius, height);
            float dx = Mathf.Max(0f, Mathf.Abs(x - half) - (half - r)), dy = Mathf.Max(0f, Mathf.Abs(y - middle) - (height - r));
            return Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
        }
    }

    /// Mantiene la interfaz fuera del notch y de las esquinas redondeadas.
    public class SafeArea : MonoBehaviour
    {
        private Rect applied;

        private void Update()
        {
            Rect safe = Screen.safeArea;
            if (safe == applied || Screen.width <= 0 || Screen.height <= 0) return;
            applied = safe;
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            rect.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }

    /// Los botones ceden un poco al pulsarlos y vuelven con rebote.
    public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private float target = 1f, speed;
        public void OnPointerDown(PointerEventData data) => target = 0.92f;
        public void OnPointerUp(PointerEventData data) => target = 1f;
        public void Kick() => speed += 2.2f;
        private void OnDisable() { target = 1f; speed = 0f; transform.localScale = Vector3.one; }

        private void Update()
        {
            float delta = Mathf.Min(Time.unscaledDeltaTime, 0.033f), scale = transform.localScale.x;
            speed += ((target - scale) * 420f - speed * 22f) * delta;
            transform.localScale = Vector3.one * (scale + speed * delta);
        }
    }
}
