using System;
using Ink.Runtime;

// Owns story execution; the scene only renders messages and choices.
public sealed class InterludeConversation
{
    public Story Story { get; }
    private readonly CampaignState campaign;

    public InterludeConversation(string json, CampaignState campaign)
    {
        this.campaign = campaign;
        Story = new Story(json);
        Story.onError += (message, type) =>
        {
            if (type == Ink.ErrorType.Warning) UnityEngine.Debug.LogWarning(message);
            else throw new InvalidOperationException(message);
        };
        CampaignInkBindings.Bind(Story, campaign);
        if (!string.IsNullOrEmpty(campaign.inkState)) Story.state.LoadJson(campaign.inkState);
    }

    public void Advance()
    {
        string speaker = campaign.messages.FindLast(message => !message.outgoing)?.speaker ?? "Contact";
        while (Story.canContinue)
        {
            string line = Story.Continue().Trim();
            if (line.Length == 0) continue;
            bool outgoing = false;
            foreach (string tag in Story.currentTags)
            {
                if (tag.StartsWith("speaker:", StringComparison.OrdinalIgnoreCase))
                    speaker = tag.Substring("speaker:".Length).Trim();
                if (tag.Equals("outgoing", StringComparison.OrdinalIgnoreCase)) outgoing = true;
            }
            campaign.messages.Add(new CampaignMessage { speaker = speaker, text = line, outgoing = outgoing });
        }
        campaign.inkState = Story.state.ToJson();
    }

    public void Choose(int index)
    {
        string reply = Story.currentChoices[index].text;
        Story.ChooseChoiceIndex(index);
        campaign.messages.Add(new CampaignMessage { speaker = "You", text = reply, outgoing = true });
        Advance();
    }
}
