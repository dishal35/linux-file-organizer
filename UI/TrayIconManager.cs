using System;
using System.Drawing;
using System.Windows.Forms;
using VaultKeeper.Core;

namespace VaultKeeper.UI
{
    public class TrayIconManager : IDisposable
    {
        private readonly VaultKeeperApplication _app;
        private readonly NotifyIcon _trayIcon;
        private readonly ContextMenuStrip _contextMenu;
        private bool _disposed;

        public TrayIconManager(VaultKeeperApplication app)
        {
            _app = app;
            
            try
            {
                // Create context menu first
                _contextMenu = CreateContextMenu();
                
                // Create tray icon with error handling
                _trayIcon = new NotifyIcon
                {
                    Icon = CreateDefaultIcon(),
                    Text = "VaultKeeper - File Organization",
                    ContextMenuStrip = _contextMenu,
                    Visible = false // Start invisible, then show after setup
                };

                _trayIcon.DoubleClick += OnTrayIconDoubleClick;
                
                // Show the tray icon after everything is set up
                _trayIcon.Visible = true;
                
                System.Diagnostics.Debug.WriteLine("Tray icon created and made visible");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to create tray icon: {ex.Message}");
                // Don't throw - let the app continue without tray icon
                // TODO: Show error dialog to user
            }
        }

        private ContextMenuStrip CreateContextMenu()
        {
            var menu = new ContextMenuStrip();

            var statusItem = new ToolStripMenuItem("VaultKeeper - Running")
            {
                Enabled = false,
                Font = new Font(menu.Font, FontStyle.Bold)
            };
            menu.Items.Add(statusItem);
            menu.Items.Add(new ToolStripSeparator());

            var pauseItem = new ToolStripMenuItem("Pause Organization", null, OnPauseClick);
            menu.Items.Add(pauseItem);

            var resumeItem = new ToolStripMenuItem("Resume Organization", null, OnResumeClick)
            {
                Visible = false
            };
            menu.Items.Add(resumeItem);

            menu.Items.Add(new ToolStripSeparator());

            menu.Items.Add(new ToolStripMenuItem("Open Vault Folder", null, OnOpenVaultClick));
            menu.Items.Add(new ToolStripMenuItem("View Inbox Queue", null, OnViewInboxClick));
            menu.Items.Add(new ToolStripMenuItem("View Move History", null, OnViewHistoryClick));
            menu.Items.Add(new ToolStripMenuItem("Analytics Dashboard", null, OnAnalyticsClick));
            menu.Items.Add(new ToolStripMenuItem("Undo Last Move", null, OnUndoLastClick));

            menu.Items.Add(new ToolStripSeparator());

            menu.Items.Add(new ToolStripMenuItem("Configuration", null, OnConfigurationClick));

            menu.Items.Add(new ToolStripSeparator());

            menu.Items.Add(new ToolStripMenuItem("Exit", null, OnExitClick));

            return menu;
        }

        private Icon CreateDefaultIcon()
        {
            try
            {
                // Create a simple icon programmatically with proper disposal
                using var bitmap = new Bitmap(16, 16);
                using (var g = Graphics.FromImage(bitmap))
                {
                    g.Clear(Color.Transparent);
                    g.FillRectangle(Brushes.DarkBlue, 2, 2, 12, 12);
                    g.FillRectangle(Brushes.LightBlue, 4, 4, 8, 8);
                    using var font = new Font("Arial", 8, FontStyle.Bold);
                    g.DrawString("V", font, Brushes.White, 5, 3);
                }
                
                // Create icon from bitmap handle
                var hIcon = bitmap.GetHicon();
                var icon = Icon.FromHandle(hIcon);
                
                // Important: Don't dispose the icon here as it's used by the tray
                return icon;
            }
            catch (Exception ex)
            {
                // Fallback to system icon if creation fails
                System.Diagnostics.Debug.WriteLine($"Failed to create custom icon: {ex.Message}");
                return SystemIcons.Application;
            }
        }

        public void UpdateStatus(string status)
        {
            var statusItem = _contextMenu.Items[0] as ToolStripMenuItem;
            if (statusItem != null)
            {
                statusItem.Text = $"VaultKeeper - {status}";
            }

            var pauseItem = _contextMenu.Items[2] as ToolStripMenuItem;
            var resumeItem = _contextMenu.Items[3] as ToolStripMenuItem;

            if (pauseItem != null && resumeItem != null)
            {
                pauseItem.Visible = status == "Running";
                resumeItem.Visible = status == "Paused";
            }

            _trayIcon.Text = $"VaultKeeper - {status}";
        }

        public void ShowNotification(string title, string message, int timeoutMs = 3000)
        {
            _trayIcon.ShowBalloonTip(timeoutMs, title, message, ToolTipIcon.Info);
        }

        private void OnTrayIconDoubleClick(object? sender, EventArgs e)
        {
            _app.OpenVaultFolder();
        }

        private void OnPauseClick(object? sender, EventArgs e)
        {
            _app.StopWatching();
        }

        private void OnResumeClick(object? sender, EventArgs e)
        {
            _app.StartWatching();
        }

        private void OnOpenVaultClick(object? sender, EventArgs e)
        {
            _app.OpenVaultFolder();
        }

        private void OnViewInboxClick(object? sender, EventArgs e)
        {
            _app.ShowInboxQueue();
        }

        private void OnViewHistoryClick(object? sender, EventArgs e)
        {
            _app.ShowMoveHistory();
        }

        private void OnAnalyticsClick(object? sender, EventArgs e)
        {
            _app.ShowAnalytics();
        }

        private void OnUndoLastClick(object? sender, EventArgs e)
        {
            // TODO: Implement undo last move
            MessageBox.Show("Undo functionality will be implemented in the move history dialog.", 
                "VaultKeeper", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnConfigurationClick(object? sender, EventArgs e)
        {
            _app.ShowConfiguration();
        }

        private void OnExitClick(object? sender, EventArgs e)
        {
            _app.Exit();
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _trayIcon?.Dispose();
                _contextMenu?.Dispose();
                _disposed = true;
            }
        }
    }
}