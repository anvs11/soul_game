using System;
using System.Linq;
using Game.Encounters;
using Game.Progression;

namespace Game.StreetMap
{
    public sealed class CityRegionRoute
    {
        public const int SegmentCount = 15;
        private readonly EncounterMap[] maps = new EncounterMap[SegmentCount];
        private readonly EncounterPlan[] plans = new EncounterPlan[SegmentCount];
        private readonly CityLayoutVariant[] layouts = new CityLayoutVariant[SegmentCount];
        internal CityLayoutVariant LayoutAt(int index) => layouts[index];
        public EncounterMap MapAt(int index) => maps[index];
        public EncounterPlan PlanAt(int index) => plans[index];
        public static string IdAt(int index) => CityEconomy.FullRoute[index];
        public static int DistrictAt(int index) => index / 5;
        public static bool IsBoss(int index) => CityRegionDefinition.Load().HasBoss(index);

        public CityRegionRoute(EncounterPlan first) : this(first, false) { }

        internal CityRegionRoute(EncounterPlan first, bool sewer, bool useLayouts = false)
        {
            CityRegionDefinition.Load();
            var template = StreetMapCatalog.Create();
            maps[0] = template;
            plans[0] = first ?? throw new ArgumentNullException(nameof(first));
            var planner = new EncounterPlanner();
            for (int index = sewer ? 0 : 1; index < (sewer ? SewerStage.SegmentCount : SegmentCount); index++)
            {
                string segment = sewer ? SewerStage.IdAt(index) : IdAt(index);
                string generationId = sewer ? template.MapId : index == 1 ? "fixed_street_1_2" : index == 3 ? "fixed_street_1_4" : template.MapId;
                // Limit only release elite rooms. Legacy catalog exports keep their original budgets.
                var sourceRooms = template.Rooms.ToArray();
                if (useLayouts && !sewer && index % 5 == 2)
                {
                    var elite = sourceRooms[4];
                    var budget = elite.Budget;
                    sourceRooms[4] = new EncounterRoom(elite.RoomId, elite.CenterX, elite.CenterY, elite.Width, elite.Height,
                        new RoomBudget(budget.MinEnemies, budget.MaxEnemies, budget.MaxCost, budget.MaxWaves, 6), elite.Points, true);
                }
                var generationMap = new EncounterMap(generationId, template.MapVersion, sourceRooms);
                int seed = sewer ? unchecked(first.Seed + (index + 15) * 1249) :
                    index == 1 || index == 3 ? first.Seed : unchecked(first.Seed + index * 1249);
                var generated = planner.Generate(new EncounterRequest(seed, first.GeneratorVersion, first.ContentVersion, generationMap));
                if (!generated.IsSuccess) throw new InvalidOperationException(generated.Diagnostic);
                var rooms = generationMap.Rooms.ToArray();
                var encounter = generated.Plan.Rooms.Select(room =>
                    new RoomPlan(room.RoomId, room.Waves.Select(wave =>
                        new WavePlan(wave.WaveId, wave.DelaySeconds, wave.Spawns.Select(spawn =>
                            new SpawnPlan(segment + "/" + spawn.SpawnId, spawn.EnemyTypeId, spawn.PointId, spawn.ReservedSummons)))))).ToArray();
                if (sewer || IsBoss(index))
                {
                    var final = rooms[4];
                    bool boss = !sewer || index == SewerStage.SegmentCount - 1;
                    string[] types = boss ? new[] { EnemyTypes.HeavyBoss } : new[] { EnemyTypes.Melee, EnemyTypes.Jumper, EnemyTypes.Shooter };
                    var points = types.Select((type, slot) =>
                        new SpawnPoint(boss ? "boss" : "final_" + slot, boss ? 0 : -7 + slot * 7, 4, boss ? 1.2f : .7f, new[] { type })).ToArray();
                    rooms[4] = new EncounterRoom(final.RoomId, final.CenterX, final.CenterY, final.Width, final.Height,
                        new RoomBudget(types.Length, types.Length, types.Sum(EnemyTypes.Cost), 1), points, boss);
                    int slot = Array.FindIndex(encounter, room => room.RoomId == final.RoomId);
                    encounter[slot] = new RoomPlan(final.RoomId, new[] { new WavePlan(boss ? "boss" : "final", 0, types.Select((type, i) =>
                        new SpawnPlan(segment + (boss ? "/boss" : "/guard/" + i), type, points[i].PointId))) });
                }
                var map = new EncounterMap((sewer ? "sewer_" : "city_") + segment, template.MapVersion, rooms);
                var plan = new EncounterPlan(first.Seed, first.GeneratorVersion, first.ContentVersion, map.MapId, map.MapVersion, encounter);
                var validation = EncounterPlanValidator.Validate(map, plan);
                if (!validation.IsSuccess) throw new InvalidOperationException(validation.Diagnostic);
                maps[index] = map;
                plans[index] = plan;
            }
            if (useLayouts && !sewer)
                for (int index = 0; index < SegmentCount; index++)
                    BuildReleaseSegment(first, index);
            if (useLayouts && sewer)
                for (int index = 0; index < SewerStage.SegmentCount; index++)
                    ApplyDistrictEnemies(index, 3);
        }

        private void BuildReleaseSegment(EncounterPlan first, int index)
        {
            var layout = CityLayoutVariants.At(first.Seed, index);
            layouts[index] = layout;
            var previous = maps[index];
            var originalPlan = plans[index];
            var rooms = previous.Rooms.ToArray();
            var encounters = originalPlan.Rooms.ToArray();
            bool ordinarySegment = index % 5 is 0 or 1 or 3;
            uint roll = unchecked((uint)first.Seed * 2654435761u + (uint)index * 2246822519u);
            int mixedSlot = ordinarySegment && (roll >> 16) % 2 == 0 ? 1 + (int)(roll % 4) : -1;

            for (int slot = 0; slot < rooms.Length; slot++)
            {
                var room = rooms[slot];
                var center = layout.Rooms[slot].Center;
                var source = originalPlan.Rooms.Single(candidate => candidate.RoomId == room.RoomId);
                int encounterSlot = Array.IndexOf(encounters, source);
                if (slot != 4 || !ordinarySegment)
                    rooms[slot] = new EncounterRoom(room.RoomId, center.x, center.y, room.Width, room.Height,
                        room.Budget, room.Points, room.IsElite);
                if (slot == 0 || slot == 4 && !ordinarySegment) continue;

                var donor = slot == 4 ? previous.Rooms[1] : room;
                var donorPlan = originalPlan.Rooms.Single(candidate => candidate.RoomId == donor.RoomId);
                var spawns = donorPlan.Waves.SelectMany(wave => wave.Spawns).Select(spawn =>
                    new SpawnPlan(IdAt(index) + "/" + room.RoomId + "/" + spawn.PointId, spawn.EnemyTypeId, spawn.PointId)).ToList();
                var points = donor.Points.ToList();
                int summons = 0;
                if (slot == mixedSlot)
                {
                    var elites = new[] { EnemyTypes.SlimeGrenadier, EnemyTypes.ShieldShotgun, EnemyTypes.TeleportNurse };
                    string type = elites[(int)((roll >> 8) % 3)];
                    summons = type == EnemyTypes.SlimeGrenadier ? 4 : 0;
                    points.Add(new SpawnPoint("mixed_elite", 3, 0, 1, new[] { type }));
                    spawns.Add(new SpawnPlan(IdAt(index) + "/" + room.RoomId + "/mixed_elite", type, "mixed_elite", summons));
                }
                rooms[slot] = new EncounterRoom(room.RoomId, center.x, center.y, room.Width, room.Height,
                    new RoomBudget(spawns.Count, spawns.Count, spawns.Sum(spawn => EnemyTypes.Cost(spawn.EnemyTypeId)), 1, summons),
                    points, allowsMixedElite: slot == mixedSlot);
                encounters[encounterSlot] = new RoomPlan(room.RoomId, new[] { new WavePlan("arrival", 0, spawns) });
            }
            maps[index] = new EncounterMap(previous.MapId, previous.MapVersion, rooms);
            plans[index] = new EncounterPlan(first.Seed, first.GeneratorVersion, first.ContentVersion,
                previous.MapId, previous.MapVersion, encounters);
            var validation = EncounterPlanValidator.Validate(maps[index], plans[index]);
            if (!validation.IsSuccess) throw new InvalidOperationException(validation.Diagnostic);
            int district = DistrictAt(index);
            if (district > 0) ApplyDistrictEnemies(index, district);
        }

        private void ApplyDistrictEnemies(int index, int district)
        {
            var map = maps[index];
            var plan = plans[index];
            var rooms = map.Rooms.ToArray();
            var encounters = plan.Rooms.ToArray();
            for (int slot = 1; slot < rooms.Length; slot++)
            {
                var room = rooms[slot];
                if (room.IsElite) continue;
                int planSlot = Array.FindIndex(encounters, candidate => candidate.RoomId == room.RoomId);
                var original = encounters[planSlot];
                int shooter = 0;
                var replacements = original.Waves.SelectMany(wave => wave.Spawns).ToDictionary(
                    spawn => spawn.PointId, spawn =>
                    {
                        if (spawn.EnemyTypeId == EnemyTypes.Jumper)
                            return district == 1 ? EnemyTypes.MarketButcher :
                                district == 2 ? EnemyTypes.Cleaner : EnemyTypes.RatThrower;
                        if (spawn.EnemyTypeId == EnemyTypes.Shooter && shooter++ % 2 == 0)
                            return district == 1 ? EnemyTypes.CartPusher :
                                district == 2 ? EnemyTypes.Clerk : EnemyTypes.ManholeThrower;
                        return spawn.EnemyTypeId;
                    });
                rooms[slot] = new EncounterRoom(room.RoomId, room.CenterX, room.CenterY, room.Width, room.Height,
                    room.Budget, room.Points.Select(point =>
                        replacements.TryGetValue(point.PointId, out string type) && EnemyTypes.IsDistrictEnemy(type)
                            ? new SpawnPoint(point.PointId, point.X, point.Y, point.ClearanceRadius, new[] { type }) : point),
                    allowsMixedElite: room.AllowsMixedElite);
                encounters[planSlot] = new RoomPlan(room.RoomId, original.Waves.Select(wave =>
                    new WavePlan(wave.WaveId, wave.DelaySeconds, wave.Spawns.Select(spawn =>
                        new SpawnPlan(spawn.SpawnId, replacements[spawn.PointId], spawn.PointId, spawn.ReservedSummons)))));
            }
            maps[index] = new EncounterMap(map.MapId, map.MapVersion, rooms);
            plans[index] = new EncounterPlan(plan.Seed, plan.GeneratorVersion, plan.ContentVersion,
                map.MapId, map.MapVersion, encounters);
            var validation = EncounterPlanValidator.Validate(maps[index], plans[index]);
            if (!validation.IsSuccess) throw new InvalidOperationException(validation.Diagnostic);
        }
    }
}
