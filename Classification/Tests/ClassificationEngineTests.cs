using System;
using System.Linq;
using VaultKeeper.Classification;
using VaultKeeper.Classification.Pipeline;

namespace VaultKeeper.Classification.Tests
{
    /// <summary>
    /// Comprehensive unit tests for the filename classification engine
    /// Tests each pipeline stage and end-to-end classification
    /// </summary>
    public static class ClassificationEngineTests
    {
        /// <summary>
        /// Run all tests and return results
        /// </summary>
        /// <returns>Test results summary</returns>
        public static string RunAllTests()
        {
            var results = new System.Collections.Generic.List<string>();
            
            results.Add("=== Filename Classification Engine Tests ===\n");
            
            // Test each pipeline stage
            results.Add(TestFilenameNormalizer());
            results.Add(TestFilenameTokenizer());
            results.Add(TestSignalExtractor());
            results.Add(TestWeightedScorer());
            results.Add(TestCategoryDecisionMaker());
            
            // Test end-to-end classification
            results.Add(TestEndToEndClassification());
            results.Add(TestEdgeCases());
            
            return string.Join("\n", results);
        }

        /// <summary>
        /// Test filename normalization
        /// </summary>
        private static string TestFilenameNormalizer()
        {
            var results = new System.Collections.Generic.List<string>
            {
                "--- Testing Filename Normalizer ---"
            };

            var testCases = new[]
            {
                ("DSA_Assignment_3_FINAL_v2.pdf", "dsa assignment 3"),
                ("Math-Notes.Chapter-5.COPY.docx", "math notes chapter 5"),
                ("Resume_v3_LATEST_NEW.pdf", "resume"),
                ("Gym_Bill_January_2025.jpg", "gym bill january 2025"),
                ("", ""),
                ("document.pdf", "document")
            };

            foreach (var (input, expected) in testCases)
            {
                var actual = FilenameNormalizer.Normalize(input);
                var status = actual == expected ? "✓" : "✗";
                results.Add($"{status} '{input}' → '{actual}' (expected: '{expected}')");
            }

            return string.Join("\n", results) + "\n";
        }

        /// <summary>
        /// Test filename tokenization
        /// </summary>
        private static string TestFilenameTokenizer()
        {
            var results = new System.Collections.Generic.List<string>
            {
                "--- Testing Filename Tokenizer ---"
            };

            var testCases = new[]
            {
                ("dsa assignment 3", new[] { "dsa", "assignment", "3", "data structures" }),
                ("math notes chapter 5", new[] { "math", "notes", "chapter", "5" }),
                ("", new string[0])
            };

            foreach (var (input, expectedTokens) in testCases)
            {
                var tokens = FilenameTokenizer.Tokenize(input);
                var hasExpectedTokens = expectedTokens.All(et => tokens.Contains(et, StringComparer.OrdinalIgnoreCase));
                var status = hasExpectedTokens ? "✓" : "✗";
                results.Add($"{status} '{input}' → [{string.Join(", ", tokens)}]");
            }

            return string.Join("\n", results) + "\n";
        }

        /// <summary>
        /// Test signal extraction
        /// </summary>
        private static string TestSignalExtractor()
        {
            var results = new System.Collections.Generic.List<string>
            {
                "--- Testing Signal Extractor ---"
            };

            var testCases = new[]
            {
                (new[] { "dsa", "assignment", "3" }, "Data Structures", "Assignment", "College"),
                (new[] { "resume", "google", "final" }, null, "Resume", "Work"),
                (new[] { "gym", "bill", "january" }, null, "Health", "Personal"),
                (new[] { "document", "file" }, null, null, null)
            };

            foreach (var (tokens, expectedSubject, expectedDocType, expectedDomain) in testCases)
            {
                var signals = SignalExtractor.ExtractSignals(tokens.ToList());
                
                var subjectMatch = signals.Subject == expectedSubject;
                var docTypeMatch = signals.DocumentType == expectedDocType;
                var domainMatch = signals.DomainHint == expectedDomain;
                
                var status = subjectMatch && docTypeMatch && domainMatch ? "✓" : "✗";
                results.Add($"{status} [{string.Join(", ", tokens)}] → Subject: {signals.Subject}, DocType: {signals.DocumentType}, Domain: {signals.DomainHint}");
            }

            return string.Join("\n", results) + "\n";
        }

        /// <summary>
        /// Test weighted scoring
        /// </summary>
        private static string TestWeightedScorer()
        {
            var results = new System.Collections.Generic.List<string>
            {
                "--- Testing Weighted Scorer ---"
            };

            // Test with strong academic signals
            var academicSignals = new Models.ExtractedSignals
            {
                Subject = "Data Structures",
                DocumentType = "Assignment",
                DomainHint = "College",
                NumericContext = new System.Collections.Generic.List<string> { "sequence" }
            };

            var scores = WeightedScorer.ScoreCategories(academicSignals);
            var topScore = scores.First();
            
            var status = topScore.Category == "College" && topScore.Score > 0.7 ? "✓" : "✗";
            results.Add($"{status} Academic signals → {topScore.Category} ({topScore.Score:F2})");

            return string.Join("\n", results) + "\n";
        }

        /// <summary>
        /// Test category decision making
        /// </summary>
        private static string TestCategoryDecisionMaker()
        {
            var results = new System.Collections.Generic.List<string>
            {
                "--- Testing Category Decision Maker ---"
            };

            // Test high confidence decision
            var highConfidenceScores = new System.Collections.Generic.List<Models.CategoryScore>
            {
                new() { Category = "College", Score = 0.9, Breakdown = new Models.ScoringBreakdown() },
                new() { Category = "Work", Score = 0.2, Breakdown = new Models.ScoringBreakdown() },
                new() { Category = "Personal", Score = 0.1, Breakdown = new Models.ScoringBreakdown() }
            };

            var (category, confidence, explanation) = CategoryDecisionMaker.MakeDecision(highConfidenceScores);
            var status = category == "College" && confidence >= 0.7 ? "✓" : "✗";
            results.Add($"{status} High confidence → {category} ({confidence:F2})");

            // Test low confidence rejection
            var lowConfidenceScores = new System.Collections.Generic.List<Models.CategoryScore>
            {
                new() { Category = "College", Score = 0.5, Breakdown = new Models.ScoringBreakdown() },
                new() { Category = "Work", Score = 0.4, Breakdown = new Models.ScoringBreakdown() },
                new() { Category = "Personal", Score = 0.3, Breakdown = new Models.ScoringBreakdown() }
            };

            var (lowCategory, lowConfidence, lowExplanation) = CategoryDecisionMaker.MakeDecision(lowConfidenceScores);
            var lowStatus = lowCategory == null && lowConfidence < 0.7 ? "✓" : "✗";
            results.Add($"{lowStatus} Low confidence → {lowCategory ?? "null"} ({lowConfidence:F2})");

            return string.Join("\n", results) + "\n";
        }

        /// <summary>
        /// Test end-to-end classification
        /// </summary>
        private static string TestEndToEndClassification()
        {
            var results = new System.Collections.Generic.List<string>
            {
                "--- Testing End-to-End Classification ---"
            };

            var engine = new FilenameClassificationEngine();

            var testCases = new[]
            {
                ("DSA_Assignment_1.pdf", "College", "Strong academic signals"),
                ("Math_Notes_Chapter5.pdf", "College", "Subject + document type"),
                ("Resume_Google_2025.docx", "Work", "Work document + company"),
                ("Gym_Bill_January.pdf", "Personal", "Personal document type"),
                ("Meeting_Notes_Project.docx", "Work", "Work document type"),
                ("Family_Photo_Vacation.jpg", "Personal", "Personal context"),
                ("document.pdf", null, "Generic filename - should reject"),
                ("file123.txt", null, "No meaningful signals")
            };

            foreach (var (filename, expectedCategory, description) in testCases)
            {
                var decision = engine.ClassifyFilename(filename);
                var status = decision.TopLevelCategory == expectedCategory ? "✓" : "✗";
                results.Add($"{status} '{filename}' → {decision.TopLevelCategory ?? "null"} ({decision.Confidence:F2}) - {description}");
            }

            return string.Join("\n", results) + "\n";
        }

        /// <summary>
        /// Test edge cases and error handling
        /// </summary>
        private static string TestEdgeCases()
        {
            var results = new System.Collections.Generic.List<string>
            {
                "--- Testing Edge Cases ---"
            };

            var engine = new FilenameClassificationEngine();

            var edgeCases = new[]
            {
                ("", "Empty filename"),
                ("   ", "Whitespace only"),
                ("a.pdf", "Single character"),
                ("123.txt", "Numbers only"),
                ("UPPERCASE_FILE.PDF", "All uppercase"),
                ("file-with-many_separators.and.dots.pdf", "Multiple separators"),
                ("résumé_français.pdf", "Non-ASCII characters"),
                ("very_long_filename_with_many_words_that_might_cause_issues.pdf", "Very long filename")
            };

            foreach (var (filename, description) in edgeCases)
            {
                try
                {
                    var decision = engine.ClassifyFilename(filename);
                    var status = decision != null ? "✓" : "✗";
                    results.Add($"{status} {description}: '{filename}' → {decision.TopLevelCategory ?? "null"}");
                }
                catch (Exception ex)
                {
                    results.Add($"✗ {description}: '{filename}' → Exception: {ex.Message}");
                }
            }

            return string.Join("\n", results) + "\n";
        }

        /// <summary>
        /// Performance test with many classifications
        /// </summary>
        public static string RunPerformanceTest()
        {
            var engine = new FilenameClassificationEngine();
            var testFiles = new[]
            {
                "DSA_Assignment_1.pdf", "Math_Notes.docx", "Resume_Final.pdf",
                "Gym_Bill.jpg", "Project_Report.docx", "Family_Photo.png"
            };

            var startTime = DateTime.Now;
            
            for (int i = 0; i < 1000; i++)
            {
                foreach (var file in testFiles)
                {
                    engine.QuickClassify(file);
                }
            }
            
            var elapsed = DateTime.Now - startTime;
            var classificationsPerSecond = (1000 * testFiles.Length) / elapsed.TotalSeconds;
            
            return $"Performance Test: {classificationsPerSecond:F0} classifications/second";
        }
    }
}