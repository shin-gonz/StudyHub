using System;
using System.IO;
using MySql.Data.MySqlClient;

namespace StudyHub.Database;

public static class DbConnectionFactory
{
    private const string DefaultConnectionString =
        "Server=localhost;Port=3306;Database=studyhub_db;Uid=root;Pwd=root123;SslMode=Preferred;";

    private static string ResolveConnectionString()
    {
        string? envConn = Environment.GetEnvironmentVariable("STUDYHUB_DB_CONN");
        if (!string.IsNullOrWhiteSpace(envConn))
            return envConn.Trim();

        string localConfig = Path.Combine(AppContext.BaseDirectory, "dbconfig.txt");
        if (File.Exists(localConfig))
        {
            string fileConn = File.ReadAllText(localConfig).Trim();
            if (!string.IsNullOrWhiteSpace(fileConn))
                return fileConn;
        }

        return DefaultConnectionString;
    }

    public static MySqlConnection GetConnection()
    {
        var conn = new MySqlConnection(ResolveConnectionString());
        conn.Open();
        return conn;
    }
}