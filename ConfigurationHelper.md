# VaultKeeper Configuration Customization

## Configuration File Location
`%APPDATA%\VaultKeeper\config.json`

## Current Default Settings

### File Type Mappings (causing your issue)
```json
"FileTypeCategories": {
  ".pdf": "College",
  ".docx": "Work",     ← This is why .docx files go to Work
  ".doc": "Work",
  ".xlsx": "Work",
  ".pptx": "Work",
  ".jpg": "Personal",
  ".png": "Personal",
  ".txt": "College"
}
```

### Category Keywords
```json
"CategoryKeywords": {
  "College": {
    "Keywords": ["notes", "assignment", "exam", "lecture", "homework", "study", "course", "class", "dsa", "algorithm", "math", "physics", "chemistry"]
  },
  "Work": {
    "Keywords": ["resume", "cv", "offer", "company", "project", "meeting", "presentation", "report", "contract", "invoice", "salary"]
  },
  "Personal": {
    "Keywords": ["bill", "receipt", "invoice", "gym", "health", "travel", "vacation", "family", "photo", "document", "tax", "insurance"]
  }
}
```

## How to Customize

### 1. Change File Type Defaults
Edit the config file to change which category file types default to:

```json
"FileTypeCategories": {
  ".pdf": "Personal",     ← Change PDFs to Personal
  ".docx": "Personal",    ← Change Word docs to Personal
  ".jpg": "Personal",
  ".png": "Personal"
}
```

### 2. Add More Keywords
Add keywords that match your file naming patterns:

```json
"College": {
  "Keywords": ["notes", "assignment", "homework", "study", "university", "school", "course", "tutorial", "lesson"]
},
"Personal": {
  "Keywords": ["bill", "receipt", "family", "vacation", "medical", "insurance", "bank", "finance", "personal"]
}
```

### 3. Create New Categories
Add entirely new categories:

```json
"Photography": {
  "Keywords": ["photo", "camera", "wedding", "portrait", "landscape"],
  "Schema": {
    "Levels": ["Event", "Date"],
    "IncludeYear": true,
    "YearPosition": "end"
  }
}
```

## Quick Fixes for Your Current Issue

### Option A: Change File Type Defaults
1. Close VaultKeeper
2. Edit `%APPDATA%\VaultKeeper\config.json`
3. Change `.docx`, `.pdf`, etc. to your preferred default category
4. Restart VaultKeeper

### Option B: Use Descriptive Filenames
- `Family_Photo_Vacation.jpg` → Personal/Family/Photos/2025/
- `Medical_Bill_January.pdf` → Personal/Health/Medical/2025/
- `Tax_Document_2024.pdf` → Personal/Finance/Tax/2025/

### Option C: Let the App Learn
1. Use "Undo Last Move" from tray menu
2. Manually move the file to correct location
3. VaultKeeper will remember your preference for similar filenames

## Testing Your Changes
1. Drop a test file in Inbox
2. Check where it goes
3. Use "View Move History" to see the classification reason
4. Adjust keywords/mappings as needed