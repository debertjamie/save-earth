namespace SaveEarth.Views;

public static class ActivityText
{
    public static string Name(string activityType) => activityType switch
    {
        "driving" => "Berkendara",
        "flying" => "Penerbangan",
        "electricity" => "Listrik",
        _ => activityType
    };

    public static string Unit(string activityType) => activityType == "electricity" ? "kWh" : "km";

    public static string Icon(string activityType) => activityType switch
    {
        "driving" => "",
        "flying" => "",
        "electricity" => "",
        _ => ""
    };

    public static string Describe(string activityType, float value) =>
        $"{Name(activityType)} {value:0.##} {Unit(activityType)}";
}
