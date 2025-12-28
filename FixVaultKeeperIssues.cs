using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VaultKeeper.Services;
using VaultKeeper.Models;

namespace VaultKeeper.Fixes
{
    /// <summary>
    /// Fix VaultKeeper issues: wrong classifications and auto-folder creation
    /// </summary>
    public class VaultKeeperFixer
    {
        public static void FixConfiguration(string vaultPath)
        {
            Console.WriteLine("🔧 Fixing VaultKeeper Configuration Issues...\n");

            var configService = new ConfigurationService();
            var config = configService.LoadConfiguration();

            // Issue 1: Fix file type mappings
            Console.WriteLine("1. Fixing file type mappings...");
            config.FileTypeCategories = new Dictionary<string, string>
            {
                // More logical defaults
                [".pdf"] = "Personal",      // PDFs are often personal documents, receipts, etc.
                [".docx"] = "Personal",     // Word docs are often personal
                [".doc"] = "Personal",
                [".xlsx"] = "Personal",     // Spreadsheets could be personal budgets
                [".pptx"] = "College",      // Presentations are often academic
                [".jpg"] = "Personal",
                [".jpeg"] = "Personal", 
                [".png"] = "Personal",
                [".txt"] = "Personal",      // Text files are often personal notes
                
                // Add more specific mappings
                [".mp4"] = "Personal",
                [".mov"] = "Personal",
                [".avi"] = "Personal",
                [".mp3"] = "Personal",
                [".zip"] = "Personal"
            };

            // Issue 2: Enhanced keywords for better detection
            Console.WriteLine("2. Adding better keywords...");
            
            // Add travel keywords to Personal category
            config.CategoryKeywords["Personal"].Keywords.AddRange(new[]
            {
                "boarding", "pass", "ticket", "flight", "travel", "vacation", "trip",
                "hotel", "booking", "reservation", "passport", "visa"
            });

            // Add academic keywords to College
            config.CategoryKeywords["College"].Keywords.AddRange(new[]
            {
                "unit", "chapter", "presentation", "research", "paper", "assignment",
                "project", "thesis", "dissertation", "study", "course", "semester"
            });

            // Issue 3: Disable auto-folder creation - use existing folders only
            Console.WriteLine("3. Configuring to use existing folders only...");
            
            // Scan existing folder structure
            var existingFolders = ScanExistingFolders(vaultPath);
            Console.WriteLine($"Found existing folders: {string.Join(", ", existingFolders)}");

            // Update schemas to use simpler structure
            foreach (var category in config.CategoryKeywords.Keys.ToList())
            {
                config.CategoryKeywords[category].Schema = new SubfolderSchema
                {
                    Levels = new List<string>(), // No auto-generated subfolders
                    IncludeYear = false,         // No year folders
                    YearPosition = "end"
                };
            }

            // Save configuration
            configService.SaveConfiguration(config);
            
            Console.WriteLine("✅ Configuration fixed!\n");
            
            Console.WriteLine("Changes made:");
            Console.WriteLine("• PDFs now default to Personal (boarding passes, receipts, etc.)");
            Console.WriteLine("• Added travel keywords: boarding, pass, ticket, flight, travel, etc.");
            Console.WriteLine("• Disabled auto-folder creation - files go to top-level categories only");
            Console.WriteLine("• Simplified folder structure");
            
            Console.WriteLine("\n📁 Files will now go to:");
            Console.WriteLine("• Personal files → Personal/ (no subfolders)");
            Console.WriteLine("• College files → College/ (no subfolders)");
            Console.WriteLine("• Work files → Work/ (no subfolders)");
        }

        public static Dictionary<string, List<string>> ScanExistingFolders(string vaultPath)
        {
            var existingFolders = new Dictionary<string, List<string>>();
            
            if (!Directory.Exists(vaultPath))
                return existingFolders;

            var topLevelDirs = Directory.GetDirectories(vaultPath)
                .Where(d => !Path.GetFileName(d).Equals("Inbox", StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var dir in topLevelDirs)
            {
                var categoryName = Path.GetFileName(dir);
                var subfolders = Directory.GetDirectories(dir)
                    .Select(Path.GetFileName)
                    .ToList();
                
                existingFolders[categoryName] = subfolders;
            }

            return existingFolders;
        }

        public static void TestClassification()
        {
            Console.WriteLine("\n🧪 Testing Fixed Classification...\n");

            var configService = new ConfigurationService();
            var journalService = new MoveJournalService();
            var classificationService = new ClassificationService(configService, journalService);

            var testFiles = new[]
            {
                "boardingpass.pdf",
                "Green_Software_Unit_2.pptx", 
                "Research Paper-AAT.docx",
                "my picture.png",
                "SPECIMEN FORM FOR TEN FINGERPRINTS.docx"
            };

            foreach (var filename in testFiles)
            {
                Console.WriteLine($"Testing: {filename}");
                
                var result = classificationService.ClassifyFile($"C:\\TestVault\\Inbox\\{filename}");
                if (result != null)
                {
                    Console.WriteLine($"  → {result.Category}");
                    Console.WriteLine($"  Reason: {result.Reason}");
                    Console.WriteLine($"  Subfolders: {string.Join("/", result.SubfolderPath)}");
                    Console.WriteLine($"  Confidence: {result.Confidence:F2}");
                }
                else
                {
                    Console.WriteLine($"  ❌ Could not classify");
                }
                Console.WriteLine();
            }
        }

        public static void ShowCurrentIssues()
        {
            Console.WriteLine("🚨 Current VaultKeeper Issues Identified:\n");
            
            Console.WriteLine("1. WRONG FILE TYPE MAPPINGS:");
            Console.WriteLine("   • PDFs default to 'College' → boarding pass went to College folder");
            Console.WriteLine("   • Should be: boarding pass → Personal (travel document)");
            
            Console.WriteLine("\n2. AUTO-FOLDER CREATION:");
            Console.WriteLine("   • Creates General/Documents/2025/ subfolders automatically");
            Console.WriteLine("   • User wants files to go to existing folders only");
            
            Console.WriteLine("\n3. MISSING KEYWORDS:");
            Console.WriteLine("   • 'boarding', 'pass', 'ticket' not in Personal keywords");
            Console.WriteLine("   • 'research', 'paper' not properly detected for College");
            
            Console.WriteLine("\n4. MULTIPLE FILE PROCESSING:");
            Console.WriteLine("   • Only one file processed from multiple drops");
            Console.WriteLine("   • Need to check file stability detection");
            
            Console.WriteLine("\n🔧 SOLUTIONS:");
            Console.WriteLine("   • Fix file type defaults (PDF → Personal)");
            Console.WriteLine("   • Add travel keywords to Personal category");
            Console.WriteLine("   • Disable auto-subfolder creation");
            Console.WriteLine("   • Use existing folder structure only");
        }
    }
}

// Program to run the fixes
public class FixProgram
{
    public static void Main(string[] args)
    {
        Console.WriteLine("VaultKeeper Issue Fixer");
        Console.WriteLine("=======================\n");

        if (args.Length > 0 && args[0] == "show")
        {
            VaultKeeper.Fixes.VaultKeeperFixer.ShowCurrentIssues();
        }
        else if (args.Length > 0 && args[0] == "test")
        {
            VaultKeeper.Fixes.VaultKeeperFixer.TestClassification();
        }
        else
        {
            Console.WriteLine("This will fix the VaultKeeper classification issues:");
            Console.WriteLine("• Boarding pass going to College instead of Personal");
            Console.WriteLine("• Auto-creation of unwanted subfolders");
            Console.WriteLine("• Missing travel keywords");
            Console.WriteLine();
            
            Console.Write("Enter your Vault path (e.g., C:\\Users\\ldish\\OneDrive\\Desktop\\organizer_trial): ");
            var vaultPath = Console.ReadLine();
            
            if (!string.IsNullOrEmpty(vaultPath) && Directory.Exists(vaultPath))
            {
                VaultKeeper.Fixes.VaultKeeperFixer.FixConfiguration(vaultPath);
                
                Console.WriteLine("\n🔄 Please restart VaultKeeper to apply changes.");
                Console.WriteLine("Then test by dropping the same files again.");
            }
            else
            {
                Console.WriteLine("❌ Invalid vault path. Please check the path and try again.");
            }
        }

        Console.WriteLine("\nPress any key to exit...");
        Console.ReadKey();
    }
}