using System;
using System.IO;
using System.Windows.Forms;
using Serilog;
using VaultKeeper.Services;
using VaultKeeper.UI;

namespace VaultKeeper.Core
{
    public class VaultKeeperApplication
    {
        private readonly ConfigurationService _configService;
        private readonly FileWatcherService _fileWatcher;
        private readonly ClassificationService _classifier;
        private readonly MoveJournalService _journal;
        private readonly LearningService _learningService;
        private readonly TrayIconManager _trayIcon;
        private bool _isRunning;

        public VaultKeeperApplication()
        {
            Log.Information("Initializing VaultKeeper Application");

            // Initialize services
            _configService = new ConfigurationService();
            _journal = new MoveJournalService();
            _classifier = new ClassificationService(_configService, _journal);
            _learningService = new LearningService(_configService, _journal);
            _fileWatcher = new FileWatcherService(_classifier, _journal);
            _trayIcon = new TrayIconManager(this);

            // Setup event handlers
            _fileWatcher.FileProcessed += OnFileProcessed;
            _fileWatcher.ProcessingError += OnProcessingError;

            Initialize();
        }

        private void Initialize()
        {
            try
            {
                // Load configuration
                var config = _configService.LoadConfiguration();
                
                if (string.IsNullOrEmpty(config.VaultPath) || !Directory.Exists(config.VaultPath))
                {
                    // First run - show setup dialog
                    ShowSetupDialog();
                    return;
                }

                // Start file watching
                StartWatching();
                _isRunning = true;

                Log.Information("VaultKeeper initialized successfully");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to initialize VaultKeeper");
                MessageBox.Show($"Failed to initialize VaultKeeper:\n{ex.Message}", 
                    "Initialization Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowSetupDialog()
        {
            var setupForm = new CategorySetupForm(_configService);
            if (setupForm.ShowDialog() == DialogResult.OK)
            {
                Initialize(); // Retry initialization
            }
            else
            {
                Application.Exit();
            }
        }

        public void StartWatching()
        {
            if (!_isRunning)
            {
                var config = _configService.LoadConfiguration();
                _fileWatcher.StartWatching(config.VaultPath);
                _isRunning = true;
                _trayIcon.UpdateStatus("Running");
                Log.Information("File watching started");
            }
        }

        public void StopWatching()
        {
            if (_isRunning)
            {
                _fileWatcher.StopWatching();
                _isRunning = false;
                _trayIcon.UpdateStatus("Paused");
                Log.Information("File watching stopped");
            }
        }

        public void ShowConfiguration()
        {
            var configForm = new ConfigurationForm(_configService);
            configForm.ShowDialog();
        }

        public void ShowInboxQueue()
        {
            // Week 2: Use enhanced inbox with suggestion layer
            var enhancedInboxForm = new EnhancedInboxForm(_classifier, _journal, _learningService);
            enhancedInboxForm.ShowDialog();
        }

        public void ShowMoveHistory()
        {
            var historyForm = new MoveHistoryForm(_journal);
            historyForm.ShowDialog();
        }

        public void ShowAnalytics()
        {
            var analyticsForm = new AnalyticsForm(_learningService, _journal, _configService);
            analyticsForm.ShowDialog();
        }

        public void OpenVaultFolder()
        {
            var config = _configService.LoadConfiguration();
            if (!string.IsNullOrEmpty(config.VaultPath) && Directory.Exists(config.VaultPath))
            {
                System.Diagnostics.Process.Start("explorer.exe", config.VaultPath);
            }
        }

        public void Exit()
        {
            StopWatching();
            _trayIcon?.Dispose();
            Application.Exit();
        }

        private void OnFileProcessed(object? sender, FileProcessedEventArgs e)
        {
            // Week 1 Change: Show notification about file ready for review, not moved
            if (e.OriginalPath == e.FinalPath) // File still in inbox
            {
                _trayIcon.ShowNotification($"File ready for review: {Path.GetFileName(e.OriginalPath)}", 
                    $"Suggested category: {e.Category}. Right-click tray icon → View Inbox Queue");
            }
            else // File was actually moved (for backward compatibility)
            {
                _trayIcon.ShowNotification($"File organized: {Path.GetFileName(e.OriginalPath)}", 
                    $"Moved to: {e.FinalPath.Replace(e.VaultPath + "\\", "")}");
            }
        }

        private void OnProcessingError(object? sender, ProcessingErrorEventArgs e)
        {
            Log.Error(e.Exception, "Error processing file: {FilePath}", e.FilePath);
            _trayIcon.ShowNotification("Processing Error", 
                $"Failed to process: {Path.GetFileName(e.FilePath)}");
        }
    }
}