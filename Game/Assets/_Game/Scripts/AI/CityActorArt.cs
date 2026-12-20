using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.AI
{
    internal static class CityActorArt
    {
        private static readonly Dictionary<string, Sprite> Sprites = new(StringComparer.Ordinal);

        internal static Sprite Figure(string id, Color32 clothing, bool heavy = false) => Get(id, clothing, heavy
            ? new[] { "....oooo....", "...ossso....", "..oooooooo..", ".offccffcco.", "ofccccccccfo",
                "occcccccccco", "occccccfcoco", ".occcccccco.", "..occoccco..", "..off.offo..", "..ooo.ooo..." }
            : new[] { "....ooo.....", "...ossso....", "...ossoo....", ".ooocccooo..", ".occcccffo..",
                ".occccccco..", "..occcccco..", "...occcoo...", "...oo.oo....", "..ooo.ooo..." });

        internal static Sprite Boss(int district,Color32 coat) => Get("boss_city_"+district,coat,district switch
        {
            0 => new[]{"...oooooo...","..occwwcco..","..oooooooo..","...osroso...","..oosffsoo..",".ocowwwocco.","occcofoccwco","osocofoccoso",".ooffffffoo.","..occoocco..","..ooo..ooo.."},
            1 => new[]{"....oooo....","...owwwwo...","...osroso...","....osfo....","..oocwccoo..",".osowwrwoso.",".ooowrwwooo.","...ocrwco...","...offffo...","...oo..oo..."},
            2 => new[]{"....oooo....","...ofssoo...","..oosrrsoo..",".offossoffo.","ofccffffccfo","ofcffscffcfo","osofccccfoso","ofooffffoofo",".ooccffccoo.","..offooffo..","..ooo..ooo.."},
            _ => new[]{"..oc....co..",".oc.oooo.co.","occossssocco","occosrroccco",".occfffccco.","occcowwoccco","ofccowwoccfo",".ofccccccfo.","..ocoffoco..",".offo..offo.","..oo....oo.."}
        });

        internal static Sprite Solid => Get("solid", Color.white, new[] { "c" });
        internal static Sprite Square => Area(false, false);
        internal static Sprite Sweep(bool half) => Area(true, half);

        private static Sprite Area(bool circle, bool half)
        {
            string key = half ? "sector" : circle ? "circle" : "landing";
            if (Sprites.TryGetValue(key, out var saved)) return saved;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var point = new Vector2(x - 31.5f, y - 31.5f);
                float r = circle ? point.magnitude : Mathf.Max(Mathf.Abs(point.x), Mathf.Abs(point.y));
                float alpha = r > 32 || (half && point.x < 0) ? 0 :
                    r >= 30 || (half && point.x < 2) ? .94f : .19f;
                texture.SetPixel(x, y, new Color(1f, .43f, .11f, alpha));
            }
            texture.Apply(false, true);
            return Sprites[key] = Sprite.Create(texture, new Rect(0,0,size,size), Vector2.one * .5f, size);
        }

        internal static Sprite Cart => Get("cart", new Color32(172, 204, 207, 255), new[]
        {
            "ooo.............", "crc.............", "..coooooooooooo.", "..ocwwccwwccwco.",
            "...cocococococo.", "...ccccccccccc..", "...ocococococo..", "....ccccccccc...",
            "....ococococo...", "....cccccccco...", ".....oo...oo....", ".....oc...oc...."
        });
        internal static Sprite Cover => Get("cover", new Color32(132, 154, 168, 255), new[]
        {
            "....oooo....", "..oowwwwoo..", ".owccccccco.", ".ocoooccooo.", "owcococcocco",
            "owccccccccco", "occoococcooo", "occococococo", ".occcccccco.", ".ofccccccfo.",
            "..ooffffoo..", "....oooo...."
        });
        internal static Sprite Mop => Get("mop", new Color32(99, 212, 219, 255), new[]
        {
            "..........owc.", "..........occ.", ".sssssssssowcc", ".fffffffffoccc",
            "..........owcc", "..........occ.", "..........owc."
        });
        internal static Sprite Cleaver => Get("cleaver", new Color32(180, 193, 197, 255), new[]
        {
            ".....oooooooo.", ".....occccoco.", ".....orccccco.", "offfforcccrco.",
            "ooooooccccrco.", ".....owwwwwwo.", "......oooooo.."
        });
        internal static Sprite Bandages => Get("bandages", new Color32(211, 190, 151, 255), new[]
        {
            "....ooooo...", "...ocwwcco..", "..owwrrcwco.", "..orwwcwcco.", "..occcwwrro.",
            "..owwwrwwco.", "...occoooo..", "....owc.....", ".ooccr......", ".wwro......."
        });
        internal static Sprite Wrap => Get("wrap", new Color32(213, 192, 154, 255), new[]
        {
            ".....fccccc.....","....cwwwwwcf....","...fccccwwwwf...",
            "...cwwcccccwf...","...f.......cf...","...cc.....ccc...",
            "...fwwwwccccf...","....cccwwwwwf...","...cccwwwwwcc...",
            "..cwwwwccccccf..",".cwsccccwwwwccf.",".cwwwwwwwcccccf.",
            ".fcccccwwwwwwcf.",".cwwwwwcccccwwf.","..cccccwwwwccf..",
            "...cwwwwwcccc...","...fccccwwwwf...","...fwww..cccf...",
            "...fccc..cwwf...","...fwww..fccf...","....ccf..fwc...."
        });
        internal static Sprite Stapler => Get("stapler", new Color32(218, 78, 65, 255), new[]
        {
            ".oooooooo...", "ocwccccccco.", "occcccccccco", "ooo.........", "ocwwwwwwwwco", "oooooooooooo"
        });

        internal static Sprite Staple => Get("staple", new Color32(209, 228, 230, 255),
            new[] { "o........o", "c........c", "c........c", "c........c", "cccccccccc", "oooooooooo" });

        internal static Sprite Crow => Get("crow", new Color32(65, 53, 74, 255),
            new[] { "o.........o", "co.......oc", "ccoo...oocc", ".ccoo.oooc.", "..ococooc..", "....ooo...." });

        internal static Sprite Rat => Get("rat", new Color32(136, 108, 92, 255),
            new[] { ".......oo...", "....ooooco..", "o..occcosoo.", ".ooccccccco.", "...oo.ooo..." });

        internal static Sprite Blade => Get("rotor", new Color32(169, 169, 156, 255),
            new[] { "........oooooooooooooooooooooo.", ".....ooocwwwwwwwwwwwwwwwwwwwwco",
                "oooooocccccccffcccccccccccscsco","ofwffofffccccccccccccccccscscco",
                "ooooooffffffffffffffffffffffoo.", "......oooooooooooooooooooooo..." });

        internal static Sprite Marlin => Get("marlin", new Color32(139, 205, 231, 255),
            new[] { ".........o......................", "oo......oco..o..................",
                "oco....ocwcoco..................", ".ocoooooccccco..................",
                "..occcccccccccoooo..............", "...owwwwwwwwwccrscoooooooooooooo",
                "..occcccccccccwwwwwwwwwwwwwwwo..", ".ocooooowwwwwwwwooooooooooooo...",
                "oco.....oocoooco................", "oo........oo..o................." });

        internal static Sprite Get(string id, Color32 clothing, string[] rows)
        {
            if (Sprites.TryGetValue(id, out var existing)) return existing;
            int width = rows[0].Length;
            var texture = new Texture2D(width, rows.Length, TextureFormat.RGBA32, false)
            {
                name = id,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int row = 0; row < rows.Length; row++)
            for (int x = 0; x < width; x++)
            {
                Color32 color = rows[row][x] switch
                {
                    'r' => new Color32(139, 29, 33, 255),
                    'w' => new Color32(249, 242, 219, 255),
                    'c' => clothing,
                    's' => new Color32(185, 171, 126, 255),
                    'f' => new Color32(106, 92, 74, 255),
                    'o' => new Color32(30, 30, 37, 255),
                    _ => new Color32(0, 0, 0, 0)
                };
                texture.SetPixel(x, rows.Length - 1 - row, color);
            }
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, rows.Length), Vector2.one * .5f,
                id.StartsWith("boss_", StringComparison.Ordinal) ? 7 : width);
            Sprites.Add(id, sprite);
            return sprite;
        }
    }
}
