using VmWorkstationBackup.Core.Config;
using VmWorkstationBackup.Core.Config.Models;

namespace VmWorkstationBackup.Core.Tests;

public class ConfigValidatorTests
{
    private readonly ConfigValidator _validator = new();

    [Fact]
    public void Valid_minimal_bundle_passes()
    {
        var bundle = new BackupConfigurationBundle
        {
            Settings = new GlobalSettings { ConcurrentJobLimit = 2 },
            Jobs =
            {
                new BackupJobDefinition
                {
                    Id = "job-1",
                    Enabled = false,
                    Schedule = new ScheduleDefinition { Kind = ScheduleKind.Disabled }
                }
            },
            Credentials = new CredentialRegistry
            {
                Aliases =
                {
                    new CredentialAliasEntry
                    {
                        Alias = "smb-home",
                        Kind = CredentialKind.UsernamePassword,
                        SecretStoreKey = "cred://smb-home"
                    }
                }
            }
        };

        var result = _validator.Validate(bundle);
        Assert.True(result.IsValid, string.Join("; ", result.Errors));
    }

    [Fact]
    public void Enabled_job_without_schedule_fails()
    {
        var bundle = new BackupConfigurationBundle
        {
            Jobs =
            {
                new BackupJobDefinition { Id = "job-1", Enabled = true }
            }
        };

        var result = _validator.Validate(bundle);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("schedule", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Credential_alias_must_use_cred_prefix()
    {
        var bundle = new BackupConfigurationBundle
        {
            Credentials = new CredentialRegistry
            {
                Aliases =
                {
                    new CredentialAliasEntry
                    {
                        Alias = "bad",
                        SecretStoreKey = "plain-text-key"
                    }
                }
            }
        };

        var result = _validator.Validate(bundle);
        Assert.False(result.IsValid);
    }
}