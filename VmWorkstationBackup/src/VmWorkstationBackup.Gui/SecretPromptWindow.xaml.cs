using System.Windows;

namespace VmWorkstationBackup.Gui;

public partial class SecretPromptWindow : Window
{
    public string? Secret { get; private set; }

    public SecretPromptWindow(string alias)
    {
        InitializeComponent();
        PromptText.Text = $"Enter the secret for alias '{alias}'. It will not be written to configuration files on disk.";
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        Secret = SecretBox.Password;
        DialogResult = true;
    }
}