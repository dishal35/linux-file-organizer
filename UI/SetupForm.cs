using System;
using System.IO;
using System.Windows.Forms;
using VaultKeeper.Services;

namespace VaultKeeper.UI
{
    public partial class SetupForm : Form
    {
        private readonly ConfigurationService _configService;
        private TextBox _vaultPathTextBox = null!;
        private Button _browseButton = null!;
        private Button _okButton = null!;
        private Button _cancelButton = null!;
        private Label _instructionLabel = null!;

        public SetupForm(ConfigurationService configService)
        {
            _configService = configService;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text = "VaultKeeper Setup";
            Size = new System.Drawing.Size(500, 250);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            // Instruction label
            _instructionLabel = new Label
            {
                Text = "Welcome to VaultKeeper!\n\n" +
                       "Please select a folder to use as your Vault. VaultKeeper will:\n" +
                       "• Create an 'Inbox' folder for dropping files\n" +
                       "• Organize files into your manually created top-level folders\n" +
                       "• Never modify files outside the Vault folder",
                Location = new System.Drawing.Point(20, 20),
                Size = new System.Drawing.Size(450, 100),
                AutoSize = false
            };
            Controls.Add(_instructionLabel);

            // Vault path selection
            var pathLabel = new Label
            {
                Text = "Vault Folder:",
                Location = new System.Drawing.Point(20, 140),
                Size = new System.Drawing.Size(80, 23),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            };
            Controls.Add(pathLabel);

            _vaultPathTextBox = new TextBox
            {
                Location = new System.Drawing.Point(110, 140),
                Size = new System.Drawing.Size(280, 23),
                ReadOnly = true
            };
            Controls.Add(_vaultPathTextBox);

            _browseButton = new Button
            {
                Text = "Browse...",
                Location = new System.Drawing.Point(400, 140),
                Size = new System.Drawing.Size(70, 23)
            };
            _browseButton.Click += OnBrowseClick;
            Controls.Add(_browseButton);

            // Buttons
            _okButton = new Button
            {
                Text = "OK",
                Location = new System.Drawing.Point(315, 180),
                Size = new System.Drawing.Size(75, 23),
                DialogResult = DialogResult.OK,
                Enabled = false
            };
            _okButton.Click += OnOkClick;
            Controls.Add(_okButton);

            _cancelButton = new Button
            {
                Text = "Cancel",
                Location = new System.Drawing.Point(395, 180),
                Size = new System.Drawing.Size(75, 23),
                DialogResult = DialogResult.Cancel
            };
            Controls.Add(_cancelButton);

            AcceptButton = _okButton;
            CancelButton = _cancelButton;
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
                _okButton.Enabled = !string.IsNullOrEmpty(dialog.SelectedPath);
            }
        }

        private void OnOkClick(object? sender, EventArgs e)
        {
            try
            {
                var vaultPath = _vaultPathTextBox.Text;
                if (string.IsNullOrEmpty(vaultPath))
                {
                    MessageBox.Show("Please select a vault folder.", "Error", 
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Create the vault directory structure
                Directory.CreateDirectory(vaultPath);
                var inboxPath = Path.Combine(vaultPath, "Inbox");
                Directory.CreateDirectory(inboxPath);

                // Save configuration
                _configService.UpdateVaultPath(vaultPath);

                MessageBox.Show($"VaultKeeper has been set up successfully!\n\n" +
                               $"Vault folder: {vaultPath}\n" +
                               $"Inbox folder: {inboxPath}\n\n" +
                               "You can now create your top-level folders (like College, Work, Personal) " +
                               "in the Vault folder and start dropping files into the Inbox.",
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
    }
}