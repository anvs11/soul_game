exec((__import__('pathlib').Path(__file__).parent/'s3_runtime.py').read_text().split("p=root/'Game/Docs/Plans")[0])
edit('Scripts/Editor/Stage3Assets.cs','NewSceneSetup.EmptyScene, OpenSceneMode.Single','NewSceneSetup.EmptyScene, NewSceneMode.Single')
new('Tests/EditMode/StreetModuleTests.cs','''using System;
using System.Collections.Generic;
using Game.Contracts;
using Game.Core;
using Game.Street;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace Game.Tests
{
    public sealed class StreetModuleTests
    {
        [Test] public void RouteCopiesInputAndRejectsInvalidComposition()
        {
            var ids=new[]{"street_a","street_b","street_c","street_a","street_boss"};
            var route=new StreetRoute(ids);ids[0]="bad";Assert.That(route.ModuleIds[0],Is.EqualTo("street_a"));
            Assert.Throws<ArgumentException>(()=>new StreetRoute(ids));
            Assert.Throws<ArgumentException>(()=>new StreetRoute(new[]{"street_boss"}));
        }
        private sealed class Flow : ISceneFlow
        {
            public int Loads;
            public bool TryLoad(string scene,Action<bool,string> done){Loads++;done(true,null);return true;}
        }
        private static CombatSnapshot Snapshot() => new CombatSnapshot(80,100,0,30,100,100,3,8,7,false,false,false);
        [Test] public void StreetProgressesOnceAndRejectsStaleSegmentThenPrefersDeath()
        {
            var flow=new Flow();using(var run=new RunCoordinator(flow))
            {
                run.Begin();run.StartRun(RunRequest.StreetRun(73));string id=run.RunId;
                for(int index=1;index<5;index++)
                {
                    run.CompleteArena(ScenePaths.Stage3StreetSandbox,Snapshot,index);
                    run.CompleteArena(ScenePaths.Stage3StreetSandbox,Snapshot,index);
                    run.ResolvePendingFinish();Assert.That(run.SegmentIndex,Is.EqualTo(index+1));
                    run.CompleteArena(ScenePaths.Stage3StreetSandbox,Snapshot,index);run.ResolvePendingFinish();
                    Assert.That(run.SegmentIndex,Is.EqualTo(index+1));Assert.That(run.LastOutcome,Is.Null);Assert.That(run.RunId,Is.EqualTo(id));
                }
                Assert.That(flow.Loads,Is.EqualTo(6));run.FinishRun(RunOutcome.Victory);run.FinishRun(RunOutcome.Defeat);run.ResolvePendingFinish();
                Assert.That(run.LastOutcome,Is.EqualTo(RunOutcome.Defeat));
            }
        }
        [Test] public void AllModuleCellsMatchPhysicsAndMandatoryPointsAreConnected()
        {
            foreach(string id in new[]{"street_entry","street_a","street_b","street_c","street_rest","street_boss"})
            {
                var d=AssetDatabase.LoadAssetAtPath<StreetModuleDefinition>("Assets/_Game/Data/Stages/Street/"+id+".asset");
                Assert.That(d,Is.Not.Null);Assert.That(d.Walkable.Length,Is.EqualTo(d.Width*d.Height));
                var offset=new Vector2(4000,4000);var instance=UnityEngine.Object.Instantiate(d.Prefab,offset,Quaternion.identity);
                try
                {
                    Physics2D.SyncTransforms();
                    for(int y=0;y<d.Height;y++) for(int x=0;x<d.Width;x++)
                    {
                        var cell=new Vector2Int(x,y);
                        bool free=Physics2D.OverlapCircle(d.CellCenter(cell)+offset,d.ActorClearance,LayerMask.GetMask("World"))==null;
                        Assert.That(d.Walkable[y*d.Width+x],Is.EqualTo(free),id+" "+cell);
                    }
                    var seen=new HashSet<Vector2Int>();var queue=new Queue<Vector2Int>();queue.Enqueue(d.Entry);seen.Add(d.Entry);
                    while(queue.Count>0)
                    {
                        var current=queue.Dequeue();
                        foreach(var delta in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})
                        {
                            var next=current+delta;
                            if(next.x>=0&&next.y>=0&&next.x<d.Width&&next.y<d.Height&&d.Walkable[next.y*d.Width+next.x]&&seen.Add(next))queue.Enqueue(next);
                        }
                    }
                    Assert.That(d.Walkable[d.Entry.y*d.Width+d.Entry.x],Is.True);
                    Assert.That(seen.Contains(d.Exit),Is.True,id+" exit unreachable");
                    foreach(var spawn in d.SpawnCells)Assert.That(seen.Contains(spawn),Is.True,id+" spawn unreachable");
                    if(d.Kind==StreetModuleKind.Boss)
                    {
                        var center=d.CellCenter(d.SpawnCells[0])+offset;
                        Assert.That(Physics2D.OverlapCircle(center,2.02f,LayerMask.GetMask("World")),Is.Null);
                        for(int candidate=0;candidate<24;candidate++)
                        {
                            float angle=(45+(candidate%4)*90+((candidate/4)%3)*30)*Mathf.Deg2Rad;
                            float radius=candidate<12?3:4.5f;
                            var point=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
                            Assert.That(Physics2D.OverlapCircle(point,.45f,LayerMask.GetMask("World")),Is.Null,"Boss initial summon candidate blocked");
                        }
                    }
                }
                finally{UnityEngine.Object.DestroyImmediate(instance);}
            }
        }
    }
}
''')
new('Tests/PlayMode/StreetRunTests.cs','''using System;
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
    public sealed class StreetRunTests
    {
        private GameBootstrap boot;
        [UnitySetUp] public IEnumerator Setup()
        {
            foreach(var old in Object.FindObjectsByType<GameBootstrap>(FindObjectsSortMode.None))Object.Destroy(old.gameObject);
            Time.timeScale=1;yield return null;yield return SceneManager.LoadSceneAsync(ScenePaths.Bootstrap);
            yield return Until(()=> (boot=Object.FindFirstObjectByType<GameBootstrap>())!=null && boot.Coordinator.Phase==RunPhase.Home);
        }
        private static void Kill(ArenaController arena)
        {
            foreach(var target in arena.Combatants)((MonoBehaviour)target).GetComponent<DamageReceiver>().ApplyDamage(new DamagePacket(-1,1000));
        }
        private IEnumerator StartStreet()
        {
            var home=Object.FindFirstObjectByType<HomeScreen>();if(home.IsShowingResult)home.PrimaryButton.onClick.Invoke();
            Assert.That(home.StreetButton,Is.Not.Null);home.StreetButton.onClick.Invoke();home.StreetButton.onClick.Invoke();
            yield return Until(()=>boot.Coordinator.Phase==RunPhase.InArena);
        }
        [UnityTest] public IEnumerator FixedFiveModulesKeepResourcesAndPublishOnlyFinalOutcome()
        {
            yield return StartStreet();string runId=boot.Coordinator.RunId;PlayerCombatFacade oldHero=null;
            for(int index=1;index<=5;index++)
            {
                var arena=Object.FindFirstObjectByType<ArenaController>();var hero=arena.Player;
                Assert.That(boot.Coordinator.SegmentIndex,Is.EqualTo(index));Assert.That(boot.Coordinator.RunId,Is.EqualTo(runId));
                Assert.That(Object.FindFirstObjectByType<StreetSceneLoader>().CurrentModuleId,Is.EqualTo(StreetRoute.Fixed().ModuleIds[index-1]));
                Assert.That(Object.FindObjectsByType<TargetRegistry>(FindObjectsSortMode.None).Length,Is.EqualTo(1));
                if(oldHero!=null)Assert.Fail("Previous hero survived unload");
                if(index==1)
                {
                    hero.GetComponent<DamageReceiver>().ApplyDamage(new DamagePacket(-1,50));
                    hero.GetComponent<WeaponController>().State.RestoreForEncounter(3,7,100,false);
                }
                Assert.That(hero.ReadSnapshot().Health,Is.EqualTo(80));Assert.That(hero.ReadSnapshot().Armor,Is.Zero);
                Assert.That(hero.ReadSnapshot().Magazine,Is.EqualTo(3));Assert.That(hero.ReadSnapshot().ReserveAmmo,Is.EqualTo(7));
                arena.Pause();yield return new WaitForSecondsRealtime(.03f);arena.Resume();Assert.That(Time.timeScale,Is.EqualTo(1));
                Kill(arena);Assert.That(arena.RemainingEnemies,Is.Zero);oldHero=hero;
                if(index<5)
                {
                    arena.TryExit();Assert.That(boot.Coordinator.LastOutcome,Is.Null);
                    hero.transform.position=arena.ExitPosition;Physics2D.SyncTransforms();arena.TryExit();arena.TryExit();
                    yield return Until(()=>boot.Coordinator.Phase==RunPhase.InArena && boot.Coordinator.SegmentIndex==index+1);
                    Assert.That(oldHero==null,Is.True);Assert.That(boot.Coordinator.LastOutcome,Is.Null);
                    Assert.That(Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None),Is.Empty);
                }
                else yield return Until(()=>boot.Coordinator.Phase==RunPhase.Home);
            }
            Assert.That(boot.Coordinator.LastOutcome,Is.EqualTo(RunOutcome.Victory));
            yield return StartStreet();Assert.That(boot.Coordinator.SegmentIndex,Is.EqualTo(1));
            var fresh=Object.FindFirstObjectByType<ArenaController>();Assert.That(fresh.Player.ReadSnapshot().Health,Is.EqualTo(100));
            fresh.Leave();yield return Until(()=>boot.Coordinator.Phase==RunPhase.Home);
        }
        [UnityTest] public IEnumerator DeathAtFirstExitOverridesStreetAdvance()
        {
            yield return StartStreet();var arena=Object.FindFirstObjectByType<ArenaController>();Kill(arena);
            arena.Player.transform.position=arena.ExitPosition;arena.TryExit();
            arena.Player.GetComponent<DamageReceiver>().ApplyDamage(new DamagePacket(-1,1000));arena.Resume();
            yield return Until(()=>boot.Coordinator.Phase==RunPhase.Home);
            Assert.That(boot.Coordinator.LastOutcome,Is.EqualTo(RunOutcome.Defeat));Assert.That(boot.Coordinator.SegmentIndex,Is.EqualTo(1));Assert.That(Time.timeScale,Is.EqualTo(1));
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            Time.timeScale=1;foreach(var old in Object.FindObjectsByType<GameBootstrap>(FindObjectsSortMode.None))Object.Destroy(old.gameObject);yield return null;
            var clean=SceneManager.CreateScene("StreetCleanup");SceneManager.SetActiveScene(clean);
            foreach(string name in new[]{ScenePaths.Home,ScenePaths.Stage3StreetSandbox})
            {var scene=SceneManager.GetSceneByName(name);if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);}
        }
        private static IEnumerator Until(Func<bool> predicate)
        {float limit=Time.realtimeSinceStartup+15;while(!predicate()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(limit));yield return null;}}
    }
}
''')
print('Street behavioral tests written and authoring enum corrected')
