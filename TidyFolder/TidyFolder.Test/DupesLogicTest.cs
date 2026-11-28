using Shouldly;
using TidyFolder.Dupes;

namespace TidyFolder.Test;

public class DupesLogicTest : IDisposable
{
    private readonly DirectoryInfo _tempDir = Directory.CreateTempSubdirectory("dupes_test_");

    public void Dispose()
    {
        if (_tempDir.Exists)
        {
            _tempDir.Delete(true);
        }

        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task GroupFilesByChecksumAsync_FindsDuplicates()
    {
        var file1 = Path.Combine(_tempDir.FullName, "file1.txt");
        await File.WriteAllTextAsync(file1, "hello world", TestContext.Current.CancellationToken);

        var file2 = Path.Combine(_tempDir.FullName, "file2.txt");
        await File.WriteAllTextAsync(file2, "hello world", TestContext.Current.CancellationToken);

        var file3 = Path.Combine(_tempDir.FullName, "file3.txt");
        await File.WriteAllTextAsync(file3, "different content", TestContext.Current.CancellationToken);

        var results = await DupesLogic.GroupFilesByChecksumAsync(
            [_tempDir.FullName],
            cancellationToken: TestContext.Current.CancellationToken);

        results.Count.ShouldBe(1);
        var dupes = results.Values.Single();
        dupes.Count.ShouldBe(2);
        dupes.ShouldContain(file1);
        dupes.ShouldContain(file2);
        dupes.ShouldNotContain(file3);
    }

    [Fact]
    public async Task GroupFilesByChecksumAsync_HandlesSubdirectories()
    {
        var file1 = Path.Combine(_tempDir.FullName, "file1.txt");
        await File.WriteAllTextAsync(file1, "hello world", TestContext.Current.CancellationToken);

        var subDir = Path.Combine(_tempDir.FullName, "sub");
        Directory.CreateDirectory(subDir);

        var file2 = Path.Combine(subDir, "file2.txt");
        await File.WriteAllTextAsync(file2, "hello world", TestContext.Current.CancellationToken);

        var results = await DupesLogic.GroupFilesByChecksumAsync(
            [_tempDir.FullName],
            cancellationToken: TestContext.Current.CancellationToken);

        results.Count.ShouldBe(1);
        var dupes = results.Values.Single();
        dupes.Count.ShouldBe(2);
        dupes.ShouldContain(file1);
        dupes.ShouldContain(file2);
    }

    [Fact]
    public async Task GroupFilesByChecksumAsync_IgnoresEmptyDirectories()
    {
        var subDir = Path.Combine(_tempDir.FullName, "sub");
        Directory.CreateDirectory(subDir);

        var results = await DupesLogic.GroupFilesByChecksumAsync(
            [_tempDir.FullName],
            cancellationToken: TestContext.Current.CancellationToken);

        results.ShouldBeEmpty();
    }

    [Fact]
    public async Task GroupFilesByChecksumAsync_DistinguishesSameSizeDifferentContent()
    {
        var file1 = Path.Combine(_tempDir.FullName, "file1.txt");
        await File.WriteAllTextAsync(file1, "abcd", TestContext.Current.CancellationToken);

        var file2 = Path.Combine(_tempDir.FullName, "file2.txt");
        await File.WriteAllTextAsync(file2, "efgh", TestContext.Current.CancellationToken);

        var results = await DupesLogic.GroupFilesByChecksumAsync(
            [_tempDir.FullName],
            cancellationToken: TestContext.Current.CancellationToken);

        results.ShouldBeEmpty();
    }

    [Fact]
    public async Task GroupFilesByChecksumAsync_HandlesMultipleDirectories()
    {
        var dir1 = Path.Combine(_tempDir.FullName, "dir1");
        var dir2 = Path.Combine(_tempDir.FullName, "dir2");
        Directory.CreateDirectory(dir1);
        Directory.CreateDirectory(dir2);

        var file1 = Path.Combine(dir1, "a.txt");
        await File.WriteAllTextAsync(file1, "shared content", TestContext.Current.CancellationToken);

        var file2 = Path.Combine(dir2, "b.txt");
        await File.WriteAllTextAsync(file2, "shared content", TestContext.Current.CancellationToken);

        var results = await DupesLogic.GroupFilesByChecksumAsync(
            [dir1, dir2],
            cancellationToken: TestContext.Current.CancellationToken);

        results.Count.ShouldBe(1);
        var dupes = results.Values.Single();
        dupes.ShouldContain(file1);
        dupes.ShouldContain(file2);
    }

    [Fact]
    public void PrintGroups_WhenEmpty_PrintsNoDuplicateFilesFound()
    {
        using var writer = new StringWriter();
        var empty = new Dictionary<string, List<string>>();

        DupesLogic.PrintGroups(empty, findDupes: false, output: writer);

        writer.ToString().Trim().ShouldBe("No duplicate files found.");
    }

    [Fact]
    public void PrintGroups_DefaultMode_PrintsChecksumHeadersAndSortedPaths()
    {
        using var writer = new StringWriter();
        var groups = new Dictionary<string, List<string>>
        {
            ["bbb"] = ["z.txt", "a.txt"],
            ["aaa"] = ["d.txt", "c.txt"],
        };

        DupesLogic.PrintGroups(groups, findDupes: false, output: writer);

        var lines = writer.ToString()
            .Split(Environment.NewLine, StringSplitOptions.None)
            .ToList();

        lines.ShouldContain("--- Checksum: aaa ---");
        lines.ShouldContain("--- Checksum: bbb ---");

        var aaaIndex = lines.IndexOf("--- Checksum: aaa ---");
        var bbbIndex = lines.IndexOf("--- Checksum: bbb ---");
        aaaIndex.ShouldBeLessThan(bbbIndex);

        lines[aaaIndex + 1].ShouldBe("    c.txt");
        lines[aaaIndex + 2].ShouldBe("    d.txt");
        lines[bbbIndex + 1].ShouldBe("    a.txt");
        lines[bbbIndex + 2].ShouldBe("    z.txt");
    }

    [Fact]
    public void PrintGroups_FindDupesMode_PrintsOnlySubsequentSortedPaths()
    {
        using var writer = new StringWriter();
        var groups = new Dictionary<string, List<string>>
        {
            ["aaa"] = ["c.txt", "a.txt", "b.txt"],
        };

        DupesLogic.PrintGroups(groups, findDupes: true, output: writer);

        var lines = writer.ToString()
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        lines.ShouldBe(["b.txt", "c.txt"]);
    }
}
