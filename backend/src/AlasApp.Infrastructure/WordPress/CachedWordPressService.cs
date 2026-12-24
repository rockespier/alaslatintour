using AlasApp.Application.Abstractions.Services;
using AlasApp.Application.Articles.Models;
using AlasApp.Application.Common;
using AlasApp.Application.Uploads.Models;
using Microsoft.Extensions.DependencyInjection;

namespace AlasApp.Infrastructure.WordPress;

/// <summary>
/// Serves article reads from <see cref="WordPressArticleCache"/> and empties it after every write.
/// Each call to WordPress runs in its own DI scope, because a background refresh outlives the request
/// whose scope (DbContext, typed HttpClient) created it.
/// </summary>
public sealed class CachedWordPressService(WordPressArticleCache cache, IServiceScopeFactory scopes) : IWordPressService
{
    /// <summary>Keyed registration of the real WordPress client that this decorator wraps.</summary>
    public const string OriginKey = "wordpress-origin";

    public Task<PagedResult<ArticleSummaryDto>> ListArticlesAsync(ArticleListFilter filter, CancellationToken cancellationToken) =>
        cache.GetOrAddAsync(
            $"list|{filter.Page}|{filter.Limit}|{filter.Category}|{filter.Featured}|{filter.Search?.Trim().ToLowerInvariant()}|{filter.Lang}",
            ct => WithOrigin(origin => origin.ListArticlesAsync(filter, ct)),
            cancellationToken);

    public Task<ArticleDetailDto?> GetBySlugAsync(string slug, string? lang, CancellationToken cancellationToken) =>
        cache.GetOrAddAsync(
            $"slug|{slug.Trim().ToLowerInvariant()}|{lang}",
            ct => WithOrigin(origin => origin.GetBySlugAsync(slug, lang, ct)),
            cancellationToken);

    public async Task<ArticleDetailDto> CreateAsync(ArticleUpsertDto article, CancellationToken cancellationToken)
    {
        var created = await WithOrigin(origin => origin.CreateAsync(article, cancellationToken));
        cache.Invalidate();
        return created;
    }

    public async Task<ArticleDetailDto> UpdateAsync(string slug, ArticleUpsertDto article, CancellationToken cancellationToken)
    {
        var updated = await WithOrigin(origin => origin.UpdateAsync(slug, article, cancellationToken));
        cache.Invalidate();
        return updated;
    }

    public async Task<bool> DeleteAsync(string slug, CancellationToken cancellationToken)
    {
        var deleted = await WithOrigin(origin => origin.DeleteAsync(slug, cancellationToken));
        cache.Invalidate();
        return deleted;
    }

    public Task<UploadedMediaDto> UploadMediaAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken) =>
        WithOrigin(origin => origin.UploadMediaAsync(content, fileName, contentType, cancellationToken));

    public Task<string?> FindResultsPdfUrlAsync(string surfScoresCode, CancellationToken cancellationToken) =>
        WithOrigin(origin => origin.FindResultsPdfUrlAsync(surfScoresCode, cancellationToken));

    private async Task<T> WithOrigin<T>(Func<IWordPressService, Task<T>> call)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await call(scope.ServiceProvider.GetRequiredKeyedService<IWordPressService>(OriginKey));
    }
}
