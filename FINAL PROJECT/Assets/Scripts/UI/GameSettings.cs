using UnityEngine;

namespace Grafkom.SpaceShooter.UI
{
    /// <summary>
    /// Persistent user preferences backed by PlayerPrefs for audio and flight controls.
    /// </summary>
    public static class GameSettings
    {
        private const string KeyMaster = "Grafkom_MasterVolume";
        private const string KeyBgm = "Grafkom_BgmVolume";
        private const string KeySfx = "Grafkom_SfxVolume";
        private const string KeyInvertPitch = "Grafkom_InvertPitch";
        private const string KeyMouseSens = "Grafkom_MouseSensMult";

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat(KeyMaster, 1f);
            set
            {
                float v = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(KeyMaster, v);
                AudioListener.volume = v;
            }
        }

        public static float BgmVolume
        {
            get => PlayerPrefs.GetFloat(KeyBgm, 0.35f);
            set => PlayerPrefs.SetFloat(KeyBgm, Mathf.Clamp01(value));
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(KeySfx, 0.8f);
            set => PlayerPrefs.SetFloat(KeySfx, Mathf.Clamp01(value));
        }

        public static bool InvertPitch
        {
            get => PlayerPrefs.GetInt(KeyInvertPitch, 0) == 1;
            set => PlayerPrefs.SetInt(KeyInvertPitch, value ? 1 : 0);
        }

        public static float MouseSensitivityMultiplier
        {
            get => PlayerPrefs.GetFloat(KeyMouseSens, 1f);
            set => PlayerPrefs.SetFloat(KeyMouseSens, Mathf.Clamp(value, 0.25f, 2.5f));
        }

        public static void ApplyAudio()
        {
            AudioListener.volume = MasterVolume;
        }
    }
}
