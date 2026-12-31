using System;
using System.Collections.Generic;

namespace CubyCuby.Core
{
    public sealed class Tone
    {
        public Face Face;
        public string Id, Color, Prize, PrizeValue;
        public int Index, X, Y, Width, Height, Left;
        public int Total => Width * Height;
        public bool Done => Left == 0;
        public double Progress => 1.0 - Left / (double)Total;
        /// Ya se ha dado su premio. Un tono guardado a cero lo tiene dado.
        public bool Rewarded;
        public bool Contains(int x, int y) => x >= X && x < X + Width && y >= Y && y < Y + Height;
    }

    /// Una cara del cubo: una cuadricula de pulsadores repartida en tonos.
    public sealed class Face
    {
        public string Id, Color;
        public int Index, Side, Left;
        public double Hardness, Air, OpensAt;
        /// Golpes de fuerza 1 que le quedan a cada pulsador; 0 = hundido. Celda = y * Side + x.
        public float[] Health;
        /// Tono de cada celda.
        public byte[] ToneOf;
        public readonly List<Tone> Tones = new List<Tone>();
        public int Total => Side * Side;
        public double Progress => 1.0 - Left / (double)Total;
        public bool Done => Left == 0;

        public Tone ToneAt(int x, int y) => Tones[ToneOf[y * Side + x]];

        /// El primer tono sin terminar: el Excel los ordena de menor a mayor.
        public Tone Next() { foreach (Tone tone in Tones) if (!tone.Done) return tone; return null; }

        public static List<Face> LoadAll()
        {
            var faces = new List<Face>();
            foreach (string id in Sheet.Rows("Caras"))
            {
                var face = new Face
                {
                    Id = id, Index = faces.Count, Color = Sheet.Text("Caras", id, "Color"),
                    Hardness = Sheet.Number("Caras", id, "Dureza (golpes con fuerza 1)"),
                    Air = Sheet.Number("Caras", id, "Aire por pulsador"),
                    OpensAt = Sheet.Number("Caras", id, "Se abre con esta parte de la anterior")
                };
                foreach (string row in Sheet.Rows("Tonos"))
                {
                    if (!row.StartsWith(id + ".", StringComparison.Ordinal)) continue;
                    int N(string column) => Sheet.Whole("Tonos", row, column);
                    var tone = new Tone { Face = face, Id = row, Index = face.Tones.Count, X = N("X"), Y = N("Y"), Width = N("Ancho"), Height = N("Alto"), Color = Sheet.Text("Tonos", row, "Color"), Prize = Sheet.Text("Tonos", row, "Premio"), PrizeValue = Sheet.Text("Tonos", row, "Valor del premio") };
                    tone.Left = tone.Total;
                    face.Side = Math.Max(face.Side, tone.X + tone.Width);
                    face.Tones.Add(tone);
                }
                face.Left = face.Total;
                face.ToneOf = new byte[face.Total];
                face.Health = new float[face.Total];
                int covered = 0;
                foreach (Tone tone in face.Tones)
                    for (int y = tone.Y; y < tone.Y + tone.Height; y++)
                        for (int x = tone.X; x < tone.X + tone.Width; x++)
                        {
                            if (y >= face.Side) throw new FormatException("El tono " + tone.Id + " se sale de su cara");
                            face.ToneOf[y * face.Side + x] = (byte)tone.Index;
                            covered++;
                        }
                if (covered != face.Total) throw new FormatException($"Los tonos de {id} suman {covered} pulsadores y la cara tiene {face.Total}: hay huecos o tonos encima de otros");
                for (int i = 0; i < face.Total; i++) face.Health[i] = (float)face.Hardness;
                faces.Add(face);
            }
            return faces;
        }

        /// Estado en un byte por pulsador, para guardar la partida.
        public byte[] Pack()
        {
            var data = new byte[Total];
            for (int i = 0; i < data.Length; i++) data[i] = Health[i] <= 0 ? (byte)0 : (byte)Math.Max(1, Math.Min(255, Math.Ceiling(Health[i] / Hardness * 255)));
            return data;
        }

        public void Unpack(byte[] data)
        {
            if (data == null || data.Length != Total) return;
            Left = 0;
            foreach (Tone tone in Tones) tone.Left = 0;
            for (int i = 0; i < data.Length; i++)
            {
                Health[i] = (float)(data[i] / 255.0 * Hardness);
                if (data[i] == 0) continue;
                Left++;
                Tones[ToneOf[i]].Left++;
            }
            foreach (Tone tone in Tones) tone.Rewarded = tone.Done;
        }
    }
}
