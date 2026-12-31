using System.Collections;
using System.Collections.Generic;
using CubyCuby.Core;
using UnityEngine;

namespace CubyCuby
{
    /// El cubo hinchable: seis caras, tubos en las aristas, bolas en las esquinas y, dentro, el nucleo.
    public class CubeView : MonoBehaviour
    {
        private const float Tube = 11f;

        private static readonly (Vector3 outwards, Vector3 up)[] Sides =
        {
            (Vector3.back, Vector3.up), (Vector3.right, Vector3.up), (Vector3.forward, Vector3.up),
            (Vector3.left, Vector3.up), (Vector3.up, Vector3.forward), (Vector3.down, Vector3.back)
        };

        public readonly List<FaceView> Faces = new List<FaceView>();
        private Transform shell, core;
        public bool Opened { get; private set; }

        /// Tamano de lo que se ve, para encuadrarlo entero.
        public float Size => (Opened ? Faces[Faces.Count - 1].Face.Side : Faces[0].Face.Side) + Tube * 4f;

        public static CubeView Create(List<Face> faces, bool opened)
        {
            var cube = new GameObject("CubyCuby").AddComponent<CubeView>();
            cube.shell = new GameObject("Exterior").transform;
            cube.shell.SetParent(cube.transform, false);
            cube.core = new GameObject("Núcleo").transform;
            cube.core.SetParent(cube.transform, false);
            for (int i = 0; i < faces.Count; i++)
            {
                bool inside = i >= Sides.Length;
                var side = Sides[inside ? 0 : i];
                cube.Faces.Add(FaceView.Create(faces[i], inside ? cube.core : cube.shell, side.outwards, side.up, faces[i].Side * 0.5f));
            }
            cube.Frame(cube.shell, faces[0].Side * 0.5f, new Color32(244, 240, 232, 255), new Color32(255, 122, 47, 255));
            if (faces.Count > Sides.Length)
            {
                float half = faces[Sides.Length].Side * 0.5f;
                cube.Frame(cube.core, half, new Color32(255, 214, 120, 255), new Color32(255, 122, 47, 255));
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(box.GetComponent<Collider>());
                box.transform.SetParent(cube.core, false);
                box.transform.localScale = Vector3.one * (half * 2f - 1f);
                box.GetComponent<MeshRenderer>().sharedMaterial = Plastic(new Color32(255, 246, 224, 255), 0.2f);
            }
            cube.Opened = opened;
            cube.shell.gameObject.SetActive(!opened);
            cube.core.gameObject.SetActive(opened);
            return cube;
        }

        public static Material Plastic(Color color, float shine)
        {
            var material = new Material(Resources.Load<Shader>("Shaders/Lona"));
            material.SetColor("_Color", color);
            material.SetFloat("_Shine", shine);
            return material;
        }

        private void Frame(Transform parent, float half, Color tube, Color ball)
        {
            Material tubeSkin = Plastic(tube, 0.35f), ballSkin = Plastic(ball, 0.5f);
            Mesh tubeMesh = Model("Tubo_tramo"), ballMesh = Model("Bola_esquina");
            float at = half + Tube, length = at * 2f;
            int pieces = Mathf.Max(2, Mathf.RoundToInt(length / (Tube * 4f)));
            for (int axis = 0; axis < 3; axis++)
                for (int a = -1; a <= 1; a += 2)
                    for (int b = -1; b <= 1; b += 2)
                        for (int i = 0; i < pieces; i++)
                        {
                            Vector3 direction = Vector3.zero, place = Vector3.zero;
                            direction[axis] = 1f;
                            place[axis] = -at + (i + 0.5f) * length / pieces;
                            place[(axis + 1) % 3] = a * at;
                            place[(axis + 2) % 3] = b * at;
                            Piece(parent, tubeMesh, tubeSkin, place, Quaternion.FromToRotation(Vector3.up, direction), new Vector3(Tube * 2f, length / pieces, Tube * 2f));
                        }
            for (int i = 0; i < 8; i++)
                Piece(parent, ballMesh, ballSkin, new Vector3((i & 1) == 0 ? -at : at, (i & 2) == 0 ? -at : at, (i & 4) == 0 ? -at : at), Quaternion.identity, Vector3.one * Tube * 2.8f);
        }

        private static Mesh Model(string name)
        {
            var prefab = Resources.Load<GameObject>("Models/" + name);
            if (prefab == null) throw new MissingReferenceException("Falta el modelo Models/" + name);
            return prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
        }

        /// Coloca una malla centrada y con el tamano pedido, venga como venga del archivo.
        private static void Piece(Transform parent, Mesh mesh, Material skin, Vector3 place, Quaternion turn, Vector3 size)
        {
            var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = skin;
            Bounds bounds = mesh.bounds;
            var scale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
            go.transform.localRotation = turn;
            go.transform.localScale = scale;
            go.transform.localPosition = place - turn * Vector3.Scale(bounds.center, scale);
        }

        /// El cubo se abre: las piezas de fuera salen despedidas y queda el nucleo.
        public IEnumerator Open()
        {
            core.gameObject.SetActive(true);
            var pieces = new List<(Transform piece, Vector3 from)>();
            foreach (Transform piece in shell) pieces.Add((piece, piece.localPosition));
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.6f)
            {
                foreach (var (piece, from) in pieces) piece.localPosition = from * (1f + t * t * 6f);
                yield return null;
            }
            shell.gameObject.SetActive(false);
            Opened = true;
        }
    }
}
