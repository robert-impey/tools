using System.ComponentModel;
using Spectre.Console;
using Spectre.Console.Cli;

namespace TidyFolder.Dupes;

public class CommandSettings : Spectre.Console.Cli.CommandSettings
{
    [CommandOption("-d|--dupes")]
    [Description("Suppress headers and print only duplicate file paths (keeping the first alphabetically in each group)")]
    public bool FindDupes { get; init; }

    [CommandArgument(0, "<directories>")]
    [Description("One or more directories to search recursively for duplicate files")]
    public string[] Directories { get; init; } = [];

    public override ValidationResult Validate()
    {
        if (Directories is null || Directories.Length == 0)
            return ValidationResult.Error("At least one directory is required.");

        foreach (var dir in Directories)
        {
            if (string.IsNullOrWhiteSpace(dir))
                return ValidationResult.Error("Directory path cannot be empty.");

            if (!Directory.Exists(dir))
                return ValidationResult.Error($"Directory '{dir}' does not exist.");
        }

        return ValidationResult.Success();
    }
}
