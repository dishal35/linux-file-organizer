@echo off
echo Fixing VaultKeeper Configuration...
echo.

REM Navigate to AppData VaultKeeper folder
cd /d "%APPDATA%\VaultKeeper"

REM Backup current config
if exist config.json (
    copy config.json config.json.backup
    echo Backed up current configuration
)

REM Create fixed configuration
echo Creating fixed configuration...
(
echo {
echo   "VaultPath": "C:\\Users\\ldish\\OneDrive\\Desktop\\organizer_trial",
echo   "IsEnabled": true,
echo   "FileStabilityDelayMs": 2000,
echo   "MaxRetryAttempts": 3,
echo   "ShowNotifications": true,
echo   "CategoryKeywords": {
echo     "College": {
echo       "Keywords": ["notes", "assignment", "exam", "lecture", "homework", "study", "course", "class", "dsa", "algorithm", "math", "physics", "chemistry", "university", "school", "student", "professor", "grade", "semester", "tutorial", "lesson", "chapter", "textbook", "syllabus", "schedule", "cs", "comp", "sci", "engineering", "biology", "literature", "history", "unit", "presentation", "research", "paper", "project", "thesis", "dissertation"],
echo       "Schema": {
echo         "Levels": [],
echo         "IncludeYear": false,
echo         "YearPosition": "end"
echo       }
echo     },
echo     "Work": {
echo       "Keywords": ["resume", "cv", "offer", "company", "meeting", "report", "contract", "invoice", "salary", "job", "career", "interview", "linkedin", "portfolio", "client", "business", "professional", "office", "email", "memo", "proposal", "budget", "finance", "accounting", "hr", "human", "resources"],
echo       "Schema": {
echo         "Levels": [],
echo         "IncludeYear": false,
echo         "YearPosition": "end"
echo       }
echo     },
echo     "Personal": {
echo       "Keywords": ["bill", "receipt", "invoice", "gym", "health", "travel", "vacation", "family", "photo", "document", "tax", "insurance", "home", "house", "apartment", "rent", "mortgage", "utility", "electric", "water", "gas", "internet", "phone", "mobile", "car", "vehicle", "shopping", "grocery", "food", "restaurant", "entertainment", "hobby", "friend", "birthday", "anniversary", "holiday", "christmas", "boarding", "pass", "ticket", "flight", "hotel", "booking", "reservation", "passport", "visa"],
echo       "Schema": {
echo         "Levels": [],
echo         "IncludeYear": false,
echo         "YearPosition": "end"
echo       }
echo     }
echo   },
echo   "FileTypeCategories": {
echo     ".pdf": "Personal",
echo     ".docx": "Personal",
echo     ".doc": "Personal",
echo     ".xlsx": "Personal",
echo     ".pptx": "College",
echo     ".jpg": "Personal",
echo     ".jpeg": "Personal",
echo     ".png": "Personal",
echo     ".txt": "Personal",
echo     ".mp4": "Personal",
echo     ".mov": "Personal",
echo     ".avi": "Personal",
echo     ".mp3": "Personal",
echo     ".zip": "Personal"
echo   },
echo   "UserDecisions": {}
echo }
) > config.json

echo.
echo ✅ Configuration fixed!
echo.
echo Changes made:
echo • PDFs now go to Personal (fixes boarding pass issue)
echo • Added travel keywords: boarding, pass, ticket, flight, etc.
echo • Disabled auto-subfolder creation
echo • Files now go directly to top-level folders
echo.
echo 📁 New behavior:
echo • boardingpass.pdf → Personal/
echo • Research Paper.docx → Personal/
echo • Presentation.pptx → College/
echo • my picture.png → Personal/
echo.
echo 🔄 Please restart VaultKeeper to apply changes!
echo.
pause