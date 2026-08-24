using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GoProMediaManager.Core.Abstractions;
using GoProMediaManager.Core.Models;

namespace GoProMediaManager.Core.Services;

public enum SortField
{
    Date,
    Filename,
    Size,
    Duration
}

public class MediaFilterOptions
{
    public MediaType? TypeFilter { get; set; }
    public string? SearchQuery { get; set; }
    public string? ResolutionFilter { get; set; }
    public double? MinFps { get; set; }
    public DateTimeOffset? StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }
    public SortField SortBy { get; set; } = SortField.Date;
    public bool SortDescending { get; set; } = true;
}

public class MediaDiscoveryService
{
    public async Task<List<MediaItem>> ScanSourceAsync(IMediaSource source, CancellationToken cancellationToken = default)
    {
        var items = await source.DiscoverMediaAsync(cancellationToken);
        return items.ToList();
    }

    public List<MediaItem> FilterAndSort(IEnumerable<MediaItem> items, MediaFilterOptions options)
    {
        var query = items.AsEnumerable();

        if (options.TypeFilter.HasValue && options.TypeFilter.Value != MediaType.Unknown)
        {
            query = query.Where(i => i.Type == options.TypeFilter.Value);
        }

        if (!string.IsNullOrWhiteSpace(options.SearchQuery))
        {
            string search = options.SearchQuery.Trim();
            query = query.Where(i => i.Filename.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                     (i.CameraModel != null && i.CameraModel.Contains(search, StringComparison.OrdinalIgnoreCase)));
        }

        if (!string.IsNullOrWhiteSpace(options.ResolutionFilter))
        {
            query = query.Where(i => i.ResolutionString.Equals(options.ResolutionFilter, StringComparison.OrdinalIgnoreCase));
        }

        if (options.MinFps.HasValue)
        {
            query = query.Where(i => i.FrameRate.HasValue && i.FrameRate.Value >= options.MinFps.Value);
        }

        if (options.StartDate.HasValue)
        {
            query = query.Where(i => i.CreationTime >= options.StartDate.Value);
        }

        if (options.EndDate.HasValue)
        {
            query = query.Where(i => i.CreationTime <= options.EndDate.Value);
        }

        query = options.SortBy switch
        {
            SortField.Filename => options.SortDescending ? query.OrderByDescending(i => i.Filename) : query.OrderBy(i => i.Filename),
            SortField.Size => options.SortDescending ? query.OrderByDescending(i => i.Size) : query.OrderBy(i => i.Size),
            SortField.Duration => options.SortDescending ? query.OrderByDescending(i => i.Duration ?? TimeSpan.Zero) : query.OrderBy(i => i.Duration ?? TimeSpan.Zero),
            _ => options.SortDescending ? query.OrderByDescending(i => i.CreationTime) : query.OrderBy(i => i.CreationTime)
        };

        return query.ToList();
    }
}
