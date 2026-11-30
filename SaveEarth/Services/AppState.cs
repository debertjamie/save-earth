using SaveEarth.Models;

namespace SaveEarth.Services;

/// <summary>
/// Session and state manager for SaveEarth.
/// Holds the current user, seed catalog, and in-memory caches,
/// with persistence via SaveEarthRepository when Database.IsAvailable.
/// </summary>
public class AppState
{
    public static AppState Current { get; } = new();

    private readonly Dictionary<string, User> _usersByEmail = new();
    private readonly Dictionary<string, DailyTracking> _todayTracking = new();
    private readonly List<Challenge> _challenges;
    private readonly SaveEarthRepository _repository = new();
    private readonly RecommendationEngine _recommendationEngine = new();

    private Survey? _activeSurvey;
    private Admin? _admin;

    public User? CurrentUser { get; private set; }
    public bool IsCurrentUserAdmin => CurrentUser?.IsAdmin == true;
    public string? LastRegisterError { get; private set; }

    private AppState()
    {
        _challenges = new List<Challenge>(ChallengeCatalog.BuiltIn);
    }

    public bool RegisterUser(string name, string email, string password)
    {
        LastRegisterError = null;

        if (string.IsNullOrWhiteSpace(email))
        {
            LastRegisterError = "Masukkan email yang valid.";
            return false;
        }

        var key = email.Trim().ToLowerInvariant();
        if (_usersByEmail.ContainsKey(key))
        {
            LastRegisterError = "Email sudah terdaftar.";
            return false;
        }

        if (Database.IsAvailable)
        {
            var existingInDb = _repository.GetUserByEmail(email);
            if (existingInDb != null)
            {
                LastRegisterError = "Email sudah terdaftar.";
                return false;
            }
        }

        try
        {
            var user = new User(Guid.NewGuid().ToString(), name, email, password);

            if (Database.IsAvailable && !_repository.TryAddUser(user))
            {
                LastRegisterError = "Akun gagal disimpan ke database. Periksa koneksi lalu coba lagi.";
                return false;
            }

            _usersByEmail[key] = user;
            return true;
        }
        catch (ArgumentException ex)
        {
            LastRegisterError = ex.Message;
            return false;
        }
    }

    public User? Login(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var key = email.Trim().ToLowerInvariant();

        // 1. Check in-memory first
        if (_usersByEmail.TryGetValue(key, out var user))
        {
            if (user.Login(email, password))
            {
                CurrentUser = user;
                LoadUserData(user);
                return user;
            }
            return null;
        }

        // 2. Try loading from database
        if (Database.IsAvailable)
        {
            var dbUser = _repository.GetUserByEmail(email);
            if (dbUser != null && PasswordHasher.Verify(password, dbUser.PasswordHash))
            {
                _usersByEmail[key] = dbUser;
                CurrentUser = dbUser;
                LoadUserData(dbUser);
                return dbUser;
            }
        }

        return null;
    }

    private void LoadUserData(User user)
    {
        _admin = user.IsAdmin ? new Admin(user.UserId) : null;

        if (!Database.IsAvailable) return;

        // Load the challenge catalog and active survey once, so pages never query them
        var catalog = _repository.GetAllChallenges();
        if (catalog.Count > 0)
        {
            _challenges.Clear();
            _challenges.AddRange(catalog);
        }

        var dbSurvey = _repository.GetActiveSurvey();
        if (dbSurvey is not null && dbSurvey.Questions.Count > 0)
        {
            _activeSurvey = dbSurvey;
        }

        // Load persisted challenges; keep the ones in memory if the query fails
        var dbChallenges = _repository.GetUserChallenges(user.UserId);
        if (dbChallenges is not null)
        {
            user.Challenges.Clear();
            user.Challenges.AddRange(dbChallenges);
        }

        // Load today's tracking, or start an empty one
        var dt = _repository.GetDailyTracking(user.UserId, DateTime.Today);
        _todayTracking[user.UserId] = dt ?? new DailyTracking(user.UserId, DateTime.Today, 0f);

        // Load saved survey response if available
        var activeSurvey = GetActiveSurvey();
        var resp = _repository.GetSurveyResponse(activeSurvey.SurveyId, user.UserId);
        if (resp != null)
        {
            user.SurveyResponses.RemoveAll(r => r.SurveyId == resp.SurveyId);
            user.SurveyResponses.Add(resp);
        }
    }

    public void Logout()
    {
        CurrentUser = null;
        _admin = null;
    }

    public IReadOnlyList<Challenge> GetChallenges()
    {
        return _challenges;
    }

    public Challenge? AddChallenge(string title, string description, int rewardPoints, int targetDays)
    {
        if (_admin is null) return null;

        var challenge = _admin.CreateChallenge(title, description, DateTime.Today, DateTime.Today.AddDays(targetDays));
        challenge.UpdateRewardPoints(rewardPoints);

        if (Database.IsAvailable && !_repository.UpsertChallenge(challenge))
        {
            _admin.Challenges.Remove(challenge);
            return null;
        }

        _challenges.Add(challenge);
        return challenge;
    }

    public bool DeleteChallenge(string challengeId)
    {
        if (Database.IsAvailable && !_repository.DeleteChallenge(challengeId))
        {
            return false;
        }

        _challenges.RemoveAll(c => c.ChallengeId == challengeId);
        return true;
    }

    public Survey GetActiveSurvey()
    {
        return _activeSurvey ?? DemoData.Survey;
    }

    /// <summary>Returns true only when the response was written to the database.</summary>
    public bool SaveSurveyResponse(SurveyResponse response)
    {
        if (CurrentUser is null) return false;
        CurrentUser.FillSurvey(response);
        return Database.IsAvailable && _repository.UpsertSurveyResponse(response);
    }

    public AdminStats GetAdminStats()
    {
        if (Database.IsAvailable)
        {
            var stats = _repository.GetAdminStats();
            if (stats is not null)
                return stats;
        }
        var thisMonth = DemoData.EmissionPerMonth[^1].Kg;
        return new AdminStats(DemoData.UserCount, thisMonth, 0, DemoData.EmissionPerMonth.ToList(), IsSample: true);
    }

    public bool JoinChallenge(string challengeId)
    {
        if (CurrentUser is null) return false;

        var challenge = _challenges.FirstOrDefault(c => c.ChallengeId == challengeId);
        if (challenge is null) return false;

        var joined = CurrentUser.JoinChallenge(challengeId, challenge.TargetDays);
        if (joined)
        {
            var uc = CurrentUser.Challenges.FirstOrDefault(c => c.ChallengeId == challengeId && !c.IsCompleted);
            if (uc != null)
            {
                _repository.UpsertUserChallenge(uc);
            }
        }
        return joined;
    }

    public bool UpdateChallengeProgress(string challengeId, float progress)
    {
        if (CurrentUser is null) return false;
        var uc = CurrentUser.Challenges.FirstOrDefault(c => c.ChallengeId == challengeId);
        if (uc is null) return false;

        uc.UpdateProgress(progress);
        _repository.UpsertUserChallenge(uc);

        if (uc.IsCompleted)
        {
            var catalog = _challenges.FirstOrDefault(c => c.ChallengeId == challengeId);
            if (catalog != null)
            {
                UpdateUserPoints(CurrentUser.TotalPoints + catalog.RewardPoints);
            }
        }
        return true;
    }

    public void UpdateUserPoints(int points)
    {
        if (CurrentUser is null) return;
        CurrentUser.SetTotalPoints(points);
        _repository.UpdateUserPoints(CurrentUser.UserId, points);
    }

    public void SaveDailyTracking(DailyTracking tracking)
    {
        if (CurrentUser is null) return;
        _todayTracking[CurrentUser.UserId] = tracking;
        _repository.UpsertDailyTracking(tracking);
    }

    public DailyTracking GetOrCreateTodayTracking()
    {
        if (CurrentUser is null)
        {
            throw new InvalidOperationException("No user is logged in.");
        }

        var userId = CurrentUser.UserId;
        // A log cached before midnight belongs to yesterday, so start today's log fresh
        if (!_todayTracking.TryGetValue(userId, out var tracking) || tracking.Date.Date != DateTime.Today)
        {
            tracking = null;

            if (Database.IsAvailable)
            {
                tracking = _repository.GetDailyTracking(userId, DateTime.Today);
            }

            if (tracking is null)
            {
                tracking = new DailyTracking(userId, DateTime.Today, 0f);
            }

            _todayTracking[userId] = tracking;
        }

        return tracking;
    }

    public float GetTodayEmission()
    {
        if (CurrentUser is not null)
        {
            var tracking = GetOrCreateTodayTracking();
            return tracking.DailyEmission;
        }

        return 0f;
    }

    public int GetCurrentPoints()
    {
        return CurrentUser?.TotalPoints ?? 0;
    }

    public string[] GetTodaySuggestions(int? usAqi = null)
    {
        float todayEmission = GetTodayEmission();

        return usAqi.HasValue
            ? _recommendationEngine.GetSuggestions(todayEmission, usAqi.Value)
            : _recommendationEngine.GetSuggestions(todayEmission);
    }

    public string GetCategoryTip(string category) => _recommendationEngine.GetCategoryTip(category);
}
