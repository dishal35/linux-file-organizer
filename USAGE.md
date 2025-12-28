# VaultKeeper Usage Guide

## Initial Setup

1. **First Run**
   - Launch VaultKeeper.exe
   - Select a folder to use as your Vault (e.g., `C:\Users\YourName\Documents\MyVault`)
   - VaultKeeper creates an `Inbox` folder automatically

2. **Create Your Categories**
   - Manually create top-level folders in your Vault:
     - `College` (for academic files)
     - `Work` (for professional documents)
     - `Personal` (for personal documents)
   - You can create any categories you want - these are just examples

## Daily Usage

### Organizing Files
1. **Drop files into Inbox**: Copy or move any file into `Vault/Inbox/`
2. **Automatic Processing**: VaultKeeper detects the file and:
   - Analyzes the filename for keywords
   - Determines the best category
   - Creates appropriate subfolders
   - Moves the file safely
3. **Get Notified**: Small notification shows where the file was moved

### Example File Processing

**File**: `DSA_Assignment_2025.pdf` dropped in Inbox
- **Category**: College (matched keyword "DSA")
- **Subfolders**: DSA/Assignment/2025/
- **Final Location**: `Vault/College/DSA/Assignment/2025/DSA_Assignment_2025.pdf`

**File**: `Resume_v3.docx` dropped in Inbox
- **Category**: Work (matched keyword "resume")
- **Subfolders**: General/Documents/
- **Final Location**: `Vault/Work/General/Documents/Resume_v3.docx`

## System Tray Interface

Right-click the VaultKeeper icon in your system tray:

- **Pause/Resume Organization**: Temporarily stop file processing
- **Open Vault Folder**: Quick access to your organized files
- **View Move History**: See all file moves with undo options
- **Undo Last Move**: Quickly reverse the most recent file move
- **Configuration**: Adjust settings and preferences

## Understanding File Classification

### Keyword Matching
VaultKeeper looks for these keywords in filenames:

**College Keywords**: notes, assignment, exam, lecture, homework, study, dsa, algorithm, math, physics, chemistry

**Work Keywords**: resume, cv, offer, company, project, meeting, presentation, report, contract, invoice

**Personal Keywords**: bill, receipt, invoice, gym, health, travel, vacation, family, photo, tax, insurance

### File Type Fallback
If no keywords match, VaultKeeper uses file extensions:
- `.pdf` → College
- `.docx`, `.xlsx`, `.pptx` → Work  
- `.jpg`, `.png` → Personal

### Subfolder Generation

**College Files** follow pattern: `Subject/Type/Year/`
- Example: `College/Math/Notes/2025/`

**Work Files** follow pattern: `Project/Type/`
- Example: `Work/JobSearch/Resume/`

**Personal Files** follow pattern: `Category/Subcategory/Year/`
- Example: `Personal/Health/Gym/2025/`

## Undo and History

### Viewing Move History
1. Right-click tray icon → "View Move History"
2. See all file moves with timestamps and reasons
3. Select any move to see detailed explanation

### Undoing Moves
1. **Undo Last Move**: Right-click tray icon → "Undo Last Move"
2. **Undo Specific Move**: In Move History, select move → "Undo Selected"
3. Files are safely moved back to Inbox with unique names if conflicts exist

### Move Explanations
Every file move includes:
- Which keywords were matched
- Why that category was chosen
- How subfolders were determined
- Confidence level of the decision

## Configuration Options

Access via right-click tray icon → "Configuration":

- **Enable/Disable**: Turn automatic organization on/off
- **Notifications**: Show/hide move notifications
- **File Stability Delay**: How long to wait for file writes to complete (default: 2000ms)

## Best Practices

### Filename Conventions
- Use descriptive filenames with relevant keywords
- Include subject/project names when possible
- Examples:
  - `Math101_Homework_Chapter5.pdf`
  - `Google_Interview_Preparation.docx`
  - `Gym_Membership_Receipt_2025.jpg`

### Folder Management
- Let VaultKeeper create all subfolders automatically
- Only create/modify top-level category folders manually
- Don't rename auto-generated subfolders (they may be recreated)

### File Conflicts
- VaultKeeper never overwrites files
- Duplicate files get numbered suffixes: `file_1.pdf`, `file_2.pdf`
- Use Move History to identify and clean up duplicates

## Troubleshooting

### Files Not Being Processed
1. Check that VaultKeeper is running (tray icon visible)
2. Verify files are in the correct Inbox folder
3. Ensure files aren't locked by other applications
4. Check Move History for any error messages

### Wrong Category Assignment
1. Use "Undo Last Move" to reverse the decision
2. Rename the file with clearer keywords
3. Drop it back in Inbox for reprocessing
4. VaultKeeper learns from corrections over time

### Performance Issues
1. Increase File Stability Delay in Configuration
2. Avoid dropping many large files simultaneously
3. Check available disk space in Vault location

## Advanced Features

### Learning System
- VaultKeeper remembers your corrections
- If you manually move a file, it learns the preferred category
- Future files with similar names use learned preferences

### Batch Processing
- Drop multiple files in Inbox simultaneously
- VaultKeeper processes them one by one safely
- Progress shown in notifications

### File Type Support
- Works with any file type
- No size limits (within disk space)
- Handles special characters in filenames
- Supports very long file paths

## Security and Privacy

- **No Cloud Access**: Everything stays on your computer
- **No Account Required**: Completely offline operation
- **User Permissions Only**: No admin rights needed
- **Vault Isolation**: Only touches files in your chosen Vault folder
- **Complete Audit Trail**: Every action is logged and reversible