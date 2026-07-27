using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using LawnEmpire.Data;
using LawnEmpire.Data.Jobs;
using LawnEmpire.Gameplay.Jobs;
using LawnEmpire.Gameplay.Lawn;
using LawnEmpire.Gameplay.Player;
using LawnEmpire.Gameplay.Tools;
using LawnEmpire.Gameplay.Trimming;
using LawnEmpire.Input;
using LawnEmpire.Services;
using LawnEmpire.UI;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LawnEmpire.Editor.QA
{
    [InitializeOnLoad]
    public static class LawnEmpireQaRunner
    {
        private const string SessionKey = "LawnEmpire.QA.ActiveRun.v2";
        private const string JobId = "residential_mowing_01";
        private const string BootSceneName = "Boot";
        private const string CompanyHubSceneName = "CompanyHub";
        private const string JobSceneName = "Job_Residential_01";
        private const string PrototypeSceneName = "Prototype_Mowing";
        private const string SaveFileName = "lawn-empire-profile.json";
        private const string ApplicationIdleTimeKey = "ApplicationIdleTime";
        private const string InteractionModeKey = "InteractionMode";
        private const double TickIntervalSeconds = 0.1d;

        private static readonly LawnEmpireQaTestCallbacks TestCallbacks = new LawnEmpireQaTestCallbacks();
        private static double _nextTick;
        private static bool _subscribed;
        private static bool _testCallbacksRegistered;

        static LawnEmpireQaRunner()
        {
            EditorApplication.delayCall -= ResumeAfterReload;
            EditorApplication.delayCall += ResumeAfterReload;
        }

        [UnityEditor.Callbacks.DidReloadScripts]
        private static void OnScriptsReloaded()
        {
            EditorApplication.delayCall -= ResumeAfterReload;
            EditorApplication.delayCall += ResumeAfterReload;
        }

        public static string StartMilestone3AFullQa()
        {
            return StartFullQa("3A");
        }

        public static string StartMilestone3B1FullQa()
        {
            return StartFullQa("3B1");
        }

        public static string StartPressureWasherAssetQa()
        {
            return PressureWasherAssetQaRunner.Start();
        }

        private static string StartFullQa(string milestone)
        {
            LawnEmpireQaRun existing = Load();
            if (existing != null &&
                !string.Equals(existing.status, "Completed", StringComparison.Ordinal) &&
                !string.Equals(existing.status, "Failed", StringComparison.Ordinal) &&
                !string.Equals(existing.status, "Cancelled", StringComparison.Ordinal) &&
                !LawnEmpireQaStateCatalog.IsTerminal(existing.state))
            {
                EnsureSubscriptions(existing);
                return GetStatusJson();
            }

            string projectRoot = ProjectRoot;
            string runId = Guid.NewGuid().ToString("N");
            string outputDirectory = Path.Combine(
                LawnEmpireQaReport.QaRoot,
                $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{runId.Substring(0, 8)}");
            LawnEmpireQaRun run = new LawnEmpireQaRun
            {
                runId = runId,
                milestone = milestone,
                state = LawnEmpireQaState.Preparing,
                currentState = LawnEmpireQaState.Preparing.ToString(),
                status = "Running",
                statusMessage = $"Preparing the Editor-owned Milestone {milestone} QA run.",
                unityVersion = Application.unityVersion,
                mcpVersion = ReadMcpVersion(),
                branch = RunGit("branch --show-current"),
                commit = RunGit("rev-parse HEAD"),
                startTimeUtc = UtcNow(),
                outputDirectory = outputDirectory,
                initialGitStatus = RunGit("status --short"),
                initialFileHashes = SnapshotTrackedFiles(),
                originalRunInBackground = UnityEditor.PlayerSettings.runInBackground,
                originalEnterPlayModeOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled,
                originalEnterPlayModeOptions = (int)EditorSettings.enterPlayModeOptions,
                originalApplicationIdleTime = EditorPrefs.GetInt(ApplicationIdleTimeKey, 4),
                originalInteractionMode = EditorPrefs.GetInt(InteractionModeKey, 0)
            };
            Directory.CreateDirectory(outputDirectory);
            EnterState(run, LawnEmpireQaState.Preparing, run.statusMessage, false);
            Save(run, true);
            EnsureSubscriptions(run);
            EditorApplication.delayCall += OnUpdate;
            return GetStatusJson();
        }

        public static string GetStatusJson()
        {
            LawnEmpireQaRun run = Load();
            if (run != null)
            {
                return JsonUtility.ToJson(run, true);
            }

            return File.Exists(LawnEmpireQaReport.LatestStatusPath)
                ? File.ReadAllText(LawnEmpireQaReport.LatestStatusPath)
                : "{\"currentState\":\"Idle\",\"status\":\"Idle\",\"statusMessage\":\"No QA run has been started in this Editor session.\"}";
        }

        public static string GetStatusSummary()
        {
            LawnEmpireQaRun run = Load();
            return run == null
                ? "Lawn Empire QA: Idle"
                : $"Lawn Empire QA: {run.state} - {run.statusMessage}\nReport: {run.jsonReportPath}";
        }

        public static string SubmitDelegatedPlayModeResults(string json)
        {
            LawnEmpireQaRun run = Load();
            if (run == null ||
                run.state != LawnEmpireQaState.RunningPlayModeTests ||
                run.stateStep != 1)
            {
                throw new InvalidOperationException(
                    "The QA runner is not awaiting a delegated Play Mode test result.");
            }

            LawnEmpireQaDelegatedTestRun delegated =
                JsonUtility.FromJson<LawnEmpireQaDelegatedTestRun>(json);
            if (delegated == null || delegated.results == null ||
                delegated.passed + delegated.failed + delegated.skipped + delegated.inconclusive <= 0)
            {
                throw new InvalidOperationException("Delegated Play Mode test result is empty.");
            }

            run.testResults.RemoveAll(item => item.mode == "PlayMode");
            foreach (LawnEmpireQaTestResult result in delegated.results)
            {
                result.mode = "PlayMode";
                run.testResults.Add(result);
            }

            run.playModeTests.passed = delegated.passed;
            run.playModeTests.failed = delegated.failed;
            run.playModeTests.skipped = delegated.skipped;
            run.playModeTests.inconclusive = delegated.inconclusive;
            run.playModeTests.durationSeconds = delegated.durationSeconds;
            run.playModeTests.completed = true;
            run.testRunGuid = string.Empty;
            run.stateStep = 2;
            run.statusMessage =
                $"Delegated MCP Play Mode tests finished: {delegated.passed} passed, " +
                $"{delegated.failed} failed, {delegated.skipped} skipped.";
            Save(run, true);
            EnsureSubscriptions(run);
            EditorApplication.delayCall += OnUpdate;
            return GetStatusJson();
        }

        public static void CancelCurrentQa()
        {
            LawnEmpireQaRun run = Load();
            if (run == null || LawnEmpireQaStateCatalog.IsTerminal(run.state))
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(run.testRunGuid))
            {
                TestRunnerApi.CancelTestRun(run.testRunGuid);
            }

            StopJoystick();
            FinishCurrentState(run, "Cancelled", "Cancelled by user.");
            run.state = LawnEmpireQaState.Cancelled;
            run.currentState = run.state.ToString();
            run.status = "Cancelled";
            run.statusMessage = "Cancelled by user; cleaning up Play Mode.";
            run.stateEnteredUnixSeconds = UnixNow();
            run.stateStep = 0;
            run.captureAttempts = 0;
            run.states.Add(NewStateRecord(run.state, run.statusMessage));
            Save(run, true);
            EnsureSubscriptions(run);
        }

        public static void SetStateTimeoutSeconds(LawnEmpireQaState state, double seconds)
        {
            LawnEmpireQaStateCatalog.SetTimeoutSeconds(state, seconds);
        }

        internal static void OnTestFinished(ITestResultAdaptor result)
        {
            LawnEmpireQaRun run = Load();
            if (run == null ||
                (run.state != LawnEmpireQaState.RunningEditModeTests &&
                 run.state != LawnEmpireQaState.RunningPlayModeTests) ||
                result?.Test == null ||
                result.Test.IsSuite)
            {
                return;
            }

            run.testResults.Add(new LawnEmpireQaTestResult
            {
                mode = run.state == LawnEmpireQaState.RunningEditModeTests ? "EditMode" : "PlayMode",
                name = result.FullName,
                result = result.TestStatus.ToString(),
                message = result.Message,
                stackTrace = result.StackTrace,
                durationSeconds = result.Duration
            });
            run.lastTestResultUnixSeconds = UnixNow();
            Save(run, false);
        }

        internal static void OnTestRunFinished(ITestResultAdaptor result)
        {
            LawnEmpireQaRun run = Load();
            if (run == null ||
                (run.state != LawnEmpireQaState.RunningEditModeTests &&
                 run.state != LawnEmpireQaState.RunningPlayModeTests) ||
                result == null)
            {
                return;
            }

            LawnEmpireQaTestSummary summary =
                run.state == LawnEmpireQaState.RunningEditModeTests ? run.editModeTests : run.playModeTests;
            summary.passed = result.PassCount;
            summary.failed = result.FailCount;
            summary.skipped = result.SkipCount;
            summary.inconclusive = result.InconclusiveCount;
            summary.durationSeconds = result.Duration;
            summary.completed = true;
            run.stateStep = 2;
            run.statusMessage =
                $"{(run.state == LawnEmpireQaState.RunningEditModeTests ? "Edit Mode" : "Play Mode")} tests finished: " +
                $"{summary.passed} passed, {summary.failed} failed.";
            Save(run, true);
        }

        private static void ResumeAfterReload()
        {
            LawnEmpireQaRun run = Load();
            if (run == null || LawnEmpireQaStateCatalog.IsTerminal(run.state) && run.cleanupComplete)
            {
                return;
            }

            EnsureSubscriptions(run);
            OnUpdate();
        }

        private static void EnsureSubscriptions(LawnEmpireQaRun run)
        {
            if (!_subscribed)
            {
                EditorApplication.update -= OnUpdate;
                EditorApplication.update += OnUpdate;
                EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
                AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
                AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
                AssemblyReloadEvents.afterAssemblyReload -= OnAfterAssemblyReload;
                AssemblyReloadEvents.afterAssemblyReload += OnAfterAssemblyReload;
                SceneManager.sceneLoaded -= OnSceneLoaded;
                SceneManager.sceneLoaded += OnSceneLoaded;
                Application.logMessageReceived -= OnLogMessageReceived;
                Application.logMessageReceived += OnLogMessageReceived;
                _subscribed = true;
            }

            if (run != null &&
                (run.state == LawnEmpireQaState.RunningEditModeTests ||
                 run.state == LawnEmpireQaState.RunningPlayModeTests))
            {
                RegisterTestCallbacks();
            }
        }

        private static void ReleaseSubscriptions()
        {
            EditorApplication.update -= OnUpdate;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            AssemblyReloadEvents.afterAssemblyReload -= OnAfterAssemblyReload;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Application.logMessageReceived -= OnLogMessageReceived;
            _subscribed = false;
            UnregisterTestCallbacks();
        }

        private static void RegisterTestCallbacks()
        {
            if (_testCallbacksRegistered)
            {
                return;
            }

            TestRunnerApi.RegisterTestCallback(TestCallbacks);
            _testCallbacksRegistered = true;
        }

        private static void UnregisterTestCallbacks()
        {
            if (!_testCallbacksRegistered)
            {
                return;
            }

            TestRunnerApi.UnregisterTestCallback(TestCallbacks);
            _testCallbacksRegistered = false;
        }

        private static void OnBeforeAssemblyReload()
        {
            LawnEmpireQaRun run = Load();
            if (run != null)
            {
                run.statusMessage = $"Assembly reload while in {run.state}; state persisted.";
                Save(run, true);
            }
        }

        private static void OnAfterAssemblyReload()
        {
            EditorApplication.delayCall -= ResumeAfterReload;
            EditorApplication.delayCall += ResumeAfterReload;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            LawnEmpireQaRun run = Load();
            if (run == null || LawnEmpireQaStateCatalog.IsTerminal(run.state) && run.cleanupComplete)
            {
                return;
            }

            run.statusMessage = $"{run.state}: Play Mode changed to {change}.";
            Save(run, true);
            EditorApplication.delayCall += OnUpdate;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            LawnEmpireQaRun run = Load();
            if (run == null || LawnEmpireQaStateCatalog.IsTerminal(run.state))
            {
                return;
            }

            run.statusMessage = $"{run.state}: scene '{scene.name}' loaded ({mode}).";
            Save(run, true);
            EditorApplication.delayCall += OnUpdate;
        }

        private static void OnLogMessageReceived(string condition, string stackTrace, LogType type)
        {
            LawnEmpireQaRun run = Load();
            if (run == null || LawnEmpireQaStateCatalog.IsTerminal(run.state))
            {
                return;
            }

            string entry = string.IsNullOrWhiteSpace(stackTrace) ? condition : $"{condition}\n{stackTrace}";
            if ((type == LogType.Error || type == LogType.Exception || type == LogType.Assert) &&
                run.consoleErrors.Count < 200)
            {
                run.consoleErrors.Add(entry);
            }
            else if (type == LogType.Warning && run.consoleWarnings.Count < 200)
            {
                run.consoleWarnings.Add(entry);
            }

            Save(run, false);
        }

        private static void OnUpdate()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now < _nextTick)
            {
                return;
            }

            _nextTick = now + TickIntervalSeconds;
            LawnEmpireQaRun run = Load();
            if (run == null)
            {
                ReleaseSubscriptions();
                return;
            }

            EnsureSubscriptions(run);
            if (EditorApplication.isPlaying &&
                run.state != LawnEmpireQaState.RunningPlayModeTests)
            {
                EditorApplication.QueuePlayerLoopUpdate();
            }

            ObserveActiveScene(run);
            if (LawnEmpireQaStateCatalog.IsTerminal(run.state))
            {
                TickTerminalCleanup(run);
                return;
            }

            double elapsed = ElapsedInState(run);
            double timeout = LawnEmpireQaStateCatalog.GetTimeoutSeconds(run.state);
            if (elapsed > timeout)
            {
                Fail(run, $"{run.state} timed out after {elapsed:0.0}s (limit {timeout:0.0}s).");
                return;
            }

            try
            {
                TickState(run);
                if (UnixNow() - run.lastWriteUnixSeconds >= 1d)
                {
                    Save(run, true);
                }
            }
            catch (Exception exception)
            {
                Fail(run, exception.Message, exception);
            }
        }

        private static void TickState(LawnEmpireQaRun run)
        {
            switch (run.state)
            {
                case LawnEmpireQaState.Preparing:
                    TickPreparing(run);
                    break;
                case LawnEmpireQaState.BuildingScenes:
                    TickBuildingScenes(run);
                    break;
                case LawnEmpireQaState.WaitingForCompilation:
                    TickWaitingForCompilation(run);
                    break;
                case LawnEmpireQaState.ResettingSave:
                    TickResettingSave(run);
                    break;
                case LawnEmpireQaState.LoadingBoot:
                    TickLoadingBoot(run);
                    break;
                case LawnEmpireQaState.EnteringPlayMode:
                    TickEnteringPlayMode(run);
                    break;
                case LawnEmpireQaState.WaitingForCompanyHub:
                    TickWaitingForCompanyHub(run);
                    break;
                case LawnEmpireQaState.CapturingCleanHub:
                    TickCapture(
                        run,
                        IsMilestone3B1(run) ? "01-company-hub-job2-locked.png" : "01-company-hub-clean.png",
                        LawnEmpireQaState.StartingJob);
                    break;
                case LawnEmpireQaState.StartingJob:
                    TickStartingJob(run);
                    break;
                case LawnEmpireQaState.WaitingForJobScene:
                    TickWaitingForJobScene(run);
                    break;
                case LawnEmpireQaState.WaitingForJobSession:
                    TickWaitingForJobSession(run);
                    break;
                case LawnEmpireQaState.CapturingActiveJob:
                    TickCapture(run, "02-active-job.png", LawnEmpireQaState.CompletingJob);
                    break;
                case LawnEmpireQaState.CompletingJob:
                    TickCompletingJob(run);
                    break;
                case LawnEmpireQaState.WaitingForResult:
                    TickWaitingForResult(run);
                    break;
                case LawnEmpireQaState.CapturingResult:
                    TickCapture(run, "03-result.png", LawnEmpireQaState.ReturningToCompany);
                    break;
                case LawnEmpireQaState.ReturningToCompany:
                    TickReturningToCompany(run);
                    break;
                case LawnEmpireQaState.WaitingForRewardedHub:
                    TickWaitingForRewardedHub(run);
                    break;
                case LawnEmpireQaState.CapturingRewardedHub:
                    TickCapture(run, "04-company-hub-rewarded.png", LawnEmpireQaState.VerifyingPersistence);
                    break;
                case LawnEmpireQaState.CapturingUnlockedHub:
                    TickCapture(run, "02-company-hub-job2-unlocked.png", LawnEmpireQaState.StartingJob2);
                    break;
                case LawnEmpireQaState.StartingJob2:
                    TickStartingJob2(run);
                    break;
                case LawnEmpireQaState.WaitingForJob2Scene:
                    TickWaitingForJob2Scene(run);
                    break;
                case LawnEmpireQaState.WaitingForJob2Session:
                    TickWaitingForJob2Session(run);
                    break;
                case LawnEmpireQaState.CapturingJob2Mowing:
                    TickCapture(run, "03-job2-mowing.png", LawnEmpireQaState.CompletingJob2Mowing);
                    break;
                case LawnEmpireQaState.CompletingJob2Mowing:
                    TickCompletingJob2Mowing(run);
                    break;
                case LawnEmpireQaState.WaitingForTrimming:
                    TickWaitingForTrimming(run);
                    break;
                case LawnEmpireQaState.CapturingJob2Trimming:
                    TickCapture(run, "04-job2-edge-trimming.png", LawnEmpireQaState.CompletingJob2Trimming);
                    break;
                case LawnEmpireQaState.CompletingJob2Trimming:
                    TickCompletingJob2Trimming(run);
                    break;
                case LawnEmpireQaState.WaitingForJob2Result:
                    TickWaitingForJob2Result(run);
                    break;
                case LawnEmpireQaState.CapturingJob2Result:
                    TickCapture(run, "05-job2-result.png", LawnEmpireQaState.ReturningAfterJob2);
                    break;
                case LawnEmpireQaState.ReturningAfterJob2:
                    TickReturningAfterJob2(run);
                    break;
                case LawnEmpireQaState.WaitingForFinalHub:
                    TickWaitingForFinalHub(run);
                    break;
                case LawnEmpireQaState.CapturingFinalHub:
                    TickCapture(run, "06-company-hub-after-job2-rewards.png", LawnEmpireQaState.VerifyingPersistence);
                    break;
                case LawnEmpireQaState.VerifyingPersistence:
                    TickVerifyingPersistence(run);
                    break;
                case LawnEmpireQaState.ExitingPlayMode:
                    TickExitingPlayMode(run);
                    break;
                case LawnEmpireQaState.RunningEditModeTests:
                    TickTests(run, TestMode.EditMode);
                    break;
                case LawnEmpireQaState.RunningPlayModeTests:
                    TickTests(run, TestMode.PlayMode);
                    break;
                case LawnEmpireQaState.BuildingAndroid:
                    TickBuildingAndroid(run);
                    break;
                case LawnEmpireQaState.WritingReport:
                    TickWritingReport(run);
                    break;
                default:
                    throw new InvalidOperationException($"No QA handler exists for state {run.state}.");
            }
        }

        private static void TickPreparing(LawnEmpireQaRun run)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                if (EditorApplication.isPlaying)
                {
                    EditorApplication.isPlaying = false;
                }

                run.statusMessage = "Waiting for Unity to leave Play Mode.";
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                run.statusMessage = "Waiting for compilation and asset import to become idle.";
                return;
            }

            GameAppController.SavePathOverrideForTests = null;
            UnityEngine.Application.runInBackground = true;
            AssetDatabase.SaveAssets();
            run.editorSettingsRestored = false;
            Transition(run, LawnEmpireQaState.BuildingScenes, "Editor idle; building the vertical slice twice.");
        }

        private static void TickBuildingScenes(LawnEmpireQaRun run)
        {
            if (run.stateStep == 0)
            {
                BuildMilestone(run);
                run.builderFingerprint = BuilderFingerprint(IsMilestone3B1(run));
                run.stateStep = 1;
                run.statusMessage = "First vertical-slice build finished.";
                Save(run, true);
                return;
            }

            if (run.stateStep == 1)
            {
                BuildMilestone(run);
                string secondFingerprint = BuilderFingerprint(IsMilestone3B1(run));
                run.builderIdempotent = string.Equals(
                    run.builderFingerprint,
                    secondFingerprint,
                    StringComparison.Ordinal);
                if (!run.builderIdempotent)
                {
                    throw new InvalidOperationException(
                        $"Builder idempotency failed. first={run.builderFingerprint}, second={secondFingerprint}.");
                }

                run.buildScenesValid = ValidateBuildScenes(IsMilestone3B1(run));
                ClearConsoleSafely();
                Transition(
                    run,
                    LawnEmpireQaState.WaitingForCompilation,
                    "Builder passed two-run fingerprint idempotency and Build Settings validation.");
            }
        }

        private static void TickWaitingForCompilation(LawnEmpireQaRun run)
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                run.statusMessage = "Waiting for post-builder compilation/import.";
                return;
            }

            Transition(run, LawnEmpireQaState.ResettingSave, "Compilation and asset import are idle.");
        }

        private static void TickResettingSave(LawnEmpireQaRun run)
        {
            GameAppController.SavePathOverrideForTests = null;
            VerticalSliceFoundationBuilder.ResetLocalSaveForAutomation();
            string savePath = Path.Combine(Application.persistentDataPath, SaveFileName);
            if (File.Exists(savePath) || File.Exists(savePath + ".bak") || File.Exists(savePath + ".tmp"))
            {
                throw new InvalidOperationException($"Development save was not fully reset: {savePath}");
            }

            Transition(run, LawnEmpireQaState.LoadingBoot, "Real development save reset through the Editor development boundary.");
        }

        private static void TickLoadingBoot(LawnEmpireQaRun run)
        {
            Scene scene = EditorSceneManager.OpenScene(
                VerticalSliceFoundationBuilder.BootScenePath,
                OpenSceneMode.Single);
            if (!scene.IsValid() || scene.name != BootSceneName || SceneManager.sceneCount != 1)
            {
                throw new InvalidOperationException("Boot was not loaded as the sole active edit-time scene.");
            }

            Transition(run, LawnEmpireQaState.EnteringPlayMode, "Boot loaded as the sole active scene.");
        }

        private static void TickEnteringPlayMode(LawnEmpireQaRun run)
        {
            if (EditorApplication.isPlaying)
            {
                Transition(run, LawnEmpireQaState.WaitingForCompanyHub, "Play Mode entered through EditorApplication.");
                return;
            }

            if (run.stateStep == 0 && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                run.stateStep = 1;
                Save(run, true);
                EditorApplication.isPlaying = true;
                run.statusMessage = "EditorApplication requested Play Mode; the MCP call is no longer controlling the transition.";
            }
        }

        private static void TickWaitingForCompanyHub(LawnEmpireQaRun run)
        {
            if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().name != CompanyHubSceneName)
            {
                run.statusMessage = "Waiting for Boot to load CompanyHub.";
                return;
            }

            if (run.lifecycleFrame == 0)
            {
                run.lifecycleFrame = Time.frameCount;
                run.statusMessage = "CompanyHub active; waiting three lifecycle frames for Start.";
                return;
            }

            if (Time.frameCount - run.lifecycleFrame < 3)
            {
                return;
            }

            CompanyHubController hub = LawnEmpireQaAssertions.RequireCompanyHub(true, 0, 0);
            if (run.companyHubLoadCount != 1)
            {
                throw new InvalidOperationException($"CompanyHub loaded {run.companyHubLoadCount} times before the clean capture.");
            }

            run.cleanCash = GameAppController.Instance.Profile.Cash;
            run.cleanReputation = GameAppController.Instance.Profile.Reputation;
            run.bootToHubPassed = hub.DisplayedJob != null;
            if (IsMilestone3B1(run))
            {
                run.job2InitiallyLocked =
                    hub.SecondJobButton != null &&
                    !hub.SecondJobButton.interactable &&
                    !GameAppController.Instance.IsJobUnlocked(
                        GameAppController.Instance.JobCatalog.FindById(Milestone3B1Builder.Job2Id));
                if (!run.job2InitiallyLocked)
                {
                    throw new InvalidOperationException("Job 2 was not locked on the clean profile.");
                }
            }

            Transition(run, LawnEmpireQaState.CapturingCleanHub, "Clean CompanyHub initialized exactly once.");
        }

        private static void TickStartingJob(LawnEmpireQaRun run)
        {
            CompanyHubController hub = LawnEmpireQaAssertions.RequireCompanyHub(true, run.cleanCash, run.cleanReputation);
            if (!hub.StartJobButton.interactable)
            {
                throw new InvalidOperationException("Start Job button is not interactable.");
            }

            hub.StartJobButton.onClick.Invoke();
            run.stateStep = 1;
            Transition(run, LawnEmpireQaState.WaitingForJobScene, "Invoked the normal Start Job Button onClick path once.");
        }

        private static void TickWaitingForJobScene(LawnEmpireQaRun run)
        {
            if (SceneManager.GetActiveScene().name != JobSceneName)
            {
                run.statusMessage = "Waiting for Job_Residential_01 to load.";
                return;
            }

            if (run.jobSceneLoadCount != 1)
            {
                throw new InvalidOperationException($"Job_Residential_01 loaded {run.jobSceneLoadCount} times.");
            }

            run.lifecycleFrame = Time.frameCount;
            run.hubToJobPassed = true;
            Transition(run, LawnEmpireQaState.WaitingForJobSession, "Residential job scene loaded exactly once.");
        }

        private static void TickWaitingForJobSession(LawnEmpireQaRun run)
        {
            if (Time.frameCount - run.lifecycleFrame < 2)
            {
                run.statusMessage = "Waiting for the job scene lifecycle to create its session.";
                return;
            }

            JobSceneController controller = LawnEmpireQaAssertions.RequireJobSession(false);
            if (controller.Session.ElapsedActiveSeconds >= 1f && controller.Session.MowerTravelDistance >= 1f)
            {
                LawnEmpireQaAssertions.RequireJobSession(true);
                run.sessionPassed = true;
                StopJoystick();
                Transition(
                    run,
                    IsMilestone3B1(run) ? LawnEmpireQaState.CompletingJob : LawnEmpireQaState.CapturingActiveJob,
                    "Live timer, mower distance, and HUD metrics advanced.");
                return;
            }

            DriveMower(run);
            run.statusMessage =
                $"Advancing the real joystick/movement path for active capture: " +
                $"time={controller.Session.ElapsedActiveSeconds:0.00}s, distance={controller.Session.MowerTravelDistance:0.00}m.";
        }

        private static void TickCompletingJob(LawnEmpireQaRun run)
        {
            JobSceneController controller = Object.FindFirstObjectByType<JobSceneController>();
            PrototypeGameFlow flow = Object.FindFirstObjectByType<PrototypeGameFlow>();
            LawnGridController lawn = Object.FindFirstObjectByType<LawnGridController>();
            if (controller == null || flow == null || lawn == null)
            {
                throw new InvalidOperationException("Required job systems disappeared during autonomous mowing.");
            }

            if (flow.State == PrototypeState.Playing)
            {
                DriveMower(run);
                run.statusMessage =
                    $"Autonomous normal-input mowing: waypoint={run.waypointIndex}, " +
                    $"progress={lawn.Grid.Progress:P1}, time={controller.Session?.ElapsedActiveSeconds:0.0}s, " +
                    $"distance={controller.Session?.MowerTravelDistance:0.0}m.";
                return;
            }

            StopJoystick();
            if (flow.LastManualProgress + 0.0001f < lawn.Config.CompletionThreshold)
            {
                throw new InvalidOperationException(
                    $"Mowing stopped below the configured threshold: {flow.LastManualProgress:P2}.");
            }

            Transition(run, LawnEmpireQaState.WaitingForResult, "97 percent threshold reached through normal mowing; waiting for logical cleanup.");
        }

        private static void TickWaitingForResult(LawnEmpireQaRun run)
        {
            PrototypeGameFlow flow = Object.FindFirstObjectByType<PrototypeGameFlow>();
            JobSceneController controller = Object.FindFirstObjectByType<JobSceneController>();
            if (flow == null || controller == null ||
                flow.State != PrototypeState.Completed ||
                controller.ResultUi == null ||
                !controller.ResultUi.IsVisible)
            {
                run.statusMessage = "Waiting for cleanup, completion processing, and the real result UI.";
                return;
            }

            JobResult result = LawnEmpireQaAssertions.RequireResult(run);
            GameAppController app = GameAppController.Instance;
            JobProgress progress = app.Profile.FindJobProgress(JobId);
            run.resultElapsedSeconds = result.ElapsedActiveSeconds;
            run.resultDistance = result.MowerTravelDistance;
            run.resultManualProgress = result.ManualLawnProgress;
            run.resultFinalProgress = result.FinalLawnProgress;
            run.resultStars = result.StarsEarned;
            run.resultBaseCash = result.BaseCash;
            run.resultPerformanceCash = result.PerformanceCash;
            run.resultFirstCompletionCash = result.FirstCompletionCash;
            run.resultTotalCash = result.TotalCash;
            run.resultReputation = result.ReputationEarned;
            run.rewardedCash = app.Profile.Cash;
            run.rewardedReputation = app.Profile.Reputation;
            run.persistedBestStars = progress.BestStars;
            run.persistedBestTime = progress.BestCompletionTimeSeconds;
            run.persistedBestDistance = progress.BestMowerDistance;
            run.firstCompletionClaimed = progress.FirstCompletionRewardClaimed;
            run.completionPassed = true;
            run.scoringPassed = true;
            run.rewardsPassed = true;
            Transition(
                run,
                IsMilestone3B1(run) ? LawnEmpireQaState.ReturningToCompany : LawnEmpireQaState.CapturingResult,
                "Result, deterministic scoring, and one-time rewards validated.");
        }

        private static void TickReturningToCompany(LawnEmpireQaRun run)
        {
            JobResultUIController resultUi = Object.FindFirstObjectByType<JobResultUIController>();
            if (resultUi == null || !resultUi.IsVisible || !resultUi.ReturnButton.interactable)
            {
                throw new InvalidOperationException("Return to Company button is not available on the real result UI.");
            }

            resultUi.ReturnButton.onClick.Invoke();
            Transition(run, LawnEmpireQaState.WaitingForRewardedHub, "Invoked Return to Company onClick once.");
        }

        private static void TickWaitingForRewardedHub(LawnEmpireQaRun run)
        {
            if (SceneManager.GetActiveScene().name != CompanyHubSceneName)
            {
                run.statusMessage = "Waiting for the rewarded CompanyHub.";
                return;
            }

            if (run.lifecycleFrame == 0)
            {
                run.lifecycleFrame = Time.frameCount;
                return;
            }

            if (Time.frameCount - run.lifecycleFrame < 3)
            {
                return;
            }

            LawnEmpireQaAssertions.RequireCompanyHub(false, run.rewardedCash, run.rewardedReputation);
            if (run.companyHubLoadCount != 2)
            {
                throw new InvalidOperationException(
                    $"Expected CompanyHub to have loaded twice after return; observed {run.companyHubLoadCount}.");
            }

            if (IsMilestone3B1(run))
            {
                CompanyHubController hub = Object.FindFirstObjectByType<CompanyHubController>();
                run.preJob2Cash = run.rewardedCash;
                run.preJob2Reputation = run.rewardedReputation;
                run.job2Unlocked =
                    hub != null &&
                    hub.SecondJobButton != null &&
                    hub.SecondJobButton.interactable &&
                    GameAppController.Instance.IsJobUnlocked(
                        GameAppController.Instance.JobCatalog.FindById(Milestone3B1Builder.Job2Id));
                if (!run.job2Unlocked)
                {
                    throw new InvalidOperationException("Job 1 completion did not unlock Job 2.");
                }

                Transition(run, LawnEmpireQaState.CapturingUnlockedHub, "Job 2 unlocked after Job 1 rewards.");
                return;
            }

            Transition(run, LawnEmpireQaState.CapturingRewardedHub, "Rewarded CompanyHub loaded once with one persistent service root.");
        }

        private static void TickStartingJob2(LawnEmpireQaRun run)
        {
            CompanyHubController hub = Object.FindFirstObjectByType<CompanyHubController>();
            if (hub == null || hub.SecondJobButton == null || !hub.SecondJobButton.interactable)
            {
                throw new InvalidOperationException("Unlocked Job 2 button is not available.");
            }

            run.waypointIndex = 0;
            hub.SecondJobButton.onClick.Invoke();
            Transition(run, LawnEmpireQaState.WaitingForJob2Scene, "Invoked the real Job 2 Start button once.");
        }

        private static void TickWaitingForJob2Scene(LawnEmpireQaRun run)
        {
            if (SceneManager.GetActiveScene().name != "Job_Residential_02")
            {
                run.statusMessage = "Waiting for Job_Residential_02 to load.";
                return;
            }

            if (run.job2SceneLoadCount != 1)
            {
                throw new InvalidOperationException($"Job_Residential_02 loaded {run.job2SceneLoadCount} times.");
            }

            run.lifecycleFrame = Time.frameCount;
            Transition(run, LawnEmpireQaState.WaitingForJob2Session, "Job 2 scene loaded exactly once.");
        }

        private static void TickWaitingForJob2Session(LawnEmpireQaRun run)
        {
            if (Time.frameCount - run.lifecycleFrame < 2)
            {
                return;
            }

            JobSceneController scene = Object.FindFirstObjectByType<JobSceneController>();
            if (scene == null ||
                !scene.IsConfigured ||
                scene.SceneJob.StableId != Milestone3B1Builder.Job2Id ||
                scene.Session == null ||
                scene.Session.State != JobSessionState.Active ||
                scene.TaskCoordinator.CurrentTaskIndex != 0 ||
                !(scene.TaskCoordinator.CurrentTask is MowingJobTaskController))
            {
                throw new InvalidOperationException("Job 2 did not start once with mowing as Task 1/2.");
            }

            if (scene.Session.ElapsedActiveSeconds >= 1f && scene.Session.MowerTravelDistance >= 1f)
            {
                StopJoystick();
                Transition(run, LawnEmpireQaState.CapturingJob2Mowing, "Job 2 mowing accepted normal joystick input.");
                return;
            }

            DriveMower(run);
            run.statusMessage =
                $"Advancing Job 2 mowing: time={scene.Session.ElapsedActiveSeconds:0.0}s, " +
                $"distance={scene.Session.MowerTravelDistance:0.0}m.";
        }

        private static void TickCompletingJob2Mowing(LawnEmpireQaRun run)
        {
            JobSceneController scene = Object.FindFirstObjectByType<JobSceneController>();
            PrototypeGameFlow flow = Object.FindFirstObjectByType<PrototypeGameFlow>();
            LawnGridController lawn = Object.FindFirstObjectByType<LawnGridController>();
            if (scene == null || flow == null || lawn == null)
            {
                throw new InvalidOperationException("Job 2 mowing systems disappeared.");
            }

            if (flow.State == PrototypeState.Playing)
            {
                DriveMower(run);
                run.statusMessage = $"Normal-input Job 2 mowing: {lawn.Grid.Progress:P1}.";
                return;
            }

            StopJoystick();
            if (flow.State != PrototypeState.Completed || lawn.Grid.Progress < 0.9999f)
            {
                run.statusMessage = "Waiting for mowing cleanup to reach logical 100 percent.";
                return;
            }

            run.waypointIndex = 0;
            Transition(run, LawnEmpireQaState.WaitingForTrimming, "Mowing completed once; waiting for Task 2/2.");
        }

        private static void TickWaitingForTrimming(LawnEmpireQaRun run)
        {
            JobSceneController scene = Object.FindFirstObjectByType<JobSceneController>();
            EdgeTrimmingTaskController task = Object.FindFirstObjectByType<EdgeTrimmingTaskController>(
                FindObjectsInactive.Include);
            if (scene == null || task == null || !task.IsActive)
            {
                run.statusMessage = "Waiting for the brief mowing-complete transition.";
                return;
            }

            if (scene.TaskCoordinator.CurrentTaskIndex != 1 ||
                scene.Session.CompletedTaskCount != 1 ||
                scene.Session.State != JobSessionState.Active ||
                !Object.FindFirstObjectByType<TrimmerMovementController>().InputEnabled)
            {
                throw new InvalidOperationException("Mowing-to-trimming transition produced invalid task, timer, or input state.");
            }

            run.taskTransitionPassed = true;
            Transition(run, LawnEmpireQaState.CapturingJob2Trimming, "Trimmer activated once in the same property.");
        }

        private static void TickCompletingJob2Trimming(LawnEmpireQaRun run)
        {
            EdgeTrimmingTaskController task = Object.FindFirstObjectByType<EdgeTrimmingTaskController>(
                FindObjectsInactive.Include);
            EdgeTrimDetector detector = Object.FindFirstObjectByType<EdgeTrimDetector>();
            if (task == null || detector == null || detector.State == null)
            {
                throw new InvalidOperationException("Edge task state or detector is unavailable.");
            }

            if (!task.IsComplete)
            {
                DriveTrimmer(run, task, detector);
                run.statusMessage =
                    $"Normal-input edge trimming: {task.NormalizedProgress:P1}, segment={run.waypointIndex}/{detector.State.SegmentCount}.";
                return;
            }

            StopJoystick();
            run.edgeTrimmingPassed = detector.State.IsComplete;
            Transition(run, LawnEmpireQaState.WaitingForJob2Result, "Edge threshold reached through normal trimmer input.");
        }

        private static void TickWaitingForJob2Result(LawnEmpireQaRun run)
        {
            JobSceneController scene = Object.FindFirstObjectByType<JobSceneController>();
            JobResult result = scene?.ResultUi?.DisplayedResult;
            GameAppController app = GameAppController.Instance;
            if (scene == null || !scene.ResultUi.IsVisible || result == null)
            {
                run.statusMessage = "Waiting for the single Job 2 result.";
                return;
            }

            StarEvaluation expected = JobScoringCalculator.Calculate(
                true,
                result.ElapsedActiveSeconds,
                result.EfficiencyDistance,
                result.ParTimeSeconds,
                result.DistanceTarget);
            if (!result.IsValid ||
                result.CompletedTaskCount != 2 ||
                result.FinalLawnProgress < 0.9999f ||
                result.StarsEarned != expected.Stars ||
                !result.RewardApplied ||
                !result.FirstCompletion ||
                app.Profile.Cash != run.preJob2Cash + result.TotalCash ||
                app.Profile.Reputation != run.preJob2Reputation + result.ReputationEarned)
            {
                throw new InvalidOperationException("Job 2 result, scoring, or one-time rewards are invalid.");
            }

            int cash = app.Profile.Cash;
            if (app.CompleteActiveJob() != result || app.Profile.Cash != cash)
            {
                throw new InvalidOperationException("Job 2 rewards were applied more than once.");
            }

            JobProgress progress = app.Profile.FindJobProgress(Milestone3B1Builder.Job2Id);
            run.resultElapsedSeconds = result.ElapsedActiveSeconds;
            run.resultDistance = result.EfficiencyDistance;
            run.resultManualProgress = result.ManualLawnProgress;
            run.resultFinalProgress = result.FinalLawnProgress;
            run.resultStars = result.StarsEarned;
            run.resultBaseCash = result.BaseCash;
            run.resultPerformanceCash = result.PerformanceCash;
            run.resultFirstCompletionCash = result.FirstCompletionCash;
            run.resultTotalCash = result.TotalCash;
            run.resultReputation = result.ReputationEarned;
            run.rewardedCash = app.Profile.Cash;
            run.rewardedReputation = app.Profile.Reputation;
            run.persistedBestStars = progress.BestStars;
            run.persistedBestTime = progress.BestCompletionTimeSeconds;
            run.persistedBestDistance = progress.BestEfficiencyDistance;
            run.firstCompletionClaimed = progress.FirstCompletionRewardClaimed;
            run.completionPassed = true;
            run.scoringPassed = true;
            run.rewardsPassed = true;
            Transition(run, LawnEmpireQaState.CapturingJob2Result, "Job 2 result, scoring, and duplicate protection passed.");
        }

        private static void TickReturningAfterJob2(LawnEmpireQaRun run)
        {
            JobResultUIController result = Object.FindFirstObjectByType<JobResultUIController>();
            if (result == null || !result.IsVisible || !result.ReturnButton.interactable)
            {
                throw new InvalidOperationException("Job 2 Return to Company button is unavailable.");
            }

            result.ReturnButton.onClick.Invoke();
            Transition(run, LawnEmpireQaState.WaitingForFinalHub, "Invoked Return to Company after Job 2.");
        }

        private static void TickWaitingForFinalHub(LawnEmpireQaRun run)
        {
            if (SceneManager.GetActiveScene().name != CompanyHubSceneName)
            {
                return;
            }

            if (run.lifecycleFrame == 0)
            {
                run.lifecycleFrame = Time.frameCount;
                return;
            }

            if (Time.frameCount - run.lifecycleFrame < 3)
            {
                return;
            }

            CompanyHubController hub = LawnEmpireQaAssertions.RequireCompanyHub(
                false,
                run.rewardedCash,
                run.rewardedReputation);
            if (!hub.SecondJobButton.interactable ||
                !GameAppController.Instance.Profile.HasCompleted(Milestone3B1Builder.Job2Id) ||
                run.companyHubLoadCount != 3)
            {
                throw new InvalidOperationException("Final Hub did not show both completed/unlocked commercial jobs.");
            }

            Transition(run, LawnEmpireQaState.CapturingFinalHub, "Final rewarded Hub shows both real job cards.");
        }

        private static void TickVerifyingPersistence(LawnEmpireQaRun run)
        {
            if (run.stateStep == 0)
            {
                run.stateStep = 1;
                Save(run, true);
                EditorApplication.isPlaying = false;
                run.statusMessage = "Exiting Play Mode before the real-save restart check.";
                return;
            }

            if (run.stateStep == 1)
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    return;
                }

                EditorSceneManager.OpenScene(VerticalSliceFoundationBuilder.BootScenePath, OpenSceneMode.Single);
                run.lastObservedScene = BootSceneName;
                run.activeScene = BootSceneName;
                run.stateStep = 2;
                Save(run, true);
                EditorApplication.isPlaying = true;
                run.statusMessage = "Re-entering Play Mode through Boot for persistence verification.";
                return;
            }

            if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().name != CompanyHubSceneName)
            {
                run.statusMessage = "Waiting for Boot to reload CompanyHub from the real save.";
                return;
            }

            if (run.lifecycleFrame == 0)
            {
                run.lifecycleFrame = Time.frameCount;
                return;
            }

            if (Time.frameCount - run.lifecycleFrame < 3)
            {
                return;
            }

            if (IsMilestone3B1(run))
            {
                CompanyHubController hub = LawnEmpireQaAssertions.RequireCompanyHub(
                    false,
                    run.rewardedCash,
                    run.rewardedReputation);
                PlayerProfile profile = GameAppController.Instance.Profile;
                JobProgress job2 = profile.FindJobProgress(Milestone3B1Builder.Job2Id);
                if (!profile.HasCompleted(JobId) ||
                    job2 == null ||
                    !job2.Completed ||
                    !job2.FirstCompletionRewardClaimed ||
                    job2.BestStars != run.persistedBestStars ||
                    !Mathf.Approximately(job2.BestCompletionTimeSeconds, run.persistedBestTime) ||
                    !Mathf.Approximately(job2.BestEfficiencyDistance, run.persistedBestDistance) ||
                    !hub.SecondJobButton.interactable ||
                    run.companyHubLoadCount != 4)
                {
                    throw new InvalidOperationException(
                        "Boot reload did not preserve both job records, Job 2 best metrics, rewards, or unlock state.");
                }
            }
            else
            {
                LawnEmpireQaAssertions.RequirePersistedProfile(run);
                if (run.companyHubLoadCount != 3)
                {
                    throw new InvalidOperationException(
                        $"Expected three total CompanyHub loads after persistence restart; observed {run.companyHubLoadCount}.");
                }
            }

            run.persistencePassed = true;
            Transition(run, LawnEmpireQaState.ExitingPlayMode, "Real save reloaded balances, best metrics, and first-completion state.");
        }

        private static void TickExitingPlayMode(LawnEmpireQaRun run)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                if (EditorApplication.isPlaying)
                {
                    EditorApplication.isPlaying = false;
                }

                run.statusMessage = "Waiting for clean Play Mode exit.";
                return;
            }

            Transition(run, LawnEmpireQaState.RunningEditModeTests, "Interactive flow complete; starting all Edit Mode tests.");
        }

        private static void TickTests(LawnEmpireQaRun run, TestMode mode)
        {
            LawnEmpireQaTestSummary summary =
                mode == TestMode.EditMode ? run.editModeTests : run.playModeTests;
            if (run.stateStep == 0)
            {
                if (mode == TestMode.PlayMode)
                {
                    UnregisterTestCallbacks();
                    run.stateStep = 1;
                    run.testRunGuid = "mcp-delegated";
                    run.statusMessage =
                        "Awaiting all Play Mode tests through the installed MCP test service.";
                    Save(run, true);
                    return;
                }

                RegisterTestCallbacks();
                run.stateStep = 1;
                run.testRunGuid = string.Empty;
                run.lastTestResultUnixSeconds = UnixNow();
                Save(run, true);
                TestRunnerApi api = ScriptableObject.CreateInstance<TestRunnerApi>();
                run.testRunGuid = api.Execute(new ExecutionSettings(new Filter { testMode = mode }));
                run.statusMessage = $"All {mode} tests started (run {run.testRunGuid}).";
                Save(run, true);
                return;
            }

            if (run.stateStep != 2)
            {
                if (mode == TestMode.PlayMode)
                {
                    run.statusMessage =
                        "Awaiting all Play Mode tests through the installed MCP test service.";
                    return;
                }

                string runnerFailure = run.consoleErrors.LastOrDefault(
                    error =>
                        error.IndexOf(
                            "UnityEditor.TestTools.TestRunner.TestRun.Tasks",
                            StringComparison.Ordinal) >= 0 ||
                        error.IndexOf(
                            "unexpected error happened while running tests",
                            StringComparison.OrdinalIgnoreCase) >= 0);
                if (!string.IsNullOrEmpty(runnerFailure) &&
                    UnixNow() - run.lastTestResultUnixSeconds > 30d)
                {
                    throw new InvalidOperationException(
                        $"Unity Test Framework stopped without RunFinished:\n{runnerFailure}");
                }

                run.statusMessage = $"Waiting for all {mode} tests to finish.";
                return;
            }

            if (!summary.completed)
            {
                throw new InvalidOperationException($"{mode} test callback finished without a summary.");
            }

            if (summary.failed > 0)
            {
                string failures = string.Join(
                    "\n",
                    run.testResults
                        .Where(item => item.mode == mode.ToString() && item.result == "Failed")
                        .Select(item => $"{item.name}: {item.message}"));
                throw new InvalidOperationException($"{mode} tests failed:\n{failures}");
            }

            run.testRunGuid = string.Empty;
            UnregisterTestCallbacks();
            Transition(
                run,
                mode == TestMode.EditMode
                    ? LawnEmpireQaState.RunningPlayModeTests
                    : LawnEmpireQaState.BuildingAndroid,
                $"{mode} tests passed ({summary.passed} passed, {summary.skipped} skipped).");
        }

        private static void TickBuildingAndroid(LawnEmpireQaRun run)
        {
            if (run.stateStep != 0)
            {
                return;
            }

            if (ElapsedInState(run) < 2d ||
                EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorApplication.isCompiling ||
                EditorApplication.isUpdating ||
                HasTransientTestAssets())
            {
                run.statusMessage = "Waiting for Unity Test Runner cleanup before the Android build.";
                return;
            }

            RestoreEditorSettings(run);
            CollectNativeConsoleMessages(run);
            if (run.consoleErrors.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Console contains {run.consoleErrors.Count} error(s) before the Android build.");
            }

            run.stateStep = 1;
            string buildDirectory = Path.Combine(Path.GetTempPath(), "LawnEmpire-QA", run.runId);
            Directory.CreateDirectory(buildDirectory);
            string apkPath = Path.Combine(
                buildDirectory,
                IsMilestone3B1(run)
                    ? "LawnEmpire-Milestone3B1-Development.apk"
                    : "LawnEmpire-Milestone3A-Development.apk");
            if (File.Exists(apkPath))
            {
                File.Delete(apkPath);
            }

            run.apkPath = apkPath;
            Save(run, true);
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = IsMilestone3B1(run)
                    ? new[]
                    {
                        VerticalSliceFoundationBuilder.BootScenePath,
                        VerticalSliceFoundationBuilder.CompanyHubScenePath,
                        VerticalSliceFoundationBuilder.JobScenePath,
                        Milestone3B1Builder.Job2ScenePath,
                        VerticalSliceFoundationBuilder.PrototypeScenePath
                    }
                    : new[]
                    {
                        VerticalSliceFoundationBuilder.BootScenePath,
                        VerticalSliceFoundationBuilder.CompanyHubScenePath,
                        VerticalSliceFoundationBuilder.JobScenePath,
                        VerticalSliceFoundationBuilder.PrototypeScenePath
                    },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            run.buildReportTotalSizeBytes = report.summary.totalSize;
            run.buildWarnings = report.summary.totalWarnings;
            run.buildErrors = report.summary.totalErrors;
            CollectNativeConsoleMessages(run);
            if (report.summary.result != BuildResult.Succeeded ||
                report.summary.totalErrors > 0 ||
                run.consoleErrors.Count > 0 ||
                !File.Exists(apkPath))
            {
                throw new InvalidOperationException(
                    $"Android Development build failed: {report.summary.result}, " +
                    $"BuildReport errors={report.summary.totalErrors}, Console errors={run.consoleErrors.Count}.");
            }

            run.apkFileSizeBytes = new FileInfo(apkPath).Length;
            if (run.apkFileSizeBytes <= 0)
            {
                throw new InvalidOperationException($"Android APK is empty: {apkPath}");
            }

            Transition(
                run,
                LawnEmpireQaState.WritingReport,
                $"Android Development APK built: {run.apkFileSizeBytes} filesystem bytes.");
        }

        private static void TickWritingReport(LawnEmpireQaRun run)
        {
            if (ElapsedInState(run) < 2d ||
                EditorApplication.isUpdating ||
                HasTransientTestAssets())
            {
                run.statusMessage = "Waiting for post-build cleanup before writing the final report.";
                return;
            }

            RestoreEditorSettings(run);
            CollectNativeConsoleMessages(run);
            run.gitStatus = RunGit("status --short");
            run.filesModifiedDuringQa = CompareTrackedFiles(run.initialFileHashes);
            run.finishTimeUtc = UtcNow();
            string milestone = string.IsNullOrWhiteSpace(run.milestone) ? "3A" : run.milestone;
            Transition(run, LawnEmpireQaState.Completed, $"Milestone {milestone} autonomous QA completed successfully.");
            run.status = "Completed";
            run.cleanupComplete = true;
            FinishCurrentState(run, "Passed", run.statusMessage);
            Save(run, true);
            ReleaseSubscriptions();
        }

        private static void TickCapture(
            LawnEmpireQaRun run,
            string fileName,
            LawnEmpireQaState nextState)
        {
            double minimumWait = run.state == LawnEmpireQaState.CapturingResult ? 1.0d : 0.4d;
            if (ElapsedInState(run) < minimumWait)
            {
                run.statusMessage = $"Waiting for a fully rendered {run.state} frame.";
                return;
            }

            if (LawnEmpireQaScreenshotUtility.Tick(run, fileName, out string path, out string error))
            {
                if (!run.screenshots.Contains(path))
                {
                    run.screenshots.Add(path);
                }

                Transition(run, nextState, $"Captured and validated {Path.GetFileName(path)} at 1080x1920.");
                return;
            }

            if (!string.IsNullOrWhiteSpace(error))
            {
                throw new InvalidOperationException(error);
            }

            run.statusMessage = $"Capturing {fileName}, attempt {run.captureAttempts}/3.";
        }

        private static void DriveMower(LawnEmpireQaRun run)
        {
            PrototypeGameFlow flow = Object.FindFirstObjectByType<PrototypeGameFlow>();
            MowerMovementController mower = Object.FindFirstObjectByType<MowerMovementController>();
            VirtualJoystickInputSource joystick = Object.FindFirstObjectByType<VirtualJoystickInputSource>();
            if (flow == null || mower == null || joystick == null || EventSystem.current == null)
            {
                throw new InvalidOperationException("Autonomous mower driver could not find the normal gameplay input boundary.");
            }

            if (flow.State != PrototypeState.Playing)
            {
                StopJoystick();
                return;
            }

            if (run.waypointIndex > 21)
            {
                LawnGridController lawn = Object.FindFirstObjectByType<LawnGridController>();
                throw new InvalidOperationException(
                    $"Automated mower exhausted the proven waypoint route at progress {lawn?.Grid.Progress:P2}.");
            }

            Vector3 target = GetWaypoint(run.waypointIndex, mower.transform.position.y);
            Vector3 delta = target - mower.transform.position;
            Vector2 movement = new Vector2(delta.x, delta.z);
            if (movement.magnitude <= 0.35f)
            {
                joystick.OnPointerUp(new PointerEventData(EventSystem.current));
                run.waypointIndex++;
                return;
            }

            RectTransform background = joystick.GetComponent<RectTransform>();
            float radius = Mathf.Min(background.rect.width, background.rect.height) * 0.45f;
            Vector2 clamped = Vector2.ClampMagnitude(movement.normalized, 1f);
            Vector3 worldPoint = background.TransformPoint(clamped * radius);
            PointerEventData pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, worldPoint)
            };
            joystick.OnDrag(pointer);
        }

        private static Vector3 GetWaypoint(int index, float y)
        {
            const float side = 5.2f;
            const float minZ = -8.2f;
            const float maxZ = 8.2f;
            const int rows = 21;
            if (index == 0)
            {
                return new Vector3(-side, y, minZ);
            }

            int row = index - 1;
            float progress = rows == 1 ? 0f : (float)row / (rows - 1);
            float z = Mathf.Lerp(minZ, maxZ, progress);
            float x = row % 2 == 0 ? side : -side;
            return new Vector3(x, y, z);
        }

        private static void DriveTrimmer(
            LawnEmpireQaRun run,
            EdgeTrimmingTaskController task,
            EdgeTrimDetector detector)
        {
            TrimmerMovementController movement = Object.FindFirstObjectByType<TrimmerMovementController>();
            VirtualJoystickInputSource joystick = Object.FindFirstObjectByType<VirtualJoystickInputSource>();
            if (movement == null || joystick == null || EventSystem.current == null || !movement.InputEnabled)
            {
                throw new InvalidOperationException("Autonomous trimmer driver could not find the normal gameplay input boundary.");
            }

            EdgeState state = detector.State;
            if (state.IsComplete || task.IsComplete)
            {
                StopJoystick();
                return;
            }

            int targetIndex;
            if (run.stateStep > 0)
            {
                targetIndex = FindNearestUntrimmedSegment(state, movement.transform.position);
                if (targetIndex < 0)
                {
                    StopJoystick();
                    return;
                }

                run.waypointIndex = targetIndex;
            }
            else
            {
                while (run.waypointIndex < state.SegmentCount && state.IsTrimmed(run.waypointIndex))
                {
                    run.waypointIndex++;
                }
            }

            if (run.stateStep == 0 && run.waypointIndex >= state.SegmentCount)
            {
                run.stateStep = 1;
                run.waypointIndex = FindNearestUntrimmedSegment(state, movement.transform.position);
                Save(run, false);
                StopJoystick();
                return;
            }

            int startIndex = run.waypointIndex;
            EdgeSegment start = state.GetSegment(startIndex);
            targetIndex = startIndex;
            if (run.stateStep == 0)
            {
                bool startsPath = startIndex == 0 ||
                                  state.GetSegment(startIndex - 1).PathIndex != start.PathIndex;
                int lookAhead = startsPath ? 2 : 8;
                while (targetIndex + 1 < state.SegmentCount &&
                       targetIndex - startIndex < lookAhead)
                {
                    EdgeSegment next = state.GetSegment(targetIndex + 1);
                    if (next.PathIndex != start.PathIndex ||
                        Vector3.Dot(start.Tangent, next.Tangent) < 0.99f)
                    {
                        break;
                    }

                    targetIndex++;
                }
            }

            Vector3 target = state.GetSegment(targetIndex).Position;
            Vector3 delta = target - movement.transform.position;
            Vector2 direction = new Vector2(delta.x, delta.z);
            float arrivalDistance = run.stateStep == 0 ? 0.75f : 0.35f;
            if (direction.magnitude < arrivalDistance)
            {
                EdgeSegment segment = state.GetSegment(targetIndex);
                if (run.stateStep == 0)
                {
                    run.waypointIndex = targetIndex + 1;
                }

                direction = new Vector2(segment.Tangent.x, segment.Tangent.z);
            }

            RectTransform background = joystick.GetComponent<RectTransform>();
            float radius = Mathf.Min(background.rect.width, background.rect.height) * 0.45f;
            float strength = Mathf.Clamp(direction.magnitude / 5f, 0.2f, 1f);
            Vector3 worldPoint = background.TransformPoint(direction.normalized * strength * radius);
            PointerEventData pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, worldPoint)
            };
            joystick.OnDrag(pointer);
        }

        private static int FindNearestUntrimmedSegment(EdgeState state, Vector3 position)
        {
            int nearest = -1;
            float bestSqrDistance = float.MaxValue;
            for (int index = 0; index < state.SegmentCount; index++)
            {
                if (state.IsTrimmed(index))
                {
                    continue;
                }

                Vector3 delta = state.GetSegment(index).Position - position;
                delta.y = 0f;
                float sqrDistance = delta.sqrMagnitude;
                if (sqrDistance < bestSqrDistance)
                {
                    nearest = index;
                    bestSqrDistance = sqrDistance;
                }
            }

            return nearest;
        }

        private static void StopJoystick()
        {
            VirtualJoystickInputSource joystick = Object.FindFirstObjectByType<VirtualJoystickInputSource>();
            if (joystick != null && EventSystem.current != null)
            {
                joystick.OnPointerUp(new PointerEventData(EventSystem.current));
            }
        }

        private static void ObserveActiveScene(LawnEmpireQaRun run)
        {
            Scene active = SceneManager.GetActiveScene();
            run.activeScene = active.IsValid() ? active.name : string.Empty;
            run.loadedScenes.Clear();
            for (int index = 0; index < SceneManager.sceneCount; index++)
            {
                Scene scene = SceneManager.GetSceneAt(index);
                run.loadedScenes.Add($"{scene.name}|loaded={scene.isLoaded}|active={scene == active}");
            }

            if (string.IsNullOrWhiteSpace(run.activeScene) ||
                string.Equals(run.lastObservedScene, run.activeScene, StringComparison.Ordinal))
            {
                return;
            }

            run.lastObservedScene = run.activeScene;
            if (run.activeScene == CompanyHubSceneName)
            {
                run.companyHubLoadCount++;
            }
            else if (run.activeScene == JobSceneName)
            {
                run.jobSceneLoadCount++;
            }
            else if (run.activeScene == "Job_Residential_02")
            {
                run.job2SceneLoadCount++;
            }
        }

        private static void Transition(
            LawnEmpireQaRun run,
            LawnEmpireQaState next,
            string message)
        {
            FinishCurrentState(run, "Passed", message);
            EnterState(run, next, message, true);
        }

        private static void EnterState(
            LawnEmpireQaRun run,
            LawnEmpireQaState state,
            string message,
            bool save)
        {
            run.state = state;
            run.currentState = state.ToString();
            run.stateEnteredUnixSeconds = UnixNow();
            run.stateStep = 0;
            run.lifecycleFrame = 0;
            run.captureAttempts = 0;
            run.pendingScreenshotPath = string.Empty;
            run.statusMessage = message;
            run.states.Add(NewStateRecord(state, message));
            if (save)
            {
                Save(run, true);
            }
        }

        private static LawnEmpireQaStateRecord NewStateRecord(
            LawnEmpireQaState state,
            string message)
        {
            return new LawnEmpireQaStateRecord
            {
                state = state.ToString(),
                result = "Running",
                message = message,
                startedUtc = UtcNow(),
                timeoutSeconds = LawnEmpireQaStateCatalog.IsTerminal(state) || state == LawnEmpireQaState.Idle
                    ? 0d
                    : LawnEmpireQaStateCatalog.GetTimeoutSeconds(state)
            };
        }

        private static void FinishCurrentState(
            LawnEmpireQaRun run,
            string result,
            string message)
        {
            LawnEmpireQaStateRecord record = run.states.LastOrDefault(
                item => item.state == run.state.ToString() && item.result == "Running");
            if (record == null)
            {
                return;
            }

            record.result = result;
            record.message = message;
            record.finishedUtc = UtcNow();
            record.durationSeconds = Math.Max(0d, ElapsedInState(run));
        }

        private static void Fail(
            LawnEmpireQaRun run,
            string reason,
            Exception exception = null)
        {
            StopJoystick();
            FinishCurrentState(run, "Failed", reason);
            run.failureState = run.state.ToString();
            run.failureReason = reason;
            run.failureStack = exception?.ToString() ?? string.Empty;
            run.failureContext =
                $"EditorApplication.isPlaying={EditorApplication.isPlaying}\n" +
                $"EditorApplication.isPlayingOrWillChangePlaymode={EditorApplication.isPlayingOrWillChangePlaymode}\n" +
                $"EditorApplication.isCompiling={EditorApplication.isCompiling}\n" +
                LawnEmpireQaAssertions.CaptureDiagnostics();
            run.state = LawnEmpireQaState.Failed;
            run.currentState = run.state.ToString();
            run.status = "Failed";
            run.statusMessage = reason;
            run.stateEnteredUnixSeconds = UnixNow();
            run.stateStep = 0;
            run.captureAttempts = 0;
            run.states.Add(NewStateRecord(run.state, reason));
            Save(run, true);
        }

        private static void TickTerminalCleanup(LawnEmpireQaRun run)
        {
            if (run.cleanupComplete)
            {
                ReleaseSubscriptions();
                return;
            }

            if (run.state == LawnEmpireQaState.Completed)
            {
                run.cleanupComplete = true;
            }
            else if (EditorApplication.isPlaying)
            {
                if (run.state == LawnEmpireQaState.Failed &&
                    ElapsedInState(run) < 8d &&
                    LawnEmpireQaScreenshotUtility.Tick(run, "failure.png", out string path, out _))
                {
                    if (!run.screenshots.Contains(path))
                    {
                        run.screenshots.Add(path);
                    }
                }

                if (ElapsedInState(run) < 8d && run.state == LawnEmpireQaState.Failed)
                {
                    Save(run, true);
                    return;
                }

                EditorApplication.isPlaying = false;
                run.statusMessage = $"{run.state}; waiting for safe Play Mode exit.";
                Save(run, true);
                return;
            }
            else if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }
            else
            {
                TryRestoreEditorSettings(run);
                run.cleanupComplete = true;
            }

            run.finishTimeUtc = UtcNow();
            run.gitStatus = RunGit("status --short");
            run.filesModifiedDuringQa = CompareTrackedFiles(run.initialFileHashes);
            FinishCurrentState(
                run,
                run.state == LawnEmpireQaState.Cancelled ? "Cancelled" : "Failed",
                run.statusMessage);
            Save(run, true);
            ReleaseSubscriptions();
        }

        private static void Save(LawnEmpireQaRun run, bool writeReport)
        {
            if (run == null)
            {
                return;
            }

            run.currentState = run.state.ToString();
            run.lastWriteUnixSeconds = UnixNow();
            if (writeReport)
            {
                LawnEmpireQaReport.Write(run);
            }
            else
            {
                LawnEmpireQaReport.WriteState(run);
            }

            SessionState.SetString(SessionKey, run.jsonReportPath);
        }

        private static LawnEmpireQaRun Load()
        {
            string persisted = SessionState.GetString(SessionKey, string.Empty);
            if (string.IsNullOrWhiteSpace(persisted))
            {
                return null;
            }

            string json = persisted.TrimStart().StartsWith("{", StringComparison.Ordinal)
                ? persisted
                : File.Exists(persisted)
                    ? File.ReadAllText(persisted)
                    : string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            LawnEmpireQaRun run = JsonUtility.FromJson<LawnEmpireQaRun>(json);
            if (run == null)
            {
                return null;
            }

            run.states ??= new List<LawnEmpireQaStateRecord>();
            run.testResults ??= new List<LawnEmpireQaTestResult>();
            run.screenshots ??= new List<string>();
            run.consoleErrors ??= new List<string>();
            run.consoleWarnings ??= new List<string>();
            run.loadedScenes ??= new List<string>();
            run.filesModifiedDuringQa ??= new List<string>();
            run.initialFileHashes ??= new List<LawnEmpireQaFileHash>();
            run.editModeTests ??= new LawnEmpireQaTestSummary();
            run.playModeTests ??= new LawnEmpireQaTestSummary();
            return run;
        }

        private static double ElapsedInState(LawnEmpireQaRun run)
        {
            return Math.Max(0d, UnixNow() - run.stateEnteredUnixSeconds);
        }

        private static double UnixNow()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000d;
        }

        private static string UtcNow()
        {
            return DateTime.UtcNow.ToString("O");
        }

        private static string ProjectRoot => Path.GetFullPath(Path.GetDirectoryName(Application.dataPath));

        private static void BuildMilestone(LawnEmpireQaRun run)
        {
            if (IsMilestone3B1(run))
            {
                Milestone3B1Builder.BuildFromCommandLine();
            }
            else
            {
                VerticalSliceFoundationBuilder.BuildFromCommandLine();
            }
        }

        private static bool IsMilestone3B1(LawnEmpireQaRun run)
        {
            return string.Equals(run?.milestone, "3B1", StringComparison.Ordinal);
        }

        private static string BuilderFingerprint(bool milestone3B1)
        {
            List<string> assetPaths = new List<string>
            {
                VerticalSliceFoundationBuilder.BootScenePath,
                VerticalSliceFoundationBuilder.CompanyHubScenePath,
                VerticalSliceFoundationBuilder.JobScenePath,
                VerticalSliceFoundationBuilder.PrototypeScenePath,
                "Assets/_Game/Data/VerticalSlice/Customer_MayaThompson.asset",
                "Assets/_Game/Data/VerticalSlice/Property_MapleStreet.asset",
                "Assets/_Game/Data/VerticalSlice/Reward_Residential_01.asset",
                "Assets/_Game/Data/VerticalSlice/StarCriteria_Residential_01.asset",
                "Assets/_Game/Data/VerticalSlice/Job_Residential_01.asset",
                "Assets/_Game/Data/VerticalSlice/JobCatalog.asset",
                "Assets/_Game/Data/VerticalSlice/CompanyProgression.asset"
            };
            if (milestone3B1)
            {
                assetPaths.Add(Milestone3B1Builder.Job2ScenePath);
                assetPaths.Add("Assets/_Game/Data/Milestone3B1/Job_Residential_02.asset");
                assetPaths.Add("Assets/_Game/Data/Milestone3B1/EdgePaths_OakviewCurbside.asset");
                assetPaths.Add("Assets/_Game/Data/Milestone3B1/TrimmerConfig.asset");
                assetPaths.Add("Assets/_Game/Data/Milestone3B1/Tool_Mower.asset");
                assetPaths.Add("Assets/_Game/Data/Milestone3B1/Tool_StringTrimmer.asset");
            }
            StringBuilder signature = new StringBuilder(32768);
            foreach (string path in assetPaths)
            {
                string guid = AssetDatabase.AssetPathToGUID(path);
                if (string.IsNullOrWhiteSpace(guid))
                {
                    throw new FileNotFoundException("Builder output is missing.", path);
                }

                signature.Append(path).Append('|').Append(guid).AppendLine();
            }

            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                signature.Append("build|").Append(scene.path).Append('|').Append(scene.enabled).AppendLine();
            }

            List<string> scenePaths = new List<string>
            {
                VerticalSliceFoundationBuilder.BootScenePath,
                VerticalSliceFoundationBuilder.CompanyHubScenePath,
                VerticalSliceFoundationBuilder.JobScenePath,
                VerticalSliceFoundationBuilder.PrototypeScenePath
            };
            if (milestone3B1)
            {
                scenePaths.Insert(3, Milestone3B1Builder.Job2ScenePath);
            }
            foreach (string path in scenePaths)
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                signature.Append("scene|").Append(path).AppendLine();
                foreach (GameObject root in scene.GetRootGameObjects().OrderBy(item => item.name, StringComparer.Ordinal))
                {
                    AppendHierarchySignature(signature, root.transform, string.Empty);
                }
            }

            JobDefinition job = AssetDatabase.LoadAssetAtPath<JobDefinition>(
                "Assets/_Game/Data/VerticalSlice/Job_Residential_01.asset");
            LawnPrototypeConfig prototypeConfig = AssetDatabase.LoadAssetAtPath<LawnPrototypeConfig>(
                "Assets/_Game/Data/Prototype/LawnPrototypeConfig.asset");
            signature.Append("job|")
                .Append(job?.StableId).Append('|')
                .Append(job?.SceneName).Append('|')
                .Append(job?.MinimumCompanyLevel).Append('|')
                .Append(job?.MinimumReputation).AppendLine();
            signature.Append("threshold|").Append(prototypeConfig?.CompletionThreshold).AppendLine();
            using SHA256 sha = SHA256.Create();
            return Hex(sha.ComputeHash(Encoding.UTF8.GetBytes(signature.ToString())));
        }

        private static void AppendHierarchySignature(
            StringBuilder signature,
            Transform transform,
            string parentPath)
        {
            string path = string.IsNullOrEmpty(parentPath)
                ? transform.name
                : $"{parentPath}/{transform.name}";
            signature.Append(path)
                .Append("|active=")
                .Append(transform.gameObject.activeSelf)
                .Append("|components=")
                .Append(string.Join(
                    ",",
                    transform.GetComponents<Component>()
                        .Where(item => item != null)
                        .Select(item => item.GetType().FullName)))
                .AppendLine();
            for (int index = 0; index < transform.childCount; index++)
            {
                AppendHierarchySignature(signature, transform.GetChild(index), path);
            }
        }

        private static bool ValidateBuildScenes(bool milestone3B1)
        {
            List<string> required = new List<string>
            {
                VerticalSliceFoundationBuilder.BootScenePath,
                VerticalSliceFoundationBuilder.CompanyHubScenePath,
                VerticalSliceFoundationBuilder.JobScenePath,
                VerticalSliceFoundationBuilder.PrototypeScenePath
            };
            if (milestone3B1)
            {
                required.Insert(3, Milestone3B1Builder.Job2ScenePath);
            }
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int index = 0; index < required.Count; index++)
            {
                if (scenes.Length <= index || !scenes[index].enabled || scenes[index].path != required[index])
                {
                    throw new InvalidOperationException(
                        $"Build scene {index} mismatch. Expected {required[index]}.");
                }
            }

            string[] names = required.Select(path => Path.GetFileNameWithoutExtension(path)).ToArray();
            string[] expected = milestone3B1
                ? new[] { BootSceneName, CompanyHubSceneName, JobSceneName, "Job_Residential_02", PrototypeSceneName }
                : new[] { BootSceneName, CompanyHubSceneName, JobSceneName, PrototypeSceneName };
            if (!names.SequenceEqual(expected))
            {
                throw new InvalidOperationException("Required Build Settings scene names are invalid.");
            }

            return true;
        }

        private static void ClearConsoleSafely()
        {
            try
            {
                Type logEntries = Type.GetType("UnityEditor.LogEntries, UnityEditor.CoreModule");
                logEntries?.GetMethod("Clear", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public)
                    ?.Invoke(null, null);
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogWarning($"Lawn Empire QA could not clear the Console safely: {exception.Message}");
            }
        }

        private static void CollectNativeConsoleMessages(LawnEmpireQaRun run)
        {
            const int errorMask = 1 | 2 | 16 | 64 | 256 | 2048 | 131072 | 2097152;
            const int warningMask = 128 | 512 | 4096;
            System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic;
            Type entriesType = Type.GetType("UnityEditor.LogEntries, UnityEditor.CoreModule");
            Type entryType = Type.GetType("UnityEditor.LogEntry, UnityEditor.CoreModule");
            if (entriesType == null || entryType == null)
            {
                return;
            }

            System.Reflection.MethodInfo start = entriesType.GetMethod("StartGettingEntries", flags);
            System.Reflection.MethodInfo end = entriesType.GetMethod("EndGettingEntries", flags);
            System.Reflection.MethodInfo get = entriesType.GetMethod("GetEntryInternal", flags);
            System.Reflection.FieldInfo messageField = entryType.GetField("message", flags);
            System.Reflection.FieldInfo modeField = entryType.GetField("mode", flags);
            if (start == null || end == null || get == null || messageField == null || modeField == null)
            {
                return;
            }

            int count = (int)start.Invoke(null, null);
            try
            {
                for (int index = 0; index < count; index++)
                {
                    object entry = Activator.CreateInstance(entryType);
                    if (!(bool)get.Invoke(null, new[] { (object)index, entry }))
                    {
                        continue;
                    }

                    int mode = (int)modeField.GetValue(entry);
                    string message = messageField.GetValue(entry) as string ?? string.Empty;
                    List<string> target = (mode & errorMask) != 0
                        ? run.consoleErrors
                        : (mode & warningMask) != 0
                            ? run.consoleWarnings
                            : message.StartsWith("1 URP assets included in build", StringComparison.Ordinal) ||
                              message.StartsWith(
                                  "Stripping Runtime Debug Shader Variants",
                                  StringComparison.Ordinal)
                                ? run.consoleWarnings
                                : null;
                    if (target != null && target.Count < 200 && !target.Contains(message))
                    {
                        target.Add(message);
                    }
                }
            }
            finally
            {
                end.Invoke(null, null);
            }
        }

        private static bool HasTransientTestAssets()
        {
            return Directory.EnumerateFiles(Application.dataPath, "InitTestScene*.unity", SearchOption.TopDirectoryOnly).Any() ||
                   File.Exists(Path.Combine(Application.dataPath, "Resources", "PerformanceTestRunInfo.json")) ||
                   File.Exists(Path.Combine(Application.dataPath, "Resources", "PerformanceTestRunSettings.json"));
        }

        private static void RestoreEditorSettings(LawnEmpireQaRun run)
        {
            UnityEditor.PlayerSettings.runInBackground = run.originalRunInBackground;
            EditorSettings.enterPlayModeOptions =
                (EnterPlayModeOptions)run.originalEnterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = run.originalEnterPlayModeOptionsEnabled;
            EditorPrefs.SetInt(ApplicationIdleTimeKey, run.originalApplicationIdleTime);
            EditorPrefs.SetInt(InteractionModeKey, run.originalInteractionMode);
            ApplyInteractionModeSettings();
            AssetDatabase.SaveAssets();
            run.editorSettingsRestored =
                UnityEditor.PlayerSettings.runInBackground == run.originalRunInBackground &&
                EditorSettings.enterPlayModeOptionsEnabled == run.originalEnterPlayModeOptionsEnabled &&
                (int)EditorSettings.enterPlayModeOptions == run.originalEnterPlayModeOptions &&
                EditorPrefs.GetInt(ApplicationIdleTimeKey, 4) == run.originalApplicationIdleTime &&
                EditorPrefs.GetInt(InteractionModeKey, 0) == run.originalInteractionMode;
            if (!run.editorSettingsRestored)
            {
                throw new InvalidOperationException("Could not restore PlayerSettings.runInBackground after QA.");
            }
        }

        private static void TryRestoreEditorSettings(LawnEmpireQaRun run)
        {
            try
            {
                RestoreEditorSettings(run);
            }
            catch (Exception exception)
            {
                run.consoleWarnings.Add($"Could not restore Editor settings during cleanup: {exception.Message}");
            }
        }

        private static void ApplyInteractionModeSettings()
        {
            typeof(EditorApplication)
                .GetMethod(
                    "UpdateInteractionModeSettings",
                    System.Reflection.BindingFlags.Static |
                    System.Reflection.BindingFlags.NonPublic)
                ?.Invoke(null, null);
        }

        private static string ReadMcpVersion()
        {
            string packageCache = Path.Combine(ProjectRoot, "Library", "PackageCache");
            if (!Directory.Exists(packageCache))
            {
                return "not resolved";
            }

            string directory = Directory.GetDirectories(packageCache, "com.coplaydev.unity-mcp@*").FirstOrDefault();
            string packageJson = directory == null ? null : Path.Combine(directory, "package.json");
            if (packageJson == null || !File.Exists(packageJson))
            {
                return "not resolved";
            }

            McpPackageInfo info = JsonUtility.FromJson<McpPackageInfo>(File.ReadAllText(packageJson));
            return string.IsNullOrWhiteSpace(info?.version) ? "unknown" : info.version;
        }

        private static string RunGit(string arguments)
        {
            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = arguments,
                    WorkingDirectory = ProjectRoot,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                using Process process = Process.Start(startInfo);
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit(10000);
                return process.ExitCode == 0 ? output.TrimEnd() : $"git error: {error.TrimEnd()}";
            }
            catch (Exception exception)
            {
                return $"git unavailable: {exception.Message}";
            }
        }

        private static List<LawnEmpireQaFileHash> SnapshotTrackedFiles()
        {
            string output = RunGit("ls-files");
            List<LawnEmpireQaFileHash> files = new List<LawnEmpireQaFileHash>();
            if (output.StartsWith("git ", StringComparison.Ordinal))
            {
                return files;
            }

            foreach (string relative in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string absolute = Path.Combine(ProjectRoot, relative);
                if (File.Exists(absolute))
                {
                    files.Add(new LawnEmpireQaFileHash { path = relative, sha256 = Sha256(absolute) });
                }
            }

            return files;
        }

        private static List<string> CompareTrackedFiles(IReadOnlyList<LawnEmpireQaFileHash> initial)
        {
            List<string> modified = new List<string>();
            if (initial == null)
            {
                return modified;
            }

            foreach (LawnEmpireQaFileHash file in initial)
            {
                string absolute = Path.Combine(ProjectRoot, file.path);
                string current = File.Exists(absolute) ? Sha256(absolute) : "deleted";
                if (!string.Equals(file.sha256, current, StringComparison.Ordinal))
                {
                    modified.Add(file.path);
                }
            }

            return modified;
        }

        private static string Sha256(string path)
        {
            using SHA256 sha = SHA256.Create();
            return Hex(sha.ComputeHash(File.ReadAllBytes(path)));
        }

        private static string Hex(byte[] bytes)
        {
            return BitConverter.ToString(bytes).Replace("-", string.Empty).ToLowerInvariant();
        }

        [Serializable]
        private sealed class McpPackageInfo
        {
            public string version;
        }
    }

    internal sealed class LawnEmpireQaTestCallbacks : ICallbacks
    {
        public void RunStarted(ITestAdaptor testsToRun)
        {
        }

        public void RunFinished(ITestResultAdaptor result)
        {
            LawnEmpireQaRunner.OnTestRunFinished(result);
        }

        public void TestStarted(ITestAdaptor test)
        {
        }

        public void TestFinished(ITestResultAdaptor result)
        {
            LawnEmpireQaRunner.OnTestFinished(result);
        }
    }
}
