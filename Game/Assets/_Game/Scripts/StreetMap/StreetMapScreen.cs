using System;
using Game.Actors;
using Game.AI;
using Game.Combat;
using Game.Core;
using Game.Encounters;
using Game.Input;
using System.Collections.Generic;
using Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.StreetMap
{
    public sealed class StreetMapScreen : FlowScreen
    {
        [SerializeField] private PlayerCombatFacade player;
        [SerializeField] private SandboxEnemy[] enemies;
        [SerializeField] private TargetRegistry registry;
        [SerializeField] private HudPresenter hud;
        private RunCoordinator run;
        private BattleControls controls;
        private Collider2D heroCollider;
        private readonly bool[] visited = new bool[5];
        private readonly HashSet<string> cleared = new HashSet<string>(StringComparer.Ordinal);
        public RoomController[] Rooms { get; private set; }
        internal CityLayoutVariant Layout { get; private set; }
        private IReadOnlyList<StreetMapLayout.Room> practiceRooms;
        private DamageReceiver practiceBossHealth;
        private CityHeavyBoss cityBoss;
        private CityEncounterBanner banner;
        private bool bossAnnounced;
        private void LateUpdate()
        {
            if (cityBoss != null && hud != null) hud.BossBar(cityBoss,practiceRooms != null);
        }
        internal IReadOnlyList<StreetMapLayout.Room> MapRooms => ranchStage != null
            ? RanchLayout.Rooms : practiceRooms ?? Layout?.Rooms ?? StreetMapLayout.Rooms;
        internal IReadOnlyList<RectInt> MapCorridors => ranchStage != null
            ? RanchLayout.Corridors : practiceRooms != null ? Array.Empty<RectInt>() : Layout?.Corridors ?? StreetMapLayout.Corridors;
        internal Rect MiniMapBounds => ranchStage != null ? RanchLayout.CameraBounds : practiceRooms != null
            ? new Rect(practiceRooms[0].Bounds.position, practiceRooms[0].Bounds.size) : Layout?.Bounds ?? StreetMapLayout.CameraBounds;
        public int ClearedCount => cleared.Count;
        internal bool CanAffectStreetRoom(string id) => run!=null && run.Phase==RunPhase.InArena &&
            player!=null && !player.IsDead && !run.HasPendingStreetExit && !run.Stage5FinishBlocked && !cleared.Contains(id) && CurrentRoomId==id;
        public FixedMapPortal Portal {get;private set;}
        public StreetMiniMap MiniMap {get;private set;}
        internal CityRoomContours RoomContours { get; private set; }
        internal Rect WorldCameraBounds => Layout?.Bounds ?? (run?.FullCityRoute != null && run.CitySegmentIndex >= 5 && !run.IsFinalCitySegment
            ? new Rect(-13, -14, 116, 56)
            : StreetMapLayout.CameraBounds);
        private int lastStatus=-1;
        public event Action<string,string> RoomCleared;
        internal EncounterRoom CatalogRoom => run.FullCityRoute.MapAt(run.CitySegmentIndex).Rooms[1];
        public PlayerCombatFacade Player => player;
        public bool IsPaused { get; private set; }
        public string CurrentRoomId { get; private set; } = "entry";
        public bool HasVisited(int index) => visited[index];
        private Stage4CombatAssets combatAssets;
        private readonly List<RoomPickup> pickups = new List<RoomPickup>();
        public bool IsCombatReady => combatAssets != null;
        private Stage5PreviewController preview;
        private SewerEntryScreen sewerEntry;
        private SewerStage sewerStage;
        private RanchStage ranchStage;
        private RanchRunProgress ranchProgress;
        private UnityEngine.UI.Button ranchRetry;
        private WeaponController sewerWeapon;
        private Button sewerBackpack;
        private UnityEngine.UI.Button sewerRetry;
        private Vector2 SewerHatch => MapRooms[4].Center + new Vector2(-5, -3);
        private int boundCitySegment;
        private bool exitDressed;
        internal EncounterPlan ActiveEncounter => run.FullCityRoute?.PlanAt(run.CitySegmentIndex) ?? run.CurrentRequest.FixedEncounter;
        internal CityFeedback Feedback { get; private set; }
        internal Vector2 MiniMapPosition => preview != null ? preview.MapPosition : (Vector2)player.transform.position;
        internal void ReleaseHeldControls() => controls.ClearHeld();
        protected override bool ShowView => false;
        protected override string Title => "";
        protected override string Description => "";
        protected override string ButtonLabel => "";
        protected override bool CanAct(RunCoordinator value) => false;
        protected override void Act(RunCoordinator value) { }
        protected override string Message(RunCoordinator value) => "";

        public void Configure(PlayerCombatFacade hero, SandboxEnemy[] targets, TargetRegistry targetsRegistry, HudPresenter view)
        { player = hero; enemies = targets; registry = targetsRegistry; hud = view; }

        protected override void OnBound(RunCoordinator value)
        {
            DetachCombat();
            if (!value.CurrentRequest.IsFixedStreet1_1 || player == null || registry == null || hud == null || enemies == null || enemies.Length != 6)
                throw new InvalidOperationException("FixedStreet1_1 requires its hero, registry, HUD and six diagnostic melee enemies.");
            run = value;
            boundCitySegment = value.CitySegmentIndex;
            cleared.Clear();
            Array.Clear(visited, 0, visited.Length);
            visited[0] = true;
            CurrentRoomId = "entry";
            heroCollider = player.GetComponent<Collider2D>();
            if (player.GetComponent<PlayerDodgeController>() == null)
                player.gameObject.AddComponent<PlayerDodgeController>();
            player.SetControlsEnabled(false);
            player.GetComponent<DamageReceiver>().ApplyStartingArmorBonus(value.CityArmorBonus);
            if (value.CurrentRequest.UseCityLayoutVariants)
                player.GetComponent<WeaponController>().State.KnifeRecoveryMultiplier = 1.2f;
            player.GetComponent<AutoAimSelector>().Configure(registry);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] == null) throw new InvalidOperationException("Missing diagnostic enemy.");
                enemies[i].gameObject.SetActive(false);
            }
            if (value.FullCityRoute != null)
            {
                Layout = value.FullCityRoute.LayoutAt(value.CitySegmentIndex);
                if (Layout != null)
                    foreach (var root in gameObject.scene.GetRootGameObjects())
                        if (root.name.StartsWith("FixedStreetGeometry", StringComparison.Ordinal)) root.SetActive(false);
                RoomContours = new CityRoomContours(value.CitySegmentIndex, value.CurrentRequest.Seed, Layout);
                RoomContours.AddBoundaries(transform);
            }
            if (value.CurrentRequest.PracticeBossDistrict is int district) CreateBossPractice(value.RunId, district);
            else if (value.CurrentRequest.IsRanch) CreateRanch(value.RunId);
            else CreateRooms(value.RunId);
            MiniMap=gameObject.AddComponent<StreetMiniMap>();MiniMap.Initialize(this);
            var portal=new GameObject("FinalPortal");portal.transform.SetParent(transform,false);
            Portal=portal.AddComponent<FixedMapPortal>();Portal.Initialize(player.GetComponent<SpriteRenderer>().sprite);
            if (Layout != null) Portal.RoomBounds = Layout.Rooms[4].Bounds;
            if (value.CanEnterSewer) Portal.ReservedPosition = SewerHatch;
            controls = GetComponent<BattleControls>() ?? gameObject.AddComponent<BattleControls>();
            bool stage5 = !value.IsInSewer && (value.CurrentRequest.IsStage5Preview || value.CurrentRequest.IsStage5City);
            controls.Initialize(TogglePause, Resume, Leave, enableDodge: true, enableNpc: stage5);
            if (value.CurrentRequest.IsRanch)
            {
                ranchRetry = Stage5PreviewView.Button("Повторить сохранение", controls.SafeRoot, Vector2.zero, RetryRanchSave);
                ranchRetry.gameObject.SetActive(false);
                ranchProgress = new RanchRunProgress(value, player, Rooms, transform, UpdateRoomLabel);
            }
            if (value.IsInSewer) BuildSewer();
            if (stage5)
            {
                preview = gameObject.AddComponent<Stage5PreviewController>();
                preview.Initialize(this, value, controls);
                if (value.CurrentRequest.IsStage5City)
                {
                    var art = new GameObject("City facades and street surface").AddComponent<CityStreetArt>();
                    art.transform.SetParent(transform, false);
                    if (value.CurrentRequest.IsFullCity && value.CitySegmentIndex >= 5)
                    {
                        art.Build(RoomContours, CityRegionRoute.DistrictAt(value.CitySegmentIndex), value.IsFinalCitySegment);
                    }
                    else art.Build(RoomContours);
                    if (value.FullCityRoute != null)
                        CityDistrictDressing.Build(preview, value.FullCityRoute.MapAt(value.CitySegmentIndex), value.CitySegmentIndex);
                    Feedback = gameObject.AddComponent<CityFeedback>();
                    Feedback.Bind(player);
                    foreach (var room in Rooms) room.CanBeginEncounter = () => !preview.HasPendingCheckpoint;
                    if (!value.CityRuntime.HasSeenTutorial)
                        gameObject.AddComponent<CityTutorial>().Initialize(this, value.CityRuntime, controls.SafeRoot);
                }
            }
            if (value.CurrentRequest.VisualPreview != CityVisualPreview.None &&
                (value.IsInSewer ? value.CitySegmentIndex == 1 : value.CitySegmentIndex is 0 or 5 or 13))
            {
                Physics2D.SyncTransforms();
                CityProp.Sample(this,value.IsInSewer ? 3 : CityRegionRoute.DistrictAt(value.CitySegmentIndex),value.CurrentRequest.Seed);
            }
            if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = false;
            if(value.CurrentRequest.IsFullCity || value.CurrentRequest.UseCityLayoutVariants ||
               value.CurrentRequest.VisualPreview != CityVisualPreview.None || value.CurrentRequest.PracticeBossDistrict.HasValue)
                {
                var heroArt=player.gameObject.AddComponent<CityCombatFigure>();heroArt.Bind(-1);heroArt.DepthBoss=cityBoss;
            }
            if(value.CurrentRequest.IsFullCity || practiceRooms!=null){
                banner=gameObject.AddComponent<CityEncounterBanner>();bossAnnounced=false;
                if(cityBoss!=null)Rooms[Rooms.Length-1].BeforeDoorsClose=BossEntry;
            }
            player.Died += OnPlayerDied;
            player.PauseRequested += TogglePause;
            player.InteractRequested += TryExit;
            run.Changed += OnPhaseChanged;
            hud.Bind(player);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (value.CurrentRequest.IsFullCity || practiceRooms != null)
                gameObject.AddComponent<CityCombatReport>().Bind(this,value,cityBoss);
#endif
            string seed = value.CurrentRequest.FixedEncounter == null ? "Тестовый маршрут" : "Seed " + value.CurrentRequest.Seed;
            hud.SetHint(practiceRooms != null ? "Пистолет · 100 урона за попадание · Shift: кувырок · Esc: пауза" :
                value.CurrentRequest.IsRanch ? "Ранчо · 5-1 · " + seed + " · E: подбор / выход" :
                value.IsInSewer ? value.CitySegmentId + " · Shift: кувырок · E: поиск / выход" : value.CurrentRequest.IsStage5City
                ? run.CitySegmentId + " · " + seed + " · Shift: кувырок · Esc: пауза"
                : "1-1 · " + seed + " · WASD / Space / Q · Shift: кувырок · E: подбор / портал · Esc: пауза");
            UpdateRoomLabel();
            OnPhaseChanged();
        }

        private void CreateBossPractice(string runId, int district)
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
                if (root.name.StartsWith("FixedStreetGeometry", StringComparison.Ordinal)) root.SetActive(false);
            var arena = StreetMapLayout.Rooms[4];
            var bounds = arena.Bounds;
            practiceRooms = new[] { arena };
            CurrentRoomId = arena.Id;
            var playerBody = player.GetComponent<Rigidbody2D>();
            playerBody.position = arena.Center + Vector2.down * 5.4f;
            player.transform.position = playerBody.position;
            player.GetComponent<WeaponController>().CityBossPractice = true;
            Camera.main?.GetComponent<BoundedFollowCamera>()?.Configure(player.transform, MiniMapBounds);

            var sprite = player.GetComponent<SpriteRenderer>().sprite;
            Color floor = district switch
            {
                1 => new Color(.26f,.36f,.42f), 2 => new Color(.26f,.29f,.33f),
                3 => new Color(.24f,.32f,.25f), _ => new Color(.22f,.26f,.28f)
            };
            PaintArena("Пол арены", arena.Center, bounds.size, floor, -8);
            Vector2 half = (Vector2)bounds.size * .5f;
            foreach (int side in new[] { -1, 1 })
            {
                Wall(arena.Center + Vector2.right * side * (half.x + .26f), new Vector2(.52f, bounds.height + 1));
                Wall(arena.Center + Vector2.up * side * (half.y + .26f), new Vector2(bounds.width + 1, .52f));
            }
            if (district == 2)
            {
                Vector2? sign = CityDistrictDressing.DressHelipad(arena.Center, PaintArena);
                if (sign.HasValue)
                    Stage5PreviewController.WorldLabel(transform, arena.Center + sign.Value,
                        CityDistrictDressing.HelipadSign);
            }
            if (district == 3)
            {
                var light = new GameObject("Свет факела").AddComponent<SewerLighting>();
                light.transform.SetParent(transform, false);
                light.Initialize(player.transform, sprite);
            }
            Feedback = gameObject.AddComponent<CityFeedback>();
            Feedback.Bind(player);
            var boss = CityHeavyBoss.Create(transform, player.GetComponent<ProjectilePool>().Template, district, arena.Center);
            cityBoss = boss;
            boss.EnableCoverNavigation();
            practiceBossHealth = boss.GetComponent<DamageReceiver>();
            practiceBossHealth.DamageApplied += UpdatePracticeBossHealth;
            var spawn = new SpawnPoint("boss", 0, 4, 1.2f, new[] { EnemyTypes.HeavyBoss });
            var encounter = new EncounterRoom(arena.Id, arena.Center.x, arena.Center.y, bounds.width, bounds.height,
                new RoomBudget(1, 1, EnemyTypes.Cost(EnemyTypes.HeavyBoss), 1), new[] { spawn }, true);
            var plan = new RoomPlan(arena.Id, new[] { new WavePlan("boss", 0,
                new[] { new SpawnPlan("practice/boss", EnemyTypes.HeavyBoss, spawn.PointId) }) });
            var room = new GameObject("Проверка босса").AddComponent<RoomController>();
            room.transform.SetParent(transform, false);
            if (district == 3) DressSewerWater(encounter,sprite,false);
            room.Configure(runId, encounter, plan, player, registry, new MonoBehaviour[] { boss }, Array.Empty<DoorController>());
            room.Cleared += OnRoomCleared;
            Rooms = new[] { room };

            void Wall(Vector2 position, Vector2 size)
            {
                var wall = PaintArena("Граница арены", position, size, new Color(.48f,.51f,.51f), 0);
                wall.layer = LayerMask.NameToLayer("World");
                wall.AddComponent<BoxCollider2D>().size = sprite.bounds.size;
            }

            GameObject PaintArena(string name, Vector2 position, Vector2 size, Color color, int order)
            {
                var tile = new GameObject(name);
                tile.transform.SetParent(transform, false);
                tile.transform.position = position;
                tile.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1);
                var renderer = tile.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.color = color;
                renderer.sortingOrder = order;
                return tile;
            }
        }

        private void UpdatePracticeBossHealth(DamageResult result) => UpdateRoomLabel();

        private void Update()
        {
            if (run == null || run.Phase != RunPhase.InArena || IsPaused || player.IsDead || heroCollider == null) return;
            if (ranchProgress != null && run.Stage5FinishBlocked) return;
            ranchProgress?.CollectNearbyCurrency();
            if (sewerWeapon != null)
            {
                controls.SetPassageLabel(sewerWeapon.TorchReadyMode ? "Факел" : sewerWeapon.State.IsMelee ? "Нож" : "Огонь");
                sewerBackpack.gameObject.SetActive(run.CityAmmo.Count(run.CityWeapon) > 0 && !run.Stage5FinishBlocked);
            }
            var mapRooms = MapRooms;
            for (int index = 0; index < mapRooms.Count; index++)
            {
                if (!StreetMapLayout.ContainsHero(mapRooms[index], heroCollider.bounds)) continue;
                bool roomChanged = CurrentRoomId != mapRooms[index].Id;
                CurrentRoomId = mapRooms[index].Id;
                if (!visited[index])
                {
                    visited[index] = true;
                }
                if (roomChanged) UpdateRoomLabel();
                int status=ClearedCount*10000;
                foreach(var room in Rooms)status+=room.State.PendingCount*100+room.State.AliveCount*10+(int)room.State.Phase;
                if(lastStatus!=status){lastStatus=status;UpdateRoomLabel();}
                return;
            }
        }

        private void CreateRanch(string runId)
        {
            ranchStage = RanchStage.Load();
            var prefabs = Resources.Load<FixedEncounterPrefabs>(FixedEncounterPrefabs.ResourceName);
            combatAssets = Resources.Load<Stage4CombatAssets>(Stage4CombatAssets.ResourceName);
            if (prefabs == null || !prefabs.IsComplete || combatAssets == null || !combatAssets.IsComplete)
                throw new InvalidOperationException("Missing Ranch encounters or supply prefabs.");
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (root.name.StartsWith("FixedStreetGeometry", StringComparison.Ordinal)) root.SetActive(false);
                var follow = root.GetComponent<BoundedFollowCamera>();
                if (follow != null) follow.Configure(player.transform, RanchLayout.CameraBounds);
            }
            var ranch = new RanchMapScene(transform, player.GetComponent<SpriteRenderer>().sprite);
            Rooms = ranch.Build(runId, ActiveEncounter, player, registry, prefabs, ranchStage);
            foreach (var room in Rooms) room.Cleared += OnRoomCleared;
        }
        private void CreateRooms(string runId)
        {
            if (Rooms != null) throw new InvalidOperationException("Load a fresh map for a new run.");
            bool seeded = run.CurrentRequest.FixedEncounter != null;
            var map = run.FullCityRoute?.MapAt(run.CitySegmentIndex) ??
                (seeded ? StreetMapCatalog.Create() : EncounterExample.CreateMap());
            var plan = ActiveEncounter ?? EncounterExample.CreateFixedPlan(run.CurrentRequest.Seed);
            var validation = seeded && run.FullCityRoute == null ? EncounterPlanValidator.ValidateStage(map, plan) : EncounterPlanValidator.Validate(map,plan);
            if (!validation.IsSuccess) throw new InvalidOperationException(validation.Diagnostic);
            var prefabs = seeded ? Resources.Load<FixedEncounterPrefabs>(FixedEncounterPrefabs.ResourceName) : null;
            if (seeded && (prefabs == null || !prefabs.IsComplete)) throw new InvalidOperationException("Missing encounter prefabs.");
            combatAssets = seeded ? Resources.Load<Stage4CombatAssets>(Stage4CombatAssets.ResourceName) : null;
            if (seeded && (combatAssets == null || !combatAssets.IsComplete)) throw new InvalidOperationException("Missing elite and reward prefabs.");
            if (seeded) HideDiagnosticMarkers();
            var actorRoot = new GameObject("EncounterActors");
            actorRoot.SetActive(false);
            actorRoot.transform.SetParent(transform, false);
            var positions = new[]
            {
                new[] {new Vector2(13,0),new Vector2(23,8)},
                new[] {new Vector2(23,16),new Vector2(33,24)},
                new[] {new Vector2(41,24),new Vector2(61,24)}
            };
            Rooms = new RoomController[4];
            var sprite = player.GetComponent<SpriteRenderer>().sprite;
            for (int index=0;index<3;index++)
            {
                var description=map.Rooms[index+1]; var geometry=MapRooms[index+1];
                if (geometry.Id != description.RoomId || geometry.Center != new Vector2(description.CenterX,description.CenterY) || geometry.Bounds.width != description.Width || geometry.Bounds.height != description.Height)
                    throw new InvalidOperationException("Map/contract geometry mismatch.");
                var gates = Layout == null ? new DoorController[2] : BuildLayoutDoors(index + 1, sprite);
                for (int side=0;Layout == null && side<2;side++)
                {
                    var gate=new GameObject(description.RoomId+"_Door_"+side).AddComponent<DoorController>();
                    gate.transform.SetParent(transform,false);
                    bool horizontal = index==0 ? side==1 : index==1 && side==0;
                    gate.Configure(sprite,positions[index][side],horizontal ? new Vector2(4,.5f) : new Vector2(.5f,4));
                    gates[side]=gate;
                }
                var room=new GameObject(description.RoomId+"_Encounter").AddComponent<RoomController>();
                room.transform.SetParent(transform,false);
                var roomPlan = FindRoom(plan, description.RoomId);
                MonoBehaviour[] actors = seeded ? CreateActors(roomPlan, prefabs, actorRoot.transform) :
                    new MonoBehaviour[] { enemies[index*2], enemies[index*2+1] };
                room.Configure(runId,description,roomPlan,player,registry,actors,gates,combatAssets);
                room.Cleared+=OnRoomCleared; Rooms[index]=room;
            }
            var elite=MapRooms[4];
            var diagnosticPoints=new[]{new SpawnPoint("diagnostic_0",-7,4,.6f,new[]{EnemyTypes.Melee}),new SpawnPoint("diagnostic_1",7,4,.6f,new[]{EnemyTypes.Melee})};
            var description4=new EncounterRoom("elite",elite.Center.x,elite.Center.y,28,24,new RoomBudget(2,2,2,1),diagnosticPoints);
            var plan4=new RoomPlan("elite",new[]{new WavePlan("diagnostic",0,new[]{new SpawnPlan("elite/diagnostic/0",EnemyTypes.Melee,"diagnostic_0"),new SpawnPlan("elite/diagnostic/1",EnemyTypes.Melee,"diagnostic_1")})});
            MonoBehaviour[] actors4;
            if (seeded)
            {
                description4 = map.Rooms[4];
                plan4 = FindRoom(plan, "elite");
                var actors = new List<MonoBehaviour>();
                foreach (var wave in plan4.Waves)
                foreach (var spawn in wave.Spawns)
                {
                    var actor = spawn.EnemyTypeId == EnemyTypes.HeavyBoss
                        ? CityHeavyBoss.Create(actorRoot.transform, player.GetComponent<ProjectilePool>().Template,
                            run.IsInSewer ? 3 : CityRegionRoute.DistrictAt(run.CitySegmentIndex), elite.Center)
                        : CreateEncounterActor(spawn.EnemyTypeId, prefabs, actorRoot.transform);
                    if (actor is CityHeavyBoss heavy) cityBoss = heavy;
                    EnableCoverRouting(actor);
                    actor.name = spawn.SpawnId;
                    actors.Add(actor);
                }
                actors4 = actors.ToArray();
            }
            else
            {
                actors4 = new MonoBehaviour[2];
                for (int i = 0; i < actors4.Length; i++) actors4[i] = Instantiate(enemies[0], actorRoot.transform);
            }
            var finalGates = Layout == null
                ? new[] { BuildDoor("EliteDoor", sprite, new Vector2(69,24), new Vector2(.5f,4)) }
                : BuildLayoutDoors(4, sprite);
            var finalRoom=new GameObject(seeded ? "EliteEncounter" : "EliteDiagnostic").AddComponent<RoomController>();finalRoom.transform.SetParent(transform,false);
            finalRoom.Configure(runId,description4,plan4,player,registry,actors4,finalGates,combatAssets);finalRoom.Cleared+=OnRoomCleared;Rooms[3]=finalRoom;
            actorRoot.SetActive(true);
        }

        private DoorController[] BuildLayoutDoors(int index, Sprite sprite)
        {
            var room = MapRooms[index];
            var gates = new List<DoorController>();
            foreach (var passage in Layout.Passages)
            {
                if (passage.From != index && passage.To != index) continue;
                var rect = passage.Bounds;
                Vector2 center = rect.center;
                var neighbor = MapRooms[passage.From == index ? passage.To : passage.From];
                bool horizontal = Mathf.Approximately(room.Center.y, neighbor.Center.y);
                Vector2 position = horizontal
                    ? new Vector2(center.x < room.Center.x ? rect.xMax : rect.xMin, center.y)
                    : new Vector2(center.x, center.y < room.Center.y ? rect.yMax : rect.yMin);
                Vector2 size = horizontal ? new Vector2(.5f, rect.height) : new Vector2(rect.width, .5f);
                gates.Add(BuildDoor(room.Id + "_Door_" + gates.Count, sprite, position, size));
            }
            return gates.ToArray();
        }

        private DoorController BuildDoor(string name, Sprite sprite, Vector2 position, Vector2 size)
        {
            var gate = new GameObject(name).AddComponent<DoorController>();
            gate.transform.SetParent(transform, false);
            gate.Configure(sprite, position, size);
            return gate;
        }
        private void HideDiagnosticMarkers()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (!root.name.StartsWith("FixedStreetGeometry", StringComparison.Ordinal)) continue;
                foreach (var marker in root.GetComponentsInChildren<Transform>(true))
                {
                    if (marker.name == "Placeholder_NOT_AN_ENEMY" || marker.name == "EliteWarning_label")
                        marker.gameObject.SetActive(false);
                    else if (run.CurrentRequest.IsStage5City && marker.TryGetComponent<TextMesh>(out _))
                        marker.gameObject.SetActive(false);
                    else if (run.CurrentRequest.IsStage5City && marker.name.StartsWith("Wall_", StringComparison.Ordinal) &&
                        marker.TryGetComponent<SpriteRenderer>(out var wallRenderer))
                        wallRenderer.forceRenderingOff = true;
                    else if (marker.name == "elite_label" && marker.TryGetComponent<TextMesh>(out var label))
                        label.text = "ELITE";
                }
            }
        }
        private static RoomPlan FindRoom(EncounterPlan plan, string id)
        {
            foreach (var room in plan.Rooms) if (room.RoomId == id) return room;
            throw new InvalidOperationException("Missing room plan: " + id);
        }
        private MonoBehaviour[] CreateActors(RoomPlan room, FixedEncounterPrefabs prefabs, Transform parent)
        {
            var actors = new List<MonoBehaviour>();
            foreach (var wave in room.Waves)
                foreach (var spawn in wave.Spawns)
                {
                    var actor = CreateEncounterActor(spawn.EnemyTypeId, prefabs, parent);
                    if (run.FullCityRoute != null)
                    {
                        int district = CityRegionRoute.DistrictAt(run.CitySegmentIndex);
                        EnableCoverRouting(actor);
                        if (actor is ShootingEnemy shooter) shooter.MarketVolley = district == 1;
                        if (actor is JumpingEnemy jumper) jumper.FlankInBuilding = district == 2;
                    }
                    actor.gameObject.SetActive(false);
                    actor.name = spawn.SpawnId;
                    actors.Add(actor);
                }
            return actors.ToArray();
        }

        private MonoBehaviour CreateEncounterActor(string enemyType, FixedEncounterPrefabs prefabs, Transform parent)
        {
            if (EnemyTypes.IsElite(enemyType))
            {
                var elite = combatAssets.CreateElite(enemyType, parent);
                if (run.CurrentRequest.IsFullCity) elite.gameObject.AddComponent<CityEliteView>();
                return elite;
            }
            if (EnemyTypes.IsDistrictEnemy(enemyType))
                return CityDistrictEnemy.Create(enemyType, parent, player.GetComponent<ProjectilePool>().Template);
            var actor = prefabs.InstantiateActor(enemyType, parent);
            if (run.CurrentRequest.IsFullCity)
            {
                if ((run.CurrentRequest.UseCityLayoutVariants || run.CurrentRequest.VisualPreview!=CityVisualPreview.None) &&
                    enemyType is EnemyTypes.Jumper or EnemyTypes.Shooter)
                    actor.GetComponent<DamageReceiver>().Configure(enemyType == EnemyTypes.Jumper ? 33 : 25.5f, 0, 0);
                int district = run.IsInSewer ? 3 : CityRegionRoute.DistrictAt(run.CitySegmentIndex);
                Color uniform = district switch
                {
                    1 => new Color(.66f,.40f,.38f), 2 => new Color(.58f,.66f,.76f),
                    3 => new Color(.45f,.48f,.27f), _ => new Color(.72f,.55f,.39f)
                };
                var sprite = actor.GetComponent<SpriteRenderer>();
                sprite.sprite = CityActorArt.Figure("ordinary_" + district + enemyType, uniform);
                sprite.color = Color.white;
                if(enemyType is EnemyTypes.Melee or EnemyTypes.Shooter or EnemyTypes.Jumper)
                {
                    sprite.sprite=CityActorArt.Solid;
                    if(actor is JumpingEnemy jumping) jumping.EnableCityJump();
                    actor.gameObject.AddComponent<CitySpacing>();
                    actor.gameObject.AddComponent<CityCombatFigure>().Bind(district,player.transform);
                }
            }
            return actor;
        }

        private void EnableCoverRouting(MonoBehaviour actor)
        {
            if (!run.CurrentRequest.IsFullCity && !run.CurrentRequest.UseCityLayoutVariants && !run.IsInSewer && run.CitySegmentIndex < 5) return;
            if (actor is EliteEnemy elite) elite.EnableCoverNavigation();
            if (actor is CityDistrictEnemy local) { local.EnableSearch(); return; }
            var perception = actor.GetComponent<EnemyPerception>();
            if (perception == null && actor is SandboxEnemy)
                perception = actor.gameObject.AddComponent<EnemyPerception>();
            perception?.EnableCoverNavigation();
        }

        private void BuildSewer()
        {
            sewerStage = SewerStage.Load();
            sewerWeapon = player.GetComponent<WeaponController>();
            sewerWeapon.Loadout=run.Evolution;
            if (run.Evolution!=null || run.CityWeapon != CityFirearm.Pistol || run.CityPistolUpgrade)
                sewerWeapon.EquipCityFirearm(run.CityWeapon, run.CityPistolUpgrade);
            sewerWeapon.SetBlade(run.CityMelee);
            sewerWeapon.Module=run.ArsenalModule;
            if(run.CityWeapon==CityFirearm.Bow) Projectile.ArrowLanded+=SewerArrow;
            sewerWeapon.EnableSewerTorch();
            player.RestoreForEncounter(run.PlayerTransfer.Value);
            sewerBackpack = Stage5PreviewView.Button("Из рюкзака · патроны · B", controls.SafeRoot,
                Vector2.down * 54, TakeSewerAmmo);
            var backpackRect = (RectTransform)sewerBackpack.transform;
            backpackRect.anchorMin = backpackRect.anchorMax = new Vector2(.5f, 1);
            backpackRect.sizeDelta = new Vector2(295, 48);
            sewerBackpack.gameObject.SetActive(run.CityAmmo.Count(run.CityWeapon) > 0);
            player.GetComponent<LocalInputSource>()?.SetBackpackShortcut(true);
            player.BackpackRequested += TakeSewerAmmo;
            Feedback = gameObject.AddComponent<CityFeedback>();
            Feedback.Bind(player);
            sewerRetry = Stage5PreviewView.Button("Повторить сохранение", controls.SafeRoot, Vector2.zero, run.RetryStage5Finish);
            sewerRetry.gameObject.SetActive(false);

            var art = new GameObject("Туннели канализации").AddComponent<CityStreetArt>();
            art.transform.SetParent(transform, false);
            art.Build(RoomContours, 3);
            var sprite = player.GetComponent<SpriteRenderer>().sprite;
            var light = new GameObject("Свет факела").AddComponent<SewerLighting>();
            light.transform.SetParent(transform, false);
            light.Initialize(player.transform, sprite);

            int segment = run.CitySegmentIndex;
            Stage5PreviewController.WorldLabel(transform, StreetMapLayout.Entry + Vector2.up * 2.3f, sewerStage.Section(segment));
            foreach (var room in run.FullCityRoute.MapAt(segment).Rooms)
            {
                if (room.RoomId == "entry") continue;
                if (segment==4 && room.RoomId=="elite")
                {
                    DressSewerWater(room,sprite,false);
                    continue;
                }
                if (room.RoomId == "combat_a" && (run.CurrentRequest.UseCityLayoutVariants || run.CurrentRequest.VisualPreview == CityVisualPreview.Sewer) && segment is 1 or 3)
                {
                    DressSewerWater(room, sprite, segment == 3);
                    continue;
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 offset = new Vector2(4.1f * side, (segment % 2 == 0 ? 2.8f : -2.8f) * side);
                    Vector2 size = segment % 2 == 0 ? new Vector2(1.05f, 3.1f) : new Vector2(2.7f, 1.05f);
                    Vector2 center = new Vector2(room.CenterX, room.CenterY) + offset;
                    if (!CityDistrictDressing.HasClearance(room, offset, size) || RoomContours.Overlaps(center, size)) continue;
                    var pipe = new GameObject("Труба и решётка") { layer = LayerMask.NameToLayer("World") };
                    pipe.transform.SetParent(transform, false);
                    pipe.transform.position = center;
                    var renderer = pipe.AddComponent<SpriteRenderer>();
                    renderer.sprite = sprite;
                    renderer.color = new Color(.26f,.35f,.33f);
                    renderer.sortingOrder = 0;
                    pipe.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1);
                    pipe.AddComponent<BoxCollider2D>().size = sprite.bounds.size;
                }
            }
        }

        private void DressSewerWater(EncounterRoom room, Sprite sprite, bool twin)
        {
            Vector2 origin = new Vector2(room.CenterX, room.CenterY);
            if (twin)
            {
                foreach (float x in new[] { -4.5f, 4.5f })
                {
                    Water(new Vector2(x, -6.5f), new Vector2(.8f, 3));
                    Water(new Vector2(x, .25f), new Vector2(.8f, 4.5f));
                    Water(new Vector2(x, 6.75f), new Vector2(.8f, 2.5f));
                    Bridge(new Vector2(x, -3.5f), new Vector2(1.25f, 3));
                    Bridge(new Vector2(x, 4), new Vector2(1.25f, 3));
                }
                return;
            }
            foreach (float x in new[] { -8.5f, -2.75f, 2.75f, 8.5f })
                Water(new Vector2(x, -1.5f), new Vector2(x is -8.5f or 8.5f ? 3f : 2.5f, .8f));
            foreach (float x in new[] { -5.5f, 0, 5.5f })
                Bridge(new Vector2(x, -1.5f), new Vector2(3, 1.2f));

            void Water(Vector2 offset, Vector2 size)
            {
                if (!CityDistrictDressing.HasClearance(room, offset, size)) return;
                var water = Tile("Грязная вода", offset, size, new Color(.26f,.39f,.20f));
                water.layer = LayerMask.NameToLayer("World");
                water.AddComponent<BoxCollider2D>().size = sprite.bounds.size;
            }

            void Bridge(Vector2 offset, Vector2 size)
            {
                Tile("Переход над водой",offset,size,new Color(.51f,.57f,.55f));
                for (int i=-2;i<=2;i++)
                    Tile("Шов мостка",offset+(twin?Vector2.right:Vector2.up)*i*.2f,
                        twin ? new Vector2(.04f,size.y) : new Vector2(size.x,.04f),new Color(.25f,.31f,.29f))
                        .GetComponent<SpriteRenderer>().sortingOrder=-5;
            }

            GameObject Tile(string label, Vector2 offset, Vector2 size, Color color)
            {
                var tile = new GameObject(label);
                tile.transform.SetParent(transform, false);
                tile.transform.position = origin + offset;
                tile.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1);
                var renderer = tile.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.color = color;
                renderer.sortingOrder = -6;
                return tile;
            }
        }
        private void OnRoomCleared(RoomController room)
        {
            if (run == null || room.RunId != run.RunId || !cleared.Add(room.RoomId)) return;
            preview?.CompleteRoom(room.RoomId);
            UpdateRoomLabel();
            if (ranchStage != null)
            {
                if (room.RoomId == RanchLayout.PenId) Drop(room, PickupKind.Ammo, RanchLayout.AmmoPosition, ranchStage.Ammo);
            }
            else if (run.IsInSewer)
            {
                int stage = run.CitySegmentIndex;
                if(run.Evolution!=null && run.IsLastCitySegment && room==Rooms[Rooms.Length-1])
                    run.CityRuntime.Session.SewerParts(run.RunId);
                Vector2 center = StreetMapLayout.Rooms[Array.IndexOf(Rooms, room) + 1].Center;
                if (room.RoomId == "combat_b" && sewerStage.Ammo(stage) > 0)
                    Drop(room, PickupKind.Ammo, center, sewerStage.Ammo(stage));
                if (room.RoomId == "combat_c" && sewerStage.Armor(stage) > 0)
                    Drop(room, PickupKind.Armor, center, sewerStage.Armor(stage));
            }
            else if (combatAssets != null && preview == null)
            {
                int index = Array.IndexOf(Rooms, room);
                var layout = StreetMapLayout.Rooms[index + 1];
                Vector2 center = layout.Center;
                if (index < 3) Drop(room, (PickupKind)index, center);
                else
                {
                    Drop(room, PickupKind.Ammo, center + Vector2.left * 2f);
                    Drop(room, PickupKind.Health, center);
                    Drop(room, PickupKind.Armor, center + Vector2.right * 2f);
                }
            }
            RoomCleared?.Invoke(room.RunId,room.RoomId);
            if (ClearedCount == Rooms.Length && preview?.HasPendingCheckpoint != true && TryOpenExit())
            {
                DressCityExit();
                UpdateRoomLabel();
            }
        }

        private bool TryOpenExit()
        {
            if (ranchStage == null) return Portal.TryOpen(player);
            if (!Portal.IsOpen)
            {
                Portal.OpenAt(RanchLayout.ExitPosition);
                Stage5PreviewController.WorldLabel(transform, RanchLayout.ExitPosition + Vector2.up, "В убежище · E");
            }
            return true;
        }

        private void DressCityExit()
        {
            if (exitDressed || run.IsInSewer || run.FullCityRoute == null || run.CitySegmentIndex < 10) return;
            exitDressed = true;
            Vector2 location = Portal.transform.position;
            if (run.IsFinalCitySegment)
            {
                var car = MapRooms[4].Center + new Vector2(5, -3);
                preview.Tile("Машина эвакуации", car, new Vector2(2.5f, 1.15f), new Color(.32f,.43f,.45f), 1);
                preview.Tile("Лобовое стекло", car + Vector2.right * .26f, new Vector2(.60f,.85f), new Color(.17f,.24f,.29f), 2);
                Stage5PreviewController.WorldLabel(preview.transform, car + Vector2.up, "Эвакуация");
                if (run.CanEnterSewer)
                {
                    preview.Tile("Люк канализации", SewerHatch, new Vector2(1.35f, 1.1f), new Color(.24f,.35f,.33f), 2);
                    preview.Outline("Контур люка", SewerHatch, new Vector2(1.35f, 1.1f));
                    Stage5PreviewController.WorldLabel(preview.transform, SewerHatch + Vector2.up, "Канализация · E");
                    sewerEntry = new SewerEntryScreen(controls.SafeRoot, CityArmory.Name(run.CityWeapon, run.CityPistolUpgrade),
                        ConfirmSewer, CloseSewerEntry);
                }
                return;
            }
            bool lift = run.CitySegmentIndex == 13;
            if (lift)
            {
                preview.Tile("Двери лифта", location, new Vector2(1.75f, 1.2f), new Color(.40f, .49f, .54f), 2);
                preview.Tile("Створки лифта", location, new Vector2(.065f, 1.2f), new Color(.12f, .17f, .20f), 3);
                preview.Tile("Индикатор лифта", location + new Vector2(.74f, .69f), new Vector2(.17f, .13f), new Color(.46f, .94f, .66f), 3);
            }
            else
            {
                for (int step = 0; step < 4; step++)
                    preview.Tile("Ступень", location + Vector2.up * (.2f * step - .3f), new Vector2(1.6f, .11f),
                        new Color(.66f, .70f, .62f), 2);
            }
            string label = lift ? "Лифт · на крышу" : "Лестница · на этаж выше";
            Stage5PreviewController.WorldLabel(preview.transform, location + Vector2.up, label);
        }
        private void Drop(RoomController room, PickupKind kind, Vector2 position, int quantity = 0)
        {
            var pickup = combatAssets.CreatePickup(kind, position, transform);
            if (quantity > 0) pickup.Configure(kind, quantity);
            pickup.Initialize(room.RunId, room.RoomId);
            pickups.Add(pickup);
        }
        private void SewerArrow(int owner,Vector2 point)
        {
            if(player==null || player.GetComponent<ActorIdentity>().ActorId!=owner) return;
            var arrow=combatAssets.CreatePickup(PickupKind.Ammo,point,transform);
            arrow.Configure(PickupKind.Ammo,1);
            arrow.Initialize(run.RunId,CurrentRoomId??"entry");
            arrow.transform.GetChild(arrow.transform.childCount-1).GetComponent<SpriteRenderer>().sprite=CityIcons.Get("Arrow");
            pickups.Add(arrow);
        }

        private bool TryPickup()
        {
            var position = (Vector2)player.transform.position;
            RoomPickup nearest = null;
            float distance = 1.5f;
            var snapshot = player.ReadSnapshot();
            foreach (var pickup in pickups)
            {
                if (pickup == null || pickup.IsConsumed) continue;
                if (pickup.Kind == PickupKind.Ammo && (snapshot.ReserveAmmo >= WeaponRuntimeState.PickupReserveLimit || run.IsInSewer && snapshot.IsMelee) ||
                    pickup.Kind == PickupKind.Health && snapshot.Health >= snapshot.MaxHealth ||
                    pickup.Kind == PickupKind.Armor && snapshot.Armor >= snapshot.MaxArmor) continue;
                Vector2 offset = (Vector2)pickup.transform.position - position;
                float range = offset.magnitude;
                if (range > distance || Physics2D.Raycast(position, offset.normalized, range, LayerMask.GetMask("World"))) continue;
                nearest = pickup;
                distance = range;
            }
            if (nearest == null || nearest.TryCollect(player) <= 0) return false;
            if (ranchStage != null) UpdateRoomLabel();
            return true;
        }
        private void UpdateRoomLabel()
        {
            if (run.CurrentRequest.PracticeBossDistrict is int district)
            {
                hud.SetEncounter(Portal.IsOpen ? "Победа · К выходу · E" : $"Проверка · {district+1}-5");
                return;
            }
            if (ranchStage != null)
            {
                string ranchText = $"{RanchLayout.RoomLabel(CurrentRoomId)} · Встречи {ClearedCount}/{Rooms.Length}";
                var snapshot = ranchProgress?.Snapshot;
                if (snapshot != null)
                    ranchText += $"\nПодтверждено {snapshot.Profile.ConfirmedCrystals} · Ожидает {snapshot.Run?.PendingCrystals ?? 0} · Монеты {snapshot.Run?.Coins ?? 0}";
                if (Portal != null && Portal.IsOpen) ranchText += "\nВернуться в убежище · E рядом с выходом";
                else if (pickups.Exists(pickup => pickup != null && !pickup.IsConsumed))
                    ranchText += "\nПатроны на дороге к амбару · E";
                if (!string.IsNullOrEmpty(ranchProgress?.Notice)) ranchText += "\n" + ranchProgress.Notice;
                if (run.Stage5FinishBlocked) ranchText += "\n" + run.Error;
                UpdateRanchRetry();
                hud.SetEncounter(ranchText);
                return;
            }
            if (run.CurrentRequest.IsStage5City)
            {
                var label = run.IsInSewer ? (CurrentRoomId == "elite" && run.IsLastCitySegment ? "Иловый затворник" : sewerStage.Section(run.CitySegmentIndex)) :
                    CityDistrictDressing.RoomName(CityRegionRoute.DistrictAt(run.CitySegmentIndex), CurrentRoomId) ?? (CurrentRoomId switch
                {
                    "combat_a" => "Первый перекрёсток",
                    "combat_b" => "Переулок",
                    "combat_c" => "Двор",
                    "elite" => "Финальный бой",
                    _ => "Вход на улицу"
                });
                string cityText = $"{label}\nВстречи {ClearedCount}/4";
                foreach (var room in Rooms)
                {
                    if (room.RoomId != CurrentRoomId) continue;
                    cityText += room.State.Phase switch
                    {
                        RoomPhase.Cleared => " · Проходы открыты",
                        RoomPhase.Fighting or RoomPhase.Waiting => $" · Врагов {room.State.AliveCount + room.State.PendingCount}",
                        _ => ""
                    };
                    break;
                }
                if (ClearedCount == 4)
                {
                    string travel = run.IsInSewer ? (run.IsLastCitySegment ? "Убежище и награда" : "Следующий затвор · " + SewerStage.IdAt(run.CitySegmentIndex + 1)) :
                        !run.CurrentRequest.IsFullCity ? "Вернуться в убежище" : run.IsFinalCitySegment
                        ? (run.CanEnterSewer ? "Эвакуация или люк канализации" : "Эвакуация с крыши") : run.IsLastCitySegment ? "Завершить проверку" :
                        (run.CitySegmentIndex == 13 ? "Лифт" : run.CitySegmentIndex >= 10 ? "Лестница" : "Дальше") +
                            " · " + CityRegionRoute.IdAt(run.CitySegmentIndex + 1);
                    cityText += Portal != null && Portal.IsOpen ? $"\n{travel} · E рядом" : "\nНажмите E для размещения портала";
                    if (!string.IsNullOrEmpty(run.Error)) cityText += "\n" + run.Error;
                }
                hud.SetEncounter(cityText);
                return;
            }
            string text="1-1 · "+CurrentRoomId+" · пройдено "+ClearedCount+"/4";
            if (CurrentRoomId == "elite" && combatAssets == null) text += "\nПроверочный бой";
            else if (combatAssets != null && preview == null && cleared.Contains(CurrentRoomId)) text += "\nE рядом с предметом: подобрать";
            if (Rooms!=null) foreach (var room in Rooms)
                if (room.RoomId==CurrentRoomId)
                    text+="\n"+(room.State.Phase==RoomPhase.Cleared ? "Проходы открыты" : "Живых: "+room.State.AliveCount+" · ожидается: "+room.State.PendingCount);
            if(ClearedCount==4)text+="\n"+(Portal!=null && Portal.IsOpen?"Портал открыт · подойдите и нажмите E":"Нажмите E для размещения портала");
            hud.SetEncounter(text);
        }
        private bool BossEntry()
        {
            if(banner==null || bossAnnounced)return banner==null || !banner.Showing;
            if(banner.Showing||run==null||run.Phase!=RunPhase.InArena||IsPaused)return false;
            bossAnnounced=true;controls.ClearHeld();player.SetControlsEnabled(false);
            banner.Begin(cityBoss.District,false,ResumeAfterBanner);return false;
        }
        private void ResumeAfterBanner()
        {
            controls?.ClearHeld();
            if(run!=null && run.Phase==RunPhase.InArena && !player.IsDead && !IsPaused && !run.Stage5FinishBlocked)
                player.SetControlsEnabled(true);
        }
        public void TryExit()
        {
            if(banner?.Showing==true || run==null || run.Phase!=RunPhase.InArena || IsPaused || player.IsDead || sewerEntry?.IsOpen == true || run.Stage5FinishBlocked)return;
            if (ranchProgress?.HasPendingSave == true) { RetryRanchSave(); return; }
            if (preview?.RetryCheckpoint() == true) return;
            if (sewerEntry != null && Vector2.Distance(player.transform.position, SewerHatch) <= 1.5f)
            {
                controls.ClearHeld();
                Time.timeScale = 0;
                sewerEntry.Show(true);
                return;
            }
            if ((preview != null && preview.TryUseInteract()) || TryPickup() || ranchProgress?.TryCollectAmmo() == true ||
                ClearedCount != Rooms.Length) return;
            if(!TryOpenExit()){UpdateRoomLabel();return;}
            DressCityExit();
            UpdateRoomLabel();
            if(Vector2.Distance(player.transform.position,Portal.transform.position)>1.5f)return;
            if (run.CurrentRequest.IsFullCity && !run.IsLastCitySegment)
            {
                if(banner!=null && !run.IsInSewer && run.CitySegmentIndex==13){
                    controls.ClearHeld();player.SetControlsEnabled(false);
                    banner.Begin(2,true,()=>{if(run!=null && run.Phase==RunPhase.InArena && run.CitySegmentIndex==13){
                        run.AdvanceCity(player.ReadSnapshot,preview?.CarriedMedkits??0);ResumeAfterBanner();}});
                }else run.AdvanceCity(player.ReadSnapshot,preview?.CarriedMedkits??0);
            }
            else run.FinishRun(RunOutcome.Victory);
        }
        private void ConfirmSewer()
        {
            if (sewerEntry?.IsOpen != true) return;
            sewerEntry.Show(false);
            run.EnterSewer(player.ReadSnapshot);
        }

        private void TakeSewerAmmo()
        {
            if (run == null || run.Phase != RunPhase.InArena || IsPaused || run.Stage5FinishBlocked) return;
            int added = run.CityAmmo.Take(run.CityWeapon, player.TryAddReserve);
            if (added > 0) Feedback?.Play(CityCue.Pickup);
        }

        private void CloseSewerEntry()
        {
            if (sewerEntry?.IsOpen != true) return;
            sewerEntry.Show(false);
            Time.timeScale = 1;
        }

        private void RetryRanchSave()
        {
            if (run == null || run.Phase != RunPhase.InArena || IsPaused) return;
            if (run.Stage5FinishBlocked) run.RetryStage5Finish();
            else ranchProgress?.RetryCheckpoint();
        }

        private void UpdateRanchRetry()
        {
            if (ranchRetry != null)
                ranchRetry.gameObject.SetActive(run.Phase == RunPhase.InArena && !IsPaused &&
                    (run.Stage5FinishBlocked || ranchProgress?.HasPendingSave == true));
        }
        private void CancelRooms()
        { if (Rooms!=null) foreach (var room in Rooms) if (room!=null) room.Cancel(); }
        private void OnPlayerDied() { CancelRooms(); run?.FinishRun(RunOutcome.Defeat); }
        public void TogglePause() { if (IsPaused) Resume(); else Pause(); }
        public void Pause()
        {
            if(banner?.Showing==true)return;
            if (run == null || run.Phase != RunPhase.InArena || player.IsDead || sewerEntry?.IsOpen == true || run.Stage5FinishBlocked) return;
            IsPaused = true; controls.SetPaused(true); Time.timeScale = 0;
            UpdateRanchRetry();
        }
        public void Resume()
        {
            if (!IsPaused || run == null || run.Phase != RunPhase.InArena || player.IsDead) return;
            controls.SetPaused(false); IsPaused = false; Time.timeScale = 1;
            UpdateRanchRetry();
        }
        public void Leave()
        {
            if (run == null || run.Phase != RunPhase.InArena) return;
            controls.ClearHeld(); player.SetControlsEnabled(false); IsPaused = false; Time.timeScale = 1;
            CancelRooms();
            run.FinishRun(RunOutcome.Abandoned);
        }
        private void OnApplicationFocus(bool focused) { if (!focused) Pause(); }
        private void OnApplicationPause(bool paused) { if (paused) Pause(); }
        private void OnPhaseChanged()
        {
            if (sewerRetry != null) sewerRetry.gameObject.SetActive(run.Stage5FinishBlocked);
            UpdateRanchRetry();
            if (run.Stage5FinishBlocked && run.Phase == RunPhase.InArena)
            {
                if (ranchProgress != null) UpdateRoomLabel();
                player.SetControlsEnabled(false);
                controls.ClearHeld();
                Time.timeScale = 0;
                return;
            }
            bool active = run != null && run.Phase == RunPhase.InArena && !player.IsDead;
            player.SetControlsEnabled(active && banner?.Showing!=true);
            if (active)
            {
                if (!string.IsNullOrEmpty(run.Error)) UpdateRoomLabel();
                return;
            }
            if (run.Phase == RunPhase.ReturningHome && run.LastOutcome.HasValue ||
                run.Phase == RunPhase.LoadingArena && run.CurrentRequest.IsFullCity && run.CitySegmentIndex != boundCitySegment)
                preview?.Finish();
            if (run.Phase != RunPhase.LoadingArena) CancelRooms();
            controls?.ClearHeld(); IsPaused = false; Time.timeScale = 1;
            foreach (var enemy in enemies) if (enemy != null) enemy.gameObject.SetActive(false);
            player.GetComponent<ProjectilePool>()?.ClearActive();
        }
        private void DetachCombat()
        {
            banner?.End(false);
            if (practiceBossHealth != null) practiceBossHealth.DamageApplied -= UpdatePracticeBossHealth;
            controls?.ClearHeld(); IsPaused = false; Time.timeScale = 1;
            ranchProgress?.Dispose();
            ranchProgress = null;
            if (run != null) run.Changed -= OnPhaseChanged;
            if (Rooms!=null) foreach (var room in Rooms) if (room!=null) { room.Cleared-=OnRoomCleared; room.Cancel(); }
            if (player != null)
            {
                player.Died -= OnPlayerDied;
                player.PauseRequested -= TogglePause;
                player.InteractRequested -= TryExit;
                player.BackpackRequested -= TakeSewerAmmo;
                if (sewerBackpack != null) player.GetComponent<LocalInputSource>()?.SetBackpackShortcut(false);
                player.SetControlsEnabled(false);
                player.GetComponent<ProjectilePool>()?.ClearActive();
            }
            if (enemies != null) foreach (var enemy in enemies) if (enemy != null) enemy.gameObject.SetActive(false);
            if (hud != null) hud.Unbind();
            run = null;
        }
        protected override void OnDisable() { DetachCombat(); base.OnDisable(); }
        protected override void OnDestroy() { Projectile.ArrowLanded-=SewerArrow; DetachCombat(); base.OnDestroy(); }
    }
}
