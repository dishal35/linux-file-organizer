using System;
using System.Windows.Forms;
using Serilog;
using VaultKeeper.Core;
using VaultKeeper.UI;

namespace VaultKeeper
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            // Configure logging
            Log.Logger = new LoggerConfiguration()
                .WriteTo.File("logs/vaultkeeper-.log", rollingInterval: RollingInterval.Day)
                .CreateLogger();

            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetHighDpiMode(HighDpiMode.SystemAware);

                // Initialize the application
                var app = new VaultKeeperApplication();
                Application.Run();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Application terminated unexpectedly");
                MessageBox.Show($"VaultKeeper encountered a fatal error:\n{ex.Message}", 
                    "VaultKeeper Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }
    }
}