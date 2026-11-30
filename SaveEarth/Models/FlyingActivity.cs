namespace SaveEarth.Models;

public class FlyingActivity : EmissionActivity
{
    // public: override property ActivityType dari base class
    public override string ActivityType => "flying";

    public override string Unit => "km";

    // protected: override property EmissionFactor dari base class
    protected override float EmissionFactor => 0.254f;

    // public: constructor dapat dipanggil dari luar class
    public FlyingActivity(float value) : base(value)
    {
    }

    // public: override method Describe dari base class
    public override string Describe() => $"Penerbangan {Value:0.##} {Unit}";
}
