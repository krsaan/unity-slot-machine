using UnityEngine;

namespace SlotGame.Core
{
    /// <summary>
    /// Small settings that survive between play sessions (stored in PlayerPrefs, which also works in WebGL).
    /// Only harmless preferences are saved; the balance always starts fresh.
    /// </summary>
    public static class PlayerProgress
    {
        private const string BestWinKey = "SlotGame.BestWin";
        private const string MusicEnabledKey = "SlotGame.MusicEnabled";

        public static int BestWin
        {
            get => PlayerPrefs.GetInt(BestWinKey, 0);
            set
            {
                PlayerPrefs.SetInt(BestWinKey, value);
                PlayerPrefs.Save();
            }
        }

        public static bool MusicEnabled
        {
            get => PlayerPrefs.GetInt(MusicEnabledKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(MusicEnabledKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
