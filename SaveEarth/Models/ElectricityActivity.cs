namespace SaveEarth.Models;

public class ElectricityActivity : EmissionActivity
{
    // public: override property ActivityType dari base class
    public override string ActivityType => "electricity";

    public override string Unit => "kWh";

    // protected: override property EmissionFactor dari base class
    protected override float EmissionFactor => 0.5f;

    // public: constructor dapat dipanggil dari luar class
    public ElectricityActivity(float value) : base(value)
    {
    }

    // public: override method Describe dari base class
    public override string Describe() => $"Listrik {Value:0.##} {Unit}";
}
