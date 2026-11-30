namespace SaveEarth.Views;

public static class ActivityText
{
    public static string Icon(string activityType) => activityType switch
    {
        "driving" => "",
        "flying" => "",
        "electricity" => "",
        _ => ""
    };
}
