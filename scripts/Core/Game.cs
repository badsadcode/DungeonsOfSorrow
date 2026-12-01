using System;
using System.Linq;
using System.Threading.Tasks;
using DungeonsOfSorrow.Enemies;
using DungeonsOfSorrow.Player;
using DungeonsOfSorrow.Rendering;
using DungeonsOfSorrow.UI;
using DungeonsOfSorrow.World;
using Godot;
using NoorLevel;
using Node = Godot.Node;

namespace DungeonsOfSorrow.Core;

/// <summary>
/// The conductor. Sets up the retro screen, the HUD and the atmosphere, asks NoorLevel for a
/// level on a worker thread, builds it, drops in the player and the Sorrows, and handles the
/// global keys (F1 look, F5 new level, Esc mouse).
///
/// Scene layout (built here in code):
///   Game
///   ├─ RetroScreen (low-res + palette post) ─ SubViewport "World" ─ WorldRoot
///   │                                                              ├─ Atmosphere (env + moon)
///   │                                                              ├─ Level (geometry, lights, exit)
///   │                                                              ├─ Player
///   │                                                              └─ Sorrow0..N, effects
///   ├─ Hud (full resolution)
///   └─ ShadowBudget
/// Command line (after --): --seed N  --preset dungeon  --style castle  --profile 0..2  --smoke-test  --shots
/// </summary>
public partial class Game : Node
{
    [Export] public string Preset = "dungeon";
    [Export] public int Seed = 7;
    /// <summary>gothic, castle, egyptian, industrial, bunker, compound, scifi ("" = the preset's own).</summary>
    [Export] public string ArchStyle = "castle";
    [Export(PropertyHint.Range, "0,3,0.1")] public float MonsterDensity = 1f;
    [Export] public int StartProfile = 1;

    static readonly string[] ProfilePaths =
    {
        "res://visual_profiles/1996.tres",
        "res://visual_profiles/remembered.tres",
        "res://visual_profiles/modern.tres",
    };

    public RetroScreen Screen { get; private set; }
    public PlayerController PlayerNode { get; private set; }
    public BuiltLevel Level { get; private set; }
    public int EnemyCount { get; private set; }
    public int Kills { get; private set; }
    public bool Generating { get; private set; }
    public VisualProfile Profile => _profiles[_profileIndex];
    public Hud HudNode => _hud;

    Node3D _worldRoot;
    Atmosphere _atmosphere;
    Hud _hud;
    ShadowBudget _shadows;
    VisualProfile[] _profiles;
    int _profileIndex;

    public override void _Ready()
    {
        InputSetup.EnsureDefaults();
        ParseCommandLine(out bool smokeTest, out bool shots);

        _profiles = LoadProfiles();
        Screen = new RetroScreen();
        AddChild(Screen);
        _worldRoot = new Node3D { Name = "WorldRoot" };
        Screen.Viewport.AddChild(_worldRoot);
        _atmosphere = new Atmosphere();
        _worldRoot.AddChild(_atmosphere);
        _hud = new Hud();
        AddChild(_hud);
        _shadows = new ShadowBudget { Name = "ShadowBudget" };
        AddChild(_shadows);

        ApplyProfile(Mathf.Clamp(StartProfile, 0, _profiles.Length - 1));
        if (smokeTest) AddChild(new SmokeTest { Game = this });
        if (shots) AddChild(new ScreenshotTour { Game = this });
        GenerateLevel(Seed);
    }

    void ParseCommandLine(out bool smokeTest, out bool shots)
    {
        smokeTest = shots = false;
        var args = OS.GetCmdlineUserArgs();
        for (int i = 0; i < args.Length; i++)
        {
            string next = i + 1 < args.Length ? args[i + 1] : "";
            switch (args[i])
            {
                case "--seed": Seed = int.Parse(next); i++; break;
                case "--preset": Preset = next; i++; break;
                case "--style": ArchStyle = next; i++; break;
                case "--profile": StartProfile = int.Parse(next); i++; break;
                case "--smoke-test": smokeTest = true; break;
                case "--shots": shots = true; break;
            }
        }
    }

    VisualProfile[] LoadProfiles()
    {
        var loaded = ProfilePaths.Where(p => ResourceLoader.Exists(p)).Select(p => GD.Load<VisualProfile>(p)).Where(p => p != null).ToArray();
        if (loaded.Length == ProfilePaths.Length) return loaded;
        GD.PushWarning("Visual profiles missing or broken, using built-in presets.");
        return VisualProfile.BuiltInPresets();
    }

    public void ApplyProfile(int index)
    {
        _profileIndex = index;
        var p = _profiles[index];
        VisualProfile.Current = p;
        Screen.ApplyProfile(p);
        _atmosphere.ApplyProfile(p);
        _shadows.MaxShadowed = p.MaxShadowedLights;
        _hud.ShowMessage($"Look: {p.ProfileName}", 1.5f);
        UpdateInfo();
    }

    // ---- levels ----------------------------------------------------------------------------

    public GenConfig MakeConfig(int seed)
    {
        var cfg = Recipes.Compile(Recipes.Presets[Preset], seed);
        // Milestone 0 has no lifts or ladders yet: stairs and stairwells only.
        cfg.ConnectorWeights["lift"] = 0;
        cfg.ConnectorWeights["ladder"] = 0;
        cfg.Torches = true;
        if (!string.IsNullOrEmpty(ArchStyle)) cfg.ArchStyle = ArchStyle;
        return cfg;
    }

    public async void GenerateLevel(int seed)
    {
        if (Generating) return;
        Generating = true;
        _hud.ShowMessage("Descending...", 30f);
        Level level = null;
        for (int attempt = 0; attempt < 5 && level == null; attempt++)
        {
            var cfg = MakeConfig(seed);
            var started = Time.GetTicksMsec();
            try
            {
                level = await Task.Run(() => Generator.Generate(cfg));
                GD.Print($"[Game] {Preset} seed {seed} generated in {Time.GetTicksMsec() - started} ms");
            }
            catch (GenerationException e)
            {
                GD.PushWarning($"[Game] seed {seed} failed ({e.Message}), trying {seed + 1}");
                seed++;
            }
        }
        Generating = false;
        if (level == null) { _hud.ShowMessage("The dungeon refused to exist. Press F5.", 10f); return; }
        Seed = seed;
        BuildLevel(level);
    }

    void BuildLevel(Level data)
    {
        // Clear the previous level (everything in the world except the atmosphere).
        foreach (var child in _worldRoot.GetChildren())
            if (child != _atmosphere) child.QueueFree();

        Level = LevelBuilder.Build(data);
        _worldRoot.AddChild(Level);
        foreach (var exit in Level.GetChildren().OfType<ExitTrigger>())
            exit.PlayerExitedLevel += OnLevelCompleted;

        PlayerNode = new PlayerController { Level = Level };
        _worldRoot.AddChild(PlayerNode);
        PlayerNode.GlobalPosition = Level.PlayerStart + Vector3.Up * 0.05f;
        PlayerNode.SetYaw(Level.PlayerStartYaw);
        PlayerNode.Died += OnPlayerDied;
        _hud.Bind(PlayerNode);

        var enemies = EnemySpawner.Spawn(Level, _worldRoot, PlayerNode, Seed, MonsterDensity);
        EnemyCount = enemies.Count;
        Kills = 0;
        foreach (var e in enemies) e.Died += () => { Kills++; UpdateInfo(); };

        _shadows.Lights = Level.Lights;
        _shadows.Target = PlayerNode;

        Input.MouseMode = Input.MouseModeEnum.Captured;
        _hud.ShowMessage(Kills == 0 ? "Something weeps in the dark." : "", 3f);
        UpdateInfo();
        GD.Print($"[Game] built: {data.Rooms.Count} rooms, {Level.Lights.Count} lights, {EnemyCount} Sorrows, start {Level.PlayerStart}");
    }

    void OnLevelCompleted()
    {
        _hud.ShowMessage($"THE SORROW LIFTS\n{Kills}/{EnemyCount} laid to rest", 3f);
        GetTree().CreateTimer(2.5).Timeout += () => GenerateLevel(Seed + 1);
    }

    void OnPlayerDied()
    {
        _hud.ShowMessage("YOU JOIN THE GRIEVING", 3f);
        GetTree().CreateTimer(3.0).Timeout += () => GenerateLevel(Seed);
    }

    void UpdateInfo() =>
        _hud?.SetInfo($"{Preset} · {ArchStyle} · seed {Seed}\nLook: {Profile.ProfileName}\nSorrows: {Kills}/{EnemyCount}");

    // ---- global input ----------------------------------------------------------------------

    public override void _Input(InputEvent e)
    {
        // Mouse look goes straight to the player (the 3D lives in a SubViewport, so we don't
        // rely on events being forwarded into it).
        if (e is InputEventMouseMotion motion && Input.MouseMode == Input.MouseModeEnum.Captured)
            PlayerNode?.Look(motion.ScreenRelative);
    }

    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed("cycle_visual_profile")) ApplyProfile((_profileIndex + 1) % _profiles.Length);
        if (Input.IsActionJustPressed("new_level")) GenerateLevel(Seed + 1);
        if (Input.IsActionJustPressed("release_mouse")) Input.MouseMode = Input.MouseModeEnum.Visible;
        if (Input.IsActionJustPressed("save_palette"))
        {
            SorrowPalette.ToImage().SavePng("user://sorrow_palette.png");
            _hud.ShowMessage("Palette saved to user://sorrow_palette.png");
        }
        if (Input.MouseMode != Input.MouseModeEnum.Captured && Input.IsActionJustPressed("attack") && !Generating)
            Input.MouseMode = Input.MouseModeEnum.Captured;

        // Underwater wobble when the camera is below the water line.
        if (PlayerNode != null && IsInstanceValid(PlayerNode) && Level != null)
        {
            var cam = PlayerNode.Camera.GlobalPosition;
            var water = Level.WaterSurfaceAt(cam);
            Screen.WarpAmount = water.HasValue && cam.Y < water.Value ? 1f : 0f;
        }
    }
}
