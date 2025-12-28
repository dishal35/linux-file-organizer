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
    /// Week 2: Enhanced Inbox with Suggestion Layer
    /// Shows ranked destinations with inline reasoning and confidence-based confirmation
    /// </summary>
    public partial class EnhancedInboxForm : Form
    {
        private readonly ClassificationService _classificationService;
        private readonly MoveJournalService _journalService;
        private readonly LearningService _learningService;
        private ListView _fileListView = null!;
        private Panel _suggestionPanel = null!;
        private Label _selectedFileLabel = null!;
        private ListView _suggestionsListView = null!;
        private Button _confirmMoveButton = null!;
        private Button _refreshButton = null!;
        private Label _statusLabel = null!;
        private List<PendingFile> _pendingFiles = new();
        private PendingFile? _selectedFile;

        public EnhancedInboxForm(ClassificationService classificationService, MoveJournalService journalService, LearningService learningService)
        {
            _classificationService = classificationService;
            _journalService = journalService;
            _learningService = learningService;
            InitializeComponent();
            RefreshInboxQueue();
        }

        private void InitializeComponent()
        {
            Text = "VaultKeeper - Smart Inbox (Week 2)";
            Size = new Size(1000, 700);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(800, 500);

            // Status label
            _statusLabel = new Label
            {
                Text = "Smart Inbox - Select a file to see suggestions",
                Location = new Point(12, 12),
                Size = new Size(960, 23),
                Font = new Font(Font, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            Controls.Add(_statusLabel);

            // File list (left side)
            _fileListView = new ListView
            {
                Location = new Point(12, 45),
                Size = new Size(480, 550),
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                MultiSelect = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left
            };

            _fileListView.Columns.Add("File Name", 200);
            _fileListView.Columns.Add("Size", 80);
            _fileListView.Columns.Add("Modified", 120);
            _fileListView.Columns.Add("Status", 80);

            _fileListView.SelectedIndexChanged += OnFileSelectionChanged;
            Controls.Add(_fileListView);

            // Suggestion panel (right side)
            _suggestionPanel = new Panel
            {
                Location = new Point(505, 45),
                Size = new Size(470, 550),
                BorderStyle = BorderStyle.FixedSingle,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right
            };
            Controls.Add(_suggestionPanel);

            // Selected file label
            _selectedFileLabel = new Label
            {
                Text = "Select a file to see suggestions",
                Location = new Point(10, 10),
                Size = new Size(450, 40),
                Font = new Font(Font, FontStyle.Bold),
                ForeColor = Color.DarkBlue,
                TextAlign = ContentAlignment.MiddleLeft
            };
            _suggestionPanel.Controls.Add(_selectedFileLabel);

            // Suggestions list
            _suggestionsListView = new ListView
            {
                Location = new Point(10, 55),
                Size = new Size(450, 400),
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                MultiSelect = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            _suggestionsListView.Columns.Add("Destination", 200);
            _suggestionsListView.Columns.Add("Confidence", 80);
            _suggestionsListView.Columns.Add("Reasoning", 170);

            _suggestionsListView.SelectedIndexChanged += OnSuggestionSelectionChanged;
            _suggestionPanel.Controls.Add(_suggestionsListView);

            // Confirm move button
            _confirmMoveButton = new Button
            {
                Text = "Move to Selected Destination",
                Location = new Point(10, 465),
                Size = new Size(200, 30),
                Enabled = false,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            _confirmMoveButton.Click += OnConfirmMoveClick;
            _suggestionPanel.Controls.Add(_confirmMoveButton);

            // Buttons at bottom
            var buttonY = 610;
            
            _refreshButton = new Button
            {
                Text = "Refresh Inbox",
                Location = new Point(12, buttonY),
                Size = new Size(120, 30),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            _refreshButton.Click += OnRefreshClick;
            Controls.Add(_refreshButton);

            var closeButton = new Button
            {
                Text = "Close",
                Location = new Point(900, buttonY),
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
                _selectedFile = null;
                UpdateSuggestionPanel();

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

                // Add files to pending list
                foreach (var filePath in files)
                {
                    try
                    {
                        var fileInfo = new FileInfo(filePath);
                        
                        var pendingFile = new PendingFile
                        {
                            FilePath = filePath,
                            FileName = fileInfo.Name,
                            FileSize = fileInfo.Length,
                            LastModified = fileInfo.LastWriteTime,
                            Classification = null // Will classify on selection
                        };

                        _pendingFiles.Add(pendingFile);

                        // Add to list view
                        var item = new ListViewItem(pendingFile.FileName);
                        item.SubItems.Add(FormatFileSize(pendingFile.FileSize));
                        item.SubItems.Add(pendingFile.LastModified.ToString("MM/dd HH:mm"));
                        item.SubItems.Add("Ready");
                        item.Tag = pendingFile;
                        item.BackColor = Color.LightBlue;

                        _fileListView.Items.Add(item);
                    }
                    catch (Exception ex)
                    {
                        // Add error entry
                        var item = new ListViewItem(Path.GetFileName(filePath));
                        item.SubItems.Add("Error");
                        item.SubItems.Add("Unknown");
                        item.SubItems.Add("Error");
                        item.BackColor = Color.LightCoral;
                        _fileListView.Items.Add(item);
                    }
                }

                _statusLabel.Text = $"Found {_pendingFiles.Count} files - Select a file to see smart suggestions";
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
            if (_fileListView.SelectedItems.Count > 0)
            {
                _selectedFile = _fileListView.SelectedItems[0].Tag as PendingFile;
                if (_selectedFile != null)
                {
                    // Classify the file and show suggestions
                    ClassifyAndShowSuggestions(_selectedFile);
                }
            }
            else
            {
                _selectedFile = null;
                UpdateSuggestionPanel();
            }
        }

        private void ClassifyAndShowSuggestions(PendingFile file)
        {
            try
            {
                _selectedFileLabel.Text = $"Analyzing: {file.FileName}";
                _suggestionsListView.Items.Clear();
                _confirmMoveButton.Enabled = false;

                // Classify the file
                var classification = _classificationService.ClassifyFile(file.FilePath);
                file.Classification = classification;

                if (classification == null)
                {
                    _selectedFileLabel.Text = $"Could not classify: {file.FileName}";
                    return;
                }

                _selectedFileLabel.Text = $"Smart suggestions for: {file.FileName}";

                // Create multiple suggestions with different confidence levels
                var suggestions = GenerateRankedSuggestions(classification, file);

                foreach (var suggestion in suggestions)
                {
                    var item = new ListViewItem(suggestion.Destination);
                    item.SubItems.Add($"{suggestion.Confidence:F2}");
                    item.SubItems.Add(suggestion.Reasoning);
                    item.Tag = suggestion;

                    // Color code by confidence
                    if (suggestion.Confidence >= 0.8)
                    {
                        item.BackColor = Color.LightGreen;
                        item.ForeColor = Color.DarkGreen;
                    }
                    else if (suggestion.Confidence >= 0.6)
                    {
                        item.BackColor = Color.LightYellow;
                        item.ForeColor = Color.DarkOrange;
                    }
                    else
                    {
                        item.BackColor = Color.LightPink;
                        item.ForeColor = Color.DarkRed;
                    }

                    _suggestionsListView.Items.Add(item);
                }

                // Auto-select the top suggestion
                if (_suggestionsListView.Items.Count > 0)
                {
                    _suggestionsListView.Items[0].Selected = true;
                }
            }
            catch (Exception ex)
            {
                _selectedFileLabel.Text = $"Error analyzing {file.FileName}: {ex.Message}";
            }
        }

        private List<DestinationSuggestion> GenerateRankedSuggestions(ClassificationResult classification, PendingFile file)
        {
            var suggestions = new List<DestinationSuggestion>();

            // Primary suggestion (from classification)
            var primaryPath = classification.Category;
            if (classification.SubfolderPath.Any())
            {
                primaryPath += "/" + string.Join("/", classification.SubfolderPath);
            }

            suggestions.Add(new DestinationSuggestion
            {
                Destination = primaryPath,
                Confidence = classification.Confidence,
                Reasoning = classification.Reason,
                Category = classification.Category,
                SubfolderPath = classification.SubfolderPath
            });

            // Alternative suggestions (from user's actual folders)
            var configService = new ConfigurationService();
            var config = configService.LoadConfiguration();
            var userCategories = config.CategoryKeywords.Keys
                .Where(cat => cat != classification.Category)
                .ToList();

            foreach (var altCategory in userCategories)
            {
                suggestions.Add(new DestinationSuggestion
                {
                    Destination = altCategory,
                    Confidence = Math.Max(0.1, classification.Confidence - 0.4),
                    Reasoning = $"Alternative: {altCategory} folder",
                    Category = altCategory,
                    SubfolderPath = new List<string>()
                });
            }

            // Manual option (always available)
            suggestions.Add(new DestinationSuggestion
            {
                Destination = "Choose manually...",
                Confidence = 1.0,
                Reasoning = "Let me pick the destination",
                Category = "",
                SubfolderPath = new List<string>()
            });

            return suggestions.OrderByDescending(s => s.Confidence).ToList();
        }

        private void OnSuggestionSelectionChanged(object? sender, EventArgs e)
        {
            _confirmMoveButton.Enabled = _suggestionsListView.SelectedItems.Count > 0 && _selectedFile != null;
            
            if (_confirmMoveButton.Enabled)
            {
                var suggestion = _suggestionsListView.SelectedItems[0].Tag as DestinationSuggestion;
                if (suggestion != null)
                {
                    if (suggestion.Confidence < 0.7)
                    {
                        _confirmMoveButton.Text = "⚠️ Confirm Low-Confidence Move";
                        _confirmMoveButton.BackColor = Color.Orange;
                    }
                    else
                    {
                        _confirmMoveButton.Text = "✅ Move to Selected Destination";
                        _confirmMoveButton.BackColor = Color.LightGreen;
                    }
                }
            }
        }

        private async void OnConfirmMoveClick(object? sender, EventArgs e)
        {
            if (_selectedFile == null || _suggestionsListView.SelectedItems.Count == 0)
                return;

            var suggestion = _suggestionsListView.SelectedItems[0].Tag as DestinationSuggestion;
            if (suggestion == null)
                return;

            try
            {
                if (suggestion.Destination == "Choose manually...")
                {
                    // Show folder browser
                    using var folderDialog = new FolderBrowserDialog
                    {
                        Description = $"Choose destination for {_selectedFile.FileName}",
                        ShowNewFolderButton = true
                    };

                    if (folderDialog.ShowDialog() == DialogResult.OK)
                    {
                        var destinationPath = Path.Combine(folderDialog.SelectedPath, _selectedFile.FileName);
                        destinationPath = GetUniqueFilePath(destinationPath);
                        
                        File.Move(_selectedFile.FilePath, destinationPath);
                        await _journalService.RecordMoveAsync(_selectedFile.FilePath, destinationPath, 
                            "Manual", "User selected destination manually");
                        
                        // Record learning: user corrected the suggestion
                        var fileName = Path.GetFileNameWithoutExtension(_selectedFile.FilePath);
                        var actualCategory = GetCategoryFromPath(destinationPath);
                        var suggestedCategory = _selectedFile.Classification?.Category ?? "Unknown";
                        
                        if (!string.IsNullOrEmpty(actualCategory) && actualCategory != suggestedCategory)
                        {
                            _learningService.LearnFromUserCorrection(fileName, actualCategory, suggestedCategory, "User manually selected different folder");
                        }
                        
                        MessageBox.Show($"File moved to:\n{destinationPath}", "Move Complete", 
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                else
                {
                    // Move to suggested destination
                    var finalPath = MoveFileToSuggestedDestination(_selectedFile, suggestion);
                    if (!string.IsNullOrEmpty(finalPath))
                    {
                        await _journalService.RecordMoveAsync(_selectedFile.FilePath, finalPath, 
                            suggestion.Category, suggestion.Reasoning);
                        
                        // Record learning: user accepted the suggestion
                        var fileName = Path.GetFileNameWithoutExtension(_selectedFile.FilePath);
                        _learningService.LearnFromUserCorrection(fileName, suggestion.Category, suggestion.Category, "User accepted suggestion");
                        
                        MessageBox.Show($"File moved to:\n{finalPath}", "Move Complete", 
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }

                // Refresh the inbox
                RefreshInboxQueue();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error moving file:\n{ex.Message}", "Move Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string MoveFileToSuggestedDestination(PendingFile file, DestinationSuggestion suggestion)
        {
            var vaultPath = Path.GetDirectoryName(Path.GetDirectoryName(file.FilePath));
            if (string.IsNullOrEmpty(vaultPath))
                throw new InvalidOperationException("Could not determine vault path");

            var destinationDir = Path.Combine(vaultPath, suggestion.Category);
            foreach (var subfolder in suggestion.SubfolderPath)
            {
                destinationDir = Path.Combine(destinationDir, SanitizePathComponent(subfolder));
            }

            Directory.CreateDirectory(destinationDir);

            var fileName = Path.GetFileName(file.FilePath);
            var destinationPath = Path.Combine(destinationDir, fileName);
            destinationPath = GetUniqueFilePath(destinationPath);

            File.Move(file.FilePath, destinationPath);
            return destinationPath;
        }

        private void UpdateSuggestionPanel()
        {
            if (_selectedFile == null)
            {
                _selectedFileLabel.Text = "Select a file to see smart suggestions";
                _suggestionsListView.Items.Clear();
                _confirmMoveButton.Enabled = false;
                _confirmMoveButton.Text = "Move to Selected Destination";
                _confirmMoveButton.BackColor = SystemColors.Control;
            }
        }

        private void OnRefreshClick(object? sender, EventArgs e)
        {
            RefreshInboxQueue();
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

        private string GetCategoryFromPath(string filePath)
        {
            try
            {
                var configService = new ConfigurationService();
                var config = configService.LoadConfiguration();
                var vaultPath = config.VaultPath;
                
                // Get relative path from vault root
                var relativePath = Path.GetRelativePath(vaultPath, filePath);
                var pathParts = relativePath.Split(Path.DirectorySeparatorChar);
                
                // First part should be the category
                if (pathParts.Length > 0 && config.CategoryKeywords.ContainsKey(pathParts[0]))
                {
                    return pathParts[0];
                }
            }
            catch
            {
                // Ignore errors
            }
            
            return "Unknown";
        }
    }

    public class DestinationSuggestion
    {
        public string Destination { get; set; } = string.Empty;
        public double Confidence { get; set; }
        public string Reasoning { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public List<string> SubfolderPath { get; set; } = new();
    }
}