using StudyHub.Services;

namespace StudyHub.Models;

public abstract class User
{
    private int _userId;
    private string _fullName;
    private string _email;
    private string _passwordHash;

    protected User(int userId, string fullName, string email, string passwordHash)
    {
        _userId = userId;
        _fullName = fullName;
        _email = email;
        _passwordHash = passwordHash;
    }

    public int GetUserId() => _userId;
    public string GetFullName() => _fullName;
    public string GetEmail() => _email;

    protected void SetFullName(string fullName)
    {
        if (!string.IsNullOrWhiteSpace(fullName))
            _fullName = fullName.Trim();
    }

    protected void SetPasswordHash(string passwordHash)
    {
        if (!string.IsNullOrWhiteSpace(passwordHash))
            _passwordHash = passwordHash;
    }

    public void UpdateUsername(string newUsername)
    {
        if (!string.IsNullOrWhiteSpace(newUsername))
            SetFullName(newUsername.Trim());
    }

    public void UpdatePasswordHash(string newPasswordHash)
    {
        SetPasswordHash(newPasswordHash);
    }

    public bool VerifyPassword(string inputPassword) =>
        SecurityHelper.VerifyPassword(inputPassword, _passwordHash, out _);

    public abstract List<string> GetDashboardOptions();
    public abstract bool CanModerateContent();
}