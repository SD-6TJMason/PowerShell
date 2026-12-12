using VmWorkstationBackup.Core.Config;
using VmWorkstationBackup.Core.Config.Models;

namespace VmWorkstationBackup.Core.Tests;

public class ConfigStoreTests
{
    [Fact]
    public void Round_trip_writes_separate_files()
    {
        var root = Path.Combine(Path.GetTempPath(), "vmbackup-test-" + Guid.NewGuid().ToString("N"));
        var paths = new ConfigPaths(root);
        var store = new ConfigStore(paths);
        var bundle = new BackupConfigurationBundle
        {
            Settings = new GlobalSettings { LogLevel = "Debug", ConcurrentJobLimit = 2 },
            Jobs =
            {
                new BackupJobDefinition
                {
                    Id = "job-1",
                    DisplayName = "Test",
                    Enabled = false,
                    Schedule = new ScheduleDefinition { Kind = ScheduleKind.Disabled }
                }
            }
        };

        try
        {
            store.Save(bundle);
            var loaded = store.Load();
            Assert.Equal("Debug", loaded.Settings.LogLevel);
            Assert.Single(loaded.Jobs);
            Assert.True(File.Exists(Path.Combine(paths.JobsDirectory, "job-1.json")));
            Assert.False(File.ReadAllText(paths.CredentialsFile).Contains("password", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}