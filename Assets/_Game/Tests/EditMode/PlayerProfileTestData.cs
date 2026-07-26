using System.Collections.Generic;
using LawnEmpire.Data.Jobs;
using LawnEmpire.Gameplay.Jobs;
using LawnEmpire.Services;
using UnityEngine;

namespace LawnEmpire.Tests.EditMode
{
    internal static class PlayerProfileTestData
    {
        public static void CreateRewardedProfile(JsonLocalSaveService service)
        {
            List<Object> assets = new List<Object>();
            try
            {
                CustomerDefinition customer = Create<CustomerDefinition>(assets);
                customer.Configure("customer", "Customer");
                PropertyDefinition property = Create<PropertyDefinition>(assets);
                property.Configure("property", "Property", "Description");
                JobRewardDefinition reward = Create<JobRewardDefinition>(assets);
                reward.Configure(120, 15, 50, 20, 2);
                JobStarCriteria criteria = Create<JobStarCriteria>(assets);
                criteria.Configure(150f, 170f);
                JobDefinition job = Create<JobDefinition>(assets);
                job.Configure(
                    "job",
                    "Job",
                    customer,
                    property,
                    "Job_Residential_01",
                    new[] { new JobTaskEntry("mow", JobTaskType.MowLawn, 1f) },
                    reward,
                    criteria,
                    1,
                    0,
                    true);
                PlayerProfile profile = new PlayerProfile();
                JobProgressionProcessor.Process(
                    profile,
                    job,
                    new JobSessionSnapshot("run", "job", 0d, 100d, 100f, 150f, 0.97f, 1f, true));
                service.Save(profile);
            }
            finally
            {
                foreach (Object asset in assets)
                {
                    Object.DestroyImmediate(asset);
                }
            }
        }

        private static T Create<T>(ICollection<Object> assets) where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            assets.Add(asset);
            return asset;
        }
    }
}
