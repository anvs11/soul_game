using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Game.Diagnostics
{
    // Isolated CITY visual diagnostic storage: scoped directories, metadata sidecars,
    // galleries built only from files that exist, and local-link validation.
    internal static class CityVisualDiagnostics
    {
        [Serializable]
        internal sealed class CaptureMetadata
        {
            public string label;
            public string file;
            public string test;
            public string scenario;
            public string enemy;
            public string stage;
            public string family;
            public string scaleVariant;
            public string runId;
            public string commit;
            public int seed;
            public float frameTime;
            public float unscaledTime;
            public int imageWidth;
            public int imageHeight;
            public float cameraCenterX;
            public float cameraCenterY;
            public float cameraOrthoSize;
            public string recordedAtUtc;
            public string kind;
        }

        internal sealed class GalleryReport
        {
            public int galleries;
            public int images;
            public int brokenLinks;
            public string error;
            internal bool Ok => brokenLinks == 0 && string.IsNullOrEmpty(error);
        }

        private static readonly Regex AttributeLink = new Regex("(?:src|href)\\s*=\\s*[\"']([^\"']+)[\"']",
            RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly string RunStamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)
            + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);

        internal static string ScaleVariant { get; set; } = "1x";
        internal static int CurrentSeed { get; set; } = 0;
        internal static string RootOverride { get; set; }
        internal static string CurrentTest { get; private set; } = "unknown-test";
        internal static string CurrentScenario { get; private set; } = "general";

        internal static void EnsureTest(string test)
        {
            if (string.IsNullOrEmpty(test)) return;
            if (test != CurrentTest)
            {
                CurrentTest = test;
                ScaleVariant = "1x";
            }
        }

        internal static string RunId => RunStamp;

        internal static bool TryGetResultsRoot(out string root)
        {
            root = null;
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-testResults");
            if (index < 0 || index + 1 >= args.Length) return false;
            string file = args[index + 1];
            if (string.IsNullOrEmpty(file)) return false;
            root = Path.GetDirectoryName(Path.GetFullPath(file));
            return !string.IsNullOrEmpty(root);
        }

        internal static string ResultsRoot()
        {
            if (!string.IsNullOrEmpty(RootOverride)) return RootOverride;
            string root;
            if (TryGetResultsRoot(out root)) return root;
            return Path.Combine(Directory.GetParent(Application.dataPath).FullName, "TestResults", "diagnostics-unity");
        }

        internal static void BeginTest(string test, string scenario = null)
        {
            CurrentTest = Sanitize(string.IsNullOrEmpty(test) ? "unknown-test" : test);
            CurrentScenario = Sanitize(string.IsNullOrEmpty(scenario) ? CurrentTest : scenario);
            ScaleVariant = "1x";
        }

        internal static void SetScenario(string scenario) =>
            CurrentScenario = Sanitize(string.IsNullOrEmpty(scenario) ? CurrentTest : scenario);

        internal static string CaptureDirectory(string scenario = null, string variant = null, string test = null)
        {
            string root = ResultsRoot();
            string safeTest = Sanitize(string.IsNullOrEmpty(test) ? CurrentTest : test);
            string safeScenario = Sanitize(string.IsNullOrEmpty(scenario) ? CurrentScenario : scenario);
            string safeVariant = Sanitize(string.IsNullOrEmpty(variant) ? ScaleVariant : variant);
            return Path.Combine(root, "galleries", safeTest, safeScenario, safeVariant, RunStamp);
        }

        internal static bool SavePng(string label, byte[] png, int width, int height,
            Vector2 cameraCenter, float orthoSize, float frameTime, float unscaledTime,
            string scenario = null, string enemy = null, string stage = null, string family = null,
            string variant = null, int? seed = null, string kind = "visual-playmode", string test = null)
        {
            if (png == null || png.Length == 0) return false;
            string dir = CaptureDirectory(scenario, variant, test);
            string safeLabel = Sanitize(string.IsNullOrEmpty(label) ? "capture" : label);
            string file = Path.Combine(dir, safeLabel + ".png");
            string metadataFile = Path.Combine(dir, safeLabel + ".json");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(file, png);
            var metadata = new CaptureMetadata
            {
                label = safeLabel,
                file = safeLabel + ".png",
                test = string.IsNullOrEmpty(test) ? CurrentTest : Sanitize(test),
                scenario = string.IsNullOrEmpty(scenario) ? CurrentScenario : Sanitize(scenario),
                enemy = enemy ?? InferEnemy(scenario ?? CurrentScenario, safeLabel),
                stage = stage ?? InferStage(scenario ?? CurrentScenario, safeLabel),
                family = family ?? InferFamily(scenario ?? CurrentScenario, safeLabel),
                scaleVariant = string.IsNullOrEmpty(variant) ? ScaleVariant : variant,
                runId = RunStamp,
                commit = ResolveCommit(),
                seed = seed ?? CurrentSeed,
                frameTime = frameTime,
                unscaledTime = unscaledTime,
                imageWidth = width,
                imageHeight = height,
                cameraCenterX = cameraCenter.x,
                cameraCenterY = cameraCenter.y,
                cameraOrthoSize = orthoSize,
                recordedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                kind = kind
            };
            File.WriteAllText(metadataFile, JsonUtility.ToJson(metadata, true), new UTF8Encoding(false));
            BuildGallery(dir);
            return true;
        }

        private static string InferEnemy(string scenario, string label)
        {
            string text = (scenario ?? "") + "/" + (label ?? "");
            if (text.Contains("zone-0") || text.Contains("cart")) return "CartPusher";
            if (text.Contains("zone-1") || text.Contains("butcher")) return "MarketButcher";
            if (text.Contains("zone-2") || text.Contains("cleaner")) return "Cleaner";
            if (text.Contains("zone-3") || text.Contains("clerk") || text.Contains("staple")) return "Clerk";
            if (text.Contains("zone-4") || text.Contains("manhole")) return "ManholeThrower";
            if (text.Contains("zone-5") || text.Contains("rat") || text.Contains("thrower")) return "RatThrower";
            return "";
        }

        private static string InferStage(string scenario, string label)
        {
            string text = (scenario ?? "") + "/" + (label ?? "");
            var match = Regex.Match(text, "stage-(\\d+)");
            if (match.Success) return "stage-" + match.Groups[1].Value;
            if (text.Contains("roof") || text.Contains("helipad") || text.Contains("lift")) return "roof";
            return "";
        }

        private static string InferFamily(string scenario, string label)
        {
            string text = (scenario ?? "") + "/" + (label ?? "");
            if (text.Contains("item-0") || text.Contains("knife")) return "Knife";
            if (text.Contains("item-1") || text.Contains("katana")) return "Katana";
            if (text.Contains("item-2") || text.Contains("hammer")) return "Hammer";
            if (text.Contains("item-3") || text.Contains("pistol")) return "Pistol";
            if (text.Contains("item-4") || text.Contains("submachine") || text.Contains("smg")) return "SubmachineGun";
            if (text.Contains("item-5") || text.Contains("carbine")) return "Carbine";
            if (text.Contains("item-6") || text.Contains("rifle")) return "Rifle";
            if (text.Contains("item-7") || text.Contains("shotgun")) return "Shotgun";
            if (text.Contains("item-8") || text.Contains("bow")) return "Bow";
            return "";
        }

        // Moves existing files only: no capture pixels are ever fabricated here.
        internal static string BuildGallery(string directory)
        {
            Directory.CreateDirectory(directory);
            string index = Path.Combine(directory, "index.html");
            var images = Directory.GetFiles(directory, "*.png", SearchOption.TopDirectoryOnly)
                .OrderBy(Path.GetFileName, StringComparer.Ordinal).ToArray();
            var builder = new StringBuilder();
            builder.Append("<!doctype html><html lang=\"en\"><meta charset=\"utf-8\">");
            builder.Append("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
            builder.Append("<title>CITY diagnostic gallery</title>");
            builder.Append("<style>body{background:#12141d;color:#faf3e6;font:14px system-ui;margin:24px auto;max-width:1100px}");
            builder.Append("img{width:100%;image-rendering:pixelated;border:1px solid #323d53}");
            builder.Append(".grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(260px,1fr));gap:12px}");
            builder.Append("figure{margin:0}figcaption{color:#92ddc6;font-size:12px;word-break:break-all}");
            builder.Append("a{color:#92ddc6}</style>");
            builder.Append("<h1>CITY diagnostic gallery</h1><p>")
                .Append(Html(Path.GetFileName(Path.GetDirectoryName(directory)))).Append(" / ")
                .Append(Html(Path.GetFileName(directory))).Append("</p>");
            builder.Append("<p>Run id: ").Append(Html(RunStamp)).Append(". Images present in this directory: ")
                .Append(images.Length).Append(".</p><div class=\"grid\">");
            foreach (string file in images)
            {
                string name = Path.GetFileName(file);
                string caption = name;
                string sidecar = Path.ChangeExtension(file, ".json");
                if (File.Exists(sidecar))
                {
                    try
                    {
                        var metadata = JsonUtility.FromJson<CaptureMetadata>(File.ReadAllText(sidecar));
                        if (metadata != null && !string.IsNullOrEmpty(metadata.label))
                            caption = name + " | variant=" + metadata.scaleVariant + " | t=" +
                                metadata.frameTime.ToString("F2", CultureInfo.InvariantCulture) +
                                " | seed=" + metadata.seed.ToString(CultureInfo.InvariantCulture);
                    }
                    catch (Exception) { }
                }
                builder.Append("<figure><a href=\"").Append(Html(name)).Append("\"><img loading=\"lazy\" src=\"")
                    .Append(Html(name)).Append("\" alt=\"").Append(Html(name)).Append("\"></a><figcaption>")
                    .Append(Html(caption)).Append("</figcaption></figure>");
            }
            builder.Append("</div></html>");
            File.WriteAllText(index, builder.ToString(), new UTF8Encoding(false));
            return index;
        }

        internal static bool ValidateGalleryLinks(string directory, out string error)
        {
            error = null;
            string index = Path.Combine(directory, "index.html");
            if (!File.Exists(index)) { error = "Missing gallery index: " + index; return false; }
            string html = File.ReadAllText(index);
            foreach (Match match in AttributeLink.Matches(html))
            {
                string target = match.Groups[1].Value;
                if (string.IsNullOrEmpty(target) || target.StartsWith("#", StringComparison.Ordinal) ||
                    target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    target.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                    target.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
                    target.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
                    target.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase)) continue;
                string decoded = Uri.UnescapeDataString(target.Split('#', '?')[0]);
                string path = Path.GetFullPath(Path.Combine(directory, decoded.Replace('/', Path.DirectorySeparatorChar)));
                if (!File.Exists(path))
                {
                    error = "Broken local link in " + index + ": " + target;
                    return false;
                }
            }
            return true;
        }

        // Scans only directories that already contain captures; links point at existing files.
        internal static string BuildGalleryTree(string resultsRoot = null)
        {
            string root = resultsRoot ?? ResultsRoot();
            string galleries = Path.Combine(root, "galleries");
            Directory.CreateDirectory(galleries);
            var directories = Directory.Exists(galleries)
                ? Directory.GetDirectories(galleries, "*", SearchOption.AllDirectories)
                    .Where(d => Directory.GetFiles(d, "*.png", SearchOption.TopDirectoryOnly).Length > 0)
                    .OrderBy(d => d, StringComparer.Ordinal).ToArray()
                : Array.Empty<string>();
            var builder = new StringBuilder();
            builder.Append("<!doctype html><html lang=\"en\"><meta charset=\"utf-8\">");
            builder.Append("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
            builder.Append("<title>CITY diagnostic galleries</title>");
            builder.Append("<style>body{background:#12141d;color:#faf3e6;font:15px system-ui;margin:28px auto;max-width:1100px}");
            builder.Append("a{color:#92ddc6}li{margin:6px 0}</style>");
            builder.Append("<h1>CITY diagnostic galleries</h1><p>Existing capture directories: ")
                .Append(directories.Length).Append(".</p><ul>");
            foreach (string directory in directories)
            {
                if (BuildGalleryMissing(directory)) BuildGallery(directory);
                string relative = Path.GetRelativePath(galleries, directory).Replace('\\', '/');
                int count = Directory.GetFiles(directory, "*.png", SearchOption.TopDirectoryOnly).Length;
                builder.Append("<li><a href=\"").Append(Html(relative)).Append("/index.html\">")
                    .Append(Html(relative)).Append("</a> (").Append(count).Append(" images)</li>");
            }
            builder.Append("</ul></html>");
            string index = Path.Combine(galleries, "index.html");
            File.WriteAllText(index, builder.ToString(), new UTF8Encoding(false));
            return index;
        }

        private static bool BuildGalleryMissing(string directory)
        {
            string index = Path.Combine(directory, "index.html");
            if (!File.Exists(index)) return true;
            // Regenerate if the directory contents changed since the index was written.
            DateTime indexTime = File.GetLastWriteTimeUtc(index);
            foreach (string file in Directory.GetFiles(directory))
            {
                if (string.Equals(file, index, StringComparison.OrdinalIgnoreCase)) continue;
                if (File.GetLastWriteTimeUtc(file) > indexTime) return true;
            }
            return false;
        }

        internal static GalleryReport ValidateGalleryTree(string resultsRoot = null)
        {
            string root = resultsRoot ?? ResultsRoot();
            string galleries = Path.Combine(root, "galleries");
            var report = new GalleryReport();
            if (!File.Exists(Path.Combine(galleries, "index.html")))
            {
                report.error = "Missing gallery tree index under " + galleries;
                return report;
            }
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string directory in Directory.GetDirectories(galleries, "*", SearchOption.AllDirectories))
            {
                if (Directory.GetFiles(directory, "*.png", SearchOption.TopDirectoryOnly).Length == 0) continue;
                report.galleries++;
                report.images += Directory.GetFiles(directory, "*.png", SearchOption.TopDirectoryOnly).Length;
                string index = Path.Combine(directory, "index.html");
                if (!File.Exists(index)) { report.error = "Missing gallery index: " + index; report.brokenLinks++; continue; }
                seen.Add(Path.GetFullPath(index));
                string html = File.ReadAllText(index);
                foreach (Match match in AttributeLink.Matches(html))
                {
                    string target = match.Groups[1].Value;
                    if (string.IsNullOrEmpty(target) || target.StartsWith("#", StringComparison.Ordinal) ||
                        target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                        target.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                        target.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
                        target.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) continue;
                    string decoded = Uri.UnescapeDataString(target.Split('#', '?')[0]);
                    string path = Path.GetFullPath(Path.Combine(directory, decoded.Replace('/', Path.DirectorySeparatorChar)));
                    if (!File.Exists(path))
                    {
                        report.brokenLinks++;
                        report.error = "Broken local link in " + index + ": " + target;
                    }
                }
            }
            string rootIndex = Path.Combine(galleries, "index.html");
            foreach (Match match in AttributeLink.Matches(File.ReadAllText(rootIndex)))
            {
                string target = match.Groups[1].Value;
                if (target.StartsWith("#", StringComparison.Ordinal) ||
                    target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    target.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) continue;
                string decoded = Uri.UnescapeDataString(target.Split('#', '?')[0]);
                string path = Path.GetFullPath(Path.Combine(galleries, decoded.Replace('/', Path.DirectorySeparatorChar)));
                if (!File.Exists(path))
                {
                    report.brokenLinks++;
                    report.error = "Broken gallery-tree link: " + target;
                }
            }
            return report;
        }

        internal static bool ValidateAfterCapture(string directory, out string error)
        {
            bool ok = ValidateGalleryLinks(directory, out error);
            if (!ok) Debug.LogWarning("CITY gallery link check failed: " + error);
            return ok;
        }

        internal static string ResolveCommit()
        {
            try
            {
                string game = Directory.GetParent(Application.dataPath).FullName;
                string repo = Directory.GetParent(game).FullName;
                string git = Path.Combine(repo, ".git");
                string head = Path.Combine(git, "HEAD");
                if (!File.Exists(head)) return "unknown";
                string text = File.ReadAllText(head).Trim();
                if (!text.StartsWith("ref:", StringComparison.Ordinal)) return text;
                string reference = text.Substring(4).Trim();
                string refFile = Path.Combine(git, reference.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(refFile)) return File.ReadAllText(refFile).Trim();
                string packed = Path.Combine(git, "packed-refs");
                if (File.Exists(packed))
                    foreach (string line in File.ReadAllLines(packed))
                    {
                        if (line.StartsWith("#", StringComparison.Ordinal)) continue;
                        string[] parts = line.Split(' ');
                        if (parts.Length == 2 && parts[1].Trim() == reference) return parts[0].Trim();
                    }
            }
            catch (Exception) { }
            return "unknown";
        }

        // Optional video encode from existing ordered PNG frames. Never invents frames.
        internal static bool TryEncodeVideo(string directory, string prefix, string outputName, int framesPerSecond, out string message)
        {
            message = "ffmpeg unavailable; ordered PNG frames remain available";
            try
            {
                string ffmpeg = FindOnPath("ffmpeg.exe") ?? FindOnPath("ffmpeg");
                if (ffmpeg == null) return false;
                string pattern = Path.Combine(directory, prefix + "%04d.png");
                string output = Path.Combine(directory, outputName);
                var info = new ProcessStartInfo
                {
                    FileName = ffmpeg,
                    Arguments = "-y -framerate " + framesPerSecond.ToString(CultureInfo.InvariantCulture) +
                        " -i \"" + pattern + "\" -c:v libx264 -pix_fmt yuv420p \"" + output + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true
                };
                using (var process = Process.Start(info))
                {
                    if (process == null) return false;
                    if (!process.WaitForExit(30000)) { try { process.Kill(); } catch (Exception) { } return false; }
                    if (process.ExitCode == 0 && File.Exists(output)) { message = output; return true; }
                    message = "ffmpeg exited with " + process.ExitCode;
                }
            }
            catch (Exception error) { message = error.GetType().Name + ": " + error.Message; }
            return false;
        }

        private static string FindOnPath(string executable)
        {
            string path = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string part in path.Split(Path.PathSeparator))
            {
                if (string.IsNullOrWhiteSpace(part)) continue;
                try
                {
                    string candidate = Path.Combine(part.Trim('"'), executable);
                    if (File.Exists(candidate)) return candidate;
                }
                catch (Exception) { }
            }
            return null;
        }

        internal static string Sanitize(string value)
        {
            if (string.IsNullOrEmpty(value)) return "unknown";
            var builder = new StringBuilder(value.Length);
            foreach (char c in value)
            {
                if (char.IsLetterOrDigit(c) || c is '-' or '_' or '.') builder.Append(c);
                else builder.Append('_');
            }
            string result = builder.ToString().Trim('_');
            return result.Length == 0 ? "unknown" : result;
        }

        private static string Html(string value) => (value ?? "")
            .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#39;");
    }
}
