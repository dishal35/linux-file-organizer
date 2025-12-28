using System;
using System.Collections.Generic;
using System.Linq;
using VaultKeeper.Classification.Models;

namespace VaultKeeper.Classification.Pipeline
{
    /// <summary>
    /// Step 4: Weighted Scoring System
    /// Applies explicit weights to signals and computes category scores
    /// </summary>
    public static class WeightedScorer
    {
        // Explicit weights as specified in requirements
        private const double SubjectWeight = 0.4;
        private const double DocumentTypeWeight = 0.3;
        private const double DomainWeight = 0.2;
        private const double NumericWeight = 0.1;

        /// <summary>
        /// Score all categories based on extracted signals
        /// </summary>
        /// <param name="signals">Extracted signals from filename</param>
        /// <returns>List of category scores with breakdown</returns>
        public static List<CategoryScore> ScoreCategories(ExtractedSignals signals)
        {
            var categoryScores = new List<CategoryScore>
            {
                ScoreCategory("College", signals),
                ScoreCategory("Work", signals),
                ScoreCategory("Personal", signals)
            };

            return categoryScores.OrderByDescending(cs => cs.Score).ToList();
        }

        /// <summary>
        /// Score a specific category against the signals
        /// </summary>
        /// <param name="category">Category to score</param>
        /// <param name="signals">Extracted signals</param>
        /// <returns>Category score with detailed breakdown</returns>
        private static CategoryScore ScoreCategory(string category, ExtractedSignals signals)
        {
            var breakdown = new ScoringBreakdown();
            var appliedRules = new List<string>();

            // Subject score (0.4 weight)
            breakdown.SubjectScore = ScoreSubject(category, signals, appliedRules);

            // Document type score (0.3 weight)
            breakdown.DocumentTypeScore = ScoreDocumentType(category, signals, appliedRules);

            // Domain score (0.2 weight)
            breakdown.DomainScore = ScoreDomain(category, signals, appliedRules);

            // Numeric context score (0.1 weight)
            breakdown.NumericScore = ScoreNumericContext(category, signals, appliedRules);

            // Calculate total score (additive, capped at 1.0)
            breakdown.TotalScore = Math.Min(1.0,
                breakdown.SubjectScore * SubjectWeight +
                breakdown.DocumentTypeScore * DocumentTypeWeight +
                breakdown.DomainScore * DomainWeight +
                breakdown.NumericScore * NumericWeight);

            // Apply conflict penalties
            breakdown.TotalScore = ApplyConflictPenalties(breakdown.TotalScore, category, signals, appliedRules);

            breakdown.AppliedRules = appliedRules;

            return new CategoryScore
            {
                Category = category,
                Score = breakdown.TotalScore,
                Breakdown = breakdown
            };
        }

        /// <summary>
        /// Score subject match for category
        /// </summary>
        private static double ScoreSubject(string category, ExtractedSignals signals, List<string> appliedRules)
        {
            if (string.IsNullOrEmpty(signals.Subject))
                return 0.0;

            switch (category)
            {
                case "College":
                    // Academic subjects strongly indicate College
                    appliedRules.Add($"Subject match: {signals.Subject} → College");
                    return 1.0;

                case "Work":
                case "Personal":
                    // Academic subjects don't match Work/Personal
                    return 0.0;

                default:
                    return 0.0;
            }
        }

        /// <summary>
        /// Score document type match for category
        /// </summary>
        private static double ScoreDocumentType(string category, ExtractedSignals signals, List<string> appliedRules)
        {
            if (string.IsNullOrEmpty(signals.DocumentType))
                return 0.0;

            var docType = signals.DocumentType;

            switch (category)
            {
                case "College":
                    if (IsAcademicDocumentType(docType))
                    {
                        appliedRules.Add($"Academic document type: {docType} → College");
                        return 1.0;
                    }
                    return 0.0;

                case "Work":
                    if (IsWorkDocumentType(docType))
                    {
                        appliedRules.Add($"Work document type: {docType} → Work");
                        return 1.0;
                    }
                    return 0.0;

                case "Personal":
                    if (IsPersonalDocumentType(docType))
                    {
                        appliedRules.Add($"Personal document type: {docType} → Personal");
                        return 1.0;
                    }
                    return 0.0;

                default:
                    return 0.0;
            }
        }

        /// <summary>
        /// Score domain hint match for category
        /// </summary>
        private static double ScoreDomain(string category, ExtractedSignals signals, List<string> appliedRules)
        {
            if (string.IsNullOrEmpty(signals.DomainHint))
                return 0.0;

            if (signals.DomainHint.Equals(category, StringComparison.OrdinalIgnoreCase))
            {
                appliedRules.Add($"Domain hint: {signals.DomainHint} → {category}");
                return 1.0;
            }

            return 0.0;
        }

        /// <summary>
        /// Score numeric context for category
        /// </summary>
        private static double ScoreNumericContext(string category, ExtractedSignals signals, List<string> appliedRules)
        {
            if (!signals.NumericContext.Any())
                return 0.0;

            double score = 0.0;

            // Sequence numbers (1, 2, 3) suggest academic assignments
            if (signals.NumericContext.Contains("sequence") && category == "College")
            {
                appliedRules.Add("Sequence numbers suggest academic assignment");
                score += 0.5;
            }

            // Year context provides mild positive signal
            if (signals.NumericContext.Contains("year"))
            {
                appliedRules.Add("Year context provides organization hint");
                score += 0.2;
            }

            // Month context suggests personal documents (bills, etc.)
            if (signals.NumericContext.Contains("month") && category == "Personal")
            {
                appliedRules.Add("Month context suggests personal documents");
                score += 0.3;
            }

            return Math.Min(1.0, score);
        }

        /// <summary>
        /// Apply penalties for conflicting signals
        /// </summary>
        private static double ApplyConflictPenalties(double baseScore, string category, ExtractedSignals signals, List<string> appliedRules)
        {
            double penaltyFactor = 1.0;

            // Detect conflicting domain hints
            if (!string.IsNullOrEmpty(signals.DomainHint) && 
                !signals.DomainHint.Equals(category, StringComparison.OrdinalIgnoreCase))
            {
                penaltyFactor *= 0.7; // 30% penalty for domain conflict
                appliedRules.Add($"Domain conflict penalty: {signals.DomainHint} vs {category}");
            }

            // Detect conflicting document types
            if (HasConflictingDocumentType(category, signals.DocumentType))
            {
                penaltyFactor *= 0.8; // 20% penalty for document type conflict
                appliedRules.Add($"Document type conflict penalty: {signals.DocumentType} vs {category}");
            }

            return baseScore * penaltyFactor;
        }

        /// <summary>
        /// Check if document type is academic
        /// </summary>
        private static bool IsAcademicDocumentType(string docType)
        {
            var academicTypes = new[] { "Notes", "Assignment", "Lab", "Exam", "Quiz", "Lecture", "Presentation", "Project", "Tutorial", "Syllabus", "Schedule" };
            return academicTypes.Contains(docType, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Check if document type is work-related
        /// </summary>
        private static bool IsWorkDocumentType(string docType)
        {
            var workTypes = new[] { "Resume", "Offer Letter", "Contract", "Invoice", "Receipt", "Report", "Meeting Notes", "Proposal", "Specification", "Requirements", "Documentation", "Manual", "Guide", "Policy", "Procedure" };
            return workTypes.Contains(docType, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Check if document type is personal
        /// </summary>
        private static bool IsPersonalDocumentType(string docType)
        {
            var personalTypes = new[] { "Bill", "Health", "Insurance", "Travel", "Family", "Photos", "Finance" };
            return personalTypes.Contains(docType, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Check if document type conflicts with category
        /// </summary>
        private static bool HasConflictingDocumentType(string category, string? docType)
        {
            if (string.IsNullOrEmpty(docType))
                return false;

            return category switch
            {
                "College" => IsWorkDocumentType(docType) || IsPersonalDocumentType(docType),
                "Work" => IsAcademicDocumentType(docType) || IsPersonalDocumentType(docType),
                "Personal" => IsAcademicDocumentType(docType) || IsWorkDocumentType(docType),
                _ => false
            };
        }
    }
}