using Game.Encounters;
using UnityEngine;

namespace Game.StreetMap
{
    internal static class CityDistrictDressing
    {
        internal static string RoomName(int district, string roomId) => (district, roomId) switch
        {
            (1, "entry") => "Вход в гипермаркет",
            (1, "combat_a") => "Кассовая зона",
            (1, "combat_b") => "Торговые ряды",
            (1, "combat_c") => "Зона разгрузки",
            (1, "elite") => "Склад гипермаркета",
            (2, "entry") => "Холл",
            (2, "combat_a") => "Открытый офис",
            (2, "combat_b") => "Переговорные",
            (2, "combat_c") => "Рабочие места и зона отдыха",
            _ => null
        };

        internal static void Build(Stage5PreviewController view, EncounterMap map, int segmentIndex)
        {
            int district = CityRegionRoute.DistrictAt(segmentIndex);
            if (district == 0)
            {
                if (view.HasReleaseLayout) AddStreetCover(view, map, segmentIndex);
                DressStreet(view, segmentIndex);
                return;
            }
            bool market = district == 1;
            bool roof = segmentIndex == 14;
            string name = CityRegionDefinition.Load().DistrictAt(segmentIndex).DisplayName;
            string entry = market ? $"{name} · секция {segmentIndex - 4}" :
                roof ? "Крыша" : $"{name} · этаж {segmentIndex - 9}";
            Stage5PreviewController.WorldLabel(view.transform, view.MapRooms[0].Center + Vector2.up * 2.3f, entry);

            foreach (var room in map.Rooms)
            {
                if (room.RoomId == "entry" || (roof && room.IsElite)) continue;
                float sign = segmentIndex % 2 == 0 ? 1f : -1f;
                var size = market ? new Vector2(1.12f, 3.75f) : new Vector2(2.45f, 1.12f);
                var candidates = new[] { new Vector2(-4, -2.6f * sign), new Vector2(4, 2.6f * sign),
                    new Vector2(-5.5f, 3.5f), new Vector2(5.5f, -3.5f) };
                int added = 0;
                foreach (var position in candidates)
                {
                    if (!HasClearance(room, position, size)) continue;
                    var center = new Vector2(room.CenterX, room.CenterY) + position;
                    if (view.RoomContours?.Overlaps(center, size + Vector2.one * .3f) == true) continue;
                    var shell = view.Tile(market ? "Стеллаж с продуктами" : roof ? "Вентиляция" : "Столы и перегородка", center, size,
                        market ? new Color(.29f,.28f,.18f) : new Color(.32f,.35f,.43f), 0);
                    shell.layer = LayerMask.NameToLayer("World");
                    shell.AddComponent<BoxCollider2D>().size = shell.GetComponent<SpriteRenderer>().sprite.bounds.size;
                    if (market)
                    {
                        var products = new[] {new Color(.8f,.40f,.21f),new Color(.79f,.64f,.34f),
                            new Color(.48f,.62f,.36f),new Color(.47f,.63f,.72f)};
                        for (int row = 0; row < 4; ++row)
                        for (int side = -1; side <= 1; side += 2)
                            view.Tile("Продукты", center + new Vector2(side * .26f, (row - 1.5f) * .84f),
                                new Vector2(.32f,.64f), products[(row + (side + 1) / 2) % products.Length], 1);
                    }
                    else if (!roof) DressOfficeCover(view, center, room.RoomId, added);
                    if (++added >= 2) break;
                }
            }
            if (segmentIndex == 5) view.AddMarketCheckout();
            if (roof)
            {
                Vector2 arena = view.MapRooms[4].Center;
                bool roofClear(Vector2 position, Vector2 size)
                {
                    var bounds = new Rect(position - size * .5f, size);
                    foreach (var corridor in view.MapCorridors)
                        if (bounds.Overlaps(new Rect(corridor.position, corridor.size))) return false;
                    for (int i = 0; i < view.MapRooms.Count; i++)
                    {
                        if (i == 4) continue;
                        var room = view.MapRooms[i].Bounds;
                        if (bounds.Overlaps(new Rect(room.position, room.size))) return false;
                    }
                    return true;
                }
                Vector2? sign = DressHelipad(arena, view.Tile, roofClear);
                DressRoofArrival(view, view.MapRooms[0].Center);
                if (sign.HasValue)
                    Stage5PreviewController.WorldLabel(view.transform, arena + sign.Value, HelipadSign);
            }
        }

        private static void AddStreetCover(Stage5PreviewController view, EncounterMap map, int segment)
        {
            foreach (var room in map.Rooms)
            {
                if (room.RoomId == "entry" || room.IsElite) continue;
                var roomCenter = new Vector2(room.CenterX, room.CenterY);
                var offsets = new[] { new Vector2(-4.3f, -.8f), new Vector2(4.4f, -2.2f),
                    new Vector2(3.9f, .8f), new Vector2(-4.1f, 4f) };
                int added = 0;
                foreach (var offset in offsets)
                {
                    bool signal = (segment + added) % 2 == 0;
                    var size = signal ? new Vector2(1.7f,.45f) : new Vector2(.76f,.76f);
                    Vector2 center = roomCenter + offset;
                    if (!HasClearance(room, offset, size) || view.RoomContours?.Overlaps(center, size) == true) continue;
                    var prop = view.Tile(signal ? "Упавший светофор" : "Горящая бочка", center, size,
                        signal ? new Color(.38f,.46f,.46f) : new Color(.44f,.24f,.16f), 1);
                    prop.layer = LayerMask.NameToLayer("World");
                    prop.AddComponent<BoxCollider2D>().size = prop.GetComponent<SpriteRenderer>().sprite.bounds.size;
                    var screen=view.GetComponent<StreetMapScreen>();
                    var art=CityProp.Skin(prop,signal?CityProp.Kind.Signal:CityProp.Kind.Bin,size,screen.Player.transform);
                    if(!signal)
                    {
                        art.GetComponent<SpriteRenderer>().sprite=CityFittings.Art("FuelDrum");
                        prop.AddComponent<CityStreetDrum>().Bind(()=>screen.CanAffectStreetRoom(room.RoomId),art.GetComponent<SpriteRenderer>());
                    }
                    if (++added == 2) break;
                }
            }
        }

        internal const string HelipadSign = "ВЕРТОЛЁТНАЯ ПЛОЩАДКА";
        internal const string RoofSign = "КРЫША · ВЕРТОЛЁТНАЯ ПЛОЩАДКА";
        internal const string LiftExitSign = "ВЫХОД С ЛИФТА";
        internal static readonly Vector2 RoofArenaHalf = new Vector2(14f, 12f);
        internal static Vector2 HelipadSignPosition(Vector2 center) => center + Vector2.up * (RoofArenaHalf.y + 1.35f);

        internal static Vector2? DressHelipad(Vector2 center,
            System.Func<string, Vector2, Vector2, Color, int, GameObject> tile,
            System.Func<Vector2, Vector2, bool> keep = null)
        {
            var paint = new Color(.78f, .74f, .56f);
            for (int i = 0; i < 32; i++)
            {
                float angle = i * 360f / 32;
                Vector2 offset = Quaternion.Euler(0, 0, angle) * Vector2.right * 5.3f;
                var stripe = tile("Разметка вертолётной площадки", center + offset,
                    new Vector2(.16f, 1.05f), paint, -6);
                stripe.transform.rotation = Quaternion.Euler(0, 0, angle);
            }
            tile("Посадочная отметка", center, new Vector2(1.7f,.20f), paint, -6);
            foreach (int side in new[] { -1, 1 })
                tile("Посадочная отметка", center + Vector2.right * side * .75f,
                    new Vector2(.20f,2), paint, -6);

            var floor = tile("Плиты кровли", center, RoofArenaHalf*2, Color.white, -7);
            floor.GetComponent<SpriteRenderer>().sprite=CityRoofArt.Deck();
            floor.transform.localScale=Vector3.one*28;
            var wreck = tile("Корпус вертолёта", center + new Vector2(5.35f,1),
                new Vector2(7.2f,5.6f),Color.white,-3);
            wreck.GetComponent<SpriteRenderer>().sprite=CityRoofArt.Wreck();
            wreck.transform.localScale=Vector3.one*7.2f;
            wreck.transform.rotation=Quaternion.Euler(0,0,-13);
            // POLISH-06: the old overhead wire sat inside the combat floor; keep it as the
            // rooftop service run just outside the north parapet instead.
            tile("Провода", center + Vector2.up * (RoofArenaHalf.y + 2.45f), new Vector2(8,.08f), new Color(.20f,.22f,.24f), -4);
            return DressRoofExterior(center, tile, keep);
        }

        // POLISH-06: visual-only rooftop dressing for the Giant arena. Every element added here
        // is checked to sit outside RoofArenaHalf and creates no collider, so arena geometry,
        // physics and the boss fight are untouched. The painted deck and wreck are separate.
        private static Vector2? DressRoofExterior(Vector2 center,
            System.Func<string, Vector2, Vector2, Color, int, GameObject> tile,
            System.Func<Vector2, Vector2, bool> keep)
        {
            float halfX = RoofArenaHalf.x, halfY = RoofArenaHalf.y;
            float px = halfX + 1.9f, py = halfY + 1.9f;
            var concrete = new Color(.31f, .34f, .35f);
            var concreteTop = new Color(.55f, .58f, .57f);
            var shadow = new Color(.07f, .09f, .11f);
            var facadeDark = new Color(.17f, .21f, .24f);
            var facadeMid = new Color(.21f, .25f, .28f);
            var facadeLight = new Color(.27f, .31f, .34f);
            var windowWarm = new Color(.90f, .76f, .42f);
            var windowCool = new Color(.52f, .72f, .78f);
            var steel = new Color(.34f, .40f, .44f);
            var rust = new Color(.42f, .31f, .24f);
            var redLight = new Color(.96f, .30f, .24f);
            var amberLight = new Color(1f, .66f, .22f);

            GameObject Exterior(string label, Vector2 offset, Vector2 size, Color color, int order)
            {
                bool outside = Mathf.Abs(offset.x) - size.x * .5f >= halfX - .0001f ||
                               Mathf.Abs(offset.y) - size.y * .5f >= halfY - .0001f;
                if (!outside)
                    throw new System.InvalidOperationException(label + " must stay outside the Giant arena.");
                Vector2 world = center + offset;
                if (keep != null && !keep(world, size)) return null;
                return tile(label, world, size, color, order);
            }

            float horizontalHalf = px + .28f;
            float verticalHalf = py + .28f;
            foreach (int side in new[] { -1, 1 })
            {
                Exterior("Парапет крыши", new Vector2(0, side * py), new Vector2(horizontalHalf * 2f, .55f), concrete, -5);
                Exterior("Кромка парапета", new Vector2(0, side * (py - .19f)), new Vector2(horizontalHalf * 2f, .10f), concreteTop, -4);
                Exterior("Парапет крыши", new Vector2(side * px, 0), new Vector2(.55f, verticalHalf * 2f), concrete, -5);
                Exterior("Кромка парапета", new Vector2(side * (px - .19f), 0), new Vector2(.10f, verticalHalf * 2f), concreteTop, -4);
            }
            foreach (int sx in new[] { -1, 1 })
            foreach (int sy in new[] { -1, 1 })
                Exterior("Сигнальный огонь", new Vector2(sx * px, sy * py), new Vector2(.30f, .30f),
                    sx == sy ? redLight : amberLight, 2);

            Vector2[] cornerSizes =
            {
                new(3.5f, 2.9f), new(3.2f, 3.1f), new(3.6f, 2.7f), new(3.3f, 3.0f)
            };
            int corner = 0;
            foreach (int sx in new[] { -1, 1 })
            foreach (int sy in new[] { -1, 1 })
            {
                Vector2 building = new Vector2(sx * 18.1f, sy * 15.95f);
                Vector2 size = cornerSizes[corner];
                Color facade = (corner & 1) == 0 ? facadeDark : facadeMid;
                Exterior("Тень соседнего здания", building + new Vector2(sx * .22f, sy * .20f),
                    size + new Vector2(.36f, .32f), shadow, -8);
                Exterior("Соседнее здание", building, size, facade, -7);
                Exterior("Крыша соседнего здания", building + new Vector2(-sx * .1f, -sy * .08f),
                    size - new Vector2(.42f, .42f), facadeLight, -6);
                float innerX = -sx * (size.x * .5f - .17f);
                Exterior("Фасад соседнего здания", building + new Vector2(innerX, 0),
                    new Vector2(.28f, size.y - .32f), facadeLight, -5);
                for (int w = -1; w <= 1; w += 2)
                    Exterior("Окно фасада", building + new Vector2(innerX, w * size.y * .22f),
                        new Vector2(.30f, .42f), (corner + w) % 2 == 0 ? windowWarm : windowCool, -4);
                Exterior("Технический ящик", building + new Vector2(sx * .55f, -sy * .35f),
                    new Vector2(.86f, .64f), steel, -5);
                corner++;
            }

            Vector2 north = new Vector2(0f, halfY + 4.25f);
            Vector2 northSize = new Vector2(5.2f, 2.1f);
            Exterior("Тень соседнего здания", north + new Vector2(.18f, .20f),
                northSize + new Vector2(.36f, .32f), shadow, -8);
            Exterior("Соседнее здание", north, northSize, facadeMid, -7);
            Exterior("Крыша соседнего здания", north + new Vector2(-.08f, .06f),
                northSize - new Vector2(.44f, .44f), facadeLight, -6);
            Exterior("Фасад соседнего здания", north + Vector2.down * (northSize.y * .5f - .17f),
                new Vector2(northSize.x - .34f, .28f), facadeLight, -5);
            for (int w = -1; w <= 1; w += 2)
                Exterior("Окно фасада", north + new Vector2(w * 1.25f, -(northSize.y * .5f - .17f)),
                    new Vector2(.44f, .30f), w < 0 ? windowWarm : windowCool, -4);
            Exterior("Сигнальный огонь", north + new Vector2(2.05f, .72f), new Vector2(.20f, .20f), amberLight, 2);

            Vector2 south = new Vector2(0f, -(halfY + 4.3f));
            Vector2 southSize = new Vector2(4.4f, 2.0f);
            Exterior("Тень соседнего здания", south + new Vector2(.18f, -.20f),
                southSize + new Vector2(.36f, .32f), shadow, -8);
            Exterior("Соседнее здание", south, southSize, facadeDark, -7);
            Exterior("Крыша соседнего здания", south + new Vector2(-.08f, .08f),
                southSize - new Vector2(.44f, .44f), facadeLight, -6);
            Exterior("Фасад соседнего здания", south + Vector2.up * (southSize.y * .5f - .17f),
                new Vector2(southSize.x - .34f, .28f), facadeLight, -5);
            for (int w = -1; w <= 1; w += 2)
                Exterior("Окно фасада", south + new Vector2(w * 1.05f, southSize.y * .5f - .17f),
                    new Vector2(.42f, .30f), w > 0 ? windowWarm : windowCool, -4);
            Exterior("Сигнальный огонь", south + new Vector2(-1.72f, -.70f), new Vector2(.20f, .20f), amberLight, 2);

            Vector2[] wirePoints =
            {
                new(-8.3f, halfY + 2.95f), new(-2.85f, halfY + 2.82f),
                new(2.85f, halfY + 2.82f), new(8.3f, halfY + 2.95f)
            };
            for (int i = 0; i < wirePoints.Length - 1; i++)
            {
                Vector2 a = wirePoints[i], b = wirePoints[i + 1];
                Vector2 span = b - a;
                var wire = Exterior("Кабель крыши", (a + b) * .5f, new Vector2(span.magnitude, .075f),
                    new Color(.11f, .13f, .15f), -3);
                if (wire != null)
                    wire.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg);
            }
            foreach (var pole in new[] { new Vector2(-8.3f, halfY + 2.95f), new Vector2(8.3f, halfY + 2.95f) })
            {
                Exterior("Опора кабеля", pole, new Vector2(.34f, .34f), steel, -4);
                Exterior("Изолятор опоры", pole, new Vector2(.14f, .14f), concreteTop, -3);
            }

            Vector2 vent = new Vector2(6.4f, -(halfY + 3.05f));
            Exterior("Вентиляционная шахта", vent, new Vector2(1.45f, 1.10f), facadeLight, -4);
            Exterior("Решётка вентиляции", vent, new Vector2(.95f, .55f), new Color(.09f, .12f, .14f), -3);
            for (int slat = -1; slat <= 1; slat++)
                Exterior("Ламель вентиляции", vent + Vector2.up * (slat * .16f),
                    new Vector2(.82f, .055f), new Color(.30f, .34f, .37f), -2);

            Vector2 pipe = new Vector2(-6.4f, -(halfY + 3.05f));
            Exterior("Труба крыши", pipe + Vector2.right * .4f, new Vector2(2.8f, .22f), rust, -4);
            Exterior("Колено трубы", pipe - Vector2.right * 1.1f + Vector2.down * .25f,
                new Vector2(.28f, .80f), rust, -4);
            Exterior("Труба крыши", pipe + Vector2.down * .5f, new Vector2(2.0f, .18f), steel, -4);
            Exterior("Колено трубы", pipe + Vector2.right * 1.4f + Vector2.down * .25f,
                new Vector2(.28f, .80f), rust, -4);

            Vector2 box = new Vector2(10.4f, -(halfY + 3.05f));
            Exterior("Технический ящик", box, new Vector2(1.05f, .88f), new Color(.42f, .46f, .49f), -4);
            Exterior("Крышка ящика", box + new Vector2(-.12f, .05f), new Vector2(.16f, .68f),
                new Color(.20f, .24f, .27f), -3);
            Exterior("Технический ящик", box + new Vector2(1.05f, .10f), new Vector2(.62f, .58f),
                new Color(.32f, .38f, .42f), -4);
            Exterior("Сигнальный огонь", box + new Vector2(1.05f, .10f), new Vector2(.16f, .16f), amberLight, 2);

            GameObject board = null;
            Vector2 boardPosition = new Vector2(0f, halfY + 1.35f);
            for (int attempt = 0; attempt < 2 && board == null; attempt++)
            {
                if (attempt == 1) boardPosition.y = -(halfY + 1.35f);
                board = Exterior("Вывеска площадки", boardPosition, new Vector2(8.8f, .68f), new Color(.07f, .12f, .15f), 1);
            }
            if (board != null)
            {
                Exterior("Рама вывески площадки", boardPosition + Vector2.up * .35f, new Vector2(8.8f, .07f), amberLight, 2);
                Exterior("Рама вывески площадки", boardPosition + Vector2.down * .35f, new Vector2(8.8f, .07f), amberLight, 2);
                return boardPosition;
            }
            return null;
        }

        // Roof arrival dressing in the entry room: lift exit and roof sign. No colliders are added.
        internal static void DressRoofArrival(Stage5PreviewController view, Vector2 entryCenter)
        {
            Vector2 door = entryCenter + new Vector2(-4.35f, 4.25f);
            view.Tile("Рама лифта на крыше", door, new Vector2(2.35f, 1.55f), new Color(.20f, .25f, .28f), 1);
            view.Tile("Двери лифта на крыше", door, new Vector2(2.05f, 1.25f), new Color(.42f, .51f, .56f), 2);
            view.Tile("Створки лифта на крыше", door, new Vector2(.075f, 1.25f), new Color(.11f, .15f, .18f), 2);
            view.Tile("Индикатор выхода с лифта", door + new Vector2(.86f, .53f), new Vector2(.18f, .13f),
                new Color(.46f, .94f, .66f), 2);
            Stage5PreviewController.WorldLabel(view.transform, door + Vector2.up * 1.06f, LiftExitSign);
            Vector2 sign = entryCenter + new Vector2(1.75f, 5.05f);
            view.Tile("Вывеска крыши", sign, new Vector2(8.6f, .86f), new Color(.07f, .13f, .16f), 1);
            view.Tile("Рама вывески крыши", sign + Vector2.up * .40f, new Vector2(8.6f, .07f),
                new Color(.88f, .66f, .28f), 2);
            view.Tile("Рама вывески крыши", sign + Vector2.down * .40f, new Vector2(8.6f, .07f),
                new Color(.88f, .66f, .28f), 2);
            Stage5PreviewController.WorldLabel(view.transform, sign, RoofSign);
        }

        private static void DressStreet(Stage5PreviewController view, int segmentIndex)
        {
            if (segmentIndex == 0)
            {
                var corridor = view.MapCorridors[0];
                var paint = new Color(.63f, .59f, .44f);
                bool horizontal = view.MapRooms[0].Center.y == view.MapRooms[1].Center.y;
                int length = horizontal ? corridor.width : corridor.height;
                Vector2 axis = horizontal ? Vector2.right : Vector2.up;
                for (int step = 1; step < length; step += 2)
                    view.Tile("Осевая разметка", (Vector2)corridor.center + axis * (step - length / 2f),
                        horizontal ? new Vector2(.85f, .12f) : new Vector2(.12f, .85f), paint, -7);
                Vector2 sign = view.MapRooms[0].Center + (horizontal ? new Vector2(3.15f, 2.6f) : new Vector2(0, 3.55f));
                view.Tile("Уличный указатель", sign, new Vector2(3.25f, .85f), new Color(.08f,.18f,.18f), -5);
                view.Tile("Край указателя", sign + Vector2.down * .36f, new Vector2(3.25f, .09f), paint, -4);
                WorldSign(view, sign + Vector2.left * .35f, "На улицу");
                Vector2 arrow = sign + Vector2.right * 1.02f;
                float heading = horizontal ? 0 : 90;
                ArrowPart(Vector2.zero, .49f, heading);
                ArrowPart(new Vector2(.15f,.12f), .28f, heading - 45);
                ArrowPart(new Vector2(.15f,-.12f), .28f, heading + 45);
                return;

                void ArrowPart(Vector2 offset, float length, float angle)
                {
                    Vector2 center = arrow + (Vector2)(Quaternion.Euler(0, 0, heading) * offset);
                    var mark = view.Tile("Стрелка", center, new Vector2(length, .10f), paint, 2);
                    mark.transform.rotation = Quaternion.Euler(0, 0, angle);
                }
            }
            Vector2 street = view.MapRooms[1].Center;
            if (segmentIndex == 1)
            {
                Vector2 crossing = street - Vector2.right * 6;
                for (int stripe = -3; stripe <= 3; ++stripe)
                    view.Tile("Зебра", crossing + Vector2.up * stripe * .52f, new Vector2(2.1f,.22f),
                        new Color(.67f,.65f,.53f), -7);
                WorldSign(view, street + new Vector2(-5.8f, 5.4f), "Перекрёсток");
                return;
            }
            if (segmentIndex != 2) return;
            Vector2 yard = view.MapRooms[3].Center;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 verge = yard + new Vector2(side * 5.2f, 4.8f);
                view.Tile("Газон двора", verge, new Vector2(3.5f, 2.5f), new Color(.23f,.32f,.19f), -7);
                view.Tile("Скамья", verge, new Vector2(2.2f,.4f), new Color(.46f,.32f,.21f), -5);
                view.Tile("Парковые фонари", verge + Vector2.up * .79f, new Vector2(.21f,.21f), new Color(.8f,.68f,.36f), -5);
            }
            WorldSign(view, yard + Vector2.up * 6, "Жилой двор");
        }

        private static void DressOfficeCover(Stage5PreviewController view, Vector2 center, string roomId, int index)
        {
            if (roomId == "combat_c" && index == 0)
            {
                view.Tile("Подиум зоны отдыха", center, new Vector2(2.4f,1.09f), new Color(.34f,.50f,.38f), 1);
                view.Tile("Мягкое кресло", center + Vector2.left * .64f, new Vector2(.64f,.65f), new Color(.24f,.56f,.59f), 2);
                view.Tile("Диван в зоне отдыха", center + Vector2.right * .40f, new Vector2(.96f,.69f), new Color(.42f,.55f,.59f), 2);
                return;
            }
            view.Tile("Перегородка", center + Vector2.up * .39f, new Vector2(2.43f,.25f), new Color(.54f,.66f,.71f), 1);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 desk = center + Vector2.right * side * .61f;
                view.Tile("Рабочий стол", desk, new Vector2(1.1f,.67f), new Color(.55f,.50f,.40f), 1);
                view.Tile("Монитор", desk + Vector2.up * .20f, new Vector2(.43f,.18f), new Color(.15f,.23f,.29f), 2);
                view.Tile("Офисный стул", desk - Vector2.up * .64f, new Vector2(.42f,.36f), new Color(.28f,.40f,.46f), 1);
            }
        }

        internal static void DressTraderRoom(Stage5PreviewController view, Vector2 center, int district, bool dealer)
        {
            for (int row=-4;row<=4;row++)
            {
                view.Tile("Шов пола",center+Vector2.up*row,new Vector2(11.45f,.045f),new Color(.06f,.08f,.1f,.45f),-2);
                for (int x=-5;x<=5;x+=2)
                    view.Tile("Стык",center+new Vector2(x+(row&1),row+.5f),new Vector2(.045f,1),new Color(.08f,.10f,.12f,.4f),-2);
            }
            void Item(CityProp.Kind item,float x,float y,float w,float h) =>
                CityProp.Put(view.transform,item,center+new Vector2(x,y),new Vector2(w,h));
            void Detail(string item,float x,float y,float w,float h) =>
                CityFittings.Place(view.transform,item,center+new Vector2(x,y),w,h);
            int index=district*2+(dealer?1:0);
            string title=index switch {0=>"МАСТЕРСКАЯ",1=>"КВАРТИРА",2=>"СЛУЖЕБНОЕ ПОМЕЩЕНИЕ",3=>"ХОЛОДИЛЬНАЯ КАМЕРА",4=>"ТРЕНАЖЁРНЫЙ ЗАЛ",_=>"СТОЛОВАЯ"};
            Color light=Game.UI.CityPixels.Tint(index switch {0=>0xffb657,1=>0xd6ae65,2=>0xbad8bd,3=>0x83deff,4=>0xf2faff,_=>0xffd18a});
            var plaque=center+Vector2.up*4.25f;
            float width=title.Length*.33f+.6f;
            view.Tile("Рама вывески",plaque,new Vector2(width,.73f),light*.83f,1);
            view.Tile("Эмаль",plaque,new Vector2(width-.12f,.62f),new Color(.08f,.13f,.16f),2);
            Stage5PreviewController.WorldLabel(view.transform,plaque,title);
            var halo=CityFittings.Place(view.transform,"LampPool",center+new Vector2(-4.5f,3.8f),2.7f,3,2);
            halo.color=new Color(light.r,light.g,light.b,.25f);
            view.Tile("Светильник",center+new Vector2(-4.5f,4.2f),new Vector2(1.45f,.12f),light,2);
            switch(district*2+(dealer?1:0))
            {
                case 0:
                    Item(CityProp.Kind.Workbench,-4.1f,2.7f,2.6f,1.6f);
                    Detail("Wheel",-4.6f,1.4f,1.1f,1.1f);
                    Detail("Wheel",-3.7f,1.15f,.95f,.95f);
                    Detail("Generator",4, -1.6f,2,1.65f);
                    Item(CityProp.Kind.Boxes,4.35f,3,1.75f,1.6f);
                    for(int i=0;i<8;i++) view.Tile("Кабель",center+new Vector2(4+.4f*Mathf.Sin(i),i*.4f-.75f),new Vector2(.1f,.5f),Color.black,0);
                    break;
                case 1:
                    view.Tile("Ковёр",center+new Vector2(-3,-.25f),new Vector2(4,3),new Color(.44f,.2f,.17f),-1);
                    Detail("Sofa",-3.9f,1,3.2f,1.6f);
                    Item(CityProp.Kind.Fridge,4.7f,3,1.45f,2.6f);
                    Item(CityProp.Kind.Table,-3,-1,1.5f,.95f);
                    Item(CityProp.Kind.Rack,4.8f,-2.4f,1.25f,2.2f);
                    break;
                case 2:
                    for(int i=0;i<3;i++) Item(CityProp.Kind.Boxes,-4.6f+i*.65f,3-i*.84f,1.8f,1.45f);
                    Item(CityProp.Kind.Trolley,-4,-1.7f,1.25f,1.2f);
                    Item(CityProp.Kind.Workbench,4,2.7f,2.8f,1.5f);
                    Item(CityProp.Kind.Rack,4.75f,-.5f,1.35f,3.2f);
                    break;
                case 3:
                    for(int i=0;i<3;i++) Item(CityProp.Kind.Meat,-5+i,2.5f-i*.2f,.9f,2.8f);
                    Detail("Fan",4,3.4f,1.55f,1.55f);
                    Item(CityProp.Kind.Boxes,4.2f,-1.6f,2.4f,2);
                    for(int i=0;i<18;i++) view.Tile("Иней",center+new Vector2(i*.6f-5,4.48f),new Vector2(.15f,.2f+i%4*.13f),light,1);
                    break;
                case 4:
                    Item(CityProp.Kind.Treadmill,-4.45f,2,1.4f,3.2f);
                    Item(CityProp.Kind.Treadmill,-2.9f,2,1.4f,3.2f);
                    Detail("Bag",4.45f,2.65f,1.5f,3.4f);
                    Detail("Weights",3.7f,-2,2.5f,1.65f);
                    Item(CityProp.Kind.Chair,-3.5f,-2,2.6f,.95f);
                    break;
                default:
                    Item(CityProp.Kind.Table,-4,1.45f,2.7f,1.75f);
                    Item(CityProp.Kind.Table,-3.5f,-1.6f,2.7f,1.75f);
                    Item(CityProp.Kind.Workbench,4,2.55f,3,1.65f);
                    Detail("Microwave",4.5f,3.55f,1.6f,.95f);
                    Detail("Coffee",3.15f,3.65f,.92f,1.4f);
                    for(int i=0;i<3;i++) view.Tile("Поднос",center+new Vector2(3+i*.8f,2),new Vector2(.65f,.45f),light,3);
                    break;
            }
            if (!dealer) CityProp.Put(view.transform,CityProp.Kind.Workbench,center+Vector2.up*1.35f,new Vector2(2.7f,1.1f));
        }

        private static void WorldSign(Stage5PreviewController view, Vector2 position, string label) =>
            Stage5PreviewController.WorldLabel(view.transform, position, label);

        internal static bool HasClearance(EncounterRoom room, Vector2 center, Vector2 size)
        {
            var min = center - size * .5f;
            var max = center + size * .5f;
            foreach (var point in room.Points)
            {
                var closest = new Vector2(Mathf.Clamp(point.X, min.x, max.x), Mathf.Clamp(point.Y, min.y, max.y));
                if ((closest - new Vector2(point.X, point.Y)).sqrMagnitude < Mathf.Pow(point.ClearanceRadius + .25f, 2))
                    return false;
            }
            return true;
        }
    }
}
