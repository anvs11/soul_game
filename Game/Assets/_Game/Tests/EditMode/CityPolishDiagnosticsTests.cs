using System.IO;
using Game.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class CityPolishDiagnosticsTests
    {
        [Test]
        public void CityVisualDiagnostics_IsolatesCapturesAndValidatesLocalLinks()
        {
            string game = Directory.GetParent(Application.dataPath).FullName;
            string root = Path.Combine(game, "TestResults", "polish01-edit-" + System.Guid.NewGuid().ToString("N"));
            string previous = CityVisualDiagnostics.RootOverride;
            try
            {
                CityVisualDiagnostics.RootOverride = root;
                byte[] png = { 1, 2, 3, 4 };
                Assert.IsTrue(CityVisualDiagnostics.SavePng("frame-00", png, 640, 360, new Vector2(1, 2), 3f,
                    1.5f, 1.6f, scenario: "scene-a", enemy: "Clerk", stage: "stage-1", variant: "1x",
                    seed: 17, test: "TestA"));
                Assert.IsTrue(CityVisualDiagnostics.SavePng("frame-00", png, 640, 360, new Vector2(1, 2), 3f,
                    0.75f, 1.6f, scenario: "scene-a", enemy: "Clerk", stage: "stage-1", variant: "0.5x",
                    seed: 17, test: "TestA"));
                Assert.IsTrue(CityVisualDiagnostics.SavePng("frame-00", png, 640, 360, new Vector2(1, 2), 3f,
                    2.5f, 2.6f, scenario: "scene-a", variant: "1x", seed: 42, test: "TestB"));

                string dirA1 = CityVisualDiagnostics.CaptureDirectory("scene-a", "1x", "TestA");
                string dirAHalf = CityVisualDiagnostics.CaptureDirectory("scene-a", "0.5x", "TestA");
                string dirB1 = CityVisualDiagnostics.CaptureDirectory("scene-a", "1x", "TestB");
                Assert.That(dirA1, Is.Not.EqualTo(dirAHalf));
                Assert.That(dirA1, Is.Not.EqualTo(dirB1));
                Assert.IsTrue(File.Exists(Path.Combine(dirA1, "frame-00.png")));
                Assert.IsTrue(File.Exists(Path.Combine(dirAHalf, "frame-00.png")));
                Assert.IsTrue(File.Exists(Path.Combine(dirB1, "frame-00.png")));

                var metadata = JsonUtility.FromJson<CityVisualDiagnostics.CaptureMetadata>(
                    File.ReadAllText(Path.Combine(dirA1, "frame-00.json")));
                Assert.That(metadata.test, Is.EqualTo("TestA"));
                Assert.That(metadata.scenario, Is.EqualTo("scene-a"));
                Assert.That(metadata.enemy, Is.EqualTo("Clerk"));
                Assert.That(metadata.stage, Is.EqualTo("stage-1"));
                Assert.That(metadata.scaleVariant, Is.EqualTo("1x"));
                Assert.That(metadata.seed, Is.EqualTo(17));
                Assert.That(metadata.imageWidth, Is.EqualTo(640));
                Assert.That(metadata.imageHeight, Is.EqualTo(360));
                Assert.That(metadata.cameraCenterX, Is.EqualTo(1f));
                Assert.That(metadata.cameraOrthoSize, Is.EqualTo(3f));
                Assert.That(metadata.frameTime, Is.EqualTo(1.5f));
                Assert.That(metadata.commit, Is.Not.Empty);
                Assert.That(metadata.runId, Is.Not.Empty);

                var halfMetadata = JsonUtility.FromJson<CityVisualDiagnostics.CaptureMetadata>(
                    File.ReadAllText(Path.Combine(dirAHalf, "frame-00.json")));
                Assert.That(halfMetadata.scaleVariant, Is.EqualTo("0.5x"));

                string error;
                Assert.IsTrue(CityVisualDiagnostics.ValidateGalleryLinks(dirA1, out error), error);
                string html = File.ReadAllText(Path.Combine(dirA1, "index.html"));
                Assert.That(html, Does.Contain("frame-00.png"));
                Assert.IsFalse(html.Contains("missing.png"));

                CityVisualDiagnostics.BuildGalleryTree(root);
                var report = CityVisualDiagnostics.ValidateGalleryTree(root);
                Assert.That(report.Ok, Is.True, report.error);
                Assert.That(report.galleries, Is.EqualTo(3));
                Assert.That(report.images, Is.EqualTo(3));
                Assert.That(File.Exists(Path.Combine(root, "galleries", "index.html")), Is.True);

                File.Delete(Path.Combine(dirAHalf, "frame-00.png"));
                Assert.IsFalse(CityVisualDiagnostics.ValidateGalleryLinks(dirAHalf, out error));
                Assert.That(error, Does.Contain("frame-00.png"));
            }
            finally
            {
                CityVisualDiagnostics.RootOverride = previous;
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Test]
        public void CityVisualDiagnostics_GalleryUsesExistingFilesOnly()
        {
            string game = Directory.GetParent(Application.dataPath).FullName;
            string directory = Path.Combine(game, "TestResults", "polish01-gallery-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, "b.png"), new byte[] { 1 });
                File.WriteAllBytes(Path.Combine(directory, "a.png"), new byte[] { 2 });
                string index = CityVisualDiagnostics.BuildGallery(directory);
                string html = File.ReadAllText(index);
                Assert.That(html, Does.Contain("src=\"a.png\""));
                Assert.That(html, Does.Contain("src=\"b.png\""));
                Assert.That(html, Does.Not.Contain("c.png"));
                string error;
                Assert.IsTrue(CityVisualDiagnostics.ValidateGalleryLinks(directory, out error), error);
                Assert.That(html.IndexOf("a.png", System.StringComparison.Ordinal),
                    Is.LessThan(html.IndexOf("b.png", System.StringComparison.Ordinal)));
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }
    }
}
