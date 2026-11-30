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

    public string GetCategoryTip(string category) => category switch
    {
        "Transportasi" => "Ganti satu atau dua perjalanan mobil per minggu dengan transportasi umum atau berbagi kendaraan.",
        "Energi Rumah" => "Atur AC di 25–26 °C dan cabut peralatan yang tidak dipakai agar tagihan listrik turun.",
        "Makanan" => "Coba satu hari tanpa daging merah setiap minggu, ganti dengan tempe, tahu, atau ayam.",
        _ => "Bawa tas belanja sendiri dan pilih pakaian yang tahan lama daripada sering membeli baru."
    };
}