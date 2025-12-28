using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using VaultKeeper.Models;

namespace VaultKeeper.UI
{
    /// <summary>
    /// Week 2: Enhanced suggestion panel with ranked destinations and inline reasoning
    /// </summary>
    public class SuggestionPanel : UserControl
    {
        private readonly List<ClassificationSuggestion> _suggestions = new();
        private ClassificationSuggestion? _selectedSuggestion;
        
        public event EventHandler<SuggestionSelectedEventArgs>? SuggestionSelected;
        public event EventHandler<SuggestionConfirmedEventArgs>? SuggestionConfirmed;

        public SuggestionPanel()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            BackColor = Color.White;
            BorderStyle = BorderStyle.FixedSingle;
            AutoScroll = true;
            Padding = new Padding(8);
        }

        public void ShowSuggestions(string fileName, List<ClassificationSuggestion> suggestions)
        {
            _suggestions.Clear();
            _suggestions.AddRange(suggestions.OrderByDescending(s => s.Confidence));
            
            Controls.Clear();
            
            // Header
            var headerLabel = new Label
            {
                Text = $"Where should '{fileName}' go?",
                Font = new Font(Font, FontStyle.Bold),
                ForeColor = Color.DarkBlue,
                AutoSize = true,
                Location = new Point(8, 8)
            };
            Controls.Add(headerLabel);

            var y = 35;
            
            // Create suggestion cards
            for (int i = 0; i < _suggestions.Count && i < 4; i++) // Show top 4 suggestions
            {
                var suggestion = _suggestions[i];
                var card = CreateSuggestionCard(suggestion, i == 0, y);
                Controls.Add(card);
                y += card.Height + 8;
            }

            // Custom destination option
            var customCard = CreateCustomDestinationCard(y);
            Controls.Add(customCard);
        }

        private Panel CreateSuggestionCard(ClassificationSuggestion suggestion, bool isTopChoice, int y)
        {
            var card = new Panel
            {
                Location = new Point(8, y),
                Size = new Size(Width - 32, 80),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = isTopChoice ? Color.LightGreen : Color.LightGray,
                Cursor = Cursors.Hand,
                Tag = suggestion
            };

            // Confidence indicator
            var confidenceBar = new Panel
            {
                Location = new Point(4, 4),
                Size = new Size((int)(card.Width * 0.8 * suggestion.Confidence), 4),
                BackColor = GetConfidenceColor(suggestion.Confidence)
            };
            card.Controls.Add(confidenceBar);

            // Destination path
            var pathLabel = new Label
            {
                Text = $"📁 {suggestion.Category}/{string.Join("/", suggestion.SubfolderPath)}",
                Font = new Font(Font, FontStyle.Bold),
                Location = new Point(8, 12),
                Size = new Size(card.Width - 80, 20),
                ForeColor = Color.DarkBlue
            };
            card.Controls.Add(pathLabel);

            // Confidence score
            var confidenceLabel = new Label
            {
                Text = $"{suggestion.Confidence:P0}",
                Font = new Font(Font, FontStyle.Bold),
                Location = new Point(card.Width - 60, 12),
                Size = new Size(50, 20),
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = GetConfidenceColor(suggestion.Confidence)
            };
            card.Controls.Add(confidenceLabel);

            // Reasoning
            var reasoningLabel = new Label
            {
                Text = $"💡 {suggestion.Reasoning}",
                Location = new Point(8, 35),
                Size = new Size(card.Width - 16, 40),
                ForeColor = Color.DarkGreen,
                Font = new Font(Font.FontFamily, Font.Size - 1)
            };
            card.Controls.Add(reasoningLabel);

            // Click handlers
            card.Click += (s, e) => SelectSuggestion(suggestion);
            card.DoubleClick += (s, e) => ConfirmSuggestion(suggestion);

            // Hover effects
            card.MouseEnter += (s, e) => card.BackColor = Color.LightBlue;
            card.MouseLeave += (s, e) => card.BackColor = isTopChoice ? Color.LightGreen : Color.LightGray;

            return card;
        }

        private Panel CreateCustomDestinationCard(int y)
        {
            var card = new Panel
            {
                Location = new Point(8, y),
                Size = new Size(Width - 32, 60),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.LightYellow,
                Cursor = Cursors.Hand
            };

            var icon = new Label
            {
                Text = "🎯",
                Font = new Font(Font.FontFamily, 16),
                Location = new Point(8, 15),
                Size = new Size(30, 30)
            };
            card.Controls.Add(icon);

            var label = new Label
            {
                Text = "Choose different destination...",
                Font = new Font(Font, FontStyle.Italic),
                Location = new Point(45, 20),
                Size = new Size(200, 20),
                ForeColor = Color.DarkOrange
            };
            card.Controls.Add(label);

            card.Click += (s, e) => ShowCustomDestinationDialog();

            return card;
        }

        private Color GetConfidenceColor(double confidence)
        {
            if (confidence >= 0.8) return Color.Green;
            if (confidence >= 0.6) return Color.Orange;
            return Color.Red;
        }

        private void SelectSuggestion(ClassificationSuggestion suggestion)
        {
            _selectedSuggestion = suggestion;
            SuggestionSelected?.Invoke(this, new SuggestionSelectedEventArgs(suggestion));
        }

        private void ConfirmSuggestion(ClassificationSuggestion suggestion)
        {
            SuggestionConfirmed?.Invoke(this, new SuggestionConfirmedEventArgs(suggestion));
        }

        private void ShowCustomDestinationDialog()
        {
            // TODO: Implement custom destination picker
            MessageBox.Show("Custom destination picker coming in Week 3!", "Feature Preview", 
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    public class ClassificationSuggestion
    {
        public string Category { get; set; } = string.Empty;
        public List<string> SubfolderPath { get; set; } = new();
        public double Confidence { get; set; }
        public string Reasoning { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty; // "keywords", "filetype", "user_history"
    }

    public class SuggestionSelectedEventArgs : EventArgs
    {
        public ClassificationSuggestion Suggestion { get; }
        public SuggestionSelectedEventArgs(ClassificationSuggestion suggestion)
        {
            Suggestion = suggestion;
        }
    }

    public class SuggestionConfirmedEventArgs : EventArgs
    {
        public ClassificationSuggestion Suggestion { get; }
        public SuggestionConfirmedEventArgs(ClassificationSuggestion suggestion)
        {
            Suggestion = suggestion;
        }
    }
}