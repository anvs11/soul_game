using System.Collections;
using System.IO;
using Game.Actors;
using Game.Combat;
using Game.Diagnostics;
using Game.StreetMap;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed partial class FixedStreetMapPlayTests
    {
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

        private static void AssertFinite(Vector2 value, string label)
        {
            Assert.That(float.IsNaN(value.x) || float.IsNaN(value.y) || float.IsInfinity(value.x) || float.IsInfinity(value.y),
                Is.False, label + " must be finite.");
        }
    }
}
