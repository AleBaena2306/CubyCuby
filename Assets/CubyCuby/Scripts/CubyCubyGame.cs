using System.Collections;
using System.Collections.Generic;
using CubyCuby.Core;
using UnityEngine;

namespace CubyCuby
{
    /// Une las reglas (CubyCuby.Core) con lo que se ve y se toca.
    public class CubyCubyGame : MonoBehaviour
    {
        private const float SaveEvery = 12f;
        private const float Patience = 0.25f;   // un toque que llega antes de tiempo se guarda este rato
        private static readonly string[] Hints = { "hint.tap", "hint.buy", "hint.repeat", "hint.move", "hint.pinch" };

        private Game game;
        private CubeView cube;
        private CapsGrid caps;
        private CameraRig rig;
        private StampView stamps;
        private Sfx sfx;
        private Hud hud;
        private Shop shop;
        private RectTransform canvas;
        private float saveAt, hintSince, waitingUntil, landedAt;
        private Vector2 waiting, lastPress;
        private int hintPresses;
        private bool ready;

        /// Version completa: por simbolo de compilacion o, en el editor, desde el menu CUBYCUBY > Partida.
        public static bool IsFull
        {
            get
            {
#if CUBYCUBY_COMPLETO
                return true;
#elif UNITY_EDITOR
                return PlayerPrefs.GetInt("cubycuby.test.full", 0) == 1;
#else
                return false;
#endif
            }
        }

        private void Start()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (!Sheet.Load(Resources.Load<TextAsset>("Balance/balance").text)) { Debug.LogError("[CubyCuby] Resources/Balance/balance.txt no es una hoja de balanceo. Use CUBYCUBY > Balanceo > Cargar el Excel."); return; }
            Shape.Load(Resources.Load<TextAsset>("Balance/shapes").text);

            Progress progress = SaveFile.Load(out byte[][] saved);
            Lang.Current = progress.Language;
            game = new Game(progress, System.Environment.TickCount) { Full = IsFull };
            if (saved != null) for (int i = 0; i < saved.Length && i < game.Faces.Count; i++) game.Faces[i].Unpack(saved[i]);
            game.Recount();

            bool opened = game.Faces.Count > 6 && game.IsOpen(game.Faces[6]);
            cube = CubeView.Create(game.Faces, opened);
            FaceView start = cube.Faces[opened ? 6 : Mathf.Clamp(progress.Face, 0, Mathf.Min(5, cube.Faces.Count - 1))];
            caps = CapsGrid.Create(cube.transform);
            stamps = new GameObject("Sellos").AddComponent<StampView>();
            sfx = gameObject.AddComponent<Sfx>();
            sfx.Enabled = progress.Sound;
            Haptics.Enabled = progress.Vibration;
            rig = Camera.main.gameObject.AddComponent<CameraRig>();
            rig.Init(cube, start, CameraRig.Center(start));
            rig.Frame(game.Stamp(out _).Side, true);
            Lock();

            canvas = Ui.CreateCanvas();
            Ui.Clicked = sfx.Buy;
            hud = new Hud(canvas, tab => shop.Toggle(tab), ToggleWhole, NextTone, NextLanguage);
            shop = new Shop(canvas, game, Bought);

            var gestures = gameObject.AddComponent<Gestures>();
            gestures.Tapped += Tap;
            gestures.Repeated += Repeat;
            gestures.Dragged += (from, to) => { rig.Drag(from, to); if (Hint == "hint.move") NextHint(); };
            gestures.Held += rig.Hold;
            gestures.Pinched += ratio => rig.Pinch(ratio);

            game.Hit += (face, cell, delay) => cube.Faces[face.Index].Sink(cell, delay);
            game.Stamped += (face, x, y, side, shape, delay, spin) => stamps.Add(cube.Faces[face.Index], x, y, side, shape, Model(shape), delay, spin);
            game.Earned += Earned;
            game.PowerUsed += id => { sfx.Power(); rig.Shake(0.5f); };
            game.ToneDone += ToneDone;
            game.FaceDone += FaceDone;
            stamps.Landed += side => { if (Time.time - landedAt < 0.05f) return; landedAt = Time.time; rig.Shake(Mathf.Lerp(0.06f, 0.35f, side / 38f)); };
            hintSince = Time.time;
            ready = true;
        }

        /// El modelo del sello que lleva puesto o, si la habilidad usa otra silueta, el de esa silueta.
        private string Model(string shape)
        {
            game.Stamp(out string own);
            if (shape != own) return shape;
            return game.Save.Special.Length > 0 ? game.Save.Special : game.StampId == "dedo" ? "cuadrado" : game.StampId;
        }

        private void Lock() { foreach (FaceView face in cube.Faces) face.ShowLocked(!game.IsOpen(face.Face)); }

        // ---------- Toques ----------

        private void Tap(Vector2 screen)
        {
            if (shop.IsOpen) { shop.Close(); return; }
            if (!rig.Settled) return;
            if (rig.Whole) { Choose(screen); return; }
            if (!TryPress(screen)) { waiting = screen; waitingUntil = Time.time + Patience; }
        }

        private void Repeat(Vector2 screen)
        {
            if (shop.IsOpen || rig.Whole || !rig.Settled) return;
            if (TryPress(screen) && Hint == "hint.repeat" && ++hintPresses > 4) NextHint();
        }

        private bool TryPress(Vector2 screen)
        {
            FaceView face = rig.Face;
            if (!face.Raycast(rig.Camera.ScreenPointToRay(screen), out Vector2 cell) || !face.Contains(cell)) return true;   // fuera de la cara no hay nada que pulsar
            lastPress = screen;
            int side = game.Stamp(out _).Side;
            if (!game.Press(face.Face, Mathf.FloorToInt(cell.x), Mathf.FloorToInt(cell.y))) return false;
            sfx.Press(side);
            Haptics.Pulse(side < 5 ? 10 : 18);
            if (Hint == "hint.tap" && ++hintPresses >= 4) NextHint();
            return true;
        }

        private void Choose(Vector2 screen)
        {
            Ray ray = rig.Camera.ScreenPointToRay(screen);
            FaceView best = null;
            Vector2 at = default;
            float nearest = float.MaxValue;
            foreach (FaceView face in cube.Faces)
            {
                if (!face.gameObject.activeInHierarchy || !face.Raycast(ray, out Vector2 cell) || !face.Contains(cell)) continue;
                float distance = (face.WorldPoint(cell) - ray.origin).sqrMagnitude;
                if (distance < nearest) { nearest = distance; best = face; at = cell; }
            }
            if (best == null) return;
            if (game.IsOpen(best.Face)) { rig.Enter(best, at); return; }
            sfx.No();
            hud.Pop(screen, game.InDemo(best.Face)
                ? Lang.Get("ui.locked", Lang.Percent(best.Face.OpensAt), Lang.Get("face." + game.Faces[best.Face.Index - 1].Id))
                : Lang.Get("ui.full_only"), Color.white);
        }

        // ---------- Lo que pasa en la partida ----------

        private void Earned(double air, bool clean)
        {
            hud.Pop(lastPress, "+" + Lang.Number(air), clean ? Ui.Yellow : Color.white);
            if (clean) sfx.Clean();
        }

        private void ToneDone(Tone tone)
        {
            cube.Faces[tone.Face.Index].MarkDone(tone);
            Sheet.Parse(tone.PrizeValue, out double value);
            string prize = tone.Prize switch
            {
                "Aire" => Lang.Get("gain.air", Lang.Number(tone.Total * game.AirPerButton(tone.Face) * value)),
                "AirePermanente" => Lang.Get("gain.airforever", Lang.Percent(value)),
                "Enfriamiento" => Lang.Get("gain.faster", Lang.Percent(value)),
                "Fuerza" => Lang.Get("gain.strength", Lang.Percent(value)),
                "Sello" => Lang.Get("ui.new", Lang.Get("stamp." + tone.PrizeValue)),
                "Habilidad" => Lang.Get("ui.new", Lang.Get("power." + tone.PrizeValue)),
                _ => ""
            };
            hud.Banner(Lang.Get("ui.shade_done") + (prize.Length > 0 ? "\n" + prize : ""), tone.Prize == "Sello" || tone.Prize == "Habilidad" ? Ui.Pink : Ui.Yellow);
            sfx.Done();
            rig.Shake(0.8f);
            Haptics.Pulse(60);
            shop.Rebuild();
            Lock();
            Store();
        }

        private void FaceDone(Face face)
        {
            Lock();
            if (game.Save.Finished) StartCoroutine(Later(2.8f, () => Notice.Show(canvas, Lang.Get("ui.face_done"), Lang.Get("ui.end"), Lang.Get("ui.close"), rig.ShowWhole)));
            else if (!game.Full && !game.Save.DemoSeen && face.Index + 1 >= Sheet.Whole("Ajustes", "Demo.Colores", "Valor"))
            {
                game.Save.DemoSeen = true;
                Store();
                StartCoroutine(Later(2.8f, () => Notice.Show(canvas, Lang.Get("demo.title"), Lang.Get("demo.text"), Lang.Get("demo.keep"), rig.ShowWhole)));
            }
            else if (face.Index == 5 && cube.Faces.Count > 6 && game.IsOpen(game.Faces[6])) StartCoroutine(Core());
            else StartCoroutine(Later(2.8f, rig.ShowWhole));
        }

        private IEnumerator Core()
        {
            yield return new WaitForSeconds(2.8f);
            caps.Hide();
            rig.ShowWhole();
            yield return new WaitForSeconds(0.8f);
            yield return cube.Open();
            Lock();
            rig.Enter(cube.Faces[6], null);
        }

        private static IEnumerator Later(float seconds, System.Action action) { yield return new WaitForSeconds(seconds); action(); }

        // ---------- Botones ----------

        private void ToggleWhole()
        {
            shop.Close();
            if (rig.Whole) rig.Enter(rig.Face, rig.Focus); else rig.ShowWhole();
        }

        private void NextTone()
        {
            shop.Close();
            FaceView face = rig.Face;
            if (face.Face.Done || !game.IsOpen(face.Face))
                foreach (FaceView each in cube.Faces) if (game.IsOpen(each.Face) && !each.Face.Done && each.gameObject.activeInHierarchy) { face = each; break; }
            if (rig.Whole || face != rig.Face) rig.Enter(face, CameraRig.Center(face)); else rig.TravelTo(CameraRig.Center(face));
        }

        private void NextLanguage()
        {
            Lang.Current = game.Save.Language = Lang.Next();
            hud.Texts();
            shop.Rebuild();
            Store();
        }

        private void Bought()
        {
            rig.Frame(game.Stamp(out _).Side, false);
            if (Hint == "hint.buy") NextHint();
        }

        // ---------- Ayudas ----------

        private string Hint => game.Save.Hint < Hints.Length ? Hints[game.Save.Hint] : null;

        private void NextHint() { game.Save.Hint++; hintPresses = 0; hintSince = Time.time; }

        private string VisibleHint(bool[] affordable)
        {
            string hint = Hint;
            if (hint == null || shop.IsOpen) return null;
            if (hint == "hint.pinch" && rig.Whole) { NextHint(); return null; }
            if (hint == "hint.buy" && !affordable[0] && !affordable[1] && !affordable[2]) return null;
            if ((hint == "hint.move" || hint == "hint.pinch") && Time.time - hintSince > 25f) { NextHint(); return null; }
            return Time.time - hintSince < 1f ? null : hint;
        }

        // ---------- Bucle ----------

        private void Update()
        {
            if (!ready) return;
            game.Tick(Mathf.Min(Time.deltaTime, 0.1f));
            if (Time.time < waitingUntil && game.Cooldown <= 0 && !rig.Whole) { waitingUntil = 0f; TryPress(waiting); }
            bool[] affordable = Shop.Affordable(game);
            hud.Refresh(game, rig.Face, rig.Whole, affordable, VisibleHint(affordable));
            shop.Update();
            if (Time.time > saveAt) { saveAt = Time.time + SaveEvery; Store(); }
        }

        private void LateUpdate()
        {
            if (!ready) return;
            rig.Face.ShowShadow(stamps.Shadow);
            if (rig.Closeness > 0.999f) caps.Follow(rig.Face, rig.Focus, rig.Width, stamps.Shadow); else caps.Hide();
        }

        private void Store() => SaveFile.Store(game);

        private void OnApplicationPause(bool paused) { if (paused && ready) Store(); }
        private void OnApplicationQuit() { if (ready) Store(); }

        /// Atajos del menu CUBYCUBY > Partida (solo en el editor).
        public Game Rules => game;
        public void Redraw() { foreach (FaceView face in cube.Faces) face.Refresh(); game.Recount(); Lock(); shop.Rebuild(); }
    }
}
