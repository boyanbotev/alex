using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

// Ink choices tagged "#requires: <stat> <op> <number>" stay visible but locked when the campaign stats fail
// the requirement. The UI decides availability so the story can show what the player is unable to do.
// The reason comes from ChoiceLockMessages; an optional "#locked: <text>" tag overrides it for one choice.
public static class ChoiceRequirements
{
    private static readonly Regex Requirement =
        new(@"^\s*requires\s*:\s*([A-Za-z_][A-Za-z0-9_]*)\s*(<=|>=|==|!=|<|>)\s*(-?[0-9]*\.?[0-9]+)\s*$",
            RegexOptions.IgnoreCase);

    private static readonly Regex Override = new(@"^\s*locked\s*:\s*(.+?)\s*$", RegexOptions.IgnoreCase);

    // Returns the reason the choice is locked, or null when it is available.
    // stat looks a stat value up by name; unknown stats count as 0, matching get_score.
    public static string LockReason(IReadOnlyList<string> tags, Func<string, float?> stat, ChoiceLockMessages messages)
    {
        if (tags == null) return null;
        string reason = null, custom = null;
        foreach (string tag in tags)
        {
            if (tag == null) continue;
            Match overridden = Override.Match(tag);
            if (overridden.Success)
            {
                custom = overridden.Groups[1].Value;
                continue;
            }
            if (!tag.TrimStart().StartsWith("requires", StringComparison.OrdinalIgnoreCase)) continue;
            Match match = Requirement.Match(tag);
            if (!match.Success)
                throw new FormatException($"Could not read choice tag '#{tag}'. Use '#requires: stat < 0.5'.");
            string name = match.Groups[1].Value;
            string op = match.Groups[2].Value;
            float threshold = float.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
            float value = stat(name) ?? 0f;
            if (reason != null || Passes(value, op, threshold)) continue;
            bool tooHigh = op is "<" or "<=" || (op is "==" or "!=" && value > threshold);
            reason = messages.Describe(StatLabel(name), tooHigh);
        }
        return reason == null ? null : custom ?? reason;
    }

    private static string StatLabel(string name) =>
        (name.StartsWith("get_", StringComparison.OrdinalIgnoreCase) ? name.Substring(4) : name).Replace('_', ' ');

    private static bool Passes(float value, string op, float threshold) => op switch
    {
        "<" => value < threshold,
        "<=" => value <= threshold,
        ">" => value > threshold,
        ">=" => value >= threshold,
        "==" => Math.Abs(value - threshold) < 0.0001f,
        _ => Math.Abs(value - threshold) >= 0.0001f,
    };
}
