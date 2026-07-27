using LawnEmpire.Data.Jobs;
using LawnEmpire.Gameplay.Lawn;
using LawnEmpire.Gameplay.Player;
using LawnEmpire.Gameplay.Tools;
using LawnEmpire.Gameplay.Trimming;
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
        [SerializeField] private JobTaskCoordinator taskCoordinator;
        [SerializeField] private MowingJobTaskController mowingTask;
        [SerializeField] private EdgeTrimmingTaskController trimmingTask;
        [SerializeField] private IsometricFollowCamera followCamera;
        [SerializeField] private JobHudController jobHud;
        [SerializeField] private JobResultUIController resultUi;
        [SerializeField] private bool legacyConfiguration;

        private GameAppController _app;
        private JobSession _session;
        private Vector3 _lastToolPosition;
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
            resultUi.IsConfigured &&
            (legacyConfiguration ||
             (taskCoordinator != null &&
              taskCoordinator.IsConfigured &&
              mowingTask != null &&
              followCamera != null));
        public JobDefinition SceneJob => sceneJob;
        public JobSession Session => _session;
        public JobTaskCoordinator TaskCoordinator => taskCoordinator;
        public JobResultUIController ResultUi => resultUi;

        public void Configure(
            JobDefinition job,
            PrototypeGameFlow flow,
            LawnGridController lawnController,
            MowerMovementController mowerController,
            JobTaskCoordinator coordinator,
            MowingJobTaskController mowTask,
            EdgeTrimmingTaskController trimTask,
            IsometricFollowCamera camera,
            JobHudController hud,
            JobResultUIController result)
        {
            sceneJob = job;
            mowingFlow = flow;
            lawn = lawnController;
            mower = mowerController;
            taskCoordinator = coordinator;
            mowingTask = mowTask;
            trimmingTask = trimTask;
            followCamera = camera;
            jobHud = hud;
            resultUi = result;
            legacyConfiguration = false;
        }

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
            legacyConfiguration = true;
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

            if (_app.SelectedJob == null || _app.SelectedJob.StableId != sceneJob.StableId)
            {
                Debug.LogWarning("Job scene did not receive a valid selected job; returning to Company Hub.", this);
                SceneManager.LoadScene(_app.CompanyHubSceneName);
                return;
            }

            mowingFlow.SetPrototypeCompletionPresentation(false);
            mowingFlow.CompletionThresholdReached += HandleMowingThreshold;
            taskCoordinator.TaskActivated += HandleTaskActivated;
            taskCoordinator.TaskCompleted += HandleTaskCompleted;
            taskCoordinator.AllTasksCompleted += HandleAllTasksCompleted;
            resultUi.ReplayRequested += HandleReplayRequested;
            resultUi.ReturnRequested += HandleReturnRequested;

            _session = _app.StartSelectedJob();
            _session.ConfigureRequiredTasks(sceneJob.RequiredTasks.Length);
            _session.Start(Time.realtimeSinceStartupAsDouble);
            jobHud.Initialize(sceneJob);
            if (!taskCoordinator.Begin(new ToolRuntimeContext(_session, _app.TrackDevelopmentEvent)))
            {
                Debug.LogError("Job task coordinator could not start.", this);
            }
        }

        private void Update()
        {
            if (_session == null || _session.State != JobSessionState.Active)
            {
                return;
            }

            IJobTaskController task = taskCoordinator.CurrentTask;
            Transform target = task?.FollowTarget;
            float mowerDelta = 0f;
            float trimmerDelta = 0f;
            if (target != null)
            {
                Vector3 delta = target.position - _lastToolPosition;
                delta.y = 0f;
                if (sceneJob.RequiredTasks[taskCoordinator.CurrentTaskIndex].TaskType == JobTaskType.MowLawn)
                {
                    mowerDelta = delta.magnitude;
                }
                else
                {
                    trimmerDelta = delta.magnitude;
                }

                _lastToolPosition = target.position;
            }

            _session.Tick(Time.realtimeSinceStartupAsDouble, mowerDelta, trimmerDelta);
            jobHud.UpdateMetrics(
                _session.ElapsedActiveSeconds,
                _session.MowerTravelDistance + _session.TrimmerTravelDistance);
            jobHud.UpdateProgress(task?.NormalizedProgress ?? 0f, taskCoordinator.OverallProgress);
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
            else if (!_resultPresented && taskCoordinator.CurrentTask?.IsActive == true)
            {
                _session.Resume(Time.realtimeSinceStartupAsDouble);
                _lastToolPosition = taskCoordinator.CurrentTask.FollowTarget.position;
            }
        }

        private void HandleMowingThreshold(float progress)
        {
            _app?.MarkThresholdReached();
        }

        private void HandleTaskActivated(int index, IJobTaskController task)
        {
            if (_session.State == JobSessionState.Paused)
            {
                _session.Resume(Time.realtimeSinceStartupAsDouble);
            }

            if (task.FollowTarget != null)
            {
                _lastToolPosition = task.FollowTarget.position;
                followCamera.SetFollowTarget(task.FollowTarget);
            }

            jobHud.SetTask(
                task.DisplayName,
                index,
                taskCoordinator.TaskCount,
                task.Tool == null ? "Tool" : task.Tool.HudLabel,
                task.NormalizedProgress,
                taskCoordinator.OverallProgress);
        }

        private void HandleTaskCompleted(int index, IJobTaskController task)
        {
            _session.MarkTaskCompleted();
            _session.Pause(Time.realtimeSinceStartupAsDouble);
            jobHud.ShowTransition(task.DisplayName);
        }

        private void HandleAllTasksCompleted()
        {
            if (_resultPresented || _session == null)
            {
                return;
            }

            _session.Complete(
                Time.realtimeSinceStartupAsDouble,
                mowingTask.ManualProgress,
                lawn.Grid.Progress);
            JobResult result = _app.CompleteActiveJob();
            if (result == null || !result.IsValid)
            {
                Debug.LogError("Completed job could not produce a valid result.", this);
                return;
            }

            _resultPresented = true;
            jobHud.SetVisible(false);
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

        private void OnDestroy()
        {
            if (mowingFlow != null)
            {
                mowingFlow.CompletionThresholdReached -= HandleMowingThreshold;
            }

            if (taskCoordinator != null)
            {
                taskCoordinator.TaskActivated -= HandleTaskActivated;
                taskCoordinator.TaskCompleted -= HandleTaskCompleted;
                taskCoordinator.AllTasksCompleted -= HandleAllTasksCompleted;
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
    }
}
