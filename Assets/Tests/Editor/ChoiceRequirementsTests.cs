using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ink.Runtime;
using NUnit.Framework;
using UnityEngine;

public sealed class ChoiceRequirementsTests
{
    private ChoiceLockMessages messages;

    [SetUp]
    public void SetUp()
    {
        messages = ScriptableObject.CreateInstance<ChoiceLockMessages>();
        messages.stats.Add(new ChoiceLockMessages.StatMessages { stat = "depression", tooHigh = "Too depressed" });
    }

    [TearDown]
    public void TearDown() => UnityEngine.Object.DestroyImmediate(messages);

    private string Reason(string tag, float value) =>
        ChoiceRequirements.LockReason(new List<string> { tag }, _ => value, messages);

    [Test]
    public void PassingRequirementLeavesChoiceAvailable() =>
        Assert.That(Reason("requires: depression < 0.5", 0.2f), Is.Null);

    [Test]
    public void StatTooHighUsesConfiguredMessage() =>
        Assert.That(Reason("requires: depression < 0.5", 0.8f), Is.EqualTo("Too depressed"));

    [Test]
    public void StatTooLowFallsBackToDefaultFormat() =>
        Assert.That(Reason("requires: love > 0.2", 0.1f), Is.EqualTo("Insufficient love"));

    [Test]
    public void LockedTagOverridesMessage() =>
        Assert.That(ChoiceRequirements.LockReason(
            new List<string> { "requires: depression < 0.5", "locked: You can't face it" }, _ => 0.9f, messages),
            Is.EqualTo("You can't face it"));

    [TestCase(0.3f, 0.4f, null)]
    [TestCase(0.1f, 0.4f, "Insufficient love")]
    [TestCase(0.3f, 0.8f, "Too depressed")]
    [TestCase(0.1f, 0.8f, "Insufficient love")]
    public void EveryRequirementMustPassAndTheFirstFailureIsShown(float love, float depression, string expected)
    {
        var stats = new Dictionary<string, float> { ["love"] = love, ["depression"] = depression };
        Assert.That(ChoiceRequirements.LockReason(
            new List<string> { "requires: love > 0.2", "requires: depression < 0.5" }, name => stats[name], messages),
            Is.EqualTo(expected));
    }

    [Test]
    public void UntaggedChoiceIsAvailable() =>
        Assert.That(ChoiceRequirements.LockReason(new List<string> { "other" }, _ => 1f, messages), Is.Null);

    [Test]
    public void MalformedRequirementThrows() =>
        Assert.Throws<FormatException>(() => Reason("requires: depression is low", 0f));

    // Fixtures/Locked Choices.ink, compiled with inklecate: tags inside the choice brackets reach the runtime.
    [TestCase(0.8f, 0.5f, new[] { "Too depressed", null, null })]
    [TestCase(0.2f, 0.1f, new[] { null, "Insufficient love", null })]
    public void TaggedInkChoicesAreLockedByStats(float depression, float love, string[] expected)
    {
        var stats = new Dictionary<string, float> { ["depression"] = depression, ["love"] = love };
        var story = new Story(File.ReadAllText("Assets/Tests/Editor/Fixtures/Locked Choices.json"));
        story.ContinueMaximally();

        string[] reasons = story.currentChoices
            .Select(c => ChoiceRequirements.LockReason(c.tags, name => stats.TryGetValue(name, out float v) ? v : null, messages))
            .ToArray();
        Assert.That(reasons, Is.EqualTo(expected));
        Assert.That(story.currentChoices.Select(c => c.text), Is.EqualTo(new[] { "Open", "Talk", "Leave" }));
    }
}
