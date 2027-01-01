using CubyCuby.Core;
using UnityEngine;

namespace CubyCuby
{
    /// Marco encendido alrededor del tono que toca (el mismo que nombra la barra de arriba).
    /// Al terminar un tono, viaja hasta el siguiente y toma su tamano.
    public class ToneFrame : MonoBehaviour
    {
        private const float Height = 0.44f;        // justo por encima de los pulsadores
        private const float Thinnest = 0.24f;      // la linea cabe entre dos pulsadores
        private const float Pixels = 0.0034f;      // grosor minimo, en partes del alto de la pantalla
        private const float TravelSeconds = 0.6f;

        private readonly Vector3[] corners = new Vector3[8];
        private Mesh mesh;
        private Material material;
        private MeshRenderer body;
        private FaceView face;
        private Tone tone;
        private Rect from, now;
        private float left;

        public static ToneFrame Create(Transform parent)
        {
            var go = new GameObject("Marco del tono", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            var frame = go.AddComponent<ToneFrame>();
            frame.mesh = new Mesh { name = "Marco" };
            frame.mesh.MarkDynamic();
            frame.mesh.vertices = frame.corners;
            // Un anillo entre el rectangulo de fuera (0-3) y el de dentro (4-7): el centro del tono no se pinta.
            frame.mesh.triangles = new[] { 0, 4, 1, 1, 4, 5, 1, 5, 2, 2, 5, 6, 2, 6, 3, 3, 6, 7, 3, 7, 0, 0, 7, 4 };
            go.GetComponent<MeshFilter>().sharedMesh = frame.mesh;
            frame.material = new Material(Resources.Load<Shader>("Shaders/Borde"));
            frame.body = go.GetComponent<MeshRenderer>();
            frame.body.sharedMaterial = frame.material;
            return frame;
        }

        /// screen: lo que mide el alto de la pantalla, en pulsadores, a la distancia de la camara.
        public void Follow(FaceView target, bool open, float screen)
        {
            Tone next = open ? target.Face.Next() : null;
            body.enabled = next != null;
            if (next == null) { face = null; return; }

            if (face != target || next != tone)
            {
                bool travel = face == target;
                from = now;
                left = travel ? 1f : 0f;
                if (!travel) transform.SetParent(target.transform, false);
                face = target;
                tone = next;
                material.SetColor("_Color", Glow(FaceView.Parse(target.Face.Color)));
            }
            left = Mathf.MoveTowards(left, 0f, Time.deltaTime / TravelSeconds);
            float part = Mathf.SmoothStep(0f, 1f, 1f - left);
            now = new Rect(Mathf.Lerp(from.x, next.X, part), Mathf.Lerp(from.y, next.Y, part), Mathf.Lerp(from.width, next.Width, part), Mathf.Lerp(from.height, next.Height, part));

            float line = Mathf.Max(Thinnest, screen * Pixels), halo = line * 9.5f, half = target.Face.Side * 0.5f;
            // En la orilla de la cara, la linea va un poco hacia dentro: si no, el tubo la taparia.
            float margin = line * 0.6f, end = target.Face.Side - margin;
            Rect seen = Rect.MinMaxRect(Mathf.Max(now.xMin, margin), Mathf.Max(now.yMin, margin), Mathf.Min(now.xMax, end), Mathf.Min(now.yMax, end));
            transform.localPosition = new Vector3(seen.center.x - half, seen.center.y - half, -Height);
            float w = seen.width * 0.5f, h = seen.height * 0.5f, iw = Mathf.Max(0f, w - halo), ih = Mathf.Max(0f, h - halo);
            w += halo;
            h += halo;
            Set(0, w, h);
            Set(4, iw, ih);
            mesh.vertices = corners;
            mesh.RecalculateBounds();
            material.SetVector("_Size", new Vector4(seen.width, seen.height, 0f, 0f));
            material.SetFloat("_Line", line);
        }

        private void Set(int first, float w, float h)
        {
            corners[first] = new Vector3(-w, -h);
            corners[first + 1] = new Vector3(w, -h);
            corners[first + 2] = new Vector3(w, h);
            corners[first + 3] = new Vector3(-w, h);
        }

        /// El color contrario al de la cara, para que se distinga en todas.
        private static Color Glow(Color face)
        {
            Color.RGBToHSV(face, out float hue, out _, out _);
            return Color.HSVToRGB(Mathf.Repeat(hue + 0.5f, 1f), 0.95f, 1f);
        }

        private void OnDestroy() { Destroy(mesh); Destroy(material); }
    }
}
