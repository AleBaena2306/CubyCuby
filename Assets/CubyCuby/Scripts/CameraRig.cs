using CubyCuby.Core;
using UnityEngine;

namespace CubyCuby
{
    /// Dos vistas: cerca de una cara (arrastrar desplaza) y el cubo entero (arrastrar lo gira). El viaje entre ambas es continuo.
    public class CameraRig : MonoBehaviour
    {
        private const float FieldOfView = 38f, Tilt = 24f;
        /// Forma de un movil en vertical. En pantallas mas anchas se ve lo mismo de alto que en el movil, y mas por los lados.
        public const float Phone = 9f / 16f;

        public Camera Camera { get; private set; }
        public FaceView Face { get; private set; }
        public Vector2 Focus { get; private set; }
        /// Pulsadores a lo ancho de un movil en vertical en la vista cercana.
        public float Width { get; private set; } = 14f;
        public bool Whole { get; private set; }
        public bool Settled => Mathf.Approximately(blend, Whole ? 1f : 0f);

        private static readonly int LightId = Shader.PropertyToID("_CubyCubyLight");

        private CubeView cube;
        private Quaternion orbit = Quaternion.identity;
        private float blend, zoom = 1f, baseWidth = 14f, shake, push = 1f;
        private Vector2 slide, spin;   // inercia: pulsadores por segundo y grados por segundo
        private Vector2? travel;       // a donde va el encuadre al pedir el siguiente tono
        private bool held, leaving;   // leaving: este gesto ha empezado ya en el tope de alejar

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
            zoom = Mathf.Min(zoom, Most);
            if (jump) Width = Normal * zoom;
        }

        /// Con esto cabe la cara entera a lo ancho o a lo alto, lo que antes se llene.
        private float WholeFace => Face.Face.Side * 1.1f / Mathf.Clamp(Camera.aspect / Phone, 1f, 1f / Phone);
        private float Normal => Mathf.Min(baseWidth, WholeFace / 1.5f);
        private float Most => Mathf.Min((float)Sheet.Setting("Camara.ZoomAlejar"), WholeFace / Normal);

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

        /// ratio menor que 1: los dedos se separan (acercar). Al llegar al tope de alejar se para:
        /// para salir al cubo entero hay que soltar y volver a alejar.
        public void Pinch(float ratio, bool fresh)
        {
            if (fresh) { leaving = Settled && !Whole && AtMost; push = 1f; }
            if (!Settled) return;
            if (Whole)
            {
                if (ratio > 0.985f) return;
                Enter(Facing(), null);
                zoom = Most;
                Width = Normal * zoom;
                return;
            }
            zoom = Mathf.Clamp(zoom * ratio, 1f / (float)Sheet.Setting("Camara.ZoomAcercar"), Most);
            push = AtMost ? Mathf.Max(1f, push * ratio) : 1f;
            if (leaving && push > 1.1f) { leaving = false; ShowWhole(); }
        }

        private bool AtMost => zoom >= Most * 0.995f;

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
            // Al volver tocando una cara no se queda en el tope de alejar: se entra con el zoom normal.
            if (Whole && AtMost) { zoom = 1f; if (Settled) Width = Normal; }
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
            Width = Mathf.Lerp(Width, Normal * zoom, 1f - Mathf.Exp(-delta * 8f));
            blend = Mathf.MoveTowards(blend, Whole ? 1f : 0f, delta / Mathf.Max(0.05f, (float)Sheet.Setting("Camara.SaltoSegundos")));

            float half = Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad), aspect = Mathf.Max(0.2f, Camera.aspect);
            float closeDistance = Width * 0.5f / (half * Mathf.Min(aspect, Phone)), wholeDistance = cube.Size * 0.88f / (half * Mathf.Min(aspect, 0.75f));
            Vector3 up = Face.transform.up, point = Face.WorldPoint(Focus);
            // Junto al borde de abajo se mira de frente: si no, el tubo taparia los pulsadores.
            float angle = Tilt * Mathf.SmoothStep(0f, 1f, Focus.y / 60f) * Mathf.Deg2Rad;
            Vector3 closePlace = point + (Face.Outwards * Mathf.Cos(angle) - up * Mathf.Sin(angle)) * closeDistance;
            Quaternion closeTurn = Quaternion.LookRotation(point - closePlace, up);

            // La distancia crece de forma geometrica: si no, el viaje se ve como un salto al principio.
            float eased = Mathf.SmoothStep(0f, 1f, blend), distance = closeDistance * Mathf.Pow(wholeDistance / closeDistance, eased);
            float part = Mathf.InverseLerp(closeDistance, wholeDistance, distance);
            ScreenHeight = 2f * half * distance;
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

        /// Pulsadores que caben en el alto de la pantalla.
        public float ScreenHeight { get; private set; } = 25f;

        /// Cuanto se ve la vista cercana: 0 en el cubo entero.
        public float Closeness => 1f - blend;
    }
}
