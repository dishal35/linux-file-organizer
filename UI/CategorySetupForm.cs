using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using VaultKeeper.Models;
using VaultKeeper.Services;

namespace VaultKeeper.UI
{
    /// <summary>
    /// Enhanced setup form that lets users define their own categories
    /// </summary>
    public partial class CategorySetupForm : Form
    {
        private readonly ConfigurationService _configService;
        private TextBox _vaultPathTextBox = null!;
        private Button _browseButton = null!;
        private CheckedListBox _categoryListBox = null!;
        private TextBox _customCategoryTextBox = null!;
        private Button _addCustomButton = null!;
        private Button _okButton = null!;
        private Button _cancelButton = null!;
        private Label _instructionLabel = null!;
        private Label _categoryLabel = null!;
        private Dictionary<string, List<string>> _categoryKeywords = new();

        public CategorySetupForm(ConfigurationService configService)
        {
            _configService = configService;
            InitializeComponent();
            SetupDefaultCategories();
        }

        private void InitializeComponent()
        {
            Text = "VaultKeeper Setup - Choose Your Categories";
            Size = new Size(600, 500);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            // Instruction label
            _instructionLabel = new Label
            {
                Text = "Welcome to VaultKeeper!\n\n" +
                       "1. Choose a folder for your Vault\n" +
                       "2. Select the categories you want VaultKeeper to organize files into\n" +
                       "3. Add any custom categories specific to your needs",
                Location = new Point(20, 20),
                Size = new Size(550, 80),
                AutoSize = false
            };
            Controls.Add(_instructionLabel);

            // Vault path selection
            var pathLabel = new Label
            {
                Text = "Vault Folder:",
                Location = new Point(20, 110),
                Size = new Size(80, 23),
                TextAlign = ContentAlignment.MiddleLeft
            };
            Controls.Add(pathLabel);

            _vaultPathTextBox = new TextBox
            {
                Location = new Point(110, 110),
                Size = new Size(380, 23),
                ReadOnly = true
            };
            Controls.Add(_vaultPathTextBox);

            _browseButton = new Button
            {
                Text = "Browse...",
                Location = new Point(500, 110),
                Size = new Size(70, 23)
            };
            _browseButton.Click += OnBrowseClick;
            Controls.Add(_browseButton);

            // Category selection
            _categoryLabel = new Label
            {
                Text = "Select categories for file organization:",
                Location = new Point(20, 150),
                Size = new Size(300, 23),
                TextAlign = ContentAlignment.MiddleLeft
            };
            Controls.Add(_categoryLabel);

            _categoryListBox = new CheckedListBox
            {
                Location = new Point(20, 180),
                Size = new Size(250, 200),
                CheckOnClick = true
            };
            Controls.Add(_categoryListBox);

            // Custom category section
            var customLabel = new Label
            {
                Text = "Add custom category:",
                Location = new Point(290, 180),
                Size = new Size(150, 23),
                TextAlign = ContentAlignment.MiddleLeft
            };
            Controls.Add(customLabel);

            _customCategoryTextBox = new TextBox
            {
                Location = new Point(290, 210),
                Size = new Size(150, 23),
                PlaceholderText = "e.g., Travel, Finance, Health"
            };
            Controls.Add(_customCategoryTextBox);

            _addCustomButton = new Button
            {
                Text = "Add",
                Location = new Point(450, 210),
                Size = new Size(50, 23)
            };
            _addCustomButton.Click += OnAddCustomClick;
            Controls.Add(_addCustomButton);

            // Category descriptions
            var descriptionLabel = new Label
            {
                Text = "Category descriptions:\n\n" +
                       "• College: Academic files, assignments, notes\n" +
                       "• Work: Professional documents, resumes, contracts\n" +
                       "• Personal: Bills, receipts, personal documents\n" +
                       "• Travel: Tickets, bookings, itineraries\n" +
                       "• Finance: Bank statements, tax documents\n" +
                       "• Health: Medical records, insurance\n" +
                       "• Photos: Images and media files",
                Location = new Point(290, 250),
                Size = new Size(280, 130),
                AutoSize = false
            };
            Controls.Add(descriptionLabel);

            // Buttons
            _okButton = new Button
            {
                Text = "Create Vault",
                Location = new Point(415, 420),
                Size = new Size(100, 30),
                DialogResult = DialogResult.OK,
                Enabled = false
            };
            _okButton.Click += OnOkClick;
            Controls.Add(_okButton);

            _cancelButton = new Button
            {
                Text = "Cancel",
                Location = new Point(525, 420),
                Size = new Size(75, 30),
                DialogResult = DialogResult.Cancel
            };
            Controls.Add(_cancelButton);

            AcceptButton = _okButton;
            CancelButton = _cancelButton;

            // Enable OK button when both path and categories are selected
            _vaultPathTextBox.TextChanged += ValidateForm;
            _categoryListBox.ItemCheck += ValidateForm;
        }

        private void SetupDefaultCategories()
        {
            var defaultCategories = new Dictionary<string, List<string>>
            {
                ["College"] = new() { "notes", "assignment", "exam", "lecture", "homework", "study", "course", "class", "dsa", "algorithm", "math", "physics", "chemistry", "unit", "chapter", "research", "paper" },
                ["Work"] = new() { "resume", "cv", "offer", "company", "project", "meeting", "presentation", "report", "contract", "invoice", "salary", "job", "career", "interview", "business", "professional" },
                ["Personal"] = new() { "bill", "receipt", "invoice", "personal", "home", "family", "document", "tax", "insurance", "bank", "statement" },
                ["Travel"] = new() { "travel", "vacation", "trip", "flight", "hotel", "booking", "boarding", "pass", "ticket", "passport", "visa", "itinerary", "reservation" },
                ["Finance"] = new() { "finance", "money", "investment", "budget", "expense", "income", "tax", "bank", "statement", "account", "loan", "mortgage" },
                ["Health"] = new() { "health", "medical", "doctor", "hospital", "insurance", "prescription", "appointment", "clinic", "dental", "vision" },
                ["Photos"] = new() { "photo", "image", "picture", "album", "camera", "memory", "wedding", "birthday", "vacation" }
            };

            _categoryKeywords = defaultCategories;

            foreach (var category in defaultCategories.Keys)
            {
                _categoryListBox.Items.Add(category);
            }

            // Pre-select common categories
            var commonCategories = new[] { "College", "Work", "Personal" };
            for (int i = 0; i < _categoryListBox.Items.Count; i++)
            {
                if (commonCategories.Contains(_categoryListBox.Items[i].ToString()))
                {
                    _categoryListBox.SetItemChecked(i, true);
                }
            }
        }

        private void OnBrowseClick(object? sender, EventArgs e)
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Select a folder to use as your VaultKeeper Vault",
                UseDescriptionForTitle = true,
                ShowNewFolderButton = true
            };

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                _vaultPathTextBox.Text = dialog.SelectedPath;
                ValidateForm(sender, e);
            }
        }

        private void OnAddCustomClick(object? sender, EventArgs e)
        {
            var customCategory = _customCategoryTextBox.Text.Trim();
            if (string.IsNullOrEmpty(customCategory))
                return;

            // Check if category already exists
            if (_categoryListBox.Items.Cast<string>().Any(item => 
                item.Equals(customCategory, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show($"Category '{customCategory}' already exists.", "Duplicate Category", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Add to list and keywords
            _categoryListBox.Items.Add(customCategory);
            _categoryListBox.SetItemChecked(_categoryListBox.Items.Count - 1, true);
            
            // Generate keywords for custom category
            var keywords = GenerateKeywordsForCategory(customCategory);
            _categoryKeywords[customCategory] = keywords;

            _customCategoryTextBox.Clear();
            ValidateForm(sender, e);

            MessageBox.Show($"Added '{customCategory}' category with keywords: {string.Join(", ", keywords.Take(5))}...", 
                "Category Added", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private List<string> GenerateKeywordsForCategory(string categoryName)
        {
            var keywords = new List<string> { categoryName.ToLowerInvariant() };
            
            // Add common related keywords based on category name
            switch (categoryName.ToLowerInvariant())
            {
                case "music":
                    keywords.AddRange(new[] { "song", "album", "artist", "mp3", "audio", "playlist" });
                    break;
                case "books":
                    keywords.AddRange(new[] { "book", "novel", "author", "reading", "literature", "pdf", "ebook" });
                    break;
                case "recipes":
                    keywords.AddRange(new[] { "recipe", "cooking", "food", "ingredient", "kitchen", "meal" });
                    break;
                case "hobbies":
                    keywords.AddRange(new[] { "hobby", "craft", "diy", "project", "creative", "art" });
                    break;
                case "sports":
                    keywords.AddRange(new[] { "sport", "game", "team", "match", "training", "fitness" });
                    break;
                default:
                    // For unknown categories, try to infer from the name
                    if (categoryName.ToLowerInvariant().Contains("tax"))
                        keywords.AddRange(new[] { "tax", "irs", "return", "deduction", "income" });
                    else if (categoryName.ToLowerInvariant().Contains("legal"))
                        keywords.AddRange(new[] { "legal", "law", "contract", "agreement", "court" });
                    break;
            }
            
            return keywords;
        }

        private void ValidateForm(object? sender, EventArgs e)
        {
            var hasPath = !string.IsNullOrEmpty(_vaultPathTextBox.Text);
            var hasCategories = _categoryListBox.CheckedItems.Count > 0;
            
            _okButton.Enabled = hasPath && hasCategories;
        }

        private void OnOkClick(object? sender, EventArgs e)
        {
            try
            {
                var vaultPath = _vaultPathTextBox.Text;
                var selectedCategories = _categoryListBox.CheckedItems.Cast<string>().ToList();

                if (string.IsNullOrEmpty(vaultPath))
                {
                    MessageBox.Show("Please select a vault folder.", "Error", 
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!selectedCategories.Any())
                {
                    MessageBox.Show("Please select at least one category.", "Error", 
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Create the vault directory structure
                System.IO.Directory.CreateDirectory(vaultPath);
                var inboxPath = System.IO.Path.Combine(vaultPath, "Inbox");
                System.IO.Directory.CreateDirectory(inboxPath);

                // Create selected category folders
                foreach (var category in selectedCategories)
                {
                    var categoryPath = System.IO.Path.Combine(vaultPath, category);
                    System.IO.Directory.CreateDirectory(categoryPath);
                }

                // Create configuration with user's selected categories
                var config = CreateConfigurationFromUserSelection(vaultPath, selectedCategories);
                _configService.SaveConfiguration(config);

                var categoriesList = string.Join(", ", selectedCategories);
                MessageBox.Show($"VaultKeeper has been set up successfully!\n\n" +
                               $"Vault folder: {vaultPath}\n" +
                               $"Categories: {categoriesList}\n\n" +
                               "You can now start dropping files into the Inbox folder.",
                               "Setup Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error setting up VaultKeeper:\n{ex.Message}", 
                    "Setup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private VaultKeeper.Models.Configuration CreateConfigurationFromUserSelection(string vaultPath, List<string> selectedCategories)
        {
            var config = new VaultKeeper.Models.Configuration
            {
                VaultPath = vaultPath,
                CategoryKeywords = new Dictionary<string, CategoryKeywords>(),
                FileTypeCategories = new Dictionary<string, string>()
            };

            // Add selected categories with their keywords
            foreach (var category in selectedCategories)
            {
                if (_categoryKeywords.TryGetValue(category, out var keywords))
                {
                    config.CategoryKeywords[category] = new CategoryKeywords
                    {
                        Keywords = keywords,
                        Schema = CreateSchemaForCategory(category)
                    };
                }
            }

            // Set up file type mappings based on selected categories
            SetupFileTypeMappings(config, selectedCategories);

            return config;
        }

        private SubfolderSchema CreateSchemaForCategory(string category)
        {
            return category.ToLowerInvariant() switch
            {
                "college" => new SubfolderSchema
                {
                    Levels = new List<string> { "Subject", "Type" },
                    IncludeYear = true,
                    YearPosition = "end"
                },
                "work" => new SubfolderSchema
                {
                    Levels = new List<string> { "Project", "Type" },
                    IncludeYear = false,
                    YearPosition = "end"
                },
                "travel" => new SubfolderSchema
                {
                    Levels = new List<string> { "Destination", "Type" },
                    IncludeYear = true,
                    YearPosition = "start"
                },
                "photos" => new SubfolderSchema
                {
                    Levels = new List<string> { "Event", "Date" },
                    IncludeYear = true,
                    YearPosition = "start"
                },
                _ => new SubfolderSchema
                {
                    Levels = new List<string> { "Type" },
                    IncludeYear = true,
                    YearPosition = "end"
                }
            };
        }

        private void SetupFileTypeMappings(VaultKeeper.Models.Configuration config, List<string> selectedCategories)
        {
            // Default mappings
            var defaultCategory = selectedCategories.Contains("Personal") ? "Personal" : selectedCategories.First();
            
            config.FileTypeCategories[".pdf"] = defaultCategory;
            config.FileTypeCategories[".docx"] = defaultCategory;
            config.FileTypeCategories[".doc"] = defaultCategory;
            config.FileTypeCategories[".txt"] = defaultCategory;

            // Specific mappings based on available categories
            if (selectedCategories.Contains("Photos"))
            {
                config.FileTypeCategories[".jpg"] = "Photos";
                config.FileTypeCategories[".jpeg"] = "Photos";
                config.FileTypeCategories[".png"] = "Photos";
                config.FileTypeCategories[".gif"] = "Photos";
            }
            else if (selectedCategories.Contains("Personal"))
            {
                config.FileTypeCategories[".jpg"] = "Personal";
                config.FileTypeCategories[".jpeg"] = "Personal";
                config.FileTypeCategories[".png"] = "Personal";
            }

            if (selectedCategories.Contains("Work"))
            {
                config.FileTypeCategories[".xlsx"] = "Work";
                config.FileTypeCategories[".pptx"] = "Work";
            }

            if (selectedCategories.Contains("College"))
            {
                config.FileTypeCategories[".pptx"] = "College"; // Override if both Work and College exist
            }
        }
    }
}