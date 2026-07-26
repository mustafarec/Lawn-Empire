using System;
using System.Collections;
using System.IO;
using LawnEmpire.Gameplay.Jobs;
using LawnEmpire.Gameplay.Lawn;
using LawnEmpire.Gameplay.Tools;
using LawnEmpire.Services;
using LawnEmpire.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LawnEmpire.Tests.PlayMode
{
    public sealed class VerticalSlicePlayModeTests
    {
        private string _savePath;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (GameAppController.Instance != null)
            {
                UnityEngine.Object.Destroy(GameAppController.Instance.gameObject);
                yield return null;
            }

            _savePath = Path.Combine(Path.GetTempPath(), $"LawnEmpire-Play-{Guid.NewGuid():N}.json");
            GameAppController.SavePathOverrideForTests = _savePath;
            new JsonLocalSaveService(_savePath).Delete();
            Time.timeScale = 1f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (GameAppController.Instance != null)
            {
                UnityEngine.Object.Destroy(GameAppController.Instance.gameObject);
                yield return null;
            }

            new JsonLocalSaveService(_savePath).Delete();
            GameAppController.SavePathOverrideForTests = null;
        }

        [UnityTest]
        public IEnumerator BootLoadsCompanyHubWithDefaultProfile()
        {
            CompanyHubController hub = null;
            yield return LoadBootAndWaitForHub(value => hub = value);

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("CompanyHub"));
            Assert.That(GameAppController.Instance, Is.Not.Null);
            Assert.That(hub, Is.Not.Null);
            Assert.That(hub.CashText.text, Is.EqualTo("$0"));
            Assert.That(hub.DisplayedJob.StableId, Is.EqualTo("residential_mowing_01"));
        }

        [UnityTest]
        public IEnumerator JobCardStartsConfiguredResidentialJob()
        {
            CompanyHubController hub = null;
            yield return LoadBootAndWaitForHub(value => hub = value);

            hub.StartJobButton.onClick.Invoke();
            yield return WaitForScene("Job_Residential_01");
            JobSceneController sceneController = UnityEngine.Object.FindFirstObjectByType<JobSceneController>();

            Assert.That(sceneController, Is.Not.Null);
            Assert.That(sceneController.IsConfigured, Is.True);
            Assert.That(sceneController.SceneJob, Is.SameAs(GameAppController.Instance.SelectedJob));
            Assert.That(sceneController.Session.JobId, Is.EqualTo("residential_mowing_01"));
        }

        [UnityTest]
        public IEnumerator CompletionRewardsReplayHubAndApplicationRestartRemainConsistent()
        {
            CompanyHubController hub = null;
            yield return LoadBootAndWaitForHub(value => hub = value);
            hub.StartJobButton.onClick.Invoke();
            yield return WaitForScene("Job_Residential_01");

            JobSceneController firstScene = UnityEngine.Object.FindFirstObjectByType<JobSceneController>();
            yield return CompleteCurrentJob(firstScene);
            JobResult firstResult = firstScene.ResultUi.DisplayedResult;
            GameAppController app = GameAppController.Instance;
            int firstCash = app.Profile.Cash;
            int firstReputation = app.Profile.Reputation;

            Assert.That(firstResult.FirstCompletion, Is.True);
            Assert.That(firstResult.FirstCompletionCash, Is.EqualTo(50));
            Assert.That(firstResult.StarsEarned, Is.EqualTo(3));
            Assert.That(firstResult.FinalLawnProgress, Is.EqualTo(1f));
            Assert.That(firstScene.ResultUi.IsVisible, Is.True);
            Assert.That(app.Profile.FindJobProgress("residential_mowing_01").FirstCompletionRewardClaimed, Is.True);
            Assert.That(app.CompleteActiveJob(), Is.SameAs(firstResult));
            Assert.That(app.Profile.Cash, Is.EqualTo(firstCash), "Repeated result processing duplicated rewards.");

            firstScene.ResultUi.ReplayButton.onClick.Invoke();
            yield return WaitForSceneReload("Job_Residential_01", firstScene);
            JobSceneController replayScene = UnityEngine.Object.FindFirstObjectByType<JobSceneController>();
            yield return CompleteCurrentJob(replayScene);
            JobResult replayResult = replayScene.ResultUi.DisplayedResult;

            Assert.That(replayResult.FirstCompletion, Is.False);
            Assert.That(replayResult.FirstCompletionCash, Is.Zero);
            Assert.That(app.Profile.Cash, Is.EqualTo(firstCash + replayResult.TotalCash));
            Assert.That(app.Profile.Reputation, Is.EqualTo(firstReputation + replayResult.ReputationEarned));

            replayScene.ResultUi.ReturnButton.onClick.Invoke();
            yield return WaitForScene("CompanyHub");
            hub = UnityEngine.Object.FindFirstObjectByType<CompanyHubController>();
            int persistedCash = app.Profile.Cash;
            int persistedReputation = app.Profile.Reputation;
            Assert.That(hub.CashText.text, Is.EqualTo($"${persistedCash:N0}"));
            Assert.That(hub.ReputationText.text, Is.EqualTo($"{persistedReputation} REP"));

            UnityEngine.Object.Destroy(app.gameObject);
            yield return null;
            CompanyHubController reloadedHub = null;
            yield return LoadBootAndWaitForHub(value => reloadedHub = value);

            Assert.That(GameAppController.Instance.Profile.Cash, Is.EqualTo(persistedCash));
            Assert.That(GameAppController.Instance.Profile.Reputation, Is.EqualTo(persistedReputation));
            Assert.That(GameAppController.Instance.Profile.FindJobProgress("residential_mowing_01").BestStars, Is.EqualTo(3));
            Assert.That(reloadedHub.CashText.text, Is.EqualTo($"${persistedCash:N0}"));
        }

        private static IEnumerator LoadBootAndWaitForHub(Action<CompanyHubController> completed)
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null);
            yield return load;
            yield return WaitForScene("CompanyHub");
            yield return null;
            CompanyHubController hub = UnityEngine.Object.FindFirstObjectByType<CompanyHubController>();
            Assert.That(hub, Is.Not.Null);
            completed(hub);
        }

        private static IEnumerator CompleteCurrentJob(JobSceneController sceneController)
        {
            Assert.That(sceneController, Is.Not.Null);
            float startTimeout = Time.realtimeSinceStartup + 2f;
            while ((sceneController.Session == null || sceneController.Session.State != JobSessionState.Active) &&
                   Time.realtimeSinceStartup < startTimeout)
            {
                yield return null;
            }

            Assert.That(sceneController.Session, Is.Not.Null);
            LawnGridController lawn = UnityEngine.Object.FindFirstObjectByType<LawnGridController>();
            PrototypeGameFlow flow = UnityEngine.Object.FindFirstObjectByType<PrototypeGameFlow>();
            Assert.That(lawn, Is.Not.Null);
            Assert.That(flow, Is.Not.Null);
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
            while (!sceneController.ResultUi.IsVisible && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            Assert.That(flow.State, Is.EqualTo(PrototypeState.Completed));
            Assert.That(lawn.Grid.Progress, Is.EqualTo(1f));
            Assert.That(sceneController.ResultUi.IsVisible, Is.True);
            Assert.That(sceneController.ResultUi.DisplayedResult.FinalLawnProgress, Is.EqualTo(1f));
        }

        private static IEnumerator WaitForScene(string sceneName)
        {
            float timeout = Time.realtimeSinceStartup + 5f;
            while (SceneManager.GetActiveScene().name != sceneName && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(sceneName));
            yield return null;
        }

        private static IEnumerator WaitForSceneReload(string sceneName, JobSceneController previousController)
        {
            float timeout = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < timeout)
            {
                JobSceneController current = UnityEngine.Object.FindFirstObjectByType<JobSceneController>();
                if (SceneManager.GetActiveScene().name == sceneName && current != null && current != previousController)
                {
                    yield return null;
                    yield break;
                }

                yield return null;
            }

            Assert.Fail($"Scene '{sceneName}' did not reload.");
        }
    }
}
