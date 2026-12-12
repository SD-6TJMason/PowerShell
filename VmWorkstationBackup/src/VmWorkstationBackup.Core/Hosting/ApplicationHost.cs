using VmWorkstationBackup.Core.Cli;
using VmWorkstationBackup.Core.Orchestration;

namespace VmWorkstationBackup.Core.Hosting;

public static class ApplicationHost
{
    public static async Task<int> RunHeadlessAsync(CliOptions options)
    {
        var orchestrator = new BackupOrchestrator();
        var results = await orchestrator.RunAsync(new BackupRunOptions
        {
            DryRun = options.DryRun,
            Pilot = options.Pilot,
            JobId = options.JobId
        });

        var exit = 0;
        foreach (var result in results)
        {
            Console.WriteLine(result.Message);
            foreach (var line in result.LogLines)
            {
                Console.WriteLine(line);
            }

            if (!result.Succeeded)
            {
                exit = 1;
            }
        }

        return exit;
    }
}