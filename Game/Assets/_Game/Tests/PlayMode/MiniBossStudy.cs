using Game.UI;
using UnityEngine;

namespace Game.Tests
{
    // Keep the original nine gallery columns while testing the runtime painter.
    internal static class MiniBossStudy
    {
        internal enum Pose { Idle, Step, Stride, Ready, Cast, Special, Follow, Hurt, Down }
        internal static Sprite Draw(int role, Pose pose) =>
            CityEliteArt.Draw(role, (CityEliteArt.Pose)pose);
    }
}
