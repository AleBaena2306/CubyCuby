using System;
using System.Collections.Generic;
using System.Globalization;

namespace CubyCuby.Core
{
    /// Que pulsadores cubre un sello de «Side» de lado. Fila 0 = abajo.
    public sealed class Mask
    {
        public int Side, Count;
        public bool[] Cells;
        public bool At(int x, int y) => Cells[y * Side + x];
    }

    /// Siluetas de los sellos, sacadas de los modelos de Blender (Tools/formas.py), en un cuadrado de lado 2.
    public static class Shape
    {
        private static readonly Dictionary<string, List<double[]>> Outlines = new Dictionary<string, List<double[]>>();
        private static readonly Dictionary<(string, int), Mask> Masks = new Dictionary<(string, int), Mask>();

        public static void Load(string text)
        {
            Outlines.Clear();
            Masks.Clear();
            foreach (string line in text.Replace("\r", "").Split('\n'))
            {
                string[] parts = line.Split('\t');
                if (parts.Length < 2) continue;
                var rings = new List<double[]>();
                for (int i = 1; i < parts.Length; i++)
                {
                    string[] numbers = parts[i].Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
                    rings.Add(Array.ConvertAll(numbers, n => double.Parse(n, CultureInfo.InvariantCulture)));
                }
                Outlines[parts[0]] = rings;
            }
        }

        public static Mask Get(string shape, int side)
        {
            side = Math.Max(1, side);
            var key = (shape, side);
            if (Masks.TryGetValue(key, out Mask mask)) return mask;
            mask = new Mask { Side = side, Cells = new bool[side * side] };
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                    if (side <= 2 || Inside(shape, (x + 0.5) * 2 / side - 1, (y + 0.5) * 2 / side - 1)) { mask.Cells[y * side + x] = true; mask.Count++; }
            return Masks[key] = mask;
        }

        /// Punto dentro de la silueta (par-impar, asi los agujeros se descuentan solos).
        public static bool Inside(string shape, double x, double y)
        {
            if (!Outlines.TryGetValue(shape, out List<double[]> rings)) throw new KeyNotFoundException("No existe la silueta " + shape);
            bool inside = false;
            foreach (double[] ring in rings)
                for (int i = 0, j = ring.Length - 2; i < ring.Length; j = i, i += 2)
                    if (ring[i + 1] > y != ring[j + 1] > y && x < (ring[j] - ring[i]) * (y - ring[i + 1]) / (ring[j + 1] - ring[i + 1]) + ring[i]) inside = !inside;
            return inside;
        }

        /// Ancho de una silueta (2 = todo su cuadrado).
        public static double Width(string shape)
        {
            double min = double.MaxValue, max = double.MinValue;
            double[] ring = Outlines[shape][0];
            for (int i = 0; i < ring.Length; i += 2) { min = Math.Min(min, ring[i]); max = Math.Max(max, ring[i]); }
            return max - min;
        }

        /// Parte de su cuadrado que cubre una silueta.
        public static double Fill(string shape) { Mask mask = Get(shape, 48); return mask.Count / (48.0 * 48.0); }
    }
}
