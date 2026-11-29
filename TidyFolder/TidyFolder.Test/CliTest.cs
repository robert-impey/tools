using Shouldly;
using Spectre.Console;

namespace TidyFolder.Test;

public class CliTest : IDisposable
{
    private readonly DirectoryInfo _tempDir = Directory.CreateTempSubdirectory("dupes_cli_test_");

    public void Dispose()
    {
        if (_tempDir.Exists)
        {
            _tempDir.Delete(true);
        }

        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task DupesCommand_WithFileArgument_FailsValidation()
    {
        var filePath = Path.Combine(_tempDir.FullName, "not_a_directory.txt");
        await File.WriteAllTextAsync(filePath, "hello", TestContext.Current.CancellationToken);

        var (exitCode, consoleOutput, _) = await RunCliAsync("dupes", filePath);

        exitCode.ShouldNotBe(0);
        var normalizedOutput = string.Join(' ', consoleOutput.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        normalizedOutput.ShouldContain("does not exist");
    }

    [Fact]
    public async Task DupesCommand_WithNoDirectories_FailsWithError()
    {
        var (exitCode, consoleOutput, _) = await RunCliAsync("dupes");
        exitCode.ShouldNotBe(0);
        consoleOutput.ShouldContain("directories");
    }

    [Fact]
    public async Task DupesCommand_Help_PrintsUsage()
    {
        var (exitCode, consoleOutput, _) = await RunCliAsync("dupes", "--help");

        exitCode.ShouldBe(0);
        consoleOutput.ShouldContain("USAGE:");
    }

    [Fact]
    public async Task SiblingsCommand_Help_PrintsUsage()
    {
        var (exitCode, consoleOutput, _) = await RunCliAsync("siblings", "--help");

        exitCode.ShouldBe(0);
        consoleOutput.ShouldContain("USAGE:");
        consoleOutput.ShouldContain("siblings");
    }

    [Fact]
    public async Task DupesCommand_DefaultMode_PrintsDuplicateGroups()
    {
        var file1 = Path.Combine(_tempDir.FullName, "a.txt");
        var file2 = Path.Combine(_tempDir.FullName, "b.txt");
        await File.WriteAllTextAsync(file1, "duplicate data", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(file2, "duplicate data", TestContext.Current.CancellationToken);

        var (exitCode, _, commandOutput) = await RunCliAsync("dupes", _tempDir.FullName);

        exitCode.ShouldBe(0);
        commandOutput.ShouldContain("# Checksum:");
        commandOutput.ShouldContain(file1);
        commandOutput.ShouldContain(file2);
    }

    [Fact]
    public async Task DupesCommand_WithMultipleDirectories_FindsDuplicatesAcrossDirectories()
    {
        var dir1 = Path.Combine(_tempDir.FullName, "dir1");
        var dir2 = Path.Combine(_tempDir.FullName, "dir2");
        Directory.CreateDirectory(dir1);
        Directory.CreateDirectory(dir2);

        var file1 = Path.Combine(dir1, "a.txt");
        var file2 = Path.Combine(dir2, "b.txt");
        await File.WriteAllTextAsync(file1, "duplicate data", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(file2, "duplicate data", TestContext.Current.CancellationToken);

        var (exitCode, _, commandOutput) = await RunCliAsync("dupes", dir1, dir2);

        exitCode.ShouldBe(0);
        commandOutput.ShouldContain(file1);
        commandOutput.ShouldContain(file2);
    }

    private static async Task<(int ExitCode, string ConsoleOutput, string CommandOutput)> RunCliAsync(params string[] args)
    {
        using var consoleWriter = new StringWriter();
        using var commandWriter = new StringWriter();

        var ansiConsole = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Out = new AnsiConsoleOutput(consoleWriter),
        });

        var app = TidyFolderApp.Create(ansiConsole, commandWriter);
        var exitCode = await app.RunAsync(args);

        return (exitCode, consoleWriter.ToString(), commandWriter.ToString());
    }
}
