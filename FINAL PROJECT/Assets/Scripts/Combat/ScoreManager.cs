using UnityEngine;

namespace Grafkom.SpaceShooter.Combat
{
    /// <summary>
    /// Tracks player score, kills, and waves across the active session,
    /// persisting BestScore, BestKills, and BestWave via PlayerPrefs.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        private const string KeyBestScore = "AetherWing_BestScore";
        private const string KeyBestKills = "AetherWing_BestKills";
        private const string KeyBestWave = "AetherWing_BestWave";

        public static int CurrentScore { get; private set; }
        public static int KillCount { get; private set; }
        public static int CurrentWave { get; private set; }
        public static bool IsNewHighScore { get; private set; }

        public static int BestScore => PlayerPrefs.GetInt(KeyBestScore, 0);
        public static int BestKills => PlayerPrefs.GetInt(KeyBestKills, 0);
        public static int BestWave => PlayerPrefs.GetInt(KeyBestWave, 0);

        private void OnEnable()
        {
            CurrentScore = 0;
            KillCount = 0;
            CurrentWave = 0;
            IsNewHighScore = false;
            HealthTarget.OnEnemyDestroyed += HandleEnemyDestroyed;
        }

        private void OnDisable()
        {
            HealthTarget.OnEnemyDestroyed -= HandleEnemyDestroyed;
            SaveRecords();
        }

        public static void RecordWave(int waveNumber)
        {
            if (waveNumber > CurrentWave)
            {
                CurrentWave = waveNumber;
            }
            if (waveNumber > BestWave)
            {
                PlayerPrefs.SetInt(KeyBestWave, waveNumber);
                PlayerPrefs.Save();
            }
        }

        public static void SaveRecords()
        {
            bool dirty = false;
            if (CurrentScore > BestScore)
            {
                PlayerPrefs.SetInt(KeyBestScore, CurrentScore);
                dirty = true;
            }
            if (KillCount > BestKills)
            {
                PlayerPrefs.SetInt(KeyBestKills, KillCount);
                dirty = true;
            }
            if (CurrentWave > BestWave)
            {
                PlayerPrefs.SetInt(KeyBestWave, CurrentWave);
                dirty = true;
            }
            if (dirty) PlayerPrefs.Save();
        }

        private void HandleEnemyDestroyed(HealthTarget enemy)
        {
            KillCount++;
            CurrentScore += enemy != null ? enemy.ScoreValue : 100;

            if (CurrentScore > BestScore)
            {
                IsNewHighScore = true;
                PlayerPrefs.SetInt(KeyBestScore, CurrentScore);
            }
            if (KillCount > BestKills)
            {
                PlayerPrefs.SetInt(KeyBestKills, KillCount);
            }
        }
    }
}
