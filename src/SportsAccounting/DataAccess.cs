using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.IO;

namespace SportsAccounting
{
    /// <summary>Обёртка ADO.NET-провайдера System.Data.SQLite с параметризованными запросами.</summary>
    public class Db : IDisposable
    {
        private readonly SQLiteConnection _connection;

        public string DatabasePath { get; private set; }

        public Db(string path)
        {
            DatabasePath = path;
            if (!File.Exists(path))
                throw new DbException("Не найден файл базы данных: " + path);

            SQLiteConnectionStringBuilder builder = new SQLiteConnectionStringBuilder();
            builder.DataSource = path;
            builder.ForeignKeys = true;
            builder.FailIfMissing = true;
            builder.SyncMode = SynchronizationModes.Normal;
            _connection = new SQLiteConnection(builder.ConnectionString);
            try
            {
                _connection.Open();
                Execute("PRAGMA foreign_keys = ON");
                Execute("PRAGMA busy_timeout = 5000");
            }
            catch (SQLiteException ex)
            {
                throw new DbException(ex.Message);
            }
        }

        public SQLiteConnection Connection
        {
            get { return _connection; }
        }

        private SQLiteCommand CreateCommand(string sql, object[] args)
        {
            SQLiteCommand command = _connection.CreateCommand();
            command.CommandText = sql;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    object value = args[i];
                    command.Parameters.AddWithValue("@p" + i, value == null ? DBNull.Value : value);
                }
            }
            return command;
        }

        public DataTable Query(string sql, params object[] args)
        {
            try
            {
                using (SQLiteCommand command = CreateCommand(sql, args))
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    DataTable table = new DataTable();
                    for (int i = 0; i < reader.FieldCount; i++)
                        table.Columns.Add(reader.GetName(i), typeof(object));
                    while (reader.Read())
                    {
                        object[] values = new object[reader.FieldCount];
                        reader.GetValues(values);
                        table.Rows.Add(values);
                    }
                    return table;
                }
            }
            catch (SQLiteException ex)
            {
                throw new DbException(ex.Message);
            }
        }

        public object Scalar(string sql, params object[] args)
        {
            try
            {
                using (SQLiteCommand command = CreateCommand(sql, args))
                {
                    object value = command.ExecuteScalar();
                    return value == DBNull.Value ? null : value;
                }
            }
            catch (SQLiteException ex)
            {
                throw new DbException(ex.Message);
            }
        }

        public int Execute(string sql, params object[] args)
        {
            try
            {
                using (SQLiteCommand command = CreateCommand(sql, args))
                    return command.ExecuteNonQuery();
            }
            catch (SQLiteException ex)
            {
                throw new DbException(ex.Message);
            }
        }

        public long Insert(string sql, params object[] args)
        {
            Execute(sql, args);
            object value = Scalar("SELECT last_insert_rowid()");
            return Convert.ToInt64(value);
        }

        public string IntegrityCheck()
        {
            object value = Scalar("PRAGMA integrity_check");
            return value == null ? String.Empty : Convert.ToString(value);
        }

        public int ForeignKeyErrorCount()
        {
            return Query("PRAGMA foreign_key_check").Rows.Count;
        }

        public void Backup(string path)
        {
            if (File.Exists(path)) File.Delete(path);
            string escaped = path.Replace("'", "''");
            Execute("VACUUM INTO '" + escaped + "'");
        }

        public void Dispose()
        {
            if (_connection != null) _connection.Dispose();
        }
    }

    public class DbException : Exception
    {
        public DbException(string message) : base(message) { }
    }
}
