using System.IO.Compression;

namespace DogruTemin.Core.Services;

public static class ArchiveBackupService
{
    public static void Create(string sourceFolder, string destinationZip)
    {
        var source = Path.GetFullPath(sourceFolder).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var destination = Path.GetFullPath(destinationZip);
        if (destination.StartsWith(source, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Yedek, kaynak veri klasörünün içine kaydedilemez.");
        Directory.CreateDirectory(sourceFolder);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            ZipFile.CreateFromDirectory(sourceFolder, temporary, CompressionLevel.Optimal, false);
            using (var archive = ZipFile.OpenRead(temporary))
            {
                foreach (var entry in archive.Entries)
                {
                    using var stream = entry.Open();
                    stream.CopyTo(Stream.Null);
                }
            }
            using (var stream = new FileStream(temporary, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                stream.Flush(flushToDisk: true);
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }
}
