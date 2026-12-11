$ErrorActionPreference='Stop'
$root='C:\Users\user\projects\soul_game'
$delivery=Join-Path $root '.agent/DeliveryS105'
foreach($pair in @(@('ArenaController.cs','Game/Assets/_Game/Scripts/Sandbox/ArenaController.cs'),@('IntegrateCombatScene.cs','Game/Assets/_Game/Scripts/Editor/IntegrateCombatScene.cs'))) {
 $target=Join-Path $root $pair[1]; if(Test-Path $target){throw "Existing file preserved: $target"}; Copy-Item (Join-Path $delivery $pair[0]) $target
}
Copy-Item (Join-Path $delivery 'HomeScreen.cs') (Join-Path $root 'Game/Assets/_Game/Scripts/UI/HomeScreen.cs')
$flowPath=Join-Path $root 'Game/Assets/_Game/Scripts/UI/FlowScreen.cs'
$flow=Get-Content $flowPath -Raw -Encoding UTF8
$flow=$flow.Replace('private Text status;','private Text status, titleLabel, descriptionLabel;')
$flow=$flow.Replace('        protected abstract string Title',"        protected virtual bool ShowView => true;`r`n        protected virtual void OnBound(RunCoordinator value) { }`r`n        protected abstract string Title")
$flow=$flow.Replace('if (PrimaryButton == null) CreateView();',"OnBound(value);`r`n            if (ShowView && PrimaryButton == null) CreateView();")
$flow=$flow.Replace('private void Refresh()','protected void Refresh()')
$flow=$flow.Replace('bool failed = coordinator.Phase',"titleLabel.text = Title; descriptionLabel.text = Description;`r`n            bool failed = coordinator.Phase")
$flow=$flow.Replace('            Label("Title", panel','            titleLabel = Label("Title", panel').Replace('            Label("Description", panel','            descriptionLabel = Label("Description", panel')
[IO.File]::WriteAllText($flowPath,$flow,[Text.UTF8Encoding]::new($false))
$hudPath=Join-Path $root 'Game/Assets/_Game/Scripts/UI/HudPresenter.cs'
$hud=Get-Content $hudPath -Raw -Encoding UTF8
$hud=$hud.Replace('private Text state;',"private Text state;`r`n        private string hint;`r`n        public void SetHint(string value) { hint=value; if (IsBound) Render(source.ReadSnapshot()); }")
$hud=$hud.Replace(': "Проверка S1-03',': hint ?? "Проверка S1-03')
[IO.File]::WriteAllText($hudPath,$hud,[Text.UTF8Encoding]::new($false))
$testsPath=Join-Path $root 'Game/Assets/_Game/Tests/PlayMode/Flow/FoundationFlowTests.cs'
$tests=Get-Content $testsPath -Raw -Encoding UTF8
$tests=$tests.Replace('                home.PrimaryButton.onClick.Invoke();',"                if (home.IsShowingResult) home.PrimaryButton.onClick.Invoke();`r`n                home.PrimaryButton.onClick.Invoke();")
$tests=$tests.Replace('Object.FindFirstObjectByType<EmptyArenaScreen>()','Object.FindFirstObjectByType<ArenaController>()')
$tests=$tests.Replace('                arena.PrimaryButton.onClick.Invoke();',@'
                arena.TryExit();
                Assert.That(bootstrap.Coordinator.LastOutcome, Is.Null);
                foreach (var enemy in Object.FindObjectsByType<Game.AI.SandboxEnemy>(FindObjectsSortMode.None))
                {
                    var hit = new Game.Combat.DamagePacket(-1, 100);
                    enemy.GetComponent<Game.Actors.DamageReceiver>().ApplyDamage(in hit);
                }
                Assert.That(arena.RemainingEnemies, Is.Zero);
                arena.TryExit();
                Assert.That(bootstrap.Coordinator.LastOutcome, Is.Null, "Exit from far away must fail.");
                arena.Player.transform.position = arena.ExitPosition;
                arena.TryExit(); arena.TryExit();
'@)
$tests=$tests.Replace('RunOutcome.Abandoned','RunOutcome.Victory')
[IO.File]::WriteAllText($testsPath,$tests,[Text.UTF8Encoding]::new($false))
