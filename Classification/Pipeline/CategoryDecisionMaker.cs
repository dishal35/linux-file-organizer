using System.Linq;
using VaultKeeper.Classification.Models;

namespace VaultKeeper.Classification.Pipeline
{
    /// <summary>
    /// Step 5: Category Decision Making
    /// Makes final classification decision based on scores and confidence thresholds
    /// </summary>
    public static class CategoryDecisionMaker
    {
        // Minimum confidence threshold as specified in requirements
        private const double MinimumConfidenceThreshold = 0.7;

        /// <summary>
        /// Make final category decision based on scores
        /// </summary>
        /// <param name="categoryScores">Scored categories from weighted scorer</param>
        /// <returns>Final classification decision</returns>
        public static (string? category, double confidence, string explanation) MakeDecision(
            System.Collections.Generic.List<CategoryScore> categoryScores)
        {
            if (!categoryScores.Any())
            {
                return (null, 0.0, "No category scores available");
            }

            // Get highest scoring category
            var topCategory = categoryScores.First();
            var secondCategory = categoryScores.Skip(1).FirstOrDefault();

            // Check minimum confidence threshold
            if (topCategory.Score < MinimumConfidenceThreshold)
            {
                return (null, topCategory.Score, 
                    $"Confidence {topCategory.Score:F2} below threshold {MinimumConfidenceThreshold:F2}. " +
                    $"Top candidate: {topCategory.Category}");
            }

            // Check for ambiguous results (scores too close)
            if (secondCategory != null && (topCategory.Score - secondCategory.Score) < 0.2)
            {
                return (null, topCategory.Score,
                    $"Ambiguous classification: {topCategory.Category} ({topCategory.Score:F2}) vs " +
                    $"{secondCategory.Category} ({secondCategory.Score:F2})");
            }

            // Generate explanation
            var explanation = GenerateExplanation(topCategory);

            return (topCategory.Category, topCategory.Score, explanation);
        }

        /// <summary>
        /// Generate human-readable explanation for the classification decision
        /// </summary>
        /// <param name="categoryScore">Winning category score</param>
        /// <returns>Detailed explanation of why this category was chosen</returns>
        private static string GenerateExplanation(CategoryScore categoryScore)
        {
            var explanation = $"Classified as {categoryScore.Category} (confidence: {categoryScore.Score:F2})\n";
            
            var breakdown = categoryScore.Breakdown;
            
            // Add scoring breakdown
            if (breakdown.SubjectScore > 0)
                explanation += $"• Subject match contributed {breakdown.SubjectScore * 0.4:F2} points\n";
            
            if (breakdown.DocumentTypeScore > 0)
                explanation += $"• Document type contributed {breakdown.DocumentTypeScore * 0.3:F2} points\n";
            
            if (breakdown.DomainScore > 0)
                explanation += $"• Domain hint contributed {breakdown.DomainScore * 0.2:F2} points\n";
            
            if (breakdown.NumericScore > 0)
                explanation += $"• Numeric context contributed {breakdown.NumericScore * 0.1:F2} points\n";

            // Add applied rules
            if (breakdown.AppliedRules.Any())
            {
                explanation += "\nRules applied:\n";
                foreach (var rule in breakdown.AppliedRules)
                {
                    explanation += $"• {rule}\n";
                }
            }

            return explanation.Trim();
        }

        /// <summary>
        /// Check if classification meets quality standards
        /// </summary>
        /// <param name="confidence">Classification confidence</param>
        /// <param name="signals">Original signals</param>
        /// <returns>True if classification is reliable</returns>
        public static bool IsHighQualityClassification(double confidence, ExtractedSignals signals)
        {
            // High confidence threshold
            if (confidence >= 0.9)
                return true;

            // Medium confidence with strong signals
            if (confidence >= 0.7 && HasStrongSignals(signals))
                return true;

            return false;
        }

        /// <summary>
        /// Check if signals are strong enough to trust medium confidence
        /// </summary>
        /// <param name="signals">Extracted signals</param>
        /// <returns>True if signals are strong</returns>
        private static bool HasStrongSignals(ExtractedSignals signals)
        {
            // Strong subject match
            if (!string.IsNullOrEmpty(signals.Subject))
                return true;

            // Strong document type + domain agreement
            if (!string.IsNullOrEmpty(signals.DocumentType) && 
                !string.IsNullOrEmpty(signals.DomainHint))
                return true;

            // Multiple matched keywords
            if (signals.MatchedKeywords.Count >= 2)
                return true;

            return false;
        }

        /// <summary>
        /// Suggest improvements for low-confidence classifications
        /// </summary>
        /// <param name="signals">Extracted signals</param>
        /// <param name="confidence">Current confidence</param>
        /// <returns>Suggestions for better classification</returns>
        public static string SuggestImprovements(ExtractedSignals signals, double confidence)
        {
            var suggestions = new System.Collections.Generic.List<string>();

            if (string.IsNullOrEmpty(signals.Subject) && string.IsNullOrEmpty(signals.DocumentType))
            {
                suggestions.Add("Include subject or document type keywords in filename");
            }

            if (signals.MatchedKeywords.Count == 0)
            {
                suggestions.Add("Use more descriptive keywords that match classification vocabularies");
            }

            if (confidence < 0.3)
            {
                suggestions.Add("Filename is too generic - add specific context keywords");
            }

            if (suggestions.Any())
            {
                return "Suggestions for better classification:\n• " + string.Join("\n• ", suggestions);
            }

            return "Classification confidence could be improved with more specific keywords.";
        }
    }
}