using System;
using System.Collections.Generic;
using UnityEngine;

// The wording shown when a story choice is locked by a failed stat check ("#requires: depression < 0.5").
// Edit the asset at Resources/Choice Lock Messages; stats without an entry use the default formats.
[CreateAssetMenu(menuName = "Alex/Choice Lock Messages", fileName = "Choice Lock Messages")]
public sealed class ChoiceLockMessages : ScriptableObject
{
    [Serializable]
    public sealed class StatMessages
    {
        [Tooltip("Stat name as written in the ink tag, e.g. depression.")]
        public string stat;
        [Tooltip("Shown when the stat is above what the choice allows.")]
        public string tooHigh;
        [Tooltip("Shown when the stat is below what the choice needs.")]
        public string tooLow;
    }

    [Tooltip("Colour of the reason shown when hovering a locked choice.")]
    public Color color = new Color32(224, 72, 72, 255);
    [Tooltip("Used for stats without an entry below. {0} is the stat name.")]
    public string defaultTooHigh = "Too much {0}";
    [Tooltip("Used for stats without an entry below. {0} is the stat name.")]
    public string defaultTooLow = "Insufficient {0}";
    public List<StatMessages> stats = new();

    private static ChoiceLockMessages shared;

    public static ChoiceLockMessages Shared
    {
        get
        {
            if (shared != null) return shared;
            shared = Resources.Load<ChoiceLockMessages>("Choice Lock Messages");
            if (shared == null) shared = CreateInstance<ChoiceLockMessages>();
            return shared;
        }
    }

    public string Describe(string stat, bool tooHigh)
    {
        StatMessages entry = stats.Find(s => string.Equals(s.stat, stat, StringComparison.OrdinalIgnoreCase));
        string message = tooHigh ? entry?.tooHigh : entry?.tooLow;
        if (!string.IsNullOrWhiteSpace(message)) return message;
        return string.Format(tooHigh ? defaultTooHigh : defaultTooLow, stat);
    }
}
