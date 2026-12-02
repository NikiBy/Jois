using UnityEngine;
using System;

namespace Jois.Level
{
    public class ProgressionManager : MonoBehaviour
    {
        public static ProgressionManager Instance { get; private set; }

        private const string PROGRESS_KEY = "Jois_UnlockedLevel";
        private const string COMPLETED_KEY = "Jois_CourseCompleted";

        [Header("Progression Status")]
        [SerializeField] private int currentUnlockedLevel = 1;
        [SerializeField] private int maxLevels = 10;
        [SerializeField] private bool isCourseCompleted = false;

        public int CurrentUnlockedLevel => currentUnlockedLevel;
        public int MaxLevels => maxLevels;
        public bool IsCourseCompleted => isCourseCompleted;

        public event Action<int> OnLevelUnlocked;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            LoadProgress();
        }

        public bool IsLevelUnlocked(int levelNumber)
        {
            return levelNumber <= currentUnlockedLevel;
        }

        public void UnlockNextLevel(int completedLevel)
        {
            if (completedLevel >= maxLevels)
            {
                isCourseCompleted = true;
                currentUnlockedLevel = maxLevels;
                SaveProgress();
                OnLevelUnlocked?.Invoke(currentUnlockedLevel);
                Debug.Log("[ProgressionManager] All 10 levels completed! Course finished!");
                return;
            }

            if (completedLevel >= currentUnlockedLevel && currentUnlockedLevel < maxLevels)
            {
                currentUnlockedLevel = completedLevel + 1;
                SaveProgress();
                OnLevelUnlocked?.Invoke(currentUnlockedLevel);
                Debug.Log($"[ProgressionManager] Level {completedLevel} completed! Unlocked Level {currentUnlockedLevel}");
            }
            else
            {
                OnLevelUnlocked?.Invoke(currentUnlockedLevel);
            }
        }

        public void SaveProgress()
        {
            PlayerPrefs.SetInt(PROGRESS_KEY, currentUnlockedLevel);
            PlayerPrefs.SetInt(COMPLETED_KEY, isCourseCompleted ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void LoadProgress()
        {
            currentUnlockedLevel = PlayerPrefs.GetInt(PROGRESS_KEY, 1);
            if (currentUnlockedLevel < 1) currentUnlockedLevel = 1;
            if (currentUnlockedLevel > maxLevels) currentUnlockedLevel = maxLevels;
            isCourseCompleted = PlayerPrefs.GetInt(COMPLETED_KEY, 0) == 1;
        }

        public void ResetProgress()
        {
            currentUnlockedLevel = 1;
            isCourseCompleted = false;
            SaveProgress();
            OnLevelUnlocked?.Invoke(currentUnlockedLevel);
            Debug.Log("[ProgressionManager] Progress has been reset to Level 1.");
        }
    }
}
