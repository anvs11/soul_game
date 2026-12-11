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

        internal static Sprite Staple => Get("staple", new Color32(209, 228, 230, 255),
            new[] { "o........o", "c........c", "c........c", "c........c", "cccccccccc", "oooooooooo" });

        internal static Sprite Crow => Get("crow", new Color32(65, 53, 74, 255),
            new[] { "o.........o", "co.......oc", "ccoo...oocc", ".ccoo.oooc.", "..ococooc..", "....ooo...." });

        internal static Sprite Rat => Get("rat", new Color32(136, 108, 92, 255),
            new[] { ".......oo...", "....ooooco..", "o..occcosoo.", ".ooccccccco.", "...oo.ooo..." });

        internal static Sprite Blade => Get("rotor", new Color32(169, 169, 156, 255),
            new[] { "....ooooooo.", "ooooooooocco", "offcccccccco", "..ooooooooo." });

        internal static Sprite Marlin => Get("marlin", new Color32(139, 205, 231, 255),
            new[] { "...oo..o....", ".ooocoooc...", "occcccccoooo", ".occccsco...", "..oooooooo.." });

        private static Sprite Get(string id, Color32 clothing, string[] rows)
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
