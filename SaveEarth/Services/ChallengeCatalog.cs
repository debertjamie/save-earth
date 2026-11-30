using SaveEarth.Models;

namespace SaveEarth.Services;

public static class ChallengeCatalog
{
    public static IReadOnlyList<Challenge> BuiltIn { get; } =
    [
        new("public-transport", "Use Public Transport", "Swap private driving for the bus or train for a day.", 50, 7, 2.4f),
        new("meatless-lunch", "Meatless Lunch", "Choose a plant-based lunch instead of meat.", 30, 5, 1.5f),
        new("lights-off", "Lights Off", "Turn off lights and appliances you are not using.", 20, 10, 0.8f),
        new("short-showers", "Shorter Showers", "Keep showers under five minutes to save energy.", 25, 14, 0.6f),
    ];

    public static bool IsBuiltIn(string challengeId) => BuiltIn.Any(c => c.ChallengeId == challengeId);
}
