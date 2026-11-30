using System.Globalization;
using Npgsql;
using SaveEarth.Models;

namespace SaveEarth.Services;

public record AdminStats(int UserCount, float EmissionThisMonth, int SurveyResponseCount, List<MonthlyEmission> MonthlyEmissions,
    bool IsSample = false);

/// <summary>
/// All DB queries for SaveEarth. Every method is safe: returns a neutral
/// value when the DB is unavailable or an NpgsqlException occurs.
/// All queries use parameterized commands.
/// </summary>
public class SaveEarthRepository
{
    private static readonly CultureInfo Indonesian = new("id-ID");

    // ── Users ─────────────────────────────────────────────────────────────────

    public bool TryAddUser(User user)
    {
        if (!Database.IsAvailable) return false;
        try
        {
            using var conn = Database.Open();
            const string sql = """
                INSERT INTO users (user_id, name, email, password_hash, role, total_points)
                VALUES (@id, @name, @email, @hash, @role, @pts)
                ON CONFLICT DO NOTHING;
                """;
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id",    user.UserId);
            cmd.Parameters.AddWithValue("name",  user.Name);
            cmd.Parameters.AddWithValue("email", user.Email.ToLowerInvariant());
            cmd.Parameters.AddWithValue("hash",  user.PasswordHash);
            cmd.Parameters.AddWithValue("role",  user.Role);
            cmd.Parameters.AddWithValue("pts",   user.TotalPoints);
            return cmd.ExecuteNonQuery() == 1;
        }
        catch (NpgsqlException) { return false; }
    }

    public User? GetUserByEmail(string email)
    {
        if (!Database.IsAvailable) return null;
        try
        {
            using var conn = Database.Open();
            const string sql = "SELECT user_id, name, email, password_hash, total_points, role FROM users WHERE email = @email;";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("email", email.Trim().ToLowerInvariant());
            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;

            return User.FromStorage(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetInt32(4),
                reader.IsDBNull(5) ? "User" : reader.GetString(5));
        }
        catch (NpgsqlException) { return null; }
    }

    public void UpdateUserPoints(string userId, int points)
    {
        if (!Database.IsAvailable) return;
        try
        {
            using var conn = Database.Open();
            const string sql = "UPDATE users SET total_points = @pts WHERE user_id = @id;";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("pts", points);
            cmd.Parameters.AddWithValue("id",  userId);
            cmd.ExecuteNonQuery();
        }
        catch (NpgsqlException) { /* silent */ }
    }

    // ── UserChallenges ────────────────────────────────────────────────────────

    public void UpsertUserChallenge(UserChallenge uc)
    {
        if (!Database.IsAvailable) return;
        try
        {
            using var conn = Database.Open();
            const string sql = """
                INSERT INTO user_challenges (user_id, challenge_id, start_date, end_date, status, progress, total_points)
                VALUES (@uid, @cid, @start, @end, @status, @prog, @pts)
                ON CONFLICT (user_id, challenge_id) DO UPDATE
                    SET start_date   = EXCLUDED.start_date,
                        end_date     = EXCLUDED.end_date,
                        status       = EXCLUDED.status,
                        progress     = EXCLUDED.progress,
                        total_points = EXCLUDED.total_points;
                """;
            using var cmd = new NpgsqlCommand(sql, conn);
            var startUtc = uc.StartDate.Kind == DateTimeKind.Utc ? uc.StartDate : DateTime.SpecifyKind(uc.StartDate, DateTimeKind.Utc);
            var endUtc = uc.EndDate.Kind == DateTimeKind.Utc ? uc.EndDate : DateTime.SpecifyKind(uc.EndDate, DateTimeKind.Utc);
            cmd.Parameters.AddWithValue("uid",    uc.UserId);
            cmd.Parameters.AddWithValue("cid",    uc.ChallengeId);
            cmd.Parameters.AddWithValue("start",  startUtc);
            cmd.Parameters.AddWithValue("end",    endUtc);
            cmd.Parameters.AddWithValue("status", uc.Status.ToString());
            cmd.Parameters.AddWithValue("prog",   uc.Progress);
            cmd.Parameters.AddWithValue("pts",    uc.TotalPoints);
            cmd.ExecuteNonQuery();
        }
        catch (NpgsqlException) { /* silent */ }
    }

    /// <summary>Returns null when the query fails, so callers can tell "none joined" from "could not load".</summary>
    public List<UserChallenge>? GetUserChallenges(string userId)
    {
        var list = new List<UserChallenge>();
        if (!Database.IsAvailable) return null;
        try
        {
            using var conn = Database.Open();
            const string sql = "SELECT challenge_id, start_date, end_date, status, progress, total_points FROM user_challenges WHERE user_id = @uid;";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("uid", userId);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var statusStr = reader.GetString(3);
                var status = Enum.TryParse<ChallengeStatus>(statusStr, out var s) ? s : ChallengeStatus.InProgress;
                var uc = UserChallenge.FromStorage(
                    userId,
                    reader.GetString(0),
                    reader.GetDateTime(1),
                    reader.GetDateTime(2),
                    status,
                    reader.GetFloat(4),
                    reader.GetInt32(5));
                list.Add(uc);
            }
        }
        catch (NpgsqlException) { return null; }
        return list;
    }

    // ── DailyTracking ─────────────────────────────────────────────────────────

    public void UpsertDailyTracking(DailyTracking dt)
    {
        if (!Database.IsAvailable) return;
        try
        {
            using var conn = Database.Open();
            const string sql = """
                INSERT INTO daily_tracking (user_id, date, daily_emission, activity_type, activity_value, notes)
                VALUES (@uid, @date, @emission, @atype, @aval, @notes)
                ON CONFLICT (user_id, date) DO UPDATE
                    SET daily_emission = EXCLUDED.daily_emission,
                        activity_type  = EXCLUDED.activity_type,
                        activity_value = EXCLUDED.activity_value,
                        notes          = EXCLUDED.notes;
                """;
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("uid",      dt.UserId);
            cmd.Parameters.AddWithValue("date",     dt.Date.Date);
            cmd.Parameters.AddWithValue("emission", dt.DailyEmission);
            cmd.Parameters.Add(new NpgsqlParameter("atype", NpgsqlTypes.NpgsqlDbType.Text) { Value = string.IsNullOrEmpty(dt.ActivityType) ? DBNull.Value : dt.ActivityType });
            cmd.Parameters.AddWithValue("aval",     dt.ActivityValue);
            cmd.Parameters.Add(new NpgsqlParameter("notes", NpgsqlTypes.NpgsqlDbType.Text) { Value = string.IsNullOrEmpty(dt.Notes) ? DBNull.Value : dt.Notes });
            cmd.ExecuteNonQuery();
        }
        catch (NpgsqlException) { /* silent */ }
    }

    public DailyTracking? GetDailyTracking(string userId, DateTime date)
    {
        if (!Database.IsAvailable) return null;
        try
        {
            using var conn = Database.Open();
            const string sql = "SELECT daily_emission, activity_type, activity_value, notes FROM daily_tracking WHERE user_id = @uid AND date = @date;";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("uid",  userId);
            cmd.Parameters.AddWithValue("date", date.Date);
            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;

            var dt = DailyTracking.FromStorage(
                userId,
                date,
                reader.GetFloat(0),
                reader.IsDBNull(1) ? null : reader.GetString(1),
                reader.GetFloat(2),
                reader.IsDBNull(3) ? null : reader.GetString(3));
            return dt;
        }
        catch (NpgsqlException) { return null; }
    }

    // ── Challenges ────────────────────────────────────────────────────────────

    public List<Challenge> GetAllChallenges()
    {
        var list = new List<Challenge>();
        if (!Database.IsAvailable) return list;
        try
        {
            using var conn = Database.Open();
            const string sql = """
                SELECT challenge_id, title, description, reward_points, target_days, emission_reduction_target
                FROM challenges
                ORDER BY title;
                """;
            using var cmd = new NpgsqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new Challenge(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetInt32(3),
                    reader.GetInt32(4),
                    reader.GetFloat(5)));
            }
        }
        catch (NpgsqlException) { /* return whatever we have */ }
        return list;
    }

    public bool UpsertChallenge(Challenge challenge)
    {
        if (!Database.IsAvailable) return false;
        try
        {
            using var conn = Database.Open();
            const string sql = """
                INSERT INTO challenges (challenge_id, title, description, reward_points, target_days, emission_reduction_target)
                VALUES (@id, @title, @desc, @pts, @days, @target)
                ON CONFLICT (challenge_id) DO UPDATE
                    SET title                     = EXCLUDED.title,
                        description               = EXCLUDED.description,
                        reward_points             = EXCLUDED.reward_points,
                        target_days               = EXCLUDED.target_days,
                        emission_reduction_target = EXCLUDED.emission_reduction_target;
                """;
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id",     challenge.ChallengeId);
            cmd.Parameters.AddWithValue("title",  challenge.Title);
            cmd.Parameters.AddWithValue("desc",   challenge.Description);
            cmd.Parameters.AddWithValue("pts",    challenge.RewardPoints);
            cmd.Parameters.AddWithValue("days",   challenge.TargetDays);
            cmd.Parameters.AddWithValue("target", challenge.EmissionReductionTarget);
            cmd.ExecuteNonQuery();
            return true;
        }
        catch (NpgsqlException) { return false; }
    }

    public bool DeleteChallenge(string challengeId)
    {
        if (!Database.IsAvailable) return false;
        try
        {
            using var conn = Database.Open();
            using var tx = conn.BeginTransaction();
            using (var cmd1 = new NpgsqlCommand("DELETE FROM user_challenges WHERE challenge_id = @id;", conn, tx))
            {
                cmd1.Parameters.AddWithValue("id", challengeId);
                cmd1.ExecuteNonQuery();
            }
            using (var cmd2 = new NpgsqlCommand("DELETE FROM challenges WHERE challenge_id = @id;", conn, tx))
            {
                cmd2.Parameters.AddWithValue("id", challengeId);
                cmd2.ExecuteNonQuery();
            }
            tx.Commit();
            return true;
        }
        catch (NpgsqlException) { return false; }
    }

    // ── Surveys & Answers ─────────────────────────────────────────────────────

    public Survey? GetActiveSurvey()
    {
        if (!Database.IsAvailable) return null;
        try
        {
            using var conn = Database.Open();
            const string sSql = "SELECT survey_id, title, description, status FROM surveys WHERE status = 'Published' LIMIT 1;";
            string? surveyId = null, title = null, desc = null, statusStr = null;
            using (var cmd = new NpgsqlCommand(sSql, conn))
            using (var reader = cmd.ExecuteReader())
            {
                if (!reader.Read()) return null;
                surveyId = reader.GetString(0);
                title = reader.GetString(1);
                desc = reader.GetString(2);
                statusStr = reader.GetString(3);
            }

            var questions = new List<Question>();
            const string qSql = """
                SELECT question_id, question_text, question_type, emission_factor FROM questions
                WHERE survey_id = @sid
                ORDER BY position, question_id;
                """;
            using (var cmd = new NpgsqlCommand(qSql, conn))
            {
                cmd.Parameters.AddWithValue("sid", surveyId);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    questions.Add(new Question(
                        reader.GetString(0),
                        reader.GetString(1),
                        reader.GetString(2),
                        reader.GetFloat(3)));
                }
            }

            var status = Enum.TryParse<SurveyStatus>(statusStr, out var st) ? st : SurveyStatus.Published;
            return Survey.FromStorage(surveyId, title, desc, status, questions);
        }
        catch (NpgsqlException) { return null; }
    }

    public SurveyResponse? GetSurveyResponse(string surveyId, string userId)
    {
        if (!Database.IsAvailable) return null;
        try
        {
            using var conn = Database.Open();
            const string rSql = "SELECT status FROM survey_responses WHERE survey_id = @sid AND user_id = @uid;";
            SurveyResponseStatus status;
            using (var cmd = new NpgsqlCommand(rSql, conn))
            {
                cmd.Parameters.AddWithValue("sid", surveyId);
                cmd.Parameters.AddWithValue("uid", userId);
                var result = cmd.ExecuteScalar() as string;
                if (result is null) return null;
                status = Enum.TryParse<SurveyResponseStatus>(result, out var s) ? s : SurveyResponseStatus.Draft;
            }

            var answers = new List<UserAnswer>();
            const string aSql = "SELECT answer_id, question_id, answer_text FROM user_answers WHERE survey_id = @sid AND user_id = @uid;";
            using (var cmd = new NpgsqlCommand(aSql, conn))
            {
                cmd.Parameters.AddWithValue("sid", surveyId);
                cmd.Parameters.AddWithValue("uid", userId);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    answers.Add(new UserAnswer(userId, reader.GetString(1), reader.GetString(0), reader.GetString(2)));
                }
            }

            return SurveyResponse.FromStorage(surveyId, userId, status, answers);
        }
        catch (NpgsqlException) { return null; }
    }

    public bool UpsertSurveyResponse(SurveyResponse response)
    {
        if (!Database.IsAvailable) return false;
        try
        {
            using var conn = Database.Open();
            using var tx = conn.BeginTransaction();

            const string rSql = """
                INSERT INTO survey_responses (survey_id, user_id, status)
                VALUES (@sid, @uid, @status)
                ON CONFLICT (survey_id, user_id) DO UPDATE
                    SET status = EXCLUDED.status;
                """;
            using (var cmd = new NpgsqlCommand(rSql, conn, tx))
            {
                cmd.Parameters.AddWithValue("sid",    response.SurveyId);
                cmd.Parameters.AddWithValue("uid",    response.UserId);
                cmd.Parameters.AddWithValue("status", response.Status.ToString());
                cmd.ExecuteNonQuery();
            }

            using (var cmd = new NpgsqlCommand("DELETE FROM user_answers WHERE survey_id = @sid AND user_id = @uid;", conn, tx))
            {
                cmd.Parameters.AddWithValue("sid", response.SurveyId);
                cmd.Parameters.AddWithValue("uid", response.UserId);
                cmd.ExecuteNonQuery();
            }

            const string aSql = """
                INSERT INTO user_answers (answer_id, survey_id, user_id, question_id, answer_text)
                VALUES (@aid, @sid, @uid, @qid, @text);
                """;
            foreach (var ans in response.UserAnswers)
            {
                using var cmd = new NpgsqlCommand(aSql, conn, tx);
                cmd.Parameters.AddWithValue("aid",  ans.AnswerId);
                cmd.Parameters.AddWithValue("sid",  response.SurveyId);
                cmd.Parameters.AddWithValue("uid",  response.UserId);
                cmd.Parameters.AddWithValue("qid",  ans.QuestionId);
                cmd.Parameters.AddWithValue("text", ans.AnswerText);
                cmd.ExecuteNonQuery();
            }

            tx.Commit();
            return true;
        }
        catch (NpgsqlException) { return false; }
    }

    // ── Admin ─────────────────────────────────────────────────────────────────

    public AdminStats? GetAdminStats()
    {
        if (!Database.IsAvailable) return null;
        try
        {
            using var conn = Database.Open();

            int userCount;
            using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM users WHERE role = 'User';", conn))
                userCount = Convert.ToInt32(cmd.ExecuteScalar());

            float emissionThisMonth;
            const string monthSql = """
                SELECT COALESCE(SUM(daily_emission), 0) FROM daily_tracking
                WHERE date_trunc('month', date) = date_trunc('month', CURRENT_DATE);
                """;
            using (var cmd = new NpgsqlCommand(monthSql, conn))
                emissionThisMonth = Convert.ToSingle(cmd.ExecuteScalar());

            int surveyCount;
            using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM survey_responses WHERE status = 'Submitted';", conn))
                surveyCount = Convert.ToInt32(cmd.ExecuteScalar());

            var monthly = new List<MonthlyEmission>();
            const string mSql = """
                SELECT date_trunc('month', date)::date AS m,
                       COALESCE(SUM(daily_emission), 0) AS total
                FROM daily_tracking
                GROUP BY date_trunc('month', date)
                ORDER BY date_trunc('month', date) DESC
                LIMIT 6;
                """;
            using (var cmd = new NpgsqlCommand(mSql, conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    var month = reader.GetDateTime(0).ToString("MMM", Indonesian);
                    monthly.Add(new MonthlyEmission(month, Convert.ToSingle(reader.GetValue(1))));
                }
            }
            monthly.Reverse();

            return new AdminStats(userCount, emissionThisMonth, surveyCount, monthly);
        }
        catch (NpgsqlException) { return null; }
    }
}
