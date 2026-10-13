using System.Text.Json;
using Drona.Core.Application;
using Xunit;

namespace Drona.Core.Tests.Application;

// Roadmap Scenario 35: which background sits behind the marks of a display.
public class BackgroundPolicyTests
{
    // contract: C-LIVE-1
    [Fact]
    public void Every_combination_in_the_shared_vector_resolves_to_the_expected_strategy()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(SharedVectors.Path("background-policy.json")));
        var cases = document.RootElement.GetProperty("cases").EnumerateArray().ToArray();

        Assert.Equal(16, cases.Length);
        foreach (var item in cases)
        {
            var actual = BackgroundPolicy.Resolve(item.GetProperty("frozen").GetBoolean(), item.GetProperty("live").GetBoolean(),
                item.GetProperty("board").GetBoolean(), item.GetProperty("liveAvailable").GetBoolean());

            Assert.Equal(Enum.Parse<BackgroundStrategy>(item.GetProperty("expect").GetString()!), actual);
        }
    }

    // contract: C-LIVE-1
    [Fact]
    public void Live_wins_over_freeze_and_a_board_wins_over_everything()
    {
        Assert.Equal(BackgroundStrategy.Live, BackgroundPolicy.Resolve(frozen: true, live: true, boardOpen: false, liveAvailable: true));
        Assert.Equal(BackgroundStrategy.Board, BackgroundPolicy.Resolve(frozen: true, live: true, boardOpen: true, liveAvailable: true));
    }

    // contract: C-LIVE-3
    [Fact]
    public void An_unavailable_live_source_falls_back_to_the_freeze_setting()
    {
        Assert.Equal(BackgroundStrategy.Frozen, BackgroundPolicy.Resolve(frozen: true, live: true, boardOpen: false, liveAvailable: false));
        Assert.Equal(BackgroundStrategy.Transparent, BackgroundPolicy.Resolve(frozen: false, live: true, boardOpen: false, liveAvailable: false));
    }
}
