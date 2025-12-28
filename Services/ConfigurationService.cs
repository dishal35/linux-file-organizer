using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Serilog;
using VaultKeeper.Models;

namespace VaultKeeper.Services
{
    public class ConfigurationService
    {
        private readonly string _configPath;
        private VaultKeeper.Models.Configuration? _cachedConfig;

        public ConfigurationService()
        {
            var appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VaultKeeper");
            Directory.CreateDirectory(appDataPath);
            _configPath = Path.Combine(appDataPath, "config.json");
        }

        public VaultKeeper.Models.Configuration LoadConfiguration()
        {
            if (_cachedConfig != null)
                return _cachedConfig;

            try
            {
                if (File.Exists(_configPath))
                {
                    var json = File.ReadAllText(_configPath);
                    _cachedConfig = JsonConvert.DeserializeObject<VaultKeeper.Models.Configuration>(json) ?? CreateDefaultConfiguration();
                }
                else
                {
                    _cachedConfig = CreateDefaultConfiguration();
                    SaveConfiguration(_cachedConfig);
                }

                Log.Information("Configuration loaded successfully");
                return _cachedConfig;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to load configuration, using defaults");
                _cachedConfig = CreateDefaultConfiguration();
                return _cachedConfig;
            }
        }

        public void SaveConfiguration(VaultKeeper.Models.Configuration config)
        {
            try
            {
                var json = JsonConvert.SerializeObject(config, Formatting.Indented);
                File.WriteAllText(_configPath, json);
                _cachedConfig = config;
                Log.Information("Configuration saved successfully");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to save configuration");
                throw;
            }
        }

        public void UpdateVaultPath(string vaultPath)
        {
            var config = LoadConfiguration();
            config.VaultPath = vaultPath;
            SaveConfiguration(config);
        }

        public void AddUserDecision(string fileName, string category, string reason)
        {
            var config = LoadConfiguration();
            var key = Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();
            config.UserDecisions[key] = $"{category}|{reason}";
            SaveConfiguration(config);
            Log.Information("User decision recorded: {FileName} -> {Category}", fileName, category);
        }

        private VaultKeeper.Models.Configuration CreateDefaultConfiguration()
        {
            return new VaultKeeper.Models.Configuration
            {
                CategoryKeywords = new Dictionary<string, CategoryKeywords>
                {
                    // These are just fallback defaults - the system should scan user's actual folders
                    ["College"] = new CategoryKeywords
                    {
                        Keywords = new List<string> { 
                            "notes", "assignment", "exam", "lecture", "homework", "study", "course", "class", 
                            "dsa", "algorithm", "math", "physics", "chemistry", "unit", "chapter", "tutorial",
                            "research", "paper", "thesis", "project", "lab", "quiz", "midterm", "final",
                            "cs", "computer", "science", "engineering", "biology", "calculus", "algebra"
                        },
                        Schema = new SubfolderSchema
                        {
                            Levels = new List<string> { "Subject", "Type" },
                            IncludeYear = true,
                            YearPosition = "end"
                        }
                    },
                    ["Work"] = new CategoryKeywords
                    {
                        Keywords = new List<string> { 
                            "resume", "cv", "offer", "company", "project", "meeting", "presentation", "report", 
                            "contract", "invoice", "salary", "job", "career", "interview", "proposal",
                            "business", "client", "professional", "office", "work", "employment"
                        },
                        Schema = new SubfolderSchema
                        {
                            Levels = new List<string> { "Project", "Type" },
                            IncludeYear = false,
                            YearPosition = "end"
                        }
                    },
                    ["Personal"] = new CategoryKeywords
                    {
                        Keywords = new List<string> { 
                            "bill", "receipt", "invoice", "gym", "health", "medical", "bank", "statement", 
                            "personal", "home", "car", "vehicle", "family", "photo", "document", "tax", "insurance"
                        },
                        Schema = new SubfolderSchema
                        {
                            Levels = new List<string> { "Category", "Subcategory" },
                            IncludeYear = true,
                            YearPosition = "end"
                        }
                    },
                    ["Travel"] = new CategoryKeywords
                    {
                        Keywords = new List<string> { 
                            "travel", "vacation", "trip", "flight", "hotel", "booking", "boarding", "pass", 
                            "ticket", "passport", "visa", "itinerary", "reservation", "airport", "airline"
                        },
                        Schema = new SubfolderSchema
                        {
                            Levels = new List<string> { "Destination", "Type" },
                            IncludeYear = true,
                            YearPosition = "start"
                        }
                    }
                },
                FileTypeCategories = new Dictionary<string, string>
                {
                    [".pdf"] = "Personal",
                    [".docx"] = "Personal",
                    [".doc"] = "Personal",
                    [".xlsx"] = "Work",
                    [".pptx"] = "College",
                    [".jpg"] = "Personal",
                    [".jpeg"] = "Personal",
                    [".png"] = "Personal",
                    [".txt"] = "Personal"
                }
            };
        }

        /// <summary>
        /// Scan the user's vault and adapt configuration to their actual folder structure
        /// </summary>
        public void AdaptToUserFolders(string vaultPath)
        {
            try
            {
                if (!Directory.Exists(vaultPath))
                    return;

                var config = LoadConfiguration();
                var existingFolders = Directory.GetDirectories(vaultPath)
                    .Where(d => !Path.GetFileName(d).Equals("Inbox", StringComparison.OrdinalIgnoreCase))
                    .Select(d => Path.GetFileName(d))
                    .Where(name => !string.IsNullOrEmpty(name))
                    .ToList();

                Log.Information("Found user folders: {Folders}", string.Join(", ", existingFolders));

                // Add any missing folders to configuration
                foreach (var folderName in existingFolders)
                {
                    if (!config.CategoryKeywords.ContainsKey(folderName))
                    {
                        Log.Information("Adding new category: {Category}", folderName);
                        
                        // Infer keywords based on folder name
                        var keywords = InferKeywordsFromFolderName(folderName);
                        
                        config.CategoryKeywords[folderName] = new CategoryKeywords
                        {
                            Keywords = keywords,
                            Schema = new SubfolderSchema
                            {
                                Levels = new List<string> { "Type" },
                                IncludeYear = ShouldIncludeYear(folderName),
                                YearPosition = "end"
                            }
                        };
                    }
                }

                // Update file type mappings to include all user categories
                UpdateFileTypeMappings(config, existingFolders);

                SaveConfiguration(config);
                Log.Information("Configuration adapted to user's folder structure");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to adapt configuration to user folders");
            }
        }

        private List<string> InferKeywordsFromFolderName(string folderName)
        {
            var keywords = new List<string> { folderName.ToLowerInvariant() };
            
            // Add related keywords based on folder name
            switch (folderName.ToLowerInvariant())
            {
                case "travel":
                    keywords.AddRange(new[] { "vacation", "trip", "flight", "hotel", "booking", "boarding", "pass", "ticket", "passport", "visa" });
                    break;
                case "finance":
                    keywords.AddRange(new[] { "bank", "money", "investment", "tax", "budget", "expense", "income", "statement" });
                    break;
                case "health":
                    keywords.AddRange(new[] { "medical", "doctor", "hospital", "insurance", "prescription", "appointment", "clinic" });
                    break;
                case "photos":
                    keywords.AddRange(new[] { "photo", "image", "picture", "album", "camera", "memory" });
                    break;
                case "documents":
                    keywords.AddRange(new[] { "document", "file", "paper", "form", "certificate", "record" });
                    break;
                case "projects":
                    keywords.AddRange(new[] { "project", "development", "code", "programming", "software" });
                    break;
                default:
                    // For unknown folders, just use the folder name
                    break;
            }
            
            return keywords;
        }

        private bool ShouldIncludeYear(string folderName)
        {
            // Categories that typically benefit from year organization
            var yearCategories = new[] { "travel", "finance", "health", "personal", "college", "tax", "photos" };
            return yearCategories.Contains(folderName.ToLowerInvariant());
        }

        private void UpdateFileTypeMappings(VaultKeeper.Models.Configuration config, List<string> userFolders)
        {
            // If user has a Travel folder, PDFs with travel keywords should go there
            if (userFolders.Any(f => f.Equals("Travel", StringComparison.OrdinalIgnoreCase)))
            {
                // Travel documents are often PDFs
                // We'll let the keyword matching handle this rather than changing file type defaults
            }
            
            // If user has a Photos folder, images should go there
            if (userFolders.Any(f => f.Equals("Photos", StringComparison.OrdinalIgnoreCase)))
            {
                config.FileTypeCategories[".jpg"] = "Photos";
                config.FileTypeCategories[".jpeg"] = "Photos";
                config.FileTypeCategories[".png"] = "Photos";
            }
            
            // If user has a Documents folder, make it the default for document types
            if (userFolders.Any(f => f.Equals("Documents", StringComparison.OrdinalIgnoreCase)))
            {
                config.FileTypeCategories[".pdf"] = "Documents";
                config.FileTypeCategories[".docx"] = "Documents";
                config.FileTypeCategories[".doc"] = "Documents";
            }
        }
    }
}