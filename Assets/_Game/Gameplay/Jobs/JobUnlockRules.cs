using LawnEmpire.Data.Jobs;

namespace LawnEmpire.Gameplay.Jobs
{
    public static class JobUnlockRules
    {
        public static bool IsUnlocked(JobDefinition job, PlayerProfile profile, int companyLevel)
        {
            if (job == null || profile == null || !job.IsConfigured)
            {
                return false;
            }

            return companyLevel >= job.MinimumCompanyLevel &&
                   profile.Reputation >= job.MinimumReputation &&
                   (string.IsNullOrWhiteSpace(job.RequiredCompletedJobId) ||
                    profile.HasCompleted(job.RequiredCompletedJobId));
        }

        public static string GetRequirementText(JobDefinition job)
        {
            if (job == null)
            {
                return "Unavailable";
            }

            string completion = string.IsNullOrWhiteSpace(job.RequiredCompletedJobId)
                ? string.Empty
                : $"Complete {job.RequiredCompletedJobId}";
            string reputation = job.MinimumReputation <= 0
                ? string.Empty
                : $"{job.MinimumReputation} REP";
            string level = job.MinimumCompanyLevel > 1 ? $"Level {job.MinimumCompanyLevel}" : string.Empty;
            string requirement = completion;
            if (!string.IsNullOrWhiteSpace(reputation))
            {
                requirement = string.IsNullOrWhiteSpace(requirement) ? reputation : $"{requirement} + {reputation}";
            }

            if (!string.IsNullOrWhiteSpace(level))
            {
                requirement = string.IsNullOrWhiteSpace(requirement) ? level : $"{requirement} + {level}";
            }

            return string.IsNullOrWhiteSpace(requirement) ? "Available" : requirement;
        }
    }
}
