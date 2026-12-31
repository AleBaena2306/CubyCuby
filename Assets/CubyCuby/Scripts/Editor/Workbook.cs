using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace CubyCuby.EditorTools
{
    /// Lector minimo de .xlsx (es un zip con XML). Sirve para Excel, LibreOffice y Google Sheets.
    public static class Workbook
    {
        private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private static readonly XNamespace Package = "http://schemas.openxmlformats.org/package/2006/relationships";

        /// Pestanas en orden; cada una, filas de celdas como texto.
        public static List<(string name, List<List<string>> rows)> Read(string path)
        {
            // Compartido: se puede leer con el Excel abierto.
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var zip = new ZipArchive(file, ZipArchiveMode.Read);
            XDocument Xml(string name) { ZipArchiveEntry entry = zip.GetEntry(name); if (entry == null) return null; using Stream stream = entry.Open(); return XDocument.Load(stream); }

            List<string> shared = Xml("xl/sharedStrings.xml")?.Root.Elements(Main + "si").Select(Plain).ToList() ?? new List<string>();
            XDocument book = Xml("xl/workbook.xml") ?? throw new InvalidDataException("No es un Excel: " + path);
            Dictionary<string, string> links = Xml("xl/_rels/workbook.xml.rels").Root.Elements(Package + "Relationship").ToDictionary(r => (string)r.Attribute("Id"), r => (string)r.Attribute("Target"));
            var result = new List<(string, List<List<string>>)>();
            foreach (XElement sheet in book.Descendants(Main + "sheet"))
            {
                string target = links[(string)sheet.Attribute(Rel + "id")];
                XDocument page = Xml(target.StartsWith("/", StringComparison.Ordinal) ? target.Substring(1) : "xl/" + target);
                if (page == null) continue;
                var rows = new List<List<string>>();
                foreach (XElement row in page.Descendants(Main + "row"))
                {
                    int number = (int?)row.Attribute("r") ?? rows.Count + 1;
                    while (rows.Count < number) rows.Add(new List<string>());
                    List<string> cells = rows[number - 1];
                    foreach (XElement cell in row.Elements(Main + "c"))
                    {
                        int column = Column((string)cell.Attribute("r"), cells.Count);
                        while (cells.Count <= column) cells.Add("");
                        string type = (string)cell.Attribute("t"), value = (string)cell.Element(Main + "v") ?? "";
                        cells[column] = type == "s" && value.Length > 0 ? shared[int.Parse(value)] : type == "inlineStr" ? Plain(cell.Element(Main + "is")) : value;
                    }
                }
                result.Add(((string)sheet.Attribute("name"), rows));
            }
            return result;
        }

        private static string Plain(XElement text)
        {
            if (text == null) return "";
            var all = new StringBuilder();
            foreach (XElement part in text.Descendants(Main + "t")) if (part.Parent.Name != Main + "rPh") all.Append(part.Value);
            return all.ToString();
        }

        private static int Column(string place, int next)
        {
            if (string.IsNullOrEmpty(place)) return next;
            int column = 0;
            foreach (char letter in place) { if (letter < 'A' || letter > 'Z') break; column = column * 26 + letter - 'A' + 1; }
            return column - 1;
        }

        /// Las lineas que lee el juego: «pestana|fila|columna<TAB>valor».
        public static string ToSheet(string path)
        {
            var text = new StringBuilder();
            int version = 0;
            foreach (var (name, rows) in Read(path))
            {
                if (name == "Publicar")
                {
                    if (rows.Count > 2 && rows[2].Count > 1) int.TryParse(rows[2][1], out version);
                    continue;
                }
                if (rows.Count == 0) continue;
                int id = rows[0].IndexOf("Id");
                if (id < 0) continue;
                foreach (List<string> row in rows.Skip(1))
                {
                    if (row.Count <= id || row[id].Length == 0) continue;
                    for (int c = 0; c < row.Count && c < rows[0].Count; c++)
                        if (c != id && rows[0][c].Length > 0 && row[c].Length > 0)
                            text.Append(name).Append('|').Append(row[id]).Append('|').Append(rows[0][c]).Append('\t').Append(row[c].Replace("\r", "").Replace("\n", "\\n")).Append('\n');
                }
            }
            return Core.Sheet.Header + " " + version + "\n" + text;
        }
    }
}
