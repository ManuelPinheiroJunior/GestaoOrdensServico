using System;
using Npgsql;
using NpgsqlTypes;

namespace GestaoOrdensServico.Infra
{
    /// <summary>
    /// Helpers para parâmetros tipados e leitura segura de reader.
    /// </summary>
    public static class SqlExtensions
    {
        public static void AddParameter(this NpgsqlCommand cmd, string name, object value, NpgsqlDbType type)
        {
            var p = new NpgsqlParameter(name, type) { Value = value ?? DBNull.Value };
            cmd.Parameters.Add(p);
        }

        public static string GetStringSafe(NpgsqlDataReader reader, string column)
        {
            var ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
        }

        public static int GetInt32Safe(NpgsqlDataReader reader, string column)
        {
            var ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? 0 : reader.GetInt32(ordinal);
        }

        public static long GetInt64Safe(NpgsqlDataReader reader, string column)
        {
            var ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? 0L : reader.GetInt64(ordinal);
        }

        public static decimal GetDecimalSafe(NpgsqlDataReader reader, string column)
        {
            var ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? 0m : reader.GetDecimal(ordinal);
        }

        public static DateTime? GetDateTimeNullable(NpgsqlDataReader reader, string column)
        {
            var ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? (DateTime?)null : reader.GetDateTime(ordinal);
        }

        public static bool GetBooleanSafe(NpgsqlDataReader reader, string column)
        {
            var ordinal = reader.GetOrdinal(column);
            return !reader.IsDBNull(ordinal) && reader.GetBoolean(ordinal);
        }
    }
}
