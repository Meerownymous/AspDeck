namespace AspDeck.Tests.Route;

/// <summary>
/// Videos of an app.
/// </summary>
public interface IVideos
{
    /// <summary>
    /// Stores a video and returns its id.
    /// </summary>
    Task<Guid> Save(Stream video, CancellationToken cancel = default);

    /// <summary>
    /// Whether there is a video with this id.
    /// </summary>
    bool Has(Guid id);

    /// <summary>
    /// Path of the file with this video.
    /// </summary>
    string Path(Guid id);
}
