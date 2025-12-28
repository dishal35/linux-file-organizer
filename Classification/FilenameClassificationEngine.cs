using System;
using VaultKeeper.Classification.Models;
using VaultKeeper.Classification.Pipeline;

namespace VaultKeeper.Classification
{
    /// <summary>
    /// Main entry point for filename-based classification
    /// Orchestrates the complete classification pipeline
    /// </summary>
    public class FilenameClassificationEngine
    {
        /// <summary>
        /// Classify a filename using the complete pipeline
        /// </summary>
        /// <param name="filename">Original filename with extension</param>
        /// <returns>Complete classification decision</returns>
        public ClassificationDecision ClassifyFilename(string filename)
        {
            try
            {
                // Step 1: Normalize filename
                var normalizedFilename = FilenameNormalizer.Normalize(filename);
                
                // Step 2: Tokenize
                var tokens = FilenameTokenizer.Tokenize(normalizedFilename);
                
                // Step 3: Extract signals
                var signals = SignalExtractor.ExtractSignals(tokens);
                
                // Step 4: Score categories
                var categoryScores = WeightedScorer.ScoreCategories(signals);
                
                // Step 5: Make decision
                var (category, confidence, explanation) = CategoryDecisionMaker.MakeDecision(categoryScores);
                
                // Step 6: Build decision object
                return new ClassificationDecision
                {
                    OriginalFilename = filename,
                    NormalizedFilename = normalizedFilename,
                    Tokens = tokens,
                    Signals = signals,
                    TopLevelCategory = category,
                    Confidence = confidence,
                    ClassificationSource = "filename",
                    Explanation = explanation
                };
            }
            catch (Exception ex)
            {
                // Return safe failure state
                return new ClassificationDecision
                {
                    OriginalFilename = filename,
                    NormalizedFilename = string.Empty,
                    Tokens = new System.Collections.Generic.List<string>(),
                    Signals = new ExtractedSignals(),
                    TopLevelCategory = null,
                    Confidence = 0.0,
                    ClassificationSource = "filename",
                    Explanation = $"Classification failed: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// Quick classification for simple use cases
        /// </summary>
        /// <param name="filename">Filename to classify</param>
        /// <returns>Category name or null if confidence too low</returns>
        public string? QuickClassify(string filename)
        {
            var decision = ClassifyFilename(filename);
            return decision.TopLevelCategory;
        }

        /// <summary>
        /// Get detailed classification with explanation
        /// </summary>
        /// <param name="filename">Filename to classify</param>
        /// <returns>Tuple of category, confidence, and explanation</returns>
        public (string? category, double confidence, string explanation) ClassifyWithDetails(string filename)
        {
            var decision = ClassifyFilename(filename);
            return (decision.TopLevelCategory, decision.Confidence, decision.Explanation);
        }

        /// <summary>
        /// Check if filename can be classified with high confidence
        /// </summary>
        /// <param name="filename">Filename to check</param>
        /// <returns>True if classification is reliable</returns>
        public bool CanClassifyReliably(string filename)
        {
            var decision = ClassifyFilename(filename);
            return CategoryDecisionMaker.IsHighQualityClassification(decision.Confidence, decision.Signals);
        }

        /// <summary>
        /// Get suggestions for improving classification
        /// </summary>
        /// <param name="filename">Filename to analyze</param>
        /// <returns>Suggestions for better naming</returns>
        public string GetImprovementSuggestions(string filename)
        {
            var decision = ClassifyFilename(filename);
            return CategoryDecisionMaker.SuggestImprovements(decision.Signals, decision.Confidence);
        }

        /// <summary>
        /// Validate that the classification engine is working correctly
        /// </summary>
        /// <returns>True if engine passes basic validation</returns>
        public bool ValidateEngine()
        {
            try
            {
                // Test with known good examples
                var testCases = new[]
                {
                    ("DSA_Assignment_1.pdf", "College"),
                    ("Resume_Final.docx", "Work"),
                    ("Gym_Bill_January.pdf", "Personal")
                };

                foreach (var (testFile, expectedCategory) in testCases)
                {
                    var result = ClassifyFilename(testFile);
                    if (result.TopLevelCategory != expectedCategory)
                    {
                        return false;
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}