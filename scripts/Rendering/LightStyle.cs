using Godot;

namespace DungeonsOfSorrow.Rendering;

/// <summary>
/// Flicker written as text, the way Quake did it: each letter is one step at 10 steps a second,
/// 'a' = dark, 'm' = normal brightness, 'z' = double. Attach to any Light3D.
/// The patterns below are our own.
/// </summary>
public partial class LightStyle : Node
{
    public static readonly string[] Library =
    {
        "mmnmmommommnonmmonqnmmo",        // Candle
        "mmmmmaaammmmmaaaammmmmmlmmmmmm", // DyingTorch (drops out now and then)
        "nmonqnmomnmomomno",              // Brazier
        "mmmmmmmmmmmmmmmmmmmmmmmmmmmmpz", // Heartbeat (the Weeping Saint's shrines)
        "jklmnopqrstuvwxyzyxwvutsrqponmlkj", // Pulse
    };

    [Export] public string Pattern = Library[0];
    [Export] public float StepsPerSecond = 10f;
    [Export] public float Phase;

    Light3D _light;
    float _baseEnergy;
    double _time;

    public override void _Ready()
    {
        _light = GetParent<Light3D>();
        _baseEnergy = _light.LightEnergy;
        _time = Phase;
    }

    public override void _Process(double delta)
    {
        if (string.IsNullOrEmpty(Pattern)) return;
        _time += delta;
        int i = (int)(_time * StepsPerSecond) % Pattern.Length;
        float level = (Pattern[i] - 'a') / (float)('m' - 'a');
        _light.LightEnergy = _baseEnergy * level;
    }
}
