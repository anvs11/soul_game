$ErrorActionPreference='Stop'
$root='C:\Users\user\projects\soul_game'
$utf8=New-Object Text.UTF8Encoding($false)
function Edit-File([string]$relative,[string]$before,[string]$after) {
    $path=Join-Path $root $relative
    $source=[IO.File]::ReadAllText($path).Replace("`r`n","`n")
    if(-not $source.Contains($before)){throw ('Missing edit anchor: '+$relative)}
    [IO.File]::WriteAllText($path,$source.Replace($before,$after),$utf8)
}
Edit-File 'Game/Assets/_Game/Scripts/Core/RunTypes.cs' 'public const string CombatSandbox = "CombatSandbox";' 'public const string CombatSandbox = "CombatSandbox";
        public const string Stage2CombatSandbox = "Stage2CombatSandbox";'
Edit-File 'Game/Assets/_Game/Scripts/Core/RunTypes.cs' 'public int Seed { get; }' 'public int Seed { get; }
        public bool IsStage2Diagnostic => ArenaId == ScenePaths.Stage2CombatSandbox;'
Edit-File 'Game/Assets/_Game/Scripts/Core/RunTypes.cs' 'public static RunRequest Sandbox(int seed = 0) =>' 'public static RunRequest Stage2Diagnostic(int seed = 0) => new RunRequest(ScenePaths.Stage2CombatSandbox, seed);

        public static RunRequest Sandbox(int seed = 0) =>'
Edit-File 'Game/Assets/_Game/Scripts/Core/RunCoordinator.cs' 'if (request.ArenaId != ScenePaths.CombatSandbox)' 'if (request.ArenaId != ScenePaths.CombatSandbox && request.ArenaId != ScenePaths.Stage2CombatSandbox)'
Edit-File 'Game/Assets/_Game/Scripts/Core/RunCoordinator.cs' 'Only CombatSandbox is available.' 'Unknown arena profile.'
Edit-File 'Game/Assets/_Game/Scripts/Core/RunCoordinator.cs' 'Load(ScenePaths.CombatSandbox, RunPhase.LoadingArena, RunPhase.InArena);' 'Load(request.ArenaId, RunPhase.LoadingArena, RunPhase.InArena);'
Edit-File 'Game/Assets/_Game/Scripts/UI/FlowScreen.cs' 'public Button PrimaryButton { get; private set; }' 'public Button PrimaryButton { get; private set; }
        public Button SecondaryButton { get; private set; }
        protected virtual string SecondaryLabel => null;
        protected virtual bool ShowSecondary => true;
        protected virtual bool CanSecondaryAct(RunCoordinator value) => false;
        protected virtual void ActSecondary(RunCoordinator value) { }'
Edit-File 'Game/Assets/_Game/Scripts/UI/FlowScreen.cs' 'bool failed = coordinator.Phase == RunPhase.Faulted;' 'bool failed = coordinator.Phase == RunPhase.Faulted;
            if (SecondaryButton != null)
            {
                SecondaryButton.gameObject.SetActive(!failed && ShowSecondary);
                SecondaryButton.interactable = CanSecondaryAct(coordinator);
            }'
Edit-File 'Game/Assets/_Game/Scripts/UI/FlowScreen.cs' 'PrimaryButton.targetGraphic = image;' 'PrimaryButton.targetGraphic = image;
            PrimaryButton.navigation = new Navigation { mode = Navigation.Mode.None };'
Edit-File 'Game/Assets/_Game/Scripts/UI/FlowScreen.cs' 'Label("Label", buttonRect, font, ButtonLabel, 25, Vector2.zero, buttonRect.sizeDelta);' 'Label("Label", buttonRect, font, ButtonLabel, 25, Vector2.zero, buttonRect.sizeDelta);
            if (SecondaryLabel != null)
            {
                var secondary = Rect("SecondaryButton", panel);
                secondary.anchoredPosition = new Vector2(0, -275); secondary.sizeDelta = new Vector2(600, 65);
                var secondaryImage = secondary.gameObject.AddComponent<Image>();
                secondaryImage.color = new Color(.24f, .32f, .46f);
                SecondaryButton = secondary.gameObject.AddComponent<Button>();
                SecondaryButton.targetGraphic = secondaryImage;
                SecondaryButton.navigation = new Navigation { mode = Navigation.Mode.None };
                Label("Label", secondary, font, SecondaryLabel, 24, Vector2.zero, secondary.sizeDelta);
                SecondaryButton.onClick.AddListener(() =>
                {
                    if (coordinator != null && CanSecondaryAct(coordinator)) ActSecondary(coordinator);
                });
            }'
Edit-File 'Game/Assets/_Game/Scripts/Sandbox/ArenaCameraFit.cs' 'private void LateUpdate()' '[SerializeField] private Vector2 halfExtents = new Vector2(12,8);
        public void Configure(Vector2 value) { halfExtents = value; }
        private void LateUpdate()'
Edit-File 'Game/Assets/_Game/Scripts/Sandbox/ArenaCameraFit.cs' 'Mathf.Max(8,12/Mathf.Max(.1f,view.aspect))' 'Mathf.Max(halfExtents.y,halfExtents.x/Mathf.Max(.1f,view.aspect))'
Edit-File 'Game/Assets/_Game/Scripts/Sandbox/ArenaController.cs' 'hud.Bind(player);' 'hud.Bind(player);
            if (run.CurrentRequest.IsStage2Diagnostic)
                hud.SetHint("Stage 2 · диагностическая арена без босса · WASD / Space / Q / E");'
$copies=@{
 'HomeScreen.cs'='Game/Assets/_Game/Scripts/UI/HomeScreen.cs'
 'Stage2ArenaScene.cs'='Game/Assets/_Game/Scripts/Editor/Stage2ArenaScene.cs'
 'Stage2ProfileTests.cs'='Game/Assets/_Game/Tests/EditMode/Flow/Stage2ProfileTests.cs'
 'Stage2ArenaTests.cs'='Game/Assets/_Game/Tests/PlayMode/Stage2ArenaTests.cs'
}
foreach($entry in $copies.GetEnumerator()) {
    Copy-Item -LiteralPath (Join-Path $root ('.agent/S202Work/'+$entry.Key)) -Destination (Join-Path $root $entry.Value)
}
Copy-Item -LiteralPath (Join-Path $root '.agent/S2_02_PLAN.md') -Destination (Join-Path $root 'Game/Docs/Plans/S2_02_ARENA_PLAN.md')
