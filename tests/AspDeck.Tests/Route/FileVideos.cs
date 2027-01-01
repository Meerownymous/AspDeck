namespace AspDeck.Tests.Route;

/// <summary>
/// Videos in the files of a folder.
/// </summary>
public sealed class FileVideos(string folder) : IVideos
{
    public async Task<Guid> Save(Stream video, CancellationToken cancel = default)
    {
        var id = Guid.NewGuid();
        var unfinished = $"{Path(id)}.unfinished";
        try
        {
            await using (var file = File.Create(unfinished))
                await video.CopyToAsync(file, cancel);
            File.Move(
                unfinished,
                Path(id)
            );
        }
        finally
        {
            File.Delete(unfinished);
        }
        return id;
    }

    public bool Has(Guid id) =>
        File.Exists(Path(id));

    public string Path(Guid id) =>
        System.IO.Path.Combine(folder, $"{id}.mp4");
}
