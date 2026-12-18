using System.Collections.Generic;
using Game.Encounters;
using UnityEngine;

namespace Game.AI
{
    // POLISH-05: visual-only personality profiles for the six district enemies.
    // The values drive presentation transforms only (figure scale, resting and action
    // lean, idle bob, held-item swing arc, reach and size). Colliders, speeds, ranges,
    // damage and state timings are never derived from this data. Brief is the art note
    // handed to Astra for the hand-drawn replacement pass; no redraw happens here.
    public readonly struct CityEnemyPersonality
    {
        public readonly string Type;
        public readonly float FigureScale;       // uniform scale of the district figure sprite
        public readonly float LeanDegrees;       // resting forward lean, mirrored with facing
        public readonly float ActionLeanDegrees; // extra forward lean while attacking or dashing
        public readonly float BobAmplitude;      // vertical bob in world units
        public readonly float BobRate;           // bob cadence in radians per second
        public readonly float ItemSwingDegrees;  // held-item arc for melee sweeps
        public readonly float ItemReach;         // multiplier on held-item reach
        public readonly float ItemSize;          // multiplier on held-item size
        public readonly string Brief;            // art direction note for Astra

        private CityEnemyPersonality(string type, float figureScale, float leanDegrees, float actionLeanDegrees,
            float bobAmplitude, float bobRate, float itemSwingDegrees, float itemReach, float itemSize, string brief)
        {
            Type = type; FigureScale = figureScale; LeanDegrees = leanDegrees; ActionLeanDegrees = actionLeanDegrees;
            BobAmplitude = bobAmplitude; BobRate = bobRate; ItemSwingDegrees = itemSwingDegrees;
            ItemReach = itemReach; ItemSize = itemSize; Brief = brief;
        }

        private static readonly CityEnemyPersonality[] Profiles =
        {
            new(EnemyTypes.CartPusher, 1.08f, 7f, 12f, .014f, 2.2f, 360f, 1.00f, 1.00f,
                "Full, round-shouldered frame; the torso tips forward into the cart when he shoves it."),
            new(EnemyTypes.MarketButcher, 1.10f, 3f, 5f, .018f, 4.2f, 400f, 1.04f, 1.08f,
                "Stocky and broad-shouldered; short, sharp chopping arcs with the cleaver."),
            new(EnemyTypes.Cleaner, 1.06f, 4f, 6f, .012f, 2.6f, 210f, 1.08f, 1.05f,
                "Tall, thin and loose-limbed; wide sweeping mop arcs that use the whole torso."),
            new(EnemyTypes.Clerk, .92f, 8f, 4f, .010f, 6.5f, 360f, 1.15f, .96f,
                "Thin and hunched; quick nervous fidget and an extended stapler arm when firing."),
            new(EnemyTypes.ManholeThrower, 1.12f, 3f, 9f, .016f, 2.0f, 360f, 1.04f, 1.15f,
                "Large and muscular; heavy windup with the cover and a forward heave when it leaves his hands."),
            new(EnemyTypes.RatThrower, .93f, 9f, 5f, .012f, 8.0f, 360f, .98f, .92f,
                "Low, hunched crouch; fast twitchy fidgets between throws."),
        };

        private static readonly Dictionary<string, CityEnemyPersonality> ByType = BuildIndex();

        public static IReadOnlyList<CityEnemyPersonality> All => Profiles;

        private static Dictionary<string, CityEnemyPersonality> BuildIndex()
        {
            var index = new Dictionary<string, CityEnemyPersonality>(Profiles.Length);
            foreach (var profile in Profiles) index[profile.Type] = profile;
            return index;
        }

        // Unknown ids fall back to a neutral profile so nothing outside the six
        // district enemies changes appearance.
        public static CityEnemyPersonality For(string type) =>
            type != null && ByType.TryGetValue(type, out var profile)
                ? profile
                : new CityEnemyPersonality(type, 1f, 0f, 0f, 0f, 0f, 360f, 1f, 1f, string.Empty);

        // Presentation helpers: pure functions of the profile and the current pose.
        internal float Bob(float clock) => Mathf.Sin(clock * BobRate) * BobAmplitude;

        internal float Lean(bool acting) => LeanDegrees + (acting ? ActionLeanDegrees : 0f);

        // Forward lean mirrored to the facing side: facing left (lookX < 0) tilts
        // counter-clockwise (positive Z), facing right tilts clockwise (negative Z).
        internal float LeanRoll(float lookX, bool acting) => Lean(acting) * (lookX < 0f ? 1f : -1f);
    }
}
