# VaultKeeper - Intelligent File Organization

A Windows desktop application that automatically organizes files in a user-defined Vault directory using AI-assisted classification and subfolder generation.

## Core Principles
- User controls categories, app controls structure
- Never overwrite files
- Every move is explainable and undoable
- Runs silently in background
- No cloud, no accounts, user-level permissions only

## Directory Structure
```
Vault/
├── Inbox/           (drop files here)
├── College/         (user-created)
├── Work/           (user-created)
└── Personal/       (user-created)
```

## Tech Stack
- C# .NET 7+
- Windows Forms (tray app)
- FileSystemWatcher
- SQLite for move journal
- JSON for configuration

## Features
- Real-time file watching with stability detection
- Intelligent classification using keywords and file types
- Automatic subfolder generation
- Complete undo system
- Explainable decisions
- System tray interface