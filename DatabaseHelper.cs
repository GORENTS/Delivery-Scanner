using System;
using System.Data.SQLite;
using System.IO;

namespace PickTrackingApp
{
    public class DatabaseHelper
    {
        private string connectionString;

        public DatabaseHelper()
        {
            string dbFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "picking.db");
            connectionString = "Data Source=" + dbFile + ";Version=3;";
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using (SQLiteConnection conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string createSessions = @"
                    CREATE TABLE IF NOT EXISTS Sessions (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        LocationCode TEXT NOT NULL,
                        StartTime TEXT NOT NULL,
                        EndTime TEXT
                    )";
                using (SQLiteCommand cmd = new SQLiteCommand(createSessions, conn))
                    cmd.ExecuteNonQuery();

                string createScans = @"
                    CREATE TABLE IF NOT EXISTS Scans (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        LocationCode TEXT NOT NULL,
                        Sku TEXT NOT NULL,
                        ScanTime TEXT NOT NULL
                    )";
                using (SQLiteCommand cmd = new SQLiteCommand(createScans, conn))
                    cmd.ExecuteNonQuery();
            }
        }

        public void StartSession(string locationCode, DateTime startTime)
        {
            using (SQLiteConnection conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = "INSERT INTO Sessions (LocationCode, StartTime) VALUES (@loc, @start)";
                using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@loc", locationCode);
                    cmd.Parameters.AddWithValue("@start", startTime.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void EndSession(string locationCode, DateTime endTime)
        {
            using (SQLiteConnection conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = "UPDATE Sessions SET EndTime = @end WHERE LocationCode = @loc AND EndTime IS NULL ORDER BY StartTime DESC LIMIT 1";
                using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@end", endTime.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                    cmd.Parameters.AddWithValue("@loc", locationCode);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void AddScan(string locationCode, string sku, DateTime scanTime)
        {
            using (SQLiteConnection conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = "INSERT INTO Scans (LocationCode, Sku, ScanTime) VALUES (@loc, @sku, @time)";
                using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@loc", locationCode);
                    cmd.Parameters.AddWithValue("@sku", sku);
                    cmd.Parameters.AddWithValue("@time", scanTime.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public DateTime? FindScanTime(string locationCode, string sku)
        {
            using (SQLiteConnection conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = "SELECT ScanTime FROM Scans WHERE LocationCode = @loc AND Sku = @sku ORDER BY ScanTime DESC LIMIT 1";
                using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@loc", locationCode);
                    cmd.Parameters.AddWithValue("@sku", sku);
                    object result = cmd.ExecuteScalar();
                    if (result != null)
                    {
                        DateTime dt;
                        if (DateTime.TryParse(result.ToString(), out dt))
                            return dt;
                    }
                    return null;
                }
            }
        }
    }
}