using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Serilog;
using VaultKeeper.Classification;
using VaultKeeper.Classification.Models;
using VaultKeeper.Models;

namespace VaultKeeper.Services
{
    public class ClassificationService
    {
        private readonly ConfigurationService _configService;
        private readonly FilenameClassificationEngine _classificationEngine;
        private readonly LearningService _learningService;
        private readonly MoveJournalService _journalService;

        public ClassificationService(ConfigurationService configService, MoveJournalService journalService)
        {
            _configService = configService;
            _journalService = journalService;
            _learningService = new LearningService(configService, journalService);
            _classificationEngine = new FilenameClassificationEngine();
            
            // Validate the engine on startup
            if (!_classificationEngine.ValidateEngine())
            {
                Log.Warning("Classification engine validation failed - using fallback logic");
            }
        }

        public ClassificationResult? ClassifyFile(string filePath)
        {
            try
            {
                var fileName = Path.GetFileNameWithoutExtension(filePath);
                var fileExtension = Path.GetExtension(filePath).ToLowerInvariant();
                var config = _configService.LoadConfiguration();

                Log.Information("Classifying file: {FileName}", fileName);

                // Step 1: Check user decisions first (highest priority)
                var userDecision = CheckUserDecisions(fileName, config);
                if (userDecision != null)
                {
                    Log.Information("Using stored user decision for: {FileName}", fileName);
                    return userDecision;
                }

                // Step 2: Use advanced classification engine
                var classificationDecision = _classificationEngine.ClassifyFilename(Path.GetFileName(filePath));
                
                if (classificationDecision.TopLevelCategory != null && classificationDecision.Confidence > 0.6)
                {
                    // Apply learning boost
                    var boostedConfidence = _learningService.GetLearningBoostedConfidence(fileName, classificationDecision.TopLevelCategory, classificationDecision.Confidence);
                    
                    Log.Information("Advanced engine classified: {FileName} -> {Category} (confidence: {Confidence} -> {BoostedConfidence})", 
                        fileName, classificationDecision.TopLevelCategory, classificationDecision.Confidence, boostedConfidence);
                    
                    return new ClassificationResult
                    {
                        Category = classificationDecision.TopLevelCategory,
                        Reason = classificationDecision.Explanation,
                        SubfolderPath = GenerateSubfolderPathFromSignals(classificationDecision, config),
                        Confidence = boostedConfidence,
                        RequiresUserConfirmation = boostedConfidence < 0.8
                    };
                }

                // Step 3: Enhanced keyword-based classification with better confidence
                var keywordResult = ClassifyByKeywords(fileName, config);
                if (keywordResult != null && keywordResult.Confidence > 0.4) // Lower threshold
                {
                    // Apply learning boost
                    var boostedConfidence = _learningService.GetLearningBoostedConfidence(fileName, keywordResult.Category, keywordResult.Confidence);
                    keywordResult.Confidence = boostedConfidence;
                    keywordResult.RequiresUserConfirmation = boostedConfidence < 0.8;
                    
                    Log.Information("Keyword classification: {FileName} -> {Category} (confidence: {Confidence})", 
                        fileName, keywordResult.Category, boostedConfidence);
                    return keywordResult;
                }

                // Step 4: File type classification with improved confidence
                var fileTypeResult = ClassifyByFileType(fileExtension, config);
                if (fileTypeResult != null)
                {
                    // Enhance with any signals from advanced engine or keywords
                    if (classificationDecision.Signals.MatchedKeywords.Any())
                    {
                        fileTypeResult.SubfolderPath = GenerateSubfolderPathFromSignals(classificationDecision, config);
                        fileTypeResult.Reason += $" + keywords: {string.Join(", ", classificationDecision.Signals.MatchedKeywords)}";
                        fileTypeResult.Confidence = Math.Min(fileTypeResult.Confidence + 0.2, 0.9);
                    }
                    else if (keywordResult != null)
                    {
                        // Combine file type with keyword confidence
                        fileTypeResult.Confidence = Math.Min(fileTypeResult.Confidence + keywordResult.Confidence * 0.3, 0.9);
                        fileTypeResult.Reason += $" + partial keyword match";
                    }
                    
                    Log.Information("File type classification: {FileName} -> {Category} (confidence: {Confidence})", 
                        fileName, fileTypeResult.Category, fileTypeResult.Confidence);
                    return fileTypeResult;
                }

                // Step 5: If all else fails, provide suggestions
                var suggestions = _classificationEngine.GetImprovementSuggestions(Path.GetFileName(filePath));
                Log.Information("Could not classify file: {FileName}. Suggestions: {Suggestions}", fileName, suggestions);
                
                return null;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error classifying file: {FilePath}", filePath);
                return null;
            }
        }

        private ClassificationResult? CheckUserDecisions(string fileName, VaultKeeper.Models.Configuration config)
        {
            var key = fileName.ToLowerInvariant();
            if (config.UserDecisions.TryGetValue(key, out var decision))
            {
                var parts = decision.Split('|');
                if (parts.Length >= 2)
                {
                    var category = parts[0];
                    var reason = parts[1];
                    
                    return new ClassificationResult
                    {
                        Category = category,
                        Reason = $"User decision: {reason}",
                        SubfolderPath = GenerateSubfolderPath(fileName, category, config),
                        Confidence = 1.0,
                        RequiresUserConfirmation = false
                    };
                }
            }
            return null;
        }

        private ClassificationResult? ClassifyByKeywords(string fileName, VaultKeeper.Models.Configuration config)
        {
            var bestMatch = new ClassificationResult { Confidence = 0 };
            var fileNameLower = fileName.ToLowerInvariant();

            foreach (var category in config.CategoryKeywords)
            {
                var matchedKeywords = new List<string>();
                double score = 0;

                foreach (var keyword in category.Value.Keywords)
                {
                    if (fileNameLower.Contains(keyword.ToLowerInvariant()))
                    {
                        matchedKeywords.Add(keyword);
                        
                        // Much more generous scoring
                        score += 0.3; // Base score for any match
                        
                        // Bonus for exact word boundaries
                        if (System.Text.RegularExpressions.Regex.IsMatch(fileNameLower, $@"\b{System.Text.RegularExpressions.Regex.Escape(keyword.ToLowerInvariant())}\b"))
                        {
                            score += 0.4; // Big bonus for exact word match
                        }
                        
                        // Bonus for longer, more specific keywords
                        if (keyword.Length > 5)
                        {
                            score += 0.2;
                        }
                        
                        // Bonus for category-specific strong keywords
                        if (IsStrongKeyword(keyword, category.Key))
                        {
                            score += 0.3;
                        }
                    }
                }

                if (matchedKeywords.Any())
                {
                    // NEW: Much better confidence calculation
                    var baseConfidence = Math.Min(score, 1.0); // Don't divide by filename length!
                    
                    // Multiple keyword bonus
                    var keywordBonus = Math.Min(matchedKeywords.Count * 0.1, 0.3);
                    
                    // Pattern recognition bonus
                    var patternBonus = GetPatternBonus(fileNameLower, category.Key);
                    
                    // Historical learning bonus
                    var learningBonus = GetHistoricalBonus(fileName, category.Key, config);
                    
                    var finalConfidence = Math.Min(baseConfidence + keywordBonus + patternBonus + learningBonus, 1.0);
                    
                    if (finalConfidence > bestMatch.Confidence)
                    {
                        bestMatch = new ClassificationResult
                        {
                            Category = category.Key,
                            Reason = $"Keywords: {string.Join(", ", matchedKeywords)} | Pattern: +{patternBonus:F2} | Learning: +{learningBonus:F2}",
                            SubfolderPath = GenerateSubfolderPath(fileName, category.Key, config),
                            Confidence = finalConfidence,
                            RequiresUserConfirmation = finalConfidence < 0.7
                        };
                    }
                }
            }

            return bestMatch.Confidence > 0 ? bestMatch : null;
        }

        private bool IsStrongKeyword(string keyword, string category)
        {
            var strongKeywords = new Dictionary<string, List<string>>
            {
                ["College"] = new() { "assignment", "exam", "homework", "lecture", "notes", "research", "paper", "thesis" },
                ["Work"] = new() { "resume", "cv", "contract", "offer", "salary", "interview", "meeting", "project" },
                ["Personal"] = new() { "bill", "receipt", "invoice", "statement", "tax", "insurance" },
                ["Travel"] = new() { "boarding", "pass", "ticket", "flight", "hotel", "booking", "visa", "passport" },
                ["Finance"] = new() { "bank", "investment", "tax", "budget", "loan", "mortgage", "account" },
                ["Health"] = new() { "medical", "doctor", "hospital", "prescription", "insurance", "appointment" }
            };

            return strongKeywords.ContainsKey(category) && 
                   strongKeywords[category].Contains(keyword.ToLowerInvariant());
        }

        private double GetHistoricalBonus(string fileName, string category, VaultKeeper.Models.Configuration config)
        {
            // Check if user has made similar decisions before
            var fileNameTokens = fileName.ToLowerInvariant().Split(new[] { ' ', '_', '-', '.', '[', ']' }, 
                StringSplitOptions.RemoveEmptyEntries);
            
            foreach (var decision in config.UserDecisions)
            {
                var decisionParts = decision.Value.Split('|');
                if (decisionParts.Length > 0 && decisionParts[0] == category)
                {
                    var decisionTokens = decision.Key.Split(new[] { ' ', '_', '-', '.' }, 
                        StringSplitOptions.RemoveEmptyEntries);
                    
                    var commonTokens = fileNameTokens.Intersect(decisionTokens).Count();
                    if (commonTokens > 0)
                    {
                        return Math.Min(commonTokens * 0.15, 0.4); // Historical learning bonus
                    }
                }
            }
            
            return 0.0;
        }

        private double GetPatternBonus(string fileName, string category)
        {
            var bonus = 0.0;
            
            // College patterns
            if (category == "College")
            {
                if (System.Text.RegularExpressions.Regex.IsMatch(fileName, @"\b(unit|chapter|assignment|homework|exam|test|notes?)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                    bonus += 0.2;
                if (System.Text.RegularExpressions.Regex.IsMatch(fileName, @"\b[a-z]{2,4}\d+\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) // Course codes like CS101
                    bonus += 0.3;
            }
            
            // Work patterns
            else if (category == "Work")
            {
                if (System.Text.RegularExpressions.Regex.IsMatch(fileName, @"\b(resume|cv|offer|contract|meeting|project)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                    bonus += 0.2;
                if (System.Text.RegularExpressions.Regex.IsMatch(fileName, @"\b(final|v\d+|version)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                    bonus += 0.1;
            }
            
            // Personal patterns
            else if (category == "Personal")
            {
                if (System.Text.RegularExpressions.Regex.IsMatch(fileName, @"\b(bill|receipt|invoice|statement)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                    bonus += 0.2;
                if (System.Text.RegularExpressions.Regex.IsMatch(fileName, @"\b(boarding|pass|ticket|travel)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                    bonus += 0.3;
                if (System.Text.RegularExpressions.Regex.IsMatch(fileName, @"\b(january|february|march|april|may|june|july|august|september|october|november|december|\d{4})\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                    bonus += 0.1;
            }
            
            return Math.Min(bonus, 0.4); // Cap pattern bonus
        }

        private ClassificationResult? ClassifyByFileType(string fileExtension, VaultKeeper.Models.Configuration config)
        {
            if (config.FileTypeCategories.TryGetValue(fileExtension, out var category))
            {
                // Higher confidence for file types that are clearly associated with categories
                var confidence = fileExtension switch
                {
                    ".pdf" when category == "Personal" => 0.7, // PDFs are often personal documents
                    ".jpg" or ".jpeg" or ".png" when category == "Personal" => 0.8, // Images are usually personal
                    ".pptx" when category == "College" => 0.7, // Presentations often academic
                    ".docx" when category == "Personal" => 0.6, // Word docs could be personal
                    _ => 0.5 // Default fallback confidence
                };

                return new ClassificationResult
                {
                    Category = category,
                    Reason = $"File type: {fileExtension} (typical {category.ToLower()} document)",
                    SubfolderPath = GenerateSubfolderPath("", category, config),
                    Confidence = confidence,
                    RequiresUserConfirmation = confidence < 0.7
                };
            }
            return null;
        }

        private List<string> GenerateSubfolderPathFromSignals(ClassificationDecision decision, VaultKeeper.Models.Configuration config)
        {
            var path = new List<string>();
            
            if (!config.CategoryKeywords.TryGetValue(decision.TopLevelCategory ?? "", out var categoryConfig))
                return GenerateSubfolderPath("", decision.TopLevelCategory ?? "", config);

            var schema = categoryConfig.Schema;
            var signals = decision.Signals;

            foreach (var level in schema.Levels)
            {
                switch (level.ToLowerInvariant())
                {
                    case "subject":
                        path.Add(signals.Subject ?? ExtractSubjectFromTokens(decision.Tokens));
                        break;
                    case "type":
                        path.Add(signals.DocumentType ?? ExtractTypeFromTokens(decision.Tokens, decision.TopLevelCategory ?? ""));
                        break;
                    case "project":
                        path.Add(ExtractProjectFromTokens(decision.Tokens));
                        break;
                    case "category":
                        path.Add(signals.DomainHint ?? ExtractCategoryFromTokens(decision.Tokens));
                        break;
                    case "subcategory":
                        path.Add(ExtractSubcategoryFromTokens(decision.Tokens));
                        break;
                    default:
                        path.Add(level); // Use level name as folder
                        break;
                }
            }

            // Add year if configured
            if (schema.IncludeYear)
            {
                var year = DateTime.Now.Year.ToString();
                if (schema.YearPosition == "start")
                {
                    path.Insert(0, year);
                }
                else if (schema.YearPosition == "end")
                {
                    path.Add(year);
                }
            }

            // Clean up and return
            return path.Where(p => !string.IsNullOrWhiteSpace(p))
                      .Select(p => ToTitleCase(p.Trim()))
                      .ToList();
        }

        private List<string> GenerateSubfolderPath(string fileName, string category, VaultKeeper.Models.Configuration config)
        {
            var path = new List<string>();
            
            if (!config.CategoryKeywords.TryGetValue(category, out var categoryConfig))
                return path;

            var schema = categoryConfig.Schema;
            var fileNameLower = fileName.ToLowerInvariant();

            foreach (var level in schema.Levels)
            {
                switch (level.ToLowerInvariant())
                {
                    case "subject":
                        path.Add(ExtractSubject(fileNameLower));
                        break;
                    case "type":
                        path.Add(ExtractType(fileNameLower, category));
                        break;
                    case "project":
                        path.Add(ExtractProject(fileNameLower));
                        break;
                    case "category":
                        path.Add(ExtractCategory(fileNameLower));
                        break;
                    case "subcategory":
                        path.Add(ExtractSubcategory(fileNameLower));
                        break;
                    default:
                        path.Add(level);
                        break;
                }
            }

            if (schema.IncludeYear)
            {
                var year = DateTime.Now.Year.ToString();
                if (schema.YearPosition == "start")
                {
                    path.Insert(0, year);
                }
                else if (schema.YearPosition == "end")
                {
                    path.Add(year);
                }
            }

            return path.Where(p => !string.IsNullOrWhiteSpace(p))
                      .Select(p => ToTitleCase(p.Trim()))
                      .ToList();
        }

        // Enhanced extraction methods using tokens
        private string ExtractSubjectFromTokens(List<string> tokens)
        {
            var subjectKeywords = new Dictionary<string, List<string>>
            {
                ["DSA"] = new() { "dsa", "algorithm", "data", "structure", "leetcode" },
                ["Math"] = new() { "math", "mathematics", "calculus", "algebra", "geometry" },
                ["Physics"] = new() { "physics", "mechanics", "thermodynamics", "quantum" },
                ["Chemistry"] = new() { "chemistry", "organic", "inorganic", "biochemistry" },
                ["CS"] = new() { "computer", "science", "programming", "coding", "software" },
                ["English"] = new() { "english", "literature", "writing", "essay" },
                ["History"] = new() { "history", "historical", "ancient", "modern" }
            };

            foreach (var subject in subjectKeywords)
            {
                if (subject.Value.Any(keyword => tokens.Any(token => token.ToLowerInvariant().Contains(keyword))))
                {
                    return subject.Key;
                }
            }

            // Look for course codes like CS101, MATH201
            foreach (var token in tokens)
            {
                var match = System.Text.RegularExpressions.Regex.Match(token, @"^([a-z]+)\d+$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    return match.Groups[1].Value.ToUpperInvariant();
                }
            }

            return "General";
        }

        private string ExtractTypeFromTokens(List<string> tokens, string category)
        {
            var typeKeywords = new Dictionary<string, List<string>>
            {
                ["Notes"] = new() { "note", "notes", "summary", "outline" },
                ["Assignment"] = new() { "assignment", "homework", "hw", "project", "lab" },
                ["Exam"] = new() { "exam", "test", "quiz", "midterm", "final" },
                ["Lecture"] = new() { "lecture", "slides", "presentation" },
                ["Resume"] = new() { "resume", "cv" },
                ["Contract"] = new() { "contract", "agreement", "offer" },
                ["Report"] = new() { "report", "analysis", "summary" },
                ["Bill"] = new() { "bill", "invoice", "receipt", "statement" }
            };

            foreach (var type in typeKeywords)
            {
                if (type.Value.Any(keyword => tokens.Any(token => token.ToLowerInvariant().Contains(keyword))))
                {
                    return type.Key;
                }
            }

            return category == "College" ? "Notes" : 
                   category == "Work" ? "Documents" : 
                   "General";
        }

        private string ExtractProjectFromTokens(List<string> tokens)
        {
            var commonCompanies = new[] { "google", "microsoft", "amazon", "apple", "meta", "netflix", "uber", "airbnb" };
            foreach (var company in commonCompanies)
            {
                if (tokens.Any(token => token.ToLowerInvariant().Contains(company)))
                {
                    return ToTitleCase(company);
                }
            }
            return "General";
        }

        private string ExtractCategoryFromTokens(List<string> tokens)
        {
            var categories = new Dictionary<string, List<string>>
            {
                ["Health"] = new() { "gym", "health", "medical", "doctor", "hospital", "insurance" },
                ["Finance"] = new() { "bank", "tax", "bill", "invoice", "receipt", "payment" },
                ["Travel"] = new() { "travel", "vacation", "flight", "hotel", "trip" },
                ["Family"] = new() { "family", "photo", "wedding", "birthday" }
            };

            foreach (var cat in categories)
            {
                if (cat.Value.Any(keyword => tokens.Any(token => token.ToLowerInvariant().Contains(keyword))))
                {
                    return cat.Key;
                }
            }
            return "General";
        }

        private string ExtractSubcategoryFromTokens(List<string> tokens)
        {
            if (tokens.Any(t => t.ToLowerInvariant().Contains("gym") || t.ToLowerInvariant().Contains("fitness")))
                return "Gym";
            if (tokens.Any(t => t.ToLowerInvariant().Contains("medical") || t.ToLowerInvariant().Contains("doctor")))
                return "Medical";
            if (tokens.Any(t => t.ToLowerInvariant().Contains("tax")))
                return "Tax";
            if (tokens.Any(t => t.ToLowerInvariant().Contains("bill") || t.ToLowerInvariant().Contains("invoice")))
                return "Bills";

            return "Documents";
        }

        // Legacy extraction methods (fallback)
        private string ExtractSubject(string fileName) => ExtractSubjectFromTokens(new List<string> { fileName });
        private string ExtractType(string fileName, string category) => ExtractTypeFromTokens(new List<string> { fileName }, category);
        private string ExtractProject(string fileName) => ExtractProjectFromTokens(new List<string> { fileName });
        private string ExtractCategory(string fileName) => ExtractCategoryFromTokens(new List<string> { fileName });
        private string ExtractSubcategory(string fileName) => ExtractSubcategoryFromTokens(new List<string> { fileName });

        private string ToTitleCase(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            return char.ToUpperInvariant(input[0]) + input.Substring(1).ToLowerInvariant();
        }
    }
}