using LawnEmpire.Data.Jobs;
using LawnEmpire.Gameplay.Lawn;
using LawnEmpire.Gameplay.Player;
using LawnEmpire.Gameplay.Tools;
using LawnEmpire.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LawnEmpire.Gameplay.Jobs
{
    public sealed class JobSceneController : MonoBehaviour
    {
        [SerializeField] private JobDefinition sceneJob;
        [SerializeField] private PrototypeGameFlow mowingFlow;
        [SerializeField] private LawnGridController lawn;
        [SerializeField] private MowerMovementController mower;
        [SerializeField] private JobHudController jobHud;
        [SerializeField] private JobResultUIController resultUi;

        private GameAppController _app;
        private JobSession _session;
        private Vector3 _lastMowerPosition;
        private float _manualProgress;
        private bool _resultPresented;
        private bool _transitionRequested;

        public bool IsConfigured =>
            sceneJob != null &&
            mowingFlow != null &&
            lawn != null &&
            mower != null &&
            jobHud != null &&
            jobHud.IsConfigured &&
            resultUi != null &&
            resultUi.IsConfigured;
        public JobDefinition SceneJob => sceneJob;
        public JobSession Session => _session;
        public JobResultUIController ResultUi => resultUi;

        public void Configure(
            JobDefinition job,
            PrototypeGameFlow flow,
            LawnGridController lawnController,
            MowerMovementController mowerController,
            JobHudController hud,
            JobResultUIController result)
        {
            sceneJob = job;
            mowingFlow = flow;
            lawn = lawnController;
            mower = mowerController;
            jobHud = hud;
            resultUi = result;
        }

        private void Start()
        {
            if (!IsConfigured)
            {
                Debug.LogError("JobSceneController has missing job-scene references.", this);
                enabled = false;
                return;
            }

            _app = GameAppController.Instance;
            if (_app == null)
            {
                Debug.LogWarning("Job scene was opened without Boot; returning to Boot.", this);
                SceneManager.LoadScene("Boot");
                return;
            }

            if (_app.SelectedJob == null ||
                _app.SelectedJob.StableId != sceneJob.StableId)
            {
                Debug.LogWarning("Job scene did not receive a valid selected job; returning to Company Hub.", this);
                SceneManager.LoadScene(_app.CompanyHubSceneName);
                return;
            }

            mowingFlow.SetPrototypeCompletionPresentation(false);
            mowingFlow.CompletionThresholdReached += HandleThresholdReached;
            mowingFlow.CompletionPresented += HandleCompletionPresented;
            resultUi.ReplayRequested += HandleReplayRequested;
            resultUi.ReturnRequested += HandleReturnRequested;
            _session = _app.StartSelectedJob();
            _session.Start(Time.realtimeSinceStartupAsDouble);
            _lastMowerPosition = mower.transform.position;
            jobHud.Initialize(sceneJob);
        }

        private void Update()
        {
            if (_session == null || _session.State != JobSessionState.Active)
            {
                return;
            }

            Vector3 position = mower.transform.position;
            Vector3 delta = position - _lastMowerPosition;
            delta.y = 0f;
            _session.Tick(Time.realtimeSinceStartupAsDouble, delta.magnitude);
            _lastMowerPosition = position;
            jobHud.UpdateMetrics(_session.ElapsedActiveSeconds, _session.MowerTravelDistance);
        }

        private void OnApplicationPause(bool paused)
        {
            if (_session == null)
            {
                return;
            }

            if (paused)
            {
                _session.Pause(Time.realtimeSinceStartupAsDouble);
            }
            else if (!_resultPresented)
            {
                _session.Resume(Time.realtimeSinceStartupAsDouble);
                _lastMowerPosition = mower.transform.position;
            }
        }

        private void OnDestroy()
        {
            if (mowingFlow != null)
            {
                mowingFlow.CompletionThresholdReached -= HandleThresholdReached;
                mowingFlow.CompletionPresented -= HandleCompletionPresented;
            }

            if (resultUi != null)
            {
                resultUi.ReplayRequested -= HandleReplayRequested;
                resultUi.ReturnRequested -= HandleReturnRequested;
            }

            if (!_resultPresented && _app != null)
            {
                _app.AbandonActiveJob();
            }
        }

        private void HandleThresholdReached(float manualProgress)
        {
            if (_session == null || _session.State != JobSessionState.Active)
            {
                return;
            }

            _manualProgress = manualProgress;
            _session.Pause(Time.realtimeSinceStartupAsDouble);
            jobHud.SetVisible(false);
            _app.MarkThresholdReached();
        }

        private void HandleCompletionPresented()
        {
            if (_resultPresented || _session == null)
            {
                return;
            }

            _session.Complete(
                Time.realtimeSinceStartupAsDouble,
                _manualProgress,
                lawn.Grid.Progress);
            JobResult result = _app.CompleteActiveJob();
            if (result == null || !result.IsValid)
            {
                Debug.LogError("Completed job could not produce a valid result.", this);
                return;
            }

            _resultPresented = true;
            resultUi.Show(result);
            _app.MarkResultViewed();
        }

        private void HandleReplayRequested()
        {
            if (_transitionRequested || !_resultPresented)
            {
                return;
            }

            _transitionRequested = true;
            _app.ReplaySelectedJob();
            SceneManager.LoadSceneAsync(sceneJob.SceneName, LoadSceneMode.Single);
        }

        private void HandleReturnRequested()
        {
            if (_transitionRequested || !_resultPresented)
            {
                return;
            }

            _transitionRequested = true;
            SceneManager.LoadSceneAsync(_app.CompanyHubSceneName, LoadSceneMode.Single);
        }
    }
}
