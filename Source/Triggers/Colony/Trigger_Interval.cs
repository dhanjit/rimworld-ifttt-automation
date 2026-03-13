using Verse;

namespace RimWorldIFTTT.Triggers
{
    /// <summary>
    /// Pure interval/timer trigger — fires every time it's checked.
    /// Unlike state-based triggers, this is always true. Use with rule cooldown/frequency
    /// to create periodic automation (e.g., "every 2 hours, do X").
    ///
    /// This is more intuitive than hacking Trigger_Variable with "var >= 0".
    /// </summary>
    public class Trigger_Interval : AutomationTrigger
    {
        public override string Label => "Interval (always true)";

        public override string Description =>
            "Always triggers — use with rule check frequency/cooldown for periodic actions.";

        public override bool HasConfig => false;

        public override bool IsTriggered(Map map) => true;
    }
}
