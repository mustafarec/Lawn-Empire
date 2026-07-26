using System;
using UnityEngine;

namespace LawnEmpire.Data.Jobs
{
    [CreateAssetMenu(menuName = "Lawn Empire/Jobs/Catalog", fileName = "JobCatalog")]
    public sealed class JobCatalog : ScriptableObject
    {
        [SerializeField] private JobDefinition[] jobs = Array.Empty<JobDefinition>();

        public JobDefinition[] Jobs => jobs;
        public JobDefinition DefaultJob => jobs != null && jobs.Length > 0 ? jobs[0] : null;

        public void Configure(JobDefinition[] configuredJobs)
        {
            jobs = configuredJobs ?? Array.Empty<JobDefinition>();
        }

        public JobDefinition FindById(string jobId)
        {
            if (string.IsNullOrWhiteSpace(jobId) || jobs == null)
            {
                return null;
            }

            foreach (JobDefinition job in jobs)
            {
                if (job != null && string.Equals(job.StableId, jobId, StringComparison.Ordinal))
                {
                    return job;
                }
            }

            return null;
        }
    }
}
