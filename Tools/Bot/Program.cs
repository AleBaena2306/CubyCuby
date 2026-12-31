using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CubyCuby.Core;

/// Juega la partida entera con el codigo real del juego. Uso, desde la raiz del proyecto:
///   dotnet run -c Release --project Tools/Bot -- [partidas] [demo]
public static class Program
{
    private sealed class Run { public double Minutes; public int Presses, Buys, Side; public double Gap, First; public readonly List<string> Marks = new List<string>(); }

    public static int Main(string[] args)
    {
        const string data = "Assets/CubyCuby/Resources/Balance/";
        if (!Sheet.Load(File.ReadAllText(data + "balance.txt"))) { Console.Error.WriteLine("balance.txt no es una hoja de balanceo"); return 1; }
        Shape.Load(File.ReadAllText(data + "shapes.txt"));
        int games = args.Length > 0 && int.TryParse(args[0], out int n) ? n : 1;
        bool demo = args.Contains("demo");
        bool stuck = false;
        foreach (var (name, looks, active) in new[] { ("Corriente", 4, .8), ("Experto", 10, .92), ("Tranquilo", 2, .62) })
        {
            var runs = Enumerable.Range(1, games).Select(seed => Play(seed, looks, active, demo)).ToList();
            stuck |= runs.Any(r => r == null);
            var done = runs.Where(r => r != null).ToList();
            if (done.Count == 0) { Console.WriteLine(name + ": atascado"); continue; }
            Console.WriteLine($"{name}: {done.Average(r => r.Minutes):0.0} min, {done.Average(r => r.Presses):0} pulsaciones, {done.Average(r => r.Buys):0} compras, primera a los {done.Average(r => r.First):0} s, rato más largo sin comprar {done.Average(r => r.Gap):0.0} min, lado final {done[0].Side}");
            Console.WriteLine("  " + string.Join(" · ", done[0].Marks));
        }
        return stuck ? 1 : 0;
    }

    private static Run Play(int seed, int looks, double active, bool demo)
    {
        var random = new Random(seed * 7919);
        var game = new Game(new Progress(), seed) { Full = !demo };
        var run = new Run();
        double seconds = 0, lastBuy = 0;
        int goal = demo ? Sheet.Whole("Ajustes", "Demo.Colores", "Valor") : game.Faces.Count;
        game.FaceDone += face => run.Marks.Add($"{face.Id} {seconds / 60:0}");
        while (game.Faces.Take(goal).Any(f => !f.Done))
        {
            if (seconds > 6 * 3600) return null;
            Face face = game.Faces.First(f => !f.Done);
            Tone tone = face.Next();
            Mask mask = game.Stamp(out _);
            var free = new List<int>();
            for (int y = tone.Y; y < tone.Y + tone.Height; y++) for (int x = tone.X; x < tone.X + tone.Width; x++) if (face.Health[y * face.Side + x] > 0) free.Add(y * face.Side + x);
            int best = -1, bx = 0, by = 0;
            for (int i = 0; i < looks; i++)
            {
                int cell = free[random.Next(free.Count)], x = cell % face.Side + random.Next(-mask.Side / 2, mask.Side / 2 + 1), y = cell / face.Side + random.Next(-mask.Side / 2, mask.Side / 2 + 1), count = 0;
                foreach (var (left, bottom) in game.Places(face, x, y, mask.Side))
                    for (int my = 0; my < mask.Side && bottom + my < face.Side; my++) for (int mx = 0; mx < mask.Side && left + mx < face.Side; mx++)
                        if (left + mx >= 0 && bottom + my >= 0 && mask.At(mx, my) && face.Health[(bottom + my) * face.Side + left + mx] > 0) count++;
                if (count > best) { best = count; bx = x; by = y; }
            }
            if (!game.Press(face, bx, by)) throw new InvalidOperationException("La pulsación no ha entrado");
            run.Presses++;
            double step = game.LastWait / active;
            seconds += step;
            game.Tick(step);
            if (run.Presses % 40 == 0) Choose(game, face);
            while (Buy(game, face))
            {
                seconds += 1.5;
                if (run.Buys++ == 0) run.First = seconds;
                run.Gap = Math.Max(run.Gap, (seconds - lastBuy) / 60);
                lastBuy = seconds;
            }
        }
        if (!demo && game.Left != 0) throw new InvalidOperationException("La partida acaba y quedan " + game.Left);
        run.Minutes = seconds / 60;
        run.Side = game.BaseSide;
        return run;
    }

    /// Se pone el sello que mas hunde por segundo en esta cara.
    private static void Choose(Game game, Face face)
    {
        double best = 0; string pick = "";
        foreach (string id in new[] { "" }.Concat(game.Save.Specials))
        {
            game.Equip(id);
            double S(string c) => id.Length == 0 ? 1 : Sheet.Number("Especiales", id, c);
            double value = game.Stamp(out _).Count / Math.Ceiling(face.Hardness / game.Strength - 1e-9) / game.Wait * Math.Pow(S("Aire (multiplica)"), .35) * Math.Pow(S("Carga de habilidad (multiplica)"), .45);
            if (value > best) { best = value; pick = id; }
        }
        game.Equip(pick);
    }

    /// Compra siempre lo mas barato que le sirve.
    private static bool Buy(Game game, Face face)
    {
        var offers = new List<(double cost, Func<bool> buy)> { (game.StampLevelCost, game.BuyStampLevel), (game.NextStampCost, game.BuyNextStamp) };
        double needed = game.Faces[Math.Min(face.Index + 1, game.Faces.Count - 1)].Hardness;
        foreach (string id in Sheet.Rows("Mejoras")) if (id != "fuerza" || game.Strength < needed) offers.Add((game.UpgradeCost(id), () => game.BuyUpgrade(id)));
        if (game.Save.Power.Length > 0) offers.Add((game.PowerCost(game.Save.Power), () => game.BuyPower(game.Save.Power)));
        var open = offers.Where(o => o.cost >= 0).OrderBy(o => o.cost).ToList();
        return open.Count > 0 && open[0].buy();
    }
}
