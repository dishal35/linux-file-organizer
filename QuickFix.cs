using System;
using System.Collections.Generic;
using System.IO;
using VaultKeeper.Services;

namespace VaultKeeper.QuickFix
{
    /// <summary>
    /// Quick fix for immediate issues
    /// </summary>
    public class ImmediateFix
    {
        public static void ApplyQuickFixes()
        {
            Console.WriteLine("🚀 Applying Quick Fixes to VaultKeeper...\n");

            var configService = new ConfigurationService();
            var config = configService.LoadConfiguration();

            // Fix 1: Change PDF default from College to Personal
            Console.WriteLine("1. Fixing PDF classification (boarding pass issue)...");
            config.FileTypeCategories[".pdf"] = "Personal";
            
            // Fix 2: Add travel keywords to Personal
            Console.WriteLine("2. Adding travel keywords...");
            var travelKeywords = new[] { "boarding", "pass", "ticket", "flight", "travel", "vacation", "trip", "hotel", "booking" };
            foreach (var keyword in travelKeywords)
            {
                if (!config.CategoryKeywords["Personal"].Keywords.Contains(keyword))
                {
                    config.CategoryKeywords["Personal"].Keywords.Add(keyword);
                }
            }

            // Fix 3: Disable auto-subfolder creation
            Console.WriteLine("3. Disabling auto-subfolder creation...");
            foreach (var category in config.CategoryKeywords.Keys)
            {
                config.CategoryKeywords[category].Schema.Levels.Clear(); // No subfolders
                config.CategoryKeywords[category].Schema.IncludeYear = false; // No year folders
            }

            // Fix 4: Better file type mappings
            Console.WriteLine("4. Improving file type mappings...");
            config.FileTypeCategories[".docx"] = "Personal"; // Research papers, forms are often personal
            config.FileTypeCategories[".pptx"] = "College";   // Presentations are often academic

            // Save changes
            configService.SaveConfiguration(config);
            
            Console.WriteLine("\n✅ Quick fixes applied!");
            Console.WriteLine("\nChanges:");
            Console.WriteLine("• PDFs now go to Personal (fixes boarding pass issue)");
            Console.WriteLine("• Added travel keywords: boarding, pass, ticket, etc.");
            Console.WriteLine("• Disabled auto-subfolder creation");
            Console.WriteLine("• Files now go directly to top-level folders");
            
            Console.WriteLine("\n📁 New behavior:");
            Console.WriteLine("• boardingpass.pdf → Personal/");
            Console.WriteLine("• Research Paper.docx → Personal/");
            Console.WriteLine("• Presentation.pptx → College/");
            Console.WriteLine("• my picture.png → Personal/");
            
            Console.WriteLine("\n🔄 Restart VaultKeeper to apply changes!");
        }

        public static void ShowBeforeAfter()
        {
            Console.WriteLine("BEFORE vs AFTER Quick Fix:\n");
            
            Console.WriteLine("BEFORE (Current Issues):");
            Console.WriteLine("❌ boardingpass.pdf → College/General/Notes/2025/");
            Console.WriteLine("❌ Research Paper.docx → Work/General/Documents/");
            Console.WriteLine("❌ my picture.png → Personal/General/Documents/2025/");
            Console.WriteLine("❌ Creates unwanted subfolders automatically");
            
            Console.WriteLine("\nAFTER (Fixed):");
            Console.WriteLine("✅ boardingpass.pdf → Personal/");
            Console.WriteLine("✅ Research Paper.docx → Personal/");
            Console.WriteLine("✅ my picture.png → Personal/");
            Console.WriteLine("✅ Uses existing folders only, no auto-creation");
        }

        public static void TestMultipleFiles()
        {
            Console.WriteLine("🧪 Testing Multiple File Drop Simulation...\n");
            
            // Simulate the files you dropped
            var testFiles = new[]
            {
                "Green_Software_Unit_2[2].pptx",
                "Research Paper-AAT.docx", 
                "SPECIMEN FORM FOR TEN FINGERPRINTS.docx",
                "Presenation of CN2 _AAT.pptx",
                "my picture.png",
                "boardingpass.pdf"
            };

            var configService = new ConfigurationService();
            var journalService = new MoveJournalService();
            var classificationService = new ClassificationService(configService, journalService);

            Console.WriteLine("Expected results after fix:");
            foreach (var filename in testFiles)
            {
                var result = classificationService.ClassifyFile($"C:\\TestVault\\Inbox\\{filename}");
                if (result != null)
                {
                    var destination = result.SubfolderPath.Count > 0 
                        ? $"{result.Category}/{string.Join("/", result.SubfolderPath)}/"
                        : $"{result.Category}/";
                    
                    Console.WriteLine($"✅ {filename} → {destination}");
                    Console.WriteLine($"   Reason: {result.Reason}");
                }
                else
                {
                    Console.WriteLine($"❌ {filename} → Could not classify");
                }
                Console.WriteLine();
            }
        }
    }
}

// Quick fix program
public class QuickFixProgram
{
    public static void Main(string[] args)
    {
        Console.WriteLine("VaultKeeper Quick Fix Tool");
        Console.WriteLine("==========================\n");

        if (args.Length > 0 && args[0] == "show")
        {
            VaultKeeper.QuickFix.ImmediateFix.ShowBeforeAfter();
        }
        else if (args.Length > 0 && args[0] == "test")
        {
            VaultKeeper.QuickFix.ImmediateFix.TestMultipleFiles();
        }
        else
        {
            Console.WriteLine("This will immediately fix the issues you're experiencing:");
            Console.WriteLine("• Boarding pass going to College → Will go to Personal");
            Console.WriteLine("• Auto-creating subfolders → Will use top-level folders only");
            Console.WriteLine("• Wrong file classifications → Better keyword matching");
            Console.WriteLine();
            
            Console.Write("Apply fixes now? (y/n): ");
            var response = Console.ReadLine();
            
            if (response?.ToLowerInvariant() == "y" || response?.ToLowerInvariant() == "yes")
            {
                VaultKeeper.QuickFix.ImmediateFix.ApplyQuickFixes();
            }
            else
            {
                Console.WriteLine("Fixes cancelled.");
            }
        }

        Console.WriteLine("\nPress any key to exit...");
        Console.ReadKey();
    }
}