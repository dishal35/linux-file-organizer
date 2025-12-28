using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using VaultKeeper.Models;
using VaultKeeper.Services;

namespace VaultKeeper.UI
{
    public partial class MoveHistoryForm : Form
    {
        private readonly MoveJournalService _journalService;
        private ListView _historyListView = null!;
        private Button _undoButton = null!;
        private Button _explainButton = null!;
        private Button _refreshButton = null!;
        private Button _closeButton = null!;

        public MoveHistoryForm(MoveJournalService journalService)
        {
            _journalService = journalService;
            InitializeComponent();
            LoadMoveHistory();
        }

        private void InitializeComponent()
        {
            Text = "Move History";
            Size = new System.Drawing.Size(800, 500);
            StartPosition = FormStartPosition.CenterScreen;

            // History list view
            _historyListView = new ListView
            {
                Location = new System.Drawing.Point(12, 12),
                Size = new System.Drawing.Size(760, 380),
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                MultiSelect = false
            };

            _historyListView.Columns.Add("Timestamp", 120);
            _historyListView.Columns.Add("File", 200);
            _historyListView.Columns.Add("Category", 100);
            _historyListView.Columns.Add("Reason", 200);
            _historyListView.Columns.Add("Status", 80);
            _historyListView.Columns.Add("Final Path", 200);

            _historyListView.SelectedIndexChanged += OnSelectionChanged;
            Controls.Add(_historyListView);

            // Buttons
            var buttonY = 410;

            _undoButton = new Button
            {
                Text = "Undo Selected",
                Location = new System.Drawing.Point(12, buttonY),
                Size = new System.Drawing.Size(100, 30),
                Enabled = false
            };
            _undoButton.Click += OnUndoClick;
            Controls.Add(_undoButton);

            _explainButton = new Button
            {
                Text = "Explain Move",
                Location = new System.Drawing.Point(125, buttonY),
                Size = new System.Drawing.Size(100, 30),
                Enabled = false
            };
            _explainButton.Click += OnExplainClick;
            Controls.Add(_explainButton);

            _refreshButton = new Button
            {
                Text = "Refresh",
                Location = new System.Drawing.Point(550, buttonY),
                Size = new System.Drawing.Size(75, 30)
            };
            _refreshButton.Click += OnRefreshClick;
            Controls.Add(_refreshButton);

            _closeButton = new Button
            {
                Text = "Close",
                Location = new System.Drawing.Point(635, buttonY),
                Size = new System.Drawing.Size(75, 30),
                DialogResult = DialogResult.OK
            };
            Controls.Add(_closeButton);

            AcceptButton = _closeButton;
        }

        private async void LoadMoveHistory()
        {
            try
            {
                _historyListView.Items.Clear();
                var moves = await _journalService.GetRecentMovesAsync(100);

                foreach (var move in moves)
                {
                    var item = new ListViewItem(move.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"));
                    item.SubItems.Add(System.IO.Path.GetFileName(move.OriginalPath));
                    item.SubItems.Add(move.Category);
                    item.SubItems.Add(move.Reason);
                    item.SubItems.Add(move.IsUndone ? "Undone" : "Active");
                    item.SubItems.Add(move.FinalPath);
                    item.Tag = move;

                    if (move.IsUndone)
                    {
                        item.ForeColor = System.Drawing.Color.Gray;
                    }

                    _historyListView.Items.Add(item);
                }

                if (_historyListView.Items.Count == 0)
                {
                    var emptyItem = new ListViewItem("No moves recorded yet");
                    emptyItem.SubItems.Add("");
                    emptyItem.SubItems.Add("");
                    emptyItem.SubItems.Add("");
                    emptyItem.SubItems.Add("");
                    emptyItem.SubItems.Add("");
                    _historyListView.Items.Add(emptyItem);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading move history:\n{ex.Message}", 
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnSelectionChanged(object? sender, EventArgs e)
        {
            var hasSelection = _historyListView.SelectedItems.Count > 0;
            var selectedMove = hasSelection ? _historyListView.SelectedItems[0].Tag as MoveRecord : null;
            
            _undoButton.Enabled = hasSelection && selectedMove != null && !selectedMove.IsUndone;
            _explainButton.Enabled = hasSelection && selectedMove != null;
        }

        private async void OnUndoClick(object? sender, EventArgs e)
        {
            if (_historyListView.SelectedItems.Count == 0)
                return;

            var selectedMove = _historyListView.SelectedItems[0].Tag as MoveRecord;
            if (selectedMove == null || selectedMove.IsUndone)
                return;

            var result = MessageBox.Show(
                $"Are you sure you want to undo this move?\n\n" +
                $"File: {System.IO.Path.GetFileName(selectedMove.OriginalPath)}\n" +
                $"From: {selectedMove.FinalPath}\n" +
                $"Back to: Inbox folder",
                "Confirm Undo", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                try
                {
                    var success = await _journalService.UndoMoveAsync(selectedMove.Id);
                    if (success)
                    {
                        MessageBox.Show("Move undone successfully.", "Success", 
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        LoadMoveHistory(); // Refresh the list
                    }
                    else
                    {
                        MessageBox.Show("Failed to undo move. The file may have been moved or deleted.", 
                            "Undo Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error undoing move:\n{ex.Message}", 
                        "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private async void OnExplainClick(object? sender, EventArgs e)
        {
            if (_historyListView.SelectedItems.Count == 0)
                return;

            var selectedMove = _historyListView.SelectedItems[0].Tag as MoveRecord;
            if (selectedMove == null)
                return;

            try
            {
                var explanation = await _journalService.GetMoveExplanationAsync(selectedMove.FinalPath);
                MessageBox.Show(explanation, "Move Explanation", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error getting move explanation:\n{ex.Message}", 
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnRefreshClick(object? sender, EventArgs e)
        {
            LoadMoveHistory();
        }
    }
}