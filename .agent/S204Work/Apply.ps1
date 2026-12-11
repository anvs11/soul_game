$ErrorActionPreference='Stop'
$root='C:\Users\user\projects\soul_game'
$utf8=New-Object Text.UTF8Encoding($false)
function Edit($relative,$before,$after){$path=Join-Path $root $relative;$s=[IO.File]::ReadAllText($path).Replace("`r`n","`n");if(-not $s.Contains($before)){throw ('Missing anchor '+$relative)};[IO.File]::WriteAllText($path,$s.Replace($before,$after),$utf8)}
$path=Join-Path $root 'Game/Assets/_Game/Scripts/AI/JumpingEnemy.cs'
$source=[IO.File]::ReadAllText($path).Replace("`r`n","`n")
$start=$source.IndexOf('            if(!consumed)', $source.IndexOf('private void DashStep'))
$end=$source.IndexOf('            body.linearVelocity=DashDirection', $start)
if($start -lt 0 -or $end -lt 0){throw 'Missing dash block'}
$source=$source.Remove($start,$end-$start)
[IO.File]::WriteAllText($path,$source,$utf8)
Edit 'Game/Assets/_Game/Scripts/AI/ShootingEnemyDefinition.cs' 'Windup=.5f' 'Windup=.35f'
Edit 'Game/Assets/_Game/Scripts/AI/ShootingEnemyDefinition.cs' 'Interval=1.2f' 'Interval=.8f'
Edit 'Game/Assets/_Game/Scripts/Sandbox/ArenaController.cs' '[SerializeField] private SandboxEnemy[] enemies;' '[SerializeField] private SandboxEnemy[] enemies;
        [SerializeField] private MonoBehaviour[] mixedEnemies;
        private readonly List<IEnemyTarget> combatants = new List<IEnemyTarget>();
        private readonly List<MonoBehaviour> enemyBehaviours = new List<MonoBehaviour>();
        public IReadOnlyList<IEnemyTarget> Combatants => combatants;'
Edit 'Game/Assets/_Game/Scripts/Sandbox/ArenaController.cs' '{ player = hero; enemies = targets; registry = targetsRegistry; hud = view; exit = door; }' '{ player = hero; enemies = targets; mixedEnemies = null; registry = targetsRegistry; hud = view; exit = door; }
        public void ConfigureMixed(PlayerCombatFacade hero, MonoBehaviour[] targets, TargetRegistry targetsRegistry, HudPresenter view, Transform door)
        { player = hero; mixedEnemies = targets; registry = targetsRegistry; hud = view; exit = door; }'
Edit 'Game/Assets/_Game/Scripts/Sandbox/ArenaController.cs' '            if (player == null || enemies == null || enemies.Length != 3 || registry == null || hud == null || exit == null)' '            MonoBehaviour[] sources = mixedEnemies != null && mixedEnemies.Length > 0 ? mixedEnemies : enemies;
            if (player == null || sources == null || sources.Length != 3 || registry == null || hud == null || exit == null)'
Edit 'Game/Assets/_Game/Scripts/Sandbox/ArenaController.cs' '            foreach (var enemy in enemies)
                if (enemy == null || !alive.Add(enemy)) throw new System.InvalidOperationException("Unique enemy references required.");' '            foreach (var source in sources)
            {
                if (source == null || !(source is IEnemyTarget enemy) || !alive.Add(enemy))
                    throw new System.InvalidOperationException("Unique enemy components required.");
                combatants.Add(enemy);
                enemyBehaviours.Add(source);
            }'
Edit 'Game/Assets/_Game/Scripts/Sandbox/ArenaController.cs' '            foreach (var enemy in enemies) { enemy.Initialize(registry, player.transform); enemy.Died += OnEnemyDied; }' '            foreach (var enemy in combatants)
            {
                switch (enemy)
                {
                    case SandboxEnemy melee: melee.Initialize(registry, player.transform); break;
                    case JumpingEnemy jumper: jumper.Initialize(registry, player.transform); break;
                    case ShootingEnemy shooter: shooter.Initialize(registry, player.transform); break;
                    default: throw new System.InvalidOperationException("Unsupported arena enemy.");
                }
                enemy.Died += OnEnemyDied;
            }'
Edit 'Game/Assets/_Game/Scripts/Sandbox/ArenaController.cs' 'foreach (var enemy in enemies) if (enemy != null && enemy.IsDead) alive.Remove(enemy);' 'foreach (var enemy in combatants) if (enemy is MonoBehaviour component && component != null && enemy.IsDead) alive.Remove(enemy);'
Edit 'Game/Assets/_Game/Scripts/Sandbox/ArenaController.cs' 'if (!active && enemies != null)
                foreach (var enemy in enemies) if (enemy != null) enemy.enabled = false;

            if (active && enemies != null)
                foreach (var enemy in enemies) if (enemy != null && !enemy.IsDead) enemy.enabled = true;' 'foreach (var enemy in enemyBehaviours)
                if (enemy != null) enemy.enabled = active && !((IEnemyTarget)enemy).IsDead;'
Edit 'Game/Assets/_Game/Scripts/Sandbox/ArenaController.cs' 'if (enemies != null) foreach (var enemy in enemies) if (enemy != null) enemy.Died -= OnEnemyDied;' 'foreach (var enemy in combatants) if (enemy is MonoBehaviour component && component != null) enemy.Died -= OnEnemyDied;
            combatants.Clear(); enemyBehaviours.Clear();'
Edit 'Game/Assets/_Game/Tests/PlayMode/Stage2ArenaTests.cs' 'private static SandboxEnemy Enemy(string name)=>GameObject.Find(name).GetComponent<SandboxEnemy>();' 'private static MonoBehaviour Enemy(string name)
        {
            foreach (var component in GameObject.Find(name).GetComponents<MonoBehaviour>())
                if (component is IEnemyTarget) return component;
            throw new InvalidOperationException("Missing enemy "+name);
        }'
Edit 'Game/Assets/_Game/Tests/PlayMode/Stage2ArenaTests.cs' 'Object.FindObjectsByType<SandboxEnemy>(FindObjectsSortMode.None)' 'arena.Combatants'
Edit 'Game/Assets/_Game/Tests/PlayMode/Stage2ArenaTests.cs' 'enemy.GetComponent<DamageReceiver>()' '((MonoBehaviour)enemy).GetComponent<DamageReceiver>()'
Edit 'Game/Assets/_Game/Tests/PlayMode/Stage2ArenaTests.cs' 'enemy.enabled=false;' '((MonoBehaviour)enemy).enabled=false;'
Edit 'Game/Assets/_Game/Tests/PlayMode/JumpingEnemyTests.cs' 'while(enemy.Phase!=phase){Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline));yield return new WaitForFixedUpdate();}' 'while(enemy.Phase!=phase){Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline));yield return new WaitForFixedUpdate();}
            if (phase == JumpingEnemy.AttackPhase.Recovery) { yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); }'
Edit 'Game/Assets/_Game/Tests/PlayMode/JumpingEnemyTests.cs' 'Setup(.7f);' 'Setup(2f);'
Copy-Item (Join-Path $root '.agent/S204Work/Stage2MixedScene.cs') (Join-Path $root 'Game/Assets/_Game/Scripts/Editor/Stage2MixedScene.cs')
Copy-Item (Join-Path $root '.agent/S204Work/S2_04_PLAN.md') (Join-Path $root 'Game/Docs/Plans/S2_04_MIXED_ARENA_PLAN.md')
