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
        private static readonly string[] Hints = { "hint.tap", "hint.repeat", "hint.move", "hint.pinch" };
        private const int TapHint = 0, RepeatHint = 1, MoveHint = 2, PinchHint = 3;

        private Game game;
        private CubeView cube;
        private CapsGrid caps;
        private CameraRig rig;
        private StampView stamps;
        private Effects effects;
        private ToneFrame frame;
        private Sfx sfx;
        private Hud hud;
        private Shop shop;
        private Tutorial tutorial;
        private Options options;
        private Offer offer;
        private RectTransform canvas;
        private float saveAt, hintAt, hintUntil, waitingUntil, landedAt;
        private Vector2 waiting, lastPress, lastCell;
        private int taps, repeats, hintShown;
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

            Checkout.Start(this, IsFull);
            Progress progress = SaveFile.Load(out byte[][] saved);
            Lang.Current = progress.Language;
            game = new Game(progress, System.Environment.TickCount) { Full = Checkout.Full };
            if (saved != null) for (int i = 0; i < saved.Length && i < game.Faces.Count; i++) game.Faces[i].Unpack(saved[i]);
            game.Recount();

            bool opened = game.Faces.Count > 6 && game.IsOpen(game.Faces[6]);
            cube = CubeView.Create(game.Faces, opened);
            FaceView start = cube.Faces[opened ? 6 : Mathf.Clamp(progress.Face, 0, Mathf.Min(5, cube.Faces.Count - 1))];
            if (!game.InDemo(start.Face)) start = cube.Faces[0];   // se devolvio la compra
            caps = CapsGrid.Create(cube.transform);
            stamps = new GameObject("Sellos").AddComponent<StampView>();
            frame = ToneFrame.Create(cube.transform);
            effects = new GameObject("Efectos").AddComponent<Effects>();
            sfx = gameObject.AddComponent<Sfx>();
            sfx.Enabled = progress.Sound;
            sfx.QuietHammers = progress.QuietHammers;
            Haptics.Enabled = progress.Vibration;
            rig = Camera.main.gameObject.AddComponent<CameraRig>();
            rig.Init(cube, start, CameraRig.Center(start));
            rig.Frame(game.Stamp(out _).Side, true);
            Lock();

            canvas = Ui.CreateCanvas();
            Ui.Clicked = sfx.Buy;
            hud = new Hud(canvas, tab => shop.Toggle(tab), ToggleWhole, NextTone, () => { shop.Close(); options.Open(); });
            offer = new Offer(canvas);
            shop = new Shop(canvas, game, Bought, ShowOffer);
            tutorial = Tutorial.Create(canvas);
            string State(bool on) => Lang.Get(on ? "ui.on" : "ui.off");
            var lines = new List<(string, System.Func<string>, System.Func<bool>, System.Func<bool>)>
            {
                ("ui.language", () => Lang.Get("ui.language_name"), () => true, () => { NextLanguage(); return true; }),
                ("ui.sound", () => State(progress.Sound), () => progress.Sound, () => { sfx.Enabled = progress.Sound = !progress.Sound; Store(); return true; }),
                ("ui.hammer_sound", () => State(!progress.QuietHammers), () => !progress.QuietHammers, () => { sfx.QuietHammers = progress.QuietHammers = !progress.QuietHammers; Store(); return true; }),
                ("ui.vibration", () => State(progress.Vibration), () => progress.Vibration, () => { Haptics.Enabled = progress.Vibration = !progress.Vibration; Store(); return true; })
            };
            if (Checkout.Store != null) lines.Add(("ui.full_only", () => Lang.Get(Checkout.Full ? "ui.on" : "full.see"), () => true, () => { if (Checkout.CanOffer) ShowOffer(); return !Checkout.CanOffer; }));
            options = new Options(canvas, lines.ToArray());
            Checkout.Changed += CheckoutChanged;
            if (progress.Stamp > 0) progress.Tutorial = Tutorial.Shops | Tutorial.FirstStamp;   // partidas anteriores al tutorial

            var gestures = gameObject.AddComponent<Gestures>();
            gestures.Tapped += Tap;
            gestures.Repeated += Repeat;
            gestures.Dragged += (from, to) => { if (tutorial.Active) return; rig.Drag(from, to); Learn(MoveHint); };
            gestures.Held += rig.Hold;
            gestures.Pinched += (ratio, fresh) => { if (tutorial.Active) return; rig.Pinch(ratio, fresh); Learn(PinchHint); };

            game.Hit += (face, cell, delay) => cube.Faces[face.Index].Sink(cell, delay);
            game.Stamped += (face, x, y, side, shape, delay, spin) => stamps.Add(cube.Faces[face.Index], x, y, side, shape, Model(shape), delay, spin);
            game.Earned += Earned;
            game.Stamped += (face, x, y, side, shape, delay, spin) => { if (game.Fever > 0 && delay <= 0f && !spin) effects.Burn(cube.Faces[face.Index], x, y, side); };
            game.Hammered += (face, cell, delay) => { if (Sees(face, cell)) effects.Hammer(cube.Faces[face.Index], cell, delay); };
            game.PowerUsed += PowerUsed;
            effects.Struck += size => { if (size <= 0f) sfx.Hammer(); else if (size <= 1f) sfx.Tick(); else { sfx.Press(size); rig.Shake(Mathf.Lerp(0.1f, 0.3f, size / 38f)); } };
            game.ToneDone += ToneDone;
            game.FaceDone += FaceDone;
            stamps.Landed += side => { if (Time.time - landedAt < 0.05f) return; landedAt = Time.time; rig.Shake(Mathf.Lerp(0.06f, 0.35f, side / 38f)); };
            hintAt = Time.time + ((progress.Hints & 1 << TapHint) == 0 ? 1f : (float)Sheet.Setting("Ayudas.Espera"));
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
            if (tutorial.Active) return;
            if (shop.IsOpen) { shop.Close(); return; }
            if (!rig.Settled) return;
            if (rig.Whole) { Choose(screen); return; }
            if (!TryPress(screen)) { waiting = screen; waitingUntil = Time.time + Patience; }
        }

        private void Repeat(Vector2 screen)
        {
            if (tutorial.Active || shop.IsOpen || rig.Whole || !rig.Settled) return;
            if (TryPress(screen) && ++repeats > 4) Learn(RepeatHint);
        }

        private bool TryPress(Vector2 screen)
        {
            FaceView face = rig.Face;
            if (!face.Raycast(rig.Camera.ScreenPointToRay(screen), out Vector2 cell) || !face.Contains(cell)) return true;   // fuera de la cara no hay nada que pulsar
            lastPress = screen;
            lastCell = cell;
            int side = game.Stamp(out _).Side;
            if (!game.Press(face.Face, Mathf.FloorToInt(cell.x), Mathf.FloorToInt(cell.y))) return false;
            sfx.Press(side);
            Haptics.Pulse(side < 5 ? 10 : 18);
            if (++taps >= 4) Learn(TapHint);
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
            if (!game.InDemo(best.Face) && Checkout.CanOffer) { ShowOffer(); return; }
            sfx.No();
            hud.Pop(screen, game.InDemo(best.Face)
                ? Lang.Get("ui.locked", Lang.Percent(best.Face.OpensAt), Lang.Get("face." + game.Faces[best.Face.Index - 1].Id))
                : Lang.Get("ui.full_only"), Color.white);
        }

        // ---------- Lo que pasa en la partida ----------

        private void Earned(double air, bool clean)
        {
            hud.Pop(lastPress, "+" + Lang.Number(air), clean ? Ui.Yellow : Color.white);
            if (!clean) return;
            sfx.Clean();
            effects.Clean(rig.Face, lastCell, game.Stamp(out _).Side);
        }

        private void PowerUsed(PowerShot shot)
        {
            sfx.Power();
            rig.Shake(0.5f);
            Haptics.Pulse(35);
            hud.Shout(Lang.Get("power." + shot.Id), Effects.ColorOf(shot.Id));
            effects.Power(shot, cube.Faces[shot.Face.Index]);
        }

        /// Un martillo que no cae en pantalla no se dibuja.
        private bool Sees(Face face, int cell)
        {
            if (rig.Whole || face != rig.Face.Face) return false;
            Vector3 place = rig.Camera.WorldToViewportPoint(rig.Face.WorldPoint(new Vector2(cell % face.Side + 0.5f, cell / face.Side + 0.5f)));
            return place.x > -0.05f && place.x < 1.05f && place.y > 0.05f && place.y < 0.95f;
        }

        private void ToneDone(Tone tone)
        {
            cube.Faces[tone.Face.Index].MarkDone(tone);
            if (tone.Face == rig.Face.Face) effects.Burst(rig.Face, tone, lastCell, (float)Sheet.Setting("Reventon.Segundos"));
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
                bool external = Checkout.Store != null && Checkout.Store.External;   // en itch.io la completa se descarga aparte y empieza de cero
                StartCoroutine(Later(2.8f, () => Notice.Show(canvas, Lang.Get("demo.title"), Lang.Get(external ? "demo.text_external" : "demo.text"), Lang.Get("demo.keep"), rig.ShowWhole,
                    Checkout.CanOffer ? Lang.Get("ui.full_only") : null, ShowOffer)));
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
            FaceView face = Playing();
            if (face.Face.Done && Checkout.CanOffer) { ShowOffer(); return; }   // en la demo ya no queda nada que hundir
            if (rig.Whole || face != rig.Face) rig.Enter(face, CameraRig.Center(face)); else rig.TravelTo(CameraRig.Center(face));
        }

        /// La cara donde se esta o, si ya no queda nada en ella, la primera abierta con algo que hundir.
        private FaceView Playing()
        {
            if (!rig.Face.Face.Done && game.IsOpen(rig.Face.Face)) return rig.Face;
            foreach (FaceView each in cube.Faces) if (game.IsOpen(each.Face) && !each.Face.Done && each.gameObject.activeInHierarchy) return each;
            return rig.Face;
        }

        private void NextLanguage()
        {
            Lang.Current = game.Save.Language = Lang.Next();
            hud.Texts();
            shop.Rebuild();
            Store();
        }

        private void Bought() => rig.Frame(game.Stamp(out _).Side, false);

        // ---------- Juego completo ----------

        private void ShowOffer()
        {
            shop.Close();
            offer.Open(() => { if (game.Full) rig.ShowWhole(); });   // recien comprado: se ensenan los colores nuevos
        }

        /// La tienda ha contestado: se abre (o se cierra, si hubo reembolso) el resto del cubo sin reiniciar.
        private void CheckoutChanged()
        {
            if (game.Full != Checkout.Full)
            {
                game.Full = Checkout.Full;
                Lock();
                shop.Rebuild();
                if (game.Full)
                {
                    sfx.Done();
                    Haptics.Pulse(60);
                    if (!offer.IsOpen) hud.Banner(Lang.Get("full.thanks"), Ui.Yellow);
                }
                else if (!game.InDemo(rig.Face.Face)) rig.ShowWhole();
            }
            offer.Refresh();
        }

        // ---------- Ayudas ----------

        /// La partida ya sabe esto: no hace falta decirlo, y si se estaba diciendo, se quita.
        private void Learn(int hint)
        {
            game.Save.Hints |= 1 << hint;
            if (hint == hintShown) hintUntil = 0f;
        }

        /// Frases cortas de una en una: cada una dura unos segundos y hasta la siguiente pasan minutos (hoja: Ayudas).
        private string VisibleHint()
        {
            if (shop.IsOpen || tutorial.Active) return null;
            if (Time.time < hintUntil) return Hints[hintShown];
            if (Time.time < hintAt || rig.Whole || hud.HasBanner) return null;
            for (int i = 0; i < Hints.Length; i++)
            {
                if ((game.Save.Hints & 1 << i) != 0) continue;
                hintShown = i;
                hintUntil = Time.time + (float)Sheet.Setting("Ayudas.Duracion");
                hintAt = Time.time + (float)Sheet.Setting("Ayudas.Espera");
                if (i != TapHint) game.Save.Hints |= 1 << i;   // cada una sale una vez; la de tocar insiste hasta que se toca
                return Hints[i];
            }
            return null;
        }

        // ---------- Tutorial ----------

        /// La primera vez que hay aire para algo, explica en que se gasta; la primera vez que llega para un sello, lleva a comprarlo.
        private void Teach(bool[] affordable)
        {
            if (tutorial.Active || shop.IsOpen || options.IsOpen || offer.IsOpen || rig.Whole || !rig.Settled || hud.HasBanner) return;
            if (Unseen(Tutorial.Shops)) { if (affordable[0] || affordable[1] || affordable[2]) StartCoroutine(ExplainShops()); }
            else if (Unseen(Tutorial.FirstStamp) && game.Save.Stamp == 0 && game.Save.Air >= game.NextStampCost) StartCoroutine(BuyFirstStamp());
        }

        private bool Unseen(int part) => (game.Save.Tutorial & part) == 0;

        private void Seen(int part) { game.Save.Tutorial |= part; Store(); }

        private IEnumerator ExplainShops()
        {
            string[] keys = { "tour.stamps", "tour.powers", "tour.upgrades" };
            for (int i = 0; i < keys.Length; i++) yield return tutorial.Say(Lang.Get(keys[i]), Tutorial.OverTabs, hud.Purse, hud.Tab(i));
            Seen(Tutorial.Shops);
            shop.Open(2);
            yield return tutorial.Leave();
        }

        private IEnumerator BuyFirstStamp()
        {
            int hits = game.NextStampHits;
            yield return tutorial.Ask(Lang.Get("tour.first_stamp"), Tutorial.OverTabs, () => shop.IsOpen, hud.Purse, hud.Tab(0));
            yield return tutorial.Ask(Lang.Get("tour.buy_stamp", hits), Tutorial.OverSheet, () => game.Save.Stamp > 0, shop.NextStamp);
            Seen(Tutorial.FirstStamp);
            shop.Close();
            hud.Banner(Lang.Get("ui.new", Lang.Get("stamp." + game.StampId)) + "\n" + Lang.Get("tour.stamp_done", hits), Ui.Pink);
            sfx.Done();
            Haptics.Pulse(60);
            yield return tutorial.Leave();
        }

        // ---------- Bucle ----------

        private void Update()
        {
            if (!ready) return;
            game.Tick(Mathf.Min(Time.deltaTime, 0.1f));
            if (Time.time < waitingUntil && game.Cooldown <= 0 && !rig.Whole && !tutorial.Active) { waitingUntil = 0f; TryPress(waiting); }
            bool[] affordable = Shop.Affordable(game);
            hud.Refresh(game, rig.Face, rig.Whole, affordable, VisibleHint());
            shop.Update();
            Teach(affordable);
            if (Time.time > saveAt) { saveAt = Time.time + SaveEvery; Store(); }
        }

        private void LateUpdate()
        {
            if (!ready) return;
            rig.Face.ShowShadow(stamps.Shadow);
            FaceView playing = Playing();
            frame.Follow(playing, game.IsOpen(playing.Face), rig.ScreenHeight);
            if (rig.Closeness > 0.999f) caps.Follow(rig.Face, rig.Focus, rig.Width, rig.Camera.aspect, stamps.Shadow); else caps.Hide();
        }

        private void Store() => SaveFile.Store(game);

        private void OnApplicationPause(bool paused) { if (paused && ready) Store(); }
        private void OnApplicationQuit() { if (ready) Store(); }

        /// Atajos del menu CUBYCUBY > Partida (solo en el editor).
        public Game Rules => game;
        public void Redraw() { foreach (FaceView face in cube.Faces) face.Refresh(); game.Recount(); Lock(); shop.Rebuild(); }
    }
}
