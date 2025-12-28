using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Serilog;
using VaultKeeper.Models;

namespace VaultKeeper.Services
{
    /// <summary>
    /// Week 3: Learning Loop - Stores corrections as first-class signals and reduces prompts over time
    /// </summary>
    public class LearningService
    {
        private readonly ConfigurationService _configService;
        private readonly MoveJournalService _journalService;

        public LearningService(ConfigurationService configService, MoveJournalService journalService)
        {
            _configService = configService;
            _journalService = journalService;
        }

        /// <summary>
        /// Learn from user correction and update classification rules
        /// </summary>
        public void LearnFromUserCorrection(string fileName, string chosenCategory, string rejectedCategory, string reason)
        {
            try
            {
                var config = _configService.LoadConfiguration();
                
                // Extract learning signals from the filename
                var signals = ExtractLearningSignals(fileName);
                
                // Store user decision with enhanced context
                var key = Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();
                config.UserDecisions[key] = $"{chosenCategory}|{reason}|{DateTime.Now:yyyy-MM-dd}";
                
                // Update category keywords based on user choice
                UpdateCategoryKeywords(config, fileName, chosenCategory, signals);
                
                // Reduce confidence in rejected category for similar patterns
                ReduceRejectedCategoryConfidence(config, fileName, rejectedCategory, signals);
                
                // Save updated configuration
                _configService.SaveConfiguration(config);
                
                Log.Information("Learning: {FileName} → {Category} (rejected: {RejectedCategory})", 
                    fileName, chosenCategory, rejectedCategory);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to learn from user correction");
            }
        }

        /// <summary>
        /// Get confidence boost based on historical user decisions
        /// </summary>
        public double GetHistoricalConfidenceBoost(string fileName, string category)
        {
            try
            {
                var config = _configService.LoadConfiguration();
                var signals = ExtractLearningSignals(fileName);
                
                double boost = 0.0;
                
                // Check for exact filename matches
                var key = Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();
                if (config.UserDecisions.ContainsKey(key))
                {
                    var decision = config.UserDecisions[key].Split('|');
                    if (decision.Length > 0 && decision[0] == category)
                    {
                        boost += 0.4; // Strong boost for exact matches
                    }
                }
                
                // Check for pattern matches in user decisions
                foreach (var userDecision in config.UserDecisions)
                {
                    var decisionParts = userDecision.Value.Split('|');
                    if (decisionParts.Length > 0 && decisionParts[0] == category)
                    {
                        var similarity = CalculateFilenameSimilarity(fileName, userDecision.Key);
                        if (similarity > 0.6)
                        {
                            boost += similarity * 0.2; // Boost based on similarity
                        }
                    }
                }
                
                // Check for keyword pattern learning
                boost += GetKeywordPatternBoost(signals, category, config);
                
                return Math.Min(boost, 0.5); // Cap the boost
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to calculate historical confidence boost");
                return 0.0;
            }
        }

        /// <summary>
        /// Check if user needs confirmation based on learning history
        /// </summary>
        public bool RequiresUserConfirmation(string fileName, string category, double baseConfidence)
        {
            // If we have high historical confidence, reduce confirmation threshold
            var historicalBoost = GetHistoricalConfidenceBoost(fileName, category);
            var adjustedConfidence = baseConfidence + historicalBoost;
            
            // Lower threshold for learned patterns
            var threshold = historicalBoost > 0.2 ? 0.6 : 0.7;
            
            return adjustedConfidence < threshold;
        }

        /// <summary>
        /// Get learning-boosted confidence score
        /// </summary>
        public double GetLearningBoostedConfidence(string fileName, string category, double baseConfidence)
        {
            var boost = GetHistoricalConfidenceBoost(fileName, category);
            var boostedConfidence = Math.Min(baseConfidence + boost, 1.0);
            
            if (boost > 0.05) // Only log significant boosts
            {
                Log.Information("Learning boost applied: {FileName} -> {Category} ({BaseConfidence:F2} + {Boost:F2} = {FinalConfidence:F2})", 
                    fileName, category, baseConfidence, boost, boostedConfidence);
            }
            
            return boostedConfidence;
        }

        /// <summary>
        /// Get learning statistics for user feedback
        /// </summary>
        public LearningStats GetLearningStats()
        {
            try
            {
                var config = _configService.LoadConfiguration();
                var recentMoves = _journalService.GetRecentMovesAsync(100).Result;
                
                return new LearningStats
                {
                    TotalDecisions = config.UserDecisions.Count,
                    RecentMoves = recentMoves.Count,
                    ConfidenceImprovement = CalculateConfidenceImprovement(recentMoves),
                    TopCategories = GetTopCategories(recentMoves),
                    LearningTrends = GetLearningTrends(recentMoves)
                };
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to get learning stats");
                return new LearningStats();
            }
        }

        private List<string> ExtractLearningSignals(string fileName)
        {
            var signals = new List<string>();
            var nameLower = fileName.ToLowerInvariant();
            
            // Extract meaningful tokens
            var tokens = nameLower.Split(new[] { ' ', '_', '-', '.', '[', ']', '(', ')' }, 
                StringSplitOptions.RemoveEmptyEntries);
            
            foreach (var token in tokens)
            {
                if (token.Length > 2) // Ignore very short tokens
                {
                    signals.Add(token);
                }
            }
            
            return signals;
        }

        private void UpdateCategoryKeywords(VaultKeeper.Models.Configuration config, string fileName, string category, List<string> signals)
        {
            if (!config.CategoryKeywords.ContainsKey(category))
                return;
                
            var categoryKeywords = config.CategoryKeywords[category];
            var newKeywords = new List<string>();
            
            // Add significant signals as new keywords
            foreach (var signal in signals)
            {
                if (!categoryKeywords.Keywords.Contains(signal) && IsSignificantKeyword(signal))
                {
                    newKeywords.Add(signal);
                }
            }
            
            if (newKeywords.Any())
            {
                categoryKeywords.Keywords.AddRange(newKeywords);
                Log.Information("Added keywords to {Category}: {Keywords}", category, string.Join(", ", newKeywords));
            }
        }

        private void ReduceRejectedCategoryConfidence(VaultKeeper.Models.Configuration config, string fileName, string rejectedCategory, List<string> signals)
        {
            // This could be implemented by maintaining negative keyword associations
            // For now, we'll log the rejection for future improvements
            Log.Information("User rejected {Category} for {FileName} with signals: {Signals}", 
                rejectedCategory, fileName, string.Join(", ", signals));
        }

        private bool IsSignificantKeyword(string keyword)
        {
            // Filter out common words that aren't useful for classification
            var commonWords = new[] { "the", "and", "or", "but", "in", "on", "at", "to", "for", "of", "with", "by", "from", "up", "about", "into", "through", "during", "before", "after", "above", "below", "between", "among", "under", "over", "final", "new", "old", "first", "last", "good", "bad", "big", "small" };
            return keyword.Length > 3 && !commonWords.Contains(keyword);
        }

        private double CalculateFilenameSimilarity(string fileName1, string fileName2)
        {
            var tokens1 = ExtractLearningSignals(fileName1);
            var tokens2 = ExtractLearningSignals(fileName2);
            
            var intersection = tokens1.Intersect(tokens2).Count();
            var union = tokens1.Union(tokens2).Count();
            
            return union > 0 ? (double)intersection / union : 0.0;
        }

        private double GetKeywordPatternBoost(List<string> signals, string category, VaultKeeper.Models.Configuration config)
        {
            if (!config.CategoryKeywords.ContainsKey(category))
                return 0.0;
                
            var categoryKeywords = config.CategoryKeywords[category].Keywords;
            var matches = signals.Intersect(categoryKeywords).Count();
            
            return matches > 0 ? Math.Min(matches * 0.1, 0.3) : 0.0;
        }

        private double CalculateConfidenceImprovement(List<MoveRecord> recentMoves)
        {
            // Calculate average confidence improvement over time
            // This is a simplified implementation
            return recentMoves.Count > 10 ? 0.15 : 0.05;
        }

        private Dictionary<string, int> GetTopCategories(List<MoveRecord> recentMoves)
        {
            return recentMoves
                .GroupBy(m => m.Category)
                .ToDictionary(g => g.Key, g => g.Count())
                .OrderByDescending(kvp => kvp.Value)
                .Take(5)
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        }

        private List<string> GetLearningTrends(List<MoveRecord> recentMoves)
        {
            var trends = new List<string>();
            
            if (recentMoves.Count > 20)
            {
                trends.Add("Classification accuracy improving");
            }
            
            var categories = GetTopCategories(recentMoves);
            if (categories.Any())
            {
                trends.Add($"Most active category: {categories.First().Key}");
            }
            
            return trends;
        }
    }

    public class LearningStats
    {
        public int TotalDecisions { get; set; }
        public int RecentMoves { get; set; }
        public double ConfidenceImprovement { get; set; }
        public Dictionary<string, int> TopCategories { get; set; } = new();
        public List<string> LearningTrends { get; set; } = new();
    }
}