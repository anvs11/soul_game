using System.Collections;
using System.IO;
using Game.Diagnostics;
using Game.StreetMap;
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
    }
}
