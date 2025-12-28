using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using VaultKeeper.Models;
using VaultKeeper.Services;

namespace VaultKeeper.UI
{
    /// <summary>
    /// Week 1: Visible Inbox Queue - Shows pending files instead of silent processing
    /// </summary>
    public partial class InboxQueueForm : Form
    {
        private readonly ClassificationService _classificationService;
        private readonly MoveJournalService _journalService;
        private ListView _fileListView = null!;
        private Button _processSelectedButton = null!;
        private Button _processAllButton = null!;
        private Button _refreshButton = null!;
        private Label _statusLabel = null!;
        private List<PendingFile> _pendingFiles = new();

        public InboxQueueForm(ClassificationService classificationService, MoveJournalService journalService)
        {
            _classificationService = classificationService;
            _journalService = journalService;
            InitializeComponent();
            RefreshInboxQueue();
        }

        private void InitializeComponent()
        {
            Text = "VaultKeeper - Inbox Queue";
            Size = new Size(800, 600);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(600, 400);

            // Status label
            _statusLabel = new Label
            {
                Text = "Inbox Queue - Files waiting for your decision",
                Location = new Point(12, 12),
                Size = new Size(760, 23),
                Font = new Font(Font, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            Controls.Add(_statusLabel);

            // File list view
            _fileListView = new ListView
            {
                Location = new Point(12, 45),
                Size = new Size(760, 450),
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                MultiSelect = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            _fileListView.Columns.Add("File Name", 200);
            _fileListView.Columns.Add("Suggested Category", 120);
            _fileListView.Columns.Add("Confidence", 80);
            _fileListView.Columns.Add("Reasoning", 250);
            _fileListView.Columns.Add("Size", 80);
            _fileListView.Columns.Add("Modified", 120);

            _fileListView.SelectedIndexChanged += OnFileSelectionChanged;
            _fileListView.DoubleClick += OnFileDoubleClick;
            Controls.Add(_fileListView);

            // Buttons
            var buttonY = 510;
            
            _processSelectedButton = new Button
            {
                Text = "Process Selected Files",
                Location = new Point(12, buttonY),
                Size = new Size(150, 30),
                Enabled = false,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            _processSelectedButton.Click += OnProcessSelectedClick;
            Controls.Add(_processSelectedButton);

            _processAllButton = new Button
            {
                Text = "Process All Files",
                Location = new Point(175, buttonY),
                Size = new Size(120, 30),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            _processAllButton.Click += OnProcessAllClick;
            Controls.Add(_processAllButton);

            _refreshButton = new Button
            {
                Text = "Refresh",
                Location = new Point(310, buttonY),
                Size = new Size(80, 30),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            _refreshButton.Click += OnRefreshClick;
            Controls.Add(_refreshButton);

            var closeButton = new Button
            {
                Text = "Close",
                Location = new Point(700, buttonY),
                Size = new Size(80, 30),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                DialogResult = DialogResult.OK
            };
            Controls.Add(closeButton);

            AcceptButton = closeButton;
        }

        private void RefreshInboxQueue()
        {
            try
            {
                _pendingFiles.Clear();
                _fileListView.Items.Clear();

                // Get inbox path from configuration
                var configService = new ConfigurationService();
                var config = configService.LoadConfiguration();
                var inboxPath = Path.Combine(config.VaultPath, "Inbox");

                if (!Directory.Exists(inboxPath))
                {
                    _statusLabel.Text = "Inbox folder not found";
                    return;
                }

                // Scan for files in inbox
                var files = Directory.GetFiles(inboxPath, "*", SearchOption.TopDirectoryOnly);
                
                if (files.Length == 0)
                {
                    _statusLabel.Text = "Inbox is empty - no files to process";
                    return;
                }

                // Classify each file and add to pending list
                foreach (var filePath in files)
                {
                    try
                    {
                        var fileInfo = new FileInfo(filePath);
                        var classification = _classificationService.ClassifyFile(filePath);
                        
                        var pendingFile = new PendingFile
                        {
                            FilePath = filePath,
                            FileName = fileInfo.Name,
                            FileSize = fileInfo.Length,
                            LastModified = fileInfo.LastWriteTime,
                            Classification = classification
                        };

                        _pendingFiles.Add(pendingFile);

                        // Add to list view
                        var item = new ListViewItem(pendingFile.FileName);
                        item.SubItems.Add(classification?.Category ?? "Unknown");
                        item.SubItems.Add(classification?.Confidence.ToString("F2") ?? "0.00");
                        item.SubItems.Add(classification?.Reason ?? "No classification");
                        item.SubItems.Add(FormatFileSize(pendingFile.FileSize));
                        item.SubItems.Add(pendingFile.LastModified.ToString("yyyy-MM-dd HH:mm"));
                        item.Tag = pendingFile;

                        // Color code by confidence
                        if (classification != null)
                        {
                            if (classification.Confidence >= 0.8)
                                item.BackColor = Color.LightGreen;
                            else if (classification.Confidence >= 0.6)
                                item.BackColor = Color.LightYellow;
                            else
                                item.BackColor = Color.LightPink;
                        }

                        _fileListView.Items.Add(item);
                    }
                    catch (Exception ex)
                    {
                        // Add error entry
                        var item = new ListViewItem(Path.GetFileName(filePath));
                        item.SubItems.Add("Error");
                        item.SubItems.Add("0.00");
                        item.SubItems.Add($"Classification failed: {ex.Message}");
                        item.SubItems.Add("Unknown");
                        item.SubItems.Add("Unknown");
                        item.BackColor = Color.LightCoral;
                        _fileListView.Items.Add(item);
                    }
                }

                _statusLabel.Text = $"Found {_pendingFiles.Count} files in inbox - Review and process";
                _processAllButton.Enabled = _pendingFiles.Count > 0;
            }
            catch (Exception ex)
            {
                _statusLabel.Text = $"Error scanning inbox: {ex.Message}";
                MessageBox.Show($"Error refreshing inbox queue:\n{ex.Message}", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnFileSelectionChanged(object? sender, EventArgs e)
        {
            _processSelectedButton.Enabled = _fileListView.SelectedItems.Count > 0;
        }

        private void OnFileDoubleClick(object? sender, EventArgs e)
        {
            if (_fileListView.SelectedItems.Count > 0)
            {
                var selectedFile = _fileListView.SelectedItems[0].Tag as PendingFile;
                if (selectedFile != null)
                {
                    ShowFileDetails(selectedFile);
                }
            }
        }

        private void ShowFileDetails(PendingFile file)
        {
            var details = $"File: {file.FileName}\n" +
                         $"Path: {file.FilePath}\n" +
                         $"Size: {FormatFileSize(file.FileSize)}\n" +
                         $"Modified: {file.LastModified}\n\n";

            if (file.Classification != null)
            {
                details += $"Suggested Category: {file.Classification.Category}\n" +
                          $"Confidence: {file.Classification.Confidence:F2}\n" +
                          $"Reasoning: {file.Classification.Reason}\n" +
                          $"Suggested Path: {file.Classification.Category}";
                
                if (file.Classification.SubfolderPath.Any())
                {
                    details += $"/{string.Join("/", file.Classification.SubfolderPath)}";
                }
            }
            else
            {
                details += "No classification available";
            }

            MessageBox.Show(details, "File Details", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnProcessSelectedClick(object? sender, EventArgs e)
        {
            var selectedFiles = _fileListView.SelectedItems.Cast<ListViewItem>()
                .Select(item => item.Tag as PendingFile)
                .Where(file => file != null)
                .ToList();

            ProcessFiles(selectedFiles!);
        }

        private void OnProcessAllClick(object? sender, EventArgs e)
        {
            ProcessFiles(_pendingFiles);
        }

        private async void ProcessFiles(List<PendingFile> filesToProcess)
        {
            if (!filesToProcess.Any())
                return;

            var result = MessageBox.Show(
                $"Process {filesToProcess.Count} file(s)?\n\n" +
                "This will move the files to their suggested destinations.\n" +
                "You can undo these moves later if needed.",
                "Confirm Processing",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes)
                return;

            var processed = 0;
            var errors = new List<string>();

            foreach (var file in filesToProcess)
            {
                try
                {
                    if (file.Classification != null && !string.IsNullOrEmpty(file.Classification.Category))
                    {
                        // Actually move the file
                        var finalPath = MoveFileToDestination(file.FilePath, file.Classification);
                        if (!string.IsNullOrEmpty(finalPath))
                        {
                            // Record the move in journal
                            await _journalService.RecordMoveAsync(file.FilePath, finalPath, 
                                file.Classification.Category, file.Classification.Reason);
                            processed++;
                        }
                        else
                        {
                            errors.Add($"{file.FileName}: Failed to move file");
                        }
                    }
                    else
                    {
                        errors.Add($"{file.FileName}: No valid classification");
                    }
                }
                catch (Exception ex)
                {
                    errors.Add($"{file.FileName}: {ex.Message}");
                }
            }

            // Show results
            var message = $"Processed {processed} file(s) successfully.";
            if (errors.Any())
            {
                message += $"\n\nErrors:\n{string.Join("\n", errors)}";
            }

            MessageBox.Show(message, "Processing Complete", 
                MessageBoxButtons.OK, 
                errors.Any() ? MessageBoxIcon.Warning : MessageBoxIcon.Information);

            // Refresh the queue
            RefreshInboxQueue();
        }

        private string MoveFileToDestination(string sourcePath, ClassificationResult classification)
        {
            try
            {
                // Get vault path from source path (Inbox is inside vault)
                var vaultPath = Path.GetDirectoryName(Path.GetDirectoryName(sourcePath));
                if (string.IsNullOrEmpty(vaultPath))
                    throw new InvalidOperationException("Could not determine vault path");

                // Build destination path
                var destinationDir = Path.Combine(vaultPath, classification.Category);
                
                // Add subfolders if any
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
                throw new Exception($"Failed to move file: {ex.Message}", ex);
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

        private void OnRefreshClick(object? sender, EventArgs e)
        {
            RefreshInboxQueue();
        }

        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }

    public class PendingFile
    {
        public string FilePath { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public DateTime LastModified { get; set; }
        public ClassificationResult? Classification { get; set; }
    }
}