using AlasApp.Domain.Entities;
using AlasApp.Domain.Enums;
using AlasApp.Domain.Exceptions;
using Xunit;

namespace AlasApp.Api.Tests;

public sealed class CompetitorPhotoDomainTests
{
    [Fact]
    public void SetPhoto_StoresTrimmedUrl()
    {
        var c = NewCompetitor();
        c.SetPhoto("  https://x/y.webp ");
        Assert.Equal("https://x/y.webp", c.PhotoUrl);
    }

    [Fact]
    public void SetPhoto_RejectsEmpty() => Assert.Throws<DomainRuleException>(() => NewCompetitor().SetPhoto(" "));

    [Fact]
    public void SetPhoto_RejectsOver500Chars() =>
        Assert.Throws<DomainRuleException>(() => NewCompetitor().SetPhoto("https://x/" + new string('a', 500)));

    [Fact]
    public void ClearPhoto_SetsNull()
    {
        var c = NewCompetitor();
        c.SetPhoto("https://x/y.webp");
        c.ClearPhoto();
        Assert.Null(c.PhotoUrl);
    }

    [Fact]
    public void NewCompetitor_HasNoPhoto() => Assert.Null(NewCompetitor().PhotoUrl);

    private static Competitor NewCompetitor() => Competitor.Create(
        "Ana",
        "Pérez",
        "ana@example.com",
        new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero),
        CompetitorGender.Femenino,
        "Perú",
        string.Empty,
        string.Empty,
        CompetitorPostura.Regular,
        CompetitorShirtSize.M,
        string.Empty,
        string.Empty,
        string.Empty);
}
