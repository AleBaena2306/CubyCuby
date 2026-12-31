using System;
using System.Collections.Generic;

namespace CubyCuby.Core
{
    /// Lo que se guarda de una partida, aparte del estado de los pulsadores.
    [Serializable]
    public class Progress
    {
        public const int Current = 1;
        public int Version = Current;
        public double Air, Seconds;
        public int Presses, Stamp, StampLevel, Face;
        public string Special = "", Power = "", Language = "en";
        public List<string> Specials = new List<string>(), Powers = new List<string>(), Upgrades = new List<string>();
        public List<int> PowerLevels = new List<int>(), UpgradeLevels = new List<int>();
        public double AirForever, WaitForever = 1, StrengthForever = 1;
        public bool Sound = true, Vibration = true, QuietHammers, DemoSeen, Finished;
        public int Hints, Tutorial;   // lo ya explicado, un bit por cosa
    }

    /// Una habilidad que acaba de saltar: lo que hace falta para dibujarla. Los tiempos son segundos desde ahora.
    public sealed class PowerShot
    {
        public string Id;
        public Face Face;
        public Tone Tone;
        /// Celda donde ha caido la pulsacion y lado del sello.
        public int X, Y, Side;
        /// Cruz: largo del brazo y ancho. Giro: radio. Rodillo: ancho. Fiebre: segundos.
        public double Reach, Width, Seconds;
        /// Celdas golpeadas de una en una (rayos, domino) o centros donde cae algo (pelota, lluvia), en orden, con su momento.
        public readonly List<(int x, int y, float delay)> Points = new List<(int, int, float)>();
    }

    /// Reglas del juego. No usa Unity: el mismo codigo lo juegan los bots de Tools/Bot.
    public sealed class Game
    {
        public readonly List<Face> Faces;
        public readonly Progress Save;
        public readonly Random Random;
        /// Version completa. En la demo solo se abren los colores que diga la hoja.
        public bool Full;

        public double Cooldown { get; private set; }
        public double LastWait { get; private set; } = 1;
        public double Charge { get; private set; }
        public double Fever { get; private set; }
        public int Left { get; private set; }
        /// Lo que tarda en bajar un martillo o en caer un rayo: el pulsador se hunde justo entonces.
        public const float HammerSwing = 0.28f, BoltFall = 0.1f, DominoRise = 0.16f;
        public const double RollSeconds = 0.8;
        private double hammers;
        private Tone target;
        private int targetX, targetY;

        /// Un pulsador ha recibido un golpe: cara, celda, segundos hasta que se ve.
        public event Action<Face, int, float> Hit;
        /// Cae un sello: cara, celda de abajo a la izquierda, lado, silueta, segundos, si gira.
        public event Action<Face, int, int, int, string, float, bool> Stamped;
        public event Action<Tone> ToneDone;
        public event Action<Face> FaceDone;
        public event Action<PowerShot> PowerUsed;
        /// Un martillo va a golpear: cara, celda, segundos hasta el golpe.
        public event Action<Face, int, float> Hammered;
        /// Aire ganado por una pulsacion, y si ha sido un golpe limpio.
        public event Action<double, bool> Earned;

        public Game(Progress save, int seed)
        {
            Save = save;
            Random = new Random(seed);
            Faces = Face.LoadAll();
            foreach (string id in Sheet.Rows("Mejoras")) if (!save.Upgrades.Contains(id)) { save.Upgrades.Add(id); save.UpgradeLevels.Add(0); }
            if (save.Presses == 0 && save.Air == 0) save.Air = Sheet.Setting("Partida.AireInicial");
            save.Stamp = Math.Min(save.Stamp, Sheet.Rows("Sellos").Count - 1);
            Recount();
        }

        public void Recount() { Left = 0; foreach (Face face in Faces) Left += face.Left; }

        // ---------- Valores ----------

        public int UpgradeLevel(string id) => Save.UpgradeLevels[Save.Upgrades.IndexOf(id)];

        public double Upgrade(string id) => UpgradeAt(id, UpgradeLevel(id));

        public static double UpgradeAt(string id, int level)
        {
            double start = Sheet.Number("Mejoras", id, "Valor inicial"), step = Sheet.Number("Mejoras", id, "Valor por nivel");
            return Sheet.Text("Mejoras", id, "Cómo crece") == "suma" ? start + step * level : start * Math.Pow(step, level);
        }

        public string StampId => Sheet.Rows("Sellos")[Save.Stamp];
        public int BaseSide => Sheet.Whole("Sellos", StampId, "Lado inicial") + Sheet.Whole("Sellos", StampId, "Lado por nivel") * Save.StampLevel;

        private double SpecialValue(string column) => Save.Special.Length == 0 ? 1 : Sheet.Number("Especiales", Save.Special, column);

        /// Silueta y lado del sello que lleva puesto. Los especiales parten de la superficie del mejor sello.
        public Mask Stamp(out string shape)
        {
            shape = Sheet.Text("Sellos", StampId, "Forma");
            int side = BaseSide;
            if (Save.Special.Length == 0) return Shape.Get(shape, side);
            double area = Shape.Get(shape, side).Count * SpecialValue("Superficie (respecto al mejor sello)");
            shape = Sheet.Text("Especiales", Save.Special, "Forma");
            return Shape.Get(shape, Math.Max(1, (int)Math.Round(Math.Sqrt(area / Shape.Fill(shape)))));
        }

        public double Strength => Upgrade("fuerza") * Save.StrengthForever * SpecialValue("Fuerza (multiplica)");

        public double Wait
        {
            get
            {
                double wait = Sheet.Number("Sellos", StampId, "Espera (s)") * SpecialValue("Espera (multiplica)") * Upgrade("enfriamiento") * Save.WaitForever;
                if (Fever > 0) wait /= Sheet.Setting("Habilidades.FiebreDivide");
                return Math.Max(wait, Sheet.Setting("Pulsacion.EsperaMinima"));
            }
        }

        public double AirPerButton(Face face) => face.Air * Upgrade("aire") * (1 + Save.AirForever);

        public int PowerLevel(string id) { int at = Save.Powers.IndexOf(id); return at < 0 ? -1 : Save.PowerLevels[at]; }

        public static double PowerAt(string id, int level) => Sheet.Number("Habilidades", id, "Potencia inicial") * Math.Pow(Sheet.Number("Habilidades", id, "Potencia por nivel (multiplica)"), level);

        public double ChargePart => Save.Power.Length == 0 ? 0 : Fever > 0 ? 1 : Math.Min(1, Charge / Sheet.Number("Habilidades", Save.Power, "Carga (pulsaciones)"));

        public bool InDemo(Face face) => Full || face.Index < Sheet.Whole("Ajustes", "Demo.Colores", "Valor");

        public bool IsOpen(Face face) => InDemo(face) && (face.Index == 0 || Faces[face.Index - 1].Progress >= face.OpensAt - 1e-9);

        // ---------- Tiempo ----------

        public void Tick(double seconds)
        {
            Save.Seconds += seconds;
            Cooldown = Math.Max(0, Cooldown - seconds);
            Fever = Math.Max(0, Fever - seconds);
            double rate = Upgrade("martillos");
            if (rate <= 0 || target == null) return;
            if (target.Done)
            {
                target = target.Face.Next();
                if (target != null) { targetX = target.X + Math.Min(target.Width, 40) / 2; targetY = target.Y + Math.Min(target.Height, 40) / 2; }
            }
            if (target == null) return;
            hammers += rate * seconds;
            int count = (int)hammers;
            if (count == 0) return;
            hammers -= count;
            Tone tone = target;
            // Cerca de donde se pulsa, para que se vean trabajar; si ahi no queda nada, en cualquier sitio del tono.
            int reach = Reach(Stamp(out _).Side);
            Collect(tone, targetX - reach, targetY - reach, targetX + reach, targetY + reach);
            if (pool.Count < count) Collect(tone);
            RandomHits(tone, count, Strength, 1, HammerSwing, 0.12f, (cell, delay) => Hammered?.Invoke(tone.Face, cell, delay));
            CheckBurst(tone, targetX, targetY);
        }

        /// Hasta donde caen, alrededor de la pulsacion, los martillos, la pelota y la lluvia: lo que suele verse en pantalla.
        private static int Reach(int side) => Math.Max(5, (int)Math.Round(side * Sheet.Setting("Martillos.Alcance")));

        /// Un sitio al azar para algo de lado «small», cerca de «near» y dentro de [from, from + length).
        private int Spot(int near, int reach, int from, int length, int small)
        {
            int most = Math.Max(from, from + length - small), low = Clamp(near - reach - small / 2, from, most), high = Clamp(near + reach - small / 2, from, most);
            return Random.Next(low, high + 1);
        }

        // ---------- Pulsar ----------

        /// Esquina de abajo a la izquierda de cada sello del grupo, centrado en (x, y) y sin salirse de la cara.
        public List<(int x, int y)> Places(Face face, int x, int y, int side)
        {
            int copies = (int)Math.Round(Upgrade("copias")), gap = Sheet.Whole("Ajustes", "Pulsacion.SeparacionCopias", "Valor"), pitch = side + gap;
            int columns = copies > 1 ? 2 : 1, lines = (copies + 1) / 2;
            int left = Clamp(x - (columns * pitch - gap) / 2, 0, face.Side - (columns * pitch - gap)), bottom = Clamp(y - (lines * pitch - gap) / 2, 0, face.Side - (lines * pitch - gap));
            var places = new List<(int, int)>();
            for (int i = 0; i < copies; i++) places.Add((left + i % 2 * pitch, bottom + i / 2 * pitch));
            return places;
        }

        /// Pulsa con el centro del grupo de sellos en la celda (x, y). Devuelve false si todavia no toca o la cara esta cerrada.
        public bool Press(Face face, int x, int y)
        {
            if (Cooldown > 0 || !IsOpen(face) || face.Done) return false;
            Mask mask = Stamp(out string shape);
            double strength = Strength, airTimes = SpecialValue("Aire (multiplica)");
            var places = Places(face, x, y, mask.Side);
            int copies = places.Count;
            var hits = new int[copies];
            int total = 0;
            for (int i = 0; i < copies; i++)
            {
                (int sx, int sy) = places[i];
                Stamped?.Invoke(face, sx, sy, mask.Side, shape, 0f, false);
                total += Apply(face, sx, sy, mask, strength, (a, b) => 0f, out hits[i]);
            }
            // Golpe limpio: cuenta el sello que mejor ha caido, asi las copias que pisan huecos no lo estropean.
            int best = 0;
            foreach (int count in hits) best = Math.Max(best, count);
            bool clean = mask.Count >= Sheet.Setting("Pulsacion.GolpeLimpioMinimo") && best >= Sheet.Setting("Pulsacion.GolpeLimpioDesde") * mask.Count;
            double before = Save.Air;
            Pay(face, total, airTimes * (clean ? 1 + Upgrade("limpio") : 1));

            Tone tone = face.ToneAt(Clamp(x, 0, face.Side - 1), Clamp(y, 0, face.Side - 1));
            if (tone.Done) tone = face.Next();
            if (tone != null) { target = tone; targetX = x; targetY = y; }
            Save.Presses++;
            Save.Face = face.Index;
            LastWait = Cooldown = Wait;
            if (Save.Power.Length > 0 && Fever <= 0 && tone != null && Sheet.Whole("Habilidades", Save.Power, "Activa (1 = sí)") == 1)
            {
                Charge += SpecialValue("Carga de habilidad (multiplica)");
                if (Charge >= Sheet.Number("Habilidades", Save.Power, "Carga (pulsaciones)"))
                {
                    Charge = 0;
                    Use(face, tone, Clamp(x, 0, face.Side - 1), Clamp(y, 0, face.Side - 1), mask, shape, strength, airTimes);
                }
            }
            if (Save.Air > before) Earned?.Invoke(Save.Air - before, clean);
            foreach (Tone each in face.Tones) CheckBurst(each, x, y);
            return true;
        }

        private static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));

        /// Golpea lo que cubre la mascara. Devuelve cuantos se han hundido del todo; «hits», cuantos seguian fuera.
        private int Apply(Face face, int left, int bottom, Mask mask, double strength, Func<int, int, float> delay, out int hits)
        {
            int done = 0;
            hits = 0;
            for (int my = Math.Max(0, -bottom); my < mask.Side && bottom + my < face.Side; my++)
                for (int mx = Math.Max(0, -left); mx < mask.Side && left + mx < face.Side; mx++)
                {
                    int cell = (bottom + my) * face.Side + left + mx;
                    if (!mask.At(mx, my) || face.Health[cell] <= 0) continue;
                    hits++;
                    if (Damage(face, cell, strength, delay(mx, my))) done++;
                }
            return done;
        }

        private bool Damage(Face face, int cell, double strength, float delay)
        {
            float left = (float)(face.Health[cell] - strength);
            bool done = left <= 1e-4f;
            face.Health[cell] = done ? 0 : left;
            if (done) { face.Left--; face.Tones[face.ToneOf[cell]].Left--; Left--; }
            Hit?.Invoke(face, cell, delay);
            return done;
        }

        private void Pay(Face face, int buttons, double times = 1) => Save.Air += buttons * AirPerButton(face) * times;

        // ---------- Habilidades ----------

        private void Use(Face face, Tone tone, int cx, int cy, Mask mask, string shape, double strength, double airTimes)
        {
            string id = Save.Power;
            double power = PowerAt(id, PowerLevel(id));
            int side = mask.Side, done = 0;
            var shot = new PowerShot { Id = id, Face = face, Tone = tone, X = cx, Y = cy, Side = side };
            switch (id)
            {
                case "cruz":
                {
                    int width = Math.Max(1, (int)Math.Round(side * Sheet.Setting("Habilidades.CruzAncho"))), reach = (int)Math.Round(power) + side / 2, low = -(width / 2);
                    shot.Reach = reach;
                    shot.Width = width;
                    for (int along = -reach; along <= reach; along++)
                        for (int across = low; across < low + width; across++)
                        {
                            float delay = Math.Abs(along) * 0.25f / Math.Max(1, reach);
                            done += One(face, cx + along, cy + across, strength, delay);
                            if (along < low || along >= low + width) done += One(face, cx + across, cy + along, strength, delay);
                        }
                    break;
                }
                case "rayos":
                    Collect(tone);
                    RandomHits(tone, (int)Math.Round(power), strength, airTimes, BoltFall, 0.3f, (cell, delay) => shot.Points.Add((cell % face.Side, cell / face.Side, delay)));
                    break;
                case "giro":
                {
                    double radius = Math.Max(0.6, power * side);
                    int reach = (int)Math.Ceiling(radius);
                    shot.Reach = radius;
                    Stamped?.Invoke(face, cx - side / 2, cy - side / 2, side, shape, 0f, true);
                    for (int dy = -reach; dy <= reach; dy++)
                        for (int dx = -reach; dx <= reach; dx++)
                            if (dx * dx + dy * dy <= radius * radius) done += One(face, cx + dx, cy + dy, strength, (float)((Math.Atan2(dy, dx) / Math.PI + 1) * 0.2));
                    break;
                }
                case "domino": done += Chain(face, tone, cx, cy, (int)Math.Round(power), strength, shot.Points); break;
                case "pelota":
                case "lluvia":
                {
                    bool ball = id == "pelota";
                    int small = Math.Max(1, (int)Math.Round(side * Sheet.Setting(ball ? "Habilidades.PelotaTamano" : "Habilidades.LluviaTamano")));
                    string form = ball ? "circulo" : shape;
                    Mask stamp = Shape.Get(form, small);
                    int times = (int)Math.Round(power);
                    for (int i = 0; i < times; i++)
                    {
                        int x = Spot(cx, Reach(side), tone.X, tone.Width, small), y = Spot(cy, Reach(side), tone.Y, tone.Height, small);
                        float delay = ball ? 0.22f + i * 0.22f : 0.2f + i * 0.6f / times;
                        shot.Points.Add((x + small / 2, y + small / 2, delay));
                        shot.Width = small;
                        if (!ball) Stamped?.Invoke(face, x, y, small, form, delay, false);
                        done += Apply(face, x, y, stamp, strength, (a, b) => delay, out _);
                    }
                    break;
                }
                case "rodillo":
                {
                    int width = Math.Max(1, (int)Math.Round(power));
                    shot.Width = width;
                    for (int x = tone.X; x < tone.X + tone.Width; x++)
                        for (int y = cy - width / 2; y < cy - width / 2 + width; y++) done += One(face, x, y, strength, (float)((x + 0.5 - tone.X) * RollSeconds / tone.Width));
                    break;
                }
                case "fiebre": shot.Seconds = Fever = power; Cooldown = Math.Min(Cooldown, Wait); break;
                default: throw new InvalidOperationException("Habilidad desconocida en la hoja: " + id);
            }
            Pay(face, done, airTimes);
            PowerUsed?.Invoke(shot);
        }

        private int One(Face face, int x, int y, double strength, float delay)
        {
            if (x < 0 || y < 0 || x >= face.Side || y >= face.Side) return 0;
            int cell = y * face.Side + x;
            return face.Health[cell] > 0 && Damage(face, cell, strength, delay) ? 1 : 0;
        }

        private readonly List<int> pool = new List<int>();

        private void Collect(Tone tone) => Collect(tone, tone.X, tone.Y, tone.X + tone.Width - 1, tone.Y + tone.Height - 1);

        /// Los pulsadores del tono que siguen fuera, dentro de un rectangulo.
        private void Collect(Tone tone, int left, int bottom, int right, int top)
        {
            pool.Clear();
            left = Math.Max(left, tone.X);
            right = Math.Min(right, tone.X + tone.Width - 1);
            for (int y = Math.Max(bottom, tone.Y); y <= Math.Min(top, tone.Y + tone.Height - 1); y++)
                for (int x = left, cell = y * tone.Face.Side + left; x <= right; x++, cell++)
                    if (tone.Face.Health[cell] > 0) pool.Add(cell);
        }

        /// Golpea al azar entre los que haya recogido Collect.
        private void RandomHits(Tone tone, int count, double strength, double airTimes, float start, float spread, Action<int, float> seen)
        {
            count = Math.Min(count, pool.Count);
            int done = 0;
            for (int i = 0; i < count; i++)
            {
                int pick = Random.Next(i, pool.Count);
                (pool[i], pool[pick]) = (pool[pick], pool[i]);
                float delay = start + (float)Random.NextDouble() * spread;
                if (Damage(tone.Face, pool[i], strength, delay)) done++;
                seen(pool[i], delay);
            }
            Pay(tone.Face, done, airTimes);
        }

        /// Domino: empieza en el pulsador del tono mas cercano y sigue por los vecinos que quedan fuera.
        private int Chain(Face face, Tone tone, int cx, int cy, int count, double strength, List<(int, int, float)> points)
        {
            Collect(tone);
            if (pool.Count == 0) return 0;
            int start = pool[0];
            long nearest = long.MaxValue;
            foreach (int cell in pool)
            {
                long dx = cell % face.Side - cx, dy = cell / face.Side - cy, distance = dx * dx + dy * dy;
                if (distance < nearest) { nearest = distance; start = cell; }
            }
            var queue = new Queue<int>();
            var seen = new HashSet<int> { start };
            queue.Enqueue(start);
            int done = 0;
            for (int step = 0; step < count && queue.Count > 0; step++)
            {
                int cell = queue.Dequeue(), x = cell % face.Side, y = cell / face.Side;
                float delay = DominoRise + step * 0.6f / count;
                if (Damage(face, cell, strength, delay)) done++;
                points.Add((x, y, delay));
                if (x > 0) Look(cell - 1);
                if (x < face.Side - 1) Look(cell + 1);
                if (y > 0) Look(cell - face.Side);
                if (y < face.Side - 1) Look(cell + face.Side);
            }
            return done;

            void Look(int next) { if (face.Health[next] > 0 && seen.Add(next)) queue.Enqueue(next); }
        }

        // ---------- Tonos ----------

        private void CheckBurst(Tone tone, int x, int y)
        {
            if (tone.Rewarded) return;
            double needed = Math.Max(Sheet.Setting("Reventon.Minimo"), Upgrade("reventon"));
            if (tone.Left > 0 && tone.Progress < needed) return;
            Collect(tone);
            float seconds = (float)Sheet.Setting("Reventon.Segundos");
            double longest = Math.Max(1, Math.Sqrt(tone.Width * tone.Width + tone.Height * tone.Height));
            foreach (int cell in pool)
            {
                int dx = cell % tone.Face.Side - x, dy = cell / tone.Face.Side - y;
                Damage(tone.Face, cell, double.MaxValue, (float)Math.Min(1, Math.Sqrt(dx * dx + dy * dy) / longest) * seconds);
            }
            Pay(tone.Face, pool.Count);
            Reward(tone);
            tone.Rewarded = true;
            ToneDone?.Invoke(tone);
            if (tone.Face.Done) FaceDone?.Invoke(tone.Face);
        }

        private void Reward(Tone tone)
        {
            string value = tone.PrizeValue;
            Sheet.Parse(value, out double number);
            switch (tone.Prize)
            {
                case "Aire": Pay(tone.Face, tone.Total, number); break;
                case "AirePermanente": Save.AirForever += number; break;
                case "Enfriamiento": Save.WaitForever *= 1 - number; break;
                case "Fuerza": Save.StrengthForever *= 1 + number; break;
                case "Sello": if (!Save.Specials.Contains(value)) Save.Specials.Add(value); break;
                case "Habilidad":
                    if (!Save.Powers.Contains(value)) { Save.Powers.Add(value); Save.PowerLevels.Add(0); }
                    if (Save.Power.Length == 0) Save.Power = value;
                    break;
                case "Final": Save.Finished = true; break;
                default: throw new InvalidOperationException($"Premio desconocido en el tono {tone.Id}: {tone.Prize}");
            }
        }

        public void Equip(string special) { if (special.Length == 0 || Save.Specials.Contains(special)) Save.Special = special; }

        public void EquipPower(string id) { if (Save.Powers.Contains(id) && Save.Power != id) { Save.Power = id; Charge = 0; Fever = 0; } }

        // ---------- Compras ----------

        /// Lo que cuesta el siguiente nivel; negativo si no queda ninguno.
        public double StampLevelCost => Save.StampLevel >= Sheet.Whole("Sellos", StampId, "Niveles") ? -1 : Cost("Sellos", StampId, Save.StampLevel);
        public double NextStampCost => Save.Stamp + 1 >= Sheet.Rows("Sellos").Count ? -1 : Sheet.Number("Sellos", Sheet.Rows("Sellos")[Save.Stamp + 1], "Precio");
        /// Pulsadores que hundira de una vez el siguiente sello, con las copias que ya tiene.
        public int NextStampHits
        {
            get
            {
                string next = Sheet.Rows("Sellos")[Save.Stamp + 1];
                return Shape.Get(Sheet.Text("Sellos", next, "Forma"), Sheet.Whole("Sellos", next, "Lado inicial")).Count * (int)Math.Round(Upgrade("copias"));
            }
        }
        public double UpgradeCost(string id) => UpgradeLevel(id) >= Sheet.Whole("Mejoras", id, "Niveles") || !UpgradeOpen(id) ? -1 : Cost("Mejoras", id, UpgradeLevel(id));
        public double PowerCost(string id) => PowerLevel(id) < 0 || PowerLevel(id) >= Sheet.Whole("Habilidades", id, "Niveles") ? -1 : Cost("Habilidades", id, PowerLevel(id));

        public bool UpgradeOpen(string id)
        {
            string face = Sheet.Text("Mejoras", id, "Se abre en");
            foreach (Face each in Faces) if (each.Id == face) return IsOpen(each);
            throw new KeyNotFoundException("La mejora " + id + " se abre en una cara que no existe: " + face);
        }

        private static double Cost(string tab, string id, int level) => Math.Round(Sheet.Number(tab, id, "Coste del primer nivel") * Math.Pow(Sheet.Number(tab, id, "Encarece por nivel (multiplica)"), level));

        private bool Spend(double cost) { if (cost < 0 || Save.Air < cost) return false; Save.Air -= cost; return true; }

        public bool BuyStampLevel() { if (!Spend(StampLevelCost)) return false; Save.StampLevel++; return true; }
        public bool BuyNextStamp() { if (!Spend(NextStampCost)) return false; Save.Stamp++; Save.StampLevel = 0; return true; }
        public bool BuyUpgrade(string id) { if (!Spend(UpgradeCost(id))) return false; Save.UpgradeLevels[Save.Upgrades.IndexOf(id)]++; return true; }
        public bool BuyPower(string id) { if (!Spend(PowerCost(id))) return false; Save.PowerLevels[Save.Powers.IndexOf(id)]++; return true; }
    }
}
