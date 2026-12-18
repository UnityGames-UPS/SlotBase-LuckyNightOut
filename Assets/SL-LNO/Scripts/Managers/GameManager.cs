using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] internal SocketIOManager socketManager;
    [SerializeField] internal UIManager uiManager;
    [SerializeField] private PopupManager popupManager;
    [SerializeField] private SlotView slotView;
    [SerializeField] private RichHitsHeaderBar richHitsHeaderBar;

    internal RichHitsHeaderBar RichHitsHeaderBar => richHitsHeaderBar;

    [Header("Spin Settings")]
    [SerializeField] private float normalSpinDuration = 3.5f;
    [SerializeField] private float turboSpinDuration = 2.0f;
    [SerializeField] private float quickSpinCycleDuration = 0.8f;

    [Header("Win Settings")]
    [SerializeField] private double bigWinMultiplierThreshold = 500.0;

    internal GameConfig gameConfig;
    internal PlayerData playerData;
    internal SpinResult lastResult;

    internal GameState currentState;
    internal SpinSpeed currentSpinSpeed;

    internal int currentBetIndex;
    internal double currentBetAmount;

    internal bool isAutoPlaying;
    internal int autoPlayTotalRounds;
    internal int autoPlayRemainingRounds;
    internal bool wasAutoPlayingBeforeFreeSpins;
    internal int savedAutoPlayRemainingRounds;
    internal int savedAutoPlayTotalRounds;

    internal bool isInFreeSpins;
    internal int freeSpinsRemaining;
    internal int freeSpinsUsed;
    internal bool waitingForFreeSpinStart;
    internal double CurrentFreeSpinWin => totalFreeSpinWin;

    private int totalFreeSpinsAwarded;
    private double totalFreeSpinWin;

    internal bool isInitialized;
    internal bool initializationFailed;

    private Coroutine spinCoroutine;
    private bool stopRequested;
    private bool waitingForSpecialWin;
    private readonly Dictionary<float, WaitForSeconds> cachedWaits = new Dictionary<float, WaitForSeconds>();

    private WaitForSeconds GetCachedWait(float seconds)
    {
        if (!cachedWaits.TryGetValue(seconds, out WaitForSeconds wait))
        {
            wait = new WaitForSeconds(seconds);
            cachedWaits[seconds] = wait;
        }
        return wait;
    }

    #region Initialization

    private void Start()
    {
        currentState = GameState.Initializing;
        currentSpinSpeed = SpinSpeed.Normal;
        waitingForFreeSpinStart = false;
        isInitialized = false;
        initializationFailed = false;
    }

    internal void OnInitDataReceived(GameConfig config, PlayerData player)
    {
        gameConfig = config;
        playerData = player;
        currentBetIndex = playerData.currentBetIndex;
        UpdateBetAmount();

        isInitialized = true;
        currentState = GameState.Idle;

        uiManager.OnGameInitialized();
        if (richHitsHeaderBar != null)
        {
            richHitsHeaderBar.ApplyServerConfig(config?.richHitsJackpotFeature, GetTotalPay());
        }
    }

    #endregion

    #region Bet Management

    internal void IncreaseBet()
    {
        if (currentState != GameState.Idle || isAutoPlaying) return;
        if (gameConfig == null || gameConfig.availableBets == null || gameConfig.availableBets.Count == 0) return;

        int maxIndex = gameConfig.availableBets.Count - 1;
        int nextIndex = currentBetIndex + 1;
        if (nextIndex > maxIndex)
        {
            nextIndex = 0;
        }

        if (nextIndex == maxIndex)
        {
            AudioManager.Instance?.PlayMaxBetReached();
        }
        else
        {
            AudioManager.Instance?.PlayBetPlusMinus();
        }

        SetBetIndex(nextIndex);
    }

    internal void DecreaseBet()
    {
        if (currentState != GameState.Idle || isAutoPlaying) return;
        if (gameConfig == null || gameConfig.availableBets == null || gameConfig.availableBets.Count == 0) return;

        int maxIndex = gameConfig.availableBets.Count - 1;
        int nextIndex = currentBetIndex - 1;
        if (nextIndex < 0)
        {
            nextIndex = maxIndex;
        }

        if (nextIndex == maxIndex)
        {
            AudioManager.Instance?.PlayMaxBetReached();
        }
        else
        {
            AudioManager.Instance?.PlayBetPlusMinus();
        }

        SetBetIndex(nextIndex);
    }

    internal void SetBetIndex(int index)
    {
        currentBetIndex = index;
        UpdateBetAmount();
        uiManager.UpdateBetDisplay();
        if (slotView != null) slotView.OnBetChanged();
        if (richHitsHeaderBar != null)
        {
            richHitsHeaderBar.OnBetChanged(GetTotalPay(), IsSpinning() || isInFreeSpins);
        }
    }

    private void UpdateBetAmount()
    {
        currentBetAmount = gameConfig.availableBets[currentBetIndex];
    }

    #endregion

    #region Spin Control
    
    internal void RequestSpin()
    {
        if (waitingForFreeSpinStart) return;

        if (currentState != GameState.Idle) return;
        if (!socketManager.isConnected) return;

        double totalPay = GetTotalPay();
        if (!isInFreeSpins && playerData.balance < totalPay)
        {
            if (popupManager != null)
            {
                popupManager.ShowInsufficientFundsError();
            }
            return;
        }

        StartSpin();
    }

    internal void RequestStop()
    {
        if (currentState == GameState.Spinning)
        {
            if (isAutoPlaying)
            {
                StopAutoPlay();
            }
            else if (!isInFreeSpins)
            {
                stopRequested = true;
                uiManager.DisableSpinButtonDuringStop();
            }
        }
    }

    private void StartSpin()
    {
        if (lastResult != null)
        {
            ProcessSpinResult();
        }

        lastResult = null;
        currentState = GameState.Spinning;
        stopRequested = false;
        waitingForSpecialWin = false;

        // Deduct total pay from balance on spin start (except in free spins)
        if (!isInFreeSpins)
        {
            playerData.balance -= GetTotalPay();
            if (playerData.balance < 0) playerData.balance = 0;
        }

        uiManager.OnSpinStarted();

        if (richHitsHeaderBar != null)
        {
            richHitsHeaderBar.OnSpinStarted();
        }

        if (slotView != null)
        {
            slotView.StartSpin();
        }

        socketManager.SendSpinRequest(currentBetIndex, isInFreeSpins);

        if (spinCoroutine != null)
            StopCoroutine(spinCoroutine);
        spinCoroutine = StartCoroutine(SpinRoutine());
    }

    private IEnumerator SpinRoutine()
    {
        float elapsed = 0f;

        // Read the duration every frame so changing the speed mode during an
        // active spin also changes when that same spin is allowed to stop.
        while (elapsed < GetSpinDuration() && !stopRequested)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        while (lastResult == null)
        {
            yield return null;
        }

        currentState = GameState.Stopping;

        if (slotView != null && lastResult.resultMatrix != null)
        {
            if (currentSpinSpeed == SpinSpeed.QuickSpin)
            {
                slotView.QuickStop(lastResult.resultMatrix, OnReelsStoppedComplete);
            }
            else if (stopRequested)
            {
                // Preserve normal reel speed and landing, but stop every reel
                // together with no interval after a manual Stop request.
                slotView.StopSpinTogether(lastResult.resultMatrix, OnReelsStoppedComplete);
            }
            else
            {
                slotView.StopSpin(lastResult.resultMatrix, OnReelsStoppedComplete);
            }
        }
        else
        {
            OnReelsStoppedComplete();
        }
    }

    private void OnReelsStoppedComplete()
    {
        if (lastResult != null)
        {
            playerData = new PlayerData
            {
                balance = lastResult.playerData != null ? lastResult.playerData.balance : playerData.balance,
                currentBetIndex = lastResult.playerData != null ? lastResult.playerData.currentBetIndex : currentBetIndex
            };
        }

        bool hasLineWins = lastResult != null && lastResult.winLines != null && lastResult.winLines.Count > 0;
        bool hasRichHits = lastResult != null && lastResult.richHitsData != null && lastResult.richHitsData.triggered && lastResult.richHitsData.count >= 3;
        bool hasWheelBonus = lastResult != null && lastResult.wheelBonusData != null && lastResult.wheelBonusData.triggered;
        bool hasVisualWin = hasLineWins || hasRichHits;

        if (richHitsHeaderBar != null && lastResult != null)
        {
            int richHitsId = gameConfig != null ? gameConfig.richHitsSymbolId : 11;
            int richWildId = gameConfig != null ? gameConfig.wildSymbolId : 1;
            richHitsHeaderBar.OnReelsStopped(
                lastResult.resultMatrix,
                isInFreeSpins,
                richHitsId,
                richWildId,
                lastResult.richHitsData);
        }

        if (lastResult != null && (lastResult.winAmount > 0 || hasVisualWin))
        {
            double totalPay = GetTotalPay();
            double multiplier = totalPay > 0 ? (lastResult.winAmount / totalPay) : 0;
            bool isFreeSpinTrigger = lastResult.freeSpinData != null && lastResult.freeSpinData.isTriggered;
            List<WinLine> displayWinLines = BuildDisplayWinLines(lastResult);

            // A mid-spin BigWin pauses normal play, autoplay, and individual
            // free games. Free-game trigger/wheel presentation remains separate.
            if (multiplier >= bigWinMultiplierThreshold && !isFreeSpinTrigger && !hasWheelBonus)
            {
                uiManager.DisableControlsDuringWinAnimation();
                currentState = GameState.Idle;
                slotView.ShowWinLineAnimation(displayWinLines, OnWinAnimationComplete);
                StartCoroutine(TriggerWinPopupWithDelay(1.5f, lastResult));
            }
            else
            {
                // For normal wins, trigger UI update immediately; keep controls locked if a special feature is pending
                uiManager.OnSpinStopping(lastResult);
                if (hasWheelBonus || isFreeSpinTrigger)
                {
                    uiManager.DisableControlsDuringWinAnimation();
                }
                else
                {
                    uiManager.EnableControlsAfterWinAnimation();
                    uiManager.OnSpinCompleted(lastResult);
                }
                currentState = GameState.Idle;
                if (!isFreeSpinTrigger && !hasWheelBonus)
                {
                    AudioManager.Instance?.PlayNormalWin();
                }

                if (displayWinLines.Count > 0)
                {
                    slotView.ShowWinLineAnimation(displayWinLines, OnWinAnimationComplete);
                }
                else
                {
                    OnWinAnimationComplete();
                }
            }
        }
        else
        {
            uiManager.OnSpinStopping(lastResult);
            currentState = GameState.Idle;
            OnWinAnimationComplete();
        }
    }

    private IEnumerator TriggerWinPopupWithDelay(float delay, SpinResult result)
    {
        double totalPay = GetTotalPay();
        double multiplier = totalPay > 0 ? (result.winAmount / totalPay) : 0;
        if (multiplier < bigWinMultiplierThreshold)
        {
            waitingForSpecialWin = false;
            yield break;
        }

        waitingForSpecialWin = true;

        yield return GetCachedWait(delay);

        if (lastResult == result && multiplier >= bigWinMultiplierThreshold)
        {
            uiManager.TriggerBigWinPopup(result, () =>
            {
                waitingForSpecialWin = false;
            });
        }
        else
        {
            waitingForSpecialWin = false;
        }
    }

    private void OnWinAnimationComplete()
    {
        if (lastResult != null)
        {
            double totalPay = GetTotalPay();
            double multiplier = totalPay > 0 ? (lastResult.winAmount / totalPay) : 0;
            bool isFreeSpinTrigger = lastResult.freeSpinData != null && lastResult.freeSpinData.isTriggered;

            // Only update UI here if it wasn't already updated in OnReelsStoppedComplete (multiplier < bigWinMultiplierThreshold)
            if (multiplier >= bigWinMultiplierThreshold && !isFreeSpinTrigger)
            {
                uiManager.OnSpinStopping(lastResult);
            }
        }

        StartCoroutine(ProcessSpecialFeaturesAfterWin());
    }

    private IEnumerator ProcessSpecialFeaturesAfterWin()
    {
        // Wait for special win popup to finish before starting special features
        while (waitingForSpecialWin || uiManager.IsSpecialWinActive)
        {
            yield return null;
        }

        if (lastResult != null && lastResult.wheelBonusData != null && lastResult.wheelBonusData.triggered)
        {
            AudioManager.Instance?.PlayWheelAppear();
            if (slotView != null)
            {
                int wheelSymbolId = gameConfig != null ? gameConfig.wheelBonusSymbolId : 10;
                slotView.AnimateSymbolsById(wheelSymbolId, 2);
                yield return GetCachedWait(slotView.WinSymbolLoopDuration * 2f);
                slotView.StopWinSymbolAnimations();
            }

            bool wheelCompleted = false;
            if (uiManager != null)
            {
                uiManager.TriggerWheelBonus(lastResult.wheelBonusData, () => wheelCompleted = true);
                while (!wheelCompleted)
                {
                    yield return null;
                }
            }
        }

        if (lastResult != null && lastResult.freeSpinData != null && lastResult.freeSpinData.isTriggered)
        {
            yield return StartCoroutine(DelayScatterTriggerResult());
            yield break;
        }

        ResumeAfterSpecialFeature();
    }

    private void ResumeAfterSpecialFeature()
    {
        if (isAutoPlaying || isInFreeSpins)
        {
            StartCoroutine(DelayBeforeNextRound());
        }
        else
        {
            ProcessSpinResult();
        }
    }

    private IEnumerator DelayScatterTriggerResult()
    {
        AudioManager.Instance?.PlayFreeGamesScatter();
        if (slotView != null)
        {
            slotView.AnimateAllScatters(2);
        }

        yield return GetCachedWait(2f);
        ProcessSpinResult();
    }

    private IEnumerator DelayBeforeNextRound()
    {
        float delayTime = currentSpinSpeed == SpinSpeed.QuickSpin ? 0.3f : 0.5f;
        yield return GetCachedWait(delayTime);

        // Wait for special win popup using the flag and active state
        while (waitingForSpecialWin || uiManager.IsSpecialWinActive)
        {
            yield return null;
        }

        ProcessSpinResult();
    }

    private float GetSpinDuration()
    {
        return currentSpinSpeed switch
        {
            SpinSpeed.Normal => normalSpinDuration,
            SpinSpeed.Turbo => turboSpinDuration,
            // Quick/Skip runs for one complete visual reel rotation. If the
            // backend result is later than this, SpinRoutine keeps waiting for it.
            SpinSpeed.QuickSpin => slotView != null
                ? slotView.GetQuickSpinRotationDuration()
                : quickSpinCycleDuration,
            _ => normalSpinDuration
        };
    }

    internal void OnSpinResultReceived(SpinResult result)
    {
        lastResult = result;

        if (result?.freeSpinData != null && result.freeSpinData.isTriggered)
        {
            uiManager?.DisableSpinButtonInteraction();
        }

        if (isInFreeSpins)
        {
            bool isRetrigger =
                result.freeSpinData != null &&
                result.freeSpinData.isTriggered &&
                result.freeSpinData.spinsAwarded > 0;

            if (isRetrigger)
            {
                totalFreeSpinsAwarded += result.freeSpinData.spinsAwarded;
            }

            freeSpinsRemaining = result.serverSpinsRemaining;
            freeSpinsUsed = Mathf.Max(0, totalFreeSpinsAwarded - freeSpinsRemaining);
            if (result.freeSpinData != null && (result.freeSpinData.totalWinCash > 0 || result.freeSpinData.isCompleted))
            {
                totalFreeSpinWin = result.freeSpinData.totalWinCash;
            }
            else
            {
                totalFreeSpinWin += result.winAmount;
            }

            // Keep the old remaining value on screen while the retrigger Start
            // panel is waiting. UI applies the server's new total after Start.
            if (!isRetrigger)
            {
                uiManager.UpdateFreeSpinCount(freeSpinsUsed, totalFreeSpinsAwarded);
            }
        }
    }

    private void ProcessSpinResult()
    {
        playerData = lastResult.playerData;

        uiManager.OnSpinCompleted(lastResult);

        bool isFreeSpinRetrigger =
            isInFreeSpins &&
            lastResult.freeSpinData != null &&
            lastResult.freeSpinData.isTriggered &&
            lastResult.freeSpinData.spinsAwarded > 0;
        int retriggeredSpins = isFreeSpinRetrigger
            ? lastResult.freeSpinData.spinsAwarded
            : 0;

        int serverSpinsRemaining = lastResult.serverSpinsRemaining;
        if (isInFreeSpins && freeSpinsRemaining != serverSpinsRemaining)
        {
            freeSpinsRemaining = serverSpinsRemaining;
        }

        if (lastResult.freeSpinData != null && lastResult.freeSpinData.isTriggered && !isInFreeSpins)
        {
            StartFreeSpins(lastResult.freeSpinData.spinsAwarded);
            lastResult = null;
            return;
        }

        bool isFreeGamesServerCompleted = lastResult.freeSpinData != null && lastResult.freeSpinData.isCompleted;

        if (isFreeSpinRetrigger)
        {
            // The server has already included the newly awarded games in the
            // remaining count. Pause here so Start can be shown again without
            // resetting the accumulated feature win or session state.
            waitingForFreeSpinStart = true;
            currentState = GameState.Idle;
            lastResult = null;
            uiManager.OnFreeSpinsRetriggered(retriggeredSpins);
            return;
        }

        lastResult = null;

        if (isAutoPlaying && !isInFreeSpins)
        {
            if (autoPlayTotalRounds != -1)
            {
                autoPlayRemainingRounds--;
            }

            uiManager.UpdateAutoPlayCount();

            if (autoPlayTotalRounds != -1 && autoPlayRemainingRounds <= 0)
            {
                currentState = GameState.Idle;
                StopAutoPlay();
            }
            else
            {
                // Before requesting the next spin, verify the player can still afford it.
                // If not, stop autoplay (restores all UI) then show the popup.
                double totalPay = GetTotalPay();
                if (playerData.balance < totalPay)
                {
                    currentState = GameState.Idle;
                    StopAutoPlay();
                    if (popupManager != null) popupManager.ShowInsufficientFundsError();
                }
                else
                {
                    currentState = GameState.Idle;
                    RequestSpin();
                }
            }
        }
        else if (isInFreeSpins)
        {
            bool isFreeGamesCompleted = freeSpinsRemaining <= 0 || isFreeGamesServerCompleted;
            if (isFreeGamesCompleted)
            {
                EndFreeSpins(totalFreeSpinWin, freeSpinsUsed);
            }
            else
            {
                currentState = GameState.Idle;
                StartCoroutine(DelayBeforeNextFreeSpin());
            }
        }
        else
        {
            currentState = GameState.Idle;
        }
    }

    #endregion

    #region Spin Speed Control

    internal void SetSpinSpeed(SpinSpeed speed)
    {
        currentSpinSpeed = speed;
        slotView?.OnSpinSpeedChanged(speed);
    }

    #endregion



    #region Auto Play

    internal void StartAutoPlay(int rounds)
    {
        if (currentState != GameState.Idle) return;

        // Check balance BEFORE locking any UI — if insufficient, show popup and bail.
        double totalPay = GetTotalPay();
        if (playerData.balance < totalPay)
        {
            if (popupManager != null) popupManager.ShowInsufficientFundsError();
            return;
        }

        isAutoPlaying = true;
        autoPlayTotalRounds = rounds;
        autoPlayRemainingRounds = rounds;
        wasAutoPlayingBeforeFreeSpins = false;

        uiManager.OnAutoPlayStarted();
        RequestSpin();
    }

    internal void StopAutoPlay()
    {
        isAutoPlaying = false;
        autoPlayRemainingRounds = 0;
        wasAutoPlayingBeforeFreeSpins = false;

        uiManager.OnAutoPlayStopped();
    }

    internal bool ShouldResumeAutoPlay()
    {
        return wasAutoPlayingBeforeFreeSpins && (savedAutoPlayTotalRounds == -1 || savedAutoPlayRemainingRounds > 0);
    }

    internal void ResumeAutoPlay()
    {
        if (!ShouldResumeAutoPlay()) return;

        int remaining = savedAutoPlayRemainingRounds;
        int total = savedAutoPlayTotalRounds;
        wasAutoPlayingBeforeFreeSpins = false;

        if (currentState != GameState.Idle) return;

        double totalPay = GetTotalPay();
        if (playerData.balance < totalPay)
        {
            if (popupManager != null) popupManager.ShowInsufficientFundsError();
            return;
        }

        isAutoPlaying = true;
        autoPlayTotalRounds = total;
        autoPlayRemainingRounds = remaining;

        uiManager.OnAutoPlayStarted();
        RequestSpin();
    }

    #endregion

    #region Free Spins

    private void StartFreeSpins(int spins)
    {
        isInFreeSpins = true;
        freeSpinsRemaining = spins;
        freeSpinsUsed = 0;
        totalFreeSpinsAwarded = spins;
        totalFreeSpinWin = 0;
        waitingForFreeSpinStart = true;
        if (richHitsHeaderBar != null)
        {
            richHitsHeaderBar.LockForFreeGames(GetTotalPay());
        }
        AudioManager.Instance?.PlayFreeSpinBg();

        int prevTotal = autoPlayTotalRounds;
        int prevRemaining = autoPlayRemainingRounds;

        if (isAutoPlaying)
        {
            StopAutoPlay();
            wasAutoPlayingBeforeFreeSpins = true;
            savedAutoPlayTotalRounds = prevTotal;
            savedAutoPlayRemainingRounds = (prevTotal != -1) ? (prevRemaining - 1) : -1;
        }

        double triggeringGameWin = lastResult != null
            ? System.Math.Max(0, lastResult.winAmount)
            : 0;
        uiManager.OnFreeSpinsStarted(spins, triggeringGameWin);

        currentState = GameState.Idle;
    }

    internal void StartFirstFreeSpin()
    {
        waitingForFreeSpinStart = false;

        StartCoroutine(DelayBeforeFirstFreeSpin());
    }

    internal void ContinueFreeSpinsAfterRetrigger()
    {
        if (!isInFreeSpins || !waitingForFreeSpinStart) return;

        waitingForFreeSpinStart = false;
        currentState = GameState.Idle;
        StartCoroutine(DelayBeforeFirstFreeSpin());
    }


    private IEnumerator DelayBeforeFirstFreeSpin()
    {
        yield return GetCachedWait(0.5f);
        RequestSpin();
    }

    private IEnumerator DelayBeforeNextFreeSpin()
    {
        yield return GetCachedWait(0.3f);

        // Wait for special win popup if it's still active or pending
        while (waitingForSpecialWin || uiManager.IsSpecialWinActive)
        {
            yield return null;
        }

        RequestSpin();
    }

    private void EndFreeSpins(double totalRoundWin, int totalSpinsUsed)
    {
        isInFreeSpins = false;
        freeSpinsRemaining = 0;
        totalFreeSpinsAwarded = 0;
        if (richHitsHeaderBar != null)
        {
            richHitsHeaderBar.UnlockAfterFreeGames(GetTotalPay());
        }
        AudioManager.Instance?.PlayMainBg();

        uiManager.OnFreeSpinsEnded(totalRoundWin, totalSpinsUsed);

        currentState = GameState.Idle;
    }

    #endregion

    #region Connection Events

    internal void OnDisconnected()
    {
        if (spinCoroutine != null)
        {
            StopCoroutine(spinCoroutine);
            spinCoroutine = null;
        }

        wasAutoPlayingBeforeFreeSpins = false;
        if (isAutoPlaying)
        {
            StopAutoPlay();
        }

        currentState = GameState.Idle;
        // Note: The disconnection popup is shown by SocketIOManager.OnSocketDisconnected()
        // to avoid duplicates. GameManager only cleans up state here.
    }

    internal void ExitGame()
    {
        socketManager.CloseSocket();

    }

    #endregion

    #region Helper Methods

    private List<WinLine> BuildDisplayWinLines(SpinResult result)
    {
        var displayLines = new List<WinLine>();
        if (result == null) return displayLines;

        if (result.winLines != null)
        {
            displayLines.AddRange(result.winLines);
        }

        if (result.richHitsData != null &&
            result.richHitsData.triggered &&
            result.richHitsData.count >= 3 &&
            result.richHitsData.positions != null &&
            result.richHitsData.positions.Count > 0)
        {
            displayLines.Add(new WinLine
            {
                lineId = -1,
                symbolId = gameConfig != null ? gameConfig.richHitsSymbolId : 11,
                positions = result.richHitsData.positions,
                winAmount = result.richHitsData.winInCash,
                winType = "RICH_HITS",
                matchLength = result.richHitsData.count
            });
        }

        return displayLines;
    }

    internal double GetTotalPay()
    {
        int activeLines = gameConfig != null && gameConfig.paylineCount > 0
            ? gameConfig.paylineCount
            : 30;
        return currentBetAmount * activeLines;
    }

    internal bool CanAffordBet()
    {
        double totalPay = GetTotalPay();
        return playerData.balance >= totalPay;
    }

    internal bool IsSpinning()
    {
        return currentState == GameState.Spinning || currentState == GameState.Stopping;
    }

    /// <summary>
    /// Returns true if at least one scatter symbol appears anywhere in the result matrix.
    /// Uses the server-configured Free Games scatter symbol ID (default 9 for sl-lno).
    /// </summary>
    private bool ResultMatrixHasScatter(List<List<int>> matrix)
    {
        if (matrix == null) return false;

        int scatterId = gameConfig != null ? gameConfig.freeGamesSymbolId : 9;

        foreach (var col in matrix)
        {
            if (col == null) continue;
            foreach (int sym in col)
            {
                if (sym == scatterId) return true;
            }
        }

        return false;
    }

    #endregion
}
