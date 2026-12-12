using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using VmWorkstationBackup.Core.Config;
using VmWorkstationBackup.Core.Config.Models;
using VmWorkstationBackup.Core.Credentials;
using VmWorkstationBackup.Core.Scheduling;

namespace VmWorkstationBackup.Gui.ViewModels;

public sealed class ConfigViewModel : INotifyPropertyChanged
{
    private readonly ConfigStore _store;
    private readonly ConfigValidator _validator;
    private readonly ISchedulerSync _schedulerSync;
    private readonly ICredentialStore _credentialStore;
    private string _statusMessage = "Ready.";

    public ConfigViewModel()
        : this(new ConfigStore(), SchedulerSyncFactory.CreateDefault(), CredentialStoreFactory.CreateDefault())
    {
    }

    public ConfigViewModel(ConfigStore store, ISchedulerSync schedulerSync, ICredentialStore credentialStore)
    {
        _store = store;
        _validator = new ConfigValidator();
        _schedulerSync = schedulerSync;
        _credentialStore = credentialStore;
        ConfigRoot = _store.Paths.RootDirectory;
        Reload();
    }

    public string ConfigRoot { get; }

    public GlobalSettings Settings { get; private set; } = new();

    public ObservableCollection<BackupJobDefinition> Jobs { get; } = new();

    public ObservableCollection<SourceDefinition> Sources { get; } = new();

    public ObservableCollection<TargetDefinition> Targets { get; } = new();

    public ObservableCollection<CredentialAliasEntry> Credentials { get; } = new();

    public ObservableCollection<RetentionProfile> RetentionProfiles { get; } = new();

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            _statusMessage = value;
            OnPropertyChanged();
        }
    }

    public void Reload()
    {
        var bundle = _store.Load();
        Settings = bundle.Settings;
        Replace(Jobs, bundle.Jobs);
        Replace(Sources, bundle.Sources);
        Replace(Targets, bundle.Targets);
        Replace(Credentials, bundle.Credentials.Aliases);
        Replace(RetentionProfiles, bundle.RetentionProfiles);
        OnPropertyChanged(nameof(Settings));
        StatusMessage = $"Loaded configuration from {ConfigRoot}.";
    }

    public void Save()
    {
        var bundle = ToBundle();
        var validation = _validator.Validate(bundle);
        if (!validation.IsValid)
        {
            StatusMessage = string.Join(Environment.NewLine, validation.Errors);
            MessageBox.Show(StatusMessage, "Validation failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _store.Save(bundle);
        var exePath = Environment.ProcessPath ?? typeof(ConfigViewModel).Assembly.Location;
        var sync = _schedulerSync.SyncJobs(Jobs.ToList(), exePath);
        StatusMessage = sync.Succeeded
            ? $"Saved configuration. {sync.Message}"
            : $"Saved configuration, but scheduler sync reported issues: {sync.Message}";
        MessageBox.Show(StatusMessage, "Save", MessageBoxButton.OK,
            sync.Succeeded ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    public void AddSampleJobIfEmpty()
    {
        if (Jobs.Count > 0)
        {
            return;
        }

        var sourceId = "source-demo";
        var targetId = "target-local";
        if (!Sources.Any(s => s.Id == sourceId))
        {
            Sources.Add(new SourceDefinition
            {
                Id = sourceId,
                DisplayName = "Demo VM (replace with discovered .vmx)",
                VmxPath = @"C:\Virtual Machines\Demo\Demo.vmx"
            });
        }

        if (!Targets.Any(t => t.Id == targetId))
        {
            Targets.Add(new TargetDefinition
            {
                Id = targetId,
                DisplayName = "Local repository",
                Type = DestinationType.Local,
                PathOrUri = @"D:\Backups\VmBackup\local-repo"
            });
        }

        Jobs.Add(new BackupJobDefinition
        {
            Id = "job-demo",
            DisplayName = "Daily demo backup",
            Enabled = true,
            SourceId = sourceId,
            TargetIds = new[] { targetId },
            Schedule = new ScheduleDefinition { Kind = ScheduleKind.Daily, TimeOfDay = "02:00" }
        });
    }

    public void StoreCredentialSecret(string alias, string secret)
    {
        var key = CredentialKeyFormatter.ToStoreKey(alias);
        _credentialStore.SetSecret(key, secret);
    }

    private BackupConfigurationBundle ToBundle() => new()
    {
        Settings = Settings,
        Jobs = Jobs.ToList(),
        Sources = Sources.ToList(),
        Targets = Targets.ToList(),
        RetentionProfiles = RetentionProfiles.ToList(),
        Credentials = new CredentialRegistry { Aliases = Credentials.ToList() }
    };

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items)
        {
            target.Add(item);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}