using VmWorkstationBackup.Core.Config.Models;

namespace VmWorkstationBackup.Core.Config;

public sealed class ConfigValidationResult
{
    public bool IsValid => Errors.Count == 0;

    public List<string> Errors { get; } = new();

    public void Add(string message) => Errors.Add(message);
}

public sealed class ConfigValidator
{
    public ConfigValidationResult Validate(BackupConfigurationBundle bundle)
    {
        var result = new ConfigValidationResult();

        if (bundle.Settings.SchemaVersion is < 1 or > SchemaVersion.Current)
        {
            result.Add($"Unsupported settings schema version {bundle.Settings.SchemaVersion}; expected 1–{SchemaVersion.Current}.");
        }

        if (bundle.Settings.ConcurrentJobLimit < 1 || bundle.Settings.ConcurrentJobLimit > 16)
        {
            result.Add("Concurrent job limit must be between 1 and 16.");
        }

        if (bundle.Settings.PreflightFreeSpacePercentThreshold is < 0 or > 90)
        {
            result.Add("Pre-flight free space threshold must be between 0 and 90 percent.");
        }

        var jobIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var job in bundle.Jobs)
        {
            if (string.IsNullOrWhiteSpace(job.Id))
            {
                result.Add("A job is missing an id.");
                continue;
            }

            if (!jobIds.Add(job.Id))
            {
                result.Add($"Duplicate job id '{job.Id}'.");
            }

            if (job.Enabled && job.Schedule is null)
            {
                result.Add($"Job '{job.Id}' is enabled but has no schedule.");
            }

            if (job.Schedule is not null)
            {
                ValidateSchedule(job.Id, job.Schedule, result);
            }
        }

        foreach (var source in bundle.Sources)
        {
            if (string.IsNullOrWhiteSpace(source.Id))
            {
                result.Add("A source is missing an id.");
            }
        }

        foreach (var target in bundle.Targets)
        {
            if (string.IsNullOrWhiteSpace(target.Id))
            {
                result.Add("A target is missing an id.");
            }

            if (target.Type != DestinationType.Local && string.IsNullOrWhiteSpace(target.CredentialAlias)
                && target.Type is DestinationType.Smb or DestinationType.S3 or DestinationType.WebDav
                    or DestinationType.Ftp or DestinationType.Sftp or DestinationType.Rest)
            {
                result.Add($"Target '{target.Id}' requires a credential alias for type {target.Type}.");
            }
        }

        var aliasSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in bundle.Credentials.Aliases)
        {
            if (string.IsNullOrWhiteSpace(entry.Alias))
            {
                result.Add("A credential alias entry has no alias name.");
                continue;
            }

            if (!aliasSet.Add(entry.Alias))
            {
                result.Add($"Duplicate credential alias '{entry.Alias}'.");
            }

            if (string.IsNullOrWhiteSpace(entry.SecretStoreKey))
            {
                result.Add($"Credential alias '{entry.Alias}' is missing a secret store key.");
            }
            else if (!entry.SecretStoreKey.StartsWith("cred://", StringComparison.OrdinalIgnoreCase))
            {
                result.Add($"Credential alias '{entry.Alias}' secret store key must use cred:// prefix.");
            }
        }

        return result;
    }

    private static void ValidateSchedule(string jobId, ScheduleDefinition schedule, ConfigValidationResult result)
    {
        if (schedule.Kind == ScheduleKind.Disabled)
        {
            return;
        }

        if (schedule.Kind == ScheduleKind.CustomCron)
        {
            if (string.IsNullOrWhiteSpace(schedule.CronExpression))
            {
                result.Add($"Job '{jobId}' custom cron schedule requires a cron expression.");
            }

            return;
        }

        if (!TimeSpan.TryParse(schedule.TimeOfDay, out _))
        {
            result.Add($"Job '{jobId}' schedule time '{schedule.TimeOfDay}' is not a valid time (use HH:mm).");
        }
    }
}