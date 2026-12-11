exec((__import__('pathlib').Path(__file__).parent/'s306.py').read_text(encoding='utf-8').split("p=root/'Game/Docs/Plans")[0])
edit('Scripts/Sandbox/ArenaController.cs','                string fallback = generated.UsedFallback ? " · резерв: " + generated.Diagnostic : "";', '''                string fallback = "";
                if (generated.UsedFallback)
                {
                    string reason = generated.Diagnostic;
                    int start = reason.IndexOf("last rejection=", System.StringComparison.Ordinal);
                    if (start >= 0) reason = reason.Substring(start + "last rejection=".Length);
                    int end = reason.IndexOf("; validated fallback", System.StringComparison.Ordinal);
                    if (end >= 0) reason = reason.Substring(0, end);
                    if (reason.Length > 100) reason = reason.Substring(0, 100) + "…";
                    fallback = " · резерв: " + reason;
                }''')
edit('Scripts/UI/FlowScreen.cs','            status = Label("Status", panel, font, "", 20, new Vector2(0, -70), new Vector2(840, 95));','''            status = Label("Status", panel, font, "", 20, new Vector2(0, -70), new Vector2(840, 95));
            status.resizeTextForBestFit = true;
            status.resizeTextMinSize = 12;
            status.resizeTextMaxSize = 20;''')
edit('Tests/PlayMode/GeneratedStreetRunTests.cs','        [UnityTearDown] public IEnumerator Cleanup()', '''        [UnityTest] public IEnumerator DifferentSeedSelectsAnotherRouteAndFallbackShowsItsCauseInHud()
        {
            var home=Object.FindFirstObjectByType<HomeScreen>();home.SeedInput.text="0";home.StreetButton.onClick.Invoke();
            yield return Until(()=>boot.Coordinator.Phase==RunPhase.InArena);
            Assert.That(boot.Coordinator.StreetRoute.ModuleIds,Is.Not.EqualTo(StreetRoute.Fixed().ModuleIds));
            Object.FindFirstObjectByType<ArenaController>().Leave();yield return Until(()=>boot.Coordinator.Phase==RunPhase.Home);
            var catalog=StreetGenerationAdapter.BuildCatalog(Resources.Load<StreetCatalogAsset>("StreetCatalog").Modules);
            var modules=new System.Collections.Generic.List<Game.Generation.ModuleDescriptor>(catalog.Modules);
            for(int i=0;i<64;i++)modules.Add(new Game.Generation.ModuleDescriptor("bad_"+i.ToString("D2"),Game.Generation.ModuleKind.Combat,
                1,1,new[]{false},new Game.Generation.Cell(0,0),new Game.Generation.Cell(0,0),new[]{new Game.Generation.Cell(0,0)}));
            var bank=new Game.Generation.StageCatalog(modules);
            Assert.That(StreetGenerationAdapter.TryGenerate("0",bank,out var fallback,out var error),Is.True,error);
            Assert.That(fallback.UsedFallback,Is.True);boot.Coordinator.StartGeneratedStreetRun(fallback,bank);
            yield return Until(()=>boot.Coordinator.Phase==RunPhase.InArena);
            string labels="";
            foreach(var label in Object.FindFirstObjectByType<HudPresenter>().GetComponentsInChildren<UnityEngine.UI.Text>())labels+=label.text;
            Assert.That(labels,Does.Contain("резерв:").And.Contain("bad_").And.Contain("seed 0").And.Contain("G1/C1"));
            Assert.That(boot.Coordinator.StreetGeneration.Diagnostic,Does.Contain("validated fallback"));
            Object.FindFirstObjectByType<ArenaController>().Leave();yield return Until(()=>boot.Coordinator.Phase==RunPhase.Home);
        }
        [UnityTearDown] public IEnumerator Cleanup()''')
print('Fallback HUD reason bounded and actual differing-seed/fallback scenarios added')
