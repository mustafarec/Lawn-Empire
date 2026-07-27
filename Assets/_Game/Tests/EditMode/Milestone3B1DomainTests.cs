using System;
using System.Collections.Generic;
using System.IO;
using LawnEmpire.Data.Jobs;
using LawnEmpire.Gameplay.Jobs;
using LawnEmpire.Gameplay.Trimming;
using LawnEmpire.Services;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LawnEmpire.Tests.EditMode
{
    public sealed class Milestone3B1DomainTests
    {
        private readonly List<Object> _assets = new List<Object>();
        private readonly List<string> _temporaryFiles = new List<string>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object asset in _assets)
            {
                Object.DestroyImmediate(asset);
            }

            foreach (string path in _temporaryFiles)
            {
                new JsonLocalSaveService(path).Delete();
            }
        }

        [Test]
        public void NewEdgeStateBeginsUntrimmed()
        {
            EdgeState state = CreateEdges(3);
            Assert.That(state.Progress, Is.Zero);
            Assert.That(state.TrimmedCount, Is.Zero);
        }

        [Test]
        public void TrimmingOneSegmentUpdatesOnce()
        {
            EdgeState state = CreateEdges(3);
            Assert.That(state.TryTrim(1), Is.True);
            Assert.That(state.TrimmedCount, Is.EqualTo(1));
        }

        [Test]
        public void RepeatedTrimmingDoesNotDoubleCount()
        {
            EdgeState state = CreateEdges(3);
            state.TryTrim(1);
            Assert.That(state.TryTrim(1), Is.False);
            Assert.That(state.TrimmedCount, Is.EqualTo(1));
        }

        [Test]
        public void EndpointAndOutOfRangeAccessIsSafe()
        {
            EdgeState state = CreateEdges(2);
            Assert.That(state.TryTrim(0), Is.True);
            Assert.That(state.TryTrim(1), Is.True);
            Assert.That(state.TryTrim(-1), Is.False);
            Assert.That(state.TryTrim(2), Is.False);
        }

        [Test]
        public void RegionTrimmingOnlyChangesNearbySegments()
        {
            EdgeState state = CreateEdges(5);
            int[] changed = new int[5];
            int count = state.TrimRegion(new Vector3(1f, 0f, 0f), 0.55f, changed);
            Assert.That(count, Is.EqualTo(1));
            Assert.That(changed[0], Is.EqualTo(1));
        }

        [Test]
        public void EdgeResetRestoresUntrimmedState()
        {
            EdgeState state = CreateEdges(2);
            state.TryTrim(0);
            state.Reset();
            Assert.That(state.Progress, Is.Zero);
            Assert.That(state.IsTrimmed(0), Is.False);
        }

        [Test]
        public void EdgeCompletionUsesConfiguredThreshold()
        {
            EdgeState state = CreateEdges(4, 0.75f);
            state.TryTrim(0);
            state.TryTrim(1);
            Assert.That(state.IsComplete, Is.False);
            state.TryTrim(2);
            Assert.That(state.IsComplete, Is.True);
        }

        [Test]
        public void OrderedTaskProgressionAdvancesInSequence()
        {
            JobTaskSequence sequence = new JobTaskSequence(2);
            Assert.That(sequence.Start(), Is.True);
            Assert.That(sequence.CurrentIndex, Is.Zero);
            sequence.TryCompleteCurrent();
            Assert.That(sequence.CurrentIndex, Is.EqualTo(1));
        }

        [Test]
        public void TaskCompletionFiresOnce()
        {
            JobTaskSequence sequence = new JobTaskSequence(1);
            sequence.Start();
            Assert.That(sequence.TryCompleteCurrent(), Is.True);
            Assert.That(sequence.TryCompleteCurrent(), Is.False);
        }

        [Test]
        public void JobCannotFinishBeforeAllTasksComplete()
        {
            JobSession session = new JobSession("job", "run");
            session.ConfigureRequiredTasks(2);
            session.Start(0d);
            session.MarkTaskCompleted();
            session.Complete(1d, 1f, 1f);
            Assert.That(session.State, Is.EqualTo(JobSessionState.Active));
        }

        [Test]
        public void MultiTaskScoringUsesTotalToolEfficiency()
        {
            JobDefinition job = CreateJob("job2", 2, string.Empty);
            JobResult result = JobProgressionProcessor.Process(
                new PlayerProfile(),
                job,
                CompletedRun("run", "job2", 100f, 80f, 50f, 2));
            Assert.That(result.StarsEarned, Is.EqualTo(3));
            Assert.That(result.EfficiencyDistance, Is.EqualTo(130f));
        }

        [Test]
        public void JobTwoUnlockRulesRequireJobOneAndReputation()
        {
            JobDefinition job1 = CreateJob("job1", 1, string.Empty);
            JobDefinition job2 = CreateJob("job2", 2, "job1", 20);
            PlayerProfile profile = new PlayerProfile();
            JobProgressionProcessor.Process(profile, job1, CompletedRun("one", "job1", 100f, 100f, 0f, 1));
            Assert.That(JobUnlockRules.IsUnlocked(job2, profile, 1), Is.True);
        }

        [Test]
        public void LockedJobCannotStart()
        {
            JobDefinition job2 = CreateJob("job2", 2, "job1", 20);
            Assert.That(JobUnlockRules.IsUnlocked(job2, new PlayerProfile(), 1), Is.False);
        }

        [Test]
        public void SaveMigrationPreservesJobOne()
        {
            string path = TemporaryPath();
            File.WriteAllText(
                path,
                "{\"format\":\"lawn-empire-profile\",\"saveVersion\":2,\"totalCash\":200,\"totalReputation\":20,\"companyLevel\":1,\"jobProgress\":[{\"jobId\":\"job1\",\"completed\":true,\"bestStars\":3,\"bestCompletionTimeSeconds\":100,\"bestMowerDistance\":120,\"firstCompletionRewardClaimed\":true,\"lastRewardedRunId\":\"run\"}]}");
            PlayerProfile profile = new JsonLocalSaveService(path).Load().Profile;
            Assert.That(profile.Cash, Is.EqualTo(200));
            Assert.That(profile.HasCompleted("job1"), Is.True);
            Assert.That(profile.FindJobProgress("job1").BestMowerDistance, Is.EqualTo(120f));
        }

        [Test]
        public void JobTwoBestResultPersists()
        {
            string path = TemporaryPath();
            JobDefinition job = CreateJob("job2", 2, string.Empty);
            PlayerProfile profile = new PlayerProfile();
            JobProgressionProcessor.Process(profile, job, CompletedRun("run", "job2", 100f, 80f, 40f, 2));
            JsonLocalSaveService service = new JsonLocalSaveService(path);
            service.Save(profile);
            JobProgress loaded = service.Load().Profile.FindJobProgress("job2");
            Assert.That(loaded.BestTrimmerDistance, Is.EqualTo(40f));
            Assert.That(loaded.BestEfficiencyDistance, Is.EqualTo(120f));
        }

        [Test]
        public void WorseReplayDoesNotReplaceBetterMultiTaskResult()
        {
            JobDefinition job = CreateJob("job2", 2, string.Empty);
            PlayerProfile profile = new PlayerProfile();
            JobProgressionProcessor.Process(profile, job, CompletedRun("best", "job2", 100f, 70f, 40f, 2));
            JobProgressionProcessor.Process(profile, job, CompletedRun("worse", "job2", 200f, 100f, 80f, 2));
            JobProgress progress = profile.FindJobProgress("job2");
            Assert.That(progress.BestCompletionTimeSeconds, Is.EqualTo(100f));
            Assert.That(progress.BestEfficiencyDistance, Is.EqualTo(110f));
        }

        [Test]
        public void RewardDuplicateProtectionCoversMultiTaskJobs()
        {
            JobDefinition job = CreateJob("job2", 2, string.Empty);
            PlayerProfile profile = new PlayerProfile();
            JobSessionSnapshot run = CompletedRun("same", "job2", 100f, 70f, 40f, 2);
            Assert.That(JobProgressionProcessor.Process(profile, job, run).RewardApplied, Is.True);
            Assert.That(JobProgressionProcessor.Process(profile, job, run).RewardApplied, Is.False);
        }

        [Test]
        public void InvalidTaskConfigurationIsRejected()
        {
            JobDefinition job = CreateJob("invalid", 2, string.Empty);
            JobTaskEntry duplicate = new JobTaskEntry("same", JobTaskType.MowLawn, 1f);
            job.Configure(
                job.StableId,
                job.DisplayTitle,
                job.Customer,
                job.Property,
                job.SceneName,
                new[] { duplicate, duplicate },
                job.Reward,
                job.StarCriteria,
                1,
                0,
                string.Empty,
                true);
            Assert.That(job.IsConfigured, Is.False);
        }

        private EdgeState CreateEdges(int count, float threshold = 0.95f)
        {
            EdgeSegment[] segments = new EdgeSegment[count];
            for (int index = 0; index < count; index++)
            {
                segments[index] = new EdgeSegment(new Vector3(index, 0f, 0f), Vector3.right, 0);
            }

            return new EdgeState(segments, threshold, 0.5f);
        }

        private JobDefinition CreateJob(
            string id,
            int taskCount,
            string requiredJob,
            int reputation = 0)
        {
            CustomerDefinition customer = Create<CustomerDefinition>();
            customer.Configure($"{id}_customer", "Customer");
            PropertyDefinition property = Create<PropertyDefinition>();
            property.Configure($"{id}_property", "Property", "Description");
            JobRewardDefinition reward = Create<JobRewardDefinition>();
            reward.Configure(100, 10, 20, 20, 2);
            JobStarCriteria criteria = Create<JobStarCriteria>();
            criteria.Configure(150f, 170f);
            JobTaskEntry[] tasks = taskCount == 1
                ? new[] { new JobTaskEntry("mow", JobTaskType.MowLawn, 1f) }
                : new[]
                {
                    new JobTaskEntry("mow", JobTaskType.MowLawn, 1f),
                    new JobTaskEntry("trim", JobTaskType.TrimEdges, 0.95f)
                };
            JobDefinition job = Create<JobDefinition>();
            job.Configure(id, id, customer, property, "Scene", tasks, reward, criteria, 1, reputation, requiredJob, true);
            return job;
        }

        private T Create<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            _assets.Add(asset);
            return asset;
        }

        private string TemporaryPath()
        {
            string path = Path.Combine(Path.GetTempPath(), $"lawn-empire-{Guid.NewGuid():N}.json");
            _temporaryFiles.Add(path);
            return path;
        }

        private static JobSessionSnapshot CompletedRun(
            string runId,
            string jobId,
            float elapsed,
            float mowerDistance,
            float trimmerDistance,
            int taskCount)
        {
            return new JobSessionSnapshot(
                runId,
                jobId,
                0d,
                elapsed,
                elapsed,
                mowerDistance,
                trimmerDistance,
                0.97f,
                1f,
                taskCount,
                taskCount,
                true);
        }
    }
}
