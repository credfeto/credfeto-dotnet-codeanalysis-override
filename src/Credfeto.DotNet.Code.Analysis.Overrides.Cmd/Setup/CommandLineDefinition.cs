using System;
using System.CommandLine;
using System.CommandLine.Help;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

namespace Credfeto.DotNet.Code.Analysis.Overrides.Cmd.Setup;

internal static class CommandLineDefinition
{
    public const string ToolName = "code-analysis";

    public static Command CreateRootCommand(IServiceProvider services)
    {
        // RootCommand always takes its name from the executable file, and the help has to show the installed name.
        // Sort order: the order the help lists them in
        Command rootCommand = new(
            name: ToolName,
            description: "Change the state of code analysis rules in a ruleset or global config file"
        )
        {
            CreateUpdateCommand(
                name: Commands.Ruleset,
                description: "Update the rules in a CodeAnalysis.ruleset file",
                services: services,
                update: static (commands, ruleset, changes, cancellationToken) =>
                    commands.UpdateRulesetAsync(
                        ruleset: ruleset,
                        changes: changes,
                        cancellationToken: cancellationToken
                    )
            ),
            CreateUpdateCommand(
                name: Commands.GlobalConfig,
                description: "Update the rules in a .globalconfig file",
                services: services,
                update: static (commands, ruleset, changes, cancellationToken) =>
                    commands.UpdateGlobalConfigAsync(
                        ruleset: ruleset,
                        changes: changes,
                        cancellationToken: cancellationToken
                    )
            ),
            CreateSelfTestCommand(services),
            new Option<bool>(SelfTest.Switch)
            {
                Description =
                    $"Check the tool starts without doing any work (same as the {Commands.SelfTestCommand} command)",
            },
            new HelpOption(),
            new VersionOption(),
        };

        // With no command given, the help is shown rather than an error.
        rootCommand.SetAction(static parsed => new HelpAction().Invoke(parsed));

        return rootCommand;
    }

    private static Command CreateUpdateCommand(
        string name,
        string description,
        IServiceProvider services,
        Func<Commands, string, string, CancellationToken, Task<int>> update
    )
    {
        Option<string> ruleset = new("--ruleset", "-r") { Description = "The file to update", Required = true };
        Option<string> changes = new("--changes", "-c")
        {
            Description = "The JSON file that lists the rule changes",
            Required = true,
        };

        Command command = new(name: name, description: description) { ruleset, changes };

        command.SetAction(
            (parsed, cancellationToken) =>
                update(
                    CreateCommands(services),
                    parsed.GetRequiredValue(ruleset),
                    parsed.GetRequiredValue(changes),
                    cancellationToken
                )
        );

        return command;
    }

    private static Command CreateSelfTestCommand(IServiceProvider services)
    {
        Command command = new(
            name: Commands.SelfTestCommand,
            description: "Check the tool starts without doing any work"
        );

        command.SetAction(_ => CreateCommands(services).RunSelfTest(services));

        return command;
    }

    private static Commands CreateCommands(IServiceProvider services)
    {
        return ActivatorUtilities.CreateInstance<Commands>(services);
    }
}
