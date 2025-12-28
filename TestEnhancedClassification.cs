using System;
using System.IO;
using VaultKeeper.Services;
using VaultKeeper.Classification;
using VaultKeeper.Classification.Models;

namespace VaultKeeper.Testing
{
    /// <summary>
    /// Test the enhanced classification system with real examples
    /// </summary>
    public class TestEnhancedClassification
    {
        public static void RunTests()
        {
            Console.WriteLine("=== VaultKeeper Enhanced Classification Tests ===\n");

            var configService = new ConfigurationService();
            var journalService = new MoveJournalService();
            var classificationService = new ClassificationService(configService, journalService);
            var engine = new FilenameClassificationEngine();

            // Test cases with expected results
            var testCases = new[]
            {
                // College files
                ("DSA_Assignment_1.pdf", "College", "DSA", "Assignment"),
                ("Math_Notes_Chapter5.pdf", "College", "Math", "Notes"),
                ("Physics_Exam_Midterm.pdf", "College", "Physics", "Exam"),
                ("CS101_Homework_Week3.docx", "College", "CS", "Assignment"),
                ("Algorithm_Study_Guide.pdf", "College", "DSA", "Notes"),
                
                // Work files
                ("Resume_Final_2025.docx", "Work", "General", "Resume"),
                ("Google_Interview_Prep.pdf", "Work", "Google", "Documents"),
                ("Meeting_Notes_Project_Alpha.docx", "Work", "Alpha", "Documents"),
                ("Salary_Negotiation_Tips.pdf", "Work", "General", "Documents"),
                ("Contract_Amazon_Offer.pdf", "Work", "Amazon", "Contract"),
                
                // Personal files
                ("Gym_Membership_Receipt.pdf", "Personal", "Health", "Gym"),
                ("Tax_Documents_2024.pdf", "Personal", "Finance", "Tax"),
                ("Family_Vacation_Photos.jpg", "Personal", "Family", "Documents"),
                ("Medical_Bill_January.pdf", "Personal", "Health", "Medical"),
                ("Bank_Statement_December.pdf", "Personal", "Finance", "Bills"),
                
                // Edge cases
                ("Untitled_Document.docx", "Work", "General", "Documents"), // Should fallback to file type
                ("IMG_20250101_123456.jpg", "Personal", "General", "Documents"), // Generic image
                ("Random_File_Name.txt", "College", "General", "Notes") // Text file fallback
            };

            int passed = 0;
            int total = testCases.Length;

            foreach (var (filename, expectedCategory, expectedSubfolder1, expectedSubfolder2) in testCases)
            {
                Console.WriteLine($"Testing: {filename}");
                
                try
                {
                    // Test the advanced engine directly
                    var engineResult = engine.ClassifyFilename(filename);
                    Console.WriteLine($"  Engine: {engineResult.TopLevelCategory} (confidence: {engineResult.Confidence:F2})");
                    Console.WriteLine($"  Explanation: {engineResult.Explanation}");
                    Console.WriteLine($"  Signals: Subject={engineResult.Signals.Subject}, Type={engineResult.Signals.DocumentType}");
                    
                    // Test through the service
                    var serviceResult = classificationService.ClassifyFile($"C:\\TestVault\\Inbox\\{filename}");
                    
                    if (serviceResult != null)
                    {
                        Console.WriteLine($"  Service: {serviceResult.Category} -> {string.Join("/", serviceResult.SubfolderPath)}");
                        Console.WriteLine($"  Reason: {serviceResult.Reason}");
                        Console.WriteLine($"  Confidence: {serviceResult.Confidence:F2}");
                        
                        // Check if classification matches expectations
                        bool categoryMatch = serviceResult.Category == expectedCategory;
                        bool hasExpectedSubfolders = serviceResult.SubfolderPath.Count >= 2;
                        
                        if (categoryMatch)
                        {
                            Console.WriteLine($"  ✓ Category correct: {serviceResult.Category}");
                            passed++;
                        }
                        else
                        {
                            Console.WriteLine($"  ✗ Category mismatch: expected {expectedCategory}, got {serviceResult.Category}");
                        }
                        
                        if (hasExpectedSubfolders)
                        {
                            Console.WriteLine($"  ✓ Subfolders generated: {string.Join("/", serviceResult.SubfolderPath)}");
                        }
                        else
                        {
                            Console.WriteLine($"  ⚠ Limited subfolders: {string.Join("/", serviceResult.SubfolderPath)}");
                        }
                    }
                    else
                    {
                        Console.WriteLine($"  ✗ Classification failed - returned null");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  ✗ Exception: {ex.Message}");
                }
                
                Console.WriteLine();
            }

            Console.WriteLine($"=== Test Results ===");
            Console.WriteLine($"Passed: {passed}/{total} ({(double)passed/total*100:F1}%)");
            
            if (passed == total)
            {
                Console.WriteLine("🎉 All tests passed! Enhanced classification is working correctly.");
            }
            else
            {
                Console.WriteLine("⚠️  Some tests failed. Check the classification logic or test expectations.");
            }

            // Test engine validation
            Console.WriteLine("\n=== Engine Validation ===");
            bool engineValid = engine.ValidateEngine();
            Console.WriteLine($"Engine validation: {(engineValid ? "✓ PASSED" : "✗ FAILED")}");

            // Test improvement suggestions
            Console.WriteLine("\n=== Improvement Suggestions ===");
            var poorFilenames = new[] { "document.pdf", "file.docx", "untitled.txt", "image.jpg" };
            
            foreach (var filename in poorFilenames)
            {
                var suggestions = engine.GetImprovementSuggestions(filename);
                Console.WriteLine($"{filename}: {suggestions}");
            }
        }

        public static void TestRealWorldScenarios()
        {
            Console.WriteLine("\n=== Real World Scenario Tests ===\n");

            var configService = new ConfigurationService();
            var journalService = new MoveJournalService();
            var classificationService = new ClassificationService(configService, journalService);

            // Simulate real user files
            var realFiles = new[]
            {
                "Screenshot 2025-01-15 at 10.30.45 AM.png",
                "Untitled document.docx",
                "IMG_1234.jpg",
                "New Text Document.txt",
                "Copy of Resume.pdf",
                "WhatsApp Image 2025-01-15 at 9.45.32 PM.jpeg",
                "Document1.pdf",
                "Presentation1.pptx",
                "Spreadsheet1.xlsx"
            };

            foreach (var filename in realFiles)
            {
                Console.WriteLine($"Real file: {filename}");
                
                var result = classificationService.ClassifyFile($"C:\\TestVault\\Inbox\\{filename}");
                if (result != null)
                {
                    Console.WriteLine($"  → {result.Category}/{string.Join("/", result.SubfolderPath)}");
                    Console.WriteLine($"  Reason: {result.Reason}");
                    Console.WriteLine($"  Confidence: {result.Confidence:F2}");
                    
                    if (result.RequiresUserConfirmation)
                    {
                        Console.WriteLine($"  ⚠️  Requires user confirmation (low confidence)");
                    }
                }
                else
                {
                    Console.WriteLine($"  ❌ Could not classify");
                }
                Console.WriteLine();
            }
        }
    }
}

// Program entry point for testing
public class Program
{
    public static void Main(string[] args)
    {
        try
        {
            VaultKeeper.Testing.TestEnhancedClassification.RunTests();
            VaultKeeper.Testing.TestEnhancedClassification.TestRealWorldScenarios();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Test execution failed: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
        }
        
        Console.WriteLine("\nPress any key to exit...");
        Console.ReadKey();
    }
}