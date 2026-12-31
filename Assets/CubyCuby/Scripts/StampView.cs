using System.Collections.Generic;
using System.Globalization;
using CubyCuby.Core;
using UnityEngine;

namespace CubyCuby
{
    /// Los sellos que caen sobre la cara. Cada uno baja, aplasta, y se va.
    public class StampView : MonoBehaviour
    {
        private const float Fall = 0.07f, Stay = 0.06f, Leave = 0.2f;

        private class Drop { public Transform Body; public string Model; public FaceView Face; public Vector2 Center; public float Side, Start; public bool Spin, Landed; }

        private readonly List<Drop> drops = new List<Drop>();
        private readonly Dictionary<string, Stack<Transform>> pool = new Dictionary<string, Stack<Transform>>();

        /// Ha tocado la cara: para la sacudida y el sonido.
        public event System.Action<float> Landed;

        /// Sombra del ultimo sello, en el formato del shader de la cara: centro, tamano y fuerza.
        public Vector4 Shadow { get; private set; } = new Vector4(0f, 0f, 1f, 0f);

        public void Add(FaceView face, int x, int y, int side, string shape, string model, float delay, bool spin)
        {
            if (side < 2) return;   // el dedo no tiene modelo: se ve el propio pulsador
            Transform body = Take(model, shape);
            body.SetParent(face.transform, false);
            body.gameObject.SetActive(false);
            drops.Add(new Drop { Body = body, Model = model, Face = face, Center = new Vector2(x + side * 0.5f, y + side * 0.5f), Side = side, Start = Time.time + delay, Spin = spin });
        }

        private Transform Take(string model, string shape)
        {
            if (pool.TryGetValue(model, out Stack<Transform> free) && free.Count > 0) return free.Pop();
            var prefab = Resources.Load<GameObject>("Models/Sello_" + model);
            if (prefab == null) throw new MissingReferenceException("Falta el modelo Models/Sello_" + model);
            var holder = new GameObject("Sello " + model).transform;
            var source = prefab.GetComponentInChildren<MeshFilter>();
            var body = new GameObject("Modelo", typeof(MeshFilter), typeof(MeshRenderer));
            body.transform.SetParent(holder, false);
            Mesh mesh = source.sharedMesh;
            body.GetComponent<MeshFilter>().sharedMesh = mesh;

            // El color de cada material va en su nombre (C_FFC629), para que no dependa de como lo importe Unity.
            Material[] named = source.GetComponent<MeshRenderer>().sharedMaterials;
            var skins = new Material[named.Length];
            for (int i = 0; i < named.Length; i++) skins[i] = CubeView.Plastic(NameColor(named[i]), 0.5f);
            body.GetComponent<MeshRenderer>().sharedMaterials = skins;

            Fit(body.transform, mesh, shape);
            return holder;
        }

        private static Color NameColor(Material material)
        {
            string name = material != null ? material.name : "";
            int at = name.IndexOf("C_", System.StringComparison.Ordinal);
            return at >= 0 && name.Length >= at + 8 && int.TryParse(name.Substring(at + 2, 6), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _)
                ? FaceView.Parse("#" + name.Substring(at + 2, 6)) : new Color(1f, 0.78f, 0.16f);
        }

        /// Deja el modelo con lado 1, apoyado en la cara y girado como la silueta que hunde.
        private static void Fit(Transform body, Mesh mesh, string shape)
        {
            var turns = new[] { Quaternion.LookRotation(Vector3.down, Vector3.back), Quaternion.LookRotation(Vector3.up, Vector3.back) };
            Bounds bounds = mesh.bounds;
            float scale = (float)Shape.Width(shape) * 1.03f / bounds.size.x;   // la costura sobresale un poco de la silueta
            Quaternion best = turns[0];
            int most = -1;
            foreach (Quaternion turn in turns)
            {
                int inside = 0;
                foreach (Vector3 point in mesh.vertices)
                {
                    Vector3 placed = turn * (point * scale);
                    if (Shape.Inside(shape, placed.x * 0.97f, placed.y * 0.97f)) inside++;
                }
                if (inside <= most) continue;
                most = inside;
                best = turn;
            }
            body.localRotation = best;
            body.localScale = Vector3.one * scale * 0.5f;
            body.localPosition = new Vector3(0f, 0f, bounds.min.y * scale * 0.5f);
        }

        private void Update()
        {
            float now = Time.time;
            Shadow = new Vector4(Shadow.x, Shadow.y, Shadow.z, Mathf.MoveTowards(Shadow.w, 0f, Time.deltaTime * 3f));
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                Drop drop = drops[i];
                float time = now - drop.Start;
                if (time < 0f) continue;
                if (!drop.Body.gameObject.activeSelf) drop.Body.gameObject.SetActive(true);
                float stay = drop.Spin ? 0.42f : Stay, height, size = 1f, squash = 1f, turn = 0f;
                Vector2 center = drop.Center;
                if (time < Fall) height = (1f - time / Fall) * (1f - time / Fall) * (drop.Side * 0.7f + 2f);
                else if (time < Fall + stay)
                {
                    height = 0f;
                    float part = (time - Fall) / stay;
                    squash = drop.Spin ? 1f : 1f - 0.35f * Mathf.Sin(part * Mathf.PI);
                    if (drop.Spin)
                    {
                        turn = part * 360f;
                        center += (Vector2)(Quaternion.Euler(0f, 0f, turn - 180f) * Vector3.right) * drop.Side * 0.6f;
                    }
                    if (!drop.Landed) { drop.Landed = true; Landed?.Invoke(drop.Side); }
                }
                else
                {
                    float part = (time - Fall - stay) / Leave;
                    if (part >= 1f)
                    {
                        drop.Body.gameObject.SetActive(false);
                        if (!pool.TryGetValue(drop.Model, out Stack<Transform> free)) pool[drop.Model] = free = new Stack<Transform>();
                        free.Push(drop.Body);
                        drops.RemoveAt(i);
                        continue;
                    }
                    height = part * (drop.Side * 0.8f + 2f);
                    size = 1f - part * part;
                }
                float half = drop.Face.Face.Side * 0.5f;
                drop.Body.localPosition = new Vector3(center.x - half, center.y - half, -height - 0.05f);
                drop.Body.localRotation = Quaternion.Euler(0f, 0f, turn);
                drop.Body.localScale = new Vector3(drop.Side * size, drop.Side * size, drop.Side * size * squash);
                Shadow = new Vector4(center.x, center.y, drop.Side * (1.1f + height / drop.Side * 0.5f), 0.4f * size / (1f + height / drop.Side));
            }
        }
    }
}
