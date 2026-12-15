using SlotGame.Core;
using UnityEngine;

namespace SlotGame.Audio
{
    /// <summary>Plays the game's sound effects and background music. All clips are optional; missing ones are skipped.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class SlotAudio : MonoBehaviour
    {
        [SerializeField] private AudioSource effectsSource;
        [SerializeField] private AudioSource loopSource;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioClip musicClip;
        [SerializeField] private AudioClip leverClip;
        [SerializeField] private AudioClip spinLoopClip;
        [SerializeField] private AudioClip reelStopClip;
        [SerializeField] private AudioClip winClip;
        [SerializeField] private AudioClip jackpotClip;
        [SerializeField] private AudioClip clickClip;

        public bool MusicEnabled { get; private set; }

        private void Awake()
        {
            MusicEnabled = PlayerProgress.MusicEnabled;
        }

        private void Start()
        {
            ApplyMusicState();
        }

        public void PlayLever()
        {
            EnsureMusicPlaying();
            Play(leverClip);
        }

        public void PlayClick()
        {
            EnsureMusicPlaying();
            Play(clickClip);
        }

        public void PlayReelStop() => Play(reelStopClip);
        public void PlayWin() => Play(winClip);
        public void PlayJackpot() => Play(jackpotClip);

        public void StartSpinLoop()
        {
            if (spinLoopClip == null)
                return;

            loopSource.clip = spinLoopClip;
            loopSource.loop = true;
            loopSource.Play();
        }

        public void StopSpinLoop() => loopSource.Stop();

        public void SetMusicEnabled(bool enabled)
        {
            MusicEnabled = enabled;
            PlayerProgress.MusicEnabled = enabled;
            ApplyMusicState();
        }

        /// <summary>
        /// Browsers refuse to play sound until the player has clicked something. Calling this from the
        /// first click or key press starts the music as soon as the browser allows it.
        /// </summary>
        public void EnsureMusicPlaying()
        {
            if (MusicEnabled && musicClip != null && musicSource != null && !musicSource.isPlaying)
                musicSource.Play();
        }

        private void ApplyMusicState()
        {
            if (musicSource == null || musicClip == null)
                return;

            musicSource.clip = musicClip;
            musicSource.loop = true;

            if (MusicEnabled)
                EnsureMusicPlaying();
            else
                musicSource.Stop();
        }

        private void Play(AudioClip clip)
        {
            if (clip != null)
                effectsSource.PlayOneShot(clip);
        }
    }
}
