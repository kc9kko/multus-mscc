namespace MSCC.Avalonia.Services;

/// <summary>
/// Relayed SWR fault decisions. The Settings meter box is not an input:
/// a fault forces RX once per latch and opens one popup per latch.
/// </summary>
public static class SwrFaultPolicy
{
    public readonly record struct Latch(bool Latched, bool Announced, bool DialogOpen);

    public readonly record struct ReadingDecision(bool ForceRx, bool Latch, bool LogHold);

    public readonly record struct PopupDecision(bool OpenPopup, bool Announce);

    public static ReadingDecision OnReading(Latch latch, bool fault)
    {
        if (!fault)
            return new ReadingDecision(false, latch.Latched, false);
        if (!latch.Latched)
            return new ReadingDecision(true, true, false);
        return new ReadingDecision(false, true, true);
    }

    public static PopupDecision OnServerFault(Latch latch)
    {
        if (latch.DialogOpen || latch.Announced)
            return new PopupDecision(false, latch.Announced);
        return new PopupDecision(true, true);
    }

    /// <summary>Show the FWD/SWR face when ms-sdr is relaying a meter.</summary>
    public static bool ShowFace(
        bool fromMsSdr,
        bool faultShown,
        bool txRf,
        bool ptt,
        bool tune,
        bool txFromServer)
        => fromMsSdr && (faultShown || txRf || ptt || tune || txFromServer);
}
