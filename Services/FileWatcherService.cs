using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Serilog;
using VaultKeeper.Models;

namespace VaultKeeper.Services
{
    public class FileWatcherService : IDisposable
    {
        private readonly ClassificationService _classifier;
        private readonly MoveJournalService _journal;
        private FileSystemWatcher? _watcher;
        private readonly SemaphoreSlim _processingSemaphore = new(1, 1);
        private bool _disposed;

        public event EventHandler<FileProcessedEventArgs>? FileProcessed;
        public event EventHandler<ProcessingErrorEventArgs>? ProcessingError;

        public FileWatcherService(ClassificationService classifier, MoveJournalService journal)
        {
            _classifier = classifier;
            _journal = journal;
        }

        public void StartWatching(string vaultPath)
        {
            StopWatching();

            var inboxPath = Path.Combine(vaultPath, "Inbox");
            if (!Directory.Exists(inboxPath))
            {
                Directory.CreateDirectory(inboxPath);
                Log.Information("Created Inbox directory: {InboxPath}", inboxPath);
            }

            _watcher = new FileSystemWatcher(inboxPath)
            {
                NotifyFilter = NotifyFilters.CreationTime | NotifyFilters.LastWrite | NotifyFilters.FileName,
                EnableRaisingEvents = true,
                IncludeSubdirectories = false
            };

            _watcher.Created += OnFileEvent;
            _watcher.Changed += OnFileEvent;
            _watcher.Renamed += OnFileRenamed;
            _watcher.Error += OnWatcherError;

            Log.Information("File watcher started for: {InboxPath}", inboxPath);
        }

        public void StopWatching()
        {
            if (_watcher != null)
            {
                _watcher.EnableRaisingEvents = false;
                _watcher.Dispose();
                _watcher = null;
                Log.Information("File watcher stopped");
            }
        }

        private async void OnFileEvent(object sender, FileSystemEventArgs e)
        {
            if (e.ChangeType == WatcherChangeTypes.Deleted)
                return;

            await ProcessFileAsync(e.FullPath);
        }

        private async void OnFileRenamed(object sender, RenamedEventArgs e)
        {
            await ProcessFileAsync(e.FullPath);
        }

        private void OnWatcherError(object sender, ErrorEventArgs e)
        {
            Log.Error(e.GetException(), "File watcher error occurred");
            ProcessingError?.Invoke(this, new ProcessingErrorEventArgs("", e.GetException()));
        }

        private async Task ProcessFileAsync(string filePath)
        {
            if (!await _processingSemaphore.WaitAsync(100))
                return; // Skip if already processing

            try
            {
                // Wait for file stability
                if (!await WaitForFileStability(filePath))
                {
                    Log.Warning("File stability timeout: {FilePath}", filePath);
                    return;
                }

                // Skip if file no longer exists
                if (!File.Exists(filePath))
                    return;

                // Skip temporary files
                if (IsTemporaryFile(filePath))
                    return;

                Log.Information("File detected in inbox: {FilePath}", filePath);

                // WEEK 1 CHANGE: Don't auto-process files, just notify they're ready
                // Classify the file for preview purposes only
                var classification = _classifier.ClassifyFile(filePath);
                
                // Notify that a file is ready for user review (don't auto-move)
                FileProcessed?.Invoke(this, new FileProcessedEventArgs
                {
                    OriginalPath = filePath,
                    FinalPath = filePath, // Still in inbox
                    Category = classification?.Category ?? "Unknown",
                    VaultPath = Path.GetDirectoryName(Path.GetDirectoryName(filePath)) ?? ""
                });

                Log.Information("File ready for user review: {FilePath} (suggested: {Category})", 
                    filePath, classification?.Category ?? "Unknown");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error detecting file: {FilePath}", filePath);
                ProcessingError?.Invoke(this, new ProcessingErrorEventArgs(filePath, ex));
            }
            finally
            {
                _processingSemaphore.Release();
            }
        }

        private async Task<bool> WaitForFileStability(string filePath, int timeoutMs = 10000)
        {
            var startTime = DateTime.Now;
            long lastSize = -1;
            var stableCount = 0;
            const int requiredStableChecks = 3;

            while ((DateTime.Now - startTime).TotalMilliseconds < timeoutMs)
            {
                try
                {
                    if (!File.Exists(filePath))
                        return false;

                    // Check if file is locked
                    using (var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                    {
                        var currentSize = stream.Length;
                        if (currentSize == lastSize)
                        {
                            stableCount++;
                            if (stableCount >= requiredStableChecks)
                                return true;
                        }
                        else
                        {
                            lastSize = currentSize;
                            stableCount = 0;
                        }
                    }
                }
                catch (IOException)
                {
                    // File is still being written or locked
                    stableCount = 0;
                }
                catch (UnauthorizedAccessException)
                {
                    // File is locked
                    stableCount = 0;
                }

                await Task.Delay(500);
            }

            return false;
        }

        private bool IsTemporaryFile(string filePath)
        {
            var fileName = Path.GetFileName(filePath);
            return fileName.StartsWith("~") || 
                   fileName.StartsWith(".tmp") || 
                   fileName.EndsWith(".tmp") ||
                   fileName.Contains("~$");
        }

        private string MoveFileToDestination(string sourcePath, ClassificationResult classification)
        {
            try
            {
                var vaultPath = Path.GetDirectoryName(Path.GetDirectoryName(sourcePath));
                if (string.IsNullOrEmpty(vaultPath))
                    throw new InvalidOperationException("Could not determine vault path");

                // Build destination path
                var destinationDir = Path.Combine(vaultPath, classification.Category);
                foreach (var subfolder in classification.SubfolderPath)
                {
                    destinationDir = Path.Combine(destinationDir, SanitizePathComponent(subfolder));
                }

                // Create destination directory
                Directory.CreateDirectory(destinationDir);

                // Handle filename conflicts
                var fileName = Path.GetFileName(sourcePath);
                var destinationPath = Path.Combine(destinationDir, fileName);
                destinationPath = GetUniqueFilePath(destinationPath);

                // Move the file
                File.Move(sourcePath, destinationPath);
                
                return destinationPath;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to move file: {SourcePath}", sourcePath);
                throw;
            }
        }

        private string SanitizePathComponent(string component)
        {
            var invalid = Path.GetInvalidFileNameChars();
            foreach (var c in invalid)
            {
                component = component.Replace(c, '_');
            }
            return component.Trim();
        }

        private string GetUniqueFilePath(string basePath)
        {
            if (!File.Exists(basePath))
                return basePath;

            var directory = Path.GetDirectoryName(basePath) ?? "";
            var fileNameWithoutExt = Path.GetFileNameWithoutExtension(basePath);
            var extension = Path.GetExtension(basePath);

            int counter = 1;
            string newPath;
            do
            {
                newPath = Path.Combine(directory, $"{fileNameWithoutExt}_{counter}{extension}");
                counter++;
            } while (File.Exists(newPath));

            return newPath;
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                StopWatching();
                _processingSemaphore?.Dispose();
                _disposed = true;
            }
        }
    }

    public class FileProcessedEventArgs : EventArgs
    {
        public string OriginalPath { get; set; } = string.Empty;
        public string FinalPath { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string VaultPath { get; set; } = string.Empty;
    }

    public class ProcessingErrorEventArgs : EventArgs
    {
        public string FilePath { get; }
        public Exception Exception { get; }

        public ProcessingErrorEventArgs(string filePath, Exception exception)
        {
            FilePath = filePath;
            Exception = exception;
        }
    }
}