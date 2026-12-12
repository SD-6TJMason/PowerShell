using System.Diagnostics;
using System.Windows;
using VmWorkstationBackup.Core.Config.Models;
using VmWorkstationBackup.Core.Credentials;
using VmWorkstationBackup.Gui.ViewModels;

namespace VmWorkstationBackup.Gui;

public partial class MainWindow : Window
{
    private readonly ConfigViewModel _viewModel = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        _viewModel.AddSampleJobIfEmpty();
    }

    private void Reload_Click(object sender, RoutedEventArgs e) => _viewModel.Reload();

    private void Save_Click(object sender, RoutedEventArgs e) => _viewModel.Save();

    private void RunNow_Click(object sender, RoutedEventArgs e)
    {
        var exe = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exe))
        {
            MessageBox.Show("Cannot resolve executable path.", "Run now", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = exe,
            Arguments = "--run --dry-run",
            UseShellExecute = true
        });
    }

    private void StoreSecret_Click(object sender, RoutedEventArgs e)
    {
        if (CredentialsGrid.SelectedItem is not CredentialAliasEntry entry)
        {
            MessageBox.Show("Add or select a credential alias row first.", "Credentials", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (string.IsNullOrWhiteSpace(entry.Alias))
        {
            MessageBox.Show("The alias name is required.", "Credentials", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        entry.SecretStoreKey = CredentialKeyFormatter.ToStoreKey(entry.Alias);
        var dialog = new SecretPromptWindow(entry.Alias) { Owner = this };
        if (dialog.ShowDialog() == true && dialog.Secret is { } secret)
        {
            try
            {
                _viewModel.StoreCredentialSecret(entry.Alias, secret);
                MessageBox.Show($"Secret stored for alias '{entry.Alias}'.", "Credentials", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Credential store error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}