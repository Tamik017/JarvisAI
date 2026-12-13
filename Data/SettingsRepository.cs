using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace Jarvis.Data
{
    public class SettingsRepository
    {
        private readonly DatabaseService _db;

        public SettingsRepository(DatabaseService db)
        {
            _db = db;
        }

        public string? Get(string key)
        {
            using var connection = _db.CreateConnection();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT value FROM SETTINGS WHERE key = $key;";
            cmd.Parameters.AddWithValue("$key", key);

            var result = cmd.ExecuteScalar();
            return result as string;
        }

        public void Set(string key, string value)
        {
            using var connection = _db.CreateConnection();
            using var cmd = connection.CreateCommand();
            // UPSERT: вставить, либо обновить, если ключ уже есть
            cmd.CommandText = @"
            INSERT INTO SETTINGS (key, value)
            VALUES ($key, $value)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value;
        ";
            cmd.Parameters.AddWithValue("$key", key);
            cmd.Parameters.AddWithValue("$value", value);
            cmd.ExecuteNonQuery();
        }

        public Dictionary<string, string> GetAll()
        {
            var dict = new Dictionary<string, string>();

            using var connection = _db.CreateConnection();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT key, value FROM SETTINGS;";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                dict[reader.GetString(0)] = reader.GetString(1);
            }

            return dict;
        }
    }
}
