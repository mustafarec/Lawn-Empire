using System;
using System.Collections;
using System.IO;
using LawnEmpire.Gameplay.Jobs;
using LawnEmpire.Gameplay.Lawn;
using LawnEmpire.Gameplay.Tools;
using LawnEmpire.Gameplay.Trimming;
using LawnEmpire.Input;
using LawnEmpire.Services;
using LawnEmpire.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace LawnEmpire.Tests.PlayMode
{
    public sealed class Milestone3B1PlayModeTests
    {
        private string _savePath;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (GameAppController.Instance != null)
            {
                Object.Destroy(GameAppController.Instance.gameObject);
                yield return null;
            }

            _savePath = Path.Combine(Path.GetTempPath(), $"LawnEmpire-M3B1-Play-{Guid.NewGuid():N}.json");
            GameAppController.SavePathOverrideForTests = _savePath;
            new JsonLocalSaveService(_savePath).Delete();
            Time.timeScale = 1f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (GameAppController.Instance != null)
            {
                Object.Destroy(GameAppController.Instance.gameObject);
                yield return null;
            }

            new JsonLocalSaveService(_savePath).Delete();
            GameAppController.SavePathOverrideForTests = null;
        }

        [UnityTest]
        public IEnumerator CleanProfileShowsJobTwoLocked()
        {
            CompanyHubController hub = null;
            yield return LoadHub(value => hub = value);
            Assert.That(hub.SecondJobButton.interactable, Is.False);
            Assert.That(FindHubText("AvailableJobCard2/AvailableLabel").text, Does.Contain("LOCKED"));
        }

        [UnityTest]
        public IEnumerator JobOneCompletionUnlocksJobTwoWhenConfigured()
        {
            CompanyHubController hub = null;
            yield return UnlockJobTwo(value => hub = value);
            Assert.That(hub.SecondJobButton.interactable, Is.True);
            Assert.That(GameAppController.Instance.Profile.HasCompleted("residential_mowing_01"), Is.True);
        }

        [UnityTest]
        public IEnumerator JobTwoStartsOnce()
        {
            JobSceneController scene = null;
            yield return StartJobTwo(value => scene = value);
            Assert.That(scene.Session.JobId, Is.EqualTo("residential_curb_appeal_02"));
            Assert.That(Object.FindObjectsByType<JobSceneController>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator MowingTaskCompletesBeforeTrimming()
        {
            JobSceneController scene = null;
            yield return StartJobTwo(value => scene = value);
            yield return CompleteMowing(scene);
            Assert.That(scene.Session.CompletedTaskCount, Is.EqualTo(1));
            Assert.That(scene.TaskCoordinator.CurrentTaskIndex, Is.EqualTo(1));
            Assert.That(scene.TaskCoordinator.CurrentTask.DisplayName, Is.EqualTo("Edge Trimming"));
        }

        [UnityTest]
        public IEnumerator TrimmerActivatesExactlyOnce()
        {
            JobSceneController scene = null;
            yield return StartJobTwo(value => scene = value);
            int activations = 0;
            scene.TaskCoordinator.TaskActivated += (_, task) =>
            {
                if (task is EdgeTrimmingTaskController)
                {
                    activations++;
                }
            };
            yield return CompleteMowing(scene);
            yield return WaitForTrimmer(scene);
            yield return null;
            Assert.That(activations, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator EdgeTaskReceivesInputAndProgress()
        {
            JobSceneController scene = null;
            yield return StartJobTwo(value => scene = value);
            yield return CompleteMowing(scene);
            EdgeTrimmingTaskController task = null;
            yield return WaitForTrimmer(scene, value => task = value);
            EdgeTrimDetector detector = RequireIncludingInactive<EdgeTrimDetector>();
            Assert.That(RequireIncludingInactive<TrimmerMovementController>().InputEnabled, Is.True);
            Assert.That(RequireIncludingInactive<VirtualJoystickInputSource>().IsPresentationVisible, Is.True);
            EdgeSegment segment = detector.State.GetSegment(0);
            Assert.That(detector.TrimAt(segment.Position), Is.GreaterThan(0));
            Assert.That(task.NormalizedProgress, Is.GreaterThan(0f));
        }

        [UnityTest]
        public IEnumerator JobTwoReachesOneResult()
        {
            JobSceneController scene = null;
            yield return StartJobTwo(value => scene = value);
            yield return CompleteJobTwo(scene);
            Assert.That(scene.ResultUi.IsVisible, Is.True);
            Assert.That(scene.ResultUi.DisplayedResult.CompletedTaskCount, Is.EqualTo(2));
            Assert.That(Object.FindObjectsByType<JobResultUIController>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator JobTwoRewardsApplyOnce()
        {
            JobSceneController scene = null;
            yield return StartJobTwo(value => scene = value);
            yield return CompleteJobTwo(scene);
            int cash = GameAppController.Instance.Profile.Cash;
            Assert.That(GameAppController.Instance.CompleteActiveJob(), Is.SameAs(scene.ResultUi.DisplayedResult));
            Assert.That(GameAppController.Instance.Profile.Cash, Is.EqualTo(cash));
        }

        [UnityTest]
        public IEnumerator SavePersistsJobTwoState()
        {
            JobSceneController scene = null;
            yield return StartJobTwo(value => scene = value);
            yield return CompleteJobTwo(scene);
            GameAppController app = GameAppController.Instance;
            Object.Destroy(app.gameObject);
            yield return null;
            CompanyHubController hub = null;
            yield return LoadHub(value => hub = value);
            Assert.That(GameAppController.Instance.Profile.HasCompleted("residential_curb_appeal_02"), Is.True);
            Assert.That(hub.SecondJobButton.interactable, Is.True);
        }

        [UnityTest]
        public IEnumerator ReplayResetsBothTasks()
        {
            JobSceneController scene = null;
            yield return StartJobTwo(value => scene = value);
            yield return CompleteJobTwo(scene);
            scene.ResultUi.ReplayButton.onClick.Invoke();
            yield return WaitForSceneReload("Job_Residential_02", scene);
            JobSceneController replay = Object.FindFirstObjectByType<JobSceneController>();
            Assert.That(replay.TaskCoordinator.CurrentTaskIndex, Is.Zero);
            Assert.That(replay.TaskCoordinator.OverallProgress, Is.Zero);
            Assert.That(replay.Session.CompletedTaskCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ReturningToHubUpdatesBothCards()
        {
            JobSceneController scene = null;
            yield return StartJobTwo(value => scene = value);
            yield return CompleteJobTwo(scene);
            scene.ResultUi.ReturnButton.onClick.Invoke();
            yield return WaitForScene("CompanyHub");
            CompanyHubController hub = Object.FindFirstObjectByType<CompanyHubController>();
            Assert.That(hub.StartJobButton.interactable, Is.True);
            Assert.That(hub.SecondJobButton.interactable, Is.True);
            Assert.That(FindHubText("AvailableJobCard2/BestStars").text, Does.Contain("\u2605"));
        }

        [UnityTest]
        public IEnumerator PrototypeMowingRegressionRemainsIndependent()
        {
            yield return SceneManager.LoadSceneAsync("Prototype_Mowing", LoadSceneMode.Single);
            yield return null;
            Assert.That(Object.FindFirstObjectByType<PrototypeGameFlow>().PresentsPrototypeCompletion, Is.True);
            Assert.That(Object.FindFirstObjectByType<JobTaskCoordinator>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator JobOneCommercialRegressionRemainsGreen()
        {
            CompanyHubController hub = null;
            yield return LoadHub(value => hub = value);
            hub.StartJobButton.onClick.Invoke();
            yield return WaitForScene("Job_Residential_01");
            JobSceneController scene = Object.FindFirstObjectByType<JobSceneController>();
            yield return CompleteMowing(scene);
            yield return WaitForResult(scene);
            Assert.That(scene.ResultUi.DisplayedResult.CompletedTaskCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator BuilderOutputHasNoDuplicateRuntimeSystems()
        {
            JobSceneController scene = null;
            yield return StartJobTwo(value => scene = value);
            Assert.That(Object.FindObjectsByType<JobTaskCoordinator>(FindObjectsInactive.Include, FindObjectsSortMode.None), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsByType<EdgeTrimmingTaskController>(FindObjectsInactive.Include, FindObjectsSortMode.None), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsByType<EdgeVisualController>(FindObjectsInactive.Include, FindObjectsSortMode.None), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None), Has.Length.EqualTo(1));
        }

        private static IEnumerator LoadHub(Action<CompanyHubController> complete)
        {
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            yield return WaitForScene("CompanyHub");
            yield return null;
            complete(Object.FindFirstObjectByType<CompanyHubController>());
        }

        private static IEnumerator UnlockJobTwo(Action<CompanyHubController> complete)
        {
            CompanyHubController hub = null;
            yield return LoadHub(value => hub = value);
            hub.StartJobButton.onClick.Invoke();
            yield return WaitForScene("Job_Residential_01");
            JobSceneController scene = Object.FindFirstObjectByType<JobSceneController>();
            yield return CompleteMowing(scene);
            yield return WaitForResult(scene);
            scene.ResultUi.ReturnButton.onClick.Invoke();
            yield return WaitForScene("CompanyHub");
            yield return null;
            complete(Object.FindFirstObjectByType<CompanyHubController>());
        }

        private static IEnumerator StartJobTwo(Action<JobSceneController> complete)
        {
            CompanyHubController hub = null;
            yield return UnlockJobTwo(value => hub = value);
            hub.SecondJobButton.onClick.Invoke();
            yield return WaitForScene("Job_Residential_02");
            yield return null;
            complete(Object.FindFirstObjectByType<JobSceneController>());
        }

        private static IEnumerator CompleteJobTwo(JobSceneController scene)
        {
            yield return CompleteMowing(scene);
            yield return WaitForTrimmer(scene);
            EdgeTrimDetector detector = RequireIncludingInactive<EdgeTrimDetector>();
            for (int index = 0; index < detector.State.SegmentCount && !detector.State.IsComplete; index++)
            {
                detector.TrimAt(detector.State.GetSegment(index).Position);
            }

            yield return WaitForResult(scene);
        }

        private static IEnumerator CompleteMowing(JobSceneController scene)
        {
            LawnGridController lawn = Object.FindFirstObjectByType<LawnGridController>();
            int target = Mathf.CeilToInt(lawn.Grid.TotalCells * lawn.Config.CompletionThreshold);
            int newlyCut = 0;
            for (int z = 0; z < lawn.Grid.LengthCells && newlyCut < target; z++)
            {
                for (int x = 0; x < lawn.Grid.WidthCells && newlyCut < target; x++)
                {
                    if (lawn.TryCutCell(x, z, out _))
                    {
                        newlyCut++;
                    }
                }
            }

            lawn.CommitCutBatch(newlyCut);
            float timeout = Time.realtimeSinceStartup + 4f;
            while (Object.FindFirstObjectByType<PrototypeGameFlow>().State != PrototypeState.Completed &&
                   Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            Assert.That(lawn.Grid.Progress, Is.EqualTo(1f));
        }

        private static IEnumerator WaitForTrimmer(
            JobSceneController scene,
            Action<EdgeTrimmingTaskController> complete = null)
        {
            float timeout = Time.realtimeSinceStartup + 3f;
            EdgeTrimmingTaskController task = RequireIncludingInactive<EdgeTrimmingTaskController>();
            while (!task.IsActive && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            Assert.That(task.IsActive, Is.True);
            Assert.That(scene.TaskCoordinator.CurrentTask, Is.SameAs(task));
            complete?.Invoke(task);
        }

        private static IEnumerator WaitForResult(JobSceneController scene)
        {
            float timeout = Time.realtimeSinceStartup + 4f;
            while (!scene.ResultUi.IsVisible && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            Assert.That(scene.ResultUi.IsVisible, Is.True);
        }

        private static IEnumerator WaitForScene(string name)
        {
            float timeout = Time.realtimeSinceStartup + 6f;
            while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name));
        }

        private static IEnumerator WaitForSceneReload(string name, JobSceneController previous)
        {
            float timeout = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < timeout)
            {
                JobSceneController current = Object.FindFirstObjectByType<JobSceneController>();
                if (SceneManager.GetActiveScene().name == name && current != null && current != previous)
                {
                    yield return null;
                    yield break;
                }

                yield return null;
            }

            Assert.Fail($"{name} did not reload.");
        }

        private static T RequireIncludingInactive<T>() where T : Component
        {
            T[] values = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(values, Has.Length.EqualTo(1));
            return values[0];
        }

        private static Text FindHubText(string path)
        {
            CompanyHubController hub = Object.FindFirstObjectByType<CompanyHubController>();
            return hub.transform.Find($"SafeArea/{path}")?.GetComponent<Text>() ??
                   hub.transform.Find(path)?.GetComponent<Text>();
        }
    }
}
