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
            if (roof) DressHelipad(view.MapRooms[4].Center, view.Tile);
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
                    view.Tile(signal ? "Линзы светофора" : "Отблеск огня",
                        center + Vector2.right * (signal ? .58f : 0), new Vector2(.30f,.24f),
                        signal ? new Color(.87f,.62f,.24f) : new Color(.94f,.46f,.18f), 2);
                    if (++added == 2) break;
                }
            }
        }

        internal static void DressHelipad(Vector2 center,
            System.Func<string, Vector2, Vector2, Color, int, GameObject> tile)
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

            var wreck = center + new Vector2(4, 1);
            tile("Корпус вертолёта", wreck + Vector2.right * 1.35f,
                new Vector2(2.7f,1.35f), new Color(.30f,.39f,.39f), -3);
            tile("Стекло кабины", wreck + Vector2.right * .48f,
                new Vector2(.70f,1.09f), new Color(.15f,.23f,.27f), -2);
            tile("Хвост вертолёта", wreck + Vector2.right * 3.08f,
                new Vector2(1.4f,.42f), new Color(.24f,.29f,.30f), -3);
            tile("Провода", center + Vector2.up * 8, new Vector2(8,.08f), new Color(.20f,.22f,.24f), -2);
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
