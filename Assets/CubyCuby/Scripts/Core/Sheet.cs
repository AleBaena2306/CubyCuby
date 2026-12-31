using System;
using System.Collections.Generic;
using System.Globalization;

namespace CubyCuby.Core
{
    /// Todas las cifras y textos del juego. Vienen del Excel de Balanceo, convertido a lineas «pestana|fila|columna<TAB>valor».
    /// No hay cifras de juego escritas en el codigo: si falta una, se avisa con su nombre exacto.
    public static class Sheet
    {
        public const string Header = "CUBYCUBY-BALANCE";

        private static readonly Dictionary<string, string> Cells = new Dictionary<string, string>();
        private static readonly Dictionary<(string, string, string), double> Numbers = new Dictionary<(string, string, string), double>();   // ya leidos
        private static readonly Dictionary<string, List<string>> Tabs = new Dictionary<string, List<string>>();

        public static int Version { get; private set; }

        public static bool Load(string text)
        {
            if (string.IsNullOrEmpty(text) || !text.StartsWith(Header, StringComparison.Ordinal)) return false;
            Cells.Clear();
            Tabs.Clear();
            Numbers.Clear();
            string[] lines = text.Split('\n');
            int.TryParse(lines[0].Substring(Header.Length).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int version);
            Version = version;
            for (int i = 1; i < lines.Length; i++)
            {
                int cut = lines[i].IndexOf('\t');
                if (cut <= 0) continue;
                string key = lines[i].Substring(0, cut);
                string[] parts = key.Split('|');
                if (parts.Length != 3) continue;
                Cells[key] = lines[i].Substring(cut + 1).TrimEnd('\r');
                if (!Tabs.TryGetValue(parts[0], out List<string> rows)) Tabs[parts[0]] = rows = new List<string>();
                if (rows.Count == 0 || rows[rows.Count - 1] != parts[1]) rows.Add(parts[1]);
            }
            return true;
        }

        /// Filas de una pestana, en el orden del Excel.
        public static IReadOnlyList<string> Rows(string tab) =>
            Tabs.TryGetValue(tab, out List<string> rows) ? rows : throw new KeyNotFoundException("Falta la pestaña " + tab + " en la hoja de balanceo");

        public static string Text(string tab, string row, string column) =>
            Cells.TryGetValue(tab + "|" + row + "|" + column, out string value) ? value
                : throw new KeyNotFoundException($"Falta en la hoja de balanceo: pestaña {tab}, fila {row}, columna {column}");

        public static bool Has(string tab, string row, string column) => Cells.ContainsKey(tab + "|" + row + "|" + column);

        public static double Number(string tab, string row, string column)
        {
            if (Numbers.TryGetValue((tab, row, column), out double value)) return value;
            string text = Text(tab, row, column);
            if (!Parse(text, out value)) throw new FormatException($"«{text}» no es un número: pestaña {tab}, fila {row}, columna {column}");
            return Numbers[(tab, row, column)] = value;
        }

        public static bool Parse(string text, out double value) =>
            double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        public static int Whole(string tab, string row, string column) => (int)Math.Round(Number(tab, row, column));

        public static double Setting(string id) => Number("Ajustes", id, "Valor");
    }
}
