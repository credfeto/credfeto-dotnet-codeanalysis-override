using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using Credfeto.DotNet.Code.Analysis.Overrides.Cmd.Constants;
using FunFair.Test.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Xunit;

namespace Credfeto.DotNet.Code.Analysis.Overrides.Cmd.Tests;

public sealed class ProgramTests : IntegrationTestBase
{
    public ProgramTests(ITestOutputHelper output)
        : base(output) { }

    [Fact]
    public void CreateServicesBuildsProviderWithLoggingConfigured()
    {
        // Fully qualified: unqualified "Program" does not resolve to Cmd.Program here.
        using (ServiceProvider services = Credfeto.DotNet.Code.Analysis.Overrides.Cmd.Program.CreateServices())
        {
            ILoggerFactory loggerFactory = services.GetRequiredService<ILoggerFactory>();

            Assert.NotNull(loggerFactory);
        }
    }

    [Theory]
    [InlineData("ruleset", "-r", "-c")]
    [InlineData("ruleset", "--ruleset", "--changes")]
    [InlineData("globalconfig", "-r", "-c")]
    [InlineData("globalconfig", "--ruleset", "--changes")]
    public async Task MainRunsCommandWithEmptyChangesAndLeavesSuccessExitCodeAsync(
        string command,
        string rulesetOption,
        string changesOption
    )
    {
        string changesFile = Path.GetTempFileName();

        try
        {
            await File.WriteAllTextAsync(
                path: changesFile,
                contents: "[]",
                encoding: Encoding.UTF8,
                cancellationToken: this.CancellationToken()
            );

            int exitCode = await RunMainAsync(
                initialExitCode: ExitCodes.Error,
                command,
                rulesetOption,
                "non-existent.file",
                changesOption,
                changesFile
            );

            Assert.Equal(expected: ExitCodes.Success, actual: exitCode);
        }
        finally
        {
            File.Delete(changesFile);
        }
    }

    [Fact]
    public async Task MainWithMissingChangesFileLeavesErrorExitCode()
    {
        int exitCode = await RunMainAsync(
            initialExitCode: ExitCodes.Success,
            "ruleset",
            "-r",
            "non-existent.ruleset",
            "-c",
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json")
        );

        Assert.Equal(expected: ExitCodes.Error, actual: exitCode);
    }

    [Fact]
    public async Task MainWithMissingRequiredOptionLeavesErrorExitCode()
    {
        int exitCode = await RunMainAsync(initialExitCode: ExitCodes.Success, "ruleset", "-r", "non-existent.ruleset");

        Assert.NotEqual(expected: ExitCodes.Success, actual: exitCode);
    }

    [Fact]
    public async Task MainWithUnknownCommandLeavesErrorExitCode()
    {
        int exitCode = await RunMainAsync(initialExitCode: ExitCodes.Success, "not-a-command");

        Assert.Equal(expected: ExitCodes.Error, actual: exitCode);
    }

    [Fact]
    public async Task MainWithHelpSwitchLeavesExitCodeUnchanged()
    {
        int exitCode = await RunMainAsync(initialExitCode: ExitCodes.Success, "--help");

        Assert.Equal(expected: ExitCodes.Success, actual: exitCode);
    }

    [Fact]
    public async Task MainWithNoArgumentsShowsHelpAndLeavesSuccessExitCode()
    {
        int exitCode = await RunMainAsync(initialExitCode: ExitCodes.Error);

        Assert.Equal(expected: ExitCodes.Success, actual: exitCode);
    }

    [Fact]
    public async Task MainWithVersionSwitchLeavesSuccessExitCode()
    {
        int exitCode = await RunMainAsync(initialExitCode: ExitCodes.Error, "--version");

        Assert.Equal(expected: ExitCodes.Success, actual: exitCode);
    }

    [Theory]
    [InlineData("ruleset")]
    [InlineData("globalconfig")]
    public static async Task MainCommandHelpListsShortAliasesAsync(string command)
    {
        string output = await CaptureOutputAsync(command, "--help");

        Assert.Contains(
            expectedSubstring: "-r, --ruleset",
            actualString: output,
            comparisonType: StringComparison.Ordinal
        );
        Assert.Contains(
            expectedSubstring: "-c, --changes",
            actualString: output,
            comparisonType: StringComparison.Ordinal
        );
    }

    [Fact]
    public async Task MainWithSelfTestSwitchLeavesSuccessExitCode()
    {
        int originalExitCode = Environment.ExitCode;

        try
        {
            Environment.ExitCode = ExitCodes.Error;

            await Credfeto.DotNet.Code.Analysis.Overrides.Cmd.Program.Main(["--self-test"]);

            Assert.Equal(expected: ExitCodes.Success, actual: Environment.ExitCode);
        }
        finally
        {
            Environment.ExitCode = originalExitCode;
        }
    }

    [Fact]
    public async Task MainWithSelfTestCommandLeavesSuccessExitCode()
    {
        int originalExitCode = Environment.ExitCode;

        try
        {
            Environment.ExitCode = ExitCodes.Error;

            await Credfeto.DotNet.Code.Analysis.Overrides.Cmd.Program.Main(["self-test"]);

            Assert.Equal(expected: ExitCodes.Success, actual: Environment.ExitCode);
        }
        finally
        {
            Environment.ExitCode = originalExitCode;
        }
    }

    [Fact]
    public async Task MainWithSelfTestSwitchDoesNotRunCommandOrTouchFiles()
    {
        string changesFile = Path.GetTempFileName();
        string rulesetFile = Path.GetTempFileName();
        int originalExitCode = Environment.ExitCode;

        try
        {
            await File.WriteAllTextAsync(
                path: changesFile,
                contents: """[{"ruleSet":"TestAnalyzer","rule":"TEST001","state":"Warning","description":"Test Rule"}]""",
                encoding: Encoding.UTF8,
                cancellationToken: this.CancellationToken()
            );
            await File.WriteAllTextAsync(
                path: rulesetFile,
                contents: """<RuleSet Name="Test" ToolsVersion="16.0"><Rules AnalyzerId="TestAnalyzer"><Rule Id="TEST001" Action="None" /></Rules></RuleSet>""",
                encoding: Encoding.UTF8,
                cancellationToken: this.CancellationToken()
            );
            byte[] before = await File.ReadAllBytesAsync(
                path: rulesetFile,
                cancellationToken: this.CancellationToken()
            );
            Environment.ExitCode = ExitCodes.Error;

            await Credfeto.DotNet.Code.Analysis.Overrides.Cmd.Program.Main([
                "ruleset",
                "-r",
                rulesetFile,
                "-c",
                changesFile,
                "--self-test",
            ]);

            byte[] after = await File.ReadAllBytesAsync(path: rulesetFile, cancellationToken: this.CancellationToken());
            Assert.Equal(expected: ExitCodes.Success, actual: Environment.ExitCode);
            Assert.Equal(expected: before, actual: after);
        }
        finally
        {
            Environment.ExitCode = originalExitCode;
            File.Delete(changesFile);
            File.Delete(rulesetFile);
        }
    }

    [Fact]
    public async Task MainHelpListsSelfTestCommand()
    {
        TextWriter originalOut = Console.Out;
        int originalExitCode = Environment.ExitCode;

        await using (StringWriter output = new())
        {
            try
            {
                Console.SetOut(TextWriter.Synchronized(output));

                await Credfeto.DotNet.Code.Analysis.Overrides.Cmd.Program.Main(["--help"]);
            }
            finally
            {
                Console.SetOut(originalOut);
                Environment.ExitCode = originalExitCode;
            }

            Assert.Contains(
                expectedSubstring: "--self-test",
                actualString: output.ToString(),
                comparisonType: StringComparison.Ordinal
            );
        }
    }

    [Fact]
    public async Task RunGuardedAsyncHandlesThrownExceptionAndSetsErrorExitCode()
    {
        ILoggerFactory loggerFactory = Substitute.For<ILoggerFactory>();
        loggerFactory.CreateLogger(Arg.Any<string>()).Returns(this.GetTypedLogger<ProgramTests>());
        int originalExitCode = Environment.ExitCode;

        try
        {
            Environment.ExitCode = ExitCodes.Success;

            await Credfeto.DotNet.Code.Analysis.Overrides.Cmd.Program.RunGuardedAsync(
                run: () => throw new IOException("Test failure"),
                loggerFactory: loggerFactory
            );

            Assert.Equal(expected: ExitCodes.Error, actual: Environment.ExitCode);
            loggerFactory.Received(1).CreateLogger("Program");
        }
        finally
        {
            Environment.ExitCode = originalExitCode;
        }
    }

    [Theory]
    [InlineData(nameof(FileNotFoundException))]
    [InlineData(nameof(DirectoryNotFoundException))]
    [InlineData(nameof(IOException))]
    [InlineData(nameof(UnauthorizedAccessException))]
    [InlineData(nameof(XmlException))]
    [InlineData(nameof(OperationCanceledException))]
    [InlineData(nameof(InvalidOperationException))]
    public void HandleUnhandledExceptionReturnsErrorExitCode(string exceptionType)
    {
        Exception exception = CreateException(exceptionType);

        int exitCode = Credfeto.DotNet.Code.Analysis.Overrides.Cmd.Program.HandleUnhandledException(
            exception: exception,
            logger: this.GetTypedLogger<ProgramTests>()
        );

        Assert.Equal(expected: ExitCodes.Error, actual: exitCode);
    }

    [Fact]
    public void HandleUnhandledExceptionWithLoggerFactoryCreatesProgramLoggerAndReturnsErrorExitCode()
    {
        ILoggerFactory loggerFactory = Substitute.For<ILoggerFactory>();
        loggerFactory.CreateLogger(Arg.Any<string>()).Returns(this.GetTypedLogger<ProgramTests>());

        int exitCode = Credfeto.DotNet.Code.Analysis.Overrides.Cmd.Program.HandleUnhandledException(
            exception: new InvalidOperationException("Test failure"),
            loggerFactory: loggerFactory
        );

        Assert.Equal(expected: ExitCodes.Error, actual: exitCode);
        loggerFactory.Received(1).CreateLogger("Program");
    }

    private static async Task<string> CaptureOutputAsync(params string[] args)
    {
        TextWriter originalOut = Console.Out;
        int originalExitCode = Environment.ExitCode;

        await using (StringWriter output = new())
        {
            try
            {
                Console.SetOut(TextWriter.Synchronized(output));

                await Credfeto.DotNet.Code.Analysis.Overrides.Cmd.Program.Main(args);
            }
            finally
            {
                Console.SetOut(originalOut);
                Environment.ExitCode = originalExitCode;
            }

            return output.ToString();
        }
    }

    private static async Task<int> RunMainAsync(int initialExitCode, params string[] args)
    {
        int originalExitCode = Environment.ExitCode;

        try
        {
            Environment.ExitCode = initialExitCode;

            await Credfeto.DotNet.Code.Analysis.Overrides.Cmd.Program.Main(args);

            return Environment.ExitCode;
        }
        finally
        {
            Environment.ExitCode = originalExitCode;
        }
    }

    // Exceptions are not xunit-serializable, so the theory is keyed by type name instead.
    private static Exception CreateException(string exceptionType)
    {
        const string message = "Test failure";

        return exceptionType switch
        {
            nameof(FileNotFoundException) => new FileNotFoundException(message),
            nameof(DirectoryNotFoundException) => new DirectoryNotFoundException(message),
            nameof(IOException) => new IOException(message),
            nameof(UnauthorizedAccessException) => new UnauthorizedAccessException(message),
            nameof(XmlException) => new XmlException(message),
            nameof(OperationCanceledException) => new OperationCanceledException(message),
            nameof(InvalidOperationException) => new InvalidOperationException(message),
            _ => throw new ArgumentOutOfRangeException(
                nameof(exceptionType),
                actualValue: exceptionType,
                message: "Unknown exception type"
            ),
        };
    }
}
