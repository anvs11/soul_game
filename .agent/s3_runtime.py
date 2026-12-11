from pathlib import Path
root=Path(__file__).resolve().parent.parent
base=root/'Game/Assets/_Game'
def new(name,text):
 p=base/name;p.parent.mkdir(parents=True,exist_ok=True);assert not p.exists(),p;p.write_text(text,encoding='utf-8')
def edit(name,old,text):
 p=base/name;s=p.read_text(encoding='utf-8-sig');assert old in s,(name,old);p.write_text(s.replace(old,text,1),encoding='utf-8')
p=root/'Game/Docs/Plans/S3_RUNTIME_PLAN.md';assert not p.exists();p.write_text((root/'.agent/S3_RUNTIME_DRAFT.md').read_text(encoding='utf-8'),encoding='utf-8')
new('Scripts/Street/StreetRoute.cs','''using System;
using System.Collections.Generic;
namespace Game.Street
{
    public sealed class StreetRoute
    {
        public IReadOnlyList<string> ModuleIds { get; }
        public StreetRoute(IReadOnlyList<string> ids)
        {
            if (ids == null || ids.Count != 5) throw new ArgumentException("Street route requires five modules.");
            var copy = new string[5];
            for (int i = 0; i < copy.Length; i++)
            {
                bool valid = i == 4 ? ids[i] == "street_boss" :
                    ids[i] == "street_a" || ids[i] == "street_b" || ids[i] == "street_c";
                if (!valid) throw new ArgumentException("Unknown or misplaced street module.");
                copy[i] = ids[i];
            }
            ModuleIds = Array.AsReadOnly(copy);
        }
        public static StreetRoute Fixed() => new StreetRoute(new[]
            { "street_a", "street_b", "street_c", "street_a", "street_boss" });
    }
}
''')
new('Scripts/Street/StreetModule.cs','''using UnityEngine;
namespace Game.Street
{
    public sealed class StreetModule : MonoBehaviour
    {
        public Transform Entry;
        public Transform Exit;
        public MonoBehaviour[] Enemies;
    }
}
''')
new('Scripts/Street/StreetModuleDefinition.cs','''using UnityEngine;
namespace Game.Street
{
    public enum StreetModuleKind { Entry, Combat, Rest, Boss }
    public sealed class StreetModuleDefinition : ScriptableObject
    {
        public string Id;
        public StreetModuleKind Kind;
        public GameObject Prefab;
        public Vector2 GridOrigin = new Vector2(-18, -10);
        public int Width = 36;
        public int Height = 20;
        public float CellSize = 1;
        public float ActorClearance = .45f;
        public bool[] Walkable;
        public Vector2Int Entry;
        public Vector2Int Exit;
        public Vector2Int[] SpawnCells;
        public Vector2 CellCenter(Vector2Int cell) => GridOrigin +
            new Vector2((cell.x + .5f) * CellSize, (cell.y + .5f) * CellSize);
    }
}
''')
new('Scripts/Street/StreetSceneLoader.cs','''using System;
using Game.Actors;
using Game.Combat;
using Game.Core;
using Game.Sandbox;
using Game.UI;
using UnityEngine;
namespace Game.Street
{
    [DefaultExecutionOrder(-100)]
    public sealed class StreetSceneLoader : MonoBehaviour
    {
        [SerializeField] private StreetModuleDefinition[] catalog;
        public string CurrentModuleId { get; private set; }
        public void Configure(StreetModuleDefinition[] modules) => catalog = modules;
        private void Awake()
        {
            var boot = FindFirstObjectByType<GameBootstrap>();
            if (boot == null || !boot.Coordinator.CurrentRequest.IsStreetRun)
                throw new InvalidOperationException("Open StreetRun through Bootstrap and Home.");
            var run = boot.Coordinator;
            CurrentModuleId = run.StreetRoute.ModuleIds[run.SegmentIndex - 1];
            StreetModuleDefinition definition = null;
            foreach (var candidate in catalog)
                if (candidate != null && candidate.Id == CurrentModuleId) definition = candidate;
            if (definition == null) throw new InvalidOperationException("Missing street module " + CurrentModuleId);
            var module = Instantiate(definition.Prefab).GetComponent<StreetModule>();
            var hero = FindFirstObjectByType<PlayerCombatFacade>();
            hero.GetComponent<Rigidbody2D>().position = module.Entry.position;
            hero.transform.position = module.Entry.position;
            GetComponent<ArenaController>().ConfigureMixed(hero, module.Enemies,
                FindFirstObjectByType<TargetRegistry>(), FindFirstObjectByType<HudPresenter>(), module.Exit);
        }
    }
}
''')
edit('Scripts/Core/RunTypes.cs','        public const string Folder', '        public const string Stage3StreetSandbox = "Stage3StreetSandbox";\n        public const string Folder')
edit('Scripts/Core/RunTypes.cs','        public bool IsStage2Route', '        public bool IsStreetRun => ArenaId == ScenePaths.Stage3StreetSandbox;\n        public bool IsStage2Route')
edit('Scripts/Core/RunTypes.cs','        public static RunRequest Stage2(int', '        public static RunRequest StreetRun(int seed = 0) => new RunRequest(ScenePaths.Stage3StreetSandbox, seed);\n\n        public static RunRequest Stage2(int')
edit('Scripts/Core/RunCoordinator.cs','using Game.Contracts;', 'using Game.Contracts;\nusing Game.Street;')
edit('Scripts/Core/RunCoordinator.cs','        public string ActiveArena', '        public StreetRoute StreetRoute { get; private set; }\n        public int SegmentIndex { get; private set; }\n        private StreetRoute requestedStreetRoute;\n        public string ActiveArena')
edit('Scripts/Core/RunCoordinator.cs','        public void StartRun(RunRequest request)', '''        public void StartStreetRun(int seed, StreetRoute route)
        {
            if (disposed || Phase != RunPhase.Home) return;
            requestedStreetRoute = route ?? throw new ArgumentNullException(nameof(route));
            try { StartRun(RunRequest.StreetRun(seed)); }
            finally { requestedStreetRoute = null; }
        }
        public void StartRun(RunRequest request)''')
edit('Scripts/Core/RunCoordinator.cs','request.ArenaId != ScenePaths.Stage2CombatSandbox)', 'request.ArenaId != ScenePaths.Stage2CombatSandbox && !request.IsStreetRun)')
edit('Scripts/Core/RunCoordinator.cs','            CurrentRequest = request;', '            StreetRoute = request.IsStreetRun ? requestedStreetRoute ?? Game.Street.StreetRoute.Fixed() : null;\n            SegmentIndex = request.IsStreetRun ? 1 : 0;\n            CurrentRequest = request;')
edit('Scripts/Core/RunCoordinator.cs','public void CompleteArena(string arena, Func<CombatSnapshot> readState)', 'public void CompleteArena(string arena, Func<CombatSnapshot> readState, int segmentIndex = 0)')
edit('Scripts/Core/RunCoordinator.cs','''            if (disposed || Phase != RunPhase.InArena || !CurrentRequest.IsStage2Route ||
                arena != ScenePaths.Stage2CombatSandbox || ActiveArena != arena || readState == null) return;''','''            if (disposed || Phase != RunPhase.InArena || ActiveArena != arena || readState == null) return;
            bool streetAdvance = CurrentRequest.IsStreetRun && arena == ScenePaths.Stage3StreetSandbox &&
                segmentIndex == SegmentIndex && SegmentIndex < 5;
            bool stage2Advance = CurrentRequest.IsStage2Route && arena == ScenePaths.Stage2CombatSandbox;
            if (!streetAdvance && !stage2Advance) return;''')
edit('Scripts/Core/RunCoordinator.cs','                ActiveArena = ScenePaths.Stage2BossSandbox;', '''                if (CurrentRequest.IsStreetRun)
                {
                    SegmentIndex++;
                    ActiveArena = ScenePaths.Stage3StreetSandbox;
                }
                else ActiveArena = ScenePaths.Stage2BossSandbox;''')
edit('Scripts/Sandbox/ArenaController.cs','if (IsBossEncounter && value.PlayerTransfer.HasValue)', 'if ((IsBossEncounter || value.CurrentRequest.IsStreetRun) && value.PlayerTransfer.HasValue)')
edit('Scripts/Sandbox/ArenaController.cs','            OnPhaseChanged();\n        }', '''            if (run.CurrentRequest.IsStreetRun)
                hud.SetHint("Улица 1." + run.SegmentIndex + "/5 · " + run.StreetRoute.ModuleIds[run.SegmentIndex - 1] + " · WASD / Space / Q / E");
            OnPhaseChanged();
        }''')
edit('Scripts/Sandbox/ArenaController.cs','            if (run.CurrentRequest.IsStage2Route) run.CompleteArena', '            if (run.CurrentRequest.IsStreetRun) run.CompleteArena(gameObject.scene.name, player.ReadSnapshot, run.SegmentIndex);\n            else if (run.CurrentRequest.IsStage2Route) run.CompleteArena')
# Third menu action uses the same screen lifecycle and event system.
edit('Scripts/UI/FlowScreen.cs','        protected virtual string SecondaryLabel', '''        public Button StreetButton { get; private set; }
        protected virtual bool ShowStreet => false;
        protected virtual void ActStreet(RunCoordinator value) { }
        protected virtual string SecondaryLabel''')
edit('Scripts/UI/FlowScreen.cs','            PrimaryButton.interactable = failed', '''            if (StreetButton != null)
            {
                StreetButton.gameObject.SetActive(!failed && ShowStreet);
                StreetButton.interactable = coordinator.Phase == RunPhase.Home;
            }
            PrimaryButton.interactable = failed''')
edit('Scripts/UI/FlowScreen.cs','new Vector2(0, -190)', 'new Vector2(0, -160)')
edit('Scripts/UI/FlowScreen.cs','new Vector2(0, -275)', 'new Vector2(0, -240)')
edit('Scripts/UI/FlowScreen.cs','        private static RectTransform Rect', '''        private void CreateStreetButton(Transform panel, Font font)
        {
            var rect = Rect("StreetButton", panel);
            rect.anchoredPosition = new Vector2(0, -320);
            rect.sizeDelta = new Vector2(600, 65);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(.35f, .3f, .15f);
            StreetButton = rect.gameObject.AddComponent<Button>();
            StreetButton.targetGraphic = image;
            StreetButton.navigation = new Navigation { mode = Navigation.Mode.None };
            Label("Label", rect, font, "StreetRun · пять сегментов", 24, Vector2.zero, rect.sizeDelta);
            StreetButton.onClick.AddListener(() =>
            {
                if (coordinator != null && coordinator.Phase == RunPhase.Home && ShowStreet) ActStreet(coordinator);
            });
        }
        private static RectTransform Rect''')
edit('Scripts/UI/FlowScreen.cs','''        }

        private void CreateStreetButton''','''            if (ShowStreet) CreateStreetButton(panel, font);
        }

        private void CreateStreetButton''')
edit('Scripts/UI/HomeScreen.cs','        protected override string SecondaryLabel', '''        protected override bool ShowStreet => !IsShowingResult && Application.CanStreamedLevelBeLoaded(ScenePaths.Stage3StreetSandbox);
        protected override void ActStreet(RunCoordinator value) => value.StartRun(RunRequest.StreetRun());
        protected override string SecondaryLabel''')
# Always create the Street button in Home, including on result screen, then hide through Refresh.
edit('Scripts/UI/FlowScreen.cs','if (ShowStreet) CreateStreetButton(panel, font);', 'if (this is HomeScreen && Application.CanStreamedLevelBeLoaded(ScenePaths.Stage3StreetSandbox)) CreateStreetButton(panel, font);')
print('Street runtime code written')
