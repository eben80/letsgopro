using GoProMediaManager.Core.Models;

namespace GoProMediaManager.Core.Abstractions;

public interface IMetadataExtractor
{
    void EnrichMetadata(MediaItem item);
}
