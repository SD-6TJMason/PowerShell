using VmWorkstationBackup.Core.Cli;
using VmWorkstationBackup.Core.Hosting;

namespace VmWorkstationBackup.Cli;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var options = CliArgumentParser.Parse(args);
            if (options.ShowHelp || options.Mode == CliMode.Help)
            {
                PrintHelp();
                return 0;
            }

            if (options.Mode == CliMode.Gui)
            {
                Console.Error.WriteLine("The graphical interface is provided by VmWorkstationBackup (WPF). Launch without arguments on Windows, or pass --run for headless mode.");
                return 2;
            }

            return await ApplicationHost.RunHeadlessAsync(options);
        }
        catch (CliParseException ex)
        {
            Console.Error.WriteLine(ex.Message);
            PrintHelp();
            return 1;
        }
    }

    private static void PrintHelp()
    {
        Console.WriteLine("""
            Vm Workstation Backup (CLI)

            Usage:
              VmWorkstationBackup.Cli [--gui]              Open configuration GUI (default on Windows host binary)
              VmWorkstationBackup.Cli --run [--dry-run] [--job <id>] [--pilot]

            Options:
              --gui                Open the configuration GUI (default when no arguments)
              --run                Run enabled backup jobs headlessly
              --dry-run            Pre-flight only; no snapshot or transfer
              --job <id>           Run a single job by id
              --pilot              Pilot mode (extra logging; guardrails TBD)
              --quiet, --no-gui    Force headless run
              -h, --help           Show this help
            """);
    }
}