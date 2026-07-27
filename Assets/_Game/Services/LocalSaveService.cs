using System;
using System.Collections.Generic;
using System.IO;
using LawnEmpire.Gameplay.Jobs;
using UnityEngine;

namespace LawnEmpire.Services
{
    public enum LocalSaveLoadStatus
    {
        Created,
        Loaded,
        Recovered
    }

    public readonly struct LocalSaveLoadResult
    {
        public LocalSaveLoadResult(PlayerProfile profile, LocalSaveLoadStatus status)
        {
            Profile = profile;
            Status = status;
        }

        public PlayerProfile Profile { get; }
        public LocalSaveLoadStatus Status { get; }
    }

    public interface ILocalSaveService
    {
        string SavePath { get; }
        LocalSaveLoadResult Load();
        void Save(PlayerProfile profile);
        void Delete();
    }

    public sealed class JsonLocalSaveService : ILocalSaveService
    {
        public const int CurrentSaveVersion = 3;
        public const string FileFormat = "lawn-empire-profile";

        private readonly string _backupPath;
        private readonly string _temporaryPath;

        public JsonLocalSaveService(string savePath)
        {
            if (string.IsNullOrWhiteSpace(savePath))
            {
                throw new ArgumentException("A local save path is required.", nameof(savePath));
            }

            SavePath = Path.GetFullPath(savePath);
            _backupPath = SavePath + ".bak";
            _temporaryPath = SavePath + ".tmp";
        }

        public string SavePath { get; }

        public LocalSaveLoadResult Load()
        {
            if (!File.Exists(SavePath))
            {
                PlayerProfile created = new PlayerProfile();
                Save(created);
                return new LocalSaveLoadResult(created, LocalSaveLoadStatus.Created);
            }

            if (TryRead(SavePath, out PlayerProfile loaded, out bool migrated))
            {
                if (migrated)
                {
                    Save(loaded);
                }

                return new LocalSaveLoadResult(loaded, LocalSaveLoadStatus.Loaded);
            }

            if (File.Exists(_backupPath) && TryRead(_backupPath, out PlayerProfile recovered, out migrated))
            {
                File.Copy(_backupPath, SavePath, true);
                if (migrated)
                {
                    Save(recovered);
                }

                return new LocalSaveLoadResult(recovered, LocalSaveLoadStatus.Recovered);
            }

            PlayerProfile reset = new PlayerProfile();
            Save(reset);
            return new LocalSaveLoadResult(reset, LocalSaveLoadStatus.Recovered);
        }

        public void Save(PlayerProfile profile)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            string directory = Path.GetDirectoryName(SavePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            SaveProfileDto dto = SaveProfileMapper.ToDto(profile);
            File.WriteAllText(_temporaryPath, JsonUtility.ToJson(dto, true));
            try
            {
                if (!File.Exists(SavePath))
                {
                    File.Move(_temporaryPath, SavePath);
                    return;
                }

                try
                {
                    File.Replace(_temporaryPath, SavePath, _backupPath, true);
                }
                catch (PlatformNotSupportedException)
                {
                    ReplaceWithFallback();
                }
                catch (IOException)
                {
                    ReplaceWithFallback();
                }
            }
            finally
            {
                if (File.Exists(_temporaryPath))
                {
                    File.Delete(_temporaryPath);
                }
            }
        }

        public void Delete()
        {
            DeleteIfExists(SavePath);
            DeleteIfExists(_backupPath);
            DeleteIfExists(_temporaryPath);
        }

        private bool TryRead(string path, out PlayerProfile profile, out bool migrated)
        {
            profile = null;
            migrated = false;
            try
            {
                SaveProfileDto dto = JsonUtility.FromJson<SaveProfileDto>(File.ReadAllText(path));
                if (dto == null ||
                    dto.format != FileFormat ||
                    dto.saveVersion < 1 ||
                    dto.saveVersion > CurrentSaveVersion)
                {
                    return false;
                }

                migrated = SaveProfileMapper.Migrate(dto);
                profile = SaveProfileMapper.ToProfile(dto);
                return true;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is ArgumentException)
            {
                return false;
            }
        }

        private void ReplaceWithFallback()
        {
            File.Copy(SavePath, _backupPath, true);
            File.Delete(SavePath);
            File.Move(_temporaryPath, SavePath);
        }

        private static void DeleteIfExists(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Serializable]
    internal sealed class SaveProfileDto
    {
        public string format = JsonLocalSaveService.FileFormat;
        public int saveVersion = JsonLocalSaveService.CurrentSaveVersion;
        public int totalCash;
        public int totalReputation;
        public int companyLevel = 1;
        public bool hapticsEnabled;
        public List<string> completedJobIds = new List<string>();
        public List<SaveJobProgressDto> jobProgress = new List<SaveJobProgressDto>();
    }

    [Serializable]
    internal sealed class SaveJobProgressDto
    {
        public string jobId;
        public bool completed;
        public int bestStars;
        public float bestCompletionTimeSeconds = -1f;
        public float bestMowerDistance = -1f;
        public float bestTrimmerDistance = -1f;
        public float bestEfficiencyDistance = -1f;
        public bool firstCompletionRewardClaimed;
        public string lastRewardedRunId;
    }

    internal static class SaveProfileMapper
    {
        public static SaveProfileDto ToDto(PlayerProfile profile)
        {
            SaveProfileDto dto = new SaveProfileDto
            {
                totalCash = profile.Cash,
                totalReputation = profile.Reputation,
                companyLevel = profile.CompanyLevel,
                hapticsEnabled = profile.Settings.HapticsEnabled
            };

            foreach (JobProgress progress in profile.JobProgressEntries)
            {
                dto.jobProgress.Add(new SaveJobProgressDto
                {
                    jobId = progress.JobId,
                    completed = progress.Completed,
                    bestStars = progress.BestStars,
                    bestCompletionTimeSeconds = progress.BestCompletionTimeSeconds,
                    bestMowerDistance = progress.BestMowerDistance,
                    bestTrimmerDistance = progress.BestTrimmerDistance,
                    bestEfficiencyDistance = progress.BestEfficiencyDistance,
                    firstCompletionRewardClaimed = progress.FirstCompletionRewardClaimed,
                    lastRewardedRunId = progress.LastRewardedRunId
                });
                if (progress.Completed)
                {
                    dto.completedJobIds.Add(progress.JobId);
                }
            }

            return dto;
        }

        public static PlayerProfile ToProfile(SaveProfileDto dto)
        {
            PlayerProfile profile = new PlayerProfile();
            profile.RestoreBalances(
                dto.totalCash,
                dto.totalReputation,
                dto.companyLevel,
                dto.hapticsEnabled);
            if (dto.jobProgress == null)
            {
                return profile;
            }

            foreach (SaveJobProgressDto progress in dto.jobProgress)
            {
                if (progress == null)
                {
                    continue;
                }

                profile.RestoreJobProgress(
                    progress.jobId,
                    progress.completed,
                    progress.bestStars,
                    progress.bestCompletionTimeSeconds,
                    progress.bestMowerDistance,
                    progress.bestTrimmerDistance,
                    progress.bestEfficiencyDistance,
                    progress.firstCompletionRewardClaimed,
                    progress.lastRewardedRunId);
            }

            return profile;
        }

        public static bool Migrate(SaveProfileDto dto)
        {
            bool migrated = false;
            if (dto.saveVersion == 1)
            {
                dto.completedJobIds ??= new List<string>();
                dto.jobProgress ??= new List<SaveJobProgressDto>();
                foreach (SaveJobProgressDto progress in dto.jobProgress)
                {
                    if (progress != null)
                    {
                        progress.lastRewardedRunId ??= string.Empty;
                    }
                }

                dto.saveVersion = 2;
                migrated = true;
            }

            if (dto.saveVersion == 2)
            {
                dto.jobProgress ??= new List<SaveJobProgressDto>();
                foreach (SaveJobProgressDto progress in dto.jobProgress)
                {
                    if (progress != null)
                    {
                        progress.bestTrimmerDistance = -1f;
                        progress.bestEfficiencyDistance = progress.bestMowerDistance;
                    }
                }

                dto.saveVersion = JsonLocalSaveService.CurrentSaveVersion;
                migrated = true;
            }

            dto.completedJobIds ??= new List<string>();
            dto.jobProgress ??= new List<SaveJobProgressDto>();
            dto.totalCash = Math.Max(0, dto.totalCash);
            dto.totalReputation = Math.Max(0, dto.totalReputation);
            dto.companyLevel = Math.Max(1, dto.companyLevel);
            return migrated;
        }
    }
}
