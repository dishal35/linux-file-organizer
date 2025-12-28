using System;
using System.Drawing;
using System.Windows.Forms;

namespace TrayTest
{
    public class Program
    {
        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Console.WriteLine("🔍 VaultKeeper Tray Icon Test");
            Console.WriteLine("=============================");
            Console.WriteLine();
            Console.WriteLine("Testing if tray icons work on your system...");
            
            try
            {
                // Create a simple tray icon
                var trayIcon = new NotifyIcon();
                
                // Use system icon (should always work)
                trayIcon.Icon = SystemIcons.Information;
                trayIcon.Text = "VaultKeeper Test - Right-click me!";
                
                // Create context menu
                var contextMenu = new ContextMenuStrip();
                contextMenu.Items.Add("✅ SUCCESS! Tray works on your system", null, (s, e) => 
                {
                    MessageBox.Show("🎉 EXCELLENT! Tray icons work perfectly.\n\n" +
                                  "This means VaultKeeper's tray issue is a CODE BUG, not a system problem.\n\n" +
                                  "The VaultKeeper tray icon problem is likely:\n" +
                                  "• Old version still running (most likely)\n" +
                                  "• Exception during icon creation\n" +
                                  "• Resource leak in custom icon code\n" +
                                  "• Threading issue in initialization", 
                                  "Tray Test - SUCCESS ✅", 
                                  MessageBoxButtons.OK, 
                                  MessageBoxIcon.Information);
                });
                
                contextMenu.Items.Add(new ToolStripSeparator());
                
                contextMenu.Items.Add("❌ Exit Test", null, (s, e) => 
                {
                    Application.Exit();
                });
                
                trayIcon.ContextMenuStrip = contextMenu;
                
                // Show the tray icon
                trayIcon.Visible = true;
                
                Console.WriteLine("✅ Tray icon created successfully");
                Console.WriteLine();
                Console.WriteLine("👀 LOOK IN YOUR SYSTEM TRAY NOW!");
                Console.WriteLine("   (Bottom-right corner, near the clock)");
                Console.WriteLine();
                Console.WriteLine("🖱️  Right-click the 'ℹ️' icon to test");
                Console.WriteLine("🖱️  Click 'Exit Test' when done");
                Console.WriteLine();
                Console.WriteLine("RESULTS:");
                Console.WriteLine("✅ If you see the icon = Your system is fine, VaultKeeper has a bug");
                Console.WriteLine("❌ If no icon appears = System tray issue");
                
                // Keep the application running
                Application.Run();
                
                // Cleanup
                trayIcon.Visible = false;
                trayIcon.Dispose();
                
                Console.WriteLine();
                Console.WriteLine("✅ Tray test completed");
            }
            catch (Exception ex)
            {
                Console.WriteLine();
                Console.WriteLine($"❌ TRAY TEST FAILED: {ex.Message}");
                Console.WriteLine();
                Console.WriteLine("This indicates a SYSTEM-LEVEL problem:");
                Console.WriteLine("• Windows tray service not running");
                Console.WriteLine("• User permissions issue");
                Console.WriteLine("• Windows configuration problem");
                Console.WriteLine();
                Console.WriteLine($"Full error: {ex}");
            }
            
            Console.WriteLine();
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }
    }
}