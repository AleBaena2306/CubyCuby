using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CubyCuby
{
    /// Los pulsadores en 3D que hay alrededor de donde mira la camara: dos mallas (cerca y lejos) que se mueven de celda en celda.
    /// Mas lejos no hace falta: la cara ya los dibuja casi iguales.
    public class CapsGrid : MonoBehaviour
    {
        private const float NearWidth = 15f, FarWidth = 26f;   // pulsadores a lo ancho de un movil en vertical (CameraRig.Width)
        private const float ModelWidth = 0.72f;

        private struct Level { public MeshRenderer Renderer; public Material Material; public Vector2Int Size; }

        private Level near, far;
        private FaceView face;
        private float aspect, seenAspect, seenSince;

        public static CapsGrid Create(Transform parent)
        {
            var grid = new GameObject("Pulsadores 3D").AddComponent<CapsGrid>();
            grid.transform.SetParent(parent, false);
            return grid;
        }

        /// Las mallas cubren la pantalla con algo de margen; si cambia de forma (ventana, giro del movil), se rehacen.
        private void Fit(float screen)
        {
            if (Mathf.Abs(screen - seenAspect) > 0.01f) { seenAspect = screen; seenSince = Time.unscaledTime; }
            if (Mathf.Abs(screen - aspect) <= 0.01f || aspect > 0f && Time.unscaledTime - seenSince < 0.2f) return;
            aspect = screen;
            Remove(near);
            Remove(far);
            near = Make("Pulsador_cerca", Cells(NearWidth));
            far = Make("Pulsador_lejos", Cells(FarWidth));
            if (face != null) Dress();
        }

        private Vector2Int Cells(float width) => new Vector2Int(
            Mathf.CeilToInt(width * Mathf.Max(1f, aspect / CameraRig.Phone) * 1.35f) + 2,
            Mathf.CeilToInt(width / Mathf.Min(aspect, CameraRig.Phone) * 1.45f) + 2);

        private static void Remove(Level level)
        {
            if (level.Renderer == null) return;
            Destroy(level.Renderer.GetComponent<MeshFilter>().sharedMesh);
            Destroy(level.Material);
            Destroy(level.Renderer.gameObject);
        }

        private void Dress()
        {
            foreach (Level level in new[] { near, far })
            {
                level.Material.SetTexture("_Tones", face.Tones);
                level.Material.SetTexture("_State", face.State);
                level.Material.SetFloat("_Side", face.Face.Side);
            }
        }

        private Level Make(string model, Vector2Int size)
        {
            var prefab = Resources.Load<GameObject>("Models/" + model);
            if (prefab == null) throw new MissingReferenceException("Falta el modelo Models/" + model);
            Mesh source = prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
            Vector3[] points = source.vertices, normals = source.normals;
            int[] triangles = source.triangles;
            float scale = ModelWidth / source.bounds.size.x;
            int cells = size.x * size.y, count = points.Length;
            var vertices = new Vector3[cells * count];
            var directions = new Vector3[cells * count];
            var places = new Vector2[cells * count];
            var indices = new int[cells * triangles.Length];
            for (int cell = 0; cell < cells; cell++)
            {
                var place = new Vector2(cell % size.x, cell / size.x);
                for (int i = 0; i < count; i++)
                {
                    int at = cell * count + i;
                    // El modelo tiene la altura en y; en la cara, hacia fuera es -z.
                    vertices[at] = new Vector3(points[i].x, points[i].z, -points[i].y) * scale;
                    directions[at] = new Vector3(normals[i].x, normals[i].z, -normals[i].y);
                    places[at] = place;
                }
                for (int i = 0; i < triangles.Length; i++) indices[cell * triangles.Length + i] = cell * count + triangles[i];
            }
            var mesh = new Mesh { name = model + " x" + cells, indexFormat = IndexFormat.UInt32, vertices = vertices, normals = directions, uv = places };
            mesh.SetIndices(indices, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000f);   // el shader las coloca: que Unity no las descarte
            mesh.UploadMeshData(true);

            var go = new GameObject(model, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var material = new Material(Resources.Load<Shader>("Shaders/Pulsador"));
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.enabled = false;
            return new Level { Renderer = renderer, Material = material, Size = size };
        }

        /// width: CameraRig.Width. Con mas de los que caben en las mallas, se esconden.
        public void Follow(FaceView target, Vector2 focus, float width, float screen, Vector4 shadow)
        {
            Fit(screen);
            if (face != target)
            {
                if (face != null) face.HideDrawnCaps(false);
                face = target;
                transform.SetParent(target.transform, false);
                Dress();
            }
            bool useNear = width <= NearWidth, useFar = !useNear && width <= FarWidth;
            near.Renderer.enabled = useNear;
            far.Renderer.enabled = useFar;
            target.HideDrawnCaps(useNear || useFar);
            if (!useNear && !useFar) return;
            Level used = useNear ? near : far;
            // Con la camara inclinada se ve mas por arriba que por abajo.
            used.Material.SetVector("_Origin", new Vector4(Mathf.Floor(focus.x) - used.Size.x / 2, Mathf.Floor(focus.y) - Mathf.Floor(used.Size.y * 0.44f), 0f, 0f));
            used.Material.SetVector("_Shadow", shadow);
        }

        public void Hide()
        {
            if (near.Renderer != null) near.Renderer.enabled = far.Renderer.enabled = false;
            if (face != null) face.HideDrawnCaps(false);
        }
    }
}
