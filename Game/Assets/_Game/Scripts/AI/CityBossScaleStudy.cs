using System.Collections.Generic;
using UnityEngine;

namespace Game.AI
{
    // The diagnostic multiplier remains relative to the current production portrait.
    public static class CityBossScaleStudy
    {
        public const float DefaultFactor = 1f;
        public static readonly float[] Factors = { 1f, 1.1f, 1.2f, 1.3f };
        public static readonly string[] Labels = { "current", "p10", "p20", "p30" };
        private static readonly Dictionary<Sprite, float> FootLines = new();

        public static float Factor { get; set; } = DefaultFactor;
        public static void Reset() => Factor = DefaultFactor;

        // Called by the boss art factory while the generated texture is still readable.
        internal static void RecordFootLine(Sprite sprite, int lowestRow)
        {
            if (sprite == null || lowestRow < 0) return;
            FootLines[sprite] = (lowestRow + .5f - sprite.pivot.y) / Mathf.Max(sprite.pixelsPerUnit, .0001f);
        }

        // Local Y of the sprite's lowest opaque pixel at scale 1; falls back to the
        // canvas bottom edge for art that was not produced by the CITY pixel factory.
        internal static float FootLine(Sprite sprite)
        {
            if (sprite == null) return 0f;
            if (FootLines.TryGetValue(sprite, out float line)) return line;
            return -sprite.bounds.size.y * .5f;
        }

        // Rescale the portrait around its foot line: the world position of the lowest
        // opaque pixel stays fixed while the presentation size changes by Factor.
        internal static void Apply(SpriteRenderer portrait)
        {
            ApplyScale(portrait,Factor);
        }

        internal static void ApplyScale(SpriteRenderer portrait,float factor)
        {
            if (portrait == null || Mathf.Approximately(factor, 1f)) return;
            var body = portrait.transform;
            Vector3 position = body.localPosition;
            Vector3 scale = body.localScale;
            float foot = FootLine(portrait.sprite);
            float ground = position.y + foot * scale.y;
            scale.x *= factor;
            scale.y *= factor;
            position.y = ground - foot * scale.y;
            body.localScale = scale;
            body.localPosition = position;
        }

        // Rendered presentation height of the portrait in local units, used to record
        // the measured candidate ratios of the study.
        internal static float RenderedHeight(SpriteRenderer portrait)
            => portrait == null || portrait.sprite == null
                ? 0f
                : portrait.sprite.bounds.size.y * portrait.transform.localScale.y;
    }
}
