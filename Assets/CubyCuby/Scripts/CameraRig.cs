using CubyCuby.Core;
using UnityEngine;

namespace CubyCuby
{
    /// Dos vistas: cerca de una cara (arrastrar desplaza) y el cubo entero (arrastrar lo gira). El viaje entre ambas es continuo.
    public class CameraRig : MonoBehaviour
    {
        private const float FieldOfView = 38f, Tilt = 24f;

        public Camera Camera { get; private set; }
        public FaceView Face { get; private set; }
        public Vector2 Focus { get; private set; }
        /// Pulsadores a lo ancho de la pantalla en la vista cercana.
        public float Width { get; private set; } = 9f;
        public bool Whole { get; private set; }
        public bool Settled => Mathf.Approximately(blend, Whole ? 1f : 0f);

        private static readonly int LightId = Shader.PropertyToID("_CubyCubyLight");

        private CubeView cube;
        private Quaternion orbit = Quaternion.identity;
        private float blend, zoom = 1f, baseWidth = 9f, shake;
        private Vector2 slide, spin;   // inercia: pulsadores por segundo y grados por segundo
        private Vector2? travel;       // a donde va el encuadre al pedir el siguiente tono
        private bool held;

        public void Init(CubeView view, FaceView face, Vector2 focus)
        {
            cube = view;
            Face = face;
            Focus = focus;
            Camera = GetComponent<Camera>();
            Camera.orthographic = false;
            Camera.fieldOfView = FieldOfView;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color32(164, 214, 245, 255);
        }

        /// Encuadre normal segun el sello: que quepan varios a lo ancho.
        public void Frame(int stampSide, bool jump)
        {
            baseWidth = Mathf.Max((float)Sheet.Setting("Camara.PulsadoresMinimo"), stampSide * (float)Sheet.Setting("Camara.SellosEnPantalla"));
            if (jump) Width = baseWidth * zoom;
        }

        // ---------- Gestos ----------

        public void Hold(bool on) { held = on; if (on) { slide = Vector2.zero; spin = Vector2.zero; travel = null; } }

        public void Drag(Vector2 from, Vector2 to)
        {
            if (!Settled) return;
            float step = Mathf.Max(Time.deltaTime, 0.001f);
            if (Whole)
            {
                Vector2 degrees = (to - from) / Screen.width * (float)Sheet.Setting("Controles.GiroPorPantalla");
                Spin(degrees);
                spin = Vector2.Lerp(spin, degrees / step, 0.4f);
                return;
            }
            if (!Face.Raycast(Camera.ScreenPointToRay(from), out Vector2 a) || !Face.Raycast(Camera.ScreenPointToRay(to), out Vector2 b)) return;
            Move(a - b);
            slide = Vector2.Lerp(slide, (a - b) / step, 0.4f);
        }

        private void Spin(Vector2 degrees) =>
            orbit = orbit * Quaternion.AngleAxis(degrees.x, Vector3.up) * Quaternion.AngleAxis(-degrees.y, Vector3.right);

        private void Move(Vector2 cells) => Focus = new Vector2(Mathf.Clamp(Focus.x + cells.x, 0f, Face.Face.Side), Mathf.Clamp(Focus.y + cells.y, 0f, Face.Face.Side));

        /// ratio menor que 1: los dedos se separan (acercar). Pasado el limite de alejar, salta al cubo entero.
        public void Pinch(float ratio)
        {
            if (!Settled) return;
            if (Whole) { if (ratio < 0.985f) Enter(Facing(), null); return; }
            float most = (float)Sheet.Setting("Camara.ZoomAlejar");
            zoom = Mathf.Max(zoom * ratio, 1f / (float)Sheet.Setting("Camara.ZoomAcercar"));
            if (zoom <= most * 1.12f) return;
            zoom = most;
            ShowWhole();
        }

        public void ShowWhole()
        {
            if (Whole) return;
            Whole = true;
            orbit = Quaternion.LookRotation(-Face.Outwards, Face.transform.up) * Quaternion.Euler(16f, 22f, 0f);
            spin = Vector2.zero;
        }

        public void Enter(FaceView face, Vector2? focus)
        {
            if (focus.HasValue) Focus = focus.Value;
            else if (face != Face) Focus = Center(face);
            Face = face;
            Whole = false;
            slide = Vector2.zero;
            travel = null;
        }

        public static Vector2 Center(FaceView face)
        {
            Tone tone = face.Face.Next();
            return tone == null ? Vector2.one * face.Face.Side * 0.5f : new Vector2(tone.X + Mathf.Min(tone.Width, 40) * 0.5f, tone.Y + Mathf.Min(tone.Height, 40) * 0.5f);
        }

        public void TravelTo(Vector2 focus) { travel = focus; slide = Vector2.zero; }

        public void Shake(float amount) => shake = Mathf.Max(shake, amount);

        /// La cara abierta que mas de frente se ve.
        private FaceView Facing()
        {
            FaceView best = Face;
            float most = -2f;
            foreach (FaceView face in cube.Faces)
            {
                if (!face.gameObject.activeInHierarchy) continue;
                float facing = Vector3.Dot(face.Outwards, -transform.forward);
                if (facing > most) { most = facing; best = face; }
            }
            return best;
        }

        // ---------- Encuadre ----------

        private void LateUpdate()
        {
            if (cube == null) return;
            float delta = Time.deltaTime, inertia = Mathf.Max(0.01f, (float)Sheet.Setting("Controles.Inercia"));
            if (!held)
            {
                if (Whole) Spin(spin * delta); else Move(slide * delta);
                float keep = Mathf.Exp(-delta * 4f / inertia);
                spin *= keep;
                slide *= keep;
            }
            if (travel.HasValue)
            {
                Focus = Vector2.Lerp(Focus, travel.Value, 1f - Mathf.Exp(-delta * 7f));
                if ((Focus - travel.Value).sqrMagnitude < 0.05f) travel = null;
            }
            Width = Mathf.Lerp(Width, baseWidth * zoom, 1f - Mathf.Exp(-delta * 8f));
            blend = Mathf.MoveTowards(blend, Whole ? 1f : 0f, delta / Mathf.Max(0.05f, (float)Sheet.Setting("Camara.SaltoSegundos")));

            float half = Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad) * Mathf.Max(0.2f, Camera.aspect);
            float closeDistance = Width * 0.5f / half, wholeDistance = cube.Size * 0.88f / Mathf.Min(half, Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad) * 0.75f);
            Vector3 up = Face.transform.up, point = Face.WorldPoint(Focus);
            // Junto al borde de abajo se mira de frente: si no, el tubo taparia los pulsadores.
            float angle = Tilt * Mathf.SmoothStep(0f, 1f, Focus.y / 60f) * Mathf.Deg2Rad;
            Vector3 closePlace = point + (Face.Outwards * Mathf.Cos(angle) - up * Mathf.Sin(angle)) * closeDistance;
            Quaternion closeTurn = Quaternion.LookRotation(point - closePlace, up);

            // La distancia crece de forma geometrica: si no, el viaje se ve como un salto al principio.
            float eased = Mathf.SmoothStep(0f, 1f, blend), distance = closeDistance * Mathf.Pow(wholeDistance / closeDistance, eased);
            float part = Mathf.InverseLerp(closeDistance, wholeDistance, distance);
            transform.SetPositionAndRotation(Vector3.Lerp(closePlace, orbit * Vector3.back * wholeDistance, part), Quaternion.Slerp(closeTurn, orbit, part));

            if (shake > 0.001f)
            {
                shake *= Mathf.Exp(-delta * 9f);
                transform.position += (transform.right * (Mathf.PerlinNoise(Time.time * 31f, 0f) - 0.5f) + transform.up * (Mathf.PerlinNoise(0f, Time.time * 31f) - 0.5f)) * shake * distance * 0.05f;
            }
            Camera.nearClipPlane = Mathf.Max(0.3f, distance * 0.08f);
            Camera.farClipPlane = distance * 2f + cube.Size * 3f;
            Shader.SetGlobalVector(LightId, (-transform.forward * 0.75f + transform.up * 0.75f - transform.right * 0.45f).normalized);
        }

        /// Cuanto se ve la vista cercana: 0 en el cubo entero.
        public float Closeness => 1f - blend;
    }
}
