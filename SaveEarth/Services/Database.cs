using System.IO;
using System.Text.Json;
using Npgsql;

namespace SaveEarth.Services;

/// <summary>
/// Manages the NpgsqlDataSource and schema creation.
/// Falls back gracefully if the DB is unavailable.
/// </summary>
public static class Database
{
    private static NpgsqlDataSource? _source;

    public static bool IsAvailable { get; private set; }
    public static string LastError { get; private set; } = string.Empty;

    public static void Initialize()
    {
        try
        {
            var connStr = ResolveConnectionString();
            if (connStr is null)
            {
                LastError = "No connection string configured.";
                IsAvailable = false;
                return;
            }

            _source = NpgsqlDataSource.Create(connStr);

            using var conn = _source.OpenConnection();
            ApplySchema(conn);
            SeedCatalog(conn);
            SeedAdmin(conn);

            IsAvailable = true;
        }
        catch (Exception ex)
        {
            IsAvailable = false;
            LastError = ex.Message;
            _source = null;
        }
    }

    public static NpgsqlConnection Open()
    {
        if (_source is null)
            throw new InvalidOperationException("Database is not available.");
        return _source.OpenConnection();
    }

    // ── Connection string resolution ──────────────────────────────────────────

    private static string? ResolveConnectionString() => ResolveSetting("SAVEEARTH_DB", "ConnectionString");

    private static string? ResolveSetting(string environmentVariable, string jsonKey)
    {
        // 1. Environment variable
        var env = Environment.GetEnvironmentVariable(environmentVariable);
        if (!string.IsNullOrWhiteSpace(env))
            return env;

        // 2. appsettings.local.json in app base directory
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.local.json");
        if (!File.Exists(path))
            return null;

        try
        {
            using var stream = File.OpenRead(path);
            using var doc = JsonDocument.Parse(stream);
            if (doc.RootElement.TryGetProperty(jsonKey, out var prop))
                return prop.GetString();
        }
        catch
        {
            // ignore malformed file
        }

        return null;
    }

    // ── Schema ────────────────────────────────────────────────────────────────

    private static void ApplySchema(NpgsqlConnection conn)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS users (
                user_id       text PRIMARY KEY,
                name          text NOT NULL,
                email         text NOT NULL UNIQUE,
                password_hash text NOT NULL,
                role          text NOT NULL DEFAULT 'User',
                total_points  int  NOT NULL DEFAULT 0
            );

            CREATE TABLE IF NOT EXISTS challenges (
                challenge_id              text PRIMARY KEY,
                title                     text NOT NULL,
                description               text NOT NULL,
                reward_points             int  NOT NULL DEFAULT 0,
                target_days               int  NOT NULL,
                emission_reduction_target real NOT NULL DEFAULT 0
            );

            CREATE TABLE IF NOT EXISTS user_challenges (
                user_id      text REFERENCES users(user_id),
                challenge_id text REFERENCES challenges(challenge_id),
                start_date   timestamptz NOT NULL,
                end_date     timestamptz NOT NULL,
                status       text NOT NULL,
                progress     real NOT NULL DEFAULT 0,
                total_points int  NOT NULL DEFAULT 0,
                PRIMARY KEY (user_id, challenge_id)
            );

            CREATE TABLE IF NOT EXISTS daily_tracking (
                user_id        text REFERENCES users(user_id),
                date           date NOT NULL,
                daily_emission real NOT NULL DEFAULT 0,
                activity_type  text,
                activity_value real NOT NULL DEFAULT 0,
                notes          text,
                PRIMARY KEY (user_id, date)
            );

            CREATE TABLE IF NOT EXISTS admins (
                admin_id text PRIMARY KEY,
                user_id  text REFERENCES users(user_id) ON DELETE CASCADE,
                role     text NOT NULL DEFAULT 'Admin'
            );

            CREATE TABLE IF NOT EXISTS surveys (
                survey_id   text PRIMARY KEY,
                title       text NOT NULL,
                description text NOT NULL,
                status      text NOT NULL DEFAULT 'Published'
            );

            CREATE TABLE IF NOT EXISTS questions (
                question_id     text PRIMARY KEY,
                survey_id       text NOT NULL REFERENCES surveys(survey_id) ON DELETE CASCADE,
                question_text   text NOT NULL,
                question_type   text NOT NULL,
                emission_factor real NOT NULL DEFAULT 0
            );

            ALTER TABLE questions ADD COLUMN IF NOT EXISTS position int NOT NULL DEFAULT 0;

            CREATE TABLE IF NOT EXISTS survey_responses (
                survey_id text NOT NULL REFERENCES surveys(survey_id) ON DELETE CASCADE,
                user_id   text NOT NULL REFERENCES users(user_id) ON DELETE CASCADE,
                status    text NOT NULL DEFAULT 'Draft',
                PRIMARY KEY (survey_id, user_id)
            );

            CREATE TABLE IF NOT EXISTS user_answers (
                answer_id   text PRIMARY KEY,
                survey_id   text NOT NULL,
                user_id     text NOT NULL,
                question_id text NOT NULL REFERENCES questions(question_id) ON DELETE CASCADE,
                answer_text text NOT NULL,
                FOREIGN KEY (survey_id, user_id) REFERENCES survey_responses(survey_id, user_id) ON DELETE CASCADE
            );
            """;

        using var cmd = new NpgsqlCommand(sql, conn);
        cmd.ExecuteNonQuery();
    }

    // Challenges, the survey and its questions go to the server in one round trip.
    // Built-in rows are refreshed so text and factor changes in the code reach existing databases.
    private static void SeedCatalog(NpgsqlConnection conn)
    {
        const string challengeSql = """
            INSERT INTO challenges (challenge_id, title, description, reward_points, target_days, emission_reduction_target)
            VALUES (@id, @title, @desc, @points, @days, @target)
            ON CONFLICT (challenge_id) DO UPDATE
                SET title                     = EXCLUDED.title,
                    description               = EXCLUDED.description,
                    reward_points             = EXCLUDED.reward_points,
                    target_days               = EXCLUDED.target_days,
                    emission_reduction_target = EXCLUDED.emission_reduction_target;
            """;
        const string surveySql = """
            INSERT INTO surveys (survey_id, title, description, status)
            VALUES (@id, @title, @desc, @status)
            ON CONFLICT DO NOTHING;
            """;
        const string questionSql = """
            INSERT INTO questions (question_id, survey_id, question_text, question_type, emission_factor, position)
            VALUES (@qid, @sid, @text, @type, @factor, @position)
            ON CONFLICT (question_id) DO UPDATE
                SET question_text   = EXCLUDED.question_text,
                    question_type   = EXCLUDED.question_type,
                    emission_factor = EXCLUDED.emission_factor,
                    position        = EXCLUDED.position;
            """;

        using var batch = new NpgsqlBatch(conn);

        foreach (var challenge in ChallengeCatalog.BuiltIn)
        {
            batch.BatchCommands.Add(Command(challengeSql,
                ("id", challenge.ChallengeId),
                ("title", challenge.Title),
                ("desc", challenge.Description),
                ("points", challenge.RewardPoints),
                ("days", challenge.TargetDays),
                ("target", challenge.EmissionReductionTarget)));
        }

        var survey = DemoData.Survey;
        batch.BatchCommands.Add(Command(surveySql,
            ("id", survey.SurveyId),
            ("title", survey.Title),
            ("desc", survey.Description),
            ("status", survey.Status.ToString())));

        for (var position = 0; position < survey.Questions.Count; position++)
        {
            var q = survey.Questions[position];
            batch.BatchCommands.Add(Command(questionSql,
                ("qid", q.QuestionId),
                ("sid", survey.SurveyId),
                ("text", q.QuestionText),
                ("type", q.QuestionType),
                ("factor", q.EmissionFactor),
                ("position", position)));
        }

        batch.ExecuteNonQuery();
    }

    private static NpgsqlBatchCommand Command(string sql, params (string Name, object Value)[] parameters)
    {
        var command = new NpgsqlBatchCommand(sql);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }
        return command;
    }

    private static void SeedAdmin(NpgsqlConnection conn)
    {
        // The admin password lives only in appsettings.local.json, never in the repository
        var password = ResolveSetting("SAVEEARTH_ADMIN_PASSWORD", "AdminPassword");
        if (string.IsNullOrWhiteSpace(password))
            return;

        const string adminId = "admin-1";
        const string email = "admin@saveearth.com";

        string? storedHash;
        using (var cmd = new NpgsqlCommand("SELECT password_hash FROM users WHERE email = @email AND role = 'Admin';", conn))
        {
            cmd.Parameters.AddWithValue("email", email);
            storedHash = cmd.ExecuteScalar() as string;
        }

        if (storedHash is null)
        {
            const string userSql = """
                INSERT INTO users (user_id, name, email, password_hash, role, total_points)
                VALUES (@uid, @name, @email, @hash, 'Admin', 0)
                ON CONFLICT DO NOTHING;
                """;
            using var cmd = new NpgsqlCommand(userSql, conn);
            cmd.Parameters.AddWithValue("uid", adminId);
            cmd.Parameters.AddWithValue("name", "Admin Save Earth");
            cmd.Parameters.AddWithValue("email", email);
            cmd.Parameters.AddWithValue("hash", PasswordHasher.Hash(password));
            cmd.ExecuteNonQuery();
        }
        else if (!PasswordHasher.Verify(password, storedHash))
        {
            using var cmd = new NpgsqlCommand("UPDATE users SET password_hash = @hash WHERE email = @email AND role = 'Admin';", conn);
            cmd.Parameters.AddWithValue("hash", PasswordHasher.Hash(password));
            cmd.Parameters.AddWithValue("email", email);
            cmd.ExecuteNonQuery();
        }

        // Only an account seeded as Admin is promoted, so a user who registered this email first gains nothing
        const string adminSql = """
            INSERT INTO admins (admin_id, user_id, role)
            SELECT @aid, user_id, 'Admin' FROM users WHERE email = @email AND role = 'Admin'
            ON CONFLICT DO NOTHING;
            """;
        using (var cmd = new NpgsqlCommand(adminSql, conn))
        {
            cmd.Parameters.AddWithValue("aid", adminId);
            cmd.Parameters.AddWithValue("email", email);
            cmd.ExecuteNonQuery();
        }
    }
}
