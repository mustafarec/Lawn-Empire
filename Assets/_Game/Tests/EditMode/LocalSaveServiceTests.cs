using System;
using System.IO;
using LawnEmpire.Services;
using NUnit.Framework;

namespace LawnEmpire.Tests.EditMode
{
    public sealed class LocalSaveServiceTests
    {
        private string _directory;
        private string _savePath;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), $"LawnEmpire-SaveTests-{Guid.NewGuid():N}");
            _savePath = Path.Combine(_directory, "profile.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [Test]
        public void MissingSaveCreatesDefaultProfile()
        {
            JsonLocalSaveService service = new JsonLocalSaveService(_savePath);

            LocalSaveLoadResult result = service.Load();

            Assert.That(result.Status, Is.EqualTo(LocalSaveLoadStatus.Created));
            Assert.That(result.Profile.Cash, Is.Zero);
            Assert.That(result.Profile.Reputation, Is.Zero);
            Assert.That(result.Profile.CompanyLevel, Is.EqualTo(1));
            Assert.That(File.Exists(_savePath), Is.True);
        }

        [Test]
        public void SaveSerializesAndDeserializesProfile()
        {
            JsonLocalSaveService service = new JsonLocalSaveService(_savePath);
            PlayerProfileTestData.CreateRewardedProfile(service);

            LocalSaveLoadResult loaded = service.Load();

            Assert.That(loaded.Status, Is.EqualTo(LocalSaveLoadStatus.Loaded));
            Assert.That(loaded.Profile.Cash, Is.EqualTo(200));
            Assert.That(loaded.Profile.Reputation, Is.EqualTo(20));
            Assert.That(loaded.Profile.FindJobProgress("job").BestStars, Is.EqualTo(3));
            Assert.That(loaded.Profile.FindJobProgress("job").FirstCompletionRewardClaimed, Is.True);
        }

        [Test]
        public void CorruptSaveRecoversWithoutThrowing()
        {
            JsonLocalSaveService service = new JsonLocalSaveService(_savePath);
            PlayerProfileTestData.CreateRewardedProfile(service);
            service.Save(service.Load().Profile);
            File.WriteAllText(_savePath, "{ definitely not valid json");

            LocalSaveLoadResult recovered = service.Load();

            Assert.That(recovered.Status, Is.EqualTo(LocalSaveLoadStatus.Recovered));
            Assert.That(recovered.Profile, Is.Not.Null);
            Assert.That(recovered.Profile.Cash, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void VersionOneSaveMigratesToCurrentVersion()
        {
            Directory.CreateDirectory(_directory);
            File.WriteAllText(
                _savePath,
                "{\"format\":\"lawn-empire-profile\",\"saveVersion\":1,\"totalCash\":75,\"totalReputation\":12,\"companyLevel\":1,\"completedJobIds\":[],\"jobProgress\":[]}");
            JsonLocalSaveService service = new JsonLocalSaveService(_savePath);

            LocalSaveLoadResult result = service.Load();
            string migratedJson = File.ReadAllText(_savePath);

            Assert.That(result.Status, Is.EqualTo(LocalSaveLoadStatus.Loaded));
            Assert.That(result.Profile.Cash, Is.EqualTo(75));
            Assert.That(migratedJson, Does.Contain($"\"saveVersion\": {JsonLocalSaveService.CurrentSaveVersion}"));
        }
    }
}
