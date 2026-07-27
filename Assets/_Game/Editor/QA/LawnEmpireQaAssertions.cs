using System;
using System.Linq;
using System.Text;
using LawnEmpire.Gameplay.Jobs;
using LawnEmpire.Gameplay.Lawn;
using LawnEmpire.Gameplay.Tools;
using LawnEmpire.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace LawnEmpire.Editor.QA
{
    public static class LawnEmpireQaAssertions
    {
        private const string JobId = "residential_mowing_01";

        public static CompanyHubController RequireCompanyHub(bool cleanProfile, int cash, int reputation)
        {
            RequireActiveScene("CompanyHub");
            CompanyHubController hub = RequireSingle<CompanyHubController>();
            GameAppController app = RequireSingle<GameAppController>();
            RequireSingle<EventSystem>();
            if (!hub.IsConfigured || hub.DisplayedJob == null || hub.DisplayedJob.StableId != JobId)
            {
                throw new InvalidOperationException("CompanyHubController did not finish initialization with the residential job.");
            }

            if (app.Profile == null || app.Profile.Cash != cash || app.Profile.Reputation != reputation)
            {
                throw new InvalidOperationException(
                    $"Profile mismatch in CompanyHub. Expected cash={cash}, reputation={reputation}; " +
                    $"actual cash={app.Profile?.Cash}, reputation={app.Profile?.Reputation}.");
            }

            if (hub.CashText.text != $"${cash:N0}" || hub.ReputationText.text != $"{reputation} REP")
            {
                throw new InvalidOperationException(
                    $"CompanyHub text mismatch. Cash='{hub.CashText.text}', reputation='{hub.ReputationText.text}'.");
            }

            Button[] startButtons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(button => button.name == "StartJobButton" && button.gameObject.activeInHierarchy)
                .ToArray();
            if (startButtons.Length != 1 || startButtons[0] != hub.StartJobButton || !hub.StartJobButton.interactable)
            {
                throw new InvalidOperationException(
                    $"Expected one interactable active job card; found {startButtons.Length}, interactable={hub.StartJobButton.interactable}.");
            }

            if (cleanProfile && (app.CompanyLevel != 1 || cash != 0 || reputation != 0))
            {
                throw new InvalidOperationException(
                    $"Clean profile mismatch. level={app.CompanyLevel}, cash={cash}, reputation={reputation}.");
            }

            return hub;
        }

        public static JobSceneController RequireJobSession(bool requireMovement)
        {
            RequireActiveScene("Job_Residential_01");
            JobSceneController controller = RequireSingle<JobSceneController>();
            GameAppController app = RequireSingle<GameAppController>();
            JobHudController hud = RequireSingle<JobHudController>();
            RequireSingle<EventSystem>();
            RequireSingleActiveCamera();
            RequireSingle<PrototypeGameFlow>();
            RequireSingle<LawnGridController>();

            if (!controller.IsConfigured ||
                controller.SceneJob == null ||
                controller.SceneJob.StableId != JobId ||
                app.SelectedJob != controller.SceneJob ||
                controller.Session == null ||
                app.ActiveSession != controller.Session ||
                controller.Session.State != JobSessionState.Active)
            {
                throw new InvalidOperationException("Residential job scene did not create exactly one valid active session.");
            }

            if (!hud.IsConfigured ||
                string.IsNullOrWhiteSpace(hud.ElapsedTimeText.text) ||
                string.IsNullOrWhiteSpace(hud.DistanceText.text))
            {
                throw new InvalidOperationException("Job HUD did not receive initialized session metrics.");
            }

            if (requireMovement &&
                (controller.Session.ElapsedActiveSeconds <= 0f ||
                 controller.Session.MowerTravelDistance <= 0f ||
                 hud.DistanceText.text == "0 m"))
            {
                throw new InvalidOperationException(
                    $"Live session metrics did not advance. time={controller.Session.ElapsedActiveSeconds:0.00}, " +
                    $"distance={controller.Session.MowerTravelDistance:0.00}, HUD='{hud.ElapsedTimeText.text}', '{hud.DistanceText.text}'.");
            }

            return controller;
        }

        public static JobResult RequireResult(LawnEmpireQaRun run)
        {
            JobSceneController controller = RequireSingle<JobSceneController>();
            JobResultUIController resultUi = RequireSingle<JobResultUIController>();
            GameAppController app = RequireSingle<GameAppController>();
            JobResult result = resultUi.DisplayedResult;
            if (!resultUi.IsVisible || result == null || !result.IsValid || result.FinalLawnProgress < 0.9999f)
            {
                throw new InvalidOperationException("The real result UI did not present a valid 100 percent job result.");
            }

            StarEvaluation expectedStars = JobScoringCalculator.Calculate(
                true,
                result.ElapsedActiveSeconds,
                result.MowerTravelDistance,
                result.ParTimeSeconds,
                result.DistanceTarget);
            if (result.StarsEarned != expectedStars.Stars ||
                result.UnderParTime != expectedStars.UnderParTime ||
                result.UnderDistanceTarget != expectedStars.UnderDistanceTarget)
            {
                throw new InvalidOperationException(
                    $"Scoring mismatch. expected={expectedStars.Stars}, actual={result.StarsEarned}.");
            }

            int expectedCash = run.cleanCash + result.TotalCash;
            int expectedReputation = run.cleanReputation + result.ReputationEarned;
            if (!result.RewardApplied ||
                !result.FirstCompletion ||
                result.FirstCompletionCash <= 0 ||
                app.Profile.Cash != expectedCash ||
                app.Profile.Reputation != expectedReputation)
            {
                throw new InvalidOperationException(
                    $"Reward mismatch. applied={result.RewardApplied}, first={result.FirstCompletion}, " +
                    $"profile={app.Profile.Cash}/{app.Profile.Reputation}, expected={expectedCash}/{expectedReputation}.");
            }

            Transform resultCard = controller.transform.Find(
                "PrototypeUI/JobResultOverlay/SafeArea/ResultCard");
            if (resultCard == null ||
                !ContainsText(resultCard, "100% Lawn Complete") ||
                !ContainsText(resultCard, "Active Time") ||
                !ContainsText(resultCard, "Mower Distance") ||
                !resultUi.ReturnButton.interactable)
            {
                throw new InvalidOperationException("Result UI is missing completion, metrics, or an interactable Return to Company button.");
            }

            return result;
        }

        public static void RequirePersistedProfile(LawnEmpireQaRun run)
        {
            CompanyHubController hub = RequireCompanyHub(false, run.rewardedCash, run.rewardedReputation);
            GameAppController app = GameAppController.Instance;
            JobProgress progress = app.Profile.FindJobProgress(JobId);
            if (progress == null ||
                !progress.Completed ||
                !progress.FirstCompletionRewardClaimed ||
                progress.BestStars != run.persistedBestStars ||
                !Approximately(progress.BestCompletionTimeSeconds, run.persistedBestTime) ||
                !Approximately(progress.BestMowerDistance, run.persistedBestDistance))
            {
                throw new InvalidOperationException(
                    $"Persisted job progress mismatch. completed={progress?.Completed}, stars={progress?.BestStars}, " +
                    $"time={progress?.BestCompletionTimeSeconds}, distance={progress?.BestMowerDistance}, " +
                    $"first={progress?.FirstCompletionRewardClaimed}.");
            }

            if (hub.CashText.text != $"${run.rewardedCash:N0}")
            {
                throw new InvalidOperationException("Rewarded CompanyHub did not display the persisted cash value.");
            }
        }

        public static string CaptureDiagnostics()
        {
            StringBuilder text = new StringBuilder(8192);
            Scene active = SceneManager.GetActiveScene();
            text.AppendLine($"activeScene={active.name}");
            text.AppendLine($"isPlaying={Application.isPlaying}");
            text.AppendLine($"loadedSceneCount={SceneManager.sceneCount}");
            for (int index = 0; index < SceneManager.sceneCount; index++)
            {
                Scene scene = SceneManager.GetSceneAt(index);
                text.AppendLine($"scene[{index}]={scene.name}, loaded={scene.isLoaded}, roots={scene.rootCount}");
            }

            GameAppController app = GameAppController.Instance;
            text.AppendLine($"GameAppController.count={Count<GameAppController>()}");
            text.AppendLine($"CompanyHubController.count={Count<CompanyHubController>()}");
            text.AppendLine($"JobSceneController.count={Count<JobSceneController>()}");
            text.AppendLine($"EventSystem.count={Count<EventSystem>()}");
            text.AppendLine($"Camera.activeCount={Camera.allCamerasCount}");
            if (app != null)
            {
                text.AppendLine(
                    $"app.profile={app.Profile?.Cash}/{app.Profile?.Reputation}, selected={app.SelectedJob?.StableId}, " +
                    $"session={app.ActiveSession?.State}, result={app.CurrentResult?.IsValid}");
            }

            CompanyHubController hub = Object.FindFirstObjectByType<CompanyHubController>();
            if (hub != null)
            {
                text.AppendLine(
                    $"hub.configured={hub.IsConfigured}, displayedJob={hub.DisplayedJob?.StableId}, " +
                    $"cashText={hub.CashText?.text}, reputationText={hub.ReputationText?.text}, " +
                    $"startInteractable={hub.StartJobButton?.interactable}");
            }

            JobSceneController job = Object.FindFirstObjectByType<JobSceneController>();
            if (job != null)
            {
                text.AppendLine(
                    $"job.configured={job.IsConfigured}, sceneJob={job.SceneJob?.StableId}, " +
                    $"session={job.Session?.State}, time={job.Session?.ElapsedActiveSeconds}, " +
                    $"distance={job.Session?.MowerTravelDistance}, resultVisible={job.ResultUi?.IsVisible}");
            }

            foreach (GameObject root in active.GetRootGameObjects())
            {
                AppendHierarchy(text, root.transform, 0);
                if (text.Length > 30000)
                {
                    text.AppendLine("hierarchy truncated");
                    break;
                }
            }

            return text.ToString();
        }

        private static T RequireSingle<T>() where T : Component
        {
            T[] items = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (items.Length != 1)
            {
                throw new InvalidOperationException($"Expected exactly one {typeof(T).Name}; found {items.Length}.");
            }

            return items[0];
        }

        private static int Count<T>() where T : Component
        {
            return Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        }

        private static void RequireActiveScene(string name)
        {
            string actual = SceneManager.GetActiveScene().name;
            if (actual != name)
            {
                throw new InvalidOperationException($"Expected active scene '{name}', found '{actual}'.");
            }
        }

        private static void RequireSingleActiveCamera()
        {
            Camera[] cameras = Camera.allCameras;
            if (cameras.Length != 1)
            {
                throw new InvalidOperationException($"Expected exactly one active camera; found {cameras.Length}.");
            }
        }

        private static bool ContainsText(Transform root, string fragment)
        {
            return root.GetComponentsInChildren<Text>(true)
                .Any(label => label.text != null && label.text.Contains(fragment, StringComparison.Ordinal));
        }

        private static bool Approximately(float left, float right)
        {
            return Mathf.Abs(left - right) <= 0.01f;
        }

        private static void AppendHierarchy(StringBuilder text, Transform transform, int depth)
        {
            text.Append(' ', depth * 2)
                .Append(transform.name)
                .Append(" active=")
                .Append(transform.gameObject.activeInHierarchy)
                .Append(" components=")
                .AppendLine(string.Join(",", transform.GetComponents<Component>().Where(item => item != null).Select(item => item.GetType().Name)));
            for (int index = 0; index < transform.childCount; index++)
            {
                AppendHierarchy(text, transform.GetChild(index), depth + 1);
            }
        }
    }
}
