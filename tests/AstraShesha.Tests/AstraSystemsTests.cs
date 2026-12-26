using AstraShesha.Core;
using Xunit;

namespace AstraShesha.Tests;

public class AstraSystemsTests
{
    private static AstraRegistry LoadRegistry() =>
        AstraRegistry.LoadFromFile(Path.Combine(AppContext.BaseDirectory, "data", "astra_registry.json"));

    [Fact]
    public void RingBufferAndTrieMatchBrahmastraAndExpireOldInputs()
    {
        var registry = LoadRegistry();
        var trie = MantraTrie.FromRegistry(registry);
        var buf = new InputRingBuffer(capacity: 8, windowSeconds: 1.5);

        buf.Push(1, 0.0);
        buf.Push(3, 0.3);
        buf.Push(1, 0.6);

        var match = trie.MatchBestSuffix(buf.SnapshotActive(0.8));
        Assert.NotNull(match);
        Assert.Equal("brahmastra", match!.Id);

        // After > 1.5s, inputs expire cleanly.
        Assert.Empty(buf.SnapshotActive(2.5));
    }

    [Fact]
    public void TrieMatchesBestSuffixAfterMistypedSyllable()
    {
        var registry = LoadRegistry();
        var trie = MantraTrie.FromRegistry(registry);

        var match = trie.MatchBestSuffix(new[] { 4, 2, 2 }); // Mistyped 4 then Varunastra [2, 2]
        Assert.NotNull(match);
        Assert.Equal("varunastra", match!.Id);
    }

    [Fact]
    public void NarayanastraScalesExponentiallyAndDissolvesOnSurrender()
    {
        var bus = new EventBus();
        var hsm = new PlayerHsm(bus);
        var n = new NarayanastraSystem(baseDamage: 10.0, dampingLambda: 4.0);
        n.Activate();

        n.RegisterHostileAction();
        n.RegisterHostileAction();
        n.RegisterHostileAction();
        Assert.Equal(80.0, n.CurrentDamage); // 10 * 2^3

        hsm.TriggerSurrender();
        Assert.True(hsm.IsSurrendered);
        Assert.False(hsm.IsHostile);

        n.OnPlayerSurrender();
        Assert.True(n.IsDissolving);
        Assert.True(n.EvaluateVelocity(100.0, 1.0) < 2.0);
    }

    [Fact]
    public void WorldStabilityDropsOnClashAndRecallCancelsClash()
    {
        var bus = new EventBus();
        var stability = new WorldStabilitySystem(couplingConstant: 0.005, bus);

        double delta = stability.ApplyMahastraClash(80.0, 95.0);
        Assert.Equal(-38.0, delta, precision: 5);
        Assert.Equal(62.0, stability.Stability, precision: 5);
        Assert.True(stability.IsClashActive);

        bus.PublishRecall(new RecallCommand(1.0, "R pressed"));
        Assert.False(stability.IsClashActive);
    }

    [Fact]
    public void BossUtilityAiPicksVarunastraToCounterAgneyastra()
    {
        var registry = LoadRegistry();
        var ai = new BossUtilityAi(registry);
        var choice = ai.ChooseBestAction(
            new[] { "agneyastra", "varunastra", "nagastra" },
            new BossWorldState("agneyastra", 14.0, 0.7, 100.0, false)
        );
        Assert.Equal("varunastra", choice.AstraId);
    }

    [Fact]
    public void AyudhaControllerCyclesAllSevenAndTracksShunyaEnding()
    {
        var registry = LoadRegistry();
        var controller = new AyudhaController(registry, startWithAllAwakened: true);
        Assert.True(controller.AllAwakened);
        Assert.Equal(7, controller.AwakenedCount);

        var first = controller.Active.Id;
        controller.Next();
        Assert.NotEqual(first, controller.Active.Id);
        controller.Prev();
        Assert.Equal(first, controller.Active.Id);

        var story = new StoryState();
        story.RecordShaktiAwakened(7);
        Assert.Equal(EndingType.ShunyaDevisGrace, story.ResolveEnding(false, true));

        story.RecordAstraCast(registry.GetAstra("pashupatastra")!, againstWeakerFoe: true);
        Assert.False(story.CanUnlockShunyaEnding);
    }
}
