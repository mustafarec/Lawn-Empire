using System.Collections.Generic;
using LawnEmpire.Data.Jobs;
using LawnEmpire.Gameplay.Jobs;
using NUnit.Framework;
using UnityEngine;

namespace LawnEmpire.Tests.EditMode
{
    public sealed class Milestone3ADomainTests
    {
        private readonly List<Object> _createdAssets = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object asset in _createdAssets)
            {
                Object.DestroyImmediate(asset);
            }

            _createdAssets.Clear();
        }

        [Test]
        public void StarScoringCompletionOnlyEarnsOneStar()
        {
            StarEvaluation result = JobScoringCalculator.Calculate(true, 151f, 120f, 150f, 170f);

            Assert.That(result.Stars, Is.EqualTo(1));
            Assert.That(result.UnderParTime, Is.False);
        }

        [Test]
        public void StarScoringUnderParTimeEarnsTwoStars()
        {
            StarEvaluation result = JobScoringCalculator.Calculate(true, 140f, 180f, 150f, 170f);

            Assert.That(result.Stars, Is.EqualTo(2));
            Assert.That(result.UnderParTime, Is.True);
            Assert.That(result.UnderDistanceTarget, Is.False);
        }

        [Test]
        public void StarScoringUnderParTimeAndDistanceEarnsThreeStars()
        {
            StarEvaluation result = JobScoringCalculator.Calculate(true, 140f, 160f, 150f, 170f);

            Assert.That(result.Stars, Is.EqualTo(3));
        }

        [Test]
        public void StarThreeCannotBeEarnedWithoutStarTwo()
        {
            StarEvaluation incomplete = JobScoringCalculator.Calculate(false, 1f, 1f, 150f, 170f);
            StarEvaluation slowButShort = JobScoringCalculator.Calculate(true, 151f, 1f, 150f, 170f);

            Assert.That(incomplete.Stars, Is.Zero);
            Assert.That(slowButShort.Stars, Is.EqualTo(1));
        }

        [Test]
        public void RewardCalculationIsDeterministic()
        {
            RewardRules rules = new RewardRules(120, 15, 50, 20, 2);

            RewardBreakdown first = JobRewardCalculator.Calculate(rules, true, 3);
            RewardBreakdown second = JobRewardCalculator.Calculate(rules, true, 3);

            Assert.That(first.TotalCash, Is.EqualTo(200));
            Assert.That(first.Reputation, Is.EqualTo(20));
            Assert.That(second.TotalCash, Is.EqualTo(first.TotalCash));
            Assert.That(second.Reputation, Is.EqualTo(first.Reputation));
        }

        [Test]
        public void FirstCompletionAndRepeatRewardsUseConfiguredRules()
        {
            RewardRules rules = new RewardRules(120, 15, 50, 20, 2);

            RewardBreakdown first = JobRewardCalculator.Calculate(rules, true, 2);
            RewardBreakdown repeat = JobRewardCalculator.Calculate(rules, false, 2);

            Assert.That(first.FirstCompletionCash, Is.EqualTo(50));
            Assert.That(first.Reputation, Is.EqualTo(20));
            Assert.That(repeat.FirstCompletionCash, Is.Zero);
            Assert.That(repeat.TotalCash, Is.EqualTo(135));
            Assert.That(repeat.Reputation, Is.EqualTo(2));
        }

        [Test]
        public void DuplicateRunDoesNotApplyRewardsTwice()
        {
            JobDefinition job = CreateJob();
            PlayerProfile profile = new PlayerProfile();
            JobSessionSnapshot run = CompletedRun("run-1", job.StableId, 100f, 150f);

            JobResult first = JobProgressionProcessor.Process(profile, job, run);
            int cashAfterFirst = profile.Cash;
            JobResult duplicate = JobProgressionProcessor.Process(profile, job, run);

            Assert.That(first.RewardApplied, Is.True);
            Assert.That(duplicate.RewardApplied, Is.False);
            Assert.That(profile.Cash, Is.EqualTo(cashAfterFirst));
        }

        [Test]
        public void BetterReplayImprovesBestAndWorseReplayDoesNotOverwriteIt()
        {
            JobDefinition job = CreateJob();
            PlayerProfile profile = new PlayerProfile();
            JobProgressionProcessor.Process(profile, job, CompletedRun("run-1", job.StableId, 200f, 220f));
            JobResult better = JobProgressionProcessor.Process(profile, job, CompletedRun("run-2", job.StableId, 100f, 150f));
            JobResult worse = JobProgressionProcessor.Process(profile, job, CompletedRun("run-3", job.StableId, 210f, 230f));
            JobProgress progress = profile.FindJobProgress(job.StableId);

            Assert.That(better.NewBestStars, Is.True);
            Assert.That(worse.NewBestStars, Is.False);
            Assert.That(progress.BestStars, Is.EqualTo(3));
            Assert.That(progress.BestCompletionTimeSeconds, Is.EqualTo(100f));
            Assert.That(progress.BestMowerDistance, Is.EqualTo(150f));
        }

        [Test]
        public void CompanyLevelCalculationUsesConfiguredThresholds()
        {
            int[] thresholds = { 0, 60, 160 };

            Assert.That(CompanyLevelCalculator.CalculateLevel(0, thresholds), Is.EqualTo(1));
            Assert.That(CompanyLevelCalculator.CalculateLevel(59, thresholds), Is.EqualTo(1));
            Assert.That(CompanyLevelCalculator.CalculateLevel(60, thresholds), Is.EqualTo(2));
            Assert.That(CompanyLevelCalculator.CalculateLevel(160, thresholds), Is.EqualTo(3));
            Assert.That(CompanyLevelCalculator.CalculateProgressToNextLevel(30, thresholds), Is.EqualTo(0.5f));
        }

        [Test]
        public void InvalidJobIdReturnsNoCatalogResult()
        {
            JobDefinition job = CreateJob();
            JobCatalog catalog = CreateAsset<JobCatalog>();
            catalog.Configure(new[] { job });

            Assert.That(catalog.FindById("missing-job"), Is.Null);
            Assert.That(catalog.FindById(null), Is.Null);
        }

        [Test]
        public void NegativeRewardConfigurationIsClampedToZero()
        {
            RewardRules rules = new RewardRules(-1, -2, -3, -4, -5);
            RewardBreakdown reward = JobRewardCalculator.Calculate(rules, true, 3);

            Assert.That(reward.TotalCash, Is.Zero);
            Assert.That(reward.Reputation, Is.Zero);
        }

        [Test]
        public void PausedAndCleanupTimeDoNotInflateActiveJobTimer()
        {
            JobSession session = new JobSession("job", "run");
            session.Start(10d);
            session.Tick(20d, 5f);
            session.Pause(25d);
            session.Complete(100d, 0.97f, 1f);

            Assert.That(session.ElapsedActiveSeconds, Is.EqualTo(15f));
            Assert.That(session.MowerTravelDistance, Is.EqualTo(5f));
            Assert.That(session.CreateSnapshot().FinalLawnProgress, Is.EqualTo(1f));
        }

        private JobDefinition CreateJob()
        {
            CustomerDefinition customer = CreateAsset<CustomerDefinition>();
            customer.Configure("customer", "Customer");
            PropertyDefinition property = CreateAsset<PropertyDefinition>();
            property.Configure("property", "Property", "Description");
            JobRewardDefinition reward = CreateAsset<JobRewardDefinition>();
            reward.Configure(120, 15, 50, 20, 2);
            JobStarCriteria criteria = CreateAsset<JobStarCriteria>();
            criteria.Configure(150f, 170f);
            JobDefinition job = CreateAsset<JobDefinition>();
            job.Configure(
                "job",
                "Front Yard",
                customer,
                property,
                "Job_Residential_01",
                new[] { new JobTaskEntry("mow", JobTaskType.MowLawn, 1f) },
                reward,
                criteria,
                1,
                0,
                true);
            return job;
        }

        private T CreateAsset<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            _createdAssets.Add(asset);
            return asset;
        }

        private static JobSessionSnapshot CompletedRun(
            string runId,
            string jobId,
            float elapsed,
            float distance)
        {
            return new JobSessionSnapshot(
                runId,
                jobId,
                0d,
                elapsed,
                elapsed,
                distance,
                0.97f,
                1f,
                true);
        }
    }
}
