using UnityEngine;

namespace Game.UI
{
    internal static class UiFont
    {
        private static Font cached;

        internal static Font Default => cached != null ? cached : cached = Load();

        private static Font Load()
        {
#if CITY_WEB_RELEASE
            return Resources.Load<Font>("Fonts/NotoSans-Regular");
#else
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#endif
        }
    }
}
