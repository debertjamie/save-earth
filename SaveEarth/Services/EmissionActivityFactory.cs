using SaveEarth.Models;

namespace SaveEarth.Services;

public static class EmissionActivityFactory
{
    /// <summary>
    /// Membuat instance turunan EmissionActivity sesuai tipe aktivitas.
    /// </summary>
    public static EmissionActivity Create(string activityType, float value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(activityType);

        return activityType.Trim().ToLowerInvariant() switch
        {
            "driving" => new DrivingActivity(value),
            "flying" => new FlyingActivity(value),
            "electricity" => new ElectricityActivity(value),
            _ => throw new ArgumentException($"Unsupported activity type: {activityType}.", nameof(activityType))
        };
    }
}
