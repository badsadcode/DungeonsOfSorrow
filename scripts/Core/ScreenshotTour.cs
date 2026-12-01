using System.Collections.Generic;
using System.Linq;
using DungeonsOfSorrow.World;
using Godot;

namespace DungeonsOfSorrow.Core;

/// <summary>
/// Run with:  godot -- --shots
/// Stands still at the start and in the biggest rooms (enemies frozen) and saves screenshots
/// to user://shots/: the start in every look, the rooms in the default one. Then quits.
/// Add --clean to hide the HUD (devlog pictures). Handy for comparing looks, or for a devlog.
/// </summary>
public partial class ScreenshotTour : Node
{
    public Game Game;

    readonly List<(Vector3 Pos, float Yaw, string Name)> _stops = new();
    int _stop = -1, _profile;
    double _wait;

    public override void _Process(double delta)
    {
        if (Game.Generating || Game.Level == null || Game.PlayerNode == null || !IsInstanceValid(Game.PlayerNode)) return;
        if (_stop < 0) Plan();

        _wait -= delta;
        if (_wait > 0) return;

        var player = Game.PlayerNode;
        if (_stop < _stops.Count)
        {
            var name = _stops[_stop].Name;
            // the start gets every look; rooms only the default one
            Save($"{_stop:00}_{name}_{Game.Profile.ProfileName}");
            bool allLooks = _stop == 0;
            if (allLooks && _profile < 2) { _profile++; Game.ApplyProfile(_profile == 1 ? 0 : 2); _wait = 1.0; return; }
            if (allLooks) Game.ApplyProfile(1);
            _stop++;
            _profile = 0;
            if (_stop < _stops.Count) MoveTo(_stops[_stop]);
            _wait = 1.5;
            return;
        }
        GD.Print("[Shots] done");
        GetTree().Quit();
    }

    void Plan()
    {
        var level = Game.Level;
        var data = level.Data;
        _stops.Add((level.PlayerStart, level.PlayerStartYaw, "start"));
        foreach (var room in data.Rooms.Where(r => r.Kind != "start").OrderByDescending(r => r.W * r.H).Take(3))
        {
            // the safe floor cell nearest the middle (room centres love to be over spike pits)
            double cx = room.X + room.W / 2.0, cy = room.Y + room.H / 2.0;
            var cell = room.Cells()
                .Where(c => data.Spans.TryGetValue(c, out var sp) && sp.Count > 0 && sp[0].Ceil - sp[0].Floor >= 80
                            && !data.Hazard.ContainsKey(c) && !data.Water.ContainsKey(c))
                .OrderBy(c => (c.X + 0.5 - cx) * (c.X + 0.5 - cx) + (c.Y + 0.5 - cy) * (c.Y + 0.5 - cy))
                .Cast<NoorLevel.Cell?>().FirstOrDefault();
            if (cell == null) continue;
            var floor = data.Spans[cell.Value][0].Floor;
            var spot = LevelCoords.ToGodot((cell.Value.X + 0.5) * data.CellSize, (cell.Value.Y + 0.5) * data.CellSize, floor);
            // look along the room's long side
            float yaw = room.W >= room.H ? Mathf.Pi / 2 : 0f;
            _stops.Add((spot, yaw, $"room{room.Id}_{room.Kind}"));
        }
        foreach (var n in GetTree().GetNodesInGroup(Combat.MeleeQuery.EnemyGroup)) n.ProcessMode = ProcessModeEnum.Disabled;
        if (System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--clean") >= 0) Game.HudNode.Visible = false;
        _stop = 0;
        MoveTo(_stops[0]);
        _wait = 3.0;   // let SDFGI and the fog settle
    }

    void MoveTo((Vector3 Pos, float Yaw, string Name) stop)
    {
        var p = Game.PlayerNode;
        p.GlobalPosition = stop.Pos + Vector3.Up * 0.05f;
        p.Velocity = Vector3.Zero;
        p.SetYaw(stop.Yaw);
    }

    void Save(string name)
    {
        DirAccess.MakeDirRecursiveAbsolute("user://shots");
        var path = $"user://shots/{name}.png";
        GetViewport().GetTexture().GetImage().SavePng(path);
        GD.Print($"[Shots] {ProjectSettings.GlobalizePath(path)}");
    }
}
