using System.Globalization;

namespace MSCC.Avalonia.Services;

/// <summary>
/// Once-per-connect startup tune. Pure: no UI, no files, no OS-specific types.
/// The view-model sends 0xB6, 0xB7, and 0xD0 / 0xD1 / 0xDB from the result.
/// </summary>
public static class StartupTune
{
    public const long PersonalitySplitHz = 1_800_000;

    public readonly record struct Request(
        bool Connected,
        bool ModelKnown,
        bool AlreadySent,
        bool Geminus,
        long ActiveFreqHz,
        string? CurrentMode,
        long LastLfFreq,
        long LastHfFreq,
        long DefaultLastLfFreq,
        long DefaultLastHfFreq,
        string? LastLfMode,
        string? LastHfMode);

    public readonly record struct Target(
        bool Send,
        long FrequencyHz,
        string Mode,
        bool Retuned);

    /// <summary>
    /// Geminus: freq &gt;= 1.8 MHz is illegal. Proficio: freq &gt; 0 and &lt; 1.8 MHz is illegal.
    /// Idle 0 is legal for both and must not be sent.
    /// </summary>
    public static bool IsIllegal(bool geminus, long freqHz)
    {
        if (geminus)
            return freqHz >= PersonalitySplitHz;
        return freqHz > 0 && freqHz < PersonalitySplitHz;
    }

    /// <summary>Illegal freq becomes LAST_LF / LAST_HF, or the ship default when that store is empty.</summary>
    public static long LegalFrequency(
        bool geminus,
        long freqHz,
        long lastLfFreq,
        long lastHfFreq,
        long defaultLastLfFreq,
        long defaultLastHfFreq)
    {
        if (!IsIllegal(geminus, freqHz))
            return freqHz;
        long stored = geminus ? lastLfFreq : lastHfFreq;
        long fallback = geminus ? defaultLastLfFreq : defaultLastHfFreq;
        return stored > 0 ? stored : fallback;
    }

    /// <summary>
    /// Send once when connected, the FW model is known, and the active VFO is &gt; 0.
    /// A legal frequency is kept. <paramref name="request"/> AlreadySent blocks a repeat.
    /// </summary>
    public static Target Resolve(Request request)
    {
        if (!request.Connected || !request.ModelKnown || request.AlreadySent || request.ActiveFreqHz <= 0)
            return new Target(false, 0, "", false);

        long freq = LegalFrequency(
            request.Geminus,
            request.ActiveFreqHz,
            request.LastLfFreq,
            request.LastHfFreq,
            request.DefaultLastLfFreq,
            request.DefaultLastHfFreq);
        bool retuned = freq != request.ActiveFreqHz;
        string mode = (request.CurrentMode ?? "").Trim();
        if (retuned)
        {
            string personality = (request.Geminus ? request.LastLfMode : request.LastHfMode) ?? "";
            personality = personality.Trim();
            if (personality.Length > 0)
                mode = personality;
        }

        if (mode.Length == 0)
            mode = "USB";

        return new Target(true, freq, mode, retuned);
    }

    /// <summary>Same rule as SelectBandAsync: send filters only when a stored index exists.</summary>
    public static bool HasStoredFilters(int lowCut, int highCut, int cwFilter) =>
        lowCut >= 0 || highCut >= 0 || cwFilter >= 0;

    public static (int Low, int High, int Cw) FilterIndices(
        int lastLow, int lastHigh, int lastCw,
        int currentLow, int currentHigh, int currentCw)
    {
        int lo = lastLow >= 0 ? lastLow : currentLow;
        int hi = lastHigh >= 0 ? lastHigh : currentHigh;
        int cw = lastCw >= 0 ? lastCw : currentCw;
        return (lo, hi, cw);
    }

    public static string LogLine(long frequencyHz, string mode) =>
        "Startup tune sent: " + frequencyHz.ToString(CultureInfo.InvariantCulture) + " " + mode + " (connect)";

    public readonly record struct ConnectFlags(bool StartupTuneSent, bool ModelKnown, bool IllegalEpisodeSent);

    public readonly record struct IllegalCorrection(bool SendBand, string? BandKey, ConnectFlags Next);

    /// <summary>
    /// Band key the band buttons already take (2200, 630, 160, …).
    /// Same ranges as the band-name table. Null when the Hz is outside those segments.
    /// </summary>
    public static string? BandKeyForFrequency(long hz) => hz switch
    {
        >= 135_000 and < 138_000 => "2200",
        >= 470_000 and < 480_000 => "630",
        >= 1_800_000 and < 2_000_000 => "160",
        >= 3_500_000 and < 4_000_000 => "80",
        >= 5_000_000 and < 5_500_000 => "60",
        >= 7_000_000 and < 7_300_000 => "40",
        >= 10_100_000 and < 10_150_000 => "30",
        >= 14_000_000 and < 14_350_000 => "20",
        >= 18_068_000 and < 18_168_000 => "17",
        >= 21_000_000 and < 21_450_000 => "15",
        >= 24_890_000 and < 24_990_000 => "12",
        >= 28_000_000 and < 29_700_000 => "10",
        _ => null
    };

    /// <summary>
    /// After the startup tune has been sent, an illegal report asks for one SelectBandAsync
    /// of the legal target's band. A later illegal report in that episode does not.
    /// A legal report clears the episode. Before the startup tune, this sends nothing.
    /// </summary>
    public static IllegalCorrection OnReportedFrequency(
        ConnectFlags flags,
        bool geminus,
        long reportedHz,
        long legalTargetHz)
    {
        if (!flags.StartupTuneSent)
            return new IllegalCorrection(false, null, flags);

        if (!IsIllegal(geminus, reportedHz))
            return new IllegalCorrection(false, null, flags with { IllegalEpisodeSent = false });

        if (flags.IllegalEpisodeSent)
            return new IllegalCorrection(false, null, flags);

        string? key = BandKeyForFrequency(legalTargetHz);
        if (key == null)
            return new IllegalCorrection(false, null, flags);

        return new IllegalCorrection(true, key, flags with { IllegalEpisodeSent = true });
    }
}
