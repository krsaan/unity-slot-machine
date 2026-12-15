using UnityEngine;

namespace SlotGame.Audio
{
    /// <summary>Plays the game's sound effects. All clips are optional; missing ones are skipped.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class SlotAudio : MonoBehaviour
    {
        [SerializeField] private AudioSource effectsSource;
        [SerializeField] private AudioSource loopSource;
        [SerializeField] private AudioClip leverClip;
        [SerializeField] private AudioClip spinLoopClip;
        [SerializeField] private AudioClip reelStopClip;
        [SerializeField] private AudioClip winClip;
        [SerializeField] private AudioClip jackpotClip;
        [SerializeField] private AudioClip clickClip;

        public void PlayLever() => Play(leverClip);
        public void PlayReelStop() => Play(reelStopClip);
        public void PlayWin() => Play(winClip);
        public void PlayJackpot() => Play(jackpotClip);
        public void PlayClick() => Play(clickClip);

        public void StartSpinLoop()
        {
            if (spinLoopClip == null)
                return;

            loopSource.clip = spinLoopClip;
            loopSource.loop = true;
            loopSource.Play();
        }

        public void StopSpinLoop() => loopSource.Stop();

        private void Play(AudioClip clip)
        {
            if (clip != null)
                effectsSource.PlayOneShot(clip);
        }
    }
}
