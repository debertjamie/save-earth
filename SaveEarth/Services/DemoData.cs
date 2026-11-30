using SaveEarth.Models;

namespace SaveEarth.Services;

public record SurveyOption(string Label, string Icon, int MonthlyAmount);

public record MonthlyEmission(string Month, float Kg);

public static class DemoData
{
    public const float IndonesiaMonthlyAverageKg = 215f;

    public static Survey Survey { get; }

    public static IReadOnlyDictionary<string, SurveyOption[]> Options { get; }

    public static int UserCount => 128;

    public static IReadOnlyList<MonthlyEmission> EmissionPerMonth { get; } =
    [
        new("Jun", 2140), new("Jul", 2380), new("Agu", 2610),
        new("Sep", 2950), new("Okt", 3180), new("Nov", 3420),
    ];

    static DemoData()
    {
        var survey = new Survey("baseline-2026", "Survei Emisi Karbon", "Perkiraan emisi bulananmu dari kebiasaan sehari-hari.");
        var options = new Dictionary<string, SurveyOption[]>();

        void Add(string id, string text, string category, float kgPerUnit, params SurveyOption[] choices)
        {
            survey.AddQuestion(new Question(id, text, category, kgPerUnit));
            options[id] = choices;
        }

        // Activities the Daily Tracker also records reuse the factor from their model class
        static float FactorOf(string activityType) => EmissionActivityFactory.Create(activityType, 1).CalculateEmission();

        Add("car", "Berapa jauh kamu menyetir mobil pribadi setiap minggu?", "Transportasi", FactorOf("driving"),
            new("Tidak pernah", "", 0),
            new("Kurang dari 50 km", "", 150),
            new("50–150 km", "", 400),
            new("Lebih dari 150 km", "", 800));

        Add("motorbike", "Berapa jauh kamu naik motor setiap minggu?", "Transportasi", 0.103f,
            new("Tidak pernah", "", 0),
            new("Kurang dari 30 km", "", 100),
            new("30–100 km", "", 280),
            new("Lebih dari 100 km", "", 600));

        Add("flight", "Berapa kali kamu naik pesawat dalam setahun?", "Transportasi", FactorOf("flying"),
            new("Tidak pernah", "", 0),
            new("1–2 kali", "", 170),
            new("3–5 kali", "", 330),
            new("Lebih dari 5 kali", "", 600));

        Add("electricity", "Berapa tagihan listrik rumahmu per bulan?", "Energi Rumah", FactorOf("electricity"),
            new("Di bawah Rp100 ribu", "", 60),
            new("Rp100–300 ribu", "", 150),
            new("Rp300–500 ribu", "", 280),
            new("Di atas Rp500 ribu", "", 450));

        Add("lpg", "Berapa tabung LPG 3 kg yang dipakai rumahmu per bulan?", "Energi Rumah", 9f,
            new("Tidak memakai LPG", "", 0),
            new("1 tabung", "", 1),
            new("2–3 tabung", "", 2),
            new("Lebih dari 3 tabung", "", 4));

        Add("red-meat", "Seberapa sering kamu makan daging sapi atau kambing?", "Makanan", 2.7f,
            new("Hampir tidak pernah", "", 0),
            new("1–2 kali seminggu", "", 6),
            new("3–5 kali seminggu", "", 16),
            new("Hampir setiap hari", "", 28));

        Add("chicken-fish", "Seberapa sering kamu makan ayam atau ikan?", "Makanan", 0.6f,
            new("Hampir tidak pernah", "", 0),
            new("1–2 kali seminggu", "", 8),
            new("Hampir setiap hari", "", 25),
            new("Lebih dari sekali sehari", "", 45));

        Add("clothes", "Berapa potong pakaian baru yang kamu beli per bulan?", "Belanja", 10f,
            new("Tidak ada", "", 0),
            new("1 potong", "", 1),
            new("2–3 potong", "", 2),
            new("Lebih dari 3 potong", "", 4));

        Add("plastic-bags", "Berapa kantong plastik sekali pakai yang kamu pakai per minggu?", "Belanja", 0.033f,
            new("Hampir tidak ada", "", 0),
            new("1–3 kantong", "", 8),
            new("4–7 kantong", "", 22),
            new("Lebih dari 7 kantong", "", 40));

        survey.Publish();
        Survey = survey;
        Options = options;
    }

    public static string TipFor(string category) => category switch
    {
        "Transportasi" => "Ganti satu atau dua perjalanan mobil per minggu dengan transportasi umum atau berbagi kendaraan.",
        "Energi Rumah" => "Atur AC di 25–26 °C dan cabut peralatan yang tidak dipakai agar tagihan listrik turun.",
        "Makanan" => "Coba satu hari tanpa daging merah setiap minggu, ganti dengan tempe, tahu, atau ayam.",
        _ => "Bawa tas belanja sendiri dan pilih pakaian yang tahan lama daripada sering membeli baru."
    };
}
