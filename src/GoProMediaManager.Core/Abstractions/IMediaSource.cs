using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GoProMediaManager.Core.Models;

namespace GoProMediaManager.Core.Abstractions;

public interface IMediaSource
{
    MediaSourceInfo Info { get; }

    event EventHandler<DeviceConnectionStatus>? StatusChanged;

    Task<IEnumerable<MediaItem>> DiscoverMediaAsync(CancellationToken cancellationToken = default);

    Task<Stream> OpenReadStreamAsync(MediaItem item, CancellationToken cancellationToken = default);

    Task EjectAsync();
}
