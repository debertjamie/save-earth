using SaveEarth.Models;

namespace SaveEarth.Services;

public static class ChallengeCatalog
{
    private const string DefaultIcon = "";

    private sealed record Entry(Challenge Challenge, string Icon);

    private static readonly Entry[] Entries =
    [
        new(new("public-transport", "Naik Transportasi Umum", "Ganti kendaraan pribadi dengan bus atau kereta selama sehari.", 50, 7, 2.4f), ""),
        new(new("meatless-lunch", "Makan Siang Tanpa Daging", "Pilih menu nabati untuk makan siang, bukan daging.", 30, 5, 1.5f), DefaultIcon),
        new(new("lights-off", "Matikan Lampu", "Matikan lampu dan peralatan listrik yang tidak sedang dipakai.", 20, 10, 0.8f), ""),
        new(new("short-showers", "Mandi Lebih Singkat", "Mandi kurang dari lima menit untuk menghemat energi.", 25, 14, 0.6f), ""),
    ];

    public static IReadOnlyList<Challenge> BuiltIn { get; } = Entries.Select(e => e.Challenge).ToArray();

    public static bool IsBuiltIn(string challengeId) => Entries.Any(e => e.Challenge.ChallengeId == challengeId);

    public static string IconFor(string challengeId) =>
        Entries.FirstOrDefault(e => e.Challenge.ChallengeId == challengeId)?.Icon ?? DefaultIcon;
}
