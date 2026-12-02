using System;
using Ink.Runtime;

// The campaign functions every story can call: flags, relations and previous-level scores.
public static class CampaignInkBindings
{
    public static void Bind(Story story, CampaignState campaign)
    {
        story.BindExternalFunction("get_flag", (string key) => campaign.GetFlag(key), true);
        story.BindExternalFunction("set_flag", (string key, bool value) => campaign.SetFlag(key, value));
        story.BindExternalFunction("set_relation", (string a, string b, string value) =>
        {
            if (!Enum.TryParse(value, true, out DiplomaticRelation relation) || !Enum.IsDefined(typeof(DiplomaticRelation), relation))
                throw new ArgumentException($"Unknown diplomatic relation '{value}'. Use peace, war or allied.");
            campaign.SetRelation(a, b, relation);
        });
        story.BindExternalFunction("get_score", (string key) => campaign.scores.Find(s => s.key == key)?.value ?? 0f, true);
        foreach (var score in campaign.scores)
        {
            float value = score.value;
            story.BindExternalFunction(score.key, () => value, true);
        }
    }
}
