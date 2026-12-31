using System;
using System.Collections.Generic;
using CubyCuby.Core;
using UnityEngine;

namespace CubyCuby
{
    /// Lo que se ve de cada habilidad y de los martillos: juguetes de Blender y luces planas sobre la cara.
    /// Las reglas ya han hundido los pulsadores; aqui solo se llega a la vez que ellos.
    /// Los tamanos salen de «view» (CameraRig.Width), para que se vean igual de cerca que de lejos.
    public class Effects : MonoBehaviour
    {
        private const int MostHammers = 16, MostBolts = 14, MostTiles = 26, MostDrops = 24;
        private const float Lean = 48f;   // lo plano que se tumba lo que esta de pie, para que la camara lo vea de frente

        private enum Kind { Strip, Ring, Tail }

        private class Act
        {
            public Transform Body;
            public string Model;       // null: es una luz
            public Material Light;
            public float Start, Seconds;
            public Action<Act, float> Move;   // segundos desde que empezo
        }

        private static readonly Color Green = new Color32(53, 208, 127, 255), Blue = new Color32(47, 164, 255, 255), Pink = new Color32(255, 79, 154, 255);
        private static readonly Color Orange = new Color32(255, 110, 40, 255), Purple = new Color32(142, 91, 255, 255), White = new Color(1f, 1f, 1f, 1f), Gold = new Color32(255, 236, 150, 255);

        // De los ejes de Blender, tal como los importa Unity, a los de la cara (z hacia dentro del cubo).
        private static readonly Quaternion ToFace = Quaternion.LookRotation(Vector3.down, Vector3.back);
        private static readonly Vector3 HammerGrip = new Vector3(0f, -2.2f, -0.6f);

        private readonly List<Act> acts = new List<Act>();
        private readonly Dictionary<string, Stack<Act>> free = new Dictionary<string, Stack<Act>>();
        private readonly Dictionary<string, Material> skins = new Dictionary<string, Material>();
        private Mesh plane;
        private Shader glow;
        private int hammers;

        /// Algo ha golpeado: tamano del golpe en pulsadores (0, un martillo).
        public event Action<float> Struck;

        public static Color ColorOf(string power)
        {
            switch (power)
            {
                case "cruz": return Green;
                case "rayos": return Gold;
                case "domino": return White;
                case "pelota": return Blue;
                case "lluvia": return Blue;
                case "rodillo": return Pink;
                case "fiebre": return Orange;
                default: return Purple;
            }
        }

        // ---------- Martillos ----------

        public void Hammer(FaceView face, int cell, float delay, float view)
        {
            if (hammers >= MostHammers) return;
            hammers++;
            int side = face.Face.Side;
            float size = Mathf.Max(1.3f, view * 0.085f), x = cell % side + 0.5f, y = cell / side + 0.5f, strike = Game.HammerSwing;
            Quaternion yaw = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-32f, 32f));
            Vector3 grip = yaw * HammerGrip * size;
            bool struck = false;
            Toy(face, "Fx_martillo", delay - strike, strike + 0.32f, (act, s) =>
            {
                float angle = s < strike * 0.55f ? Mathf.Lerp(-30f, -78f, Ease(s / (strike * 0.55f)))
                    : s < strike ? Mathf.Lerp(-78f, 0f, Square((s - strike * 0.55f) / (strike * 0.45f)))
                    : -13f * Mathf.Sin(Mathf.Clamp01((s - strike) / 0.16f) * Mathf.PI);
                act.Body.localPosition = At(face, x, y, 0.1f) + grip;
                act.Body.localRotation = yaw * Quaternion.Euler(angle, 0f, 0f);
                act.Body.localScale = Vector3.one * size * InOut(s, 0.08f, strike + 0.2f, strike + 0.32f);
                if (struck || s < strike) return;
                struck = true;
                Struck?.Invoke(0f);
            }, () => hammers--);
            Ring(face, x, y, size * 0.3f, size * 1.1f, delay, 0.26f, White);
        }

        // ---------- Habilidades ----------

        public void Power(PowerShot shot, FaceView face, float view)
        {
            float x = shot.X + 0.5f, y = shot.Y + 0.5f;
            Ring(face, x, y, shot.Side * 0.4f, shot.Side * 1.1f + view * 0.16f, 0f, 0.42f, ColorOf(shot.Id));
            switch (shot.Id)
            {
                case "cruz": Cross(shot, face, view, x, y); break;
                case "rayos": Bolts(shot, face, view); break;
                case "giro": Spin(shot, face, view, x, y); break;
                case "domino": Tiles(shot, face, view); break;
                case "pelota": Ball(shot, face, view, x, y); break;
                case "rodillo": Roller(shot, face, view); break;
                case "fiebre": for (int i = 0; i < 9; i++) Flame(face, x, y, i * 40f, Mathf.Max(shot.Side * 0.8f, view * 0.17f), view * 0.075f, i * 0.02f, 0.75f); break;
                case "lluvia": Cloud(shot, face, view, x, y); break;
            }
        }

        /// Cuatro flechas que salen del sello por los brazos de la cruz.
        private void Cross(PowerShot shot, FaceView face, float view, float x, float y)
        {
            float size = Mathf.Max((float)shot.Width * 0.9f, view * 0.09f), far = Mathf.Max((float)shot.Reach, view * 0.22f) + size * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, 0f, i * 90f);
                Toy(face, "Fx_flecha", 0f, 0.52f, (act, s) =>
                {
                    act.Body.localPosition = At(face, x, y, 0.45f) + turn * Vector3.up * far * Mathf.Clamp01(s / 0.28f);
                    act.Body.localRotation = turn;
                    act.Body.localScale = Vector3.one * size * InOut(s, 0.06f, 0.34f, 0.52f);
                });
            }
            for (int i = 0; i < 2; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, 0f, i * 90f);
                Light(face, Kind.Strip, Green, 0f, 0.6f, (act, s) =>
                {
                    act.Body.localPosition = At(face, x, y, 0.45f + 0.02f * turn.w);
                    act.Body.localRotation = turn;
                    act.Body.localScale = new Vector3(size * 1.5f, far * 2f * Mathf.Clamp01(s / 0.28f), 1f);
                    return 0.9f * (1f - Mathf.Clamp01((s - 0.25f) / 0.35f));
                });
            }
        }

        /// Rayos de plastico que se clavan en los pulsadores.
        private void Bolts(PowerShot shot, FaceView face, float view)
        {
            float size = Mathf.Max(1.4f, view * 0.075f);
            Quaternion lean = Quaternion.Euler(Lean, 0f, 0f);
            foreach (var (px, py, delay) in Some(shot.Points, MostBolts))
            {
                float x = px + 0.5f, y = py + 0.5f;
                bool struck = false;
                Toy(face, "Fx_rayo", delay - Game.BoltFall, 0.46f, (act, s) =>
                {
                    float fall = 1f - Mathf.Clamp01(s / Game.BoltFall);
                    act.Body.localPosition = At(face, x, y, 0.1f) + lean * Vector3.back * size * 5f * fall;
                    act.Body.localRotation = Quaternion.Euler(0f, 0f, 14f * Mathf.Sin(s * 55f) * Mathf.Clamp01(1f - s / 0.3f) * (1f - fall)) * lean;
                    act.Body.localScale = Vector3.one * size * InOut(s, 0.03f, 0.3f, 0.46f);
                    if (struck || fall > 0f) return;
                    struck = true;
                    Struck?.Invoke(1f);
                });
                Ring(face, x, y, size * 0.2f, size * 1.7f, delay, 0.32f, Blue);
            }
        }

        /// La cola de luz que deja el sello al dar la vuelta.
        private void Spin(PowerShot shot, FaceView face, float view, float x, float y)
        {
            float size = Mathf.Max((float)shot.Reach * 3.2f, view * 0.46f);
            Light(face, Kind.Tail, Pink, 0.07f, 0.72f, (act, s) =>
            {
                act.Body.localPosition = At(face, x, y, 0.5f);
                act.Body.localRotation = Quaternion.identity;
                act.Body.localScale = new Vector3(size, size, 1f);
                act.Light.SetFloat("_Angle", (Mathf.Clamp01(s / 0.42f) * 2f - 1f) * Mathf.PI);
                return 1f - Mathf.Clamp01((s - 0.42f) / 0.3f);
            });
            Ring(face, x, y, size * 0.42f, size * 0.72f, 0.46f, 0.32f, Purple);
        }

        /// Fichas que se levantan y caen hacia fuera, en el orden de la cadena.
        private void Tiles(PowerShot shot, FaceView face, float view)
        {
            if (shot.Points.Count == 0) return;
            float size = Mathf.Max(1f, view * 0.065f);
            var (sx, sy, _) = shot.Points[0];
            foreach (var (px, py, delay) in Some(shot.Points, MostTiles))
            {
                float x = px + 0.5f, y = py + 0.5f;
                Quaternion turn = px == sx && py == sy ? Quaternion.identity : Quaternion.Euler(0f, 0f, Mathf.Atan2(py - sy, px - sx) * Mathf.Rad2Deg - 90f);
                Toy(face, "Fx_domino", delay - Game.DominoRise, 0.52f, (act, s) =>
                {
                    act.Body.localPosition = At(face, x, y, 0.1f);
                    act.Body.localRotation = turn * Quaternion.Euler(84f * Square(Mathf.Clamp01((s - 0.08f) / 0.14f)), 0f, 0f);
                    act.Body.localScale = Vector3.one * size * InOut(s, 0.07f, 0.36f, 0.52f);
                });
            }
        }

        /// Una pelota de playa que bota de un sitio a otro.
        private void Ball(PowerShot shot, FaceView face, float view, float x, float y)
        {
            float radius = Mathf.Max((float)shot.Width * 0.5f, view * 0.06f), last = shot.Points[shot.Points.Count - 1].delay;
            int next = 0;
            Toy(face, "Fx_pelota", 0f, last + 0.34f, (act, s) =>
            {
                while (next < shot.Points.Count && s >= shot.Points[next].delay) { next++; Struck?.Invoke((float)shot.Width); }
                bool leaving = next == shot.Points.Count;
                Vector2 from = next == 0 ? new Vector2(x, y) : Middle(shot.Points[next - 1]);
                Vector2 to = leaving ? from + (from - (next > 1 ? Middle(shot.Points[next - 2]) : new Vector2(x, y))) * 0.6f : Middle(shot.Points[next]);
                float began = next == 0 ? 0f : shot.Points[next - 1].delay, part = Mathf.Clamp01((s - began) / ((leaving ? last + 0.34f : shot.Points[next].delay) - began));
                Vector2 place = Vector2.Lerp(from, to, part);
                act.Body.localPosition = At(face, place.x, place.y, radius * (1f + 10f * part * (1f - part)));
                act.Body.localRotation = Quaternion.Euler(s * 520f, s * 210f, 0f);
                act.Body.localScale = Vector3.one * radius * InOut(s, 0.06f, last + 0.14f, last + 0.34f);
            });
            foreach (var point in shot.Points) { Vector2 at = Middle(point); Ring(face, at.x, at.y, radius * 0.6f, radius * 2.1f, point.delay, 0.34f, Blue); }
        }

        /// Un rodillo hinchable que cruza el tono y deja una franja de luz.
        private void Roller(PowerShot shot, FaceView face, float view)
        {
            Tone tone = shot.Tone;
            float wide = Mathf.Max((float)shot.Width, view * 0.12f), radius = Mathf.Max(0.8f, Mathf.Max(view * 0.05f, wide * 0.16f)), y = shot.Y + 0.5f, seconds = (float)Game.RollSeconds;
            Toy(face, "Fx_rodillo", 0f, seconds + 0.16f, (act, s) =>
            {
                float gone = tone.Width * s / seconds;
                act.Body.localPosition = At(face, tone.X + gone, y, radius);
                act.Body.localRotation = Quaternion.Euler(0f, -gone / radius * Mathf.Rad2Deg, 0f);
                act.Body.localScale = new Vector3(radius, wide, radius) * InOut(s, 0.05f, seconds, seconds + 0.16f);
            });
            Light(face, Kind.Strip, Pink, 0f, seconds + 0.4f, (act, s) =>
            {
                float gone = Mathf.Max(0.1f, tone.Width * Mathf.Clamp01(s / seconds));
                act.Body.localPosition = At(face, tone.X + gone * 0.5f, y, 0.45f);
                act.Body.localRotation = Quaternion.Euler(0f, 0f, 90f);
                act.Body.localScale = new Vector3(wide * 1.25f, gone, 1f);
                return 0.75f * (1f - Mathf.Clamp01((s - seconds) / 0.4f));
            });
        }

        /// La nube de la que caen los sellos pequenos.
        private void Cloud(PowerShot shot, FaceView face, float view, float x, float y)
        {
            float size = view * 0.17f, last = shot.Points[shot.Points.Count - 1].delay;
            Toy(face, "Fx_nube", 0f, last + 0.35f, (act, s) =>
            {
                act.Body.localPosition = At(face, x + Mathf.Sin(s * 7f) * size * 0.12f, y + view * 0.2f, size * (1.1f + 0.1f * Mathf.Sin(s * 11f)));
                act.Body.localRotation = Quaternion.Euler(Lean * 0.6f, 0f, 0f);
                act.Body.localScale = Vector3.one * size * InOut(s, 0.14f, last + 0.15f, last + 0.35f);
            });
            foreach (var point in Some(shot.Points, MostDrops)) { Vector2 at = Middle(point); Ring(face, at.x, at.y, (float)shot.Width * 0.4f, (float)shot.Width * 1.1f, point.delay + 0.07f, 0.34f, Blue); }
        }

        /// Llamas a los lados de cada sello mientras dura la fiebre.
        public void Burn(FaceView face, int x, int y, int side, float view)
        {
            float size = Mathf.Max(side * 0.3f, view * 0.05f);
            for (int i = 0; i < 3; i++) Flame(face, x + side * 0.5f, y + side * 0.5f, 90f + i * 120f + UnityEngine.Random.Range(-30f, 30f), side * 0.55f + size * 0.4f, size, 0.04f, 0.4f);
        }

        private void Flame(FaceView face, float x, float y, float around, float away, float size, float delay, float seconds)
        {
            float turn = around * Mathf.Deg2Rad, fx = x + Mathf.Cos(turn) * away, fy = y + Mathf.Sin(turn) * away, phase = around;
            Toy(face, "Fx_llama", delay, seconds, (act, s) =>
            {
                float grow = InOut(s, 0.1f, seconds * 0.5f, seconds), flicker = 1f + 0.18f * Mathf.Sin(s * 34f + phase);
                act.Body.localPosition = At(face, fx, fy + s * size, 0.2f + s * size);
                act.Body.localRotation = Quaternion.Euler(Lean, 0f, 0f);
                act.Body.localScale = new Vector3(size / flicker, size, size * flicker) * grow;
            });
        }

        // ---------- Otros avisos ----------

        public void Clean(FaceView face, Vector2 place, int side, float view) => Ring(face, place.x, place.y, side * 0.5f, side * 0.9f + view * 0.08f, 0.07f, 0.34f, Gold);

        /// La ola del reventon: sale de la ultima pulsacion y llega hasta la otra punta del tono.
        public void Burst(FaceView face, Tone tone, Vector2 place, float seconds)
        {
            float far = Mathf.Sqrt(tone.Width * tone.Width + tone.Height * tone.Height) * 1.1f;
            Ring(face, place.x, place.y, 1f, far, 0f, seconds, White);
            Ring(face, place.x, place.y, 1f, far * 0.8f, seconds * 0.18f, seconds, Gold);
        }

        private void Ring(FaceView face, float x, float y, float from, float to, float delay, float seconds, Color color) =>
            Light(face, Kind.Ring, color, delay, seconds, (act, s) =>
            {
                float part = s / seconds, size = Mathf.Lerp(from, to, 1f - (1f - part) * (1f - part)) * 2f / 0.86f;
                act.Body.localPosition = At(face, x, y, 0.47f);
                act.Body.localRotation = Quaternion.identity;
                act.Body.localScale = new Vector3(size, size, 1f);
                return 1f - part * part;
            });

        // ---------- Piezas ----------

        private static Vector3 At(FaceView face, float x, float y, float height) => new Vector3(x - face.Face.Side * 0.5f, y - face.Face.Side * 0.5f, -height);
        private static Vector2 Middle((int x, int y, float delay) point) => new Vector2(point.x + 0.5f, point.y + 0.5f);
        private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
        private static float Square(float t) => t * t;

        /// Crece con un pequeno rebote hasta «grown», aguanta y se encoge entre «leave» y «end».
        private static float InOut(float s, float grown, float leave, float end)
        {
            if (s < grown) return Mathf.Max(0.01f, s / grown) * 1.12f;
            if (s < leave) return Mathf.Lerp(1.12f, 1f, (s - grown) / 0.08f);
            return Mathf.Max(0.01f, 1f - (s - leave) / (end - leave));
        }

        /// Como mucho «most» puntos, repartidos por toda la lista.
        private static IEnumerable<(int x, int y, float delay)> Some(List<(int x, int y, float delay)> points, int most)
        {
            int count = Mathf.Min(most, points.Count);
            for (int i = 0; i < count; i++) yield return points[(int)((long)i * points.Count / count)];
        }

        private void Toy(FaceView face, string model, float delay, float seconds, Action<Act, float> move, Action gone = null)
        {
            Act act = Take(model);
            if (act == null)
            {
                act = new Act { Model = model, Body = new GameObject(model).transform };
                var prefab = Resources.Load<GameObject>("Models/" + model);
                if (prefab == null) throw new MissingReferenceException("Falta el modelo Models/" + model);
                var source = prefab.GetComponentInChildren<MeshFilter>();
                var body = new GameObject("Modelo", typeof(MeshFilter), typeof(MeshRenderer));
                body.transform.SetParent(act.Body, false);
                body.transform.localRotation = ToFace;
                if (model == "Fx_martillo") body.transform.localPosition = -HammerGrip;   // gira por la punta del mango
                body.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                body.GetComponent<MeshRenderer>().sharedMaterials = Array.ConvertAll(source.GetComponent<MeshRenderer>().sharedMaterials, Skin);
            }
            Play(act, face, delay, seconds, (a, s) => { move(a, s); if (s >= seconds) gone?.Invoke(); });
        }

        private Material Skin(Material named)
        {
            string key = named != null ? named.name : "";
            if (!skins.TryGetValue(key, out Material skin)) skins[key] = skin = CubeView.Plastic(StampView.NameColor(named), 0.5f);
            return skin;
        }

        /// «move» coloca la luz y devuelve lo que se ve (0 a 1).
        private void Light(FaceView face, Kind kind, Color color, float delay, float seconds, Func<Act, float, float> move)
        {
            Act act = Take("");
            if (act == null)
            {
                if (plane == null)
                {
                    glow = Resources.Load<Shader>("Shaders/Brillo");
                    plane = new Mesh
                    {
                        name = "Luz",
                        vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
                        uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                        triangles = new[] { 0, 2, 1, 0, 3, 2 }
                    };
                    plane.RecalculateBounds();
                }
                var go = new GameObject("Luz", typeof(MeshFilter), typeof(MeshRenderer));
                act = new Act { Body = go.transform, Light = new Material(glow) };
                go.GetComponent<MeshFilter>().sharedMesh = plane;
                go.GetComponent<MeshRenderer>().sharedMaterial = act.Light;
            }
            act.Light.SetFloat("_Kind", (float)kind);
            Play(act, face, delay, seconds, (a, s) => { color.a = Mathf.Clamp01(move(a, s)); a.Light.SetColor("_Color", color); });
        }

        private Act Take(string model) => free.TryGetValue(model, out Stack<Act> stack) && stack.Count > 0 ? stack.Pop() : null;

        private void Play(Act act, FaceView face, float delay, float seconds, Action<Act, float> move)
        {
            act.Body.SetParent(face.transform, false);
            act.Body.gameObject.SetActive(false);
            act.Start = Time.time + Mathf.Max(0f, delay);
            act.Seconds = seconds;
            act.Move = move;
            acts.Add(act);
        }

        private void Update()
        {
            float now = Time.time;
            for (int i = acts.Count - 1; i >= 0; i--)
            {
                Act act = acts[i];
                float s = now - act.Start;
                if (s < 0f) continue;
                act.Move(act, Mathf.Min(s, act.Seconds));
                if (s < act.Seconds) { if (!act.Body.gameObject.activeSelf) act.Body.gameObject.SetActive(true); continue; }
                act.Body.gameObject.SetActive(false);
                act.Move = null;
                string key = act.Model ?? "";
                if (!free.TryGetValue(key, out Stack<Act> stack)) free[key] = stack = new Stack<Act>();
                stack.Push(act);
                acts.RemoveAt(i);
            }
        }
    }
}
