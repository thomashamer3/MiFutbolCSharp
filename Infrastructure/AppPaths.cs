namespace MiFutbolC.Infrastructure;

public sealed class AppPaths
{
    public AppPaths(string? rootPath = null)
    {
        RootPath = string.IsNullOrWhiteSpace(rootPath)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MiFutbolCSharp")
            : rootPath;
        DataPath = Path.Combine(RootPath, "data");
        ImagesPath = Path.Combine(RootPath, "images");
        BackupsPath = Path.Combine(RootPath, "backups");
        // Thumbnails are disposable (rebuilt from the originals), so they live apart from the user's images.
        MiniaturasPath = Path.Combine(RootPath, "cache", "miniaturas");
        DatabasePath = Path.Combine(DataPath, "mifutbolcsharp.db");
        LogPath = Path.Combine(DataPath, "mifutbolcsharp.log");
    }

    public string RootPath { get; }
    public string DataPath { get; }
    public string ImagesPath { get; }
    public string BackupsPath { get; }
    public string MiniaturasPath { get; }
    public string DatabasePath { get; }
    public string LogPath { get; }

    public void EnsureCreated()
    {
        Directory.CreateDirectory(DataPath);
        Directory.CreateDirectory(ImagesPath);
        Directory.CreateDirectory(BackupsPath);
    }
}