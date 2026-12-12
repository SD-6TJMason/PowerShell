namespace VmWorkstationBackup.Gui;

internal static class CliHelp
{
    public static void Write()
    {
        Console.WriteLine("""
            Vm Workstation Backup

            Usage:
              VmWorkstationBackup                  Open configuration GUI (default)
              VmWorkstationBackup --gui            Same as default
              VmWorkstationBackup --run [--dry-run] [--job <id>] [--pilot]

            Scheduled tasks should invoke:
              VmWorkstationBackup --run --job <job-id>
            """);
    }
}