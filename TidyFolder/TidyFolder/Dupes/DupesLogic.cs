using System.Security.Cryptography;

namespace TidyFolder.Dupes;

public static class DupesLogic
{
    /// <summary>
    /// Groups files found within specified directories that are duplicates based on their SHA-256 content checksum.
    /// </summary>
    public static async Task<Dictionary<string, List<string>>> GroupFilesByChecksumAsync(
        IEnumerable<string> directories,
        TextWriter? errorOutput = null,
        CancellationToken cancellationToken = default)
    {
        errorOutput ??= Console.Error;

        var fileSizes = new Dictionary<long, List<string>>();

        // 1. Traverse directories and group paths by byte size.
        foreach (var dir in directories)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (Directory.Exists(dir))
            {
                WalkDirectory(dir, fileSizes, errorOutput, cancellationToken);
            }
        }

        var duplicateChecksums = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        // 2. Only compute SHA-256 checksums for sizes shared by multiple files.
        foreach (var (_, paths) in fileSizes.OrderBy(entry => entry.Key))
        {
            if (paths.Count <= 1)
                continue;

            var checksums = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            foreach (var path in paths)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    await using var stream = new FileStream(
                        path,
                        FileMode.Open,
                        FileAccess.Read,
                        FileShare.Read,
                        bufferSize: 81920,
                        useAsync: true);

                    var hashBytes = await SHA256.HashDataAsync(stream, cancellationToken);
                    var checksum = Convert.ToHexStringLower(hashBytes);

                    if (!checksums.TryGetValue(checksum, out var group))
                    {
                        group = [];
                        checksums[checksum] = group;
                    }

                    group.Add(path);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    await errorOutput.WriteLineAsync($"Warning: Could not process file {path}: {ex.Message}");
                }
            }

            foreach (var (checksum, group) in checksums)
            {
                if (group.Count > 1)
                {
                    duplicateChecksums[checksum] = group;
                }
            }
        }

        return duplicateChecksums;
    }

    /// <summary>
    /// Prints duplicate file groups either grouped under checksum headers or as duplicate-only paths.
    /// </summary>
    public static void PrintGroups(
        IReadOnlyDictionary<string, List<string>> duplicateChecksums,
        bool findDupes,
        TextWriter? output = null)
    {
        output ??= Console.Out;

        if (duplicateChecksums.Count == 0)
        {
            output.WriteLine("No duplicate files found.");
            return;
        }

        foreach (var (checksum, paths) in duplicateChecksums.OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            var sortedPaths = paths.OrderBy(p => p, StringComparer.Ordinal);

            if (findDupes)
            {
                foreach (var path in sortedPaths.Skip(1))
                {
                    output.WriteLine(path);
                }
            }
            else
            {
                output.WriteLine();
                output.WriteLine($"--- Checksum: {checksum} ---");

                foreach (var path in sortedPaths)
                {
                    output.WriteLine($"    {path}");
                }
            }
        }
    }

    private static void WalkDirectory(
        string dir,
        Dictionary<long, List<string>> fileSizes,
        TextWriter errorOutput,
        CancellationToken cancellationToken)
    {
        try
        {
            foreach (var filePath in Directory.EnumerateFiles(dir))
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    var fileSize = new FileInfo(filePath).Length;
                    if (!fileSizes.TryGetValue(fileSize, out var paths))
                    {
                        paths = [];
                        fileSizes[fileSize] = paths;
                    }

                    paths.Add(filePath);
                }
                catch (Exception ex)
                {
                    errorOutput.WriteLine($"Warning: Could not get size for {filePath}: {ex.Message}");
                }
            }

            foreach (var subDir in Directory.EnumerateDirectories(dir))
            {
                cancellationToken.ThrowIfCancellationRequested();
                WalkDirectory(subDir, fileSizes, errorOutput, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            errorOutput.WriteLine($"Warning: Could not list directory {dir}: {ex.Message}");
        }
    }
}
