using System;
using Game.Combat;
using Game.Contracts;
using Game.Core;
using Game.Progression;
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class CityEvolutionTests
    {
        [Test]
        public void LegacyBalanceAndBranchesSurviveRestart()
        {
            string dir=Path.Combine(Path.GetDirectoryName(Application.dataPath),"TestResults","Evolution",Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            var old=new JsonSaveRepository.LegacyProfile
            {
                schemaVersion=1, revision=1, confirmedCrystals=300, unlockedIds=new[]{"pistol-city"},
                selectedWeaponId="pistol-city", completedRegionIds=new[]{"city"},activeRun=ActiveRunData.Empty,
                checkpoints=Array.Empty<CheckpointReceipt>(),finishedRuns=Array.Empty<RunReceipt>(),
                homePurchases=Array.Empty<HomePurchaseReceipt>(),integrity=""
            };
            using var sha=System.Security.Cryptography.SHA256.Create();
            old.integrity=Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(old))));
            File.WriteAllText(Path.Combine(dir,"profile-a.json"),JsonUtility.ToJson(old,true));
            var repo=new JsonSaveRepository(dir);
            var loaded=repo.Load().Profile;
            Assert.AreEqual(0,loaded.components);
            Assert.AreEqual("pistol-city",loaded.selectedWeaponId);
            var session=new CityProgressionSession(()=>0,repo);
            const CityFamily id=CityFamily.Knife;
            Assert.AreEqual(ProgressionFailure.InsufficientComponents,session.Develop(new(null,"empty"),id,CityTier.II).Failure);
            loaded.revision++;
            loaded.components=13;
            Assert.AreEqual(SaveWriteStatus.Saved,repo.TryCommit(1,loaded));
            session=new CityProgressionSession(()=>0,repo);
            Assert.AreEqual(ProgressionFailure.RegionLocked,session.Develop(new(null,"early"),id,CityTier.A).Failure);
            foreach(var tier in new[]{CityTier.II,CityTier.A,CityTier.B})
            {
                var key=new ProgressionCommandKey(null,tier.ToString());
                Assert.AreEqual(ProgressionStatus.Applied,session.Develop(key,id,tier).Status);
                Assert.AreEqual(ProgressionStatus.Replayed,session.Develop(key,id,tier).Status);
            }
            Assert.AreEqual(CityTier.A,session.Level(id));
            session.Develop(new(null,"switch"),id,CityTier.B,true);
            session=new CityProgressionSession(()=>0,repo);
            Assert.AreEqual(CityTier.B,session.Level(id));
            Assert.IsTrue(session.Owns(id,CityTier.A));
            Assert.AreEqual(0,session.Components);
            Assert.AreEqual(0,session.Snapshot.Profile.ConfirmedCrystals);
        }

        [Test]
        public void ComponentsFollowSettlementAndSurviveDefeat()
        {
            var s=new CityProgressionSession(()=>0);
            var points=Array.Empty<ProgressionTransitionPoint>();
            int total=0;
            foreach(string run in new[]{"practice","defeat","complete"})
            {
                ProgressionCommandKey Key(string action)=>new(run,action);
                void Applied(ProgressionResult result)=>Assert.AreEqual(ProgressionStatus.Applied,result.Status,result.Failure.ToString());
                Applied(s.StartRun(Key("start"),17,points,run!="practice"));
                Assert.AreEqual(ProgressionFailure.WrongPhase,
                    s.Develop(new(null,"blocked-"+run),CityFamily.Knife,CityTier.II).Failure);
                int count=run=="complete"?15:3;
                for(int i=0;i<count;i++)
                {
                    string stage=CityEconomy.FullRoute[i];
                    if(i>0)Applied(s.EnterStage(Key("enter-"+i),stage));
                    Applied(s.ClearCheckpoint(Key("mixed-"+i),new ProgressionCheckpoint(stage,"combat_a",i*2)));
                    Assert.AreEqual(total,s.Components);
                    var end=new ProgressionCheckpoint(stage,"elite",i*2+1);
                    Applied(s.ClearCheckpoint(Key("clear-"+i),end));
                    if(run!="practice")total+=i%5==2?1:i%5==4?2:0;
                    Assert.AreEqual(ProgressionStatus.Replayed,s.ClearCheckpoint(Key("repeat-"+i),end).Status);
                    Assert.AreEqual(total,s.Components);
                }
                Applied(s.FinishRun(Key("finish"),run=="complete"?RunOutcome.Victory:RunOutcome.Defeat));
                Assert.AreEqual(total,s.Components);
            }
            Assert.AreEqual(10,total);
            Assert.AreEqual(ProgressionStatus.Applied,s.SewerParts("complete").Status);
            Assert.AreEqual(ProgressionStatus.Replayed,s.SewerParts("complete").Status);
            Assert.AreEqual(12,s.Components);
        }

        [Test]
        public void Matrix()
        {
            float[] baseline={15,13,42,10,8,23,10,7,12};
            float[] intervals={.4f,.22f,1.05f,.25f,.11f,.48f,.14f,.85f,.25f};
            float[] reload={0,0,0,.9f,1.15f,1.25f,1.5f,1.45f,.38f};
            foreach(CityFamily id in Enum.GetValues(typeof(CityFamily)))
            {
                var one=new CityStats(id,CityTier.I);
                var two=new CityStats(id,CityTier.II);
                Assert.AreEqual(baseline[(int)id],one.Damage);
                Assert.AreEqual(intervals[(int)id],two.Interval);
                Assert.AreEqual(reload[(int)id],two.Reload);
                foreach(CityTier tier in Enum.GetValues(typeof(CityTier)))
                {
                    var value=new CityStats(id,tier);
                    var toxin=new CityStats(id,tier,CityModule.Toxic);
                    Assert.AreEqual(value.Damage*((int)id>=3?.8f:1),toxin.Direct(),.001f);
                    Assert.Greater(value.Interval,0);
                }
            }
            CityStats A(CityFamily f)=>new(f,CityTier.A);
            CityStats B(CityFamily f)=>new(f,CityTier.B);
            Assert.AreEqual(10,A(CityFamily.Knife).Cost);
            Assert.AreEqual(18,B(CityFamily.Knife).Damage);
            Assert.AreEqual(.43f,A(CityFamily.Katana).FinishInterval);
            Assert.AreEqual(32,B(CityFamily.Katana).Finish);
            Assert.AreEqual(.75f,A(CityFamily.Hammer).Stun);
            Assert.AreEqual(50,B(CityFamily.Hammer).Damage);
            Assert.AreEqual(12,A(CityFamily.Pistol).Damage);
            Assert.AreEqual(.2f,B(CityFamily.Pistol).Interval);
            Assert.AreEqual(14,new CityStats(CityFamily.Pistol,CityTier.A,city:true).Damage);
            Assert.AreEqual(.24f,new CityStats(CityFamily.Pistol,CityTier.B,city:true).Interval);
            Assert.AreEqual(24,A(CityFamily.SubmachineGun).Capacity);
            Assert.AreEqual(9,B(CityFamily.SubmachineGun).Damage);
            Assert.AreEqual(26,A(CityFamily.Carbine).Damage);
            Assert.AreEqual(.4f,B(CityFamily.Carbine).Interval);
            Assert.AreEqual(36,A(CityFamily.Rifle).Capacity);
            Assert.AreEqual(2,B(CityFamily.Rifle).Spread);
            Assert.AreEqual(8,A(CityFamily.Shotgun).Capacity);
            Assert.AreEqual(5,B(CityFamily.Shotgun).Spread);
            Assert.AreEqual(.6f,A(CityFamily.Bow).Charge);
            Assert.AreEqual(42,B(CityFamily.Bow).Direct(1));
            Assert.AreEqual(51,new CityStats(CityFamily.Bow,CityTier.B,CityModule.Handling).Direct(1));
        }

        [Test]
        public void CityPolish_MetricsJsonRoundTrip()
        {
            var collector = new Game.StreetMap.CityCombatMetricsCollector(17, "1-5", "elite", "automatedDiagnostic", 1, true, 1f);
            collector.Spawn("enemy-a", 2f);
            collector.Kill("enemy-a", 4f);
            string json = collector.Complete(6f, "Complete", 7, 3, 0);
            var record = JsonUtility.FromJson<Game.StreetMap.CityCombatMetricsCollector.RoomRecord>(json);
            Assert.AreEqual("1-5",record.segment);
            Assert.AreEqual("elite",record.room);
            Assert.AreEqual(17, record.seed);
            Assert.AreEqual("automatedDiagnostic", record.scenarioKind);
            Assert.AreEqual(5f, record.roomSeconds);
            Assert.AreEqual(5f, record.bossFightSeconds);
            Assert.AreEqual(2f, record.enemyKillSeconds[0]);
            Assert.AreEqual(3, record.ammoSpent);
            Assert.AreEqual(7, record.damageTaken);
            Assert.AreEqual(0, record.deaths);
        }
    }
}
