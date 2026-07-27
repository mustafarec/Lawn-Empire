using System.Collections.Generic;
using System.IO;
using LawnEmpire.Data.Jobs;
using LawnEmpire.Services;
using UnityEngine;

namespace LawnEmpire.Gameplay.Jobs
{
    public sealed class GameAppController : MonoBehaviour
    {
        [SerializeField] private JobCatalog jobCatalog;
        [SerializeField] private CompanyProgressionConfig companyProgression;
        [SerializeField] private string companyHubSceneName = "CompanyHub";
        [SerializeField] private string bootSceneName = "Boot";
        [SerializeField] private string saveFileName = "lawn-empire-profile.json";

        private ILocalSaveService _save;
        private IAnalyticsService _analytics;

        public static GameAppController Instance { get; private set; }
        public static string SavePathOverrideForTests { get; set; }

        public bool IsConfigured =>
            jobCatalog != null &&
            companyProgression != null &&
            !string.IsNullOrWhiteSpace(companyHubSceneName) &&
            !string.IsNullOrWhiteSpace(bootSceneName) &&
            !string.IsNullOrWhiteSpace(saveFileName);
        public JobCatalog JobCatalog => jobCatalog;
        public PlayerProfile Profile { get; private set; }
        public JobDefinition SelectedJob { get; private set; }
        public JobSession ActiveSession { get; private set; }
        public JobResult CurrentResult { get; private set; }
        public string CompanyHubSceneName => companyHubSceneName;
        public string BootSceneName => bootSceneName;
        public int CompanyLevel => CompanyLevelCalculator.CalculateLevel(
            Profile?.Reputation ?? 0,
            companyProgression == null ? null : companyProgression.ReputationThresholds);
        public float CompanyLevelProgress => CompanyLevelCalculator.CalculateProgressToNextLevel(
            Profile?.Reputation ?? 0,
            companyProgression == null ? null : companyProgression.ReputationThresholds);

        public void Configure(
            JobCatalog catalog,
            CompanyProgressionConfig progression,
            string hubScene,
            string configuredBootScene,
            string configuredSaveFileName)
        {
            jobCatalog = catalog;
            companyProgression = progression;
            companyHubSceneName = hubScene;
            bootSceneName = configuredBootScene;
            saveFileName = configuredSaveFileName;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (!IsConfigured)
            {
                Debug.LogError("GameAppController requires job catalog, progression, scene, and save configuration.", this);
                enabled = false;
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            _analytics = new DevelopmentAnalyticsService();
            string savePath = string.IsNullOrWhiteSpace(SavePathOverrideForTests)
                ? Path.Combine(Application.persistentDataPath, saveFileName)
                : SavePathOverrideForTests;
            _save = new JsonLocalSaveService(savePath);
            LocalSaveLoadResult load = _save.Load();
            Profile = load.Profile;
            UpdateCompanyLevel();
            Track(load.Status switch
            {
                LocalSaveLoadStatus.Created => AnalyticsEvents.SaveCreated,
                LocalSaveLoadStatus.Recovered => AnalyticsEvents.SaveRecovered,
                _ => AnalyticsEvents.SaveLoaded
            });
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public bool SelectJob(string jobId)
        {
            JobDefinition job = jobCatalog.FindById(jobId);
            if (!JobUnlockRules.IsUnlocked(job, Profile, CompanyLevel))
            {
                return false;
            }

            SelectedJob = job;
            CurrentResult = null;
            Track(AnalyticsEvents.JobSelected, "job_id", job.StableId);
            return true;
        }

        public bool IsJobUnlocked(JobDefinition job)
        {
            return JobUnlockRules.IsUnlocked(job, Profile, CompanyLevel);
        }

        public JobSession StartSelectedJob()
        {
            if (SelectedJob == null)
            {
                return null;
            }

            ActiveSession = new JobSession(SelectedJob.StableId);
            CurrentResult = null;
            Track(AnalyticsEvents.JobStarted, "job_id", SelectedJob.StableId);
            return ActiveSession;
        }

        public JobResult CompleteActiveJob()
        {
            if (SelectedJob == null || ActiveSession == null)
            {
                return null;
            }

            if (CurrentResult != null && CurrentResult.RunId == ActiveSession.RunId)
            {
                return CurrentResult;
            }

            int previousLevel = CompanyLevel;
            bool[] previousUnlocks = CaptureUnlocks();
            CurrentResult = JobProgressionProcessor.Process(Profile, SelectedJob, ActiveSession.CreateSnapshot());
            if (!CurrentResult.IsValid)
            {
                return CurrentResult;
            }

            Track(AnalyticsEvents.JobCompleted, "job_id", SelectedJob.StableId);
            if (SelectedJob.RequiredTasks.Length > 1)
            {
                Track(AnalyticsEvents.MultiTaskJobCompleted, "job_id", SelectedJob.StableId);
            }
            if (CurrentResult.RewardApplied)
            {
                UpdateCompanyLevel();
                _save.Save(Profile);
                Track(AnalyticsEvents.RewardApplied, "job_id", SelectedJob.StableId);
                if (CompanyLevel != previousLevel)
                {
                    Track(AnalyticsEvents.CompanyLevelChanged, "level", CompanyLevel.ToString());
                }

                TrackNewUnlocks(previousUnlocks);
            }

            return CurrentResult;
        }

        public void TrackDevelopmentEvent(string eventName, string value)
        {
            Track(eventName, "value", value);
        }

        public void MarkThresholdReached()
        {
            if (SelectedJob != null)
            {
                Track(AnalyticsEvents.MowingThresholdReached, "job_id", SelectedJob.StableId);
            }
        }

        public void MarkResultViewed()
        {
            if (SelectedJob != null)
            {
                Track(AnalyticsEvents.JobResultViewed, "job_id", SelectedJob.StableId);
            }
        }

        public void ReplaySelectedJob()
        {
            if (SelectedJob != null)
            {
                Track(AnalyticsEvents.JobReplayed, "job_id", SelectedJob.StableId);
            }
        }

        public void AbandonActiveJob()
        {
            if (ActiveSession == null ||
                ActiveSession.State == JobSessionState.Completed ||
                ActiveSession.State == JobSessionState.Abandoned)
            {
                return;
            }

            ActiveSession.Abandon(Time.realtimeSinceStartupAsDouble);
            Track(AnalyticsEvents.JobAbandoned, "job_id", ActiveSession.JobId);
        }

        public void MarkCompanyHubOpened()
        {
            Track(AnalyticsEvents.CompanyHubOpened);
        }

        public void DeleteSaveForDevelopment()
        {
            _save?.Delete();
        }

        private void UpdateCompanyLevel()
        {
            Profile?.SetCompanyLevel(CompanyLevelCalculator.CalculateLevel(
                Profile.Reputation,
                companyProgression.ReputationThresholds));
        }

        private void Track(string eventName, string key = null, string value = null)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                _analytics?.Track(eventName);
                return;
            }

            _analytics?.Track(
                eventName,
                new Dictionary<string, string>(1) { [key] = value ?? string.Empty });
        }

        private bool[] CaptureUnlocks()
        {
            JobDefinition[] jobs = jobCatalog.Jobs;
            bool[] states = new bool[jobs.Length];
            for (int index = 0; index < jobs.Length; index++)
            {
                states[index] = IsJobUnlocked(jobs[index]);
            }

            return states;
        }

        private void TrackNewUnlocks(bool[] previousUnlocks)
        {
            JobDefinition[] jobs = jobCatalog.Jobs;
            for (int index = 0; index < jobs.Length && index < previousUnlocks.Length; index++)
            {
                if (!previousUnlocks[index] && IsJobUnlocked(jobs[index]))
                {
                    Track(AnalyticsEvents.JobUnlocked, "job_id", jobs[index].StableId);
                }
            }
        }
    }
}
