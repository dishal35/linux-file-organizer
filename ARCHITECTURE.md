# VaultKeeper System Architecture

## Overview
VaultKeeper is a Windows desktop application that automatically organizes files using intelligent classification and subfolder generation. The system is designed for stability, explainability, and user trust.

## Core Architecture

### 1. Application Layer (`VaultKeeperApplication`)
- **Purpose**: Main application coordinator and lifecycle manager
- **Responsibilities**:
  - Initialize all services
  - Handle application startup/shutdown
  - Coordinate between UI and services
  - Manage application state

### 2. Services Layer

#### ConfigurationService
- **Purpose**: Manage application configuration and user preferences
- **Storage**: JSON file in `%APPDATA%/VaultKeeper/config.json`
- **Features**:
  - Default keyword mappings for categories
  - File type associations
  - User decision learning
  - Subfolder schema definitions

#### FileWatcherService
- **Purpose**: Monitor Inbox folder and process new files
- **Technology**: `FileSystemWatcher` with stability detection
- **Key Features**:
  - File stability detection (waits for writes to complete)
  - Temporary file filtering
  - Safe file moving with conflict resolution
  - Error handling and retry logic

#### ClassificationService
- **Purpose**: Intelligent file classification using multiple strategies
- **Classification Methods** (in priority order):
  1. **User Decisions**: Previously stored user choices
  2. **Keyword Matching**: Filename analysis with confidence scoring
  3. **File Type**: Extension-based fallback classification
- **Subfolder Generation**: Rule-based path creation with sanitization

#### MoveJournalService
- **Purpose**: Complete audit trail and undo functionality
- **Storage**: SQLite database in `%APPDATA%/VaultKeeper/journal.db`
- **Features**:
  - Record every file move with timestamp and reason
  - Undo individual moves or recent batches
  - Move explanations for user transparency
  - Conflict-safe restoration

### 3. UI Layer

#### TrayIconManager
- **Purpose**: System tray interface for background operation
- **Features**:
  - Context menu with all major functions
  - Status updates and notifications
  - Minimal, non-intrusive design

#### Forms
- **SetupForm**: First-run vault folder selection
- **ConfigurationForm**: Settings management
- **MoveHistoryForm**: Move history with undo capabilities

## File Organization Logic

### Directory Contract
```
Vault/
├── Inbox/              (watched folder)
├── College/            (user-created)
│   └── DSA/           (auto-generated)
│       └── Notes/     (auto-generated)
│           └── 2025/  (auto-generated)
├── Work/              (user-created)
└── Personal/          (user-created)
```

### Classification Algorithm

1. **User Decision Check**
   - Look up filename in stored decisions
   - Return cached result if found

2. **Keyword Analysis**
   - Extract keywords from filename
   - Score matches against category keywords
   - Calculate confidence based on match quality

3. **File Type Fallback**
   - Use extension-to-category mapping
   - Lower confidence, requires combination with keywords

4. **Subfolder Generation**
   - Apply category-specific schema
   - Extract subject, type, project information
   - Add year folder if configured
   - Sanitize all path components

### File Stability Detection

Critical for Windows file operations:

```csharp
private async Task<bool> WaitForFileStability(string filePath)
{
    // Wait for file size to stabilize
    // Ensure file is not locked
    // Verify file can be opened for reading
    // Multiple stability checks required
}
```

## Data Models

### Configuration
- Vault path and basic settings
- Category keyword mappings
- Subfolder schemas per category
- User decision cache
- File type associations

### MoveRecord
- Complete audit trail entry
- Original and final paths
- Classification reason
- Timestamp and undo status

### ClassificationResult
- Determined category
- Confidence score
- Generated subfolder path
- Explanation for user

## Security & Safety

### File Safety
- Never overwrite existing files
- Generate unique names for conflicts
- Atomic move operations
- Complete rollback capability

### Path Safety
- Sanitize all path components
- Validate Windows path limits
- Handle special characters
- Prevent directory traversal

### Permission Model
- User-level permissions only
- No admin rights required
- Operates only within Vault directory
- No network or cloud access

## Error Handling

### Graceful Degradation
- Continue operation if individual files fail
- Log all errors for debugging
- Show user-friendly error messages
- Maintain system stability

### Recovery Mechanisms
- Automatic retry for transient failures
- File lock detection and waiting
- Partial failure handling
- Application restart continuity

## Performance Considerations

### File Processing
- Single-threaded processing to avoid conflicts
- Semaphore-based processing queue
- Configurable stability delays
- Efficient file system operations

### Memory Management
- Dispose pattern for all resources
- Minimal memory footprint
- Efficient string operations
- Database connection pooling

## Logging & Monitoring

### Structured Logging
- Serilog with file rotation
- Configurable log levels
- Performance metrics
- Error tracking

### User Feedback
- Minimal, informative notifications
- Progress indication for batch operations
- Clear error messages
- Explainable decisions

## Extensibility Points

### Classification Extensions
- Pluggable classification strategies
- Custom keyword sets
- Machine learning integration points
- External service integration

### UI Extensions
- Additional configuration options
- Custom notification styles
- Reporting and analytics
- Bulk operation interfaces

## Testing Strategy

### Unit Testing
- Service layer isolation
- Mock file system operations
- Configuration testing
- Classification algorithm validation

### Integration Testing
- End-to-end file processing
- Database operations
- UI workflow testing
- Error scenario validation

### Manual Testing
- Real-world file scenarios
- Performance under load
- User experience validation
- Edge case handling

## Deployment

### Installation
- Single executable deployment
- No external dependencies
- Automatic startup configuration
- Clean uninstall process

### Updates
- In-place update capability
- Configuration preservation
- Data migration support
- Rollback functionality