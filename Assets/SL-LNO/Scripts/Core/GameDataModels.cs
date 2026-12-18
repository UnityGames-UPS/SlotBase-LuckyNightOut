using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

#region Server Communication Models

[Serializable]
public class InitData
{
    public string id = "initData";
    public ServerGameData gameData;
    public ServerFeatures features;
    public ServerUIData uiData;
    public ServerPlayer player;
    public JackpotData jackpotData;
}

[Serializable]
public class JackpotData
{
    public JackpotValues values;//jackpotfeature

}

[Serializable]
public class JackpotValues
{
    public string miniJackpot;
    public string minorJackpot;
    public string majorJackpot;
    public string grandJackpot;
}

[Serializable]
public class JackpotSyncData
{
    public string gameId;
    public JackpotValues values;
}

[Serializable]
public class ServerGameData
{
    public List<List<int>> lines;
    public List<double> bets;
    public int totalLines;
}

[Serializable]
public class ServerFeatures
{
    public MixedPayoutsFeature mixedPayouts;
    public RichHitsJackpotFeature richHitsJackpot;
    public FreeGamesFeature freeGames;
    public WheelBonusFeature wheelBonus;
    public List<PaytableEntry> paytable;
}

[Serializable]
public class MixedPayoutsFeature
{
    public Dictionary<string, double> anyBars;
    public Dictionary<string, double> anySevens;
}

[Serializable]
public class RichHitsJackpotFeature
{
    public bool enabled;
    public Dictionary<string, double> payouts;
}

[Serializable]
public class WheelBonusFeature
{
    public List<int> reels;
    public bool enabled;
    public List<WheelSliceConfig> wheelSlices;
}

[Serializable]
public class WheelSliceConfig
{
    public string type; // "CREDIT" or "RICH_HITS"
    public double value; // Used when type == "CREDIT" (multiplier on init, bet-scaled cash on result)
    public int count;    // Used when type == "RICH_HITS"
}

[Serializable]
public class PaytableEntry
{
    public string winType;
    public string name;
    public double payoutMultiplier;
    public string betMultiplierDescription;
    public List<int> symbolIds;
    public string group;
}

[Serializable]
public class FreeGamesFeature
{
    public bool enabled;
    public List<int> reels;
    public int spinsCount;
    public bool richWildActive;
}

[Serializable]
public class ServerUIData
{
    public PaylineData paylines;
}

[Serializable]
public class PaylineData
{
    public List<ServerSymbolInfo> symbols;
}

[Serializable]
public class ServerSymbolInfo
{
    public int id;
    public string name;
    public List<double> multiplier;
    public string description;
}


[Serializable]
public class ServerPlayer
{
    public double balance;
}

// ============================================================================
// FIXED: Server Response Models - Must match actual server JSON structure
// ============================================================================

[Serializable]
public class ServerSpinResponse
{
    public string id = "ResultData";
    public bool success;
    public List<List<string>> matrix; // Root level matrix sent by server
    public ServerPlayerBalance player;
    public ServerPayload payload;
}

[Serializable]
public class ServerPlayerBalance
{
    public double? balance; // Nullable because server sends null
}

[Serializable]
public class ServerPayload
{
    public double betAmountPerLine;
    public double totalBetAmount;
    public double winAmount;
    public List<ServerLineWin> lineWins;
    public ServerRichHitsWin richHitsWin;
    public ServerWheelBonusPayload wheelBonus;
    public ServerFreeGamesPayload freeGames;
    public double grandTotalWin;
    public double netReturnRatio;
    public bool isRespin;
    public int respinCount;
    public bool isFreeSpinTriggered;
    public bool isFreeSpinActive;
    public int freespinCount;
}

[Serializable]
public class ServerLineWin
{
    public int lineIndex;
    public List<ServerMatrixPosition> matchedPositions;
    public List<int> symbolIds;
    public double basePayout;
    public double winInCredits;
    public double winInCash;
    public string winType;
    public int matchLength;
}

[Serializable]
public class ServerMatrixPosition
{
    public int row;
    public int col;
}

[Serializable]
public class ServerFreeGamesPayload
{
    public bool triggered;
    public bool active;
    public int spinsRemaining;
    public int totalSpins;
    public double totalWinCash;
}

[Serializable]
public class ServerRichHitsWin
{
    public int count;
    public double multiplier;
    public double winInCash;
    public List<ServerMatrixPosition> positions;
}

[Serializable]
public class ServerWheelBonusPayload
{
    public bool triggered;
    public int totalChances;
    public List<WheelSliceConfig> wheelSlices;
    public List<ServerWheelSpinStep> spins;
    public double winInCash;
}

[Serializable]
public class ServerWheelSpinStep
{
    public int sliceIndex;
    public WheelSliceConfig slice;
    public double winInCash;
}

// ============================================================================
// Client-Side Spin Request
// ============================================================================

[Serializable]
public class SpinRequest
{
    public string type = "SPIN";
    public SpinPayload payload;
}

[Serializable]
public class SpinPayload
{
    public int betIndex;
    public int spins = 100;
}

[Serializable]
public class JackpotOpenRequest
{
    public string type = "JACKPOT_OPEN";
    public JackpotOpenPayload payload = new JackpotOpenPayload();
}

[Serializable]
public class JackpotOpenPayload
{
  public string tier;
}


#endregion

#region Game Configuration (Client Side Converted)

[Serializable]
public class GameConfig
{
    public int reelCount = 5;
    public int rowCount = 3;
    public int symbolCount = 12;
    public int paylineCount = 30;
    public List<List<int>> paylines;
    public List<double> availableBets;
    public List<SymbolInfo> symbols;

    public int wildSymbolId = 1;
    public int scatterSymbolId = 9;
    public int freeGamesSymbolId = 9;
    public int wheelBonusSymbolId = 10;
    public int richHitsSymbolId = 11;
    public int initialFreeSpins = 15;

    // sl-lno feature configs
    public FreeGamesFeature freeGamesFeature;
    public WheelBonusFeature wheelBonusFeature;
    public RichHitsJackpotFeature richHitsJackpotFeature;
    public MixedPayoutsFeature mixedPayoutsFeature;
    public List<PaytableEntry> paytable;
}

[Serializable]
public class SymbolInfo
{
    public int id;
    public string name;
    public string description;
    public List<double> multipliers;
    public bool isWild;
    public bool isScatter;
    public int minMatch;
}

#endregion

#region Player & Game State (Client Side)

[Serializable]
public class PlayerData
{
    public double balance;
    public int currentBetIndex;
}

[Serializable]
public class SpinResult
{
    public List<List<int>> resultMatrix;  // Client uses int matrix
    public double betAmountPerLine;
    public double totalBetAmount;
    public double winAmount;
    public double grandTotalWin;
    public double netReturnRatio;
    public bool isRespin;
    public int respinCount;
    public List<WinLine> winLines;
    public PlayerData playerData;
    public FreeSpinData freeSpinData;
    public WheelBonusResultData wheelBonusData;
    public RichHitsResultData richHitsData;
    public int serverSpinsRemaining;
    public bool isFreeSpinActive;
}

[Serializable]
public class WinLine
{
    public int lineId;
    public int symbolId;
    public List<int> symbolIds;
    public List<int> positions;  // Flat list: [row * 5 + col]
    public double winAmount;
    public double winInCredits;
    public string winType;       // STANDARD_MATCH, MIXED_BARS, MIXED_SEVENS
    public int matchLength;
}

[Serializable]
public class FreeSpinData
{
    public bool isTriggered;
    public bool active;
    public bool isCompleted;
    public int spinsAwarded;
    public int remainingSpins;
    public int totalSpins;
    public double totalWinCash;
    public bool isBought;
}

[Serializable]
public class WheelBonusResultData
{
    public bool triggered;
    public int totalChances;
    public List<WheelSliceConfig> wheelSlices;
    public List<WheelSpinStepData> spins;
    public double winInCash;
}

[Serializable]
public class WheelSpinStepData
{
    public int sliceIndex;
    public string sliceType;     // "CREDIT" or "RICH_HITS"
    public double creditValue;
    public int richHitsCount;
    public double winInCash;
}

[Serializable]
public class RichHitsResultData
{
    public bool triggered;
    public int count;
    public double multiplier;
    public double winInCash;
    public List<int> positions;  // Flat list: [row * 5 + col]
}

#endregion

#region Platform Communication

[Serializable]
public class AuthData
{
    public string token;
    public string socketURL;
    public string nameSpace;
}

#endregion

#region Enums

public enum GameState
{
    Initializing,
    Idle,
    Spinning,
    Stopping,
    ShowingWin,
    FreeSpinMode
}

public enum SpinSpeed
{
    Normal,
    Turbo,
    QuickSpin
}

public enum WinPopupType
{
    RegularWin,         // Normal credit win (multiplier < 500x)
    BigWin,             // Big win (multiplier >= 500x)
    FreeSpinTrigger,    // Free spins awarded by Scatter symbols
    FreeSpinComplete,   // All free spins completed
    WheelBonus,         // Wheel Bonus feature win
    RichHitsWin         // Rich Hits scatter jackpot win
}

#endregion

#region Helper Classes for Conversion

/// <summary>
/// Converts server data to client GameConfig
/// </summary>
public static class InitDataConverter
{
    internal static GameConfig ConvertToGameConfig(InitData serverData)
    {
        if (serverData?.gameData == null || serverData.uiData?.paylines?.symbols == null)
        {
            throw new ArgumentException("Initialization payload is missing gameData or uiData.paylines.symbols.");
        }

        int rowCount = 3;
        if (serverData.gameData.lines != null && serverData.gameData.lines.Count > 0)
        {
            rowCount = serverData.gameData.lines
                .Where(line => line != null && line.Count > 0)
                .SelectMany(line => line)
                .DefaultIfEmpty(2)
                .Max() + 1;
        }

        var config = new GameConfig
        {
            reelCount = 5,
            rowCount = rowCount,
            symbolCount = serverData.uiData.paylines.symbols.Count,
            paylineCount = serverData.gameData.totalLines > 0
                ? serverData.gameData.totalLines
                : serverData.gameData.lines?.Count ?? 30,
            paylines = serverData.gameData.lines,
            availableBets = serverData.gameData.bets,
            symbols = new List<SymbolInfo>(),
            initialFreeSpins = serverData.features?.freeGames?.spinsCount > 0
                ? serverData.features.freeGames.spinsCount
                : 15,
            freeGamesFeature = serverData.features?.freeGames,
            wheelBonusFeature = serverData.features?.wheelBonus,
            richHitsJackpotFeature = serverData.features?.richHitsJackpot,
            mixedPayoutsFeature = serverData.features?.mixedPayouts,
            paytable = serverData.features?.paytable
        };

        foreach (var serverSymbol in serverData.uiData.paylines.symbols)
        {
            string symbolName = serverSymbol.name ?? string.Empty;
            string description = serverSymbol.description ?? string.Empty;
            bool isWild = symbolName.IndexOf("wild", StringComparison.OrdinalIgnoreCase) >= 0
                          || description.IndexOf("wild", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isFreeGames = string.Equals(symbolName, "Free_Games", StringComparison.OrdinalIgnoreCase)
                               || description.IndexOf("freeGames", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isWheelBonus = string.Equals(symbolName, "Wheel_Bonus", StringComparison.OrdinalIgnoreCase)
                                || description.IndexOf("wheelBonus", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isRichHits = string.Equals(symbolName, "Rich_Hits", StringComparison.OrdinalIgnoreCase)
                              || description.IndexOf("richHits", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isScatter = symbolName.IndexOf("scatter", StringComparison.OrdinalIgnoreCase) >= 0
                             || description.IndexOf("scatter", StringComparison.OrdinalIgnoreCase) >= 0
                             || isFreeGames
                             || isWheelBonus
                             || isRichHits;
            var reversedMultipliers = serverSymbol.multiplier != null
                ? serverSymbol.multiplier.AsEnumerable().Reverse().ToList()
                : new List<double>();

            var symbolInfo = new SymbolInfo
            {
                id = serverSymbol.id,
                name = symbolName,
                description = serverSymbol.description,
                multipliers = reversedMultipliers,
                isWild = isWild,
                isScatter = isScatter,
                minMatch = reversedMultipliers.Count > 0 ? 6 - reversedMultipliers.Count : 0
            };

            config.symbols.Add(symbolInfo);

            if (isWild) config.wildSymbolId = symbolInfo.id;
            if (isFreeGames)
            {
                config.freeGamesSymbolId = symbolInfo.id;
                config.scatterSymbolId = symbolInfo.id;
            }
            if (isWheelBonus) config.wheelBonusSymbolId = symbolInfo.id;
            if (isRichHits) config.richHitsSymbolId = symbolInfo.id;
        }

        return config;
    }

    internal static PlayerData ConvertToPlayerData(ServerPlayer serverPlayer, int defaultBetIndex = 0)
    {
        return new PlayerData
        {
            balance = serverPlayer.balance,
            currentBetIndex = defaultBetIndex
        };
    }

    /// <summary>
    /// Converts server response to client SpinResult
    /// </summary>
    internal static SpinResult ConvertServerResponseToSpinResult(ServerSpinResponse serverResponse, double currentBalance, GameConfig gameConfig)
    {
        if (serverResponse?.payload == null)
        {
            throw new ArgumentException("Spin response is missing payload data.");
        }

        ServerPayload payload = serverResponse.payload;
        double winAmount = payload.winAmount;
        double grandTotalWin = payload.grandTotalWin > 0 ? payload.grandTotalWin : winAmount;
        double newBalance = serverResponse.player?.balance ?? CalculateNewBalance(currentBalance, grandTotalWin);
        List<List<int>> resultMatrix = ConvertMatrix(serverResponse.matrix, gameConfig);
        List<WinLine> winLines = ConvertWinningLines(payload.lineWins, gameConfig);

        FreeSpinData freeSpinData = ConvertFreeSpinData(payload, gameConfig);
        WheelBonusResultData wheelBonusData = ConvertWheelBonus(payload.wheelBonus);
        RichHitsResultData richHitsData = ConvertRichHitsWin(payload.richHitsWin, gameConfig);

        bool isFreeSpinActive = payload.freeGames != null
            ? payload.freeGames.active
            : payload.isFreeSpinActive;
        int spinsRemaining = payload.freeGames != null
            ? payload.freeGames.spinsRemaining
            : payload.freespinCount;

        return new SpinResult
        {
            resultMatrix = resultMatrix,
            betAmountPerLine = payload.betAmountPerLine,
            totalBetAmount = payload.totalBetAmount,
            winAmount = winAmount,
            grandTotalWin = payload.grandTotalWin > 0 ? payload.grandTotalWin : winAmount,
            netReturnRatio = payload.netReturnRatio,
            isRespin = payload.isRespin,
            respinCount = payload.respinCount,
            winLines = winLines,
            playerData = new PlayerData
            {
                balance = newBalance,
                currentBetIndex = 0
            },
            freeSpinData = freeSpinData,
            wheelBonusData = wheelBonusData,
            richHitsData = richHitsData,
            serverSpinsRemaining = Math.Max(0, spinsRemaining),
            isFreeSpinActive = isFreeSpinActive
        };
    }

    private static List<List<int>> ConvertMatrix(List<List<string>> serverMatrix, GameConfig gameConfig)
    {
        int rowCount = gameConfig != null ? gameConfig.rowCount : 3;

        if (serverMatrix == null || serverMatrix.Count == 0)
        {
            UnityEngine.Debug.LogError("Invalid server matrix: matrix is null or empty");
            return GenerateDefaultMatrix(rowCount);
        }

        int totalRows = serverMatrix.Count;
        int totalCols = serverMatrix[0]?.Count ?? 0;

        var matrix = new List<List<int>>();

        for (int col = 0; col < totalCols; col++)
        {
            var column = new List<int>();
            for (int row = 0; row < totalRows; row++)
            {
                if (serverMatrix[row] == null || col >= serverMatrix[row].Count)
                {
                    UnityEngine.Debug.LogError($"Invalid server data at row {row}, col {col}");
                    column.Add(0);
                    continue;
                }

                string symbolStr = serverMatrix[row][col];
                if (!int.TryParse(symbolStr, out int symbolId))
                {
                    UnityEngine.Debug.LogError($"Failed to parse symbol: {symbolStr}");
                    column.Add(0);
                    continue;
                }

                column.Add(symbolId);
            }
            matrix.Add(column);
        }

        return matrix;
    }

    private static List<List<int>> GenerateDefaultMatrix(int rowCount)
    {
        var matrix = new List<List<int>>();
        for (int col = 0; col < 5; col++)
        {
            var column = new List<int>();
            for (int row = 0; row < rowCount; row++)
            {
                column.Add(0);
            }
            matrix.Add(column);
        }
        return matrix;
    }

    private static List<WinLine> ConvertWinningLines(List<ServerLineWin> serverLineWins, GameConfig gameConfig)
    {
        var winLines = new List<WinLine>();
        if (serverLineWins == null) return winLines;

        int reelCount = gameConfig?.reelCount ?? 5;
        int wildSymbolId = gameConfig?.wildSymbolId ?? 1;

        foreach (var serverLineWin in serverLineWins)
        {
            var flatPositions = new List<int>();
            if (serverLineWin.matchedPositions != null && serverLineWin.matchedPositions.Count > 0)
            {
                foreach (var pos in serverLineWin.matchedPositions)
                {
                    if (pos == null) continue;
                    flatPositions.Add(pos.row * reelCount + pos.col);
                }
            }

            int symbolId = 0;
            if (serverLineWin.symbolIds != null && serverLineWin.symbolIds.Count > 0)
            {
                symbolId = serverLineWin.symbolIds.FirstOrDefault(id => id != wildSymbolId);
                if (symbolId == 0)
                {
                    symbolId = serverLineWin.symbolIds[0];
                }
            }

            winLines.Add(new WinLine
            {
                lineId = serverLineWin.lineIndex,
                symbolId = symbolId,
                symbolIds = serverLineWin.symbolIds,
                positions = flatPositions,
                winAmount = serverLineWin.winInCash,
                winInCredits = serverLineWin.winInCredits,
                winType = serverLineWin.winType,
                matchLength = serverLineWin.matchLength > 0 ? serverLineWin.matchLength : flatPositions.Count
            });
        }

        return winLines;
    }

    private static FreeSpinData ConvertFreeSpinData(ServerPayload payload, GameConfig gameConfig)
    {
        if (payload.freeGames != null)
        {
            var fg = payload.freeGames;
            bool isCompleted = !fg.triggered && !fg.active && fg.spinsRemaining == 0;
            return new FreeSpinData
            {
                isTriggered = fg.triggered,
                active = fg.active,
                isCompleted = isCompleted,
                spinsAwarded = fg.triggered ? (fg.totalSpins > 0 ? fg.totalSpins : (gameConfig?.initialFreeSpins ?? 15)) : 0,
                remainingSpins = Math.Max(0, fg.spinsRemaining),
                totalSpins = fg.totalSpins,
                totalWinCash = fg.totalWinCash,
                isBought = false
            };
        }

        if (payload.isFreeSpinTriggered)
        {
            int awarded = gameConfig?.initialFreeSpins ?? 15;
            return new FreeSpinData
            {
                isTriggered = true,
                active = payload.isFreeSpinActive,
                isCompleted = false,
                spinsAwarded = awarded,
                remainingSpins = Math.Max(0, payload.freespinCount),
                totalSpins = awarded,
                totalWinCash = 0,
                isBought = false
            };
        }

        return null;
    }

    private static WheelBonusResultData ConvertWheelBonus(ServerWheelBonusPayload wheelBonus)
    {
        if (wheelBonus == null || !wheelBonus.triggered) return null;

        var convertedSpins = new List<WheelSpinStepData>();
        if (wheelBonus.spins != null)
        {
            foreach (var step in wheelBonus.spins)
            {
                if (step == null) continue;
                convertedSpins.Add(new WheelSpinStepData
                {
                    sliceIndex = step.sliceIndex,
                    sliceType = step.slice?.type ?? string.Empty,
                    creditValue = step.slice?.value ?? 0d,
                    richHitsCount = step.slice?.count ?? 0,
                    winInCash = step.winInCash
                });
            }
        }

        return new WheelBonusResultData
        {
            triggered = true,
            totalChances = wheelBonus.totalChances,
            wheelSlices = wheelBonus.wheelSlices,
            spins = convertedSpins,
            winInCash = wheelBonus.winInCash
        };
    }

    private static RichHitsResultData ConvertRichHitsWin(ServerRichHitsWin richHitsWin, GameConfig gameConfig)
    {
        if (richHitsWin == null || richHitsWin.count < 3) return null;

        int reelCount = gameConfig?.reelCount ?? 5;
        var flatPositions = new List<int>();
        if (richHitsWin.positions != null)
        {
            foreach (var pos in richHitsWin.positions)
            {
                if (pos == null) continue;
                flatPositions.Add(pos.row * reelCount + pos.col);
            }
        }

        return new RichHitsResultData
        {
            triggered = true,
            count = richHitsWin.count,
            multiplier = richHitsWin.multiplier,
            winInCash = richHitsWin.winInCash,
            positions = flatPositions
        };
    }

    private static double CalculateNewBalance(double currentBalance, double winAmount)
    {
        // Paid spins are deducted optimistically when the spin starts. Free spins
        // have no deduction, so the same fallback is correct for both modes.
        return currentBalance + winAmount;
    }
}

#endregion
