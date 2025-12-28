using System.Collections.Generic;

namespace VaultKeeper.Classification.Vocabularies
{
    /// <summary>
    /// Centralized controlled vocabularies for filename classification
    /// All vocabularies are stored here for easy extension and maintenance
    /// </summary>
    public static class ControlledVocabularies
    {
        /// <summary>
        /// Noise tokens that should be removed during normalization
        /// </summary>
        public static readonly HashSet<string> NoiseTokens = new(StringComparer.OrdinalIgnoreCase)
        {
            "final", "v1", "v2", "v3", "v4", "v5", "copy", "new", "latest", "temp", "draft",
            "backup", "old", "original", "revised", "updated", "edited", "modified"
        };

        /// <summary>
        /// Academic subjects mapping
        /// Key: normalized token, Value: full subject name
        /// </summary>
        public static readonly Dictionary<string, string> AcademicSubjects = new(StringComparer.OrdinalIgnoreCase)
        {
            // Computer Science
            ["dsa"] = "Data Structures",
            ["ds"] = "Data Structures", 
            ["algo"] = "Algorithms",
            ["algorithms"] = "Algorithms",
            ["os"] = "Operating Systems",
            ["cn"] = "Computer Networks",
            ["dbms"] = "Databases",
            ["database"] = "Databases",
            ["ml"] = "Machine Learning",
            ["ai"] = "Artificial Intelligence",
            ["compiler"] = "Compiler Design",
            ["software"] = "Software Engineering",
            ["oops"] = "Object Oriented Programming",
            ["java"] = "Java Programming",
            ["python"] = "Python Programming",
            ["cpp"] = "C++ Programming",
            ["javascript"] = "JavaScript",
            ["web"] = "Web Development",

            // Mathematics
            ["math"] = "Mathematics",
            ["calculus"] = "Calculus",
            ["algebra"] = "Algebra",
            ["geometry"] = "Geometry",
            ["statistics"] = "Statistics",
            ["probability"] = "Probability",
            ["discrete"] = "Discrete Mathematics",

            // Sciences
            ["physics"] = "Physics",
            ["chemistry"] = "Chemistry",
            ["biology"] = "Biology",
            ["organic"] = "Organic Chemistry",
            ["inorganic"] = "Inorganic Chemistry",

            // Other subjects
            ["english"] = "English",
            ["history"] = "History",
            ["economics"] = "Economics",
            ["psychology"] = "Psychology"
        };

        /// <summary>
        /// Academic document types
        /// </summary>
        public static readonly Dictionary<string, string> AcademicDocumentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            ["notes"] = "Notes",
            ["note"] = "Notes",
            ["assignment"] = "Assignment",
            ["homework"] = "Assignment",
            ["hw"] = "Assignment",
            ["lab"] = "Lab",
            ["practical"] = "Lab",
            ["exam"] = "Exam",
            ["test"] = "Exam",
            ["quiz"] = "Quiz",
            ["midterm"] = "Exam",
            ["final"] = "Exam",
            ["lecture"] = "Lecture",
            ["slides"] = "Lecture",
            ["presentation"] = "Presentation",
            ["project"] = "Project",
            ["tutorial"] = "Tutorial",
            ["syllabus"] = "Syllabus",
            ["schedule"] = "Schedule"
        };

        /// <summary>
        /// Work-related document types
        /// </summary>
        public static readonly Dictionary<string, string> WorkDocumentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            ["resume"] = "Resume",
            ["cv"] = "Resume",
            ["offer"] = "Offer Letter",
            ["contract"] = "Contract",
            ["agreement"] = "Contract",
            ["invoice"] = "Invoice",
            ["bill"] = "Invoice",
            ["receipt"] = "Receipt",
            ["report"] = "Report",
            ["analysis"] = "Report",
            ["presentation"] = "Presentation",
            ["meeting"] = "Meeting Notes",
            ["minutes"] = "Meeting Notes",
            ["proposal"] = "Proposal",
            ["specification"] = "Specification",
            ["requirements"] = "Requirements",
            ["documentation"] = "Documentation",
            ["manual"] = "Manual",
            ["guide"] = "Guide",
            ["policy"] = "Policy",
            ["procedure"] = "Procedure"
        };

        /// <summary>
        /// Personal document types
        /// </summary>
        public static readonly Dictionary<string, string> PersonalDocumentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            ["bill"] = "Bill",
            ["invoice"] = "Bill",
            ["receipt"] = "Receipt",
            ["statement"] = "Statement",
            ["gym"] = "Health",
            ["health"] = "Health",
            ["medical"] = "Health",
            ["doctor"] = "Health",
            ["hospital"] = "Health",
            ["insurance"] = "Insurance",
            ["travel"] = "Travel",
            ["vacation"] = "Travel",
            ["trip"] = "Travel",
            ["flight"] = "Travel",
            ["hotel"] = "Travel",
            ["family"] = "Family",
            ["photo"] = "Photos",
            ["picture"] = "Photos",
            ["image"] = "Photos",
            ["tax"] = "Finance",
            ["bank"] = "Finance",
            ["finance"] = "Finance",
            ["investment"] = "Finance",
            ["loan"] = "Finance",
            ["mortgage"] = "Finance"
        };

        /// <summary>
        /// Domain hint keywords that suggest a particular category
        /// </summary>
        public static readonly Dictionary<string, string> DomainHints = new(StringComparer.OrdinalIgnoreCase)
        {
            // College hints
            ["university"] = "College",
            ["college"] = "College",
            ["school"] = "College",
            ["student"] = "College",
            ["course"] = "College",
            ["semester"] = "College",
            ["grade"] = "College",
            ["study"] = "College",
            ["learn"] = "College",

            // Work hints
            ["company"] = "Work",
            ["office"] = "Work",
            ["business"] = "Work",
            ["corporate"] = "Work",
            ["professional"] = "Work",
            ["client"] = "Work",
            ["project"] = "Work",
            ["team"] = "Work",
            ["department"] = "Work",

            // Personal hints
            ["personal"] = "Personal",
            ["private"] = "Personal",
            ["home"] = "Personal",
            ["family"] = "Personal",
            ["self"] = "Personal"
        };

        /// <summary>
        /// Common company names that suggest work category
        /// </summary>
        public static readonly HashSet<string> CompanyNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "google", "microsoft", "amazon", "apple", "meta", "facebook", "netflix", "uber", 
            "airbnb", "tesla", "nvidia", "intel", "adobe", "salesforce", "oracle", "ibm",
            "linkedin", "twitter", "spotify", "dropbox", "slack", "zoom", "github"
        };

        /// <summary>
        /// Numeric patterns that provide context
        /// </summary>
        public static readonly Dictionary<string, string> NumericPatterns = new(StringComparer.OrdinalIgnoreCase)
        {
            // Assignment numbers
            ["1"] = "sequence",
            ["2"] = "sequence", 
            ["3"] = "sequence",
            ["4"] = "sequence",
            ["5"] = "sequence",
            
            // Years
            ["2020"] = "year",
            ["2021"] = "year",
            ["2022"] = "year", 
            ["2023"] = "year",
            ["2024"] = "year",
            ["2025"] = "year",
            
            // Months
            ["january"] = "month",
            ["february"] = "month",
            ["march"] = "month",
            ["april"] = "month",
            ["may"] = "month",
            ["june"] = "month",
            ["july"] = "month",
            ["august"] = "month",
            ["september"] = "month",
            ["october"] = "month",
            ["november"] = "month",
            ["december"] = "month",
            ["jan"] = "month",
            ["feb"] = "month",
            ["mar"] = "month",
            ["apr"] = "month",
            ["jun"] = "month",
            ["jul"] = "month",
            ["aug"] = "month",
            ["sep"] = "month",
            ["oct"] = "month",
            ["nov"] = "month",
            ["dec"] = "month"
        };
    }
}