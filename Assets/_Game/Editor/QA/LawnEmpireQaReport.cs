using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace LawnEmpire.Editor.QA
{
    public static class LawnEmpireQaReport
    {
        private const string LatestStatusFileName = "latest-status.json";
        private const string LatestReportPointerFileName = "latest-report-path.txt";

        public static string QaRoot =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Application.dataPath), "MemoryCaptures", "QA"));

        public static string LatestStatusPath => Path.Combine(QaRoot, LatestStatusFileName);
        public static string LatestReportPointerPath => Path.Combine(QaRoot, LatestReportPointerFileName);

        public static void Write(LawnEmpireQaRun run)
        {
            WriteState(run);
            File.WriteAllText(run.markdownReportPath, BuildMarkdown(run), new UTF8Encoding(false));
            File.WriteAllText(LatestReportPointerPath, run.markdownReportPath, new UTF8Encoding(false));
        }

        public static void WriteState(LawnEmpireQaRun run)
        {
            if (run == null || string.IsNullOrWhiteSpace(run.outputDirectory))
            {
                return;
            }

            Directory.CreateDirectory(run.outputDirectory);
            Directory.CreateDirectory(QaRoot);
            run.currentState = run.state.ToString();
            run.jsonReportPath = Path.Combine(run.outputDirectory, "report.json");
            run.markdownReportPath = Path.Combine(run.outputDirectory, "report.md");
            string json = JsonUtility.ToJson(run, true);
            File.WriteAllText(run.jsonReportPath, json, new UTF8Encoding(false));
            File.WriteAllText(LatestStatusPath, json, new UTF8Encoding(false));
        }

        private static string BuildMarkdown(LawnEmpireQaRun run)
        {
            StringBuilder text = new StringBuilder(8192);
            string milestone = string.IsNullOrWhiteSpace(run.milestone) ? "3A" : run.milestone;
            text.Append("# Lawn Empire Milestone ").Append(milestone).AppendLine(" Autonomous QA");
            text.AppendLine();
            Append(text, "Run ID", run.runId);
            Append(text, "Status", run.status);
            Append(text, "Current state", run.currentState);
            Append(text, "Message", run.statusMessage);
            Append(text, "Unity", run.unityVersion);
            Append(text, "MCP for Unity", run.mcpVersion);
            Append(text, "Branch", run.branch);
            Append(text, "Commit", run.commit);
            Append(text, "Started UTC", run.startTimeUtc);
            Append(text, "Finished UTC", run.finishTimeUtc);

            text.AppendLine();
            text.AppendLine("## Interactive validation");
            text.AppendLine();
            Append(text, "Builder idempotency", Pass(run.builderIdempotent));
            Append(text, "Build scenes", Pass(run.buildScenesValid));
            Append(text, "Boot to CompanyHub", Pass(run.bootToHubPassed));
            Append(text, "Hub to job", Pass(run.hubToJobPassed));
            Append(text, "Live job session", Pass(run.sessionPassed));
            Append(text, "Completion", Pass(run.completionPassed));
            Append(text, "Scoring", Pass(run.scoringPassed));
            Append(text, "Rewards", Pass(run.rewardsPassed));
            Append(text, "Save persistence", Pass(run.persistencePassed));
            if (milestone == "3B1")
            {
                Append(text, "Job 2 initially locked", Pass(run.job2InitiallyLocked));
                Append(text, "Job 2 unlocked", Pass(run.job2Unlocked));
                Append(text, "Mowing to trimming transition", Pass(run.taskTransitionPassed));
                Append(text, "Edge trimming", Pass(run.edgeTrimmingPassed));
            }
            Append(text, "Editor settings restored", Pass(run.editorSettingsRestored));
            Append(text, "Clean profile", $"cash={run.cleanCash}, reputation={run.cleanReputation}");
            Append(text, "Rewarded profile", $"cash={run.rewardedCash}, reputation={run.rewardedReputation}");
            Append(
                text,
                "Job result",
                $"time={run.resultElapsedSeconds:0.00}s, distance={run.resultDistance:0.00}m, stars={run.resultStars}, " +
                $"base={run.resultBaseCash}, performance={run.resultPerformanceCash}, first={run.resultFirstCompletionCash}, " +
                $"cash={run.resultTotalCash}, reputation={run.resultReputation}");
            Append(
                text,
                "Persisted job progress",
                $"stars={run.persistedBestStars}, time={run.persistedBestTime:0.00}s, " +
                $"distance={run.persistedBestDistance:0.00}m, firstCompletion={run.firstCompletionClaimed}");

            text.AppendLine();
            text.AppendLine("## Automated tests");
            text.AppendLine();
            Append(text, "Edit Mode", FormatTests(run.editModeTests));
            Append(text, "Play Mode", FormatTests(run.playModeTests));
            Append(text, "Two-completion mowing", RequiredTestResult(run, "VirtualJoystickCompletesRestartsAndCompletesAgain"));
            Append(text, "25-restart stress", RequiredTestResult(run, "RestartBoundaryFeedbackAndUiStressRemainStable"));
            Append(text, "Save round-trip", RequiredTestResult(run, "SaveSerializesAndDeserializesProfile"));
            Append(text, "Reward duplicate protection", RequiredTestResult(run, "DuplicateRunDoesNotApplyRewardsTwice"));
            if (milestone == "3B1")
            {
                Append(text, "Clean Job 2 lock", RequiredTestResult(run, "CleanProfileShowsJobTwoLocked"));
                Append(text, "Job 2 full result", RequiredTestResult(run, "JobTwoReachesOneResult"));
                Append(text, "Replay resets tasks", RequiredTestResult(run, "ReplayResetsBothTasks"));
                Append(text, "Builder runtime idempotency", RequiredTestResult(run, "BuilderOutputHasNoDuplicateRuntimeSystems"));
            }

            text.AppendLine();
            text.AppendLine("## Android Development build");
            text.AppendLine();
            Append(text, "APK", run.apkPath);
            Append(text, "APK file size", $"{run.apkFileSizeBytes} bytes");
            Append(text, "BuildReport totalSize", $"{run.buildReportTotalSizeBytes} bytes");
            Append(text, "Warnings", run.buildWarnings.ToString());
            Append(text, "Errors", run.buildErrors.ToString());

            AppendList(text, "Screenshots", run.screenshots);
            AppendList(text, "Console errors", run.consoleErrors);
            AppendList(text, "Console warnings", run.consoleWarnings);
            AppendList(text, "Files modified during QA", run.filesModifiedDuringQa);

            text.AppendLine();
            text.AppendLine("## State history");
            text.AppendLine();
            text.AppendLine("| State | Result | Seconds | Timeout | Message |");
            text.AppendLine("|---|---:|---:|---:|---|");
            foreach (LawnEmpireQaStateRecord state in run.states)
            {
                text.Append("| ").Append(Escape(state.state))
                    .Append(" | ").Append(Escape(state.result))
                    .Append(" | ").Append(state.durationSeconds.ToString("0.00"))
                    .Append(" | ").Append(state.timeoutSeconds.ToString("0"))
                    .Append(" | ").Append(Escape(state.message))
                    .AppendLine(" |");
            }

            text.AppendLine();
            text.AppendLine("## Git status");
            text.AppendLine();
            text.AppendLine("```text");
            text.AppendLine(string.IsNullOrWhiteSpace(run.gitStatus) ? "clean" : run.gitStatus.TrimEnd());
            text.AppendLine("```");

            if (!string.IsNullOrWhiteSpace(run.failureReason))
            {
                text.AppendLine();
                text.AppendLine("## Failure");
                text.AppendLine();
                Append(text, "State", run.failureState);
                Append(text, "Reason", run.failureReason);
                text.AppendLine();
                text.AppendLine("```text");
                text.AppendLine(run.failureContext);
                text.AppendLine(run.failureStack);
                text.AppendLine("```");
            }

            text.AppendLine();
            text.Append("MILESTONE ").Append(milestone).Append(" AUTONOMOUS QA ")
                .AppendLine(run.status == "Completed" ? "PASSED" : "FAILED");

            return text.ToString();
        }

        private static string RequiredTestResult(LawnEmpireQaRun run, string suffix)
        {
            LawnEmpireQaTestResult result = run.testResults.LastOrDefault(item => item.name.EndsWith(suffix, StringComparison.Ordinal));
            return result == null ? "NOT RUN" : result.result;
        }

        private static string FormatTests(LawnEmpireQaTestSummary summary)
        {
            if (summary == null || !summary.completed)
            {
                return "NOT RUN";
            }

            return $"passed={summary.passed}, failed={summary.failed}, skipped={summary.skipped}, " +
                   $"inconclusive={summary.inconclusive}, duration={summary.durationSeconds:0.00}s";
        }

        private static string Pass(bool passed)
        {
            return passed ? "PASS" : "NOT PASSED";
        }

        private static void Append(StringBuilder text, string name, string value)
        {
            text.Append("- ").Append(name).Append(": ").AppendLine(string.IsNullOrWhiteSpace(value) ? "n/a" : value);
        }

        private static void AppendList(StringBuilder text, string title, System.Collections.Generic.IReadOnlyList<string> values)
        {
            text.AppendLine();
            text.Append("## ").AppendLine(title);
            text.AppendLine();
            if (values == null || values.Count == 0)
            {
                text.AppendLine("- None");
                return;
            }

            foreach (string value in values)
            {
                text.Append("- ").AppendLine(value);
            }
        }

        private static string Escape(string value)
        {
            return string.IsNullOrEmpty(value)
                ? string.Empty
                : value.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
        }
    }
}
