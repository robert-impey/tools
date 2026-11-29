using Spectre.Console.Cli;

namespace TidyFolder.Siblings;

public sealed class Command : AsyncCommand<CommandSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, CommandSettings settings, CancellationToken cancellationToken)
    {
        SearchLogic.SearchDirectory(settings.Directory, settings.LogsDirectory);

        return Task.FromResult(0);
    }
}
