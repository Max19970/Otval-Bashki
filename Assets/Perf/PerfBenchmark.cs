using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Otval.Perf
{
    /// <summary>
    /// Command-line driven benchmark harness for the "before/after" optimization measurements.
    /// Usage: OtvalBashki.exe -perfbench report.json [-perfscene Main] [-perfwarmup 5] [-perfduration 20]
    /// Without -perfbench the component is never created and the game runs normally.
    /// </summary>
    public sealed class PerfBenchmark : MonoBehaviour
    {
        private string _reportPath;
        private string _sceneName = "Main";
        private float _warmupSeconds = 5f;
        private float _durationSeconds = 20f;
        private string _label = "";
        private string _disableTypes = "";
        private bool _stats = false;
        private string _tweak = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            string path = null;
            string scene = "Main";
            string label = "";
            string disableTypes = "";
            bool stats = false;
            string tweak = "";
            float warmup = 5f;
            float duration = 20f;

            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-perfbench" && i + 1 < args.Length) path = args[i + 1];
                else if (args[i] == "-perfscene" && i + 1 < args.Length) scene = args[i + 1];
                else if (args[i] == "-perflabel" && i + 1 < args.Length) label = args[i + 1];
                else if (args[i] == "-perfoff" && i + 1 < args.Length) disableTypes = args[i + 1];
                else if (args[i] == "-perfstats") { stats = true; }
                else if (args[i] == "-perftweak" && i + 1 < args.Length) tweak = args[i + 1];
                else if (args[i] == "-perfwarmup" && i + 1 < args.Length)
                    float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out warmup);
                else if (args[i] == "-perfduration" && i + 1 < args.Length)
                    float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out duration);
            }

            if (string.IsNullOrEmpty(path)) return;

            var go = new GameObject("[PerfBenchmark]");
            DontDestroyOnLoad(go);
            var bench = go.AddComponent<PerfBenchmark>();
            bench._reportPath = path;
            bench._sceneName = scene;
            bench._label = label;
            bench._disableTypes = disableTypes;
            bench._stats = stats;
            bench._tweak = tweak;
            bench._warmupSeconds = warmup;
            bench._durationSeconds = duration;
        }

        private static void DisableComponentsByTypeName(string typeName)
        {
            if (string.IsNullOrEmpty(typeName)) return;
            if (typeName == "ALL_BEHAVIOURS")
            {
                var all = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                int cnt = 0;
                foreach (var mb in all) { if (mb != null && !(mb is PerfBenchmark) && mb.enabled) { mb.enabled = false; cnt++; } }
                Debug.Log("PerfBenchmark: disabled behaviours " + cnt);
                return;
            }
            if (typeName == "ALL_CANVAS")
            {
                var cs = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var c in cs) c.enabled = false;
                Debug.Log("PerfBenchmark: disabled canvases " + cs.Length);
                return;
            }
            if (typeName == "ALL_ANIMATOR")
            {
                var ans = UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var a in ans) a.enabled = false;
                Debug.Log("PerfBenchmark: disabled animators " + ans.Length);
                return;
            }
            if (typeName == "ALL_AUDIO")
            {
                var aus = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var a in aus) a.enabled = false;
                Debug.Log("PerfBenchmark: disabled audio " + aus.Length);
                return;
            }
            Type t = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                t = asm.GetType(typeName, false, true);
                if (t != null) break;
                foreach (var candidate in asm.GetTypes())
                {
                    if (candidate.Name == typeName) { t = candidate; break; }
                }
                if (t != null) break;
            }
            if (t == null) { Debug.Log("PerfBenchmark: type not found " + typeName); return; }
            var objs = UnityEngine.Object.FindObjectsByType(t, FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var o in objs)
            {
                var b = o as Behaviour;
                if (b != null) b.enabled = false;
                else { var r = o as Renderer; if (r != null) r.enabled = false; }
            }
            Debug.Log("PerfBenchmark: disabled " + typeName + " x" + objs.Length);
        }

        private IEnumerator Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;

            float startupTime = Time.realtimeSinceStartup;

            AsyncOperation loadOp = SceneManager.LoadSceneAsync(_sceneName, LoadSceneMode.Single);
            while (loadOp != null && !loadOp.isDone) yield return null;
            yield return null;
            float loadMs = (Time.realtimeSinceStartup - startupTime) * 1000f;

            if (!string.IsNullOrEmpty(_tweak))
            {
                foreach (string t in _tweak.Split(','))
                {
                    string key = t.Trim().ToLowerInvariant();
                    if (key == "noshadow") { QualitySettings.shadows = ShadowQuality.Disable; Debug.Log("PerfBenchmark: shadows disabled"); }
                    else if (key == "nopp")
                    {
                        var cams = Camera.allCameras;
                        foreach (var c in cams)
                        {
                            var d = c.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                            if (d != null) d.renderPostProcessing = false;
                        }
                        Debug.Log("PerfBenchmark: post processing disabled for " + cams.Length + " cameras");
                    }
                    else if (key == "noaddlight") { QualitySettings.pixelLightCount = 0; Debug.Log("PerfBenchmark: pixelLightCount=0"); }
                }
            }

            if (_stats)
            {
                var all = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                var dict = new Dictionary<string, int>();
                foreach (var mb in all) { if (mb == null) continue; string k = mb.GetType().Name; dict.TryGetValue(k, out int c); dict[k] = c + 1; }
                var keys = new List<string>(dict.Keys); keys.Sort((a, b) => dict[b].CompareTo(dict[a]));
                var sbs = new StringBuilder();
                foreach (var k in keys) sbs.AppendLine(k + " " + dict[k]);
                sbs.AppendLine("TOTAL " + all.Length);
                File.WriteAllText(_reportPath + ".stats.txt", sbs.ToString());
            }

            if (!string.IsNullOrEmpty(_disableTypes))
            {
                foreach (string name in _disableTypes.Split(','))
                {
                    DisableComponentsByTypeName(name.Trim());
                }
            }

            yield return new WaitForSecondsRealtime(_warmupSeconds);
            ScreenCapture.CaptureScreenshot(Path.ChangeExtension(_reportPath, ".png"));
            yield return new WaitForEndOfFrame();

            ProfilerRecorder drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            ProfilerRecorder setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            ProfilerRecorder triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            ProfilerRecorder vertices = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count");
            ProfilerRecorder gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            bool gcValid = gcAlloc.Valid;

            var frameMs = new List<float>(4096);
            double drawSum = 0, setPassSum = 0, triSum = 0, vertSum = 0;
            long gcAllocSum = 0;
            int drawN = 0, setPassN = 0, triN = 0, vertN = 0, gcN = 0;
            long managedAllocTotal = 0;
            long allocMark = GC.GetAllocatedBytesForCurrentThread();

            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < _durationSeconds)
            {
                frameMs.Add(Time.unscaledDeltaTime * 1000f);

                if (drawCalls.Valid) { drawSum += drawCalls.LastValue; drawN++; }
                if (setPass.Valid) { setPassSum += setPass.LastValue; setPassN++; }
                if (triangles.Valid) { triSum += triangles.LastValue; triN++; }
                if (vertices.Valid) { vertSum += vertices.LastValue; vertN++; }
                if (gcAlloc.Valid) { gcAllocSum += gcAlloc.LastValue; gcN++; }

                long now = GC.GetAllocatedBytesForCurrentThread();
                managedAllocTotal += now - allocMark;
                allocMark = now;

                yield return null;
            }

            float elapsed = Time.realtimeSinceStartup - t0;
            int n = frameMs.Count;

            // --- statistics ---
            double sum = 0;
            float min = float.MaxValue, max = 0;
            foreach (float f in frameMs) { sum += f; if (f < min) min = f; if (f > max) max = f; }
            double avg = n > 0 ? sum / n : 0;

            var sorted = new List<float>(frameMs);
            sorted.Sort();
            float P(double p) => n > 0 ? sorted[Math.Min(n - 1, Math.Max(0, (int)Math.Round(p * (n - 1))))] : 0f;
            float median = P(0.5);
            float p95 = P(0.95);
            float p99 = P(0.99);
            // 1% low: average of the slowest 1% frames
            int lowCount = Math.Max(1, n / 100);
            double lowSum = 0;
            for (int i = n - lowCount; i < n; i++) lowSum += sorted[i];
            double low1Avg = lowCount > 0 ? lowSum / lowCount : 0;

            double avgFps = avg > 0 ? 1000.0 / avg : 0;
            double low1Fps = low1Avg > 0 ? 1000.0 / low1Avg : 0;

            var sbSeries = new StringBuilder();
            sbSeries.Append("[");
            double bucketSum = 0; int bucketN = 0; bool firstBucket = true;
            for (int i = 0; i < n; i++)
            {
                bucketSum += frameMs[i]; bucketN++;
                if (bucketN >= 30) // ~0.5s at 60fps: use fixed frame count buckets
                {
                    if (!firstBucket) sbSeries.Append(", ");
                    sbSeries.Append((1000.0 / (bucketSum / bucketN)).ToString("F1", CultureInfo.InvariantCulture));
                    firstBucket = false; bucketSum = 0; bucketN = 0;
                }
            }
            sbSeries.Append("]");

            var sb = new StringBuilder();
            sb.Append("{\n");
            void Add(string k, string v, bool last = false) { sb.Append("  \"").Append(k).Append("\": ").Append(v); sb.Append(last ? "\n" : ",\n"); }
            void AddNum(string k, double v, bool last = false) { Add(k, v.ToString("R", CultureInfo.InvariantCulture), last); }
            void AddStr(string k, string v, bool last = false) { Add(k, "\"" + (v ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"", last); }

            AddStr("label", _label);
            AddStr("time", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            AddStr("unityVersion", Application.unityVersion);
            AddStr("scene", _sceneName);
            AddStr("fpsSeries30f", sbSeries.ToString());
            AddStr("resolution", Screen.width + "x" + Screen.height + (Screen.fullScreen ? " fullscreen" : " windowed"));
            AddStr("quality", QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : "");
            AddStr("graphics", SystemInfo.graphicsDeviceName + " / " + SystemInfo.graphicsDeviceVersion);
            AddStr("processor", SystemInfo.processorType);
            AddStr("os", SystemInfo.operatingSystem);
            AddNum("loadMs", loadMs);
            AddNum("durationS", elapsed);
            AddNum("frames", n);
            AddNum("avgFps", avgFps);
            AddNum("low1Fps", low1Fps);
            AddNum("avgMs", avg);
            AddNum("medianMs", median);
            AddNum("p95Ms", p95);
            AddNum("p99Ms", p99);
            AddNum("minMs", min);
            AddNum("maxMs", max);
            AddNum("drawCallsAvg", drawN > 0 ? drawSum / drawN : 0);
            AddNum("setPassAvg", setPassN > 0 ? setPassSum / setPassN : 0);
            AddNum("trianglesAvg", triN > 0 ? triSum / triN : 0);
            AddNum("verticesAvg", vertN > 0 ? vertSum / vertN : 0);
            AddNum("gcAllocPerFrameBytes", gcN > 0 ? (double)gcAllocSum / gcN : 0);
            AddNum("gcAllocTotalBytes", gcN > 0 ? (double)gcAllocSum : 0);
            AddStr("gcRecorderValid", gcValid.ToString());
            AddNum("managedAllocPerFrameBytes", n > 0 ? (double)managedAllocTotal / n : 0);
            AddNum("managedAllocTotalBytes", managedAllocTotal);
            AddNum("totalAllocatedMB", UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576.0);
            AddNum("totalReservedMB", UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1048576.0);
            AddNum("monoUsedMB", UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / 1048576.0);
            AddNum("monoHeapMB", UnityEngine.Profiling.Profiler.GetMonoHeapSizeLong() / 1048576.0);
            AddNum("managedHeapMB", GC.GetTotalMemory(false) / 1048576.0, true);
            sb.Append("}\n");

            try
            {
                File.WriteAllText(_reportPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception e)
            {
                Debug.LogError("PerfBenchmark write failed: " + e);
            }

            drawCalls.Dispose(); setPass.Dispose(); triangles.Dispose(); vertices.Dispose(); gcAlloc.Dispose();

            Debug.Log("PERFBENCH_DONE " + _reportPath);
            Application.Quit(0);
        }
    }
}
