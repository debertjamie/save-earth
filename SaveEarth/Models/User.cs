using SaveEarth.Services;

namespace SaveEarth.Models;

public class User
{
    // public: dapat diakses dari mana saja (di luar class maupun assembly)
    public string UserId { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;

    // internal: hanya dapat diakses di dalam assembly (proyek) yang sama
    internal string PasswordHash { get; private set; } = string.Empty;
    public List<UserChallenge> Challenges { get; } = new();
    public List<SurveyResponse> SurveyResponses { get; } = new();
    public List<string> DailyActivities { get; } = new();
    public string Role { get; private set; } = "User";
    public bool IsAdmin => string.Equals(Role, "Admin", StringComparison.OrdinalIgnoreCase);
    public int TotalPoints { get; private set; }

    private User()
    {
    }

    public User(string userId, string name, string email, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ValidateEmail(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        UserId = userId;
        Name = name;
        Email = email;
        PasswordHash = PasswordHasher.Hash(password);
    }

    private bool Authenticate(string email, string password)
    {
        return string.Equals(Email, email, StringComparison.OrdinalIgnoreCase)
            && PasswordHasher.Verify(password, PasswordHash);
    }

    public bool Login(string email, string password)
    {
        return Authenticate(email, password);
    }

    public bool Register(string name, string email, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ValidateEmail(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        Name = name;
        Email = email;
        PasswordHash = PasswordHasher.Hash(password);
        return true;
    }

    public bool UpdateProfile(string name, string email, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ValidateEmail(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        Name = name;
        Email = email;
        PasswordHash = PasswordHasher.Hash(password);
        return true;
    }

    public bool FillSurvey(SurveyResponse surveyResponse)
    {
        if (surveyResponse is null || surveyResponse.UserId != UserId || SurveyResponses.Contains(surveyResponse))
        {
            return false;
        }

        SurveyResponses.Add(surveyResponse);
        return true;
    }

    public bool LogDailyActivity(string activity)
    {
        if (string.IsNullOrWhiteSpace(activity))
        {
            return false;
        }

        DailyActivities.Add(activity);
        return true;
    }

    public bool JoinChallenge(string challengeId, int durationDays = 30)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(challengeId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(durationDays);
        if (Challenges.Any(challenge => challenge.ChallengeId == challengeId && !challenge.IsCompleted))
        {
            return false;
        }

        var startDate = DateTime.UtcNow;
        var userChallenge = new UserChallenge(UserId, challengeId, startDate, startDate.AddDays(durationDays));
        userChallenge.StartChallenge();
        Challenges.Add(userChallenge);
        return true;
    }

    public string ViewResults(Survey survey)
    {
        ArgumentNullException.ThrowIfNull(survey);
        return string.Empty;
    }

    /// <summary>
    /// Rekonstruksi User dari database tanpa meng-hash ulang password.
    /// Hanya boleh dipanggil oleh SaveEarthRepository.
    /// </summary>
    internal static User FromStorage(string userId, string name, string email, string passwordHash, int totalPoints, string role = "User")
    {
        var user = new User
        {
            UserId = userId,
            Name = name,
            Email = email,
            PasswordHash = passwordHash,
            TotalPoints = totalPoints,
            Role = string.IsNullOrWhiteSpace(role) ? "User" : role,
        };
        return user;
    }

    internal void SetTotalPoints(int points)
    {
        TotalPoints = points;
    }

    // public: aturan format email yang sama dipakai halaman Login dan validasi model
    public static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;

        var at = email.IndexOf('@');
        return at > 0 && email.IndexOf('.', at) > at + 1 && !email.EndsWith('.');
    }

    private static void ValidateEmail(string email)
    {
        if (!IsValidEmail(email))
        {
            throw new ArgumentException("Format email belum valid.", nameof(email));
        }
    }
}