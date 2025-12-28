using System.Collections.Generic;
using System.Linq;
using VaultKeeper.Classification.Models;
using VaultKeeper.Classification.Vocabularies;

namespace VaultKeeper.Classification.Pipeline
{
    /// <summary>
    /// Step 3: Signal Extraction
    /// Extracts meaningful signals from tokens using controlled vocabularies
    /// Does NOT resolve conflicts - that happens in scoring phase
    /// </summary>
    public static class SignalExtractor
    {
        /// <summary>
        /// Extract all possible signals from tokens
        /// </summary>
        /// <param name="tokens">Tokens from tokenization step</param>
        /// <returns>Extracted signals with potential conflicts</returns>
        public static ExtractedSignals ExtractSignals(List<string> tokens)
        {
            var signals = new ExtractedSignals();
            
            // Extract subject signals
            signals.Subject = ExtractSubject(tokens);
            
            // Extract document type signals
            signals.DocumentType = ExtractDocumentType(tokens);
            
            // Extract domain hints
            signals.DomainHint = ExtractDomainHint(tokens);
            
            // Extract numeric context
            signals.NumericContext = ExtractNumericContext(tokens);
            
            // Track all matched keywords for explainability
            signals.MatchedKeywords = ExtractMatchedKeywords(tokens);
            
            return signals;
        }

        /// <summary>
        /// Extract subject from academic subject vocabulary
        /// </summary>
        /// <param name="tokens">Input tokens</param>
        /// <returns>Matched subject or null</returns>
        private static string? ExtractSubject(List<string> tokens)
        {
            // Check for exact matches first
            foreach (var token in tokens)
            {
                if (ControlledVocabularies.AcademicSubjects.TryGetValue(token, out var subject))
                {
                    return subject;
                }
            }
            
            // Check for partial matches in bigrams
            var bigrams = tokens.Where(t => t.Contains(' ')).ToList();
            foreach (var bigram in bigrams)
            {
                if (ControlledVocabularies.AcademicSubjects.TryGetValue(bigram, out var subject))
                {
                    return subject;
                }
            }
            
            return null;
        }

        /// <summary>
        /// Extract document type from all document type vocabularies
        /// Priority: Academic > Work > Personal
        /// </summary>
        /// <param name="tokens">Input tokens</param>
        /// <returns>Matched document type or null</returns>
        private static string? ExtractDocumentType(List<string> tokens)
        {
            // Try academic document types first (highest priority for students)
            foreach (var token in tokens)
            {
                if (ControlledVocabularies.AcademicDocumentTypes.TryGetValue(token, out var docType))
                {
                    return docType;
                }
            }
            
            // Try work document types
            foreach (var token in tokens)
            {
                if (ControlledVocabularies.WorkDocumentTypes.TryGetValue(token, out var docType))
                {
                    return docType;
                }
            }
            
            // Try personal document types
            foreach (var token in tokens)
            {
                if (ControlledVocabularies.PersonalDocumentTypes.TryGetValue(token, out var docType))
                {
                    return docType;
                }
            }
            
            return null;
        }

        /// <summary>
        /// Extract domain hints that suggest category
        /// </summary>
        /// <param name="tokens">Input tokens</param>
        /// <returns>Domain hint or null</returns>
        private static string? ExtractDomainHint(List<string> tokens)
        {
            // Check domain hint keywords
            foreach (var token in tokens)
            {
                if (ControlledVocabularies.DomainHints.TryGetValue(token, out var domain))
                {
                    return domain;
                }
            }
            
            // Check company names (suggests Work)
            foreach (var token in tokens)
            {
                if (ControlledVocabularies.CompanyNames.Contains(token))
                {
                    return "Work";
                }
            }
            
            return null;
        }

        /// <summary>
        /// Extract numeric context for additional scoring
        /// </summary>
        /// <param name="tokens">Input tokens</param>
        /// <returns>List of numeric context indicators</returns>
        private static List<string> ExtractNumericContext(List<string> tokens)
        {
            var numericContext = new List<string>();
            
            foreach (var token in tokens)
            {
                if (ControlledVocabularies.NumericPatterns.TryGetValue(token, out var pattern))
                {
                    numericContext.Add(pattern);
                }
                
                // Check for assignment/chapter numbers
                if (int.TryParse(token, out var number) && number >= 1 && number <= 20)
                {
                    numericContext.Add("sequence");
                }
            }
            
            return numericContext.Distinct().ToList();
        }

        /// <summary>
        /// Extract all matched keywords for explainability
        /// </summary>
        /// <param name="tokens">Input tokens</param>
        /// <returns>List of all keywords that matched any vocabulary</returns>
        private static List<string> ExtractMatchedKeywords(List<string> tokens)
        {
            var matchedKeywords = new List<string>();
            
            foreach (var token in tokens)
            {
                // Check all vocabularies
                if (ControlledVocabularies.AcademicSubjects.ContainsKey(token) ||
                    ControlledVocabularies.AcademicDocumentTypes.ContainsKey(token) ||
                    ControlledVocabularies.WorkDocumentTypes.ContainsKey(token) ||
                    ControlledVocabularies.PersonalDocumentTypes.ContainsKey(token) ||
                    ControlledVocabularies.DomainHints.ContainsKey(token) ||
                    ControlledVocabularies.CompanyNames.Contains(token))
                {
                    matchedKeywords.Add(token);
                }
            }
            
            return matchedKeywords.Distinct().ToList();
        }

        /// <summary>
        /// Determine if signals suggest academic content
        /// </summary>
        /// <param name="signals">Extracted signals</param>
        /// <returns>True if signals strongly suggest academic content</returns>
        public static bool SuggestsAcademic(ExtractedSignals signals)
        {
            return !string.IsNullOrEmpty(signals.Subject) ||
                   (signals.DocumentType != null && ControlledVocabularies.AcademicDocumentTypes.ContainsValue(signals.DocumentType)) ||
                   signals.DomainHint == "College";
        }

        /// <summary>
        /// Determine if signals suggest work content
        /// </summary>
        /// <param name="signals">Extracted signals</param>
        /// <returns>True if signals strongly suggest work content</returns>
        public static bool SuggestsWork(ExtractedSignals signals)
        {
            return (signals.DocumentType != null && ControlledVocabularies.WorkDocumentTypes.ContainsValue(signals.DocumentType)) ||
                   signals.DomainHint == "Work" ||
                   signals.MatchedKeywords.Any(k => ControlledVocabularies.CompanyNames.Contains(k));
        }

        /// <summary>
        /// Determine if signals suggest personal content
        /// </summary>
        /// <param name="signals">Extracted signals</param>
        /// <returns>True if signals strongly suggest personal content</returns>
        public static bool SuggestsPersonal(ExtractedSignals signals)
        {
            return (signals.DocumentType != null && ControlledVocabularies.PersonalDocumentTypes.ContainsValue(signals.DocumentType)) ||
                   signals.DomainHint == "Personal";
        }
    }
}