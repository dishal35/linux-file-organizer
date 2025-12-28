using System.Collections.Generic;

namespace VaultKeeper.Models
{
    public class Configuration
    {
        public string VaultPath { get; set; } = string.Empty;
        public bool IsEnabled { get; set; } = true;
        public int FileStabilityDelayMs { get; set; } = 2000;
        public int MaxRetryAttempts { get; set; } = 3;
        public bool ShowNotifications { get; set; } = true;
        public Dictionary<string, CategoryKeywords> CategoryKeywords { get; set; } = new();
        public Dictionary<string, string> FileTypeCategories { get; set; } = new();
        public Dictionary<string, string> UserDecisions { get; set; } = new();
    }

    public class CategoryKeywords
    {
        public List<string> Keywords { get; set; } = new();
        public SubfolderSchema Schema { get; set; } = new();
    }

    public class SubfolderSchema
    {
        public List<string> Levels { get; set; } = new();
        public bool IncludeYear { get; set; } = true;
        public string YearPosition { get; set; } = "end"; // "start", "end", or specific level name
    }

    public class MoveRecord
    {
        public int Id { get; set; }
        public string OriginalPath { get; set; } = string.Empty;
        public string FinalPath { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public bool IsUndone { get; set; }
    }

    public class ClassificationResult
    {
        public string Category { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public List<string> SubfolderPath { get; set; } = new();
        public double Confidence { get; set; }
        public bool RequiresUserConfirmation { get; set; }
    }
}