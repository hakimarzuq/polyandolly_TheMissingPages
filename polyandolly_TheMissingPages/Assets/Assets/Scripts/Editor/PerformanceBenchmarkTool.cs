using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Editor Play Mode & Scene Composition benchmark harness for measuring before/after AAA optimization metrics.
    /// Does not modify any scene assets or Spawn scene objects.
    /// </summary>
    public static class PerformanceBenchmarkTool
    {
        private const string ArtifactScratchDir = @"C:\Users\kurai\.gemini\antigravity\brain\2faaa39e-0e3b-4a90-bae8-031a5d1f84ed\scratch";

        public static bool IsBenchmarkComplete { get; private set; }
        public static string LastBenchmarkSummary { get; private set; }
        public static string LastOutputPath { get; private set; }

        private static bool _isRunning;
        private static int _warmupFrames;
        private static int _targetSampleFrames;
        private static int _framesSeen;
        private static int _lastUnityFrameCount;
        private static int _savedVSyncCount;
        private static string _tag;
        private static string _sceneName;

        private static ProfilerRecorder _mainThreadRec;
        private static ProfilerRecorder _renderThreadRec;
        private static ProfilerRecorder _gcAllocRec;
        private static ProfilerRecorder _drawCallsRec;
        private static ProfilerRecorder _batchesRec;
        private static ProfilerRecorder _setPassRec;
        private static ProfilerRecorder _trianglesRec;
        private static ProfilerRecorder _verticesRec;
        private static ProfilerRecorder _totalMemoryRec;
        private static ProfilerRecorder _monoMemoryRec;

        private static readonly List<double> _mainMsSamples = new List<double>(256);
        private static readonly List<double> _renderMsSamples = new List<double>(256);
        private static readonly List<double> _gpuMsSamples = new List<double>(256);
        private static readonly List<double> _wallMsSamples = new List<double>(256);
        private static readonly List<long> _gcBytesSamples = new List<long>(256);
        private static readonly List<long> _drawCallsSamples = new List<long>(256);
        private static readonly List<long> _batchesSamples = new List<long>(256);
        private static readonly List<long> _setPassSamples = new List<long>(256);
        private static readonly List<long> _trisSamples = new List<long>(256);
        private static readonly List<long> _vertsSamples = new List<long>(256);
        private static readonly FrameTiming[] _frameTimings = new FrameTiming[4];

        [MenuItem("Tools/Performance/Run Play Mode Benchmark (Current Scene)")]
        public static void RunMenuPlayModeBenchmark()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[PerformanceBenchmarkTool] Enter Play Mode first before running the Play Mode benchmark.");
                return;
            }
            StartPlayModeBenchmark(60, 180, "manual");
        }

        [MenuItem("Tools/Performance/Audit Chapter Scenes Composition")]
        public static void RunMenuAuditAllChapters()
        {
            string report = AuditAllChapterScenesComposition("manual");
            Debug.Log(report);
        }

        public static string AuditAllChapterScenesComposition(string tag = "before")
        {
            string[] candidateScenes =
            {
                "Assets/Scenes/SC_Chapter1-Revisi.unity",
                "Assets/Scenes/SC_Chapter2-Revisi.unity",
                "Assets/Scenes/SC_Chapter3-Revisi.unity",
                "Assets/Scenes/SC_Chapter4-Revisi.unity",
                "Assets/Scenes/SC_Chapter5-Revisi.unity"
            };

            string originalScenePath = SceneManager.GetActiveScene().path;
            bool originalDirty = SceneManager.GetActiveScene().isDirty;
            if (originalDirty)
            {
                Debug.LogWarning("[PerformanceBenchmarkTool] Active scene has unsaved changes; auditing only active scene.");
                return CaptureSceneCompositionSummary(SceneManager.GetActiveScene());
            }

            Directory.CreateDirectory(ArtifactScratchDir);
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine($"  \"tag\": \"{EscapeJson(tag)}\",");
            sb.AppendLine($"  \"timestamp\": \"{DateTime.UtcNow:O}\",");
            sb.AppendLine("  \"scenes\": [");

            var logSummary = new StringBuilder();
            logSummary.AppendLine($"[PerformanceBenchmarkTool] Scene Composition Audit ({tag}):");

            bool first = true;
            foreach (string scenePath in candidateScenes)
            {
                if (!File.Exists(scenePath)) continue;
                Scene opened = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                SceneCompositionStats stats = CollectSceneCompositionStats(opened);

                if (!first) sb.AppendLine(",");
                first = false;
                sb.Append(FormatCompositionJson(stats, "    "));
                logSummary.AppendLine(
                    $"  - {stats.sceneName}: MeshRenderers={stats.meshRenderers}, Static={stats.staticMeshRenderers}, " +
                    $"ShadowCasters={stats.shadowCasters}, LODGroups={stats.lodGroups}, AudioSources={stats.audioSources} " +
                    $"(playOnAwake={stats.playOnAwakeAudioSources}), Particles={stats.particleSystems} (looping={stats.loopingParticleSystems}), " +
                    $"MonoBehaviours={stats.monoBehaviours}");
            }

            sb.AppendLine();
            sb.AppendLine("  ]");
            sb.AppendLine("}");

            if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }

            string outFile = Path.Combine(ArtifactScratchDir, $"scene_composition_{Sanitize(tag)}.json");
            File.WriteAllText(outFile, sb.ToString());
            Debug.Log(logSummary.ToString());
            return logSummary.ToString();
        }

        public static string CaptureSceneCompositionSummary(Scene scene)
        {
            SceneCompositionStats stats = CollectSceneCompositionStats(scene);
            return $"{stats.sceneName}: MeshRenderers={stats.meshRenderers}, Static={stats.staticMeshRenderers}, ShadowCasters={stats.shadowCasters}, AudioSources={stats.audioSources}, Particles={stats.particleSystems}";
        }

        public static void StartPlayModeBenchmark(int warmupFrames = 60, int sampleFrames = 180, string tag = "before")
        {
            if (!Application.isPlaying)
            {
                Debug.LogError("[PerformanceBenchmarkTool] Must be in Play Mode to run StartPlayModeBenchmark.");
                IsBenchmarkComplete = true;
                LastBenchmarkSummary = "ERROR: Not in Play Mode";
                return;
            }

            StopRecordersAndUnhook();

            _warmupFrames = Math.Max(0, warmupFrames);
            _targetSampleFrames = Math.Max(10, sampleFrames);
            _framesSeen = 0;
            _lastUnityFrameCount = -1;
            _tag = string.IsNullOrEmpty(tag) ? "run" : tag;
            _sceneName = SceneManager.GetActiveScene().name;

            _savedVSyncCount = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0;

            _mainMsSamples.Clear();
            _renderMsSamples.Clear();
            _gpuMsSamples.Clear();
            _wallMsSamples.Clear();
            _gcBytesSamples.Clear();
            _drawCallsSamples.Clear();
            _batchesSamples.Clear();
            _setPassSamples.Clear();
            _trisSamples.Clear();
            _vertsSamples.Clear();

            _mainThreadRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
            _renderThreadRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Render Thread", 1);
            _gcAllocRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            _drawCallsRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 1);
            _batchesRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count", 1);
            _setPassRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count", 1);
            _trianglesRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count", 1);
            _verticesRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count", 1);
            _totalMemoryRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory", 1);
            _monoMemoryRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Mono Used Size", 1);

            IsBenchmarkComplete = false;
            LastBenchmarkSummary = string.Empty;
            LastOutputPath = string.Empty;
            _isRunning = true;

            EditorApplication.update += OnEditorUpdateTick;
        }

        private static void OnEditorUpdateTick()
        {
            if (!_isRunning)
            {
                return;
            }

            if (!Application.isPlaying)
            {
                FinishBenchmark(aborted: true);
                return;
            }

            int currentFrame = Time.frameCount;
            if (currentFrame == _lastUnityFrameCount)
            {
                return;
            }
            _lastUnityFrameCount = currentFrame;
            _framesSeen++;

            if (_framesSeen <= _warmupFrames)
            {
                return;
            }

            FrameTimingManager.CaptureFrameTimings();
            uint timingsCount = FrameTimingManager.GetLatestTimings(1, _frameTimings);

            double wallMs = Time.unscaledDeltaTime * 1000.0;
            _wallMsSamples.Add(wallMs);

            double mainMs = _mainThreadRec.Valid && _mainThreadRec.LastValue > 0
                ? _mainThreadRec.LastValue / 1_000_000.0
                : (timingsCount > 0 && _frameTimings[0].cpuMainThreadFrameTime > 0
                    ? _frameTimings[0].cpuMainThreadFrameTime
                    : wallMs);
            _mainMsSamples.Add(mainMs);

            double renderMs = _renderThreadRec.Valid && _renderThreadRec.LastValue > 0
                ? _renderThreadRec.LastValue / 1_000_000.0
                : (timingsCount > 0 ? _frameTimings[0].cpuRenderThreadFrameTime : 0.0);
            _renderMsSamples.Add(renderMs);

            double gpuMs = timingsCount > 0 ? _frameTimings[0].gpuFrameTime : 0.0;
            if (gpuMs > 0.0) _gpuMsSamples.Add(gpuMs);

            long gcBytes = _gcAllocRec.Valid ? _gcAllocRec.LastValue : 0;
            _gcBytesSamples.Add(gcBytes);

            long dc = _drawCallsRec.Valid && _drawCallsRec.LastValue > 0 ? _drawCallsRec.LastValue : UnityStats.drawCalls;
            long batches = _batchesRec.Valid && _batchesRec.LastValue > 0 ? _batchesRec.LastValue : 0;
            long setPass = _setPassRec.Valid && _setPassRec.LastValue > 0 ? _setPassRec.LastValue : UnityStats.setPassCalls;
            long tris = _trianglesRec.Valid && _trianglesRec.LastValue > 0 ? _trianglesRec.LastValue : UnityStats.triangles;
            long verts = _verticesRec.Valid && _verticesRec.LastValue > 0 ? _verticesRec.LastValue : UnityStats.vertices;

            _drawCallsSamples.Add(dc);
            _batchesSamples.Add(batches);
            _setPassSamples.Add(setPass);
            _trisSamples.Add(tris);
            _vertsSamples.Add(verts);

            if (_wallMsSamples.Count >= _targetSampleFrames)
            {
                FinishBenchmark(aborted: false);
            }
        }

        private static void FinishBenchmark(bool aborted)
        {
            _isRunning = false;
            EditorApplication.update -= OnEditorUpdateTick;
            QualitySettings.vSyncCount = _savedVSyncCount;

            double totalMemMb = _totalMemoryRec.Valid ? _totalMemoryRec.LastValue / (1024.0 * 1024.0) : (UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024.0 * 1024.0));
            double monoMemMb = _monoMemoryRec.Valid ? _monoMemoryRec.LastValue / (1024.0 * 1024.0) : (UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / (1024.0 * 1024.0));

            DisposeRecorder(ref _mainThreadRec);
            DisposeRecorder(ref _renderThreadRec);
            DisposeRecorder(ref _gcAllocRec);
            DisposeRecorder(ref _drawCallsRec);
            DisposeRecorder(ref _batchesRec);
            DisposeRecorder(ref _setPassRec);
            DisposeRecorder(ref _trianglesRec);
            DisposeRecorder(ref _verticesRec);
            DisposeRecorder(ref _totalMemoryRec);
            DisposeRecorder(ref _monoMemoryRec);

            SceneCompositionStats comp = CollectSceneCompositionStats(SceneManager.GetActiveScene());

            ComputeStats(_wallMsSamples, out double wallAvg, out double wallP95, out double wallP99, out double wallMax);
            ComputeStats(_mainMsSamples, out double mainAvg, out double mainP95, out double mainP99, out double mainMax);
            ComputeStats(_renderMsSamples, out double renderAvg, out double renderP95, out _, out _);
            ComputeStats(_gpuMsSamples, out double gpuAvg, out double gpuP95, out _, out _);
            ComputeLongStats(_gcBytesSamples, out double gcAvg, out long gcP95, out long gcMax);
            ComputeLongStats(_drawCallsSamples, out double dcAvg, out _, out _);
            ComputeLongStats(_batchesSamples, out double batchAvg, out _, out _);
            ComputeLongStats(_setPassSamples, out double spAvg, out _, out _);
            ComputeLongStats(_trisSamples, out double trisAvg, out _, out _);
            ComputeLongStats(_vertsSamples, out double vertsAvg, out _, out _);

            double estFps = wallAvg > 0.001 ? 1000.0 / wallAvg : 0.0;

            Directory.CreateDirectory(ArtifactScratchDir);
            string outPath = Path.Combine(ArtifactScratchDir, $"perf_benchmark_{Sanitize(_sceneName)}_{Sanitize(_tag)}.json");

            var json = new StringBuilder();
            json.AppendLine("{");
            json.AppendLine($"  \"scene\": \"{EscapeJson(_sceneName)}\",");
            json.AppendLine($"  \"tag\": \"{EscapeJson(_tag)}\",");
            json.AppendLine($"  \"aborted\": {(aborted ? "true" : "false")},");
            json.AppendLine($"  \"sampleFrames\": {_wallMsSamples.Count},");
            json.AppendLine($"  \"wallFrameTimeMsAvg\": {F(wallAvg)},");
            json.AppendLine($"  \"wallFrameTimeMsP95\": {F(wallP95)},");
            json.AppendLine($"  \"wallFrameTimeMsP99\": {F(wallP99)},");
            json.AppendLine($"  \"wallFrameTimeMsMax\": {F(wallMax)},");
            json.AppendLine($"  \"fpsAvg\": {F(estFps)},");
            json.AppendLine($"  \"mainThreadMsAvg\": {F(mainAvg)},");
            json.AppendLine($"  \"mainThreadMsP95\": {F(mainP95)},");
            json.AppendLine($"  \"mainThreadMsP99\": {F(mainP99)},");
            json.AppendLine($"  \"mainThreadMsMax\": {F(mainMax)},");
            json.AppendLine($"  \"renderThreadMsAvg\": {F(renderAvg)},");
            json.AppendLine($"  \"renderThreadMsP95\": {F(renderP95)},");
            json.AppendLine($"  \"gpuFrameTimeMsAvg\": {F(gpuAvg)},");
            json.AppendLine($"  \"gpuFrameTimeMsP95\": {F(gpuP95)},");
            json.AppendLine($"  \"gcAllocBytesAvg\": {F(gcAvg)},");
            json.AppendLine($"  \"gcAllocBytesP95\": {gcP95},");
            json.AppendLine($"  \"gcAllocBytesMax\": {gcMax},");
            json.AppendLine($"  \"drawCallsAvg\": {F(dcAvg)},");
            json.AppendLine($"  \"batchesAvg\": {F(batchAvg)},");
            json.AppendLine($"  \"setPassAvg\": {F(spAvg)},");
            json.AppendLine($"  \"trianglesAvg\": {F(trisAvg)},");
            json.AppendLine($"  \"verticesAvg\": {F(vertsAvg)},");
            json.AppendLine($"  \"totalUsedMemoryMB\": {F(totalMemMb)},");
            json.AppendLine($"  \"monoUsedMemoryMB\": {F(monoMemMb)},");
            json.AppendLine("  \"composition\":");
            json.AppendLine(FormatCompositionJson(comp, "  "));
            json.AppendLine("}");

            File.WriteAllText(outPath, json.ToString());
            LastOutputPath = outPath;
            LastBenchmarkSummary =
                $"[{_sceneName} | {_tag} | {_wallMsSamples.Count}f] " +
                $"FPS~{estFps:F1} | Wall {wallAvg:F2}ms (P95 {wallP95:F2}, Max {wallMax:F2}) | " +
                $"Main {mainAvg:F2}ms (P95 {mainP95:F2}) | Render {renderAvg:F2}ms | GPU {gpuAvg:F2}ms | " +
                $"GC/frame Avg {gcAvg / 1024.0:F2}KB (Max {gcMax / 1024.0:F2}KB) | " +
                $"DC {dcAvg:F0}, Batches {batchAvg:F0}, SetPass {spAvg:F0}, Tris {trisAvg:F0} | " +
                $"Mem {totalMemMb:F1}MB (Mono {monoMemMb:F1}MB) | " +
                $"MeshR {comp.meshRenderers} (Static {comp.staticMeshRenderers}, ShadowCasters {comp.shadowCasters}), " +
                $"AudioSrc {comp.audioSources} (Playing {comp.playingAudioSources}), PS {comp.particleSystems}";

            Debug.Log($"[PerformanceBenchmarkTool] {LastBenchmarkSummary}\nSaved: {outPath}");
            IsBenchmarkComplete = true;
        }

        private static void StopRecordersAndUnhook()
        {
            EditorApplication.update -= OnEditorUpdateTick;
            _isRunning = false;
            DisposeRecorder(ref _mainThreadRec);
            DisposeRecorder(ref _renderThreadRec);
            DisposeRecorder(ref _gcAllocRec);
            DisposeRecorder(ref _drawCallsRec);
            DisposeRecorder(ref _batchesRec);
            DisposeRecorder(ref _setPassRec);
            DisposeRecorder(ref _trianglesRec);
            DisposeRecorder(ref _verticesRec);
            DisposeRecorder(ref _totalMemoryRec);
            DisposeRecorder(ref _monoMemoryRec);
        }

        private static void DisposeRecorder(ref ProfilerRecorder rec)
        {
            if (rec.Valid)
            {
                rec.Dispose();
            }
            rec = default;
        }

        private struct SceneCompositionStats
        {
            public string sceneName;
            public int meshRenderers;
            public int staticMeshRenderers;
            public int shadowCasters;
            public int lodGroups;
            public int audioSources;
            public int playOnAwakeAudioSources;
            public int playingAudioSources;
            public int particleSystems;
            public int loopingParticleSystems;
            public int monoBehaviours;
        }

        private static SceneCompositionStats CollectSceneCompositionStats(Scene scene)
        {
            var stats = new SceneCompositionStats { sceneName = scene.name };
            var roots = scene.GetRootGameObjects();
            var mrs = new List<MeshRenderer>(1024);
            var lods = new List<LODGroup>(64);
            var audios = new List<AudioSource>(256);
            var pss = new List<ParticleSystem>(64);
            var mbs = new List<MonoBehaviour>(1024);

            foreach (var root in roots)
            {
                root.GetComponentsInChildren(true, mrs);
                foreach (var mr in mrs)
                {
                    if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                    stats.meshRenderers++;
                    StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(mr.gameObject);
                    if ((flags & (StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic)) != 0 || mr.gameObject.isStatic)
                    {
                        stats.staticMeshRenderers++;
                    }
                    if (mr.shadowCastingMode != ShadowCastingMode.Off)
                    {
                        stats.shadowCasters++;
                    }
                }

                root.GetComponentsInChildren(true, lods);
                stats.lodGroups += lods.Count;

                root.GetComponentsInChildren(true, audios);
                foreach (var au in audios)
                {
                    stats.audioSources++;
                    if (au.playOnAwake) stats.playOnAwakeAudioSources++;
                    if (au.isPlaying) stats.playingAudioSources++;
                }

                root.GetComponentsInChildren(true, pss);
                foreach (var ps in pss)
                {
                    stats.particleSystems++;
                    if (ps.main.loop) stats.loopingParticleSystems++;
                }

                root.GetComponentsInChildren(true, mbs);
                foreach (var mb in mbs)
                {
                    if (mb != null && mb.enabled && mb.gameObject.activeInHierarchy)
                    {
                        stats.monoBehaviours++;
                    }
                }
            }

            return stats;
        }

        private static string FormatCompositionJson(SceneCompositionStats s, string indent)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"{indent}{{");
            sb.AppendLine($"{indent}  \"sceneName\": \"{EscapeJson(s.sceneName)}\",");
            sb.AppendLine($"{indent}  \"meshRenderers\": {s.meshRenderers},");
            sb.AppendLine($"{indent}  \"staticMeshRenderers\": {s.staticMeshRenderers},");
            sb.AppendLine($"{indent}  \"shadowCasters\": {s.shadowCasters},");
            sb.AppendLine($"{indent}  \"lodGroups\": {s.lodGroups},");
            sb.AppendLine($"{indent}  \"audioSources\": {s.audioSources},");
            sb.AppendLine($"{indent}  \"playOnAwakeAudioSources\": {s.playOnAwakeAudioSources},");
            sb.AppendLine($"{indent}  \"playingAudioSources\": {s.playingAudioSources},");
            sb.AppendLine($"{indent}  \"particleSystems\": {s.particleSystems},");
            sb.AppendLine($"{indent}  \"loopingParticleSystems\": {s.loopingParticleSystems},");
            sb.AppendLine($"{indent}  \"activeMonoBehaviours\": {s.monoBehaviours}");
            sb.Append($"{indent}}}");
            return sb.ToString();
        }

        private static void ComputeStats(List<double> source, out double avg, out double p95, out double p99, out double max)
        {
            avg = p95 = p99 = max = 0.0;
            if (source == null || source.Count == 0) return;

            var sorted = new List<double>(source);
            sorted.Sort();
            double sum = 0.0;
            for (int i = 0; i < sorted.Count; i++) sum += sorted[i];

            avg = sum / sorted.Count;
            p95 = sorted[Math.Min(sorted.Count - 1, (int)(sorted.Count * 0.95))];
            p99 = sorted[Math.Min(sorted.Count - 1, (int)(sorted.Count * 0.99))];
            max = sorted[sorted.Count - 1];
        }

        private static void ComputeLongStats(List<long> source, out double avg, out long p95, out long max)
        {
            avg = 0.0;
            p95 = max = 0;
            if (source == null || source.Count == 0) return;

            var sorted = new List<long>(source);
            sorted.Sort();
            long sum = 0;
            for (int i = 0; i < sorted.Count; i++) sum += sorted[i];

            avg = (double)sum / sorted.Count;
            p95 = sorted[Math.Min(sorted.Count - 1, (int)(sorted.Count * 0.95))];
            max = sorted[sorted.Count - 1];
        }

        private static string F(double v) => v.ToString("F3", CultureInfo.InvariantCulture);

        private static string Sanitize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "unnamed";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                sb.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_');
            }
            return sb.ToString();
        }

        private static string EscapeJson(string s)
        {
            return (s ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
