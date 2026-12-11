using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game.StreetMap
{
    public sealed class CityLayoutVariant
    {
        public string Id { get; }
        public IReadOnlyList<StreetMapLayout.Room> Rooms { get; }
        public IReadOnlyList<CityLayoutPassage> Passages { get; }
        internal IReadOnlyList<RectInt> Corridors { get; }
        internal Rect Bounds { get; }

        internal CityLayoutVariant()
        {
            Id = "original";
            Rooms = StreetMapLayout.Rooms;
            Passages = Array.AsReadOnly(StreetMapLayout.Corridors
                .Select((bounds, index) => new CityLayoutPassage(index, index + 1, bounds)).ToArray());
            Corridors = StreetMapLayout.Corridors;
            Bounds = StreetMapLayout.CameraBounds;
        }

        internal CityLayoutVariant(string id, IReadOnlyList<Vector2Int> grid, params (int From, int To)[] links)
        {
            Id = id;
            var rooms = new StreetMapLayout.Room[grid.Count];
            for (int i = 0; i < rooms.Length; i++)
            {
                var original = StreetMapLayout.Rooms[i];
                Vector2Int center = Vector2Int.Scale(grid[i], new Vector2Int(34, 28));
                rooms[i] = new StreetMapLayout.Room(original.Id,
                    new RectInt(center - original.Bounds.size / 2, original.Bounds.size));
            }
            Rooms = Array.AsReadOnly(rooms);
            Passages = Array.AsReadOnly(links.Select(link =>
                new CityLayoutPassage(link.From, link.To, Corridor(rooms[link.From].Bounds, rooms[link.To].Bounds))).ToArray());
            Corridors = Array.AsReadOnly(Passages.Select(passage => passage.Bounds).ToArray());
            Bounds = Rect.MinMaxRect(rooms.Min(room => room.Bounds.xMin) - 1, rooms.Min(room => room.Bounds.yMin) - 1,
                rooms.Max(room => room.Bounds.xMax) + 1, rooms.Max(room => room.Bounds.yMax) + 1);
        }

        internal bool IsWalkable(Vector2Int cell)
        {
            foreach (var room in Rooms)
                if (room.Bounds.Contains(cell)) return true;
            foreach (var corridor in Corridors)
                if (corridor.Contains(cell)) return true;
            return false;
        }

        private static RectInt Corridor(RectInt first, RectInt second)
        {
            const int width = 4;
            RectInt bounds;
            if (first.center.y == second.center.y)
            {
                int left = Mathf.Min(first.xMax, second.xMax);
                int right = Mathf.Max(first.xMin, second.xMin);
                bounds = new RectInt(left, (int)first.center.y - width / 2, right - left, width);
            }
            else if (first.center.x == second.center.x)
            {
                int bottom = Mathf.Min(first.yMax, second.yMax);
                int top = Mathf.Max(first.yMin, second.yMin);
                bounds = new RectInt((int)first.center.x - width / 2, bottom, width, top - bottom);
            }
            else throw new ArgumentException("CITY passage endpoints must share an axis.");

            if (bounds.width <= 0 || bounds.height <= 0)
                throw new ArgumentException("CITY passage endpoints must leave room for a corridor.");
            return bounds;
        }
    }

    public readonly struct CityLayoutPassage
    {
        public int From { get; }
        public int To { get; }
        public RectInt Bounds { get; }

        internal CityLayoutPassage(int from, int to, RectInt bounds)
        {
            From = from;
            To = to;
            Bounds = bounds;
        }
    }

    public static class CityLayoutVariants
    {
        private static readonly CityLayoutVariant[] Variants =
        {
            new(),
            new("ascending", Cells((0, 0), (1, 0), (1, 1), (2, 1), (3, 1)), (0, 1), (1, 2), (2, 3), (3, 4)),
            new("descending", Cells((0, 0), (1, 0), (1, -1), (2, -1), (3, -1)), (0, 1), (1, 2), (2, 3), (3, 4)),
            new("switchback", Cells((0, 0), (0, 1), (1, 1), (1, 0), (2, 0)), (0, 1), (1, 2), (2, 3), (3, 4)),
            new("side-street", Cells((0, 0), (1, 0), (2, 0), (2, -1), (3, 0)), (0, 1), (1, 2), (2, 3), (2, 4)),
            new("crossroads", Cells((0, 0), (1, 0), (1, 1), (1, -1), (2, 0)), (0, 1), (1, 2), (1, 3), (1, 4)),
            new("vertical-hub", Cells((0, 0), (1, 0), (1, 1), (1, -1), (2, 1)), (0, 1), (1, 2), (1, 3), (2, 4))
        };

        public static CityLayoutVariant At(int seed, int segment)
        {
            if (segment < 0) throw new ArgumentOutOfRangeException(nameof(segment));
            var order = (CityLayoutVariant[])Variants.Clone();
            uint state = unchecked((uint)seed);
            for (int i = order.Length - 1; i > 0; i--)
            {
                state = unchecked(state * 1664525u + 1013904223u);
                int next = (int)((state >> 16) % (uint)(i + 1));
                (order[i], order[next]) = (order[next], order[i]);
            }
            return order[segment % order.Length];
        }

        private static Vector2Int[] Cells(params (int X, int Y)[] coordinates) =>
            coordinates.Select(cell => new Vector2Int(cell.X, cell.Y)).ToArray();
    }
}
