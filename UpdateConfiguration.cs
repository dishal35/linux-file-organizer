using System;
using System.Collections.Generic;
using VaultKeeper.Services;
using VaultKeeper.Models;

namespace VaultKeeper.Configuration
{
    /// <summary>
    /// Helper to update VaultKeeper configuration for better classification
    /// </summary>
    public class ConfigurationUpdater
    {
        public static void UpdateForBetterClassification()
        {
            Console.WriteLine("Updating VaultKeeper configuration for better classification...");
            
            var configService = new ConfigurationService();
            var config = configService.LoadConfiguration();

            // Update file type defaults to be more balanced
            Console.WriteLine("Updating file type defaults...");
            config.FileTypeCategories = new Dictionary<string, string>
            {
                // More balanced defaults - not everything goes to Work
                [".pdf"] = "Personal",      // Changed from College - PDFs are often personal documents
                [".docx"] = "Personal",     // Changed from Work - Word docs are often personal
                [".doc"] = "Personal",      // Changed from Work
                [".xlsx"] = "Work",         // Keep spreadsheets as Work
                [".pptx"] = "Work",         // Keep presentations as Work
                [".jpg"] = "Personal",      // Keep images as Personal
                [".jpeg"] = "Personal",     // Keep images as Personal
                [".png"] = "Personal",      // Keep images as Personal
                [".txt"] = "Personal",      // Changed from College - text files are often personal notes
                
                // Add more file types
                [".mp4"] = "Personal",
                [".mov"] = "Personal",
                [".avi"] = "Personal",
                [".mp3"] = "Personal",
                [".wav"] = "Personal",
                [".zip"] = "Work",
                [".rar"] = "Work",
                [".exe"] = "Work",
                [".msi"] = "Work"
            };

            // Enhance keywords for better detection
            Console.WriteLine("Enhancing keyword detection...");
            
            // Add more College keywords
            config.CategoryKeywords["College"].Keywords.AddRange(new[]
            {
                "university", "school", "student", "professor", "grade", "semester", 
                "tutorial", "lesson", "chapter", "textbook", "syllabus", "schedule",
                "cs", "comp", "sci", "engineering", "biology", "literature", "history"
            });

            // Add more Work keywords
            config.CategoryKeywords["Work"].Keywords.AddRange(new[]
            {
                "job", "career", "interview", "linkedin", "portfolio", "client",
                "business", "professional", "office", "email", "memo", "proposal",
                "budget", "finance", "accounting", "hr", "human", "resources"
            });

            // Add more Personal keywords
            config.CategoryKeywords["Personal"].Keywords.AddRange(new[]
            {
                "home", "house", "apartment", "rent", "mortgage", "utility", "electric",
                "water", "gas", "internet", "phone", "mobile", "car", "vehicle",
                "shopping", "grocery", "food", "restaurant", "entertainment", "hobby",
                "friend", "birthday", "anniversary", "holiday", "christmas", "vacation"
            });

            // Add a new category for better organization
            Console.WriteLine("Adding new categories...");
            config.CategoryKeywords["Finance"] = new CategoryKeywords
            {
                Keywords = new List<string> 
                { 
                    "bank", "banking", "account", "statement", "transaction", "deposit",
                    "withdrawal", "credit", "debit", "loan", "mortgage", "investment",
                    "stock", "bond", "mutual", "fund", "retirement", "401k", "ira",
                    "tax", "taxes", "irs", "refund", "audit", "accountant", "cpa"
                },
                Schema = new SubfolderSchema
                {
                    Levels = new List<string> { "Type", "Year" },
                    IncludeYear = true,
                    YearPosition = "end"
                }
            };

            config.CategoryKeywords["Health"] = new CategoryKeywords
            {
                Keywords = new List<string>
                {
                    "medical", "doctor", "physician", "hospital", "clinic", "appointment",
                    "prescription", "medication", "pharmacy", "insurance", "health",
                    "dental", "dentist", "vision", "eye", "exam", "checkup", "lab",
                    "test", "result", "diagnosis", "treatment", "therapy", "physical"
                },
                Schema = new SubfolderSchema
                {
                    Levels = new List<string> { "Provider", "Type" },
                    IncludeYear = true,
                    YearPosition = "end"
                }
            };

            // Update file type mappings for new categories
            config.FileTypeCategories[".pdf"] = "Finance"; // Many PDFs are financial documents
            
            // Save the updated configuration
            configService.SaveConfiguration(config);
            
            Console.WriteLine("✓ Configuration updated successfully!");
            Console.WriteLine("\nChanges made:");
            Console.WriteLine("• File type defaults rebalanced (not everything goes to Work)");
            Console.WriteLine("• Enhanced keyword detection for all categories");
            Console.WriteLine("• Added Finance category for financial documents");
            Console.WriteLine("• Added Health category for medical documents");
            Console.WriteLine("• PDFs now default to Finance instead of College");
            Console.WriteLine("• Word docs now default to Personal instead of Work");
            
            Console.WriteLine("\nRestart VaultKeeper to apply changes.");
        }

        public static void ShowCurrentConfiguration()
        {
            Console.WriteLine("=== Current VaultKeeper Configuration ===\n");
            
            var configService = new ConfigurationService();
            var config = configService.LoadConfiguration();

            Console.WriteLine("File Type Mappings:");
            foreach (var mapping in config.FileTypeCategories)
            {
                Console.WriteLine($"  {mapping.Key} → {mapping.Value}");
            }

            Console.WriteLine("\nCategory Keywords:");
            foreach (var category in config.CategoryKeywords)
            {
                Console.WriteLine($"  {category.Key}: {string.Join(", ", category.Value.Keywords.Take(10))}...");
                Console.WriteLine($"    Schema: {string.Join("/", category.Value.Schema.Levels)} (Year: {category.Value.Schema.IncludeYear})");
            }

            Console.WriteLine($"\nUser Decisions: {config.UserDecisions.Count} stored");
            Console.WriteLine($"Vault Path: {config.VaultPath}");
            Console.WriteLine($"Enabled: {config.IsEnabled}");
        }

        public static void ResetToDefaults()
        {
            Console.WriteLine("Resetting VaultKeeper configuration to defaults...");
            
            var configService = new ConfigurationService();
            
            // This will recreate the default configuration
            var defaultConfig = new VaultKeeper.Models.Configuration();
            configService.SaveConfiguration(defaultConfig);
            
            Console.WriteLine("✓ Configuration reset to defaults");
            Console.WriteLine("Restart VaultKeeper to apply changes.");
        }
    }
}

// Standalone program to update configuration
public class ConfigurationUpdateProgram
{
    public static void Main(string[] args)
    {
        Console.WriteLine("VaultKeeper Configuration Updater");
        Console.WriteLine("==================================\n");

        if (args.Length > 0 && args[0] == "show")
        {
            VaultKeeper.Configuration.ConfigurationUpdater.ShowCurrentConfiguration();
        }
        else if (args.Length > 0 && args[0] == "reset")
        {
            VaultKeeper.Configuration.ConfigurationUpdater.ResetToDefaults();
        }
        else
        {
            Console.WriteLine("This will update your VaultKeeper configuration for better file classification.");
            Console.WriteLine("Current issue: All files going to Work/General/Documents");
            Console.WriteLine("\nProceed? (y/n): ");
            
            var response = Console.ReadLine();
            if (response?.ToLowerInvariant() == "y" || response?.ToLowerInvariant() == "yes")
            {
                VaultKeeper.Configuration.ConfigurationUpdater.UpdateForBetterClassification();
            }
            else
            {
                Console.WriteLine("Configuration update cancelled.");
            }
        }

        Console.WriteLine("\nPress any key to exit...");
        Console.ReadKey();
    }
}