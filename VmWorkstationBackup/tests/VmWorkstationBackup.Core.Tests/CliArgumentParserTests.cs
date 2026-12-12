using VmWorkstationBackup.Core.Cli;

namespace VmWorkstationBackup.Core.Tests;

public class CliArgumentParserTests
{
    [Fact]
    public void Empty_args_default_to_gui()
    {
        var options = CliArgumentParser.Parse(Array.Empty<string>());
        Assert.Equal(CliMode.Gui, options.Mode);
    }

    [Fact]
    public void Run_and_dry_run_sets_headless_dry_mode()
    {
        var options = CliArgumentParser.Parse(new[] { "--run", "--dry-run" });
        Assert.Equal(CliMode.Run, options.Mode);
        Assert.True(options.DryRun);
    }

    [Fact]
    public void Job_requires_value()
    {
        Assert.Throws<CliParseException>(() => CliArgumentParser.Parse(new[] { "--run", "--job" }));
    }

    [Fact]
    public void No_gui_forces_run_mode()
    {
        var options = CliArgumentParser.Parse(new[] { "--no-gui" });
        Assert.Equal(CliMode.Run, options.Mode);
    }

    [Fact]
    public void Parses_job_id()
    {
        var options = CliArgumentParser.Parse(new[] { "--run", "--job", "job-demo" });
        Assert.Equal("job-demo", options.JobId);
    }
}