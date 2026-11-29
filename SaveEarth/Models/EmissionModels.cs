using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;

namespace SaveEarth.Models
{
    public sealed class GenericEmissionActivity : EmissionActivity
    {
        private readonly string _activityType;
        private readonly float _emissionFactor;

        public string? Notes { get; }

        public float FactorPerUnit => _emissionFactor;

        public GenericEmissionActivity(string activityType, float value, float factorPerUnit, string? notes = null)
            : base(value)
        {
            if (string.IsNullOrWhiteSpace(activityType))
                throw new ArgumentException("Jenis aktivitas tidak boleh kosong.", nameof(activityType));

            if (factorPerUnit < 0)
                throw new ArgumentOutOfRangeException(nameof(factorPerUnit), "Faktor emisi tidak boleh negatif.");

            _activityType = activityType.Trim();
            _emissionFactor = factorPerUnit;
            Notes = notes;
        }

        public override string ActivityType => _activityType;

        protected override float EmissionFactor => _emissionFactor;

        public double CalculateEmissionKg() => Math.Round((double)CalculateEmission(), 2);

        public override string Describe()
        {
            var summary = $"{ActivityType}: {Value} -> {CalculateEmissionKg():0.##} kg CO2e";
            return string.IsNullOrWhiteSpace(Notes) ? summary : $"{summary} ({Notes})";
        }
    }

    public static class EmissionCalculator
    {
        public static double Calculate(EmissionActivity activity)
        {
            ArgumentNullException.ThrowIfNull(activity);
            return Math.Round((double)activity.CalculateEmission(), 2);
        }

        public static double CalculateTotal(IEnumerable<EmissionActivity> activities)
        {
            ArgumentNullException.ThrowIfNull(activities);
            var total = activities.Sum(a => (double)a.CalculateEmission());
            return Math.Round(total, 2);
        }
    }

    public static class RecommendationEngine
    {
        public static List<string> GenerateRecommendations(double totalEmissionKg, string? latestActivityType = null)
        {
            var recommendations = new List<string>();

            if (string.Equals(latestActivityType, "Driving", StringComparison.OrdinalIgnoreCase))
            {
                recommendations.Add("Coba kombinasikan perjalanan jarak dekat dengan berjalan kaki, bersepeda, atau transportasi umum.");
            }

            if (totalEmissionKg >= 10.0)
            {
                recommendations.Add("Emisi harian cukup tinggi: batasi penggunaan AC/perangkat berdaya besar dan pilih makanan berbasis nabati.");
            }
            else if (totalEmissionKg >= 4.0)
            {
                recommendations.Add("Emisi berada di tingkat menengah: matikan lampu dan charger saat tidak digunakan.");
            }
            else
            {
                recommendations.Add("Emisi harian tergolong rendah: pertahankan kebiasaan hemat energi dan ikuti challenge harian!");
            }

            return recommendations;
        }
    }

    public static class PasswordHasher
    {
        private const int SaltSize = 16;
        private const int KeySize = 32;
        private const int Iterations = 100_000;

        public static string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("Password tidak boleh kosong.", nameof(password));

            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);

            return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }

        public static bool VerifyPassword(string password, string storedHash)
        {
            if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(storedHash))
                return false;

            var parts = storedHash.Split('.');
            if (parts.Length != 3 || !int.TryParse(parts[0], out int iterations))
                return false;

            byte[] salt = Convert.FromBase64String(parts[1]);
            byte[] expectedHash = Convert.FromBase64String(parts[2]);
            byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
    }
}