using AlasApp.Application.Rankings;
using Xunit;

namespace AlasApp.Api.Tests;

public sealed class RankingScoreCalculatorTests
{
    private static readonly Guid[] Events = Enumerable.Range(1, 9).Select(i => new Guid(i, 0, 0, new byte[8])).ToArray();

    [Fact]
    public void MarksBestResults_AndCountedPointsAddUpToTotal()
    {
        // Fila real del sitio actual: Maximiliano Saenz, 6 de 9 resultados.
        int[] points = [2220, 0, 800, 1440, 3440, 1440, 1830, 1220, 1720];

        var scores = RankingScoreCalculator.MarkCounted(points.Select((p, i) => (Events[i], p)), 6);

        Assert.Equal(points, scores.Select(x => x.Points));
        Assert.Equal([true, false, false, true, true, true, true, false, true], scores.Select(x => x.Counts));
        Assert.Equal(12090, scores.Where(x => x.Counts).Sum(x => x.Points));
    }

    [Fact]
    public void TiedPoints_CountsTheEarlierEventOnly()
    {
        var scores = RankingScoreCalculator.MarkCounted([(Events[0], 500), (Events[1], 500)], 1);

        Assert.Equal([true, false], scores.Select(x => x.Counts));
    }

    [Fact]
    public void ZeroPoints_NeverCount()
    {
        var scores = RankingScoreCalculator.MarkCounted([(Events[0], 0), (Events[1], 300)], 5);

        Assert.Equal([false, true], scores.Select(x => x.Counts));
    }

    [Fact]
    public void RepeatedEvent_CollapsesIntoOneScore_ThatStillAddsUp()
    {
        // El ranking agrupa por nombre y pais: dos homonimos pueden aportar al mismo evento.
        var scores = RankingScoreCalculator.MarkCounted([(Events[0], 400), (Events[0], 100)], 1);

        var score = Assert.Single(scores);
        Assert.Equal((400, true), (score.Points, score.Counts));
    }
}
