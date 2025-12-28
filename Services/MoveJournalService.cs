using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Serilog;
using VaultKeeper.Models;

namespace VaultKeeper.Services
{
    public class MoveJournalService
    {
        private readonly string _dbPath;
        private readonly string _connectionString;

        public MoveJournalService()
        {
            var appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VaultKeeper");
            Directory.CreateDirectory(appDataPath);
            _dbPath = Path.Combine(appDataPath, "journal.db");
            _connectionString = $"Data Source={_dbPath}";
            
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();

                var createTableCommand = connection.CreateCommand();
                createTableCommand.CommandText = @"
                    CREATE TABLE IF NOT EXISTS MoveRecords (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        OriginalPath TEXT NOT NULL,
                        FinalPath TEXT NOT NULL,
                        Category TEXT NOT NULL,
                        Reason TEXT NOT NULL,
                        Timestamp TEXT NOT NULL,
                        IsUndone INTEGER NOT NULL DEFAULT 0
                    )";
                createTableCommand.ExecuteNonQuery();

                Log.Information("Move journal database initialized");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to initialize move journal database");
                throw;
            }
        }

        public async Task RecordMoveAsync(string originalPath, string finalPath, string category, string reason)
        {
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                await connection.OpenAsync();

                var command = connection.CreateCommand();
                command.CommandText = @"
                    INSERT INTO MoveRecords (OriginalPath, FinalPath, Category, Reason, Timestamp, IsUndone)
                    VALUES (@originalPath, @finalPath, @category, @reason, @timestamp, 0)";

                command.Parameters.AddWithValue("@originalPath", originalPath);
                command.Parameters.AddWithValue("@finalPath", finalPath);
                command.Parameters.AddWithValue("@category", category);
                command.Parameters.AddWithValue("@reason", reason);
                command.Parameters.AddWithValue("@timestamp", DateTime.Now.ToString("O"));

                await command.ExecuteNonQueryAsync();
                Log.Information("Move recorded: {OriginalPath} -> {FinalPath}", originalPath, finalPath);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to record move: {OriginalPath} -> {FinalPath}", originalPath, finalPath);
                throw;
            }
        }

        public async Task<List<MoveRecord>> GetRecentMovesAsync(int count = 50)
        {
            var records = new List<MoveRecord>();

            try
            {
                using var connection = new SqliteConnection(_connectionString);
                await connection.OpenAsync();

                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT Id, OriginalPath, FinalPath, Category, Reason, Timestamp, IsUndone
                    FROM MoveRecords
                    ORDER BY Id DESC
                    LIMIT @count";
                command.Parameters.AddWithValue("@count", count);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    records.Add(new MoveRecord
                    {
                        Id = reader.GetInt32(0),
                        OriginalPath = reader.GetString(1),
                        FinalPath = reader.GetString(2),
                        Category = reader.GetString(3),
                        Reason = reader.GetString(4),
                        Timestamp = DateTime.Parse(reader.GetString(5)),
                        IsUndone = reader.GetInt32(6) == 1
                    });
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to retrieve recent moves");
                throw;
            }

            return records;
        }

        public async Task<bool> UndoMoveAsync(int recordId)
        {
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                await connection.OpenAsync();

                // Get the record
                var selectCommand = connection.CreateCommand();
                selectCommand.CommandText = "SELECT Id, OriginalPath, FinalPath, Category, Reason, Timestamp, IsUndone FROM MoveRecords WHERE Id = @id AND IsUndone = 0";
                selectCommand.Parameters.AddWithValue("@id", recordId);

                MoveRecord? record = null;
                using (var reader = await selectCommand.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        record = new MoveRecord
                        {
                            Id = reader.GetInt32(0),
                            OriginalPath = reader.GetString(1),
                            FinalPath = reader.GetString(2),
                            Category = reader.GetString(3),
                            Reason = reader.GetString(4),
                            Timestamp = DateTime.Parse(reader.GetString(5)),
                            IsUndone = reader.GetInt32(6) == 1
                        };
                    }
                }

                if (record == null)
                {
                    Log.Warning("Move record not found or already undone: {RecordId}", recordId);
                    return false;
                }

                // Check if the file still exists at the final path
                if (!File.Exists(record.FinalPath))
                {
                    Log.Warning("File no longer exists at final path: {FinalPath}", record.FinalPath);
                    return false;
                }

                // Ensure the original directory exists
                var originalDir = Path.GetDirectoryName(record.OriginalPath);
                if (!string.IsNullOrEmpty(originalDir) && !Directory.Exists(originalDir))
                {
                    Directory.CreateDirectory(originalDir);
                }

                // Handle filename conflicts
                var undoPath = GetUniqueFilePath(record.OriginalPath);

                // Move the file back
                File.Move(record.FinalPath, undoPath);

                // Mark as undone
                var updateCommand = connection.CreateCommand();
                updateCommand.CommandText = "UPDATE MoveRecords SET IsUndone = 1 WHERE Id = @id";
                updateCommand.Parameters.AddWithValue("@id", recordId);
                await updateCommand.ExecuteNonQueryAsync();

                Log.Information("Move undone: {FinalPath} -> {UndoPath}", record.FinalPath, undoPath);
                return true;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to undo move: {RecordId}", recordId);
                return false;
            }
        }

        public async Task<bool> UndoLastMoveAsync()
        {
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                await connection.OpenAsync();

                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT Id FROM MoveRecords 
                    WHERE IsUndone = 0 
                    ORDER BY Id DESC 
                    LIMIT 1";

                var result = await command.ExecuteScalarAsync();
                if (result != null && int.TryParse(result.ToString(), out var recordId))
                {
                    return await UndoMoveAsync(recordId);
                }

                return false;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to undo last move");
                return false;
            }
        }

        public async Task<List<MoveRecord>> GetMovesByTimeRangeAsync(DateTime startTime, DateTime endTime)
        {
            var records = new List<MoveRecord>();

            try
            {
                using var connection = new SqliteConnection(_connectionString);
                await connection.OpenAsync();

                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT Id, OriginalPath, FinalPath, Category, Reason, Timestamp, IsUndone
                    FROM MoveRecords
                    WHERE Timestamp >= @startTime AND Timestamp <= @endTime
                    ORDER BY Id DESC";
                
                command.Parameters.AddWithValue("@startTime", startTime.ToString("O"));
                command.Parameters.AddWithValue("@endTime", endTime.ToString("O"));

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    records.Add(new MoveRecord
                    {
                        Id = reader.GetInt32(0),
                        OriginalPath = reader.GetString(1),
                        FinalPath = reader.GetString(2),
                        Category = reader.GetString(3),
                        Reason = reader.GetString(4),
                        Timestamp = DateTime.Parse(reader.GetString(5)),
                        IsUndone = reader.GetInt32(6) == 1
                    });
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to retrieve moves by time range");
                throw;
            }

            return records;
        }

        public async Task<string> GetMoveExplanationAsync(string filePath)
        {
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                await connection.OpenAsync();

                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT Category, Reason, Timestamp
                    FROM MoveRecords
                    WHERE FinalPath = @filePath AND IsUndone = 0
                    ORDER BY Id DESC
                    LIMIT 1";
                command.Parameters.AddWithValue("@filePath", filePath);

                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    var category = reader.GetString(0);
                    var reason = reader.GetString(1);
                    var timestamp = DateTime.Parse(reader.GetString(2));

                    return $"File: {Path.GetFileName(filePath)}\n" +
                           $"Category: {category}\n" +
                           $"Reason: {reason}\n" +
                           $"Moved: {timestamp:yyyy-MM-dd HH:mm:ss}\n" +
                           $"Path: {filePath}";
                }

                return "No move record found for this file.";
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to get move explanation for: {FilePath}", filePath);
                return "Error retrieving move explanation.";
            }
        }

        private string GetUniqueFilePath(string basePath)
        {
            if (!File.Exists(basePath))
                return basePath;

            var directory = Path.GetDirectoryName(basePath) ?? "";
            var fileNameWithoutExt = Path.GetFileNameWithoutExtension(basePath);
            var extension = Path.GetExtension(basePath);

            int counter = 1;
            string newPath;
            do
            {
                newPath = Path.Combine(directory, $"{fileNameWithoutExt}_restored_{counter}{extension}");
                counter++;
            } while (File.Exists(newPath));

            return newPath;
        }
    }
}