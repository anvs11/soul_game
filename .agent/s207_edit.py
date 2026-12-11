from pathlib import Path
root=Path(__file__).resolve().parent.parent
base=root/'Game/Assets/_Game'
def edit(path, old, new):
 p=base/path;s=p.read_text(encoding='utf-8-sig');assert old in s,(path,old[:100]);p.write_text(s.replace(old,new,1),encoding='utf-8')
def create(path,text):
 p=base/path;assert not p.exists(),p;p.write_text(text,encoding='utf-8')
edit('Scripts/Sandbox/HazardBossPreview.cs','F6 тестовый урон 150 боссу','F6 треть HP боссу')
edit('Scripts/Sandbox/HazardBossPreview.cs','receiver.ApplyDamage(new DamagePacket(-1, 150));','receiver.ApplyDamage(new DamagePacket(-1, boss != null ? BossDiagnosticDamage(receiver.MaxHealth) : 150));')
edit('Scripts/Sandbox/HazardBossPreview.cs','        private void Pause()', '        public static float BossDiagnosticDamage(float maxHealth) => maxHealth / 3f;\n        private void Pause()')
edit('Scripts/Core/RunTypes.cs','        public const string Folder', '        public const string Stage2BossSandbox = "Stage2BossSandbox";\n        public const string Folder')
edit('Scripts/Core/RunTypes.cs','        public bool IsStage2Diagnostic => ArenaId == ScenePaths.Stage2CombatSandbox;','        public bool IsStage2Route { get; }\n        public bool IsStage2Diagnostic => ArenaId == ScenePaths.Stage2CombatSandbox && !IsStage2Route;')
edit('Scripts/Core/RunTypes.cs','public RunRequest(string arenaId, int seed)','public RunRequest(string arenaId, int seed, bool isStage2Route = false)')
edit('Scripts/Core/RunTypes.cs','            Seed = seed;','            Seed = seed;\n            IsStage2Route = isStage2Route;')
edit('Scripts/Core/RunTypes.cs','        public static RunRequest Stage2Diagnostic', '        public static RunRequest Stage2(int seed = 0) => new RunRequest(ScenePaths.Stage2CombatSandbox, seed, true);\n\n        public static RunRequest Stage2Diagnostic')
edit('Scripts/Core/RunCoordinator.cs','using System;','using System;\nusing Game.Contracts;')
edit('Scripts/Core/RunCoordinator.cs','        private bool disposed;','        private bool disposed;\n        private CombatSnapshot? pendingAdvance;\n        public string ActiveArena { get; private set; }\n        public CombatSnapshot? PlayerTransfer { get; private set; }')
edit('Scripts/Core/RunCoordinator.cs','            CurrentRequest = request;','            if (request.IsStage2Route && request.ArenaId != ScenePaths.Stage2CombatSandbox)\n                throw new ArgumentException("Stage 2 route must start in its ordinary arena.", nameof(request));\n            CurrentRequest = request;\n            ActiveArena = request.ArenaId;\n            PlayerTransfer = null;\n            pendingAdvance = null;')
edit('Scripts/Core/RunCoordinator.cs','        // The Unity owner calls', '''        public void CompleteArena(string arena, CombatSnapshot state)
        {
            if (disposed || Phase != RunPhase.InArena || !CurrentRequest.IsStage2Route ||
                arena != ScenePaths.Stage2CombatSandbox || ActiveArena != arena || state.IsDead || state.Health <= 0) return;
            if (!pendingAdvance.HasValue) pendingAdvance = state;
        }

        // The Unity owner calls''')
edit('Scripts/Core/RunCoordinator.cs','''            if (disposed || Phase != RunPhase.InArena || !pendingOutcome.HasValue) return;
            LastOutcome = pendingOutcome;
            pendingOutcome = null;
            Load(ScenePaths.Home, RunPhase.ReturningHome, RunPhase.Home);''','''            if (disposed || Phase != RunPhase.InArena) return;
            if (pendingOutcome.HasValue)
            {
                LastOutcome = pendingOutcome;
                pendingOutcome = null;
                pendingAdvance = null;
                PlayerTransfer = null;
                Load(ScenePaths.Home, RunPhase.ReturningHome, RunPhase.Home);
            }
            else if (pendingAdvance.HasValue)
            {
                PlayerTransfer = pendingAdvance;
                pendingAdvance = null;
                ActiveArena = ScenePaths.Stage2BossSandbox;
                Load(ActiveArena, RunPhase.LoadingArena, RunPhase.InArena);
            }''')
edit('Scripts/Core/RunCoordinator.cs','            pendingOutcome = null;\n            Load(ScenePaths.Home', '            pendingOutcome = null;\n            pendingAdvance = null;\n            PlayerTransfer = null;\n            Load(ScenePaths.Home')
edit('Scripts/Core/RunCoordinator.cs','            disposed = true;', '            disposed = true;\n            pendingAdvance = null;\n            PlayerTransfer = null;')
edit('Scripts/Actors/HealthState.cs','        public DamageResult ApplyDamage', '''        public void RestoreForEncounter(float health, float armor)
        {
            if (float.IsNaN(health) || float.IsInfinity(health) || health <= 0 || health > MaxHealth ||
                float.IsNaN(armor) || float.IsInfinity(armor) || armor < 0 || armor > MaxArmor)
                throw new ArgumentOutOfRangeException(nameof(health));
            CurrentHealth = health; CurrentArmor = armor;
        }
        public DamageResult ApplyDamage''')
edit('Scripts/Actors/DamageReceiver.cs','        public DamageResult ApplyDamage', '''        public void RestoreForEncounter(float health, float armor)
        {
            if (state != null) throw new InvalidOperationException("Restore only a fresh encounter receiver.");
            var restored = new HealthState(initialHealth, initialArmor);
            restored.RestoreForEncounter(health, armor);
            state = restored;
            protectedUntil = 0;
        }
        public DamageResult ApplyDamage''')
# Player OnEnable already reads HealthState; allow fresh living full state, never revive.
edit('Scripts/Actors/DamageReceiver.cs','if (state != null) throw new InvalidOperationException("Restore only a fresh encounter receiver.");','if (State.IsDead || State.CurrentHealth != State.MaxHealth || State.CurrentArmor != State.MaxArmor)\n                throw new InvalidOperationException("Restore only a fresh encounter receiver.");')
edit('Scripts/Combat/WeaponRuntimeState.cs','        public void SetSelected', '''        public void RestoreForEncounter(int magazine, int reserve, float stamina, bool melee)
        {
            if (magazine < 0 || magazine > MagazineCapacity || reserve < 0 ||
                float.IsNaN(stamina) || float.IsInfinity(stamina) || stamina < 0 || stamina > MaxStamina)
                throw new ArgumentOutOfRangeException(nameof(magazine));
            Magazine = magazine; ReserveAmmo = reserve; Stamina = stamina; Selected = !melee;
            cooldown = reloadRemaining = meleeCooldown = knifeRecoveryDelay = 0;
        }
        public void SetSelected''')
edit('Scripts/Actors/PlayerCombatFacade.cs','        public void SetControlsEnabled', '''        public void RestoreForEncounter(CombatSnapshot snapshot)
        {
            EnsureReferences();
            if (deathSent || snapshot.IsDead) throw new InvalidOperationException("Cannot transfer a dead hero.");
            receiver.RestoreForEncounter(snapshot.Health, snapshot.Armor);
            weapon.State.RestoreForEncounter(snapshot.Magazine, snapshot.ReserveAmmo, snapshot.Stamina, snapshot.IsMelee);
            PublishState();
        }
        public void SetControlsEnabled''')
edit('Scripts/Combat/ProjectilePool.cs','        private void OnDisable()\n        {','        private void OnDisable() => ClearActive();\n        public void ClearActive()\n        {')
edit('Scripts/UI/HomeScreen.cs','        private bool diagnostic;', '        private bool diagnostic, stage2;')
edit('Scripts/UI/HomeScreen.cs','diagnostic=value.CurrentRequest.IsStage2Diagnostic;', 'diagnostic=value.CurrentRequest.IsStage2Diagnostic; stage2=value.CurrentRequest.IsStage2Route;')
edit('Scripts/UI/HomeScreen.cs',': "Убежище";', ': "Убежище";')
edit('Scripts/UI/HomeScreen.cs','? "Победа"', '? (stage2 ? "Stage 2: победа" : "Победа")')
edit('Scripts/UI/HomeScreen.cs','            ? "Stage 2: проверка обнаружения" : null;', '            && Application.CanStreamedLevelBeLoaded(ScenePaths.Stage2BossSandbox)\n            ? "Stage 2: арена и полицейский" : null;')
edit('Scripts/UI/HomeScreen.cs','value.StartRun(RunRequest.Stage2Diagnostic());','value.StartRun(RunRequest.Stage2());')
# Old diagnostic integration tests keep exactly their old profile and semantics.
edit('Tests/PlayMode/Stage2ArenaTests.cs','home.SecondaryButton.onClick.Invoke();home.SecondaryButton.onClick.Invoke();','boot.Coordinator.StartRun(RunRequest.Stage2Diagnostic());boot.Coordinator.StartRun(RunRequest.Stage2Diagnostic());')
edit('Tests/PlayMode/Stage2ArenaTests.cs','home.PrimaryButton.onClick.Invoke();home.SecondaryButton.onClick.Invoke();','home.PrimaryButton.onClick.Invoke();boot.Coordinator.StartRun(RunRequest.Stage2Diagnostic());')
edit('Tests/PlayMode/Stage2ArenaTests.cs','home.PrimaryButton.onClick.Invoke();home.SecondaryButton.onClick.Invoke();','home.PrimaryButton.onClick.Invoke();boot.Coordinator.StartRun(RunRequest.Stage2Diagnostic());')
edit('Scripts/Sandbox/ArenaController.cs','        private RunCoordinator run;', '        private RunCoordinator run;\n        private PoliceBoss boss;\n        private bool IsBossEncounter => boss != null;')
edit('Scripts/Sandbox/ArenaController.cs','            if (player == null || sources == null || sources.Length != 3 || registry == null || hud == null || exit == null)', '            boss = sources != null && sources.Length == 1 ? sources[0] as PoliceBoss : null;\n            if (player == null || sources == null || (sources.Length != 3 && boss == null) || registry == null || hud == null || exit == null)')
edit('Scripts/Sandbox/ArenaController.cs','Arena requires player, three enemies, registry, HUD and exit.', 'Arena requires player, three enemies or one boss, registry, HUD and exit.')
edit('Scripts/Sandbox/ArenaController.cs','            run = value;', '            run = value;\n            player.SetControlsEnabled(false);\n            if (IsBossEncounter && value.PlayerTransfer.HasValue) player.RestoreForEncounter(value.PlayerTransfer.Value);')
edit('Scripts/Sandbox/ArenaController.cs','                    case SandboxEnemy melee:', '                    case PoliceBoss police: police.Initialize(registry, player.transform); break;\n                    case SandboxEnemy melee:')
edit('Scripts/Sandbox/ArenaController.cs','            OnPhaseChanged();\n        }', '''            if (run.CurrentRequest.IsStage2Route)
                hud.SetHint(IsBossEncounter ? "Полицейский · уклоняйтесь от подготовки и очередей · Esc: пауза" : "Stage 2 · зачистите 3 врагов и идите к выходу E · осторожно: бочка");
            OnPhaseChanged();
        }''')
edit('Scripts/Sandbox/ArenaController.cs','            UpdateEncounter();\n        }\n        private void OnPlayerDied', '            UpdateEncounter();\n            if (IsBossEncounter && alive.Count == 0) run?.FinishRun(RunOutcome.Victory);\n        }\n        private void OnPlayerDied')
edit('Scripts/Sandbox/ArenaController.cs','if (run == null || run.Phase != RunPhase.InArena || IsPaused || player.IsDead || alive.Count != 0)', 'if (run == null || run.Phase != RunPhase.InArena || IsPaused || player.IsDead || alive.Count != 0 || IsBossEncounter)')
edit('Scripts/Sandbox/ArenaController.cs','            if (Vector2.Distance(player.transform.position, exit.position) <= 1.5f) run.FinishRun(RunOutcome.Victory);', '''            if (Vector2.Distance(player.transform.position, exit.position) > 1.5f) return;
            if (run.CurrentRequest.IsStage2Route) run.CompleteArena(gameObject.scene.name, player.ReadSnapshot());
            else run.FinishRun(RunOutcome.Victory);''')
edit('Scripts/Sandbox/ArenaController.cs','            bool active = run != null && run.Phase == RunPhase.InArena;', '            bool active = run != null && run.Phase == RunPhase.InArena && player != null && !player.IsDead;')
edit('Scripts/Sandbox/ArenaController.cs','                if (enemy != null) enemy.enabled = active && !((IEnemyTarget)enemy).IsDead;','''                if (enemy != null) enemy.enabled = active && !((IEnemyTarget)enemy).IsDead;
            if (!active)
            {
                controls?.ClearHeld(); IsPaused = false; Time.timeScale = 1;
                foreach (var root in gameObject.scene.GetRootGameObjects())
                    foreach (var pool in root.GetComponentsInChildren<ProjectilePool>(true)) pool.ClearActive();
            }''')
edit('Scripts/Sandbox/ArenaController.cs','        private void UpdateEncounter()\n        {','''        private void Update()
        {
            if (IsBossEncounter && hud != null && !boss.IsDead)
                hud.SetEncounter("Полицейский: " + boss.GetComponent<DamageReceiver>().Health + "/600 · стадия " + boss.Level);
        }
        private void UpdateEncounter()
        {''')
create('Scripts/Editor/Stage2RouteScenes.cs', '''using System;
using System.Collections.Generic;
using System.IO;
using Game.Actors;
using Game.AI;
using Game.Combat;
using Game.Core;
using Game.Sandbox;
using Game.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Game.Editor
{
    public static class Stage2RouteScenes
    {
        [MenuItem("Game/Setup/Integrate Stage 2 route")]
        public static void Apply()
        {
            FoundationScenes.EnsureEditorReady();
            var arena = EditorSceneManager.OpenScene(ScenePaths.Asset(ScenePaths.Stage2CombatSandbox), OpenSceneMode.Single);
            if (UnityEngine.Object.FindFirstObjectByType<ExplosiveBarrel>() == null)
            {
                var barrel = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Actors/Stage2/ExplosiveBarrel.prefab"), arena);
                barrel.name = "ArenaBarrel"; barrel.transform.position = new Vector3(-5, -6, 0);
                EditorSceneManager.MarkSceneDirty(arena);
                if (!EditorSceneManager.SaveScene(arena)) throw new InvalidOperationException("Arena save failed");
            }
            string bossPath = ScenePaths.Asset(ScenePaths.Stage2BossSandbox);
            if (!File.Exists(bossPath))
            {
                if (File.Exists(bossPath + ".meta")) throw new InvalidOperationException("Orphan meta preserved");
                if (!AssetDatabase.CopyAsset(ScenePaths.Folder + "PoliceBossPreview.unity", bossPath)) throw new InvalidOperationException("Boss scene copy failed");
                var scene = EditorSceneManager.OpenScene(bossPath, OpenSceneMode.Single);
                var preview = UnityEngine.Object.FindFirstObjectByType<HazardBossPreview>();
                UnityEngine.Object.DestroyImmediate(preview); // Only the diagnostic binding in the new copy.
                var controller = new GameObject("Stage2BossArena").AddComponent<ArenaController>();
                controller.ConfigureMixed(UnityEngine.Object.FindFirstObjectByType<PlayerCombatFacade>(),
                    new MonoBehaviour[] { UnityEngine.Object.FindFirstObjectByType<PoliceBoss>() },
                    UnityEngine.Object.FindFirstObjectByType<TargetRegistry>(), UnityEngine.Object.FindFirstObjectByType<HudPresenter>(), GameObject.Find("Exit").transform);
                GameObject.Find("Exit").GetComponent<SpriteRenderer>().enabled = false;
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Boss scene save failed");
            }
            var settings = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!settings.Exists(s => s.path == bossPath)) settings.Add(new EditorBuildSettingsScene(bossPath, true));
            EditorBuildSettings.scenes = settings.ToArray();
            AssetDatabase.SaveAssets(); Debug.Log("S207_ROUTE_SCENES_READY");
        }
    }
}
''')
dest=root/'Game/Docs/Plans/S2_07_ROUTE_PLAN.md'
assert not dest.exists();dest.write_text((root/'.agent/S207_PLAN.md').read_text(encoding='utf-8'),encoding='utf-8')
print('S207 code and plan applied')
