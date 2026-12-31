using System;
using CubyCuby.Core;
using UnityEngine;

namespace CubyCuby
{
    /// Textos de la pestana Textos de la hoja. Lo que falte en un idioma sale en ingles.
    public static class Lang
    {
        public static readonly string[] Codes = { "en", "es" };
        public static string Current = "en";

        public static string Get(string key)
        {
            if (Sheet.Has("Textos", key, Current)) return Sheet.Text("Textos", key, Current);
            if (Sheet.Has("Textos", key, "en")) return Sheet.Text("Textos", key, "en");
            Debug.LogError("[CubyCuby] Falta el texto " + key);
            return key;
        }

        public static string Get(string key, params object[] values)
        {
            string text = Get(key);
            try { return string.Format(text, values); }
            catch (FormatException) { Debug.LogError("[CubyCuby] Texto mal escrito en la hoja: " + key); return text; }
        }

        public static string Next() => Codes[(Array.IndexOf(Codes, Current) + 1) % Codes.Length];

        private static readonly string[] Units = { "", "K", "M", "B", "T" };

        /// 1234 da 1,234 y 45600 da 45.6K
        public static string Number(double value)
        {
            var culture = System.Globalization.CultureInfo.GetCultureInfo("");
            string text;
            if (Math.Abs(value) < 10000) text = Math.Floor(value).ToString("N0", culture);
            else
            {
                int unit = 0;
                while (Math.Abs(value) >= 1000 && unit < Units.Length - 1) { value /= 1000; unit++; }
                double shown = Math.Floor(value * (value < 10 ? 100 : value < 100 ? 10 : 1)) / (value < 10 ? 100 : value < 100 ? 10 : 1);
                text = shown.ToString("0.##", culture) + Units[unit];
            }
            return Current == "es" ? text.Replace(',', '_').Replace('.', ',').Replace('_', '.') : text;
        }

        public static string Whole(double value) { string text = value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture); return Current == "es" ? text.Replace(',', '.') : text; }

        public static string Decimal(double value) { string text = value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture); return Current == "es" ? text.Replace('.', ',') : text; }

        public static string Percent(double part) => Math.Round(part * 100).ToString("0") + (Current == "es" ? " %" : "%");
    }
}
