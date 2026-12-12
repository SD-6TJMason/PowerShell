using System.Windows;
using VmWorkstationBackup.Core.Cli;
using VmWorkstationBackup.Core.Hosting;

namespace VmWorkstationBackup.Gui;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
            var options = CliArgumentParser.Parse(args);
            if (options.ShowHelp || options.Mode == CliMode.Help)
            {
                CliHelp.Write();
                return 0;
            }

            if (options.Mode == CliMode.Run)
            {
                return ApplicationHost.RunHeadlessAsync(options).GetAwaiter().GetResult();
            }

            var app = new App();
            app.InitializeComponent();
            app.Run();
            return 0;
        }
        catch (CliParseException ex)
        {
            Console.Error.WriteLine(ex.Message);
            CliHelp.Write();
            return 1;
        }
    }
}