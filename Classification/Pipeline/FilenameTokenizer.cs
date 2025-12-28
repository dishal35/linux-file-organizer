using System;
using System.Collections.Generic;
using System.Linq;

namespace VaultKeeper.Classification.Pipeline
{
    /// <summary>
    /// Step 2: Tokenization
    /// Splits normalized filename into meaningful tokens for signal extraction
    /// </summary>
    public static class FilenameTokenizer
    {
        /// <summary>
        /// Tokenize normalized filename into individual tokens
        /// </summary>
        /// <param name="normalizedFilename">Normalized filename from Step 1</param>
        /// <returns>List of tokens preserving numbers and meaningful words</returns>
        public static List<string> Tokenize(string normalizedFilename)
        {
            if (string.IsNullOrWhiteSpace(normalizedFilename))
                return new List<string>();

            // Split on whitespace
            var tokens = normalizedFilename
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(token => !string.IsNullOrWhiteSpace(token))
                .ToList();

            // Optionally generate bigrams for better context
            var bigramTokens = GenerateBigrams(tokens);
            
            // Combine unigrams and bigrams
            var allTokens = new List<string>(tokens);
            allTokens.AddRange(bigramTokens);
            
            return allTokens.Distinct().ToList();
        }

        /// <summary>
        /// Generate bigrams (two-word combinations) for better context matching
        /// Example: ["data", "structures", "assignment"] -> ["data structures", "structures assignment"]
        /// </summary>
        /// <param name="tokens">Individual tokens</param>
        /// <returns>List of bigram tokens</returns>
        private static List<string> GenerateBigrams(List<string> tokens)
        {
            var bigrams = new List<string>();
            
            if (tokens.Count < 2)
                return bigrams;

            for (int i = 0; i < tokens.Count - 1; i++)
            {
                var bigram = $"{tokens[i]} {tokens[i + 1]}";
                
                // Only include meaningful bigrams
                if (IsMeaningfulBigram(tokens[i], tokens[i + 1]))
                {
                    bigrams.Add(bigram);
                }
            }
            
            return bigrams;
        }

        /// <summary>
        /// Determine if a bigram is meaningful for classification
        /// </summary>
        /// <param name="token1">First token</param>
        /// <param name="token2">Second token</param>
        /// <returns>True if bigram provides classification value</returns>
        private static bool IsMeaningfulBigram(string token1, string token2)
        {
            // Skip bigrams with numbers unless they're contextual
            if (IsNumeric(token1) && IsNumeric(token2))
                return false;
                
            // Skip very short combinations
            if (token1.Length == 1 && token2.Length == 1)
                return false;
                
            // Include subject + type combinations
            var meaningfulCombinations = new[]
            {
                "data structures", "machine learning", "computer networks", "operating systems",
                "web development", "software engineering", "artificial intelligence",
                "organic chemistry", "discrete mathematics", "computer science"
            };
            
            var bigram = $"{token1} {token2}";
            return meaningfulCombinations.Contains(bigram, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Check if token is numeric
        /// </summary>
        /// <param name="token">Token to check</param>
        /// <returns>True if token is a number</returns>
        private static bool IsNumeric(string token)
        {
            return int.TryParse(token, out _) || double.TryParse(token, out _);
        }

        /// <summary>
        /// Extract numeric tokens separately for context analysis
        /// </summary>
        /// <param name="tokens">All tokens</param>
        /// <returns>List of numeric tokens</returns>
        public static List<string> ExtractNumericTokens(List<string> tokens)
        {
            return tokens.Where(IsNumeric).ToList();
        }

        /// <summary>
        /// Extract alphabetic tokens for keyword matching
        /// </summary>
        /// <param name="tokens">All tokens</param>
        /// <returns>List of alphabetic tokens</returns>
        public static List<string> ExtractAlphabeticTokens(List<string> tokens)
        {
            return tokens.Where(token => !IsNumeric(token)).ToList();
        }
    }
}