using System.Collections.Generic;
using CubyCuby.Core;
using UnityEngine;

namespace CubyCuby
{
    /// Dibuja una cara: un plano con tres texturas de un punto por pulsador (tono, cojin y cuanto esta hundido).
    /// Unidades: un pulsador = 1. En su espacio, x va a la derecha, y hacia arriba y z hacia dentro del cubo.
    public class FaceView : MonoBehaviour
    {
        private const float SinkSeconds = 0.09f;
        private const float QuiltSize = 9f;      // pulsadores por cojin, mas o menos
        private const float PartSunk = 0.75f;    // hasta donde baja uno que aun aguanta golpes

        private struct Move { public int Cell; public float Start, From, To; }

        public Face Face { get; private set; }
        public Vector3 Outwards => -transform.forward;

        private static readonly int StateId = Shader.PropertyToID("_State"), LockedId = Shader.PropertyToID("_Locked"), CapsId = Shader.PropertyToID("_Caps"), ShadowId = Shader.PropertyToID("_Shadow");

        private readonly List<Move> moves = new List<Move>();
        private Texture2D tones, quilt, state;
        private Color32[] toneColors;
        private byte[] shown;
        private Material material;
        private bool dirty;

        public static FaceView Create(Face face, Transform parent, Vector3 outwards, Vector3 up, float distance)
        {
            var go = new GameObject("Cara " + face.Id, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = outwards * distance;
            go.transform.localRotation = Quaternion.LookRotation(-outwards, up);
            var view = go.AddComponent<FaceView>();
            view.Build(face);
            return view;
        }

        private void Build(Face face)
        {
            Face = face;
            int side = face.Side;
            float half = side * 0.5f;
            var mesh = new Mesh { name = "Cara" };
            mesh.vertices = new[] { new Vector3(-half, -half), new Vector3(half, -half), new Vector3(half, half), new Vector3(-half, half) };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = mesh;

            toneColors = new Color32[face.Total];
            var cushions = new Color32[face.Total];
            foreach (Tone tone in face.Tones)
            {
                Color32 color = Parse(tone.Color);
                color.a = tone.Rewarded ? (byte)255 : (byte)0;
                int[] across = Seams(tone.Width), along = Seams(tone.Height);
                for (int y = 0; y < tone.Height; y++)
                    for (int x = 0; x < tone.Width; x++)
                    {
                        int cell = (tone.Y + y) * side + tone.X + x, a = Before(across, x), b = Before(along, y);
                        toneColors[cell] = color;
                        cushions[cell] = new Color32((byte)(x - across[a]), (byte)(y - along[b]), (byte)(across[a + 1] - across[a]), (byte)(along[b + 1] - along[b]));
                    }
            }
            tones = Make(TextureFormat.RGBA32, false);
            tones.SetPixels32(toneColors);
            tones.Apply(false);
            quilt = Make(TextureFormat.RGBA32, true);
            quilt.SetPixels32(cushions);
            quilt.Apply(false);
            state = Make(TextureFormat.R8, true);
            shown = new byte[face.Total];
            Refresh();

            material = new Material(Resources.Load<Shader>("Shaders/Cara"));
            material.SetTexture("_Tones", tones);
            material.SetTexture("_Quilt", quilt);
            material.SetTexture(StateId, state);
            material.SetFloat("_Side", side);
            GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private Texture2D Make(TextureFormat format, bool linear) =>
            new Texture2D(Face.Side, Face.Side, format, false, linear) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        public static Color Parse(string html) => ColorUtility.TryParseHtmlString(html, out Color color) ? color : Color.magenta;

        /// Costuras de un tono, siempre entre dos pulsadores.
        private static int[] Seams(int length)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(length / QuiltSize));
            var seams = new int[count + 1];
            for (int i = 0; i <= count; i++) seams[i] = Mathf.RoundToInt(i * length / (float)count);
            return seams;
        }

        private static int Before(int[] seams, int at) { int i = 0; while (seams[i + 1] <= at) i++; return i; }

        /// Lee el estado de las reglas de golpe, sin animar.
        public void Refresh()
        {
            moves.Clear();
            for (int i = 0; i < shown.Length; i++) shown[i] = (byte)(Target(i) * 255f);
            dirty = true;
        }

        private float Target(int cell) => Face.Health[cell] <= 0f ? 1f : PartSunk * (1f - Mathf.Clamp01(Face.Health[cell] / (float)Face.Hardness));

        public void Sink(int cell, float delay) => moves.Add(new Move { Cell = cell, Start = Time.time + delay, From = -1f, To = Target(cell) });

        public void MarkDone(Tone tone)
        {
            for (int y = tone.Y; y < tone.Y + tone.Height; y++)
                for (int x = tone.X; x < tone.X + tone.Width; x++) toneColors[y * Face.Side + x].a = 255;
            tones.SetPixels32(toneColors);
            tones.Apply(false);
        }

        public void ShowLocked(bool locked) => material.SetFloat(LockedId, locked ? 1f : 0f);
        public void HideDrawnCaps(bool hide) => material.SetFloat(CapsId, hide ? 1f : 0f);
        public void ShowShadow(Vector4 shadow) => material.SetVector(ShadowId, shadow);
        public Texture Tones => tones;
        public Texture State => state;

        private void Update()
        {
            float now = Time.time;
            for (int i = moves.Count - 1; i >= 0; i--)
            {
                Move move = moves[i];
                if (now < move.Start) continue;
                if (move.From < 0f) { move.From = shown[move.Cell] / 255f; moves[i] = move; }
                float part = Mathf.Clamp01((now - move.Start) / SinkSeconds);
                shown[move.Cell] = (byte)(Mathf.Max(move.From, Mathf.Lerp(move.From, move.To, part * part)) * 255f);
                dirty = true;
                if (part < 1f) continue;
                moves[i] = moves[moves.Count - 1];
                moves.RemoveAt(moves.Count - 1);
            }
            if (!dirty) return;
            dirty = false;
            state.SetPixelData(shown, 0);
            state.Apply(false);
        }

        /// Celda (con decimales) que toca un rayo; false si no da en el plano de la cara.
        public bool Raycast(Ray ray, out Vector2 cell)
        {
            cell = default;
            if (!new Plane(Outwards, transform.position).Raycast(ray, out float distance)) return false;
            Vector3 local = transform.InverseTransformPoint(ray.GetPoint(distance));
            cell = new Vector2(local.x + Face.Side * 0.5f, local.y + Face.Side * 0.5f);
            return Vector3.Dot(ray.direction, Outwards) < 0f;
        }

        public bool Contains(Vector2 cell) => cell.x >= 0f && cell.y >= 0f && cell.x < Face.Side && cell.y < Face.Side;

        public Vector3 WorldPoint(Vector2 cell, float height = 0f) =>
            transform.TransformPoint(cell.x - Face.Side * 0.5f, cell.y - Face.Side * 0.5f, -height);

        private void OnDestroy()
        {
            Destroy(tones); Destroy(quilt); Destroy(state); Destroy(material);
        }
    }
}
