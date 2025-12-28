using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using VaultKeeper.Classification.Vocabularies;

namespace VaultKeeper.Classification.Pipeline
{
    /// <summary>
    /// Step 1: Filename Normalization
    /// Converts raw filename to clean, normalized form for token extraction
    /// </summary>
    public static class FilenameNormalizer
    {
        /// <summary>
        /// Normalize filename for classification
        /// </summary>
        /// <param name="filename">Original filename with extension</param>
        /// <returns>Normalized filename without extension, lowercase, cleaned</returns>
        public static string Normalize(string filename)
        {
            if (string.IsNullOrWhiteSpace(filename))
                return string.Empty;

            // Step 1: Remove file extension
            var nameWithoutExtension = Path.GetFileNameWithoutExtension(filename);
            
            // Step 2: Convert to lowercase
            var normalized = nameWithoutExtension.ToLowerInvariant();
            
            // Step 3: Replace separators with spaces
            // Replace _, -, . with spaces
            normalized = Regex.Replace(normalized, @"[_\-\.]+", " ");
            
            // Step 4: Clean up multiple spaces
            normalized = Regex.Replace(normalized, @"\s+", " ");
            
            // Step 5: Remove noise tokens
            normalized = RemoveNoiseTokens(normalized);
            
            // Step 6: Final cleanup
            return normalized.Trim();
        }

        /// <summary>
        /// Remove noise tokens that don't contribute to classification
        /// </summary>
        /// <param name="text">Normalized text</param>
        /// <returns>Text with noise tokens removed</returns>
        private static string RemoveNoiseTokens(string text)
        {
            var tokens = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            
            var cleanTokens = tokens.Where(token => 
                !ControlledVocabularies.NoiseTokens.Contains(token) &&
                !IsVersionToken(token) &&
                !IsGenericNoise(token)
            ).ToArray();
            
            return string.Join(" ", cleanTokens);
        }

        /// <summary>
        /// Check if token is a version identifier (v1, v2, etc.)
        /// </summary>
        private static bool IsVersionToken(string token)
        {
            // Match patterns like: v1, v2, v10, version1, ver2, etc.
            return Regex.IsMatch(token, @"^(v|ver|version)\d+$", RegexOptions.IgnoreCase);
        }

        /// <summary>
        /// Check if token is generic noise that doesn't help classification
        /// </summary>
        private static bool IsGenericNoise(string token)
        {
            // Single characters (except meaningful ones)
            if (token.Length == 1 && !char.IsDigit(token[0]))
                return true;
                
            // Common meaningless words
            var genericNoise = new[] { "the", "and", "or", "of", "in", "on", "at", "to", "for", "with", "by" };
            return genericNoise.Contains(token, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Get file extension from filename (for separate processing)
        /// </summary>
        /// <param name="filename">Original filename</param>
        /// <returns>File extension including the dot (e.g., ".pdf")</returns>
        public static string GetExtension(string filename)
        {
            return Path.GetExtension(filename).ToLowerInvariant();
        }
    }
}