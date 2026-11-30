using SaveEarth.Models;

namespace SaveEarth.Services;

public static class ChallengeCatalog
{
    private const string DefaultIcon = "";

    private sealed record Entry(Challenge Challenge, string Icon);

    private static readonly Entry[] Entries =
    [
        new(new("public-transport", "Use Public Transport", "Swap private driving for the bus or train for a day.", 50, 7, 2.4f), ""),
        new(new("meatless-lunch", "Meatless Lunch", "Choose a plant-based lunch instead of meat.", 30, 5, 1.5f), DefaultIcon),
        new(new("lights-off", "Lights Off", "Turn off lights and appliances you are not using.", 20, 10, 0.8f), ""),
        new(new("short-showers", "Shorter Showers", "Keep showers under five minutes to save energy.", 25, 14, 0.6f), ""),
    ];

    public static IReadOnlyList<Challenge> BuiltIn { get; } = Entries.Select(e => e.Challenge).ToArray();

    public static bool IsBuiltIn(string challengeId) => Entries.Any(e => e.Challenge.ChallengeId == challengeId);

    public static string IconFor(string challengeId) =>
        Entries.FirstOrDefault(e => e.Challenge.ChallengeId == challengeId)?.Icon ?? DefaultIcon;
}
