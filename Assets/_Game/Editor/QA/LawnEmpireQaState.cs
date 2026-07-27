using System;
using System.Collections.Generic;
using UnityEditor;

namespace LawnEmpire.Editor.QA
{
    public enum LawnEmpireQaState
    {
        Idle,
        Preparing,
        BuildingScenes,
        WaitingForCompilation,
        ResettingSave,
        LoadingBoot,
        EnteringPlayMode,
        WaitingForCompanyHub,
        CapturingCleanHub,
        StartingJob,
        WaitingForJobScene,
        WaitingForJobSession,
        CapturingActiveJob,
        CompletingJob,
        WaitingForResult,
        CapturingResult,
        ReturningToCompany,
        WaitingForRewardedHub,
        CapturingRewardedHub,
        VerifyingPersistence,
        ExitingPlayMode,
        RunningEditModeTests,
        RunningPlayModeTests,
        BuildingAndroid,
        WritingReport,
        Completed,
        Failed,
        Cancelled
    }

    public static class LawnEmpireQaStateCatalog
    {
        private const string TimeoutKeyPrefix = "LawnEmpire.QA.Timeout.";

        public static bool IsTerminal(LawnEmpireQaState state)
        {
            return state == LawnEmpireQaState.Completed ||
                   state == LawnEmpireQaState.Failed ||
                   state == LawnEmpireQaState.Cancelled;
        }

        public static double GetTimeoutSeconds(LawnEmpireQaState state)
        {
            double fallback = state switch
            {
                LawnEmpireQaState.BuildingScenes => 180d,
                LawnEmpireQaState.WaitingForCompilation => 300d,
                LawnEmpireQaState.EnteringPlayMode => 60d,
                LawnEmpireQaState.WaitingForCompanyHub => 45d,
                LawnEmpireQaState.WaitingForJobScene => 45d,
                LawnEmpireQaState.WaitingForJobSession => 45d,
                LawnEmpireQaState.CompletingJob => 240d,
                LawnEmpireQaState.WaitingForResult => 45d,
                LawnEmpireQaState.VerifyingPersistence => 120d,
                LawnEmpireQaState.ExitingPlayMode => 60d,
                LawnEmpireQaState.RunningEditModeTests => 900d,
                LawnEmpireQaState.RunningPlayModeTests => 1800d,
                LawnEmpireQaState.BuildingAndroid => 1800d,
                LawnEmpireQaState.CapturingCleanHub or
                LawnEmpireQaState.CapturingActiveJob or
                LawnEmpireQaState.CapturingResult or
                LawnEmpireQaState.CapturingRewardedHub => 45d,
                _ => 60d
            };

            return Math.Max(1d, EditorPrefs.GetFloat(TimeoutKeyPrefix + state, (float)fallback));
        }

        public static void SetTimeoutSeconds(LawnEmpireQaState state, double seconds)
        {
            if (IsTerminal(state) || state == LawnEmpireQaState.Idle)
            {
                throw new ArgumentException($"State {state} does not have an active timeout.", nameof(state));
            }

            EditorPrefs.SetFloat(TimeoutKeyPrefix + state, (float)Math.Max(1d, seconds));
        }
    }

    [Serializable]
    public sealed class LawnEmpireQaRun
    {
        public string runId;
        public string currentState;
        public string status;
        public string statusMessage;
        public string unityVersion;
        public string mcpVersion;
        public string branch;
        public string commit;
        public string startTimeUtc;
        public string finishTimeUtc;
        public string outputDirectory;
        public string jsonReportPath;
        public string markdownReportPath;
        public string apkPath;
        public string testRunGuid;
        public string failureState;
        public string failureReason;
        public string failureContext;
        public string failureStack;
        public string activeScene;
        public string lastObservedScene;
        public string gitStatus;
        public string initialGitStatus;
        public string builderFingerprint;
        public string pendingScreenshotPath;
        public LawnEmpireQaState state;
        public double stateEnteredUnixSeconds;
        public double lastWriteUnixSeconds;
        public double lastTestResultUnixSeconds;
        public int stateStep;
        public int lifecycleFrame;
        public int waypointIndex;
        public int captureAttempts;
        public int companyHubLoadCount;
        public int jobSceneLoadCount;
        public int cleanCash;
        public int cleanReputation;
        public int rewardedCash;
        public int rewardedReputation;
        public int resultStars;
        public int resultBaseCash;
        public int resultPerformanceCash;
        public int resultFirstCompletionCash;
        public int resultTotalCash;
        public int resultReputation;
        public float resultElapsedSeconds;
        public float resultDistance;
        public float resultManualProgress;
        public float resultFinalProgress;
        public float persistedBestTime;
        public float persistedBestDistance;
        public int persistedBestStars;
        public long apkFileSizeBytes;
        public ulong buildReportTotalSizeBytes;
        public int buildWarnings;
        public int buildErrors;
        public bool builderIdempotent;
        public bool buildScenesValid;
        public bool bootToHubPassed;
        public bool hubToJobPassed;
        public bool sessionPassed;
        public bool completionPassed;
        public bool scoringPassed;
        public bool rewardsPassed;
        public bool persistencePassed;
        public bool firstCompletionClaimed;
        public bool originalRunInBackground;
        public bool originalEnterPlayModeOptionsEnabled;
        public int originalEnterPlayModeOptions;
        public int originalApplicationIdleTime;
        public int originalInteractionMode;
        public bool editorSettingsRestored;
        public bool cleanupComplete;
        public LawnEmpireQaTestSummary editModeTests = new LawnEmpireQaTestSummary();
        public LawnEmpireQaTestSummary playModeTests = new LawnEmpireQaTestSummary();
        public List<LawnEmpireQaStateRecord> states = new List<LawnEmpireQaStateRecord>();
        public List<LawnEmpireQaTestResult> testResults = new List<LawnEmpireQaTestResult>();
        public List<string> screenshots = new List<string>();
        public List<string> consoleErrors = new List<string>();
        public List<string> consoleWarnings = new List<string>();
        public List<string> loadedScenes = new List<string>();
        public List<string> filesModifiedDuringQa = new List<string>();
        public List<LawnEmpireQaFileHash> initialFileHashes = new List<LawnEmpireQaFileHash>();
    }

    [Serializable]
    public sealed class LawnEmpireQaStateRecord
    {
        public string state;
        public string result;
        public string message;
        public string startedUtc;
        public string finishedUtc;
        public double durationSeconds;
        public double timeoutSeconds;
    }

    [Serializable]
    public sealed class LawnEmpireQaTestSummary
    {
        public int passed;
        public int failed;
        public int skipped;
        public int inconclusive;
        public double durationSeconds;
        public bool completed;
    }

    [Serializable]
    public sealed class LawnEmpireQaDelegatedTestRun
    {
        public int passed;
        public int failed;
        public int skipped;
        public int inconclusive;
        public double durationSeconds;
        public List<LawnEmpireQaTestResult> results = new List<LawnEmpireQaTestResult>();
    }

    [Serializable]
    public sealed class LawnEmpireQaTestResult
    {
        public string mode;
        public string name;
        public string result;
        public string message;
        public string stackTrace;
        public double durationSeconds;
    }

    [Serializable]
    public sealed class LawnEmpireQaFileHash
    {
        public string path;
        public string sha256;
    }
}
