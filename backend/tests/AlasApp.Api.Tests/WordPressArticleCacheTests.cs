using AlasApp.Application.Abstractions.Services;
using AlasApp.Application.Articles.Models;
using AlasApp.Application.Common;
using AlasApp.Application.Uploads.Models;
using AlasApp.Infrastructure.WordPress;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AlasApp.Api.Tests;

public sealed class WordPressArticleCacheTests
{
    private readonly ManualTimeProvider _time = new();

    [Fact]
    public async Task GetOrAdd_WithinFreshWindow_DoesNotReloadFromWordPress()
    {
        var cache = new WordPressArticleCache(_time);
        var calls = 0;

        var first = await cache.GetOrAddAsync("k", _ => Task.FromResult(++calls), CancellationToken.None);
        _time.Advance(WordPressArticleCache.FreshFor - TimeSpan.FromSeconds(1));
        var second = await cache.GetOrAddAsync("k", _ => Task.FromResult(++calls), CancellationToken.None);

        Assert.Equal(1, first);
        Assert.Equal(1, second);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task GetOrAdd_WhenStale_ReturnsCachedValueAtOnceAndRefreshesInBackground()
    {
        var cache = new WordPressArticleCache(_time);
        await cache.GetOrAddAsync("k", _ => Task.FromResult("old"), CancellationToken.None);
        _time.Advance(WordPressArticleCache.FreshFor + TimeSpan.FromSeconds(1));
        var release = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

        var served = cache.GetOrAddAsync("k", _ => release.Task, CancellationToken.None);

        Assert.True(served.IsCompleted, "a stale read must not wait for WordPress");
        Assert.Equal("old", await served);
        release.SetResult("new");
        await Eventually(async () => await cache.GetOrAddAsync("k", _ => Task.FromResult("unused"), CancellationToken.None) == "new");
    }

    [Fact]
    public async Task GetOrAdd_ConcurrentMisses_LoadFromWordPressOnce()
    {
        var cache = new WordPressArticleCache(_time);
        var calls = 0;
        var release = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<int> Load(CancellationToken _) { Interlocked.Increment(ref calls); return release.Task; }

        var a = cache.GetOrAddAsync("k", Load, CancellationToken.None);
        var b = cache.GetOrAddAsync("k", Load, CancellationToken.None);
        release.SetResult(7);

        var results = await Task.WhenAll(a, b);
        Assert.Equal(new[] { 7, 7 }, results);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task GetOrAdd_PastMaxStaleAndWordPressDown_ServesLastGoodCopy()
    {
        var cache = new WordPressArticleCache(_time);
        await cache.GetOrAddAsync("k", _ => Task.FromResult("good"), CancellationToken.None);
        _time.Advance(WordPressArticleCache.MaxStale + TimeSpan.FromMinutes(1));

        var result = await cache.GetOrAddAsync<string>("k", _ => throw new HttpRequestException("down"), CancellationToken.None);

        Assert.Equal("good", result);
    }

    [Fact]
    public async Task Invalidate_ForcesNextReadToReload()
    {
        var cache = new WordPressArticleCache(_time);
        await cache.GetOrAddAsync("k", _ => Task.FromResult("before"), CancellationToken.None);

        cache.Invalidate();
        var after = await cache.GetOrAddAsync("k", _ => Task.FromResult("after"), CancellationToken.None);

        Assert.Equal("after", after);
    }

    [Fact]
    public async Task CachedService_ListArticles_HitsWordPressOncePerFilter()
    {
        var (service, origin) = BuildService();
        var es = new ArticleListFilter(1, 3, null, null, null, "es");

        await service.ListArticlesAsync(es, CancellationToken.None);
        await service.ListArticlesAsync(es, CancellationToken.None);
        await service.ListArticlesAsync(es with { Lang = "en" }, CancellationToken.None);

        Assert.Equal(2, origin.ListCalls);
    }

    [Fact]
    public async Task CachedService_WritesInvalidateCachedArticles()
    {
        var (service, origin) = BuildService();
        var filter = new ArticleListFilter(1, 3, null, null, null, "es");
        await service.ListArticlesAsync(filter, CancellationToken.None);
        await service.GetBySlugAsync("nota", "es", CancellationToken.None);

        await service.DeleteAsync("nota", CancellationToken.None);
        await service.ListArticlesAsync(filter, CancellationToken.None);
        await service.GetBySlugAsync("nota", "es", CancellationToken.None);

        Assert.Equal(2, origin.ListCalls);
        Assert.Equal(2, origin.SlugCalls);
    }

    private (CachedWordPressService Service, CountingWordPressService Origin) BuildService()
    {
        var origin = new CountingWordPressService();
        var provider = new ServiceCollection()
            .AddKeyedSingleton<IWordPressService>(CachedWordPressService.OriginKey, origin)
            .BuildServiceProvider();
        var service = new CachedWordPressService(new WordPressArticleCache(_time), provider.GetRequiredService<IServiceScopeFactory>());
        return (service, origin);
    }

    private static async Task Eventually(Func<Task<bool>> condition)
    {
        for (var i = 0; i < 100; i++)
        {
            if (await condition()) return;
            await Task.Delay(10);
        }

        Assert.Fail("condition not met within 1s");
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan by) => _now = _now.Add(by);
    }

    private sealed class CountingWordPressService : IWordPressService
    {
        public int ListCalls;
        public int SlugCalls;

        public Task<PagedResult<ArticleSummaryDto>> ListArticlesAsync(ArticleListFilter filter, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref ListCalls);
            return Task.FromResult(new PagedResult<ArticleSummaryDto>([], filter.Page, filter.Limit, 0));
        }

        public Task<ArticleDetailDto?> GetBySlugAsync(string slug, string? lang, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref SlugCalls);
            return Task.FromResult<ArticleDetailDto?>(null);
        }

        public Task<ArticleDetailDto> CreateAsync(ArticleUpsertDto article, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<ArticleDetailDto> UpdateAsync(string slug, ArticleUpsertDto article, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> DeleteAsync(string slug, CancellationToken cancellationToken) => Task.FromResult(true);
        public Task<UploadedMediaDto> UploadMediaAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<string?> FindResultsPdfUrlAsync(string surfScoresCode, CancellationToken cancellationToken) => Task.FromResult<string?>(null);
    }
}
