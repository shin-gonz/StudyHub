using MySql.Data.MySqlClient;
using StudyHub.Database;
using StudyHub.Models;

namespace StudyHub.Services;

public class AuthenticationService
{
    public Student? RegisterStudent(string fullName, string email, string password, string course, string yearLevel)
    {
        using var conn = DbConnectionFactory.GetConnection();

        using var checkCmd = new MySqlCommand("SELECT COUNT(*) FROM users WHERE email = @email", conn);
        checkCmd.Parameters.AddWithValue("@email", email.Trim().ToLowerInvariant());
        if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0)
            return null;

        string hashedPassword = SecurityHelper.HashPassword(password);

        string insertSql = @"INSERT INTO users (full_name, email, password, role, course, year_level)
                             VALUES (@name, @email, @pass, 'Student', @course, @year);
                             SELECT LAST_INSERT_ID();";
        using var cmd = new MySqlCommand(insertSql, conn);
        cmd.Parameters.AddWithValue("@name", fullName.Trim());
        cmd.Parameters.AddWithValue("@email", email.Trim().ToLowerInvariant());
        cmd.Parameters.AddWithValue("@pass", hashedPassword);
        cmd.Parameters.AddWithValue("@course", course.Trim());
        cmd.Parameters.AddWithValue("@year", yearLevel.Trim());

        int newId = Convert.ToInt32(cmd.ExecuteScalar());
        return new Student(newId, fullName.Trim(), email.Trim().ToLowerInvariant(), hashedPassword, course.Trim(), yearLevel.Trim());
    }

    public User? ValidateLogin(string email, string password)
    {
        using var conn = DbConnectionFactory.GetConnection();
        string sql = "SELECT * FROM users WHERE email = @email LIMIT 1";
        using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@email", email.Trim().ToLowerInvariant());

        int id;
        string name;
        string storedHash;
        string role;
        string course = "";
        string year = "";

        using (var reader = cmd.ExecuteReader())
        {
            if (!reader.Read()) return null;

            id = reader.GetInt32("user_id");
            name = reader.GetString("full_name");
            storedHash = reader.GetString("password");
            role = reader.GetString("role");
            course = reader.IsDBNull(reader.GetOrdinal("course")) ? "" : reader.GetString("course");
            year = reader.IsDBNull(reader.GetOrdinal("year_level")) ? "" : reader.GetString("year_level");
        }

        if (!SecurityHelper.VerifyPassword(password, storedHash, out bool needsRehash))
            return null;

        if (needsRehash)
        {
            string upgradedHash = SecurityHelper.HashPassword(password);
            using var upCmd = new MySqlCommand("UPDATE users SET password = @p WHERE user_id = @id", conn);
            upCmd.Parameters.AddWithValue("@p", upgradedHash);
            upCmd.Parameters.AddWithValue("@id", id);
            upCmd.ExecuteNonQuery();
            storedHash = upgradedHash;
        }

        if (role == "Administrator")
            return new Administrator(id, name, email.Trim(), storedHash);

        return new Student(id, name, email.Trim(), storedHash, course, year);
    }

    public void UpdateStudentProfile(Student student)
    {
        using var conn = DbConnectionFactory.GetConnection();
        string sql = @"UPDATE users 
                       SET full_name = @name, course = @course, year_level = @year 
                       WHERE user_id = @id";
        using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@name", student.GetFullName());
        cmd.Parameters.AddWithValue("@course", student.Course);
        cmd.Parameters.AddWithValue("@year", student.YearLevel);
        cmd.Parameters.AddWithValue("@id", student.GetUserId());
        cmd.ExecuteNonQuery();
    }
}