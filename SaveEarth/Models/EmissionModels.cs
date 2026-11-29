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
}