using System.Collections.Generic;

namespace VaultKeeper.Classification.Models
{
    /// <summary>
    /// Structured decision object returned by the filename classifier
    /// </summary>
    public class ClassificationDecision
    {
        public string OriginalFilename { get; set; } = string.Empty;
        public string NormalizedFilename { get; set; } = string.Empty;
        public List<string> Tokens { get; set; } = new();
        public ExtractedSignals Signals { get; set; } = new();
        public string? TopLevelCategory { get; set; }
        public double Confidence { get; set; }
        public string ClassificationSource { get; set; } = "filename";
        public string Explanation { get; set; } = string.Empty;
    }

    /// <summary>
    /// Signals extracted from filename tokens
    /// </summary>
    public class ExtractedSignals
    {
        public string? Subject { get; set; }
        public string? DocumentType { get; set; }
        public string? DomainHint { get; set; }
        public List<string> NumericContext { get; set; } = new();
        public List<string> MatchedKeywords { get; set; } = new();
    }

    /// <summary>
    /// Scoring breakdown for explainability
    /// </summary>
    public class ScoringBreakdown
    {
        public double SubjectScore { get; set; }
        public double DocumentTypeScore { get; set; }
        public double DomainScore { get; set; }
        public double NumericScore { get; set; }
        public double TotalScore { get; set; }
        public List<string> AppliedRules { get; set; } = new();
    }

    /// <summary>
    /// Category scoring result
    /// </summary>
    public class CategoryScore
    {
        public string Category { get; set; } = string.Empty;
        public double Score { get; set; }
        public ScoringBreakdown Breakdown { get; set; } = new();
    }
}