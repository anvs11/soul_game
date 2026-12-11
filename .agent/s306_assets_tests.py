exec((__import__('pathlib').Path(__file__).parent/'s306.py').read_text(encoding='utf-8').split("p=root/'Game/Docs/Plans")[0])
create('Scripts/Editor/Stage3GenerationSetup.cs','''using System;
using System.IO;
using Game.Street;
using UnityEditor;
using UnityEngine;
namespace Game.Editor
{
    public static class Stage3GenerationSetup
    {
        [Serializable] private sealed class Catalog
        {
            public int schemaVersion=1, generatorVersion=1, contentVersion=1;
            public Module[] modules;
        }
        [Serializable] private sealed class Module
        {
            public string id, kind;
            public int width, height;
            public Vector2 origin;
            public float cellSize, actorClearance;
            public bool[] walkable;
            public int[] entry, exit;
            public Vector2Int[] spawnCells;
        }
        public static void Create()
        {
            FoundationScenes.EnsureEditorReady();
            const string assetPath="Assets/_Game/Resources/StreetCatalog.asset";
            const string exportPath="Docs/Exports/S3_STREET_CATALOG.json";
            if(File.Exists(assetPath)||File.Exists(exportPath))throw new InvalidOperationException("Generation resources already exist, preserved.");
            Directory.CreateDirectory("Assets/_Game/Resources");Directory.CreateDirectory("Docs/Exports");AssetDatabase.Refresh();
            var ids=new[]{"street_entry","street_a","street_b","street_c","street_rest","street_boss"};
            var data=ScriptableObject.CreateInstance<StreetCatalogAsset>();data.Modules=new StreetModuleDefinition[ids.Length];
            var export=new Catalog{modules=new Module[ids.Length]};
            for(int i=0;i<ids.Length;i++)
            {
                var d=AssetDatabase.LoadAssetAtPath<StreetModuleDefinition>("Assets/_Game/Data/Stages/Street/"+ids[i]+".asset");
                if(d==null)throw new InvalidOperationException("Missing module "+ids[i]);
                data.Modules[i]=d;
                export.modules[i]=new Module{id=d.Id,kind=d.Kind.ToString(),width=d.Width,height=d.Height,origin=d.GridOrigin,
                    cellSize=d.CellSize,actorClearance=d.ActorClearance,walkable=d.Walkable,entry=new[]{d.Entry.x,d.Entry.y},exit=new[]{d.Exit.x,d.Exit.y},spawnCells=d.SpawnCells};
            }
            StreetGenerationAdapter.BuildCatalog(data.Modules);
            AssetDatabase.CreateAsset(data,assetPath);AssetDatabase.SaveAssets();
            File.WriteAllText(exportPath,JsonUtility.ToJson(export,true));
            Debug.Log("S306_CATALOG_READY");
        }
    }
}
''')
create('Tests/EditMode/StreetGenerationTests.cs','''using System;
using System.Collections.Generic;
using Game.Core;
using Game.Generation;
using Game.Street;
using NUnit.Framework;
using UnityEngine;
namespace Game.Tests
{
    public sealed class StreetGenerationTests
    {
        private static StageCatalog Catalog() => StreetGenerationAdapter.BuildCatalog(Resources.Load<StreetCatalogAsset>("StreetCatalog").Modules);
        [Test] public void ActualExportMatchesUnityAssetsAndProductionThousandSeedReviewPasses()
        {
            var live=Catalog();var exported=GenerationSweepReview.LoadExport("Game/Docs/Exports/S3_STREET_CATALOG.json");
            Assert.That(exported.Modules.Count,Is.EqualTo(6));
            for(int i=0;i<6;i++)
            {
                var a=live.Modules[i];var b=exported.Modules[i];
                Assert.That(a.Id,Is.EqualTo(b.Id));Assert.That(a.Kind,Is.EqualTo(b.Kind));
                Assert.That(a.Width,Is.EqualTo(b.Width));Assert.That(a.Height,Is.EqualTo(b.Height));
                Assert.That(a.Walkable,Is.EqualTo(b.Walkable));Assert.That(a.Entry,Is.EqualTo(b.Entry));Assert.That(a.Exit,Is.EqualTo(b.Exit));Assert.That(a.SpawnCells,Is.EqualTo(b.SpawnCells));
            }
            var summary=GenerationSweepReview.Review(exported);Assert.That(summary.Successes,Is.EqualTo(1000));Assert.That(summary.Failures,Is.Zero);
        }
        [Test] public void SeedParsingRepeatAndCorruptDataFailBeforeRunStart()
        {
            var catalog=Catalog();
            foreach(string text in new[]{"abc","2147483648","1.5"})
            {Assert.That(StreetGenerationAdapter.TryGenerate(text,catalog,out var result,out var error),Is.False);Assert.That(result,Is.Null);Assert.That(error,Does.Contain("Seed"));}
            foreach(string text in new[]{"-2147483648","2147483647","-42",""})
            {Assert.That(StreetGenerationAdapter.TryGenerate(text,catalog,out var result,out var error),Is.True,error);Assert.That(result.Layout.Segments.Count,Is.EqualTo(5));}
            StreetGenerationAdapter.TryGenerate("123",catalog,out var first,out _);StreetGenerationAdapter.TryGenerate("123",catalog,out var second,out _);
            Assert.That(StreetGenerationAdapter.ToRoute(first.Layout).ModuleIds,Is.EqualTo(StreetGenerationAdapter.ToRoute(second.Layout).ModuleIds));
            var broken=new List<ModuleDescriptor>();
            foreach(var m in catalog.Modules)
            {
                var grid=new List<bool>(m.Walkable);if(m.Kind==ModuleKind.Boss)grid[m.Entry.Y*m.Width+m.Entry.X]=false;
                broken.Add(new ModuleDescriptor(m.Id,m.Kind,m.Width,m.Height,grid,m.Entry,m.Exit,m.SpawnCells));
            }
            Assert.That(StreetGenerationAdapter.TryGenerate("123",new StageCatalog(broken),out var failed,out var reason),Is.False);
            Assert.That(failed.IsSuccess,Is.False);Assert.That(reason,Does.Contain("street_boss"));
        }
        [Test] public void NaturalFallbackRemainsValidatedAndPublishesItsCause()
        {
            var modules=new List<ModuleDescriptor>(Catalog().Modules);
            for(int i=0;i<64;i++)modules.Add(new ModuleDescriptor("bad_"+i.ToString("D2"),ModuleKind.Combat,1,1,new[]{false},new Cell(0,0),new Cell(0,0),new[]{new Cell(0,0)}));
            Assert.That(StreetGenerationAdapter.TryGenerate("0",new StageCatalog(modules),out var result,out var error),Is.True,error);
            Assert.That(result.UsedFallback,Is.True);Assert.That(result.Diagnostic,Does.Contain("last rejection=").And.Contain("validated fallback"));
            Assert.That(StreetGenerationAdapter.ToRoute(result.Layout).ModuleIds,Is.EqualTo(StreetRoute.Fixed().ModuleIds));
        }
        private sealed class Flow : ISceneFlow
        {
            public int Loads;
            public bool TryLoad(string scene,Action<bool,string> done){Loads++;done(true,null);return true;}
        }
        [Test] public void CoordinatorRejectsForgedSuccessBeforeLoadingAndRetainsGenerationMetadata()
        {
            var catalog=Catalog();var flow=new Flow();using(var run=new RunCoordinator(flow))
            {
                run.Begin();
                var forged=new RunLayout(1,1,1,new[]{new SegmentLayout(1,"missing")});
                Assert.Throws<ArgumentException>(()=>run.StartGeneratedStreetRun(GenerationResult.Success(forged,false,"forged"),catalog));
                Assert.That(run.Phase,Is.EqualTo(RunPhase.Home));Assert.That(flow.Loads,Is.EqualTo(1));
                StreetGenerationAdapter.TryGenerate("91",catalog,out var result,out _);run.StartGeneratedStreetRun(result,catalog);
                Assert.That(run.StreetGeneration,Is.SameAs(result));Assert.That(run.CurrentRequest.Seed,Is.EqualTo(91));
            }
        }
    }
}
''')
create('Tests/PlayMode/GeneratedStreetRunTests.cs','''using System;
using System.Collections;
using Game.Actors;
using Game.Combat;
using Game.Core;
using Game.Sandbox;
using Game.Street;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Game.Tests
{
    public sealed class GeneratedStreetRunTests
    {
        private GameBootstrap boot;
        [UnitySetUp] public IEnumerator Setup()
        {
            foreach(var b in Object.FindObjectsByType<GameBootstrap>(FindObjectsSortMode.None))Object.Destroy(b.gameObject);
            Time.timeScale=1;yield return null;yield return SceneManager.LoadSceneAsync(ScenePaths.Bootstrap);
            yield return Until(()=> (boot=Object.FindFirstObjectByType<GameBootstrap>())!=null && boot.Coordinator.Phase==RunPhase.Home);
        }
        [UnityTest] public IEnumerator HomeRejectsInvalidSeedAndBrokenCatalogThenLoadsRepeatableGeneratedFive()
        {
            var home=Object.FindFirstObjectByType<HomeScreen>();home.SeedInput.text="bad";home.StreetButton.onClick.Invoke();
            Assert.That(boot.Coordinator.Phase,Is.EqualTo(RunPhase.Home));Assert.That(home.StreetError,Does.Contain("Seed"));
            var data=Resources.Load<StreetCatalogAsset>("StreetCatalog");var boss=data.Modules[5];var original=boss.Walkable;
            try
            {
                boss.Walkable=new bool[original.Length];home.SeedInput.text="123";home.StreetButton.onClick.Invoke();
                Assert.That(boot.Coordinator.Phase,Is.EqualTo(RunPhase.Home));Assert.That(home.StreetError,Does.Contain("street_boss"));
                Assert.That(boot.Coordinator.RunId,Is.Null);
            }
            finally{boss.Walkable=original;}
            home.SeedInput.text="123";home.StreetButton.onClick.Invoke();home.StreetButton.onClick.Invoke();
            yield return Until(()=>boot.Coordinator.Phase==RunPhase.InArena);
            var ids=new string[5];string id=boot.Coordinator.RunId;
            for(int index=1;index<=5;index++)
            {
                var arena=Object.FindFirstObjectByType<ArenaController>();
                ids[index-1]=Object.FindFirstObjectByType<StreetSceneLoader>().CurrentModuleId;
                Assert.That(ids[index-1],Is.EqualTo(boot.Coordinator.StreetGeneration.Layout.Segments[index-1].ModuleId));
                Assert.That(boot.Coordinator.StreetGeneration.Layout.Seed,Is.EqualTo(123));Assert.That(boot.Coordinator.RunId,Is.EqualTo(id));
                foreach(var enemy in arena.Combatants)((MonoBehaviour)enemy).GetComponent<DamageReceiver>().ApplyDamage(new DamagePacket(-1,1000));
                if(index<5)
                {
                    arena.Player.transform.position=arena.ExitPosition;arena.TryExit();
                    yield return Until(()=>boot.Coordinator.Phase==RunPhase.InArena&&boot.Coordinator.SegmentIndex==index+1);
                    Assert.That(boot.Coordinator.LastOutcome,Is.Null);
                }
                else yield return Until(()=>boot.Coordinator.Phase==RunPhase.Home);
            }
            Assert.That(boot.Coordinator.LastOutcome,Is.EqualTo(RunOutcome.Victory));
            home=Object.FindFirstObjectByType<HomeScreen>();Assert.That(home.SeedInput.gameObject.activeSelf,Is.False);
            home.PrimaryButton.onClick.Invoke();home.SeedInput.text="123";home.StreetButton.onClick.Invoke();
            yield return Until(()=>boot.Coordinator.Phase==RunPhase.InArena);
            Assert.That(boot.Coordinator.StreetRoute.ModuleIds,Is.EqualTo(ids));
            Assert.That(boot.Coordinator.RunId,Is.Not.EqualTo(id));Object.FindFirstObjectByType<ArenaController>().Leave();
            yield return Until(()=>boot.Coordinator.Phase==RunPhase.Home);
        }
        [UnityTest] public IEnumerator EmptySeedLaunchesWithExplicitSeedAndVersionMetadata()
        {
            var home=Object.FindFirstObjectByType<HomeScreen>();home.SeedInput.text="";home.StreetButton.onClick.Invoke();
            yield return Until(()=>boot.Coordinator.Phase==RunPhase.InArena);
            var generated=boot.Coordinator.StreetGeneration;
            Assert.That(generated,Is.Not.Null);Assert.That(generated.Layout.Seed,Is.EqualTo(boot.Coordinator.CurrentRequest.Seed));
            Assert.That(generated.Layout.GeneratorVersion,Is.EqualTo(1));Assert.That(generated.Layout.ContentVersion,Is.EqualTo(1));
            Object.FindFirstObjectByType<ArenaController>().Leave();yield return Until(()=>boot.Coordinator.Phase==RunPhase.Home);
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            Time.timeScale=1;foreach(var b in Object.FindObjectsByType<GameBootstrap>(FindObjectsSortMode.None))Object.Destroy(b.gameObject);yield return null;
            var clean=SceneManager.CreateScene("GeneratedStreetCleanup");SceneManager.SetActiveScene(clean);
            foreach(var name in new[]{ScenePaths.Home,ScenePaths.Stage3StreetSandbox})
            {var scene=SceneManager.GetSceneByName(name);if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);}
        }
        private static IEnumerator Until(Func<bool> predicate)
        {float limit=Time.realtimeSinceStartup+15;while(!predicate()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(limit));yield return null;}}
    }
}
''')
print('Resource/export authoring and generation integration tests added')
