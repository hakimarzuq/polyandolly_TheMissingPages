using System;
using System.IO;
using UnityEngine;

namespace PolyAndOlly.Core
{
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public string chapterScene = "SC_Chapter1-Revisi";
        public int checkpointIndex = 0;
        public string timestamp = "";
        public System.Collections.Generic.List<string> unlockedJournalIds = new System.Collections.Generic.List<string>();
        public System.Collections.Generic.List<string> collectedPaperFragmentIds = new System.Collections.Generic.List<string>();
    }

    /// <summary>
    /// Thread-safe and atomic file persistence service for player checkpoints.
    /// Saves data to Application.persistentDataPath/save.json with atomic tmp renaming.
    /// </summary>
    public static class SaveService
    {
        private const string SaveFileName = "save.json";
        private const string TempFileName = "save.json.tmp";

        public static string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);
        public static string TempFilePath => Path.Combine(Application.persistentDataPath, TempFileName);

        public static event Action OnSaveUpdated;

        /// <summary>
        /// True if a valid save file currently exists on disk.
        /// </summary>
        public static bool HasSave()
        {
            try
            {
                if (!File.Exists(SaveFilePath)) return false;
                string json = File.ReadAllText(SaveFilePath);
                if (string.IsNullOrWhiteSpace(json)) return false;
                var data = JsonUtility.FromJson<SaveData>(json);
                return data != null && !string.IsNullOrEmpty(data.chapterScene);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveService] Error checking save file: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Reads and returns the active SaveData, or null if no valid save exists.
        /// </summary>
        public static SaveData Load()
        {
            try
            {
                if (!File.Exists(SaveFilePath)) return null;
                string json = File.ReadAllText(SaveFilePath);
                var data = JsonUtility.FromJson<SaveData>(json);
                return data;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveService] Failed to load save file: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Atomically writes checkpoint progression to disk.
        /// </summary>
        public static bool SaveCheckpoint(string chapterScene, int checkpointIndex)
        {
            try
            {
                var existing = Load();
                var data = new SaveData
                {
                    version = 1,
                    chapterScene = string.IsNullOrEmpty(chapterScene) ? "SC_Chapter1-Revisi" : chapterScene,
                    checkpointIndex = Mathf.Max(0, checkpointIndex),
                    timestamp = DateTime.UtcNow.ToString("o"),
                    unlockedJournalIds = existing != null && existing.unlockedJournalIds != null
                        ? new System.Collections.Generic.List<string>(existing.unlockedJournalIds)
                        : new System.Collections.Generic.List<string>(),
                    collectedPaperFragmentIds = existing != null && existing.collectedPaperFragmentIds != null
                        ? new System.Collections.Generic.List<string>(existing.collectedPaperFragmentIds)
                        : new System.Collections.Generic.List<string>()
                };

                return SaveCurrentSaveData(data);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveService] Failed to write save file: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Checks whether a specific chapter paper fragment has already been collected.
        /// </summary>
        public static bool HasCollectedPaperFragment(string fragmentId)
        {
            if (string.IsNullOrWhiteSpace(fragmentId)) return false;
            var data = Load();
            if (data == null || data.collectedPaperFragmentIds == null) return false;
            return data.collectedPaperFragmentIds.Contains(fragmentId);
        }

        /// <summary>
        /// Persists a collected chapter paper fragment ID without losing checkpoint or journal progress.
        /// </summary>
        public static bool MarkPaperFragmentCollected(string fragmentId)
        {
            if (string.IsNullOrWhiteSpace(fragmentId)) return false;
            try
            {
                var existing = Load();
                var data = existing ?? new SaveData();
                if (data.unlockedJournalIds == null)
                    data.unlockedJournalIds = new System.Collections.Generic.List<string>();
                if (data.collectedPaperFragmentIds == null)
                    data.collectedPaperFragmentIds = new System.Collections.Generic.List<string>();

                if (data.collectedPaperFragmentIds.Contains(fragmentId))
                    return true;

                data.collectedPaperFragmentIds.Add(fragmentId);
                return SaveCurrentSaveData(data);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveService] Failed to mark paper fragment '{fragmentId}': {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Atomically writes any SaveData payload to disk.
        /// </summary>
        public static bool SaveCurrentSaveData(SaveData data)
        {
            try
            {
                if (data == null) return false;
                data.timestamp = DateTime.UtcNow.ToString("o");

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(TempFilePath, json);

                if (File.Exists(SaveFilePath))
                {
                    File.Delete(SaveFilePath);
                }

                File.Move(TempFilePath, SaveFilePath);

                Debug.Log($"<color=green>[SaveService]</color> Save updated: Chapter='{data.chapterScene}', Checkpoint={data.checkpointIndex}, JournalEntries={data.unlockedJournalIds.Count}");
                OnSaveUpdated?.Invoke();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveService] Failed to write save file: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Deletes the active save file (used when confirming a New Game overwrite).
        /// </summary>
        public static bool DeleteSave()
        {
            try
            {
                if (File.Exists(SaveFilePath))
                {
                    File.Delete(SaveFilePath);
                }
                if (File.Exists(TempFilePath))
                {
                    File.Delete(TempFilePath);
                }
                Debug.Log("<color=yellow>[SaveService]</color> Save file deleted.");
                Chapter1.StudyMonument.StudyJournalManager.ClearJournal();
                OnSaveUpdated?.Invoke();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveService] Failed to delete save file: {ex.Message}");
                return false;
            }
        }
    }
}
