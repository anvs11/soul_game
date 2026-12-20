using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Actors;
using Game.AI;
using Game.Combat;
using Game.Core;
using Game.Diagnostics;
using Game.Encounters;
using Game.StreetMap;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed partial class FixedStreetMapPlayTests
    {
        [System.Serializable]
        private sealed class SpecializationSample
        {
            public string scenarioKind="automatedDiagnostic", weapon, tier, specialization, module;
            public int magazine, reserve, restoredMagazine, restoredReserve;
            public float stun, measuredStun;
        }

        [UnityTest]
        public IEnumerator CityPolish_Specializations()
        {
            yield return StartVisualPreview("Арсенал и прыгун",17);
            var hero=Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var w=hero.GetComponent<WeaponController>();
            var root=Path.Combine(CityVisualDiagnostics.ResultsRoot(),"metrics",CityVisualDiagnostics.RunId,"specializations");
            Directory.CreateDirectory(root);
            void Record(SpecializationSample sample,CityTier tier)
            {
                sample.tier=tier==CityTier.I?"I":"III";
                sample.specialization=tier==CityTier.I?"none":tier.ToString();
                sample.module=w.Effective.Module.ToString();
                File.WriteAllText(Path.Combine(root,$"{sample.weapon}-{tier}-{sample.module}.json"),JsonUtility.ToJson(sample,true));
            }
            w.Module=CityModule.Standard;
            w.State.SetSelected(true);
            foreach(var (family,standard,extended,reserve) in new[]{
                (CityFirearm.SubmachineGun,18,24,24),(CityFirearm.Rifle,30,36,15),(CityFirearm.Shotgun,6,8,6)})
            foreach(var tier in new[]{CityTier.I,CityTier.A})
            {
                w.Loadout=new CityLoadout(_=>tier);
                w.EquipCityFirearm(family,false);
                var sample=new SpecializationSample{weapon=family.ToString(),magazine=w.State.Magazine,reserve=w.State.ReserveAmmo};
                Assert.AreEqual(tier==CityTier.I?standard:extended,sample.magazine);
                Assert.AreEqual(reserve,sample.reserve);
                int previous=tier==CityTier.I?extended:standard;
                w.EquipCityFirearm(family,false,previous,3);
                sample.restoredMagazine=w.State.Magazine;
                sample.restoredReserve=w.State.ReserveAmmo;
                Assert.AreEqual(Mathf.Min(previous,sample.magazine),sample.restoredMagazine);
                Assert.AreEqual(previous+3,sample.restoredMagazine+sample.restoredReserve);
                Record(sample,tier);
            }
            w.SetBlade(CityBlade.Hammer);
            w.State.SetSelected(false);
            var target=new GameObject("Stun test");
            var old=Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime=.02f;
                target.SetActive(false);
                target.transform.position=new Vector3(-125,0);
                target.AddComponent<CircleCollider2D>();
                target.AddComponent<DamageReceiver>().Configure(500,0,0);
                var senses=target.AddComponent<EnemyPerception>();
                target.SetActive(true);
                Physics2D.SyncTransforms();
                var blade=MeleeWeaponDefinition.For(CityBlade.Hammer);
                foreach(var tier in new[]{CityTier.I,CityTier.A})
                foreach(var module in new[]{CityModule.Standard,CityModule.Handling})
                {
                    w.Loadout=new CityLoadout(_=>tier);
                    w.Module=module;
                    var stats=w.Effective;
                    Assert.AreEqual(module==CityModule.Handling?.85f:tier==CityTier.A?.75f:.55f,stats.Stun);
                    float start=Time.time;
                    hero.GetComponent<MeleeAttack>().Swing((Vector2)target.transform.position-Vector2.right,
                        Vector2.right,1,CombatFaction.Neutral,~0,Time.frameCount,stats.Damage,blade.Range,blade.Arc,stats.Stun);
                    Assert.IsTrue(senses.Stunned);
                    for(int i=0;i<60 && senses.Stunned;i++)yield return null;
                    Assert.IsFalse(senses.Stunned);
                    float elapsed=Time.time-start;
                    Assert.That(elapsed,Is.InRange(stats.Stun-.001f,stats.Stun+.025f));
                    Record(new SpecializationSample{weapon="Hammer",stun=stats.Stun,measuredStun=elapsed},tier);
                }
            }
            finally {Time.captureDeltaTime=old;Object.Destroy(target);}
        }

        [UnityTest]
        public IEnumerator CityPolish_RoomMetrics([Values(0,17,42)] int seed)
        {
            var run=boot.Coordinator;
            var plan=new EncounterPlanner().Generate(new EncounterRequest(seed,1,1,StreetMapCatalog.Create())).Plan;
            run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            run.StartRun(RunRequest.Stage5City(plan,true,useCityLayoutVariants:true));
            yield return Until(()=>run.Phase==RunPhase.InArena);
            var map=Object.FindFirstObjectByType<StreetMapScreen>();
            var report=map.GetComponent<CityCombatReport>();
            report.ScenarioKind="automatedDiagnostic";
            var hero=map.Player;
            var w=hero.GetComponent<WeaponController>();
            Assert.IsFalse(w.CityBossPractice);
            Assert.NotNull(w.Loadout);
            Assert.AreEqual(CityFamily.Pistol,w.ActiveFamily);
            var input=SetSewerTestInput(hero);
            var room=map.Rooms[0];
            var old=Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime=.02f;
                Park(hero.GetComponent<Rigidbody2D>(),map.MapRooms[1].Center);
                yield return Until(()=>room.State.AliveCount==room.State.Plan.Waves[0].Spawns.Count);
                input.Attack=true;
                for(int frame=0;frame<150 && report.LastMetricsFile==null;frame++)
                    yield return null;
                input.Attack=false;
                report.SaveMetrics("sample-150-frames");
                Assert.IsTrue(File.Exists(report.LastMetricsFile));
                var data=JsonUtility.FromJson<CityCombatMetricsCollector.RoomRecord>(File.ReadAllText(report.LastMetricsFile));
                Assert.AreEqual(seed,data.seed);
                Assert.AreEqual("automatedDiagnostic",data.scenarioKind);
                Assert.AreEqual("combat_a",data.room);
                Assert.AreEqual("1-1",data.segment);
                Assert.AreEqual("Pistol",data.weapon);
                Assert.AreEqual("I",data.tier);
                Assert.Greater(data.roomSeconds,0);
                Assert.Greater(data.ammoSpent,0);
                Assert.AreEqual(data.ammoSpent,data.hits+data.misses+data.inFlight);
                Assert.AreEqual(data.enemyIds.Count,data.enemyKillSeconds.Count);
                Assert.AreEqual(-1f,data.bossFightSeconds);
            }
            finally {input.Attack=false;Time.captureDeltaTime=old;}
            map.Leave();
            yield return Until(()=>run.Phase==RunPhase.Home);
        }

        [UnityTest]
        public IEnumerator CityPolish_CaptureSequencesAreReproducibleAtOneAndHalfSpeed()
        {
            yield return StartVisualPreview("Арсенал и прыгун", 17);
            var hero = Object.FindFirstObjectByType<StreetMapScreen>().Player;
            var input = SetSewerTestInput(hero);
            float oldDelta = Time.captureDeltaTime, oldScale = Time.timeScale;
            try
            {
                Time.timeScale = 1;
                Vector2 origin = hero.transform.position;
                int[] counts = { 24, 48 };
                float[] deltas = { .05f, .025f };
                string[] variants = { "1x", "0.5x" };
                var durations = new float[2];
                var steps = new float[2];
                string test = TestContext.CurrentContext.Test.Name;
                for (int v = 0; v < 2; v++)
                {
                    CityVisualDiagnostics.ScaleVariant = variants[v];
                    MovePlayer(hero, origin);
                    input.Move = Vector2.zero;
                    input.Attack = false;
                    input.Switch = false;
                    Time.captureDeltaTime = deltas[v];
                    float start = Time.time;
                    for (int i = 0; i < counts[v]; i++)
                    {
                        input.Move = (i % 16) < 8 ? Vector2.right : Vector2.up;
                        yield return null;
                        CaptureCity(origin + new Vector2(.2f, 1.2f), "seq-" + i.ToString("D4"), 2.6f, 480);
                    }
                    input.Move = Vector2.zero;
                    durations[v] = Time.time - start;
                    string dir = CityVisualDiagnostics.CaptureDirectory("seq", variants[v], test);
                    string[] files = Directory.GetFiles(dir, "*.png");
                    Assert.That(files.Length, Is.EqualTo(counts[v]));
                    var first = JsonUtility.FromJson<CityVisualDiagnostics.CaptureMetadata>(
                        File.ReadAllText(Path.Combine(dir, "seq-0000.json")));
                    var second = JsonUtility.FromJson<CityVisualDiagnostics.CaptureMetadata>(
                        File.ReadAllText(Path.Combine(dir, "seq-0001.json")));
                    Assert.That(first.scaleVariant, Is.EqualTo(variants[v]));
                    Assert.That(first.seed, Is.EqualTo(17));
                    Assert.That(first.imageWidth, Is.EqualTo(480));
                    Assert.That(first.imageHeight, Is.EqualTo(270));
                    Assert.That(first.test, Is.EqualTo(test));
                    steps[v] = second.frameTime - first.frameTime;
                    Assert.That(steps[v], Is.EqualTo(deltas[v]).Within(deltas[v] * .25f));
                    string error;
                    Assert.IsTrue(CityVisualDiagnostics.ValidateGalleryLinks(dir, out error), error);
                }
                Assert.That(durations[0], Is.EqualTo(durations[1]).Within(.25f));
                Assert.That(steps[1], Is.EqualTo(steps[0] * .5f).Within(steps[0] * .15f));
                string dir1x = CityVisualDiagnostics.CaptureDirectory("seq", "1x", test);
                string dirHalf = CityVisualDiagnostics.CaptureDirectory("seq", "0.5x", test);
                Assert.That(dir1x, Is.Not.EqualTo(dirHalf));
                string videoMessage;
                bool encoded = CityVisualDiagnostics.TryEncodeVideo(dir1x, "seq-", "sequence-1x.mp4", 20, out videoMessage);
                Assert.That(encoded || !string.IsNullOrEmpty(videoMessage), Is.True);
                File.WriteAllText(Path.Combine(dir1x, "video-status.txt"), videoMessage);
                CityVisualDiagnostics.BuildGalleryTree();
                var report = CityVisualDiagnostics.ValidateGalleryTree();
                Assert.That(report.Ok, Is.True, report.error);
                Assert.That(report.images, Is.GreaterThanOrEqualTo(72));
            }
            finally
            {
                input.Move = Vector2.zero;
                input.Attack = false;
                Time.captureDeltaTime = oldDelta;
                Time.timeScale = oldScale;
                CityVisualDiagnostics.ScaleVariant = "1x";
            }
        }

        [UnityTest]
        public IEnumerator CityPolish_HandsCoverNineFamiliesDirectionsAndActions()
        {
            yield return StartVisualPreview("Арсенал и прыгун", 17);
            var map = Object.FindFirstObjectByType<StreetMapScreen>();
            var hero = map.Player;
            var input = SetSewerTestInput(hero);
            var controller = hero.GetComponent<WeaponController>();
            var figure = hero.GetComponent<CityCombatFigure>();
            var dodge = hero.GetComponent<PlayerDodgeController>();
            var receiver = hero.GetComponent<DamageReceiver>();
            Vector2[] dirs =
            {
                Vector2.right, new Vector2(1, 1).normalized, Vector2.up, new Vector2(-1, 1).normalized,
                Vector2.left, new Vector2(-1, -1).normalized, Vector2.down, new Vector2(1, -1).normalized
            };
            float oldDelta = Time.captureDeltaTime, oldScale = Time.timeScale;
            Vector2 origin = hero.transform.position;
            string test = TestContext.CurrentContext.Test.Name;
            bool bootWasEnabled = boot.enabled;
            try
            {
                Time.timeScale = 1;
                Time.captureDeltaTime = .05f;
                for (int id = 0; id < 9; id++)
                {
                    bool blade = id < 3;
                    var family = (CityFamily)id;
                    var expectedGrip = CityHandPose.GripFor(family);
                    int resets = figure.Hands.ResetCount;
                    if (blade) controller.SetBlade((CityBlade)id);
                    else controller.EquipCityFirearm((CityFirearm)(id - 3), false, 1, 6);
                    controller.State.RestoreForEncounter(1, 6, 100, blade);
                    Assert.That(controller.ActiveFamily, Is.EqualTo(family));
                    Assert.That(controller.CurrentGrip, Is.EqualTo(expectedGrip));
                    Assert.That(figure.Hands.ResetCount, Is.GreaterThan(resets), "Family switch must reset hand pose.");
                    Assert.That(figure.Hands.Action, Is.EqualTo(CityHandAction.Switching));
                    Assert.That(figure.Hands.Visible, Is.False);
                    controller.DiagnosticAim = Vector2.right;
                    input.Move = Vector2.zero;
                    input.Attack = input.Switch = input.Dodge = false;
                    MovePlayer(hero, origin);
                    yield return null;
                    figure.ApplyPoseNow();

                    bool support = CityHandPose.UsesSupportHand(expectedGrip);
                    for (int d = 0; d < dirs.Length; d++)
                    {
                        Vector2 dir = dirs[d];
                        controller.DiagnosticAim = dir;
                        input.Move = Vector2.zero;
                        input.Attack = input.Switch = input.Dodge = false;
                        yield return null;
                        figure.ApplyPoseNow();
                        var hands = figure.Hands;
                        var tool = figure.Tool;
                        Assert.That(hands.Visible, Is.True, $"Hidden hands: {family} d{d}");
                        Assert.That(hands.Grip, Is.EqualTo(expectedGrip), $"Wrong grip: {family} d{d}");
                        Assert.That(hands.HasSupport, Is.EqualTo(support), $"Wrong support hand: {family} d{d}");
                        Assert.That(Vector2.Dot(hands.Aim, dir), Is.GreaterThan(.999f), $"Aim mismatch: {family} d{d}");
                        Assert.That(tool.flipY, Is.EqualTo(dir.x < 0), $"Weapon flip mismatch: {family} d{d}");
                        Assert.That(hands.MainHand.flipX, Is.EqualTo(dir.x < 0), $"Hand flip mismatch: {family} d{d}");
                        Assert.That(hands.SupportHand.flipX, Is.EqualTo(dir.x < 0));
                        Assert.That(hands.MainHand.sortingLayerID, Is.EqualTo(tool.sortingLayerID));
                        Assert.That(hands.SupportHand.sortingLayerID, Is.EqualTo(tool.sortingLayerID));
                        Assert.That(hands.MainHand.sortingOrder, Is.EqualTo(tool.sortingOrder + 1));
                        Assert.That(hands.SupportHand.sortingOrder, Is.EqualTo(tool.sortingOrder + 1));
                        AssertFinite(hands.ShoulderAnchor, "shoulder anchor");
                        AssertFinite(hands.SupportAnchor, "support anchor");
                        AssertFinite(hands.MainWrist, "main wrist");
                        AssertFinite(hands.Elbow, "elbow");
                        AssertFinite(hands.Muzzle, "muzzle");
                        Assert.That(Vector2.Distance(hands.MainWrist, hands.Elbow), Is.LessThan(1.05f));
                        if(id==3 && dir.y>.65f)
                            Assert.That(Mathf.Abs(hands.Muzzle.x)>.48f || hands.Muzzle.y>1.3f,
                                "Pistol muzzle hidden behind the head");
                        AssertFinite(hands.SupportWrist, "support wrist");
                        Vector3 itemPos = tool.transform.localPosition;
                        Assert.That(Vector2.Dot(hands.ShoulderAnchor - (Vector2)itemPos, dir), Is.LessThan(0f),
                            $"Shoulder must sit behind the weapon: {family} d{d}");
                        if (support)
                        {
                            float mainAlong = Vector2.Dot(hands.MainWrist - (Vector2)itemPos, dir);
                            float supportAlong = Vector2.Dot(hands.SupportWrist - (Vector2)itemPos, dir);
                            if (expectedGrip == CityGrip.BowDraw)
                                Assert.That(supportAlong, Is.LessThan(mainAlong), "Bow string hand must draw behind the grip.");
                            else
                                Assert.That(supportAlong, Is.GreaterThan(mainAlong), "Support hand must sit forward of the main grip.");
                        }
                        CaptureCity(hero.transform.position + Vector3.up * .2f, $"item-{id}-grip-d{d}", 1.85f, 640);
                    }

                    // Moving while retaining the chosen aim and grip.
                    controller.DiagnosticAim = Vector2.right;
                    input.Move = Vector2.zero;
                    input.Attack = input.Switch = input.Dodge = false;
                    MovePlayer(hero, origin);
                    yield return null;
                    yield return null;
                    figure.ApplyPoseNow();
                    input.Move = Vector2.right;
                    yield return null;
                    yield return new WaitForFixedUpdate();
                    yield return null;
                    figure.ApplyPoseNow();
                    Assert.That(Vector2.Distance(hero.transform.position, origin), Is.GreaterThan(.0001f), "Training hero must move.");
                    Assert.That(figure.Hands.Action, Is.EqualTo(CityHandAction.Moving), $"Moving pose: {family}");
                    Assert.That(Vector2.Dot(figure.Hands.Aim, Vector2.right), Is.GreaterThan(.999f));
                    CaptureCity(hero.transform.position + Vector3.up * .2f, $"item-{id}-action-moving", 1.85f, 640);
                    input.Move = Vector2.zero;
                    yield return null;

                    // Attack / draw / melee.
                    controller.DiagnosticAim = Vector2.right;
                    controller.State.RestoreForEncounter(1, 6, 100, blade);
                    input.Switch = input.Dodge = false;
                    input.Attack = true;
                    yield return null;
                    figure.ApplyPoseNow();
                    var attackHands = figure.Hands;
                    if (blade)
                    {
                        Assert.That(attackHands.Action, Is.EqualTo(CityHandAction.Melee), $"Melee pose: {family}");
                        Assert.That(attackHands.Recoil01, Is.EqualTo(0f));
                    }
                    else if (family == CityFamily.Bow)
                    {
                        Assert.That(attackHands.Action, Is.EqualTo(CityHandAction.BowDraw), "Bow draw pose");
                        float firstDraw = controller.DrawStrength;
                        Assert.That(firstDraw, Is.GreaterThan(0f));
                        Vector2 firstSupport = attackHands.SupportWrist;
                        yield return null;
                        yield return null;
                        figure.ApplyPoseNow();
                        Assert.That(controller.DrawStrength, Is.GreaterThan(firstDraw), "Bow tension must grow while held.");
                        Assert.That(attackHands.Action, Is.EqualTo(CityHandAction.BowDraw));
                        Assert.That(Vector2.Distance(attackHands.SupportWrist, firstSupport), Is.GreaterThan(.0001f),
                            "Bow support hand must move with draw strength.");
                        Assert.That(attackHands.HasSupport, Is.True);
                        CaptureCity(hero.transform.position + Vector3.up * .2f, $"item-{id}-action-bowdraw", 1.85f, 640);
                    }
                    else
                    {
                        Assert.That(attackHands.Action, Is.EqualTo(CityHandAction.Firing), $"Firing pose: {family}");
                        Assert.That(attackHands.Recoil01, Is.GreaterThan(.01f), $"Recoil must sync into hands: {family}");
                    }
                    CaptureCity(hero.transform.position + Vector3.up * .2f, $"item-{id}-action-attack", 1.85f, 640);
                    input.Attack = false;
                    yield return null;
                    if (family == CityFamily.Bow)
                        Assert.That(controller.State.Magazine, Is.EqualTo(0), "Releasing draw must fire the arrow.");

                    // Weapon selection toggle resets into the new grip without hiding hands.
                    controller.State.RestoreForEncounter(1, 6, 100, blade);
                    yield return null;
                    int beforeSwitch = figure.Hands.ResetCount;
                    bool selectedBefore = controller.State.Selected;
                    input.Switch = true;
                    yield return null;
                    input.Switch = false;
                    figure.ApplyPoseNow();
                    Assert.That(figure.Hands.ResetCount, Is.GreaterThan(beforeSwitch), $"Switch must clear contact pose: {family}");
                    Assert.That(controller.State.Selected, Is.Not.EqualTo(selectedBefore));
                    Assert.That(figure.Hands.Action, Is.Not.EqualTo(CityHandAction.Switching));
                    Assert.That(figure.Hands.Visible, Is.True);
                    Assert.That(figure.Hands.Grip, Is.EqualTo(CityHandPose.GripFor(controller.ActiveFamily)));
                    CaptureCity(hero.transform.position + Vector3.up * .2f, $"item-{id}-action-switch", 1.85f, 640);
                    yield return null;

                    // Reload dip keeps the support hand on the weapon; the pistol gets a support hand while reloading.
                    if (!blade)
                    {
                        controller.DiagnosticAim = Vector2.right;
                        controller.State.RestoreForEncounter(0, 6, 100, false);
                        input.Attack = input.Switch = input.Dodge = false;
                        input.Move = Vector2.zero;
                        yield return null;
                        figure.ApplyPoseNow();
                        Assert.That(controller.State.IsReloading, Is.True, $"Reload must start empty: {family}");
                        Assert.That(figure.Hands.Action, Is.EqualTo(CityHandAction.Reloading), $"Reload pose: {family}");
                        Assert.That(figure.Hands.HasSupport, Is.True, $"Reload support: {family}");
                        Assert.That(figure.Hands.Recoil01, Is.EqualTo(0f));
                        CaptureCity(hero.transform.position + Vector3.up * .2f, $"item-{id}-action-reload", 1.85f, 640);
                        controller.State.SetSelected(false);
                        yield return null;
                    }

                    // Dodge hides the tool and clears the hand pose; it must return after the roll.
                    controller.State.RestoreForEncounter(1, 6, 100, blade);
                    controller.DiagnosticAim = Vector2.right;
                    input.Move = Vector2.zero;
                    input.Attack = input.Switch = input.Dodge = false;
                    MovePlayer(hero, origin);
                    yield return null;
                    yield return null;
                    figure.ApplyPoseNow();
                    dodge.ResetForEncounter();
                    input.Move = Vector2.right;
                    input.Dodge = true;
                    yield return null;
                    input.Dodge = false;
                    input.Move = Vector2.zero;
                    figure.ApplyPoseNow();
                    Assert.That(dodge.IsDodging, Is.True, $"Dodge did not start: {family}");
                    Assert.That(figure.Hands.Action, Is.EqualTo(CityHandAction.Dodging), $"Dodge pose: {family}");
                    Assert.That(figure.Hands.Visible, Is.False);
                    Assert.That(figure.Tool.enabled, Is.False);
                    CaptureCity(hero.transform.position + Vector3.up * .2f, $"item-{id}-action-dodge", 1.85f, 640);
                    yield return Until(() => !dodge.IsDodging);
                    yield return null;
                    figure.ApplyPoseNow();
                    Assert.That(figure.Hands.Visible, Is.True, $"Hands must return after dodge: {family}");

                    string error;
                    string directory = CityVisualDiagnostics.CaptureDirectory("item-" + id, "1x", test);
                    Assert.IsTrue(CityVisualDiagnostics.ValidateGalleryLinks(directory, out error), error);
                }

                // Lethal damage keeps the figure visible but hides tool and hands in the Dead pose.
                controller.DiagnosticAim = Vector2.right;
                controller.State.RestoreForEncounter(1, 6, 100, false);
                controller.EquipCityFirearm(CityFirearm.Pistol, false, 1, 6);
                input.Move = Vector2.zero;
                input.Attack = input.Switch = input.Dodge = false;
                yield return null;
                yield return null;
                figure.ApplyPoseNow();
                boot.enabled = false;
                receiver.ApplyDamage(new DamagePacket(-1, 9999, protectionSecondsOverride: 0));
                yield return null;
                figure.ApplyPoseNow();
                Assert.That(receiver.IsDead, Is.True);
                Assert.That(figure.Hands.Action, Is.EqualTo(CityHandAction.Dead));
                Assert.That(figure.Hands.Visible, Is.False);
                Assert.That(figure.Tool.enabled, Is.False);
                Assert.That(figure.Hands.MainHand.enabled, Is.False);
                Assert.That(figure.Hands.SupportHand.enabled, Is.False);
                Assert.That(figure.Hands.Recoil01, Is.EqualTo(0f));
                CaptureCity(hero.transform.position + Vector3.up * .2f, "item-0-action-dead", 1.85f, 640);
            }
            finally
            {
                boot.enabled = bootWasEnabled;
                controller.DiagnosticAim = null;
                input.Move = Vector2.zero;
                input.Attack = input.Switch = input.Dodge = false;
                Time.captureDeltaTime = oldDelta;
                Time.timeScale = oldScale;
                CityVisualDiagnostics.ScaleVariant = "1x";
            }
        }

        // ---- POLISH-03: oriented broadside staple for the Clerk ----

        private static GameObject NewOrientedTemplate()
        {
            var template = new GameObject("Polish oriented staple template");
            template.SetActive(false);
            template.AddComponent<Projectile>();
            return template;
        }

        private static ProjectilePool NewOrientedPool(GameObject template, int capacity)
        {
            var host = new GameObject("Polish oriented staple pool");
            var pool = host.AddComponent<ProjectilePool>();
            pool.Configure(template.GetComponent<Projectile>(), capacity);
            return pool;
        }

        private static DamageReceiver NewStapleTarget(Vector2 position, out GameObject body)
        {
            body = new GameObject("Polish staple target");
            body.SetActive(false);
            body.transform.position = position;
            body.AddComponent<ActorIdentity>();
            body.AddComponent<CircleCollider2D>().radius = .05f;
            var receiver = body.AddComponent<DamageReceiver>();
            receiver.Configure(100, 0, 0);
            body.SetActive(true);
            Physics2D.SyncTransforms();
            return receiver;
        }

        private static LayerMask StapleMask => (1 << 0) | LayerMask.GetMask("World");

        private static ProjectileSpawnRequest CircularStaple(Vector2 position, Vector2 direction, LayerMask mask, int owner)
            => new ProjectileSpawnRequest(position, direction, 12, 1.5f, .24f, mask, owner,
                CombatFaction.Enemy, new DamagePacket(owner, 5));

        private static void DestroyPolishObjects(params GameObject[] bodies)
        {
            foreach (var body in bodies) if (body != null) Object.Destroy(body);
        }

        [UnityTest]
        public IEnumerator CityPolish_OrientedStapleCatchesBroadsideEdgeThatCircularCastMisses()
        {
            Vector2 origin = new Vector2(500, 500);
            var template = NewOrientedTemplate();
            var pool = NewOrientedPool(template, 4);
            GameObject body = null;
            try
            {
                // Lateral offset .32 sits between the old circular radius (.24) and the
                // new half broadside width (.40): the edge of the rectangle must catch it.
                var receiver = NewStapleTarget(origin + new Vector2(2, .32f), out body);
                Assert.IsTrue(pool.TrySpawn(CityDistrictEnemy.StapleRequest(origin, Vector2.right, StapleMask, 7)));
                yield return new WaitForSeconds(.6f);
                Assert.That(receiver.Health, Is.EqualTo(95f),
                    "the broadside edge must catch a target the circular radius cannot reach.");
                Assert.That(pool.ActiveCount, Is.Zero, "the staple must end its flight on the hit.");
                Object.Destroy(body);
                body = null;
                Physics2D.SyncTransforms();

                receiver = NewStapleTarget(origin + new Vector2(2, .32f), out body);
                Assert.IsTrue(pool.TrySpawn(CircularStaple(origin, Vector2.right, StapleMask, 7)));
                yield return new WaitForSeconds(.6f);
                Assert.That(receiver.Health, Is.EqualTo(100f),
                    "the untouched circular path must keep missing the same lateral offset.");
                Assert.That(pool.ActiveCount, Is.EqualTo(1), "the circular staple must fly past, still in flight.");
            }
            finally
            {
                DestroyPolishObjects(body, template, pool.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator CityPolish_OrientedStapleMissesTargetsBesideItsWidth()
        {
            Vector2 origin = new Vector2(500, 600);
            var template = NewOrientedTemplate();
            var pool = NewOrientedPool(template, 4);
            GameObject body = null;
            try
            {
                // Offset .50 clears the half width (.40) plus the target radius (.05).
                var receiver = NewStapleTarget(origin + new Vector2(2, .50f), out body);
                Assert.IsTrue(pool.TrySpawn(CityDistrictEnemy.StapleRequest(origin, Vector2.right, StapleMask, 7)));
                yield return new WaitForSeconds(.6f);
                Assert.That(receiver.Health, Is.EqualTo(100f), "nothing outside the broadside width may be hit.");
                Assert.That(pool.ActiveCount, Is.EqualTo(1), "the staple must fly past an out-of-width target.");
            }
            finally
            {
                DestroyPolishObjects(body, template, pool.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator CityPolish_OrientedStapleStopsAtWorldWallBeforeTargetsBehindIt()
        {
            Vector2 origin = new Vector2(500, 700);
            var template = NewOrientedTemplate();
            var pool = NewOrientedPool(template, 4);
            GameObject body = null, wall = null;
            try
            {
                wall = new GameObject("Polish staple wall");
                wall.layer = LayerMask.NameToLayer("World");
                wall.transform.position = origin + Vector2.right;
                wall.AddComponent<BoxCollider2D>().size = new Vector2(.5f, 4f);
                var receiver = NewStapleTarget(origin + new Vector2(2, 0), out body);
                Physics2D.SyncTransforms();
                Assert.IsTrue(pool.TrySpawn(CityDistrictEnemy.StapleRequest(origin, Vector2.right, StapleMask, 7)));
                yield return new WaitForSeconds(.6f);
                Assert.That(receiver.Health, Is.EqualTo(100f), "the staple must not reach targets behind the wall.");
                Assert.That(pool.ActiveCount, Is.Zero,
                    "the oriented sweep must end the flight at the wall instead of tunneling through it.");
            }
            finally
            {
                DestroyPolishObjects(body, wall, template, pool.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator CityPolish_OrientedStapleDiagonalFlightKeepsWidthAcrossMotion()
        {
            Vector2 origin = new Vector2(500, 800);
            Vector2 direction = new Vector2(1, 1).normalized;
            Vector2 across = new Vector2(-direction.y, direction.x);
            var template = NewOrientedTemplate();
            var pool = NewOrientedPool(template, 4);
            GameObject nearBody = null, farBody = null;
            try
            {
                // The far target sits outside the width earlier along the path, the near
                // target sits inside it later: one diagonal staple must pass then hit.
                var far = NewStapleTarget(origin + direction * 1.2f + across * .50f, out farBody);
                var near = NewStapleTarget(origin + direction * 2f + across * .32f, out nearBody);
                Assert.IsTrue(pool.TrySpawn(CityDistrictEnemy.StapleRequest(origin, direction, StapleMask, 7)));
                yield return new WaitForSeconds(.6f);
                Assert.That(far.Health, Is.EqualTo(100f), "diagonal flight must keep missing outside its width.");
                Assert.That(near.Health, Is.EqualTo(95f), "diagonal flight must keep catching inside its width.");
                Assert.That(pool.ActiveCount, Is.Zero, "the hit must end the diagonal flight.");
            }
            finally
            {
                DestroyPolishObjects(nearBody, farBody, template, pool.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator CityPolish_OrientedStaplePoolLimitsActiveAndReusesInstances()
        {
            Vector2 origin = new Vector2(500, 900);
            var template = NewOrientedTemplate();
            var pool = NewOrientedPool(template, 2);
            try
            {
                var shot = new ProjectileSpawnRequest(origin, Vector2.right, 12, .2f, .24f, StapleMask, 7,
                    CombatFaction.Enemy, new DamagePacket(7, 5), oriented: true, broadWidth: .8f, thickness: .48f);
                Assert.IsTrue(pool.TrySpawn(shot));
                Assert.IsTrue(pool.TrySpawn(shot));
                Assert.IsFalse(pool.TrySpawn(shot), "the pool must refuse staples beyond its active limit.");
                Assert.That(pool.ActiveCount, Is.EqualTo(2));
                yield return new WaitForSeconds(.4f);
                Assert.That(pool.ActiveCount, Is.Zero, "expired staples must return to the pool.");
                Assert.IsTrue(pool.TrySpawn(shot), "released instances must be reusable.");
                Assert.IsTrue(pool.TrySpawn(shot));
                Assert.That(pool.ActiveCount, Is.EqualTo(2));
                Assert.That(pool.TotalCount, Is.LessThanOrEqualTo(4), "reuse must not grow the pool without bound.");
                var broken = new ProjectileSpawnRequest(origin, Vector2.right, 12, .2f, .24f, StapleMask, 7,
                    CombatFaction.Enemy, new DamagePacket(7, 5), oriented: true, broadWidth: 0, thickness: .48f);
                Assert.IsFalse(pool.TrySpawn(broken), "an oriented staple without a broadside width must be rejected.");
            }
            finally
            {
                DestroyPolishObjects(template, pool.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator CityPolish_OrientedStapleAppliesExactlyOneHitPerStaple()
        {
            Vector2 origin = new Vector2(500, 1000);
            var template = NewOrientedTemplate();
            var pool = NewOrientedPool(template, 4);
            GameObject body = null;
            try
            {
                var receiver = NewStapleTarget(origin + new Vector2(1.5f, 0), out body);
                Assert.IsTrue(pool.TrySpawn(CityDistrictEnemy.StapleRequest(origin, Vector2.right, StapleMask, 7)));
                yield return new WaitForSeconds(.5f);
                Assert.That(receiver.Health, Is.EqualTo(95f), "one staple must deal exactly one 5 damage hit.");
                Assert.That(pool.ActiveCount, Is.Zero, "a single-hit staple must not keep flying after contact.");
            }
            finally
            {
                DestroyPolishObjects(body, template, pool.gameObject);
            }
        }

        [Test]
        public void CityPolish_OrientedStapleKeepsClerkContractAndLeavesOtherRequestsCircular()
        {
            var oriented = CityDistrictEnemy.StapleRequest(Vector2.zero, Vector2.right, 0, 7);
            Assert.That(oriented.Oriented, Is.True);
            Assert.That(oriented.BroadWidth, Is.EqualTo(.8f));
            Assert.That(oriented.Thickness, Is.EqualTo(.48f));
            Assert.That(oriented.Speed, Is.EqualTo(12f));
            Assert.That(oriented.Lifetime, Is.EqualTo(1.5f));
            Assert.That(oriented.Radius, Is.EqualTo(.24f));
            Assert.That(oriented.Damage.Amount, Is.EqualTo(5f));
            Assert.That(oriented.Faction, Is.EqualTo(CombatFaction.Enemy));
            Assert.That(oriented.OwnerActorId, Is.EqualTo(7));

            var plain = new ProjectileSpawnRequest(Vector2.zero, Vector2.right, 12, 1.5f, .24f, 0, 7,
                CombatFaction.Enemy, new DamagePacket(7, 5));
            Assert.That(plain.Oriented, Is.False, "every other projectile must stay on the circular cast path.");
            Assert.That(plain.BroadWidth, Is.Zero);
            Assert.That(plain.Thickness, Is.Zero);
        }

        // ---- POLISH-04: foot-anchored presentation scale study for the four bosses ----

        private static float ScaleStudyGround(SpriteRenderer portrait)
            => portrait.transform.localPosition.y +
               CityBossScaleStudy.FootLine(portrait.sprite) * portrait.transform.localScale.y;

        [Test]
        public void CityPolish_BossScaleStudyKeepsTheFootLineOnTheGround()
        {
            var sprite = HeavyFrames.Body(0, 1, 1, 0, false, false);
            var portrait = new GameObject("Polish scale portrait").AddComponent<SpriteRenderer>();
            try
            {
                Assert.That(CityBossScaleStudy.Factor, Is.EqualTo(1f), "production default must stay current.");
                portrait.sprite = sprite;
                float foot = CityBossScaleStudy.FootLine(sprite);
                Assert.That(foot, Is.LessThan(0f), "the recorded foot line must sit below the sprite pivot.");
                Vector3 basePosition = new Vector3(0, .53f, 0);
                Vector3 baseScale = Vector3.one;
                portrait.transform.localPosition = basePosition;
                portrait.transform.localScale = baseScale;
                CityBossScaleStudy.Apply(portrait);
                Assert.That(portrait.transform.localPosition, Is.EqualTo(basePosition), "factor 1 must not move the portrait.");
                Assert.That(portrait.transform.localScale, Is.EqualTo(baseScale), "factor 1 must not rescale the portrait.");
                float ground = ScaleStudyGround(portrait);
                for (int v = 0; v < CityBossScaleStudy.Factors.Length; v++)
                {
                    float factor = CityBossScaleStudy.Factors[v];
                    // LateUpdate rewrites the transform every frame, so mirror that here.
                    portrait.transform.localPosition = basePosition;
                    portrait.transform.localScale = baseScale;
                    CityBossScaleStudy.Factor = factor;
                    CityBossScaleStudy.Apply(portrait);
                    Assert.That(ScaleStudyGround(portrait), Is.EqualTo(ground).Within(.0001f),
                        "the foot line must stay on the ground at factor " + factor);
                    Assert.That(portrait.transform.localScale.y, Is.EqualTo(baseScale.y * factor).Within(.0001f),
                        "the presentation height must follow the factor.");
                    if (factor > 1f)
                        Assert.That(portrait.transform.localPosition.y, Is.GreaterThan(basePosition.y),
                            "a larger boss must be lifted, not sunk into the floor.");
                    else
                        Assert.That(portrait.transform.localPosition.y, Is.EqualTo(basePosition.y),
                            "the current variant must keep the production position.");
                }
                CityBossScaleStudy.Reset();
                portrait.transform.localPosition = basePosition;
                portrait.transform.localScale = baseScale;
                CityBossScaleStudy.Apply(portrait);
                Assert.That(portrait.transform.localPosition, Is.EqualTo(basePosition));
                Assert.That(portrait.transform.localScale, Is.EqualTo(baseScale));
            }
            finally
            {
                CityBossScaleStudy.Reset();
                Object.Destroy(portrait.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator CityPolish_BossScaleStudyCoversFourBossesWithoutTouchingPhysics()
        {
            var run = boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            var entries = new List<string>();
            string test = TestContext.CurrentContext.Test.Name;
            float oldCapture = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = .05f;
                for (int district = 0; district < 4; district++)
                {
                    run.StartRun(RunRequest.PracticeCityBoss(district));
                    yield return Until(() => run.Phase == RunPhase.InArena);
                    var screen = Object.FindFirstObjectByType<StreetMapScreen>();
                    yield return Until(() => screen.Rooms[0].State.AliveCount == 1);
                    var boss = Object.FindFirstObjectByType<CityHeavyBoss>();
                    screen.Player.GetComponent<DamageReceiver>().ApplyDamage(
                        new DamagePacket(-1, 1, protectionSecondsOverride: 150));
                    yield return null;
                    yield return null;
                    Assert.That(boss.Portrait, Is.Not.Null, "district " + district + " must present a portrait.");
                    var circle = boss.GetComponent<CircleCollider2D>();
                    var body = boss.GetComponent<Rigidbody2D>();
                    float radius = circle.radius;
                    Vector2 offset = circle.offset;
                    Vector3 bodyScale = boss.transform.localScale;
                    RigidbodyType2D bodyType = body.bodyType;
                    float gravity = body.gravityScale;
                    bool frozen = body.freezeRotation;

                    CityBossScaleStudy.Reset();
                    yield return null;
                    float baseline = CityBossScaleStudy.RenderedHeight(boss.Portrait);
                    Assert.That(baseline, Is.GreaterThan(0f));

                    // Applying the study in place must write only the portrait transform.
                    Vector2 before = body.position;
                    Vector2 shapeBefore = circle.offset;
                    float radiusBefore = circle.radius;
                    CityBossScaleStudy.Factor = 1.3f;
                    CityBossScaleStudy.Apply(boss.Portrait);
                    Assert.That(body.position, Is.EqualTo(before), "the study must never move the boss body.");
                    Assert.That(circle.offset, Is.EqualTo(shapeBefore), "the study must never move the collider.");
                    Assert.That(circle.radius, Is.EqualTo(radiusBefore), "the study must never resize the collider.");
                    CityBossScaleStudy.Reset();

                    for (int v = 0; v < CityBossScaleStudy.Factors.Length; v++)
                    {
                        float factor = CityBossScaleStudy.Factors[v];
                        CityBossScaleStudy.Factor = factor;
                        yield return null;
                        yield return null;
                        Assert.That(circle.radius, Is.EqualTo(radius), "study must not touch the boss collider.");
                        Assert.That(circle.offset, Is.EqualTo(offset), "study must not move the boss collider.");
                        Assert.That(boss.transform.localScale, Is.EqualTo(bodyScale), "study must not rescale the boss body.");
                        Assert.That(body.bodyType, Is.EqualTo(bodyType), "study must not change the boss body type.");
                        Assert.That(body.gravityScale, Is.EqualTo(gravity), "study must not change boss gravity.");
                        Assert.That(body.freezeRotation, Is.EqualTo(frozen), "study must not unlock boss rotation.");
                        float ratio = CityBossScaleStudy.RenderedHeight(boss.Portrait) / baseline;
                        Assert.That(ratio, Is.EqualTo(factor).Within(.02f),
                            "district " + district + " presentation height must follow factor " + factor);
                        entries.Add("{\"district\":" + district +
                            ",\"variant\":\"" + CityBossScaleStudy.Labels[v] +
                            "\",\"factor\":" + factor.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) +
                            ",\"measuredRatio\":" + ratio.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + "}");
                        CaptureCity(boss.transform.position, "scale-" + district + "-" + CityBossScaleStudy.Labels[v], 5f, 640);
                    }
                    CityBossScaleStudy.Reset();
                    yield return null;
                    Assert.That(CityBossScaleStudy.Factor, Is.EqualTo(1f), "the study must return to production scale.");
                    screen.Leave();
                    yield return Until(() => run.Phase == RunPhase.Home);
                }
                Assert.That(entries, Has.Count.EqualTo(16), "four bosses times four scale variants.");
                string dir = CityVisualDiagnostics.CaptureDirectory(CaptureScenario("scale-0-current"),
                    CityVisualDiagnostics.ScaleVariant, test);
                Directory.CreateDirectory(dir);
                string json = "{\n  \"kind\": \"automated-diagnostic-scale-study\",\n  \"note\": \"presentation only; colliders and mechanics unchanged\",\n  \"entries\": [\n    " +
                    string.Join(",\n    ", entries) + "\n  ]\n}\n";
                File.WriteAllText(Path.Combine(dir, "boss-scale-study.json"), json);
                Assert.That(Directory.GetFiles(dir, "scale-*.png").Length, Is.GreaterThanOrEqualTo(16),
                    "every boss and variant must leave a study frame next to the report.");
                CityVisualDiagnostics.BuildGalleryTree();
                var report = CityVisualDiagnostics.ValidateGalleryTree();
                Assert.That(report.Ok, Is.True, report.error);
                Assert.That(report.images, Is.GreaterThanOrEqualTo(16));
            }
            finally
            {
                CityBossScaleStudy.Reset();
                Time.captureDeltaTime = oldCapture;
            }
        }

        // ---- POLISH-05: visual-only personality for the six district enemies ----

        [Test]
        public void CityPolish_EnemyPersonalitiesCoverSixDistrictsAndStayDistinct()
        {
            var all = CityEnemyPersonality.All;
            Assert.That(all.Count, Is.EqualTo(6));
            var types = new HashSet<string>();
            var looks = new HashSet<string>();
            foreach (var p in all)
            {
                Assert.That(EnemyTypes.IsDistrictEnemy(p.Type), Is.True, p.Type + " must be a district enemy.");
                Assert.That(types.Add(p.Type), Is.True, "duplicate profile for " + p.Type);
                Assert.That(p.Brief, Is.Not.Null, "every profile needs an Astra art brief.");
                Assert.That(p.Brief, Is.Not.Empty, "every profile needs an Astra art brief.");
                Assert.That(p.FigureScale, Is.InRange(.85f, 1.15f), p.Type + " scale must remain subtle.");
                Assert.That(p.LeanDegrees, Is.InRange(0f, 15f));
                Assert.That(p.ActionLeanDegrees, Is.InRange(0f, 15f));
                Assert.That(p.BobAmplitude, Is.GreaterThan(0f).And.LessThanOrEqualTo(.03f));
                Assert.That(p.BobRate, Is.GreaterThan(0f));
                Assert.That(p.ItemReach, Is.InRange(.8f, 1.25f));
                Assert.That(p.ItemSize, Is.InRange(.8f, 1.25f));
                Assert.That(p.ItemSwingDegrees, Is.GreaterThanOrEqualTo(180f));
                Assert.That(CityEnemyPersonality.For(p.Type).Type, Is.EqualTo(p.Type));
                Assert.That(CityEnemyPersonality.For(p.Type).Brief, Is.EqualTo(p.Brief));
                looks.Add(p.FigureScale.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + "/" +
                    p.LeanDegrees.ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + "/" +
                    p.ItemReach.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + "/" +
                    p.ItemSize.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + "/" +
                    p.ItemSwingDegrees.ToString("F0", System.Globalization.CultureInfo.InvariantCulture));
                // Pure presentation helpers stay deterministic and mirror the facing direction.
                Assert.That(p.Bob(0f), Is.EqualTo(0f).Within(1e-6f));
                Assert.That(p.Bob(Mathf.PI / (2f * p.BobRate)), Is.EqualTo(p.BobAmplitude).Within(1e-5f));
                Assert.That(p.Lean(false), Is.EqualTo(p.LeanDegrees));
                Assert.That(p.Lean(true), Is.EqualTo(p.LeanDegrees + p.ActionLeanDegrees));
                Assert.That(p.LeanRoll(-1f, false), Is.EqualTo(p.LeanDegrees));
                Assert.That(p.LeanRoll(1f, false), Is.EqualTo(-p.LeanDegrees));
                Assert.That(p.LeanRoll(-1f, true), Is.EqualTo(p.LeanDegrees + p.ActionLeanDegrees));
            }
            Assert.That(looks, Has.Count.EqualTo(6), "all six personalities must read differently.");
            foreach (var type in new[]
            {
                EnemyTypes.CartPusher, EnemyTypes.MarketButcher, EnemyTypes.Cleaner,
                EnemyTypes.Clerk, EnemyTypes.ManholeThrower, EnemyTypes.RatThrower
            })
                Assert.That(types.Contains(type), Is.True, "missing profile for " + type);

            var neutral = CityEnemyPersonality.For("not_a_district_enemy");
            Assert.That(neutral.FigureScale, Is.EqualTo(1f));
            Assert.That(neutral.LeanDegrees, Is.Zero);
            Assert.That(neutral.ActionLeanDegrees, Is.Zero);
            Assert.That(neutral.BobAmplitude, Is.Zero);
            Assert.That(neutral.Bob(2.3f), Is.Zero, "unknown types must not bob.");
            Assert.That(neutral.LeanRoll(-1f, true), Is.Zero, "unknown types must not lean.");
            Assert.That(neutral.ItemReach, Is.EqualTo(1f));
            Assert.That(neutral.ItemSize, Is.EqualTo(1f));
            Assert.That(CityEnemyPersonality.For(null).FigureScale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator CityPolish_EnemyPersonalitiesPoseOnlyWithoutTouchingCombatContract()
        {
            yield return StartMap();
            var screen = Object.FindFirstObjectByType<StreetMapScreen>();
            var player = screen.Player;
            MovePlayer(player, Vector2.zero);
            player.GetComponent<DamageReceiver>().ApplyDamage(
                new DamagePacket(-1, 1, protectionSecondsOverride: 150));
            string test = TestContext.CurrentContext.Test.Name;
            float oldCapture = Time.captureDeltaTime;
            var bullets = new System.Text.StringBuilder();
            try
            {
                Time.captureDeltaTime = .04f;
                foreach (var profile in CityEnemyPersonality.All)
                {
                    var actor = District(profile.Type, Vector2.right * 4);
                    yield return null;
                    Assert.That(actor.Personality.Type, Is.EqualTo(profile.Type));
                    var circle = actor.GetComponent<CircleCollider2D>();
                    var body = actor.GetComponent<Rigidbody2D>();
                    float radius = circle.radius;
                    Vector2 offset = circle.offset;
                    Assert.That(radius, Is.EqualTo(.46f), profile.Type + " collider radius must stay untouched.");
                    Assert.That(offset, Is.EqualTo(Vector2.zero), profile.Type + " collider offset must stay untouched.");
                    Assert.That(body.bodyType, Is.EqualTo(RigidbodyType2D.Dynamic));
                    Assert.That(body.gravityScale, Is.Zero);
                    Assert.That(body.freezeRotation, Is.True);
                    Assert.That(actor.GetComponentsInChildren<Collider2D>(true).Length, Is.EqualTo(1),
                        profile.Type + " must keep exactly one collider.");
                    Assert.That(actor.TurnSeconds, Is.EqualTo(.35f), profile.Type + " turn timing must stay untouched.");
                    Assert.That(actor.transform.localScale, Is.EqualTo(Vector3.one),
                        "personality must scale only the figure, not the actor body.");
                    var figure = actor.transform.Find("CITY District");
                    Assert.That(figure, Is.Not.Null);
                    float baseSize = profile.Type is EnemyTypes.MarketButcher or EnemyTypes.Cleaner ? 1.12f :
                        profile.Type == EnemyTypes.CartPusher ? .86f : .52f;
                    float maxRoll = profile.LeanDegrees + profile.ActionLeanDegrees + 12.05f;
                    float sampledBob = 0f;
                    int visibleFrames = 0;
                    for (int frame = 0; frame < 36; frame++)
                    {
                        yield return null;
                        Assert.That(figure.localScale.x, Is.EqualTo(profile.FigureScale).Within(.0001f),
                            profile.Type + " figure width must follow its profile.");
                        Assert.That(figure.localScale.y, Is.EqualTo(profile.FigureScale).Within(.0001f),
                            profile.Type + " figure height must follow its profile.");
                        float roll = Mathf.DeltaAngle(0f, figure.localEulerAngles.z);
                        Assert.That(Mathf.Abs(roll), Is.LessThanOrEqualTo(maxRoll),
                            profile.Type + " lean must stay inside its profile envelope.");
                        float y = figure.localPosition.y;
                        Assert.That(y, Is.InRange(.16f - profile.BobAmplitude - .001f, .27f + profile.BobAmplitude + .001f),
                            profile.Type + " bob must stay subtle around its posture.");
                        sampledBob = Mathf.Max(sampledBob, Mathf.Abs(y - (y > .215f ? .27f : .16f)));
                        Assert.That(circle.radius, Is.EqualTo(radius), profile.Type + " collider radius changed.");
                        Assert.That(circle.offset, Is.EqualTo(offset), profile.Type + " collider offset changed.");
                        Assert.That(actor.transform.localScale, Is.EqualTo(Vector3.one),
                            profile.Type + " actor body scale changed.");
                        Assert.That(actor.TurnSeconds, Is.EqualTo(.35f));
                        if (actor.HeldItemVisible)
                        {
                            visibleFrames++;
                            Assert.That(actor.HeldItemSize, Is.EqualTo(baseSize * profile.ItemSize).Within(.0001f),
                                profile.Type + " held item size must follow its profile.");
                            Assert.That(actor.HeldItemReach,
                                Is.InRange(.35f * profile.ItemReach - .05f, 1f * profile.ItemReach + .05f),
                                profile.Type + " held item reach must stay inside its profile envelope.");
                        }
                        if (frame == 3) CaptureCity(actor.transform.position, profile.Type + "-warn", 2.4f, 640);
                        if (frame == 14) CaptureCity(actor.transform.position, profile.Type + "-action", 2.4f, 640);
                        if (frame == 28) CaptureCity(actor.transform.position, profile.Type + "-late", 2.4f, 640);
                    }
                    Assert.That(visibleFrames, Is.GreaterThan(0), profile.Type + " must show its held item.");
                    Assert.That(sampledBob, Is.GreaterThan(.0002f),
                        profile.Type + " idle bob must move the figure across frames.");
                    Assert.That(body.position.x, Is.GreaterThan(0f),
                        profile.Type + " must still move in the world through its own combat logic.");
                    string dir = CityVisualDiagnostics.CaptureDirectory(profile.Type,
                        CityVisualDiagnostics.ScaleVariant, test);
                    Assert.That(Directory.Exists(dir), Is.True, profile.Type + " capture directory missing: " + dir);
                    Assert.That(Directory.GetFiles(dir, profile.Type + "-*.png").Length, Is.EqualTo(3),
                        profile.Type + " must leave three isolated frames.");
                    var inv = System.Globalization.CultureInfo.InvariantCulture;
                    File.WriteAllText(Path.Combine(dir, "personality.json"),
                        "{\n  \"kind\": \"automated-diagnostic-personality\",\n" +
                        "  \"enemy\": \"" + profile.Type + "\",\n" +
                        "  \"note\": \"visual only; collider, speed, damage, range and attack timing unchanged\",\n" +
                        "  \"figureScale\": " + profile.FigureScale.ToString("0.00", inv) + ",\n" +
                        "  \"leanDegrees\": " + profile.LeanDegrees.ToString("0.0", inv) + ",\n" +
                        "  \"actionLeanDegrees\": " + profile.ActionLeanDegrees.ToString("0.0", inv) + ",\n" +
                        "  \"bobAmplitude\": " + profile.BobAmplitude.ToString("0.000", inv) + ",\n" +
                        "  \"bobRate\": " + profile.BobRate.ToString("0.0", inv) + ",\n" +
                        "  \"itemReach\": " + profile.ItemReach.ToString("0.00", inv) + ",\n" +
                        "  \"itemSize\": " + profile.ItemSize.ToString("0.00", inv) + ",\n" +
                        "  \"itemSwingDegrees\": " + profile.ItemSwingDegrees.ToString("0", inv) + ",\n" +
                        "  \"astraBrief\": \"" + profile.Brief.Replace("\"", "'") + "\"\n}\n");
                    bullets.Append(profile.Type).Append(' ');
                    Kill(actor);
                    yield return null;
                    yield return null;
                }
                CityVisualDiagnostics.BuildGalleryTree();
                var report = CityVisualDiagnostics.ValidateGalleryTree();
                Assert.That(report.Ok, Is.True, report.error);
                Assert.That(report.images, Is.GreaterThanOrEqualTo(18),
                    "six district enemies with three frames each. " + bullets);
            }
            finally
            {
                Time.captureDeltaTime = oldCapture;
            }
        }

        // ---- POLISH-06: non-physical rooftop and helipad dressing ----

        private static readonly HashSet<string> PolishRoofExteriorNames = new()
        {
            "Парапет крыши", "Кромка парапета", "Сигнальный огонь", "Соседнее здание",
            "Крыша соседнего здания", "Тень соседнего здания", "Фасад соседнего здания",
            "Окно фасада", "Технический ящик", "Кабель крыши", "Опора кабеля",
            "Изолятор опоры", "Вентиляционная шахта", "Решётка вентиляции",
            "Ламель вентиляции", "Труба крыши", "Колено трубы", "Вывеска площадки",
            "Рама вывески площадки", "Провода"
        };

        private static readonly HashSet<string> PolishRoofArrivalNames = new()
        {
            "Рама лифта на крыше", "Двери лифта на крыше", "Створки лифта на крыше",
            "Индикатор выхода с лифта", "Вывеска крыши", "Рама вывески крыши"
        };

        private static Rect RendererRect(SpriteRenderer renderer)
            => new(renderer.bounds.min, renderer.bounds.size);

        [UnityTest]
        public IEnumerator CityPolish_RoofDressingStaysOutsideArenaAndAddsNoColliders()
        {
            var run = boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            yield return StartVisualPreview("Офис и лифт · 3-4 → 3-5", 0);
            var map = Object.FindFirstObjectByType<StreetMapScreen>();
            Assert.That(run.CitySegmentId, Is.EqualTo("3-4"));
            var body = map.Player.GetComponent<Rigidbody2D>();
            for (int room = 0; room < 4; room++)
                yield return ClearPreviewRoom(map, body, room);
            yield return Until(() => map.Portal.IsOpen, run.Error);
            Assert.That(GameObject.Find("Двери лифта"), Is.Not.Null,
                "the office segment must still present its lift before the roof transition.");
            Park(body, map.Portal.transform.position);
            map.TryExit();
            var lift=map.GetComponent<CityEncounterBanner>();
            Assert.IsTrue(lift!=null && lift.Showing && lift.IsLift);
            map.TryExit();Assert.AreEqual("3-4",run.CitySegmentId);
            yield return new WaitForSecondsRealtime(.42f);TakeCard(lift,"office-lift");

            yield return Until(() => run.Phase == RunPhase.InArena && run.CitySegmentId == "3-5", run.Error);

            map = Object.FindFirstObjectByType<StreetMapScreen>();
            Assert.That(run.CitySegmentId, Is.EqualTo("3-5"), "the lift must arrive on the roof segment.");
            Assert.That(map.MapRooms.Count, Is.EqualTo(5));
            Vector2 entry = map.MapRooms[0].Center;
            Vector2 arena = map.MapRooms[4].Center;
            var arenaBounds = map.MapRooms[4].Bounds;
            var arenaWorld = new Rect(arena - new Vector2(arenaBounds.width, arenaBounds.height) * .5f,
                new Vector2(arenaBounds.width, arenaBounds.height));
            var entryBounds = map.MapRooms[0].Bounds;
            var entryWorld = new Rect(entry - new Vector2(entryBounds.width, entryBounds.height) * .5f,
                new Vector2(entryBounds.width, entryBounds.height));

            // Existing approved pad markings and wreck stay in place; the old overhead wire is outside.
            Assert.That(Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Count(r => r.gameObject.name == "Разметка вертолётной площадки"), Is.EqualTo(32));
            Assert.That(Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Count(r => r.gameObject.name == "Посадочная отметка"), Is.EqualTo(3));
            Assert.That(GameObject.Find("Корпус вертолёта"), Is.Not.Null);

            // Exterior parapets, skyline, utilities and signage all stay outside the arena and
            // below actors/projectiles with no colliders or World layer membership.
            var roofRenderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Where(r => PolishRoofExteriorNames.Contains(r.gameObject.name)).ToArray();
            Assert.That(roofRenderers.Length, Is.GreaterThan(35), "roof exterior dressing must be present.");
            foreach (var name in new[]
            {
                "Парапет крыши", "Соседнее здание", "Окно фасада", "Кабель крыши",
                "Вентиляционная шахта", "Труба крыши", "Технический ящик", "Сигнальный огонь",
                "Вывеска площадки", "Провода"
            })
                Assert.That(roofRenderers.Any(r => r.gameObject.name == name), Is.True,
                    "missing roof dressing: " + name);
            foreach (var renderer in roofRenderers)
            {
                Assert.That(renderer.GetComponent<Collider2D>(), Is.Null,
                    renderer.gameObject.name + " must not add a collider.");
                Assert.That(renderer.gameObject.layer, Is.Not.EqualTo(LayerMask.NameToLayer("World")),
                    renderer.gameObject.name + " must not enter the World layer.");
                Assert.That(renderer.sortingOrder, Is.LessThanOrEqualTo(2),
                    renderer.gameObject.name + " must stay below actors and projectiles.");
                Assert.That(RendererRect(renderer).Overlaps(arenaWorld), Is.False,
                    renderer.gameObject.name + " must stay outside the combat arena.");
            }
            // Roof dressing must not cover the bridge corridors or neighbouring rooms either.
            foreach (var corridor in map.MapCorridors)
                Assert.That(roofRenderers.Any(r => RendererRect(r).Overlaps(new Rect(corridor.position, corridor.size))),
                    Is.False, "roof dressing must keep bridge corridors readable.");
            for (int i = 0; i < 4; i++)
            {
                var other = map.MapRooms[i].Bounds;
                var world = new Rect(new Vector2(other.x, other.y), new Vector2(other.width, other.height));
                Assert.That(roofRenderers.Any(r => RendererRect(r).Overlaps(world)), Is.False,
                    "roof exterior dressing must stay out of room " + map.MapRooms[i].Id);
            }

            // Lift exit and roof signage sit inside the entry room with no colliders.
            var arrivalRenderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Where(r => PolishRoofArrivalNames.Contains(r.gameObject.name)).ToArray();
            Assert.That(arrivalRenderers.Length, Is.GreaterThanOrEqualTo(6));
            foreach (var renderer in arrivalRenderers)
            {
                var bounds = RendererRect(renderer);
                Assert.That(entryWorld.Contains(bounds.min) && entryWorld.Contains(bounds.max), Is.True,
                    renderer.gameObject.name + " must stay inside the roof entry room.");
                Assert.That(renderer.GetComponent<Collider2D>(), Is.Null,
                    renderer.gameObject.name + " must not add a collider.");
                Assert.That(renderer.sortingOrder, Is.LessThanOrEqualTo(2));
            }
            foreach (string label in new[]
            {
                CityDistrictDressing.LiftExitSign, CityDistrictDressing.RoofSign, CityDistrictDressing.HelipadSign
            })
            {
                var sign = GameObject.Find(label + " · подпись");
                Assert.That(sign, Is.Not.Null, "missing roof label: " + label);
                Assert.That(sign.GetComponent<TextMesh>().text, Is.EqualTo(label));
                Assert.That(sign.GetComponentInChildren<Collider2D>(), Is.Null);
            }

            // The arena core has no colliders from the dressing.
            var interior = Rect.MinMaxRect(arenaWorld.xMin + 6f, arenaWorld.yMin + 4f,
                arenaWorld.xMax - 6f, arenaWorld.yMax - 4f);
            foreach (var collider in Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
                Assert.That(interior.Contains(collider.bounds.center), Is.False,
                    collider.name + " must not be placed inside the arena core.");

            CaptureCity(arena, "roof-route", 6.5f);
            CaptureCity(arena+Vector2.right*11, "roof-east", 6.5f,1024,768);
            CaptureCity(arena+Vector2.up*10, "roof-north", 6.5f,960,540);
            CaptureCity(arena+Vector2.left*11, "roof-west", 6.5f,960,540);
            CaptureCity(arena+Vector2.down*10, "roof-south", 6.5f,960,540);
            CaptureCity(arena, "roof-overview", 19f, 1280);
            CaptureCity(entry, "roof-exit", 8f, 1280);
            string dir = CityVisualDiagnostics.CaptureDirectory("roof", CityVisualDiagnostics.ScaleVariant,
                TestContext.CurrentContext.Test.Name);
            Assert.That(File.Exists(Path.Combine(dir, "roof-overview.png")), Is.True);
            Assert.That(File.Exists(Path.Combine(dir, "roof-exit.png")), Is.True);
            string error;
            Assert.IsTrue(CityVisualDiagnostics.ValidateGalleryLinks(dir, out error), error);
            CityVisualDiagnostics.BuildGalleryTree();
            var report = CityVisualDiagnostics.ValidateGalleryTree();
            Assert.That(report.Ok, Is.True, report.error);
        }

        [UnityTest]
        public IEnumerator CityPolish_GiantArenaDressingKeepsFightPhysicsAndCapturesCombat()
        {
            CityVisualDiagnostics.CurrentSeed = 0;
            var run = boot.Coordinator;
            run.SetStage5Runtime(new Stage5Runtime(CityTestDirectory()));
            run.StartRun(RunRequest.PracticeCityBoss(2));
            yield return Until(() => run.Phase == RunPhase.InArena, run.Error);
            var screen = Object.FindFirstObjectByType<StreetMapScreen>();
            yield return Until(() => screen.Rooms[0].State.AliveCount == 1, run.Error);
            var boss = Object.FindFirstObjectByType<CityHeavyBoss>();
            Assert.That(boss, Is.Not.Null);
            var hero = screen.Player.GetComponent<Rigidbody2D>();
            var receiver = screen.Player.GetComponent<DamageReceiver>();
            var hp = boss.GetComponent<DamageReceiver>();
            var bounds = StreetMapLayout.Rooms[4].Bounds;
            Vector2 center = StreetMapLayout.Rooms[4].Center;
            var arenaWorld = new Rect(center - new Vector2(bounds.width, bounds.height) * .5f,
                new Vector2(bounds.width, bounds.height));

            var roofRenderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Where(r => PolishRoofExteriorNames.Contains(r.gameObject.name)).ToArray();
            Assert.That(roofRenderers.Length, Is.GreaterThan(35));
            foreach (var renderer in roofRenderers)
            {
                Assert.That(renderer.GetComponent<Collider2D>(), Is.Null,
                    renderer.gameObject.name + " must not add a collider.");
                Assert.That(renderer.gameObject.layer, Is.Not.EqualTo(LayerMask.NameToLayer("World")));
                Assert.That(renderer.sortingOrder, Is.LessThanOrEqualTo(2));
                Assert.That(RendererRect(renderer).Overlaps(arenaWorld), Is.False,
                    renderer.gameObject.name + " must stay outside the Giant arena.");
            }
            var sign = GameObject.Find(CityDistrictDressing.HelipadSign + " · подпись");
            Assert.That(sign, Is.Not.Null);
            Assert.That(sign.GetComponent<TextMesh>().text, Is.EqualTo(CityDistrictDressing.HelipadSign));

            // The four practice walls keep their exact collider geometry and World layer.
            var walls = Object.FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None)
                .Where(c => c.gameObject.name == "Граница арены").ToArray();
            Assert.That(walls.Length, Is.EqualTo(4), "practice arena must keep exactly four wall colliders.");
            foreach (var wall in walls)
            {
                Assert.That(wall.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("World")));
                Vector3 wallCenter = wall.bounds.center;
                float dx = Mathf.Abs(wallCenter.x - center.x), dy = Mathf.Abs(wallCenter.y - center.y);
                bool vertical = Mathf.Abs(dx - (bounds.width * .5f + .26f)) < .02f && dy < .02f;
                bool horizontal = Mathf.Abs(dy - (bounds.height * .5f + .26f)) < .02f && dx < .02f;
                Assert.That(vertical || horizontal, Is.True, "practice wall must frame the arena border.");
            }
            var circle = boss.GetComponent<CircleCollider2D>();
            Assert.That(circle.radius, Is.EqualTo(.83f), "dressing must not change the Giant hitbox.");
            Assert.That(boss.GetComponent<Rigidbody2D>().gravityScale, Is.Zero);
            Assert.That(boss.GetComponent<Rigidbody2D>().freezeRotation, Is.True);

            receiver.ApplyDamage(new DamagePacket(-1, 1, protectionSecondsOverride: 150));
            float oldCapture = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = .05f;
                Park(hero, center + Vector2.left * 4);
                yield return null;
                yield return null;
                Assert.That(boss.Portrait.sprite, Is.Not.Null);
                Assert.That(circle.radius, Is.EqualTo(.83f));
                Apply(hp, 200);
                yield return Until(() => boss.Stage == 2, run.Error);
                for (int i = 0; i < 8; i++) yield return null;
                CaptureCity(boss.transform.position, "roof-combat-0", 6.5f, 1280);
                for (int i = 0; i < 24; i++) yield return null;
                foreach(string part in new[]{"Плиты кровли","Корпус вертолёта"})
                {
                    var item=GameObject.Find(part);
                    Assert.IsNull(item.GetComponent<Collider2D>());
                    Assert.Less(item.GetComponent<SpriteRenderer>().sortingOrder,0);
                }
                CaptureCity(center+Vector2.right*5,"roof-wreck",3,960);
                CaptureCity(center,"roof-compact",6.5f,800,600);
                CaptureCity(center, "roof-combat-1", 9f, 1280);
                Assert.That(boss.Stage, Is.EqualTo(2), "Giant phase progression must keep working.");
                Assert.That(screen.Rooms[0].State.AliveCount, Is.EqualTo(1));
                Assert.That(circle.radius, Is.EqualTo(.83f));
                foreach (int sx in new[] { -1, 1 })
                {
                    Vector2 inside = center + new Vector2(sx * (bounds.width * .5f - 1.4f), 0);
                    Assert.That(Physics2D.OverlapCircle(inside, .35f, LayerMask.GetMask("World")), Is.Null,
                        "dressing must not add physical obstacles inside the arena.");
                }
                Apply(hp, 999);
                yield return null;
                Assert.That(boss == null || !boss.gameObject.activeInHierarchy || !boss.Portrait.enabled, Is.True,
                    "Giant must remain defeatable with the dressing present.");
            }
            finally
            {
                Time.captureDeltaTime = oldCapture;
            }
            string dir = CityVisualDiagnostics.CaptureDirectory("roof", CityVisualDiagnostics.ScaleVariant,
                TestContext.CurrentContext.Test.Name);
            Assert.That(File.Exists(Path.Combine(dir, "roof-combat-0.png")), Is.True);
            Assert.That(File.Exists(Path.Combine(dir, "roof-combat-1.png")), Is.True);
            string error;
            Assert.IsTrue(CityVisualDiagnostics.ValidateGalleryLinks(dir, out error), error);
            screen.Leave();
            yield return Until(() => run.Phase == RunPhase.Home, run.Error);
        }

        private static void AssertFinite(Vector2 value, string label)
        {
            Assert.That(float.IsNaN(value.x) || float.IsNaN(value.y) || float.IsInfinity(value.x) || float.IsInfinity(value.y),
                Is.False, label + " must be finite.");
        }
    }
}
