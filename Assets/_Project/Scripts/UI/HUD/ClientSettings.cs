using UnityEngine;

namespace Game.UI
{
    // Device preferences stay local and independent of the connected character.
    public static class ClientSettings
    {
        private const string Prefix = "MapleTale.Settings.";
        internal static readonly int[] FrameRates = { 30, 60, 90, 120, 144, -1 };

        public static void Restore()
        {
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Volume", 1f));
            int quality = PlayerPrefs.GetInt(Prefix + "Quality", QualitySettings.GetQualityLevel());
            int fps = PlayerPrefs.GetInt(Prefix + "FPS", 60);
            if (System.Array.IndexOf(FrameRates, fps) < 0) fps = 60;
            ApplyGraphics(quality, fps, PlayerPrefs.GetInt(Prefix + "Sync", QualitySettings.vSyncCount));
            if (!PlayerPrefs.HasKey(Prefix + "Width")) return;
            var size = new Vector2Int(PlayerPrefs.GetInt(Prefix + "Width"), PlayerPrefs.GetInt(Prefix + "Height"));
            foreach (var resolution in Screen.resolutions)
            {
                if (resolution.width != size.x || resolution.height != size.y) continue;
                SetDisplay(size, PlayerPrefs.GetInt(Prefix + "Windowed") == 1
                    ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
                break;
            }
        }

        internal static void SaveVolume()
        {
            PlayerPrefs.SetFloat(Prefix + "Volume", AudioListener.volume);
            PlayerPrefs.Save();
        }

        internal static void SetDisplay(Vector2Int size, FullScreenMode mode)
        {
            if (!Application.isEditor) Screen.SetResolution(size.x, size.y, mode);
        }

        private static void ApplyGraphics(int quality, int fps, int sync)
        {
            if (quality >= 0 && quality < QualitySettings.names.Length && quality != QualitySettings.GetQualityLevel())
                QualitySettings.SetQualityLevel(quality);
            QualitySettings.vSyncCount = sync;
            Application.targetFrameRate = fps;
        }

        internal static void SaveGraphics(int quality, int fps, int sync, Vector2Int size, FullScreenMode mode)
        {
            ApplyGraphics(quality, fps, sync);
            PlayerPrefs.SetInt(Prefix + "Quality", quality);
            PlayerPrefs.SetInt(Prefix + "FPS", fps);
            PlayerPrefs.SetInt(Prefix + "Sync", sync);
            if (!Application.isEditor)
            {
                PlayerPrefs.SetInt(Prefix + "Width", size.x);
                PlayerPrefs.SetInt(Prefix + "Height", size.y);
                PlayerPrefs.SetInt(Prefix + "Windowed", mode == FullScreenMode.Windowed ? 1 : 0);
            }
            PlayerPrefs.Save();
        }
    }
}
