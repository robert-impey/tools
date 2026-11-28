using Spectre.Console.Cli;

namespace TidyFolder.Dupes;

public sealed class Command(Func<TextWriter> getOutput) : AsyncCommand<CommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        CommandSettings settings,
        CancellationToken cancellationToken)
    {
        var duplicateChecksums = await DupesLogic.GroupFilesByChecksumAsync(
            settings.Directories,
            cancellationToken: cancellationToken);

        DupesLogic.PrintGroups(duplicateChecksums, settings.FindDupes, getOutput());

        return 0;
    }
}
