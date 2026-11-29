using System.Linq;

namespace SaveEarth.Services;

public class RecommendationEngine
{
    public string RecommendationId { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;

    public List<string> GenerateRecommendations(float totalEmissions)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(totalEmissions);

        var recommendations = new List<string>();
        if (totalEmissions >= 20.0f)
        {
            recommendations.Add("Gunakan transportasi umum untuk lebih banyak perjalanan");
        }
        if (totalEmissions >= 10.0f)
        {
            recommendations.Add("Kurangi konsumsi daging");
        }
        if (totalEmissions >= 5.0f)
        {
            recommendations.Add("Kurangi penggunaan listrik rumah tangga");
        }

        recommendations.Add("Lebih sering mendaur ulang dan hindari produk sekali pakai");
        return recommendations;
    }

    public List<string> GenerateRecommendations(double totalEmissionKg, string? latestActivityType = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(totalEmissionKg);

        var recommendations = new List<string>();

        if (string.Equals(latestActivityType, "Driving", StringComparison.OrdinalIgnoreCase))
        {
            recommendations.Add("Coba kombinasikan perjalanan jarak dekat dengan berjalan kaki, bersepeda, atau transportasi umum.");
        }

        if (totalEmissionKg >= 10.0)
        {
            recommendations.Add("Emisi harian cukup tinggi: batasi penggunaan AC atau perangkat berdaya besar dan pilih makanan berbasis nabati.");
        }
        else if (totalEmissionKg >= 4.0)
        {
            recommendations.Add("Emisi berada di tingkat menengah: matikan lampu dan pengisi daya saat tidak digunakan.");
        }
        else
        {
            recommendations.Add("Emisi harian tergolong rendah: pertahankan kebiasaan hemat energi dan ikuti tantangan harian!");
        }

        return recommendations;
    }

    public string[] GetSuggestions(float totalEmissions)
    {
        var recommendations = GenerateRecommendations(totalEmissions);
        return recommendations.ToArray();
    }

    // Overload dengan konteks kualitas udara
    public string[] GetSuggestions(float totalEmissions, int usAqi)
    {
        var recommendations = GenerateRecommendations(totalEmissions).ToList();
        if (usAqi > 100)
        {
            recommendations.Add("Kualitas udara buruk, kurangi berkendara dan gunakan transportasi umum");
        }
        return recommendations.ToArray();
    }
}