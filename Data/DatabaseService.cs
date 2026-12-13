using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace Jarvis.Data
{
    public class DatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService(IConfiguration configuration)
        {
            _connectionString = configuration["Database:ConnectionString"] ?? "Data Source=jarvis.db";
        }

        public SqliteConnection CreateConnection()
        {
            var connection = new SqliteConnection(_connectionString);
            connection.Open();
            return connection;
        }

        /// <summary>
        /// Создает таблицы COMMAND и SETTINGS, если их еще нет.
        /// Вызывайте один раз при старте приложения.
        /// </summary>
        public void Initialize()
        {
            using var connection = CreateConnection();
            using var command = connection.CreateCommand();

            command.CommandText = @"
            CREATE TABLE IF NOT EXISTS COMMAND (
                id            INTEGER PRIMARY KEY AUTOINCREMENT,
                timestamp     TEXT    NOT NULL,
                audio_text    TEXT    NOT NULL,
                tool_name     TEXT    NOT NULL,
                tool_args     TEXT,
                result        TEXT,
                status        TEXT    NOT NULL,
                error_message TEXT
            );

            CREATE TABLE IF NOT EXISTS SETTINGS (
                key   TEXT PRIMARY KEY,
                value TEXT NOT NULL
            );

            CREATE INDEX IF NOT EXISTS idx_command_timestamp
                ON COMMAND(timestamp);
        ";

            command.ExecuteNonQuery();
        }
    }
}
