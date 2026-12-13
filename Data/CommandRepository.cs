using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Jarvis.Models;

namespace Jarvis.Data
{
    public class CommandRepository
    {
        private const int MaxHistoryCount = 100;
        private readonly DatabaseService _db;

        public CommandRepository(DatabaseService db)
        {
            _db = db;
        }

        /// <summary>
        /// Добавляет новую команду в историю и удаляет самую старую,
        /// если общее количество превысило 100.
        /// Возвращает ID вставленной записи.
        /// </summary>
        public long Insert(CommandRecord record)
        {
            using var connection = _db.CreateConnection();
            using var transaction = connection.BeginTransaction();

            // 1. Вставляем новую запись
            using var insertCmd = connection.CreateCommand();
            insertCmd.Transaction = transaction;
            insertCmd.CommandText = @"
            INSERT INTO COMMAND
                (timestamp, audio_text, tool_name, tool_args, result, status, error_message)
            VALUES
                ($timestamp, $audio_text, $tool_name, $tool_args, $result, $status, $error_message);
            SELECT last_insert_rowid();
        ";
            insertCmd.Parameters.AddWithValue("$timestamp", record.Timestamp.ToString("O"));
            insertCmd.Parameters.AddWithValue("$audio_text", record.AudioText);
            insertCmd.Parameters.AddWithValue("$tool_name", record.ToolName);
            insertCmd.Parameters.AddWithValue("$tool_args", (object?)record.ToolArgs ?? DBNull.Value);
            insertCmd.Parameters.AddWithValue("$result", (object?)record.Result ?? DBNull.Value);
            insertCmd.Parameters.AddWithValue("$status", record.Status);
            insertCmd.Parameters.AddWithValue("$error_message", (object?)record.ErrorMessage ?? DBNull.Value);

            long newId = (long)insertCmd.ExecuteScalar()!;

            // 2. Удаляем всё, что выходит за пределы последних 100 записей
            using var cleanupCmd = connection.CreateCommand();
            cleanupCmd.Transaction = transaction;
            cleanupCmd.CommandText = @"
            DELETE FROM COMMAND
            WHERE id NOT IN (
                SELECT id FROM COMMAND
                ORDER BY id DESC
                LIMIT $maxCount
            );
        ";
            cleanupCmd.Parameters.AddWithValue("$maxCount", MaxHistoryCount);
            cleanupCmd.ExecuteNonQuery();

            transaction.Commit();
            return newId;
        }

        /// <summary>
        /// Возвращает последние N команд (по умолчанию 100), свежие сверху.
        /// </summary>
        public List<CommandRecord> GetHistory(int limit = MaxHistoryCount)
        {
            var result = new List<CommandRecord>();

            using var connection = _db.CreateConnection();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
            SELECT id, timestamp, audio_text, tool_name, tool_args,
                   result, status, error_message
            FROM COMMAND
            ORDER BY id DESC
            LIMIT $limit;
        ";
            cmd.Parameters.AddWithValue("$limit", limit);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new CommandRecord
                {
                    Id = reader.GetInt64(0),
                    Timestamp = DateTime.Parse(reader.GetString(1)),
                    AudioText = reader.GetString(2),
                    ToolName = reader.GetString(3),
                    ToolArgs = reader.IsDBNull(4) ? null : reader.GetString(4),
                    Result = reader.IsDBNull(5) ? null : reader.GetString(5),
                    Status = reader.GetString(6),
                    ErrorMessage = reader.IsDBNull(7) ? null : reader.GetString(7)
                });
            }

            return result;
        }

        /// <summary>
        /// Полностью очищает историю (например, из настроек).
        /// </summary>
        public void Clear()
        {
            using var connection = _db.CreateConnection();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM COMMAND;";
            cmd.ExecuteNonQuery();
        }
    }
}
