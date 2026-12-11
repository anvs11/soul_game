using UnityEngine;

namespace Game.UI
{
    internal static class CityDepartureArt
    {
        private const int Width = 268;
        private const int Height = 108;
        private static readonly Color32 Ink = new Color32(20, 32, 36, 255);
        private static readonly Color32 Brass = new Color32(235, 184, 108, 255);

        internal static Texture2D Draw(int frame)
        {
            var pixels = new Color32[Width * Height];
            if (frame == 0) Shelter(pixels);
            else Street(pixels, frame == 2);
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = "CITY departure " + frame,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        internal static Texture2D RouteMap()
        {
            var pixels = new Color32[Width * Height];
            Fill(pixels, 0, 0, Width, Height, 195, 175, 134);
            for (int line = 8; line < Width; line += 13) Fill(pixels, line, 0, 1, Height, 184, 164, 125);
            for (int line = 3; line < Height; line += 13) Fill(pixels, 0, line, Width, 1, 184, 164, 125);
            for (int x = 26; x <= 242; x += 4)
                Fill(pixels, x, 52 + Mathf.RoundToInt(Mathf.Sin((x - 26) * Mathf.PI / 54) * 19), 2, 2, Ink);
            for (int i = 0; i < 5; i++)
                Fill(pixels, 23 + i * 54, 49, 7, 7, i == 0 ? new Color32(143, 60, 42, 255) : Ink);
            for (int i = 0; i < 32; i++)
            {
                float angle = i * Mathf.PI / 16;
                Fill(pixels, 26 + Mathf.RoundToInt(Mathf.Cos(angle) * 10),
                    52 + Mathf.RoundToInt(Mathf.Sin(angle) * 10), 2, 2, 143, 60, 42);
            }
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = "Карта маршрута",
                filterMode = FilterMode.Point
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static void Shelter(Color32[] pixels)
        {
            Fill(pixels, 0, 0, Width, Height, 48, 57, 55);
            Fill(pixels, 0, 0, Width, 50, 37, 45, 46);
            for (int x = 0; x < Width; x += 16) Fill(pixels, x, 0, 1, 50, 29, 38, 40);
            for (int y = 8; y < 50; y += 12) Fill(pixels, 0, y, Width, 1, 29, 38, 40);
            Fill(pixels, 0, 48, Width, 5, 65, 72, 66);
            for (int x = 8; x < Width - 8; x += 24) Fill(pixels, x, 101, 18, 2, 66, 75, 70);

            Fill(pixels, 109, 39, 50, 63, Ink);
            Fill(pixels, 113, 43, 42, 55, 87, 100, 96);
            Fill(pixels, 116, 46, 36, 47, 42, 62, 65);
            Fill(pixels, 148, 58, 2, 5, Brass);
            for (int i = 0; i < 13; i++)
            {
                Fill(pixels, 128 + i, 69 + i, 2, 2, Brass);
                Fill(pixels, 140 - i, 69 + i, 2, 2, Brass);
            }
            Fill(pixels, 121, 94, 26, 2, Brass);

            Fill(pixels, 16, 49, 70, 24, Ink);
            Fill(pixels, 20, 52, 62, 17, 91, 61, 43);
            Fill(pixels, 23, 55, 56, 9, 127, 83, 54);
            Fill(pixels, 33, 24, 53, 17, 117, 83, 53);
            Fill(pixels, 38, 27, 38, 11, 198, 164, 112);
            for (int i = 0; i < 5; i++) Fill(pixels, 42 + i * 7, 31 + i % 2 * 3, 2, 2, Ink);
            Fill(pixels, 183, 41, 58, 17, Ink);
            Fill(pixels, 187, 44, 50, 9, 109, 107, 82);
            Fill(pixels, 189, 53, 15, 2, Brass);
            Fill(pixels, 217, 51, 12, 4, 104, 151, 145);
            Person(pixels, 98, 11);
            for (int i = 0; i < 4; i++)
            {
                int x = 168 + i * 22;
                Fill(pixels, x, 13, 17, 16, 97, 77, 61);
                Fill(pixels, x + 1, 14, 15, 9, 124, 91, 67);
                Person(pixels, x + 2, 12, subdued: true);
            }
        }

        private static void Street(Color32[] pixels, bool arrived)
        {
            Fill(pixels, 0, 0, Width, Height, 30, 45, 55);
            Fill(pixels, 0, 91, Width, 17, 50, 67, 74);
            Fill(pixels, 198, 92, 12, 12, Brass);
            for (int block = 0; block < 10; block++)
            {
                int x = block * 28;
                int top = 69 + block * 13 % 25;
                Fill(pixels, x, 43, 25, top - 43, 46 + block * 5 % 42, 62, 65);
                Fill(pixels, x, top - 2, 25, 2, 36, 47, 51);
                for (int y = 51; y <= top - 9; y += 12)
                    for (int window = 3; window <= 19; window += 8)
                        Fill(pixels, x + window, y, 4, 6, window == 11 ? Brass : Ink);
            }
            Fill(pixels, 0, 34, Width, 9, 79, 87, 82);
            Fill(pixels, 0, 0, Width, 32, 42, 50, 53);
            for (int x = 4; x < Width - 13; x += 27)
                Fill(pixels, x, 13, 14, 2, 125, 116, 91);
            int van = arrived ? 32 : 112;
            Fill(pixels, van, 19, 53, 17, 81, 108, 99);
            Fill(pixels, van + 7, 36, 35, 10, 87, 108, 100);
            Fill(pixels, van + 28, 37, 12, 7, Ink);
            Fill(pixels, van + 46, 22, 7, 4, Brass);
            Fill(pixels, van + 6, 16, 10, 10, Ink);
            Fill(pixels, van + 37, 16, 10, 10, Ink);
            if (arrived)
            {
                Fill(pixels, 178, 43, 14, 19, Ink);
                Fill(pixels, 180, 62, 10, 3, Ink);
                Person(pixels, 113, 25);
            }
        }

        private static void Person(Color32[] pixels, int x, int y, bool subdued = false)
        {
            Fill(pixels, x, y, 14, 3, Ink);
            Fill(pixels, x + 2, y + 3, 4, 6, 62, 78, 82);
            Fill(pixels, x + 8, y + 3, 4, 6, 62, 78, 82);
            Fill(pixels, x + 1, y + 9, 12, 10, subdued ? 71 : 95, subdued ? 79 : 137, subdued ? 83 : 114);
            Fill(pixels, x + 3, y + 19, 8, 6, subdued ? new Color32(142, 128, 112, 255) : Brass);
            Fill(pixels, x + 2, y + 24, 10, 3, 94, 120, 110);
        }

        private static void Fill(Color32[] pixels, int x, int y, int width, int height, int r, int g, int b) =>
            Fill(pixels, x, y, width, height, new Color32((byte)r, (byte)g, (byte)b, 255));

        private static void Fill(Color32[] pixels, int x, int y, int width, int height, Color32 color)
        {
            for (int row = y; row < Mathf.Min(Height, y + height); row++)
                for (int column = x; column < Mathf.Min(Width, x + width); column++)
                    pixels[row * Width + column] = color;
        }
    }
}
