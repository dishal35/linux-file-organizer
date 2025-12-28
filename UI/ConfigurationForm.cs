using System;
using System.Windows.Forms;
using VaultKeeper.Services;

namespace VaultKeeper.UI
{
    public partial class ConfigurationForm : Form
    {
        private readonly ConfigurationService _configService;
        private TextBox _vaultPathTextBox = null!;
        private CheckBox _enabledCheckBox = null!;
        private CheckBox _notificationsCheckBox = null!;
        private NumericUpDown _stabilityDelayNumeric = null!;
        private Button _okButton = null!;
        private Button _cancelButton = null!;

        public ConfigurationForm(ConfigurationService configService)
        {
            _configService = configService;
            InitializeComponent();
            LoadConfiguration();
        }

        private void InitializeComponent()
        {
            Text = "VaultKeeper Configuration";
            Size = new System.Drawing.Size(450, 300);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var y = 20;

            // Vault path
            var vaultLabel = new Label
            {
                Text = "Vault Folder:",
                Location = new System.Drawing.Point(20, y),
                Size = new System.Drawing.Size(100, 23),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            };
            Controls.Add(vaultLabel);

            _vaultPathTextBox = new TextBox
            {
                Location = new System.Drawing.Point(130, y),
                Size = new System.Drawing.Size(280, 23),
                ReadOnly = true
            };
            Controls.Add(_vaultPathTextBox);

            y += 40;

            // Enabled checkbox
            _enabledCheckBox = new CheckBox
            {
                Text = "Enable automatic file organization",
                Location = new System.Drawing.Point(20, y),
                Size = new System.Drawing.Size(300, 23),
                Checked = true
            };
            Controls.Add(_enabledCheckBox);

            y += 30;

            // Notifications checkbox
            _notificationsCheckBox = new CheckBox
            {
                Text = "Show notifications when files are organized",
                Location = new System.Drawing.Point(20, y),
                Size = new System.Drawing.Size(300, 23),
                Checked = true
            };
            Controls.Add(_notificationsCheckBox);

            y += 40;

            // File stability delay
            var stabilityLabel = new Label
            {
                Text = "File stability delay (ms):",
                Location = new System.Drawing.Point(20, y),
                Size = new System.Drawing.Size(150, 23),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            };
            Controls.Add(stabilityLabel);

            _stabilityDelayNumeric = new NumericUpDown
            {
                Location = new System.Drawing.Point(180, y),
                Size = new System.Drawing.Size(80, 23),
                Minimum = 500,
                Maximum = 10000,
                Value = 2000,
                Increment = 500
            };
            Controls.Add(_stabilityDelayNumeric);

            var stabilityHelpLabel = new Label
            {
                Text = "Time to wait for file writes to complete",
                Location = new System.Drawing.Point(270, y),
                Size = new System.Drawing.Size(160, 23),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                ForeColor = System.Drawing.SystemColors.GrayText
            };
            Controls.Add(stabilityHelpLabel);

            y += 60;

            // Buttons
            _okButton = new Button
            {
                Text = "OK",
                Location = new System.Drawing.Point(270, y),
                Size = new System.Drawing.Size(75, 23),
                DialogResult = DialogResult.OK
            };
            _okButton.Click += OnOkClick;
            Controls.Add(_okButton);

            _cancelButton = new Button
            {
                Text = "Cancel",
                Location = new System.Drawing.Point(350, y),
                Size = new System.Drawing.Size(75, 23),
                DialogResult = DialogResult.Cancel
            };
            Controls.Add(_cancelButton);

            AcceptButton = _okButton;
            CancelButton = _cancelButton;
        }

        private void LoadConfiguration()
        {
            try
            {
                var config = _configService.LoadConfiguration();
                _vaultPathTextBox.Text = config.VaultPath;
                _enabledCheckBox.Checked = config.IsEnabled;
                _notificationsCheckBox.Checked = config.ShowNotifications;
                _stabilityDelayNumeric.Value = config.FileStabilityDelayMs;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading configuration:\n{ex.Message}", 
                    "Configuration Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnOkClick(object? sender, EventArgs e)
        {
            try
            {
                var config = _configService.LoadConfiguration();
                config.IsEnabled = _enabledCheckBox.Checked;
                config.ShowNotifications = _notificationsCheckBox.Checked;
                config.FileStabilityDelayMs = (int)_stabilityDelayNumeric.Value;

                _configService.SaveConfiguration(config);

                MessageBox.Show("Configuration saved successfully.", "VaultKeeper", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving configuration:\n{ex.Message}", 
                    "Configuration Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}