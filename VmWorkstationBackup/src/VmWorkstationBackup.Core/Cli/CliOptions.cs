namespace VmWorkstationBackup.Core.Cli;

public sealed record CliOptions
{
    public CliMode Mode { get; init; } = CliMode.Gui;

    public bool DryRun { get; init; }

    public bool Pilot { get; init; }

    public string? JobId { get; init; }

    public bool ShowHelp { get; init; }
}

public enum CliMode
{
    Gui,
    Run,
    Help
}

public static class CliArgumentParser
{
    public static CliOptions Parse(IReadOnlyList<string> args)
    {
        if (args.Count == 0)
        {
            return new CliOptions { Mode = CliMode.Gui };
        }

        var dryRun = false;
        var pilot = false;
        string? jobId = null;
        var mode = CliMode.Gui;
        var forceHeadless = false;

        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            switch (arg)
            {
                case "--help":
                case "-h":
                case "/?":
                    return new CliOptions { ShowHelp = true, Mode = CliMode.Help };
                case "--gui":
                    mode = CliMode.Gui;
                    break;
                case "--run":
                    mode = CliMode.Run;
                    forceHeadless = true;
                    break;
                case "--dry-run":
                    dryRun = true;
                    break;
                case "--pilot":
                    pilot = true;
                    break;
                case "--job":
                    if (i + 1 >= args.Count || args[i + 1].StartsWith('-'))
                    {
                        throw new CliParseException("--job requires a job id value.");
                    }

                    jobId = args[++i];
                    break;
                case "--quiet":
                case "--non-interactive":
                case "--no-gui":
                    forceHeadless = true;
                    mode = CliMode.Run;
                    break;
                default:
                    throw new CliParseException($"Unrecognised argument '{arg}'.");
            }
        }

        if (dryRun)
        {
            mode = CliMode.Run;
        }

        if (forceHeadless && mode == CliMode.Gui && !dryRun)
        {
            mode = CliMode.Run;
        }

        return new CliOptions
        {
            Mode = mode,
            DryRun = dryRun,
            Pilot = pilot,
            JobId = jobId
        };
    }
}

public sealed class CliParseException : Exception
{
    public CliParseException(string message) : base(message)
    {
    }
}