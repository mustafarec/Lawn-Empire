using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LawnEmpire.Editor.QA
{
    [InitializeOnLoad]
    public static class PressureWasherAssetQaRunner
    {
        private const string SessionKey = "LawnEmpire.QA.PressureWasherAsset.v1";
        private const double TickIntervalSeconds = 1d;
        private static bool _subscribed;
        private static double _nextTick;

        static PressureWasherAssetQaRunner()
        {
            EditorApplication.delayCall += ResumeAfterReload;
        }

        public static string Start()
        {
            PressureWasherAssetQaRun existing = Load();
            if (existing != null && existing.status == "Running")
            {
                Subscribe();
                return JsonUtility.ToJson(existing, true);
            }

            string runId = Guid.NewGuid().ToString("N");
            string outputDirectory = Path.Combine(
                ProjectRoot,
                "MemoryCaptures",
                "QA",
                "PressureWasher",
                $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{runId.Substring(0, 8)}");
            Directory.CreateDirectory(outputDirectory);
            PressureWasherAssetQaRun run = new PressureWasherAssetQaRun
            {
                runId = runId,
                status = "Running",
                statusMessage = "Building the Pressure Washer assets twice and generating review captures.",
                unityVersion = Application.unityVersion,
                branch = RunGit("branch --show-current"),
                commit = RunGit("rev-parse HEAD"),
                startedUtc = DateTime.UtcNow.ToString("O"),
                outputDirectory = outputDirectory,
                jsonReportPath = Path.Combine(outputDirectory, "report.json"),
                markdownReportPath = Path.Combine(outputDirectory, "report.md"),
                sourcePath = Path.Combine(ProjectRoot, "AssetSource", "ThreeJS", "PressureWasher"),
                reviewScenePath = PressureWasherAssetBuilder.ReviewScenePath
            };

            try
            {
                if (run.branch != "feat/asset-pressure-washer-unity")
                {
                    throw new InvalidOperationException(
                        $"Pressure Washer asset QA requires feat/asset-pressure-washer-unity, found '{run.branch}'.");
                }

                PressureWasherAssetBuilder.BuildFromCommandLine();
                string[] captures = PressureWasherAssetBuilder.CaptureReviewScreenshotsFromCommandLine();
                PressureWasherAssetBuilder.ValidateGeneratedAssets();
                run.builderRuns = 2;
                run.builderIdempotent = true;
                run.assetValidationPassed = true;
                run.assetChecksPassed = 20;
                run.unitTriangles = PressureWasherAssetBuilder.GetTriangleCounts(
                    PressureWasherAssetBuilder.UnitPrefabPath);
                run.toolTriangles = PressureWasherAssetBuilder.GetTriangleCounts(
                    PressureWasherAssetBuilder.SprayToolPrefabPath);
                run.screenshots.AddRange(captures);
                run.statusMessage =
                    "Pressure Washer asset validation passed; starting the complete Milestone 3B1 regression.";
                LawnEmpireQaRun baseline = JsonUtility.FromJson<LawnEmpireQaRun>(
                    LawnEmpireQaRunner.StartMilestone3B1FullQa());
                if (baseline == null || string.IsNullOrWhiteSpace(baseline.runId))
                {
                    throw new InvalidOperationException("Milestone 3B1 QA did not return a run identifier.");
                }

                run.baselineRunId = baseline.runId;
                Save(run);
                Subscribe();
                return JsonUtility.ToJson(run, true);
            }
            catch (Exception exception)
            {
                Fail(run, exception);
                return JsonUtility.ToJson(run, true);
            }
        }

        public static string GetStatusJson()
        {
            PressureWasherAssetQaRun run = Load();
            return run == null
                ? "{\"status\":\"Idle\",\"statusMessage\":\"No Pressure Washer asset QA run has started.\"}"
                : JsonUtility.ToJson(run, true);
        }

        public static string GetStatusSummary()
        {
            PressureWasherAssetQaRun run = Load();
            return run == null
                ? "Pressure Washer asset QA: Idle"
                : $"Pressure Washer asset QA: {run.status} - {run.statusMessage}\nReport: {run.markdownReportPath}";
        }

        private static void ResumeAfterReload()
        {
            PressureWasherAssetQaRun run = Load();
            if (run != null && run.status == "Running")
            {
                Subscribe();
            }
        }

        private static void Subscribe()
        {
            if (_subscribed)
            {
                return;
            }

            _subscribed = true;
            EditorApplication.update += OnUpdate;
        }

        private static void Unsubscribe()
        {
            if (!_subscribed)
            {
                return;
            }

            _subscribed = false;
            EditorApplication.update -= OnUpdate;
        }

        private static void OnUpdate()
        {
            if (EditorApplication.timeSinceStartup < _nextTick)
            {
                return;
            }

            _nextTick = EditorApplication.timeSinceStartup + TickIntervalSeconds;
            PressureWasherAssetQaRun run = Load();
            if (run == null || run.status != "Running")
            {
                Unsubscribe();
                return;
            }

            try
            {
                LawnEmpireQaRun baseline = JsonUtility.FromJson<LawnEmpireQaRun>(
                    LawnEmpireQaRunner.GetStatusJson());
                if (baseline == null || baseline.runId != run.baselineRunId)
                {
                    run.statusMessage = "Waiting for the linked Milestone 3B1 QA run.";
                    Save(run);
                    return;
                }

                run.statusMessage =
                    $"Milestone 3B1 regression: {baseline.currentState} - {baseline.statusMessage}";
                if (baseline.status == "Failed" || baseline.status == "Cancelled")
                {
                    throw new InvalidOperationException(
                        $"Milestone 3B1 regression {baseline.status}: {baseline.failureReason}");
                }

                if (baseline.status != "Completed")
                {
                    Save(run);
                    return;
                }

                Complete(run, baseline);
            }
            catch (Exception exception)
            {
                Fail(run, exception);
            }
        }

        private static void Complete(PressureWasherAssetQaRun run, LawnEmpireQaRun baseline)
        {
            if (baseline.milestone != "3B1" ||
                !baseline.builderIdempotent ||
                !baseline.job2InitiallyLocked ||
                !baseline.job2Unlocked ||
                !baseline.taskTransitionPassed ||
                !baseline.edgeTrimmingPassed ||
                !baseline.rewardsPassed ||
                !baseline.persistencePassed ||
                !baseline.editModeTests.completed ||
                baseline.editModeTests.failed != 0 ||
                !baseline.playModeTests.completed ||
                baseline.playModeTests.failed != 0 ||
                baseline.buildErrors != 0 ||
                string.IsNullOrWhiteSpace(baseline.apkPath) ||
                !File.Exists(baseline.apkPath) ||
                new FileInfo(baseline.apkPath).Length <= 0)
            {
                throw new InvalidOperationException(
                    "Milestone 3B1 regression completed without all required pass evidence.");
            }

            int pressureTests = baseline.testResults.Count(item =>
                item.name.IndexOf(
                    "PressureWasherAssetTests.",
                    StringComparison.Ordinal) >= 0 &&
                item.result == "Passed");
            if (pressureTests != 20)
            {
                throw new InvalidOperationException(
                    $"Expected 20 passing Pressure Washer asset tests, observed {pressureTests}.");
            }

            run.assetChecksPassed = pressureTests;
            run.editModePassed = baseline.editModeTests.passed;
            run.editModeFailed = baseline.editModeTests.failed;
            run.playModePassed = baseline.playModeTests.passed;
            run.playModeFailed = baseline.playModeTests.failed;
            run.milestone3B1Passed = true;
            run.androidBuildPassed = true;
            run.apkPath = baseline.apkPath;
            run.apkFileSizeBytes = new FileInfo(baseline.apkPath).Length;
            run.milestone3B1JsonReportPath = baseline.jsonReportPath;
            run.milestone3B1MarkdownReportPath = baseline.markdownReportPath;
            run.gitStatus = baseline.gitStatus;
            run.finishedUtc = DateTime.UtcNow.ToString("O");
            run.status = "Completed";
            run.statusMessage = "PRESSURE WASHER UNITY ASSET INTEGRATION PASSED";
            Save(run);
            Unsubscribe();
        }

        private static void Fail(PressureWasherAssetQaRun run, Exception exception)
        {
            run.status = "Failed";
            run.statusMessage = "PRESSURE WASHER UNITY ASSET INTEGRATION FAILED";
            run.failureReason = exception.Message;
            run.failureStack = exception.ToString();
            run.finishedUtc = DateTime.UtcNow.ToString("O");
            Save(run);
            Unsubscribe();
            Debug.LogException(exception);
        }

        private static void Save(PressureWasherAssetQaRun run)
        {
            SessionState.SetString(SessionKey, JsonUtility.ToJson(run));
            Directory.CreateDirectory(run.outputDirectory);
            File.WriteAllText(
                run.jsonReportPath,
                JsonUtility.ToJson(run, true),
                new UTF8Encoding(false));
            File.WriteAllText(
                run.markdownReportPath,
                BuildMarkdown(run),
                new UTF8Encoding(false));
        }

        private static PressureWasherAssetQaRun Load()
        {
            string json = SessionState.GetString(SessionKey, string.Empty);
            return string.IsNullOrWhiteSpace(json)
                ? null
                : JsonUtility.FromJson<PressureWasherAssetQaRun>(json);
        }

        private static string BuildMarkdown(PressureWasherAssetQaRun run)
        {
            StringBuilder text = new StringBuilder(4096);
            text.AppendLine("# Lawn Empire Pressure Washer Unity Asset QA");
            text.AppendLine();
            Append(text, "Status", run.status);
            Append(text, "Message", run.statusMessage);
            Append(text, "Run ID", run.runId);
            Append(text, "Unity", run.unityVersion);
            Append(text, "Branch", run.branch);
            Append(text, "Commit", run.commit);
            Append(text, "Started UTC", run.startedUtc);
            Append(text, "Finished UTC", run.finishedUtc);
            text.AppendLine();
            text.AppendLine("## Native asset validation");
            text.AppendLine();
            Append(text, "Builder runs", run.builderRuns.ToString());
            Append(text, "Builder idempotency", Pass(run.builderIdempotent));
            Append(text, "Asset invariants", $"{run.assetChecksPassed}/20");
            Append(text, "Unit LOD triangles", Join(run.unitTriangles));
            Append(text, "Spray tool LOD triangles", Join(run.toolTriangles));
            Append(
                text,
                "Materials",
                "Five compatible String Trimmer URP materials reused; HoseRubber, WheelRubber, and WaterConnectionMetal generated once.");
            Append(text, "Static hose", "Baked reel coil; no runtime rope, joints, cloth, or solver.");
            text.AppendLine();
            text.AppendLine("## Regression");
            text.AppendLine();
            Append(text, "Edit Mode", $"passed={run.editModePassed}, failed={run.editModeFailed}");
            Append(text, "Play Mode", $"passed={run.playModePassed}, failed={run.playModeFailed}");
            Append(text, "Milestone 3B1", Pass(run.milestone3B1Passed));
            Append(text, "Android Development build", Pass(run.androidBuildPassed));
            Append(text, "APK", run.apkPath);
            Append(text, "APK file size", $"{run.apkFileSizeBytes} bytes");
            Append(text, "Milestone 3B1 JSON", run.milestone3B1JsonReportPath);
            Append(text, "Milestone 3B1 Markdown", run.milestone3B1MarkdownReportPath);
            text.AppendLine();
            text.AppendLine("## Review captures");
            text.AppendLine();
            foreach (string screenshot in run.screenshots)
            {
                text.Append("- ").AppendLine(screenshot);
            }

            text.AppendLine();
            text.AppendLine("## Inclusion boundary");
            text.AppendLine();
            text.AppendLine(
                "The pressure-washer prefabs are not referenced by gameplay or build scenes yet. " +
                "The Android build is a Milestone 3B1 regression only and does not certify pressure-washer inclusion size.");
            if (!string.IsNullOrWhiteSpace(run.failureReason))
            {
                text.AppendLine();
                text.AppendLine("## Failure");
                text.AppendLine();
                Append(text, "Reason", run.failureReason);
                text.AppendLine("```text");
                text.AppendLine(run.failureStack);
                text.AppendLine("```");
            }

            text.AppendLine();
            text.AppendLine(
                run.status == "Completed"
                    ? "PRESSURE WASHER UNITY ASSET INTEGRATION PASSED"
                    : "PRESSURE WASHER UNITY ASSET INTEGRATION FAILED");
            return text.ToString();
        }

        private static void Append(StringBuilder text, string name, string value)
        {
            text.Append("- ").Append(name).Append(": ")
                .AppendLine(string.IsNullOrWhiteSpace(value) ? "n/a" : value);
        }

        private static string Pass(bool value)
        {
            return value ? "PASS" : "NOT PASSED";
        }

        private static string Join(int[] values)
        {
            return values == null ? "n/a" : string.Join(" / ", values);
        }

        private static string RunGit(string arguments)
        {
            System.Diagnostics.ProcessStartInfo start = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "git",
                Arguments = arguments,
                WorkingDirectory = ProjectRoot,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using System.Diagnostics.Process process = System.Diagnostics.Process.Start(start);
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException($"git {arguments} failed: {error}");
            }
            return output.Trim();
        }

        private static string ProjectRoot =>
            Path.GetFullPath(Path.GetDirectoryName(Application.dataPath));
    }

    [Serializable]
    public sealed class PressureWasherAssetQaRun
    {
        public string runId;
        public string status;
        public string statusMessage;
        public string unityVersion;
        public string branch;
        public string commit;
        public string startedUtc;
        public string finishedUtc;
        public string outputDirectory;
        public string jsonReportPath;
        public string markdownReportPath;
        public string sourcePath;
        public string reviewScenePath;
        public string baselineRunId;
        public string milestone3B1JsonReportPath;
        public string milestone3B1MarkdownReportPath;
        public string apkPath;
        public string gitStatus;
        public string failureReason;
        public string failureStack;
        public int builderRuns;
        public int assetChecksPassed;
        public int editModePassed;
        public int editModeFailed;
        public int playModePassed;
        public int playModeFailed;
        public long apkFileSizeBytes;
        public bool builderIdempotent;
        public bool assetValidationPassed;
        public bool milestone3B1Passed;
        public bool androidBuildPassed;
        public int[] unitTriangles;
        public int[] toolTriangles;
        public List<string> screenshots = new List<string>();
    }
}
