using DungeonsOfSorrow.Combat;
using Godot;

namespace DungeonsOfSorrow.Core;

/// <summary>
/// Automated check, run with:  godot --headless -- --smoke-test
/// Walks and attacks with every weapon (alt attacks too), flips through the visual profiles,
/// regenerates once, then prints a report and quits with exit code 0 (ok) or 1 (problem).
/// With a real renderer (not --headless) it also saves a screenshot per look to user://.
/// </summary>
public partial class SmokeTest : Node
{
    public Game Game;

    double _t;
    int _phase;
    Vector3 _start;
    float _healthBefore;
    int _levelsSeen;
    bool _failed;

    public override void _Process(double delta)
    {
        if (Game.Generating || Game.PlayerNode == null || !IsInstanceValid(Game.PlayerNode)) return;
        _t += delta;
        var player = Game.PlayerNode;

        switch (_phase)
        {
            case 0 when _t > 0.5:
                _start = player.GlobalPosition;
                _levelsSeen++;
                Log($"level ready: start {_start}, on floor {player.IsOnFloor()}, {Game.EnemyCount} Sorrows");
                if (!player.IsOnFloor()) Fail("player is not standing on the floor at the start");
                Input.ActionPress("move_forward");
                Next();
                break;

            case 1 when _t > 2.0:
                Input.ActionRelease("move_forward");
                float moved = player.GlobalPosition.DistanceTo(_start);
                Log($"walked {moved:0.0} m in 2 s (speed {player.HorizontalSpeed:0.0})");
                if (moved < 2f && player.GetSlideCollisionCount() == 0) Fail("player didn't move");
                _healthBefore = player.Health;
                Next();
                break;

            case 2:
                // Swing every weapon, then fill up Penance and try every alt.
                int w = (int)(_t / 0.9);
                if (w < 4)
                {
                    player.Weapons.Select(w);
                    player.Weapons.Current.Tick((float)delta, new Weapons.WeaponInput { AttackHeld = true });
                }
                else if (w < 8)
                {
                    player.Weapons.Select(w - 4);
                    player.AddPenance(100);
                    player.Weapons.Current.Tick((float)delta, new Weapons.WeaponInput { AltPressed = true });
                }
                else
                {
                    Log($"all weapons swung; health {player.Health:0}/{player.MaxHealth:0}, penance {player.Penance:0}, kills {Game.Kills}");
                    player.TakeDamage(new DamageInfo { Amount = 10 });
                    if (player.Penance <= 0) Fail("taking damage gave no Penance");
                    Next();
                }
                break;

            case 3 when _t > 0.6:
                Screenshot($"look_{Game.Profile.ProfileName}");
                Game.ApplyProfile(0);
                Next();
                break;
            case 4 when _t > 0.6:
                Screenshot($"look_{Game.Profile.ProfileName}");
                Game.ApplyProfile(2);
                Next();
                break;
            case 5 when _t > 0.6:
                Screenshot($"look_{Game.Profile.ProfileName}");
                Game.ApplyProfile(1);
                if (_levelsSeen < 2) { _phase = 0; _t = 0; Game.GenerateLevel(Game.Seed + 1); }
                else Next();
                break;

            case 6:
                Log(_failed ? "FAILED" : "PASSED");
                GetTree().Quit(_failed ? 1 : 0);
                break;
        }
    }

    void Next() { _phase++; _t = 0; }

    void Fail(string why)
    {
        _failed = true;
        GD.PushError($"[SmokeTest] {why}");
    }

    static void Log(string s) => GD.Print($"[SmokeTest] {s}");

    void Screenshot(string name)
    {
        if (DisplayServer.GetName() == "headless") return;
        var img = GetViewport().GetTexture().GetImage();
        var path = $"user://{name}.png";
        img.SavePng(path);
        Log($"screenshot {ProjectSettings.GlobalizePath(path)}");
    }
}
