using VmWorkstationBackup.Core.Config;
using VmWorkstationBackup.Core.Config.Models;

namespace VmWorkstationBackup.Core.Orchestration;

public sealed class BackupOrchestrator
{
    private readonly ConfigStore _configStore;
    private readonly ConfigValidator _validator;
    private readonly IVmBackupJob _jobRunner;

    public BackupOrchestrator(ConfigStore? configStore = null, IVmBackupJob? jobRunner = null)
    {
        _configStore = configStore ?? new ConfigStore();
        _validator = new ConfigValidator();
        _jobRunner = jobRunner ?? new StubVmBackupJob();
    }

    public async Task<IReadOnlyList<BackupJobResult>> RunAsync(
        BackupRunOptions options,
        CancellationToken cancellationToken = default)
    {
        var bundle = _configStore.Load();
        var validation = _validator.Validate(bundle);
        if (!validation.IsValid)
        {
            return new[]
            {
                new BackupJobResult
                {
                    Succeeded = false,
                    Message = "Configuration validation failed: " + string.Join("; ", validation.Errors)
                }
            };
        }

        var jobs = bundle.Jobs.Where(j => j.Enabled).ToList();
        if (!string.IsNullOrWhiteSpace(options.JobId))
        {
            jobs = jobs.Where(j => string.Equals(j.Id, options.JobId, StringComparison.OrdinalIgnoreCase)).ToList();
            if (jobs.Count == 0)
            {
                return new[]
                {
                    new BackupJobResult { Succeeded = false, Message = $"No enabled job found with id '{options.JobId}'." }
                };
            }
        }

        var mode = options.DryRun ? BackupRunMode.DryRun : options.Pilot ? BackupRunMode.Pilot : BackupRunMode.Normal;
        var results = new List<BackupJobResult>();
        foreach (var job in jobs)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var source = bundle.Sources.FirstOrDefault(s => s.Id == job.SourceId);
            var targets = bundle.Targets.Where(t => job.TargetIds.Contains(t.Id, StringComparer.OrdinalIgnoreCase)).ToList();
            var context = new BackupJobContext
            {
                Job = job,
                Source = source,
                Targets = targets,
                Settings = bundle.Settings,
                Mode = mode
            };
            results.Add(await _jobRunner.ExecuteAsync(context, cancellationToken));
        }

        return results;
    }
}

public sealed class BackupRunOptions
{
    public bool DryRun { get; set; }

    public bool Pilot { get; set; }

    public string? JobId { get; set; }
}