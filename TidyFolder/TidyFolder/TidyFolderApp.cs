using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Spectre.Console;
using Spectre.Console.Cli;
using Tools.Lib;

namespace TidyFolder;

public static class TidyFolderApp
{
    public static CommandApp Create(IAnsiConsole? console = null, TextWriter? output = null)
    {
        var services = new ServiceCollection();
        services.AddLogging(configure =>
        {
            configure.AddConsole();
            configure.SetMinimumLevel(LogLevel.Information);
        });
        services.AddSingleton<Func<TextWriter>>(() => output ?? Console.Out);

        var registrar = new ServiceCollectionRegistrar(services);
        var app = new CommandApp(registrar);

        app.Configure(config =>
        {
            config.SetApplicationName("TidyFolder");

            if (console is not null)
            {
                config.ConfigureConsole(console);
            }

            config.AddCommand<Search.Command>("search")
                .WithDescription("Recursively searches a directory tree for files with matching filename stems and extensions.");

            config.AddCommand<Dupes.Command>("dupes")
                .WithDescription("Finds duplicate files across one or more directories based on content checksum.");
        });

        return app;
    }
}
