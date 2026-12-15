using System.Collections;
using SlotGame.Audio;
using SlotGame.Core;
using SlotGame.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// The conductor of the game. It owns the rules objects (wallet, jackpot, RNG, evaluator)
    /// and runs one spin from start to finish:
    ///   place bet -> roll outcome -> animate reels -> evaluate -> pay out -> ready again.
    /// Visuals live in the View classes; rules live in the Core classes.
    ///
    /// Keyboard: Space = spin, Left/Right = bet, A = auto-spin, M = music.
    /// </summary>
    public class SlotMachineController : MonoBehaviour
    {
        private enum State { Idle, Spinning, Blocked }

        private const float AutoSpinDelaySeconds = 0.6f;
        private const float WinFlashSeconds = 1.6f;

        [Header("Data")]
        [SerializeField] private SlotMachineConfig config;

        [Header("Scene References")]
        [SerializeField] private Reel[] reels;
        [SerializeField] private LeverView lever;
        [SerializeField] private HudView hud;
        [SerializeField] private PaytablePopup paytablePopup;
        [SerializeField] private GameOverPopup gameOverPopup;
        [SerializeField] private SlotAudio slotAudio;

        [Header("Buttons")]
        [SerializeField] private Button spinButton;
        [SerializeField] private Button betUpButton;
        [SerializeField] private Button betDownButton;
        [SerializeField] private Button paytableButton;

        [Header("Bonus Features")]
        [SerializeField] private Button autoSpinButton;
        [SerializeField] private Button musicButton;
        [SerializeField] private WinHighlight winHighlight;
        [SerializeField] private ShakeEffect machineShake;

        private Wallet wallet;
        private JackpotPool jackpot;
        private WeightedSymbolPicker picker;
        private PayoutEvaluator evaluator;
        private State state = State.Idle;
        private bool autoSpinOn;
        private int bestWin;

        private void Awake()
        {
            // Core objects (plain C#, no Unity dependency).
            picker = new WeightedSymbolPicker(config.Symbols, new SystemRandomSource());
            evaluator = new PayoutEvaluator(config);
            wallet = new Wallet(config.StartingBalance, config.BetOptions);
            jackpot = new JackpotPool(config.JackpotSeed, config.JackpotContributionPercent);

            foreach (Reel reel in reels)
            {
                reel.Initialise(picker, config);
                reel.Stopped += _ => slotAudio.PlayReelStop();
            }

            // Model -> view
            wallet.BalanceChanged += hud.SetBalance;
            wallet.BetChanged += OnBetChanged;
            jackpot.AmountChanged += hud.SetJackpot;

            // Input -> controller
            lever.Clicked += RequestSpin;
            spinButton.onClick.AddListener(RequestSpin);
            betUpButton.onClick.AddListener(() => ChangeBet(true));
            betDownButton.onClick.AddListener(() => ChangeBet(false));
            paytableButton.onClick.AddListener(OpenPaytable);
            autoSpinButton.onClick.AddListener(ToggleAutoSpin);
            musicButton.onClick.AddListener(ToggleMusic);
        }

        private void Start()
        {
            paytablePopup.Initialise(config);
            bestWin = PlayerProgress.BestWin;

            hud.SetBalance(wallet.Balance);
            hud.SetBet(wallet.Bet);
            hud.SetJackpot(jackpot.Amount);
            hud.SetWin(0);
            hud.SetBestWin(bestWin);
            hud.SetAutoSpin(false);
            hud.SetMusic(slotAudio.MusicEnabled);
            RefreshInteractivity();
        }

        private void Update()
        {
            if (KeyboardShortcuts.WasPressed(ShortcutKey.Spin)) RequestSpin();
            if (KeyboardShortcuts.WasPressed(ShortcutKey.BetUp)) ChangeBet(true);
            if (KeyboardShortcuts.WasPressed(ShortcutKey.BetDown)) ChangeBet(false);
            if (KeyboardShortcuts.WasPressed(ShortcutKey.ToggleAuto)) ToggleAutoSpin();
            if (KeyboardShortcuts.WasPressed(ShortcutKey.ToggleMusic)) ToggleMusic();
        }

        // ---------- Player actions ----------

        private void RequestSpin()
        {
            ClearUiSelection();

            if (state != State.Idle || wallet.Balance < wallet.Bet)
                return;

            StartCoroutine(SpinRoutine());
        }

        private void ChangeBet(bool increase)
        {
            ClearUiSelection();

            if (state != State.Idle)
                return;

            slotAudio.PlayClick();

            if (increase) wallet.IncreaseBet();
            else wallet.DecreaseBet();
        }

        private void OpenPaytable()
        {
            ClearUiSelection();

            if (state != State.Idle)
                return;

            slotAudio.PlayClick();
            SetAutoSpin(false);
            state = State.Blocked;
            RefreshInteractivity();
            paytablePopup.Show(() =>
            {
                state = State.Idle;
                RefreshInteractivity();
            });
        }

        private void ToggleAutoSpin()
        {
            ClearUiSelection();

            if (state == State.Blocked)
                return;

            slotAudio.PlayClick();
            SetAutoSpin(!autoSpinOn);

            if (autoSpinOn && state == State.Idle)
                RequestSpin();
        }

        private void ToggleMusic()
        {
            ClearUiSelection();

            bool musicOn = !slotAudio.MusicEnabled;
            slotAudio.SetMusicEnabled(musicOn);
            slotAudio.PlayClick();
            hud.SetMusic(musicOn);
        }

        private void SetAutoSpin(bool isOn)
        {
            autoSpinOn = isOn;
            hud.SetAutoSpin(isOn);
        }

        private void OnBetChanged(int bet)
        {
            hud.SetBet(bet);
            RefreshInteractivity();
        }

        /// <summary>
        /// A clicked UI button stays "selected" and would also react to the Space key.
        /// Clearing the selection keeps Space meaning "spin" only.
        /// </summary>
        private static void ClearUiSelection()
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        // ---------- One full spin ----------

        private IEnumerator SpinRoutine()
        {
            state = State.Spinning;

            int bet = wallet.Bet;
            wallet.TryPlaceBet();
            jackpot.Contribute(bet);
            hud.SetWin(0);
            RefreshInteractivity();

            // 1. The outcome is decided here, before anything moves.
            ReelStop[] outcome = RollOutcome();

            // 2. Show it: pull the lever, spin the reels, stop them one after another.
            lever.Pull();
            slotAudio.PlayLever();
            slotAudio.StartSpinLoop();
            yield return new WaitForSeconds(0.1f);

            for (int i = 0; i < reels.Length; i++)
            {
                float spinSeconds = config.MinSpinSeconds + i * config.ReelStopDelay;
                StartCoroutine(reels[i].SpinAndStop(spinSeconds, outcome[i]));
            }

            yield return new WaitUntil(AllReelsStopped);
            slotAudio.StopSpinLoop();

            // 3. Work out and pay the win.
            SymbolData[] payline = ReadPayline(outcome);
            WinResult result = evaluator.Evaluate(payline, bet, jackpot.Amount);
            yield return ResolveWin(result);

            // 4. Ready for the next spin, or game over.
            wallet.ClampBetToBalance();
            FinishSpin();

            // 5. Auto-spin: take another turn after a short pause.
            if (autoSpinOn && state == State.Idle)
            {
                yield return new WaitForSeconds(AutoSpinDelaySeconds);

                if (autoSpinOn && state == State.Idle)
                    RequestSpin();
            }
        }

        private ReelStop[] RollOutcome()
        {
            ReelStop[] stops = new ReelStop[reels.Length];

            for (int i = 0; i < stops.Length; i++)
                stops[i] = new ReelStop(picker.Pick(), picker.Pick(), picker.Pick());

            return stops;
        }

        private static SymbolData[] ReadPayline(ReelStop[] outcome)
        {
            SymbolData[] payline = new SymbolData[outcome.Length];

            for (int i = 0; i < outcome.Length; i++)
                payline[i] = outcome[i].Middle;

            return payline;
        }

        private IEnumerator ResolveWin(WinResult result)
        {
            if (!result.IsWin)
                yield break;

            wallet.Credit(result.Payout);
            RecordBestWin(result.Payout);
            winHighlight.Flash(WinFlashSeconds);

            if (result.Type == WinType.Jackpot)
            {
                jackpot.Reset();
                slotAudio.PlayJackpot();
                machineShake.Play(0.8f, 10f);
            }
            else
            {
                slotAudio.PlayWin();
            }

            yield return hud.PlayWin(result.Payout, result.Type);
        }

        private void RecordBestWin(int payout)
        {
            if (payout <= bestWin)
                return;

            bestWin = payout;
            PlayerProgress.BestWin = bestWin;
            hud.SetBestWin(bestWin);
        }

        private bool AllReelsStopped()
        {
            foreach (Reel reel in reels)
            {
                if (reel.IsSpinning)
                    return false;
            }

            return true;
        }

        private void FinishSpin()
        {
            if (wallet.IsBroke)
            {
                SetAutoSpin(false);
                state = State.Blocked;
                RefreshInteractivity();
                gameOverPopup.Show(RestartGame);
                return;
            }

            state = State.Idle;
            RefreshInteractivity();
        }

        private void RestartGame()
        {
            wallet.Reset(config.StartingBalance);
            jackpot.Reset();
            hud.SetWin(0);
            state = State.Idle;
            RefreshInteractivity();
        }

        private void RefreshInteractivity()
        {
            bool idle = state == State.Idle;

            spinButton.interactable = idle && wallet.Balance >= wallet.Bet;
            lever.SetInteractable(spinButton.interactable);
            betUpButton.interactable = idle && wallet.CanIncreaseBet;
            betDownButton.interactable = idle && wallet.CanDecreaseBet;
            paytableButton.interactable = idle;
            autoSpinButton.interactable = state != State.Blocked; // can still be switched off mid-spin
        }
    }
}
