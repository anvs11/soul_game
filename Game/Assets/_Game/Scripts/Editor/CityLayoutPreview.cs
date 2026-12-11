using System.Linq;
using Game.StreetMap;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    internal sealed class CityLayoutPreview : EditorWindow
    {
        private int seed;
        private int segment = 1;

        [MenuItem("Game/City/Map Layouts")]
        private static void Open() => GetWindow<CityLayoutPreview>("CITY Maps");

        private void OnGUI()
        {
            seed = EditorGUILayout.IntField("Seed", seed);
            segment = EditorGUILayout.IntSlider("Segment", segment, 1, CityRegionRoute.SegmentCount);
            var layout = CityLayoutVariants.At(seed, segment - 1);
            EditorGUILayout.LabelField("Layout", layout.Id);
            var area = GUILayoutUtility.GetRect(200, 300, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type != EventType.Repaint || area.width < 24 || area.height < 24) return;
            EditorGUI.DrawRect(area, new Color(.05f, .09f, .11f));
            float left = layout.Rooms.Min(room => room.Bounds.xMin);
            float right = layout.Rooms.Max(room => room.Bounds.xMax);
            float bottom = layout.Rooms.Min(room => room.Bounds.yMin);
            float top = layout.Rooms.Max(room => room.Bounds.yMax);
            float scale = Mathf.Min((area.width - 24) / (right - left), (area.height - 24) / (top - bottom));
            var center = new Vector2((left + right) * .5f, (bottom + top) * .5f);
            foreach (var passage in layout.Passages)
                Paint(passage.Bounds, new Color(.32f, .42f, .44f));
            for (int i = 0; i < layout.Rooms.Count; i++)
                Paint(layout.Rooms[i].Bounds, i == 0 ? new Color(.20f, .62f, .49f) : new Color(.35f, .44f, .54f));

            void Paint(RectInt bounds, Color color)
            {
                var room = new Rect(area.center.x + (bounds.xMin - center.x) * scale,
                    area.center.y - (bounds.yMax - center.y) * scale, bounds.width * scale, bounds.height * scale);
                EditorGUI.DrawRect(room, color);
            }
        }
    }
}
