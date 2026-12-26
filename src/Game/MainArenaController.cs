using Godot;
using AstraShesha.Core;

namespace AstraShesha.Game;

public enum GameMode
{
    Title,
    IntroDialogue,
    Combat,
    ChoiceDialogue,
    PostChoiceReply,
    Ending
}

/// <summary>
/// Polished, smooth playable 3D + HD-2D game controller for ASTRA-SHESHA: The Unrecalled.
/// Features Title + Chapter Select, Typewriter Dialogue, Fade Transitions, Pause/Mute,
/// Dash cooldown + i-frame trail, Boss chant telegraph rings, Floating damage numbers,
/// Hit-flash + hit-stop + camera shake, Tanpura drone + reactive SFX, authentic chapter
/// boss rules (Agneyastra/Varunastra, Nagastra+Ghanta+Pasha, Narayanastra Surrender X,
/// Raktabija cloning, Brahmastra clash Samhara R, Acharya debate), and all 3 Endings.
/// </summary>
public partial class MainArenaController : Node3D
{
    [Export] public float MoveSpeed { get; set; } = 9.5f;
    [Export] public float DashSpeed { get; set; } = 24.0f;

    private sealed class ActiveProjectile
    {
        public Node3D Node = null!;
        public Vector3 Velocity;
        public bool FromPlayer;
        public string AstraId = "";
        public double Damage;
        public double Life;
        public bool IsHomingChakra;
    }

    private sealed class ExpandingRing
    {
        public MeshInstance3D Mesh = null!;
        public float Age;
        public float Duration;
        public float MaxRadius;
    }

    private sealed class FloatingText
    {
        public Label Label = null!;
        public Vector3 WorldPos;
        public float Age;
        public float Duration;
        public float RiseSpeed;
    }

    private AstraRegistry _registry = null!;
    private List<ChapterDef> _chapters = new();
    private InputRingBuffer _ringBuffer = null!;
    private MantraTrie _trie = null!;
    private EventBus _bus = null!;
    private PlayerHsm _hsm = null!;
    private NarayanastraSystem _narayanastra = null!;
    private WorldStabilitySystem _stability = null!;
    private BossUtilityAi _bossAi = null!;
    private AyudhaController _ayudhas = null!;
    private StoryState _story = null!;
    private SoundSynth _sfx = null!;
    private GameUiRefs _ui = null!;

    private WorldEnvironment _worldEnv = null!;
    private DirectionalLight3D _sunLight = null!;
    private Camera3D _camera = null!;
    private MeshInstance3D _ground = null!;
    private Node3D _envRoot = null!;
    private Node3D _fxRoot = null!;
    private Node3D _playerRoot = null!;
    private Node3D _maitreyiRoot = null!;
    private Node3D _bossRoot = null!;
    private Node3D? _activeWeaponVisual;
    private readonly List<Node3D> _clones = new();
    private readonly List<ActiveProjectile> _projectiles = new();
    private readonly List<ExpandingRing> _rings = new();
    private readonly List<FloatingText> _floats = new();

    // Narayanastra MultiMesh golden arrow storm
    private MultiMeshInstance3D? _arrowStorm;
    private readonly List<Vector3> _stormPos = new();
    private readonly List<Vector3> _stormVel = new();
    private double _surrenderElapsed;

    private GameMode _mode = GameMode.Title;
    private int _chapterIdx;
    private int _dialogueIdx;
    private bool _ledgerOpen;
    private bool _paused;
    private double _clockSeconds;
    private double _hitStopTimer;
    private float _shakeIntensity;
    private double _toastTimer;
    private double _timeSlowTimer;
    private double _dashCooldown;
    private const double DashCooldownMax = 0.65;
    private double _surrenderRecoverTimer;
    private double _bossHitFlash;
    private double _playerHitFlash;
    private double _cloneDamageCooldown;
    private double _telegraphPulseTimer;

    // Typewriter dialogue state
    private string _fullDialogueText = "";
    private float _typewriterChars;
    private const float TypewriterSpeed = 52.0f;

    // Smooth fade transition curtain
    private float _fadeAlpha;

    private double _playerHp = 100.0;
    private double _tapasya = 100.0;
    private double _bossHp = 120.0;
    private double _bossAttackTimer = 1.6;
    private bool _bossChanting;
    private double _bossChantTimer;
    private double _bossChantDuration = 1.7;
    private double _bossBoundTimer;
    private bool _bossCauterized;
    private string _bossLastFiredAstraId = "";
    private string? _playerLastAstraId;
    private AstraDefinition? _armedAstra;
    private Vector3 _playerVel = Vector3.Zero;
    private Vector2 _demoMoveDir = Vector2.Zero;
    private bool _showcaseActive;
    private bool _chapterChoiceDone;
    private int _acharyaDebatePhase;
    private readonly Random _rng = new(108);

    public override void _Ready()
    {
        _registry = AstraRegistry.LoadFromFile(ProjectSettings.GlobalizePath("res://data/astra_registry.json"));
        _chapters = ChapterLoader.LoadFromFile(ProjectSettings.GlobalizePath("res://data/chapters.json"));
        _ringBuffer = new InputRingBuffer(capacity: 8, windowSeconds: _registry.MantraWindowSeconds);
        _trie = MantraTrie.FromRegistry(_registry);
        _bus = new EventBus();
        _hsm = new PlayerHsm(_bus);
        _narayanastra = new NarayanastraSystem(baseDamage: 6.0, dampingLambda: 3.4);
        _stability = new WorldStabilitySystem(0.0045, _bus);
        _bossAi = new BossUtilityAi(_registry);
        _ayudhas = new AyudhaController(_registry, _bus, startWithAllAwakened: false);
        _story = new StoryState();

        _sfx = new SoundSynth();
        AddChild(_sfx);

        _worldEnv = GetNode<WorldEnvironment>("WorldEnvironment");
        _sunLight = GetNode<DirectionalLight3D>("SunLight");
        _camera = GetNode<Camera3D>("Camera3D");
        _ground = GetNode<MeshInstance3D>("ArenaGround");

        // Remove legacy scaffold placeholders from main.tscn
        GetNodeOrNull("Player")?.QueueFree();
        GetNodeOrNull("DivyastraOrb")?.QueueFree();

        _envRoot = new Node3D { Name = "EnvRoot" };
        AddChild(_envRoot);
        _fxRoot = new Node3D { Name = "FxRoot" };
        AddChild(_fxRoot);

        // Build Svaran & Maitreyi characters (uses HQ 3D GLB when present, otherwise HD-2D Sprite3D)
        _playerRoot = LoadCharacter("res://assets/models/characters/svaran.glb", new Vector3(0, 0, 5.5f));
        _playerRoot.Name = "Svaran";
        AddChild(_playerRoot);
        AttachPlayerWeapon();

        _maitreyiRoot = LoadCharacter("res://assets/models/characters/maitreyi.glb", new Vector3(-2.6f, 0, 6.2f));
        _maitreyiRoot.Name = "Maitreyi";
        AddChild(_maitreyiRoot);

        _bossRoot = new Node3D { Name = "BossRoot" };
        AddChild(_bossRoot);

        var hudLayer = GetNode<CanvasLayer>("HUD");
        foreach (Node c in hudLayer.GetChildren()) c.QueueFree();

        var logoTex = GD.Load<Texture2D>("res://assets/branding/astra-shesha-logo-brahmastra.svg");
        _ui = GameUiBuilder.Build(
            hudLayer, logoTex, _chapters,
            onPlay: () => { _sfx.PlayUiClick(); StartChapter(0); },
            onSelectChapter: idx => { _sfx.PlayUiClick(); StartChapter(idx); },
            onToggleLedger: () => { _sfx.PlayUiClick(); ToggleLedger(); },
            onToggleMute: ToggleMute,
            onTogglePause: TogglePause,
            onRestartChapter: () => { _sfx.PlayUiClick(); SetPaused(false); StartChapter(_chapterIdx); },
            onNextDialogue: AdvanceDialogueOrSkipTypewriter,
            onChoiceA: () => { _sfx.PlayUiClick(); ResolveChapterChoice(_chapters[_chapterIdx].ChoiceA, seizedPashupata: false); },
            onChoiceB: () => { _sfx.PlayUiClick(); ResolveChapterChoice(_chapters[_chapterIdx].ChoiceB, seizedPashupata: _chapterIdx == 5); },
            onRestart: () => { _sfx.PlayUiClick(); RestartGame(); }
        );

        BuildEnvironmentForChapter(_chapters[0]);
        MountBossModel(_chapters[0].BossModel);
        SetupNarayanastraStorm();
        ShowTitle();

        var uArgs = OS.GetCmdlineUserArgs();
        if (uArgs.Contains("--verify-shots"))
        {
            RunVerifyShots();
        }
        else if (uArgs.Contains("--record-showcase"))
        {
            RunFullShowcase();
        }
    }

    private async void RunVerifyShots()
    {
        string outDir = ProjectSettings.GlobalizePath("res://assets/renders/live");
        DirAccess.MakeDirRecursiveAbsolute(outDir);
        await ToSignal(GetTree().CreateTimer(0.55), SceneTreeTimer.SignalName.Timeout);
        GetViewport().GetTexture().GetImage().SavePng($"{outDir}/title.png");

        // Dialogue sample (Prologue intro)
        StartChapter(0);
        _fadeAlpha = 0f;
        _typewriterChars = 9999f;
        _ui.DialogueText.Text = _fullDialogueText;
        await ToSignal(GetTree().CreateTimer(0.35), SceneTreeTimer.SignalName.Timeout);
        GetViewport().GetTexture().GetImage().SavePng($"{outDir}/dialogue_prologue.png");

        foreach (int chIdx in new[] { 0, 1, 2, 3, 4, 5 })
        {
            StartChapter(chIdx);
            _fadeAlpha = 0f;
            _ui.DialoguePanel.Visible = false;
            SetStoryBackdrop(null, false);
            _mode = GameMode.Combat;
            _camera.Position = new Vector3(0, 5.1f, 15.2f);
            _camera.LookAt(new Vector3(0, 2.0f, -2.5f), Vector3.Up);
            await ToSignal(GetTree().CreateTimer(0.45), SceneTreeTimer.SignalName.Timeout);
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/combat_{_chapters[chIdx].Id}.png");
        }

        // Pause menu sample over combat
        StartChapter(0);
        _fadeAlpha = 0f;
        _ui.DialoguePanel.Visible = false;
        SetStoryBackdrop(null, false);
        _mode = GameMode.Combat;
        _camera.Position = new Vector3(0, 5.1f, 15.2f);
        _camera.LookAt(new Vector3(0, 2.0f, -2.5f), Vector3.Up);
        SetPaused(true);
        await ToSignal(GetTree().CreateTimer(0.25), SceneTreeTimer.SignalName.Timeout);
        GetViewport().GetTexture().GetImage().SavePng($"{outDir}/pause_menu.png");

        GetTree().Quit();
    }

    private void SelectAyudhaById(string id)
    {
        for (int i = 0; i < _registry.Ayudhas.Count; i++)
        {
            if (_ayudhas.Active.Id == id) break;
            _ayudhas.Next();
        }
        AttachPlayerWeapon();
        UpdateHud();
    }

    private Task WaitSec(double sec) => WaitSecAsync(sec);
    private async Task WaitSecAsync(double sec)
    {
        await ToSignal(GetTree().CreateTimer(sec), SceneTreeTimer.SignalName.Timeout);
    }

    private void EnterCombatImmediate()
    {
        _ui.DialoguePanel.Visible = false;
        SetStoryBackdrop(null, false);
        _mode = GameMode.Combat;
        TriggerFade(0.45f);
    }

    private async void RunFullShowcase()
    {
        _showcaseActive = true;
        // 0. Title Screen + Chapter Select (~3.6s)
        await WaitSec(2.0);
        _ui.ChapterSelectPanel.Visible = true;
        _sfx.PlayUiClick();
        await WaitSec(1.7);
        _ui.ChapterSelectPanel.Visible = false;

        // 1. PROLOGUE: The Glass River (3D Trio + Dialogue + Varunastra Counter + Choice) (~8.5s)
        StartChapter(0);
        await WaitSec(1.9);
        AdvanceDialogueOrSkipTypewriter();
        await WaitSec(0.5);
        AdvanceDialogueOrSkipTypewriter();
        await WaitSec(1.3);
        EnterCombatImmediate();
        _demoMoveDir = new Vector2(0.7f, 0.0f);
        await WaitSec(0.7);
        PushSyllable(2); await WaitSec(0.25); PushSyllable(2); await WaitSec(0.25);
        TryCastArmedAstra(); // Varunastra COUNTER vs Agneyastra!
        _demoMoveDir = new Vector2(-0.7f, -0.25f);
        await WaitSec(1.3);
        TryDash();
        await WaitSec(0.5);
        PushSyllable(2); await WaitSec(0.25); PushSyllable(2); await WaitSec(0.22);
        TryCastArmedAstra();
        await WaitSec(0.9);
        _demoMoveDir = Vector2.Zero;
        TriggerBossVictory();
        await WaitSec(1.8);
        ResolveChapterChoice(_chapters[0].ChoiceA, seizedPashupata: false);
        await WaitSec(1.4);

        // 2. CHAPTER 1: Flooded Stepwell — Queen Vasuki (Ghanta + Pasha + Garudastra) (~8.0s)
        StartChapter(1);
        await WaitSec(1.7);
        EnterCombatImmediate();
        _demoMoveDir = new Vector2(-0.6f, 0.0f);
        _bossChanting = true; _bossChantDuration = 1.8; _bossChantTimer = 1.8; _telegraphPulseTimer = 0; _sfx.PlayChant();
        await WaitSec(0.95);
        SelectAyudhaById("ghanta");
        TriggerActiveAyudha(); // SHATTERED!
        _demoMoveDir = new Vector2(0.6f, -0.2f);
        await WaitSec(1.0);
        SelectAyudhaById("pasha");
        TriggerActiveAyudha(); // BOUND!
        await WaitSec(0.9);
        PushSyllable(3); await WaitSec(0.22); PushSyllable(1); await WaitSec(0.22);
        TryCastArmedAstra(); // Garudastra vs Nagastra COUNTER!
        await WaitSec(1.5);
        _demoMoveDir = Vector2.Zero;

        // 3. CHAPTER 2: Iron General's Last Arrow — Senapati Rudra (Narayanastra + Surrender X!) (~8.0s)
        StartChapter(2);
        await WaitSec(1.7);
        EnterCombatImmediate();
        _demoMoveDir = new Vector2(0.75f, 0.0f);
        await WaitSec(1.1);
        PushSyllable(1); await WaitSec(0.2); PushSyllable(1); await WaitSec(0.2);
        TryCastArmedAstra(); // Escalates golden arrow storm!
        _demoMoveDir = new Vector2(-0.8f, 0.1f);
        await WaitSec(1.2);
        TryDash();
        await WaitSec(0.6);
        _demoMoveDir = Vector2.Zero;
        TriggerSurrenderBow(); // Dissolves 64+ golden arrows into starlight!
        await WaitSec(2.4);

        // 4. CHAPTER 3: Crimson Mirror — Kala-Varta (Raktabija Clones + Agni's Shakti!) (~8.2s)
        StartChapter(3);
        await WaitSec(1.6);
        EnterCombatImmediate();
        _demoMoveDir = new Vector2(-0.55f, 0.0f);
        PushSyllable(1); await WaitSec(0.2); PushSyllable(1); await WaitSec(0.2);
        TryCastArmedAstra(); // Spawns Raktabija clone!
        await WaitSec(1.2);
        PushSyllable(2); await WaitSec(0.2); PushSyllable(1); await WaitSec(0.2);
        TryCastArmedAstra(); // Second clone chasing Svaran!
        _demoMoveDir = new Vector2(0.7f, 0.1f);
        await WaitSec(1.5);
        SelectAyudhaById("agni_shakti");
        TriggerActiveAyudha(); // CAUTERIZED! Incinerates all clones!
        await WaitSec(1.6);
        _demoMoveDir = Vector2.Zero;

        // 5. CHAPTER 4: Immortal Outcast — Brahmastra vs Brahmashirsha + Sudarshana + Samhara [R] (~8.0s)
        StartChapter(4);
        await WaitSec(1.6);
        EnterCombatImmediate();
        _demoMoveDir = new Vector2(0.65f, 0.0f);
        SelectAyudhaById("sudarshana_chakra");
        TriggerActiveAyudha(); // Homing golden spinning disc!
        await WaitSec(0.9);
        PushSyllable(1); await WaitSec(0.2); PushSyllable(3); await WaitSec(0.2); PushSyllable(1); await WaitSec(0.2);
        TryCastArmedAstra(); // Brahmastra!
        _demoMoveDir = new Vector2(-0.6f, 0.0f);
        await WaitSec(1.3);
        TriggerSamharaRecall(); // Collapses both Mahastras!
        await WaitSec(2.1);
        _demoMoveDir = Vector2.Zero;

        // 6. CHAPTER 5: Twilight of Yugas — Acharya Dirghatamas Debate + Ledger + Pause Menu (~10.5s)
        StartChapter(5);
        await WaitSec(1.6);
        EnterCombatImmediate();
        _demoMoveDir = new Vector2(-0.55f, 0.0f);
        SelectAyudhaById("trishula");
        TriggerActiveAyudha();
        await WaitSec(0.9);
        // Trigger phase 1 debate line (~68% HP)
        DamageBoss(_bossHp - _chapters[5].BossMaxHp * 0.64, "DEBATE! -130", new Color("#F4B942"), 0.05);
        _demoMoveDir = new Vector2(0.6f, 0.0f);
        await WaitSec(1.8);
        // Showcase Tamra-Patra Ledger [Tab]
        ToggleLedger();
        await WaitSec(1.7);
        ToggleLedger();
        await WaitSec(0.5);
        // Showcase Pause Menu [Esc]
        SetPaused(true);
        await WaitSec(1.5);
        SetPaused(false);
        await WaitSec(0.4);
        // Trigger phase 2 debate line (~34% HP)
        DamageBoss(_bossHp - _chapters[5].BossMaxHp * 0.30, "SHUNYA! -125", new Color("#8FC4C9"), 0.05);
        await WaitSec(1.6);
        _demoMoveDir = Vector2.Zero;

        // 7. ALL THREE ENDINGS SHOWCASE (~8.5s)
        // Ending I: Maha-Samhara
        _story = new StoryState();
        _story.RecordDharmaChoice(8);
        _story.SyncShaktiAwakened(6);
        ShowEnding(seizedPashupata: false, choseRestraint: false);
        await WaitSec(2.5);

        // Ending II: Warden of Ash
        _story = new StoryState();
        _story.RecordAstraCast(_registry.GetAstra("pashupatastra")!, againstWeakerFoe: true);
        ShowEnding(seizedPashupata: true, choseRestraint: false);
        await WaitSec(2.5);

        // Ending III: The Shunya / Devi's Grace (Secret True Ending with crimson lotus petals!)
        _story = new StoryState();
        _story.RecordDharmaChoice(12);
        _story.SyncShaktiAwakened(7);
        ShowEnding(seizedPashupata: false, choseRestraint: true);
        await WaitSec(3.5);

        _showcaseActive = false;
        GetTree().Quit();
    }

    private void TriggerFade(float strength = 0.85f)
    {
        _fadeAlpha = Mathf.Max(_fadeAlpha, strength);
    }

    private void ToggleMute()
    {
        _sfx.ToggleMute();
        string chip = _sfx.IsMuted ? "M · MUTED" : "M · SFX";
        string pauseTxt = _sfx.IsMuted ? "🔇  AUDIO: OFF [M]" : "🔊  AUDIO: ON [M]";
        _ui.MuteBtn.Text = chip;
        _ui.PauseMuteBtn.Text = pauseTxt;
        if (!_sfx.IsMuted) _sfx.PlayUiClick();
    }

    private void SetPaused(bool paused)
    {
        _paused = paused;
        _ui.PausePanel.Visible = paused;
    }

    private void TogglePause()
    {
        if (_mode is GameMode.Title or GameMode.Ending) return;
        if (_ledgerOpen)
        {
            _ledgerOpen = false;
            _ui.LedgerPanel.Visible = false;
            return;
        }
        _sfx.PlayUiClick();
        SetPaused(!_paused);
    }

    private Node3D LoadCharacter(string resPath, Vector3 pos)
    {
        var holder = new Node3D { Position = pos };
        string baseName = Path.GetFileNameWithoutExtension(resPath);
        string hqGlb = $"res://assets/models/characters/{baseName}_hq.glb";
        string spritePath = $"res://assets/sprites/{baseName}.png";

        // Soft feathered ground contact shadow quad
        var shadowMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(0.05f, 0.03f, 0.05f, 0.72f),
            AlbedoTexture = ResourceLoader.Exists("res://assets/textures/contact_shadow.png")
                ? GD.Load<Texture2D>("res://assets/textures/contact_shadow.png")
                : null
        };
        var shadow = new MeshInstance3D
        {
            Position = new Vector3(0, 0.025f, 0),
            Rotation = new Vector3(-Mathf.Pi * 0.5f, 0, 0),
            Mesh = new QuadMesh { Size = new Vector2(2.35f, 1.55f) },
            MaterialOverride = shadowMat
        };
        holder.AddChild(shadow);

        if (ResourceLoader.Exists(hqGlb))
        {
            var inst = (Node3D)GD.Load<PackedScene>(hqGlb).Instantiate();
            inst.Name = "Mesh3D";
            inst.Scale = Vector3.One;
            holder.AddChild(inst);
            return holder;
        }

        if (ResourceLoader.Exists(spritePath))
        {
            var tex = GD.Load<Texture2D>(spritePath);
            float targetH = baseName is "senapati_rudra" or "king_kalinga" or "acharya_dirghatamas" or "bleeding_outcast" ? 3.25f
                : baseName is "queen_vasuki" or "kala_varta" ? 3.05f : 2.65f;
            float pixelSize = targetH / Math.Max(1.0f, tex.GetHeight());
            var spr = new Sprite3D
            {
                Name = "Sprite",
                Texture = tex,
                PixelSize = pixelSize,
                Billboard = BaseMaterial3D.BillboardModeEnum.FixedY,
                AlphaCut = SpriteBase3D.AlphaCutMode.Discard,
                Shaded = false,
                Modulate = new Color(0.96f, 0.93f, 0.90f, 1.0f),
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
                Position = new Vector3(0, targetH * 0.5f, 0)
            };
            holder.AddChild(spr);
            return holder;
        }

        if (ResourceLoader.Exists(resPath))
        {
            var packed = GD.Load<PackedScene>(resPath);
            var inst = packed.Instantiate();
            VfxFactory.ApplyToonMaterialRecursive(inst);
            holder.AddChild(inst);
        }
        else
        {
            holder.AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.45f, Height = 1.8f } });
        }
        return holder;
    }

    private void AttachPlayerWeapon()
    {
        _activeWeaponVisual?.QueueFree();
        var col = new Color(_ayudhas.Active.ColorHex);
        var holder = new Node3D { Position = new Vector3(0.62f, 1.28f, -0.15f) };
        var orb = VfxFactory.CreateAuraOrb(col, 0.13f);
        holder.AddChild(orb);
        var ring = VfxFactory.CreateShockwaveRing(col, 0.18f, 0.22f);
        ring.Rotation = new Vector3(Mathf.Pi * 0.35f, 0, 0);
        holder.AddChild(ring);
        _playerRoot.AddChild(holder);
        _activeWeaponVisual = holder;
    }

    private void SetStoryBackdrop(string? resPath, bool visible)
    {
        if (!visible || string.IsNullOrEmpty(resPath) || !ResourceLoader.Exists(resPath))
        {
            _ui.StoryBackdrop.Visible = false;
            _ui.StoryDim.Visible = false;
            return;
        }
        _ui.StoryBackdrop.Texture = GD.Load<Texture2D>(resPath);
        _ui.StoryBackdrop.Visible = true;
        _ui.StoryDim.Visible = true;
    }

    private void ShowTitle()
    {
        _mode = GameMode.Title;
        SetPaused(false);
        _ledgerOpen = false;
        _ui.TitlePanel.Visible = true;
        SetStoryBackdrop("res://assets/concepts/svaran_maitreyi.jpg", true);
        _ui.ChapterSelectPanel.Visible = false;
        _ui.HudPanel.Visible = false;
        _ui.DialoguePanel.Visible = false;
        _ui.LedgerPanel.Visible = false;
        _ui.EndingPanel.Visible = false;
        ClearFloatingText();
        TriggerFade(0.55f);
    }

    private void RestartGame()
    {
        _story = new StoryState();
        _ayudhas = new AyudhaController(_registry, _bus, startWithAllAwakened: false);
        _tapasya = 100.0;
        _story.SyncShaktiAwakened(_ayudhas.AwakenedCount);

        _playerHp = 100.0;
        _stability.Recover(100.0);
        ClearTransientEntities();
        ShowTitle();
    }

    private void StartChapter(int index)
    {
        _chapterIdx = Mathf.Clamp(index, 0, _chapters.Count - 1);
        var ch = _chapters[_chapterIdx];
        _chapterChoiceDone = false;
        _acharyaDebatePhase = 0;
        SetPaused(false);
        _ledgerOpen = false;
        _ui.LedgerPanel.Visible = false;

        // Ensure story progression grants prior Ayudhas when jumping via Chapter Select
        foreach (string aid in ch.AwakensAyudhas)
        {
            if (!_ayudhas.IsAwakened(aid))
            {
                _ayudhas.Awaken(aid);
                _story.RecordShaktiAwakened();
            }
        }
        if (index > 0)
        {
            for (int p = 0; p < index; p++)
            {
                foreach (string aid in _chapters[p].AwakensAyudhas)
                {
                    if (!_ayudhas.IsAwakened(aid))
                    {
                        _ayudhas.Awaken(aid);
                        _story.RecordShaktiAwakened();
                    }
                }
            }
        }

        _playerHp = 100.0;
        _tapasya = 100.0;
        _bossHp = ch.BossMaxHp;
        _bossChanting = false;
        _bossChantTimer = 0;
        _bossBoundTimer = 0;
        _bossCauterized = false;
        _bossLastFiredAstraId = ch.Loadout.Length > 0 ? ch.Loadout[0] : "";
        _bossAttackTimer = 1.65;
        _dashCooldown = 0;
        _surrenderRecoverTimer = 0;
        _bossHitFlash = 0;
        _playerHitFlash = 0;
        _playerVel = Vector3.Zero;
        _playerRoot.Position = new Vector3(0, 0, 5.8f);
        _playerRoot.Rotation = Vector3.Zero;
        _hsm.TryTransition(PlayerState.Idle);
        _ringBuffer.Clear();
        _armedAstra = null;
        _narayanastra.Reset();
        _surrenderElapsed = 0;
        _stability.Recover(100.0);
        ClearTransientEntities();
        ClearFloatingText();

        BuildEnvironmentForChapter(ch);
        MountBossModel(ch.BossModel);
        AttachPlayerWeapon();

        if (ch.Mechanic == "narayanastra_surrender")
        {
            _narayanastra.Activate();
            SpawnNarayanastraWave(64);
        }

        _dialogueIdx = 0;
        _mode = GameMode.IntroDialogue;
        _ui.TitlePanel.Visible = false;
        _ui.HudPanel.Visible = true;
        _ui.DialoguePanel.Visible = true;
        SetStoryBackdrop($"res://assets/concepts/{ch.Id}.jpg", true);
        _ui.DialogueNextBtn.Visible = true;
        _ui.ChoiceBox.Visible = false;
        _ui.EndingPanel.Visible = false;
        TriggerFade(0.85f);
        ShowCurrentDialogueLine();
        UpdateHud();
    }

    private void ClearFloatingText()
    {
        foreach (var f in _floats) f.Label.QueueFree();
        _floats.Clear();
    }

    private void ClearTransientEntities()
    {
        foreach (var p in _projectiles) p.Node.QueueFree();
        _projectiles.Clear();
        foreach (var c in _clones) c.QueueFree();
        _clones.Clear();
        foreach (var r in _rings) r.Mesh.QueueFree();
        _rings.Clear();
        _stormPos.Clear();
        _stormVel.Clear();
        if (_arrowStorm?.Multimesh is not null) _arrowStorm.Multimesh.VisibleInstanceCount = 0;
    }

    private void BuildEnvironmentForChapter(ChapterDef ch)
    {
        foreach (Node c in _envRoot.GetChildren()) c.QueueFree();

        var env = _worldEnv.Environment;
        env.BackgroundColor = new Color(ch.SkyColor);
        env.VolumetricFogAlbedo = new Color(ch.FogColor);
        env.VolumetricFogDensity = ch.Mechanic == "shapeshift_naga" ? 0.014f : 0.008f;
        env.GlowEnabled = true;
        env.GlowHdrThreshold = 1.0f;
        env.TonemapMode = Godot.Environment.ToneMapper.Aces;

        _sunLight.LightColor = new Color(ch.SunColor);

        if (_ground.GetSurfaceOverrideMaterial(0) is StandardMaterial3D gm)
        {
            gm.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.Burley;
            gm.SpecularMode = BaseMaterial3D.SpecularModeEnum.SchlickGgx;
            gm.AlbedoColor = new Color(ch.GroundColor).Lightened(0.28f);
            if (ResourceLoader.Exists("res://assets/textures/mandala_stone_albedo.png"))
                gm.AlbedoTexture = GD.Load<Texture2D>("res://assets/textures/mandala_stone_albedo.png");
            if (ResourceLoader.Exists("res://assets/textures/mandala_stone_rough.png"))
                gm.RoughnessTexture = GD.Load<Texture2D>("res://assets/textures/mandala_stone_rough.png");
            gm.Metallic = ch.Mechanic == "shapeshift_naga" ? 0.35f : 0.08f;
            gm.Roughness = ch.Mechanic == "shapeshift_naga" ? 0.38f : 0.88f;
        }

        // Scenic painted horizon backdrop matching the chapter story art
        string bgArt = $"res://assets/concepts/{ch.Id}.jpg";
        if (ResourceLoader.Exists(bgArt))
        {
            var skyPanel = new MeshInstance3D
            {
                Position = new Vector3(0, 8.2f, -18.0f),
                Mesh = new QuadMesh { Size = new Vector2(54.0f, 30.0f) },
                MaterialOverride = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    AlbedoTexture = GD.Load<Texture2D>(bgArt),
                    AlbedoColor = new Color(0.95f, 0.91f, 0.88f, 1.0f)
                }
            };
            _envRoot.AddChild(skyPanel);
        }

        // Atmospheric drifting embers / petals / mist motes matching chapter mood
        var moteColor = ch.Mechanic switch
        {
            "shapeshift_naga" => new Color("#6FD3C1"),
            "narayanastra_surrender" => new Color("#F4B942"),
            "mahastra_clash" => new Color("#FFE6B3"),
            "raktabija_clone" => new Color("#E05A47"),
            "pashupatastra_debate" => new Color("#F4B942"),
            _ => new Color("#E8925A")
        };
        var motes = VfxFactory.CreateAmbientPetals(moteColor, 85);
        motes.Position = new Vector3(0, 6.2f, -1.5f);
        _envRoot.AddChild(motes);

        // Warm atmospheric focal lights (no blocky geometry obscuring painted scenes)
        if (ch.Mechanic == "glass_river")
        {
            var fireGlow = VfxFactory.CreateAuraOrb(new Color("#C85A2B"), 0.35f);
            fireGlow.Position = new Vector3(5.2f, 0.9f, -2.5f);
            _envRoot.AddChild(fireGlow);
        }
        else if (ch.Mechanic == "pashupatastra_debate")
        {
            var dyingStar = VfxFactory.CreateAuraOrb(new Color("#A81E2C"), 0.72f);
            dyingStar.Position = new Vector3(0, 5.2f, -8.5f);
            _envRoot.AddChild(dyingStar);
        }
        else if (ch.Mechanic == "mahastra_clash")
        {
            var clashOrb = VfxFactory.CreateAuraOrb(new Color("#FFF6E5"), 0.65f);
            clashOrb.Position = new Vector3(0, 3.8f, -2.5f);
            _envRoot.AddChild(clashOrb);
        }
    }

    private void MountBossModel(string modelPath)
    {
        foreach (Node c in _bossRoot.GetChildren()) c.QueueFree();
        _bossRoot.Position = new Vector3(0, 0, -5.5f);
        _bossRoot.Rotation = Vector3.Zero;
        var visual = LoadCharacter(modelPath, Vector3.Zero);
        _bossRoot.AddChild(visual);
        var aura = VfxFactory.CreateAuraOrb(new Color(_chapters[_chapterIdx].FogColor), 0.25f);
        aura.Position = new Vector3(0.95f, 1.85f, -0.25f);
        _bossRoot.AddChild(aura);
    }

    private void SetupNarayanastraStorm()
    {
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            InstanceCount = 240,
            VisibleInstanceCount = 0
        };
        var shaft = new CylinderMesh { TopRadius = 0.01f, BottomRadius = 0.045f, Height = 1.25f };
        shaft.Material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = new Color("#F4B942"),
            EmissionEnabled = true,
            Emission = new Color("#F4B942"),
            EmissionEnergyMultiplier = 2.6f
        };
        mm.Mesh = shaft;
        _arrowStorm = new MultiMeshInstance3D { Multimesh = mm };
        AddChild(_arrowStorm);
    }

    private void SpawnNarayanastraWave(int count)
    {
        int toAdd = Math.Min(count, 240 - _stormPos.Count);
        for (int i = 0; i < toAdd; i++)
        {
            float ang = (float)_rng.NextDouble() * Mathf.Tau;
            float rad = 6f + (float)_rng.NextDouble() * 8f;
            var pos = new Vector3(Mathf.Cos(ang) * rad, 3.5f + (float)_rng.NextDouble() * 6f, Mathf.Sin(ang) * rad - 2f);
            var dir = (_playerRoot.Position + new Vector3(0, 1.0f, 0) - pos).Normalized();
            _stormPos.Add(pos);
            _stormVel.Add(dir * (5.5f + (float)_rng.NextDouble() * 3.0f));
        }
    }

    private void SetDialogueLine(string speaker, string text)
    {
        _ui.DialogueSpeaker.Text = speaker;
        _fullDialogueText = text;
        _typewriterChars = 0f;
        _ui.DialogueText.Text = "";
    }

    private void ShowCurrentDialogueLine()
    {
        var ch = _chapters[_chapterIdx];
        if (_dialogueIdx < ch.IntroLines.Count)
        {
            var line = ch.IntroLines[_dialogueIdx];
            SetDialogueLine(line.Speaker, line.Text);
        }
    }

    private void AdvanceDialogueOrSkipTypewriter()
    {
        if (_mode is not (GameMode.IntroDialogue or GameMode.PostChoiceReply or GameMode.ChoiceDialogue))
            return;

        // First press reveals the full line instantly; second press advances
        if (_typewriterChars < _fullDialogueText.Length - 1)
        {
            _typewriterChars = _fullDialogueText.Length;
            _ui.DialogueText.Text = _fullDialogueText;
            return;
        }
        if (_mode == GameMode.ChoiceDialogue) return;

        _sfx.PlayUiClick();
        var ch = _chapters[_chapterIdx];
        if (_mode == GameMode.IntroDialogue)
        {
            _dialogueIdx++;
            if (_dialogueIdx < ch.IntroLines.Count)
            {
                ShowCurrentDialogueLine();
            }
            else
            {
                _ui.DialoguePanel.Visible = false;
                SetStoryBackdrop(null, false);
                _mode = GameMode.Combat;
                TriggerFade(0.55f);
                ShowToast(ch.RecommendedHint, 4.5);
            }
        }
        else if (_mode == GameMode.PostChoiceReply)
        {
            _ui.DialoguePanel.Visible = false;
            if (_chapterIdx < _chapters.Count - 1)
                StartChapter(_chapterIdx + 1);
            else
                ShowEnding(seizedPashupata: false, choseRestraint: true);
        }
    }

    private void TriggerBossVictory()
    {
        if (_chapterChoiceDone) return;
        _chapterChoiceDone = true;
        var ch = _chapters[_chapterIdx];
        _sfx.PlayVictory();
        SpawnBurst(_bossRoot.Position + Vector3.Up * 1.4f, new Color("#F4B942"), 55, 8.5f);
        SpawnShockwave(_bossRoot.Position + Vector3.Up * 0.4f, new Color("#FFF6E5"), 9.5f, 0.7f);
        SpawnFloatingText(_bossRoot.Position + Vector3.Up * 2.8f, "VICTORY!", new Color("#F4B942"), 28);
        _hitStopTimer = 0.09;
        TriggerFade(0.45f);
        _mode = GameMode.ChoiceDialogue;
        _ui.DialoguePanel.Visible = true;
        SetStoryBackdrop($"res://assets/concepts/{ch.Id}.jpg", true);
        _ui.DialogueNextBtn.Visible = false;
        _ui.ChoiceBox.Visible = true;
        SetDialogueLine(ch.Title, ch.ChoicePrompt);
        _ui.ChoiceABtn.Text = ch.ChoiceA.Label;
        _ui.ChoiceBBtn.Text = ch.ChoiceB.Label;
    }

    private void ResolveChapterChoice(StoryChoice choice, bool seizedPashupata)
    {
        _story.RecordDharmaChoice(choice.Dharma);
        if (choice.Adharma > 0)
        {
            for (int i = 0; i < choice.Adharma; i++)
                _story.RecordAstraCast(_registry.GetAstra("pashupatastra")!, againstWeakerFoe: true);
        }
        _tapasya = Math.Min(100.0, _tapasya + choice.Tapasya);

        if (_chapterIdx == _chapters.Count - 1)
        {
            _ui.DialoguePanel.Visible = false;
            ShowEnding(seizedPashupata, choseRestraint: !seizedPashupata);
            return;
        }

        _mode = GameMode.PostChoiceReply;
        _ui.ChoiceBox.Visible = false;
        _ui.DialogueNextBtn.Visible = true;
        SetDialogueLine("CHRONICLE", choice.Reply);
    }

    private void ShowEnding(bool seizedPashupata, bool choseRestraint)
    {
        _mode = GameMode.Ending;
        _ui.HudPanel.Visible = false;
        _ui.EndingPanel.Visible = true;
        SetStoryBackdrop("res://assets/concepts/ch5.jpg", true);
        TriggerFade(0.65f);
        _sfx.PlayVictory();

        EndingType ending = _story.ResolveEnding(seizedPashupata, choseRestraint);
        if (ending == EndingType.ShunyaDevisGrace)
        {
            _ui.EndingTitle.Text = "ENDING III — THE SHUNYA / DEVI'S GRACE";
            _ui.EndingBody.Text =
                "Your restraint itself invalidates Pashupatastra's condition.\n" +
                "The weapon dissolves into crimson hibiscus and lotus petals.\n" +
                "For the first time in a century, Acharya Dirghatamas weeps.\n\n" +
                $"Dharma: {_story.Dharma} · Adharma: {_story.AdharmaStrikes} · Shakti Ayudhas: {_ayudhas.AwakenedCount}/7";
            var petals = VfxFactory.CreateAmbientPetals(new Color("#A81E2C"), 110);
            petals.Position = new Vector3(0, 7.5f, 0);
            _fxRoot.AddChild(petals);
        }
        else if (ending == EndingType.WardenOfAsh)
        {
            _ui.EndingTitle.Text = "ENDING II — THE WARDEN OF ASH";
            _ui.EndingBody.Text =
                "Svaran seizes Pashupatastra to defeat his Guru and becomes\n" +
                "the immortal jailer of the Astra-Mandala—saving today,\n" +
                "while turning into the very myth the next age will fear.\n\n" +
                $"Dharma: {_story.Dharma} · Adharma: {_story.AdharmaStrikes} · Shakti Ayudhas: {_ayudhas.AwakenedCount}/7";
        }
        else
        {
            _ui.EndingTitle.Text = "ENDING I — MAHA-SAMHARA";
            _ui.EndingBody.Text =
                "Svaran sacrifices his own voice and memory to speak the final Recall,\n" +
                "permanently sealing all Divyastras out of the mortal realm.\n" +
                "Humanity wakes free, fragile, and finally in charge of its own fate.\n\n" +
                $"Dharma: {_story.Dharma} · Adharma: {_story.AdharmaStrikes} · Shakti Ayudhas: {_ayudhas.AwakenedCount}/7";
            var petals = VfxFactory.CreateAmbientPetals(new Color("#FFF6E5"), 70);
            petals.Position = new Vector3(0, 7.5f, 0);
            _fxRoot.AddChild(petals);
        }
    }

    private void ToggleLedger()
    {
        if (_mode is GameMode.Title or GameMode.Ending) return;
        _ledgerOpen = !_ledgerOpen;
        _ui.LedgerPanel.Visible = _ledgerOpen;
        if (_ledgerOpen)
        {
            _ui.LedgerBody.Text =
                $"DHARMA: {_story.Dharma}   |   ADHARMA STRIKES: {_story.AdharmaStrikes}   |   SHAKTI AYUDHAS: {_ayudhas.AwakenedCount}/7\n" +
                $"SECRET ENDING ELIGIBLE (SHUNYA): {(_story.CanUnlockShunyaEnding ? "YES" : "NO (Requires 0 Adharma + 7/7 Ayudhas)")}\n\n" +
                "CONTROLS:\n" +
                "  • Move: WASD or Arrow Keys   ·   Dash: Space or Shift (i-frames!)\n" +
                "  • Invoke Astra: [1-4] syllables → LMB / F / J\n" +
                "  • Ayudha Relic: [Q/E] cycle → RMB / G / K\n" +
                "  • Samhara Recall: [R]   ·   Sheathe & Bow: [X]   ·   Pause: [Esc]   ·   Mute: [M]\n\n" +
                "MANTRA INVOCATION FORMULAS ([1] Agni · [2] Varuna · [3] Vayu · [4] Akasha):\n" +
                "  • [1][1] Agneyastra (Fire)        • [2][2] Varunastra (Quenches Agneyastra)\n" +
                "  • [3][3] Vayavyastra (Wind Field) • [2][1] Nagastra (Serpents)\n" +
                "  • [3][1] Garudastra (Counters Nagastra) · [1][3][1] Brahmastra (Mahastra)\n\n" +
                "MAA DURGA'S AYUDHAS:\n" +
                "  • Trishula: Breaks Maya shields   • Sudarshana Chakra: Homing disc\n" +
                "  • Ghanta: Interrupts chants       • Khadga: Time-slow parry & sever\n" +
                "  • Pasha: Binds shapeshifters      • Agni's Shakti: Cauterizes Raktabija clones\n" +
                "  • Dhanush: Rapid zero-cost arrows";
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("mute_toggle"))
        {
            ToggleMute();
            return;
        }
        if (@event.IsActionPressed("pause_toggle"))
        {
            TogglePause();
            return;
        }
        if (@event.IsActionPressed("ledger_toggle"))
        {
            ToggleLedger();
            return;
        }
        if (_paused || _ledgerOpen) return;

        // Keyboard advance for dialogue
        if (_mode is GameMode.IntroDialogue or GameMode.PostChoiceReply)
        {
            if (@event.IsActionPressed("ui_accept") || @event.IsActionPressed("dash"))
                AdvanceDialogueOrSkipTypewriter();
            return;
        }

        if (_mode != GameMode.Combat) return;

        if (@event.IsActionPressed("mantra_1")) PushSyllable(1);
        else if (@event.IsActionPressed("mantra_2")) PushSyllable(2);
        else if (@event.IsActionPressed("mantra_3")) PushSyllable(3);
        else if (@event.IsActionPressed("mantra_4")) PushSyllable(4);
        else if (@event.IsActionPressed("invoke_astra")) TryCastArmedAstra();
        else if (@event.IsActionPressed("ayudha_prev")) { _ayudhas.Prev(); AttachPlayerWeapon(); _sfx.PlaySyllable(2); }
        else if (@event.IsActionPressed("ayudha_next")) { _ayudhas.Next(); AttachPlayerWeapon(); _sfx.PlaySyllable(3); }
        else if (@event.IsActionPressed("use_ayudha")) TriggerActiveAyudha();
        else if (@event.IsActionPressed("dash")) TryDash();
        else if (@event.IsActionPressed("samhara_recall")) TriggerSamharaRecall();
        else if (@event.IsActionPressed("sheathe_bow")) TriggerSurrenderBow();
    }

    private void TryDash()
    {
        if (_dashCooldown > 0) return;
        _dashCooldown = DashCooldownMax;
        _surrenderRecoverTimer = 0;
        _hsm.TriggerDash(0.30);
        _sfx.PlayDash();
        SpawnBurst(_playerRoot.Position + Vector3.Up * 0.8f, new Color("#8FC4C9"), 16, 4.8f);
    }

    private void PushSyllable(int s)
    {
        _sfx.PlaySyllable(s);
        _hsm.TriggerChanneling();
        _ringBuffer.Push(s, _clockSeconds);
        _armedAstra = _trie.MatchBestSuffix(_ringBuffer.SnapshotActive(_clockSeconds));
        _bus.PublishMantraArmed(_armedAstra);
        UpdateHud();
    }

    private void TryCastArmedAstra()
    {
        var ch = _chapters[_chapterIdx];
        if (_armedAstra is null)
        {
            ShowToast("Weave [1-4] first! e.g. [2][2] Varunastra, [3][1] Garudastra", 2.0);
            return;
        }
        if (_tapasya < _armedAstra.TapasyaCost)
        {
            ShowToast("Not enough Tapasya! Wait a moment to recharge.", 1.4);
            return;
        }

        _tapasya -= _armedAstra.TapasyaCost;
        _surrenderRecoverTimer = 0;
        _hsm.TriggerCast();
        _sfx.PlayCast();
        _playerLastAstraId = _armedAstra.Id;

        bool againstWeaker = _armedAstra.Tier == 3 && ch.BossTier < 3;
        _story.RecordAstraCast(_armedAstra, againstWeaker);
        if (againstWeaker) ShowToast("⚠ ADHARMA! Mahastra used against a lesser foe!", 2.5);

        if (ch.Mechanic == "narayanastra_surrender" && _narayanastra.IsActive)
        {
            _narayanastra.RegisterHostileAction();
            SpawnNarayanastraWave(18);
            ShowToast($"NARAYANASTRA ESCALATES! D = {_narayanastra.CurrentDamage:0} — PRESS [X] TO BOW!", 2.5);
        }

        if (_armedAstra.Tier == 3)
        {
            _stability.ApplyMahastraClash(_armedAstra.Power, 70.0);
            _shakeIntensity = 0.35f;
        }

        var dir = (_bossRoot.Position - _playerRoot.Position).Normalized();
        var col = new Color(_armedAstra.ColorHex);
        var orb = VfxFactory.CreateAuraOrb(col, _armedAstra.Tier == 3 ? 0.65f : 0.42f);
        orb.Position = _playerRoot.Position + new Vector3(0, 1.25f, 0) + dir * 0.8f;
        _fxRoot.AddChild(orb);
        _projectiles.Add(new ActiveProjectile
        {
            Node = orb,
            Velocity = dir * 19.5f,
            FromPlayer = true,
            AstraId = _armedAstra.Id,
            Damage = _armedAstra.Power * 1.4,
            Life = 2.6
        });

        _ringBuffer.Clear();
        _armedAstra = null;
        UpdateHud();
    }

    private void TriggerActiveAyudha()
    {
        if (!_ayudhas.TryUseActive())
        {
            ShowToast($"{_ayudhas.Active.Name} cooling down or locked", 1.2);
            return;
        }

        _surrenderRecoverTimer = 0;
        var ay = _ayudhas.Active;
        var col = new Color(ay.ColorHex);
        if (_chapters[_chapterIdx].Mechanic == "narayanastra_surrender" && _narayanastra.IsActive)
        {
            _narayanastra.RegisterHostileAction();
            SpawnNarayanastraWave(16);
            ShowToast("Fighting multiplies Narayanastra! Press [X] to Sheathe & Bow!", 2.5);
            return;
        }

        if (ay.Id == "ghanta")
        {
            _sfx.PlayBell();
            SpawnShockwave(_playerRoot.Position + Vector3.Up * 1.0f, col, 14.0f, 0.55f);
            _shakeIntensity = 0.32f;
            if (_bossChanting)
            {
                _bossChanting = false;
                DamageBoss(32, "SHATTERED! -32", new Color("#F4B942"), hitStop: 0.06);
                ShowToast("GHANTA INTERRUPT! Boss mantra shattered!", 2.2);
            }
            else
            {
                DamageBoss(16, "-16", col);
                ShowToast("Airavata's Ghanta echoes across the arena!", 1.5);
            }
        }
        else if (ay.Id == "pasha")
        {
            _sfx.PlayCast();
            _bossBoundTimer = 4.5;
            SpawnShockwave(_bossRoot.Position + Vector3.Up * 1.0f, col, 3.2f, 0.6f);
            DamageBoss(20, "BOUND! -20", col);
            ShowToast("VARUNA'S PASHA! Boss bound in place!", 2.2);
        }
        else if (ay.Id == "khadga_khetaka")
        {
            _sfx.PlayCounter();
            _timeSlowTimer = 1.6;
            SpawnShockwave(_playerRoot.Position + Vector3.Up * 1.0f, col, 4.5f, 0.35f);
            _bossCauterized = true;
            DamageBoss(28, "PARRIED! -28", col, hitStop: 0.05);
            ShowToast("KALA'S KHADGA! Time dilation parry — regen severed!", 2.2);
        }
        else if (ay.Id == "agni_shakti")
        {
            _sfx.PlayCast();
            _bossCauterized = true;
            foreach (var c in _clones)
            {
                SpawnBurst(c.Position + Vector3.Up, col, 22);
                c.QueueFree();
            }
            _clones.Clear();
            DamageBoss(36, "CAUTERIZED! -36", col, hitStop: 0.05);
            SpawnBurst(_bossRoot.Position + Vector3.Up * 1.3f, col, 30);
            ShowToast("AGNI'S SHAKTI! Raktabija clones cauterized permanently!", 2.4);
        }
        else if (ay.Id == "sudarshana_chakra")
        {
            _sfx.PlayCast();
            var disc = (Node3D)GD.Load<PackedScene>("res://assets/models/sudarshana_chakra.glb").Instantiate();
            disc.Position = _playerRoot.Position + new Vector3(0, 1.3f, 0);
            disc.Scale = Vector3.One * 1.25f;
            _fxRoot.AddChild(disc);
            _projectiles.Add(new ActiveProjectile
            {
                Node = disc,
                Velocity = (_bossRoot.Position - _playerRoot.Position).Normalized() * 14.5f,
                FromPlayer = true,
                AstraId = "sudarshana_chakra",
                Damage = 34,
                Life = 3.4,
                IsHomingChakra = true
            });
            ShowToast("SUDARSHANA CHAKRA launched!", 1.5);
        }
        else if (ay.Id == "trishula")
        {
            _sfx.PlayHit();
            SpawnShockwave(_bossRoot.Position + Vector3.Up * 1.3f, col, 5.2f, 0.45f);
            DamageBoss(34, "PIERCED! -34", col);
            ShowToast("TRISHULA pierces Maya & Tamasic shields!", 1.8);
        }
        else // dhanush_akshaya
        {
            _sfx.PlayDash();
            var dir = (_bossRoot.Position - _playerRoot.Position).Normalized();
            var arr = VfxFactory.CreateAuraOrb(col, 0.24f);
            arr.Position = _playerRoot.Position + Vector3.Up * 1.25f;
            _fxRoot.AddChild(arr);
            _projectiles.Add(new ActiveProjectile
            {
                Node = arr,
                Velocity = dir * 25.0f,
                FromPlayer = true,
                AstraId = "dhanush",
                Damage = 14,
                Life = 2.0
            });
        }
    }

    private void DamageBoss(double amount, string callout, Color color, double hitStop = 0.0)
    {
        _bossHp = Math.Max(0, _bossHp - amount);
        _bossHitFlash = 0.14;
        _shakeIntensity = Math.Max(_shakeIntensity, 0.18f);
        if (hitStop > 0) _hitStopTimer = hitStop;
        SpawnFloatingText(_bossRoot.Position + new Vector3((float)(_rng.NextDouble() * 1.0 - 0.5), 2.75f, 0), callout, color, callout.Contains("COUNTER") ? 24 : 20);
        if (_chapters[_chapterIdx].Mechanic == "pashupatastra_debate" && _bossHp > 0)
        {
            double frac = _bossHp / _chapters[_chapterIdx].BossMaxHp;
            if (_acharyaDebatePhase == 0 && frac <= 0.68)
            {
                _acharyaDebatePhase = 1;
                string line = _story.AdharmaStrikes > 0
                    ? "ACHARYA: \"You proved my point. Even the scribe couldn't resist the fire.\""
                    : "ACHARYA: \"You spared the broken... yet how long before Kali Yuga swallows them again?\"";
                ShowToast(line, 4.2);
                _sfx.PlayChant();
            }
            else if (_acharyaDebatePhase == 1 && frac <= 0.34)
            {
                _acharyaDebatePhase = 2;
                string line = _story.CanUnlockShunyaEnding
                    ? "ACHARYA: \"Seven Ayudhas... zero Adharma. Could restraint truly unmake Pashupatastra?\""
                    : "ACHARYA: \"Then stand as the shield you promise to be, Svaran!\"";
                ShowToast(line, 4.2);
                _sfx.PlayBell();
            }
        }
        if (_bossHp <= 0) TriggerBossVictory();
    }

    private void TriggerSamharaRecall()
    {
        _sfx.PlayRecall();
        _bus.PublishRecall(new RecallCommand(_clockSeconds, "player_samhara"));
        _stability.Recover(45.0);
        SpawnShockwave(_playerRoot.Position + Vector3.Up * 1.2f, new Color("#FFF6E5"), 12.0f, 0.65f);
        SpawnFloatingText(_playerRoot.Position + Vector3.Up * 2.6f, "SAMHARA!", new Color("#FFF6E5"), 22);

        foreach (var p in _projectiles.ToList())
        {
            if (!p.FromPlayer)
            {
                SpawnBurst(p.Node.Position, new Color("#F4B942"), 8, 3.0f);
                p.Node.QueueFree();
                _projectiles.Remove(p);
            }
        }
        if (_chapters[_chapterIdx].Mechanic == "mahastra_clash")
        {
            _bossHp = 0;
            ShowToast("SAMHARA! Both Mahastras collapse into quiet starlight!", 3.0);
            TriggerBossVictory();
        }
        else
        {
            ShowToast("SAMHARA RECALL — World Stability restored!", 2.0);
        }
    }

    private void TriggerSurrenderBow()
    {
        _sfx.PlaySurrender();
        _hsm.TriggerSurrender();
        var bowSpr = _playerRoot.GetNodeOrNull<Sprite3D>("Sprite");
        if (bowSpr is not null) bowSpr.Scale = new Vector3(1.08f, 0.72f, 1.0f);
        else _playerRoot.Rotation = new Vector3(0.45f, _playerRoot.Rotation.Y, 0);

        if (_chapters[_chapterIdx].Mechanic == "narayanastra_surrender")
        {
            _narayanastra.OnPlayerSurrender();
            _surrenderElapsed = 0.0;
            _surrenderRecoverTimer = 0.0;
            SpawnFloatingText(_playerRoot.Position + Vector3.Up * 2.6f, "SURRENDER", new Color("#F4B942"), 22);
            ShowToast("SHEATHE & BOW — Narayanastra hostility drops to 0!", 2.4);
        }
        else
        {
            // Graceful short bow outside Narayanastra so player is never soft-locked!
            _surrenderRecoverTimer = 0.72;
            SpawnFloatingText(_playerRoot.Position + Vector3.Up * 2.6f, "PRANAMA", new Color("#8FC4C9"), 18);
            ShowToast("You bow respectfully. (Used to dissolve Narayanastra in Ch 2.)", 1.8);
        }
    }

    private void SpawnBurst(Vector3 pos, Color color, int amount = 22, float speed = 7.0f)
    {
        var p = VfxFactory.CreateBurstParticles(color, amount, speed);
        p.Position = pos;
        _fxRoot.AddChild(p);
        GetTree().CreateTimer(0.9).Timeout += () => { if (IsInstanceValid(p)) p.QueueFree(); };
    }

    private void SpawnShockwave(Vector3 pos, Color color, float maxR, float duration)
    {
        var m = VfxFactory.CreateShockwaveRing(color);
        m.Position = pos;
        m.Scale = Vector3.One * 0.4f;
        _fxRoot.AddChild(m);
        _rings.Add(new ExpandingRing { Mesh = m, Age = 0f, Duration = duration, MaxRadius = maxR });
    }

    private void SpawnFloatingText(Vector3 worldPos, string text, Color color, int fontSize = 20)
    {
        var lbl = new Label { Text = text };
        lbl.AddThemeFontSizeOverride("font_size", fontSize);
        lbl.AddThemeColorOverride("font_color", color);
        lbl.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.9f));
        lbl.AddThemeConstantOverride("shadow_offset_y", 2);
        lbl.Position = _camera.UnprojectPosition(worldPos) - new Vector2(40, 14);
        _ui.FloatingLayer.AddChild(lbl);
        _floats.Add(new FloatingText { Label = lbl, WorldPos = worldPos, Age = 0f, Duration = 0.95f, RiseSpeed = 1.6f });
    }

    private void ShowToast(string text, double duration = 2.0)
    {
        _ui.ToastLabel.Text = text;
        _toastTimer = duration;
    }

    public override void _Process(double delta)
    {
        // Smooth screen fade curtain always animates cleanly
        if (_fadeAlpha > 0f)
        {
            _fadeAlpha = Math.Max(0f, _fadeAlpha - (float)delta * 2.1f);
            _ui.FadeCurtain.Color = new Color(0.03f, 0.02f, 0.03f, _fadeAlpha);
        }

        // Update floating combat text
        for (int i = _floats.Count - 1; i >= 0; i--)
        {
            var ft = _floats[i];
            ft.Age += (float)delta;
            if (ft.Age >= ft.Duration)
            {
                ft.Label.QueueFree();
                _floats.RemoveAt(i);
                continue;
            }
            float u = ft.Age / ft.Duration;
            ft.WorldPos += Vector3.Up * (ft.RiseSpeed * (float)delta);
            if (!_camera.IsPositionBehind(ft.WorldPos))
            {
                ft.Label.Position = _camera.UnprojectPosition(ft.WorldPos) - new Vector2(36, 12);
                ft.Label.Modulate = new Color(1f, 1f, 1f, 1f - u * u);
            }
        }

        // Typewriter reveal for Dialogue / Choices
        if (_mode is GameMode.IntroDialogue or GameMode.PostChoiceReply or GameMode.ChoiceDialogue)
        {
            if (_typewriterChars < _fullDialogueText.Length)
            {
                _typewriterChars = Math.Min(_fullDialogueText.Length, _typewriterChars + (float)delta * TypewriterSpeed);
                _ui.DialogueText.Text = _fullDialogueText[..(int)_typewriterChars];
            }
        }

        if (_paused || _ledgerOpen) return;

        if (_hitStopTimer > 0)
        {
            _hitStopTimer -= delta;
            return;
        }

        double timeScale = _timeSlowTimer > 0 ? 0.35 : 1.0;
        if (_timeSlowTimer > 0) _timeSlowTimer = Math.Max(0, _timeSlowTimer - delta);
        double dt = delta * timeScale;
        _clockSeconds += dt;

        // Title / Ending subtle idle camera
        if (_mode is GameMode.Title or GameMode.Ending)
        {
            float ang = (float)_clockSeconds * 0.16f;
            _camera.Position = new Vector3(Mathf.Sin(ang) * 4.5f, 5.4f, 14.5f);
            _camera.LookAt(new Vector3(0, 2.0f, -2.5f), Vector3.Up);
            return;
        }

        if (_toastTimer > 0)
        {
            _toastTimer -= delta;
            if (_toastTimer <= 0) _ui.ToastLabel.Text = "";
        }

        // Update expanding shockwave rings
        for (int i = _rings.Count - 1; i >= 0; i--)
        {
            var r = _rings[i];
            r.Age += (float)dt;
            float u = r.Age / r.Duration;
            if (u >= 1f)
            {
                r.Mesh.QueueFree();
                _rings.RemoveAt(i);
            }
            else
            {
                r.Mesh.Scale = Vector3.One * Mathf.Lerp(0.4f, r.MaxRadius, u);
                if (r.Mesh.MaterialOverride is StandardMaterial3D rm)
                    rm.AlbedoColor = new Color(rm.AlbedoColor.R, rm.AlbedoColor.G, rm.AlbedoColor.B, (1f - u) * 0.85f);
            }
        }

        if (_mode != GameMode.Combat) return;

        UpdatePlayer(delta, dt);
        UpdateCompanion(dt);
        UpdateBoss(dt);
        UpdateClones(dt);
        UpdateProjectiles(dt);
        UpdateNarayanastraStorm(dt);
        UpdateCamera(delta);
        UpdateHud();
    }

    private void UpdatePlayer(double rawDelta, double dt)
    {
        _hsm.Update(dt);
        _ayudhas.Update(rawDelta);
        _tapasya = Math.Min(100.0, _tapasya + rawDelta * 8.5);
        if (_dashCooldown > 0) _dashCooldown = Math.Max(0, _dashCooldown - rawDelta);

        // Recover smoothly from graceful bow outside Narayanastra
        if (_surrenderRecoverTimer > 0)
        {
            _surrenderRecoverTimer -= rawDelta;
            if (_surrenderRecoverTimer <= 0)
                _hsm.TryTransition(PlayerState.Idle);
        }

        Vector2 dir = _showcaseActive ? _demoMoveDir : Input.GetVector("move_left", "move_right", "move_forward", "move_back");
        if (!_hsm.IsSurrendered)
        {
            _playerRoot.Rotation = new Vector3(0, _playerRoot.Rotation.Y, 0);
            float spd = _hsm.CurrentState == PlayerState.Dash ? DashSpeed : MoveSpeed;
            Vector3 targetVel = new(dir.X * spd, 0, dir.Y * spd);
            _playerVel = _playerVel.Lerp(targetVel, (float)Math.Min(1.0, rawDelta * 14.0));
            _playerRoot.Position += _playerVel * (float)rawDelta;
            _playerRoot.Position = new Vector3(
                Mathf.Clamp(_playerRoot.Position.X, -11.5f, 11.5f),
                0,
                Mathf.Clamp(_playerRoot.Position.Z, -9.8f, 10.5f)
            );

            var pSpr = _playerRoot.GetNodeOrNull<Sprite3D>("Sprite");
            if (pSpr is not null)
            {
                if (Mathf.Abs(dir.X) > 0.05f) pSpr.FlipH = dir.X < 0;
                pSpr.Scale = new Vector3(1.0f, 1.0f + Mathf.Sin((float)_clockSeconds * (dir.LengthSquared() > 0.01f ? 10f : 3.2f)) * 0.025f, 1.0f);
                pSpr.Modulate = _playerHitFlash > 0 ? new Color(1f, 0.45f, 0.35f) : (_hsm.IsInvulnerable ? new Color(0.65f, 0.95f, 1f) : new Color(0.96f, 0.93f, 0.90f));
            }
            var pMesh = _playerRoot.GetNodeOrNull<Node3D>("Mesh3D");
            if (pMesh is not null)
            {
                if (dir.LengthSquared() > 0.04f)
                {
                    float targetYaw = Mathf.Atan2(dir.X, dir.Y);
                    pMesh.Rotation = new Vector3(0, Mathf.LerpAngle(pMesh.Rotation.Y, targetYaw, (float)Math.Min(1.0, rawDelta * 10.0)), 0);
                }
                else
                {
                    pMesh.Rotation = new Vector3(0, Mathf.LerpAngle(pMesh.Rotation.Y, 0.0f, (float)Math.Min(1.0, rawDelta * 6.0)), 0);
                }
                pMesh.Scale = new Vector3(1.0f, 1.0f + Mathf.Sin((float)_clockSeconds * (dir.LengthSquared() > 0.01f ? 9.5f : 2.8f)) * 0.018f, 1.0f);
            }
        }

        if (_playerHitFlash > 0) _playerHitFlash = Math.Max(0, _playerHitFlash - rawDelta);
        if (_bossHitFlash > 0)
        {
            _bossHitFlash = Math.Max(0, _bossHitFlash - rawDelta);
            var bSprF = _bossRoot.FindChild("Sprite", recursive: true, owned: false) as Sprite3D;
            if (bSprF is not null)
                bSprF.Modulate = _bossHitFlash > 0 ? new Color(1.0f, 0.55f, 0.4f) : new Color(0.96f, 0.93f, 0.90f);
        }

        if (_activeWeaponVisual is not null)
        {
            _activeWeaponVisual.RotateY((float)rawDelta * (_ayudhas.Active.Id == "sudarshana_chakra" ? 7.0f : 1.4f));
            _activeWeaponVisual.Position = new Vector3(0.62f, 1.28f + Mathf.Sin((float)_clockSeconds * 3.0f) * 0.06f, -0.15f);
        }
    }

    private void UpdateCompanion(double dt)
    {
        Vector3 target = _playerRoot.Position + new Vector3(-2.4f, 0.0f, 1.2f);
        _maitreyiRoot.Position = _maitreyiRoot.Position.Lerp(target, (float)Math.Min(1.0, dt * 4.5));
        var mSpr = _maitreyiRoot.GetNodeOrNull<Sprite3D>("Sprite");
        if (mSpr is not null)
            mSpr.Scale = new Vector3(1.0f, 1.0f + Mathf.Sin((float)_clockSeconds * 2.6f) * 0.02f, 1.0f);
        var mMesh = _maitreyiRoot.GetNodeOrNull<Node3D>("Mesh3D");
        if (mMesh is not null)
        {
            mMesh.Scale = new Vector3(1.0f, 1.0f + Mathf.Sin((float)_clockSeconds * 2.6f) * 0.016f, 1.0f);
            Vector3 toBoss = _bossRoot.Position - _maitreyiRoot.Position;
            mMesh.Rotation = new Vector3(0, Mathf.Atan2(toBoss.X, toBoss.Z) + Mathf.Pi, 0);
        }
    }

    private void UpdateBoss(double dt)
    {
        var ch = _chapters[_chapterIdx];
        if (_bossBoundTimer > 0)
        {
            _bossBoundTimer -= dt;
        }
        else
        {
            float strafe = Mathf.Sin((float)_clockSeconds * 0.9f) * 4.8f;
            _bossRoot.Position = _bossRoot.Position.Lerp(new Vector3(strafe, 0, -5.5f), (float)Math.Min(1.0, dt * 2.0));
        }
        _bossRoot.LookAt(new Vector3(_playerRoot.Position.X, _bossRoot.Position.Y, _playerRoot.Position.Z), Vector3.Up);
        var bSpr = _bossRoot.FindChild("Sprite", recursive: true, owned: false) as Sprite3D;
        if (bSpr is not null)
            bSpr.Scale = new Vector3(1.0f, 1.0f + Mathf.Sin((float)_clockSeconds * (_bossChanting ? 7.5f : 2.8f)) * (_bossChanting ? 0.045f : 0.022f), 1.0f);
        var bMesh = _bossRoot.FindChild("Mesh3D", recursive: true, owned: false) as Node3D;
        if (bMesh is not null)
            bMesh.Scale = new Vector3(1.0f, 1.0f + Mathf.Sin((float)_clockSeconds * (_bossChanting ? 7.0f : 2.5f)) * (_bossChanting ? 0.04f : 0.016f), 1.0f);

        if (_bossChanting)
        {
            _bossChantTimer -= dt;
            _telegraphPulseTimer -= dt;
            if (_telegraphPulseTimer <= 0)
            {
                _telegraphPulseTimer = 0.45;
                SpawnShockwave(_bossRoot.Position + Vector3.Up * 0.12f, new Color("#FF5A3C"), 4.2f, 0.45f);
            }
            if (_bossChantTimer <= 0)
            {
                _bossChanting = false;
                FireBossAstra(ch);
            }
            return;
        }

        _bossAttackTimer -= dt;
        if (_bossAttackTimer <= 0)
        {
            _bossAttackTimer = ch.Mechanic == "pashupatastra_debate" ? 2.1 : 2.5;
            if (ch.Mechanic is "shapeshift_naga" or "raktabija_clone" or "mahastra_clash" or "pashupatastra_debate")
            {
                _bossChanting = true;
                _bossChantDuration = 1.75;
                _bossChantTimer = _bossChantDuration;
                _telegraphPulseTimer = 0;
                _sfx.PlayChant();
                SpawnShockwave(_bossRoot.Position + Vector3.Up * 0.15f, new Color("#A81E2C"), 4.6f, 0.55f);
                ShowToast($"⚠ {ch.BossName} is chanting! Break with Ghanta (RMB/G)!", 1.7);
            }
            else
            {
                FireBossAstra(ch);
            }
        }
    }

    private void UpdateClones(double dt)
    {
        if (_clones.Count == 0) return;
        if (_cloneDamageCooldown > 0) _cloneDamageCooldown -= dt;
        foreach (var c in _clones)
        {
            Vector3 toPlayer = _playerRoot.Position - c.Position;
            float dist = toPlayer.Length();
            if (dist > 0.2f)
                c.Position += toPlayer.Normalized() * (float)(2.4 * dt);
            c.LookAt(new Vector3(_playerRoot.Position.X, c.Position.Y, _playerRoot.Position.Z), Vector3.Up);
            if (dist < 1.25f && _cloneDamageCooldown <= 0 && !_hsm.IsInvulnerable)
            {
                _cloneDamageCooldown = 1.1;
                DamagePlayer(6.0);
            }
        }
    }

    private void DamagePlayer(double dmg)
    {
        _playerHp = Math.Max(0, _playerHp - dmg);
        _playerHitFlash = 0.20;
        _sfx.PlayHit();
        _shakeIntensity = Math.Max(_shakeIntensity, 0.25f);
        SpawnFloatingText(_playerRoot.Position + Vector3.Up * 2.5f, $"-{dmg:0}", new Color("#FF6B4A"), 20);
        if (_playerHp <= 0)
        {
            ShowToast("Svaran fell — restarting chapter...", 2.0);
            StartChapter(_chapterIdx);
        }
    }

    private void FireBossAstra(ChapterDef ch)
    {
        var decision = _bossAi.ChooseBestAction(ch.Loadout, new BossWorldState(
            _playerLastAstraId,
            _playerRoot.Position.DistanceTo(_bossRoot.Position),
            _bossHp / ch.BossMaxHp,
            _stability.Stability,
            _hsm.IsSurrendered
        ));
        var astra = _registry.GetAstra(decision.AstraId);
        if (astra is null) return;
        _bossLastFiredAstraId = astra.Id;

        if (ch.Mechanic == "narayanastra_surrender")
        {
            SpawnNarayanastraWave(14);
            return;
        }
        if (ch.Mechanic == "mahastra_clash" && astra.Tier == 3)
        {
            _stability.ApplyMahastraClash(95.0, 65.0);
            ShowToast("⚠ BRAHMASHIRSHA CLASH! Press [R] SAMHARA to save the sky!", 2.5);
        }

        var dir = (_playerRoot.Position - _bossRoot.Position).Normalized();
        var orb = VfxFactory.CreateAuraOrb(new Color(astra.ColorHex), astra.Tier == 3 ? 0.65f : 0.42f);
        orb.Position = _bossRoot.Position + Vector3.Up * 1.4f;
        _fxRoot.AddChild(orb);
        _projectiles.Add(new ActiveProjectile
        {
            Node = orb,
            Velocity = dir * 11.5f,
            FromPlayer = false,
            AstraId = astra.Id,
            Damage = astra.Tier == 3 ? 18 : 11,
            Life = 3.8
        });
    }

    private void UpdateProjectiles(double dt)
    {
        var ch = _chapters[_chapterIdx];
        for (int i = _projectiles.Count - 1; i >= 0; i--)
        {
            var p = _projectiles[i];
            p.Life -= dt;

            if (p.IsHomingChakra)
            {
                Vector3 toBoss = (_bossRoot.Position + Vector3.Up * 1.2f - p.Node.Position).Normalized();
                p.Velocity = p.Velocity.Lerp(toBoss * 16.5f, (float)Math.Min(1.0, dt * 6.5));
                p.Node.RotateY((float)dt * 14f);
            }

            p.Node.Position += p.Velocity * (float)dt;
            bool remove = p.Life <= 0;

            if (p.FromPlayer)
            {
                if (p.Node.Position.DistanceTo(_bossRoot.Position + Vector3.Up * 1.2f) < 1.72f)
                {
                    double dmg = p.Damage;
                    bool isCounter = _registry.IsCounter(p.AstraId, _bossLastFiredAstraId)
                                     || (ch.Loadout.Length > 0 && _registry.IsCounter(p.AstraId, ch.Loadout[0]));
                    string callout = $"-{dmg:0}";
                    Color col = new("#F4B942");

                    if (isCounter)
                    {
                        dmg *= 1.8;
                        callout = $"COUNTER! -{dmg:0}";
                        col = new Color("#8FC4C9");
                        _sfx.PlayCounter();
                        ShowToast($"COUNTER! {p.AstraId.ToUpper()} breaks the enemy's Mantra!", 1.8);
                    }
                    else
                    {
                        _sfx.PlayHit();
                    }

                    // Raktabija cloning rule
                    if (ch.Mechanic == "raktabija_clone" && !_bossCauterized && p.AstraId != "sudarshana_chakra" && _clones.Count < 4)
                    {
                        var clone = LoadCharacter(ch.BossModel, _bossRoot.Position + new Vector3((float)(_rng.NextDouble() * 4 - 2), 0, (float)(_rng.NextDouble() * 2)));
                        clone.Scale = Vector3.One * 0.78f;
                        AddChild(clone);
                        _clones.Add(clone);
                        ShowToast("RAKTABIJA CURSE! Standard hit split him — use Khadga / Agni's Shakti!", 2.4);
                    }

                    SpawnBurst(p.Node.Position, col, isCounter ? 28 : 18);
                    DamageBoss(dmg, callout, col, hitStop: isCounter ? 0.055 : 0.02);
                    remove = true;
                }
            }
            else if (p.Node.Position.DistanceTo(_playerRoot.Position + Vector3.Up * 1.0f) < 1.15f)
            {
                if (_hsm.IsInvulnerable)
                {
                    SpawnFloatingText(_playerRoot.Position + Vector3.Up * 2.5f, "DODGED!", new Color("#8FC4C9"), 18);
                }
                else
                {
                    DamagePlayer(p.Damage);
                    if (_playerHp <= 0) return;
                }
                remove = true;
            }

            if (remove)
            {
                p.Node.QueueFree();
                _projectiles.RemoveAt(i);
            }
        }
    }

    private void UpdateNarayanastraStorm(double dt)
    {
        if (_arrowStorm?.Multimesh is null || _stormPos.Count == 0) return;

        if (_narayanastra.IsDissolving)
        {
            _surrenderElapsed += dt;
            float damp = (float)Math.Exp(-3.4 * dt);
            for (int i = _stormPos.Count - 1; i >= 0; i--)
            {
                _stormVel[i] *= damp;
                _stormPos[i] += _stormVel[i] * (float)dt;
            }
            if (_surrenderElapsed > 1.7)
            {
                _stormPos.Clear();
                _stormVel.Clear();
                _arrowStorm.Multimesh.VisibleInstanceCount = 0;
                _bossHp = 0;
                ShowToast("Narayanastra dissolved into starlight!", 2.8);
                TriggerBossVictory();
                return;
            }
        }
        else
        {
            for (int i = 0; i < _stormPos.Count; i++)
            {
                _stormPos[i] += _stormVel[i] * (float)dt;
                if (_stormPos[i].DistanceTo(_playerRoot.Position) < 1.1f)
                {
                    if (!_hsm.IsInvulnerable)
                    {
                        DamagePlayer(_narayanastra.CurrentDamage * 0.25);
                        if (_playerHp <= 0) return;
                    }
                    _stormPos[i] = new Vector3((float)(_rng.NextDouble() * 18 - 9), 6.5f, -7f);
                }
                else if (_stormPos[i].Y < 0.2f || _stormPos[i].Length() > 22f)
                {
                    _stormPos[i] = new Vector3((float)(_rng.NextDouble() * 18 - 9), 6.5f, -7f);
                }
            }
        }

        _arrowStorm.Multimesh.VisibleInstanceCount = _stormPos.Count;
        for (int i = 0; i < _stormPos.Count; i++)
        {
            var xform = new Transform3D(Basis.Identity, _stormPos[i]);
            _arrowStorm.Multimesh.SetInstanceTransform(i, xform);
        }
    }

    private void UpdateCamera(double delta)
    {
        Vector3 desired = new(_playerRoot.Position.X * 0.42f, 5.3f, _playerRoot.Position.Z + 10.6f);
        if (_shakeIntensity > 0)
        {
            desired += new Vector3(
                (float)(_rng.NextDouble() - 0.5) * _shakeIntensity,
                (float)(_rng.NextDouble() - 0.5) * _shakeIntensity,
                0
            );
            _shakeIntensity = Math.Max(0, _shakeIntensity - (float)delta * 1.4f);
        }
        _camera.Position = _camera.Position.Lerp(desired, (float)Math.Min(1.0, delta * 6.0));
        _camera.LookAt(new Vector3(_playerRoot.Position.X * 0.25f, 2.0f, -2.5f), Vector3.Up);
    }

    private void UpdateHud()
    {
        var ch = _chapters[_chapterIdx];
        _ui.ChapterBanner.Text = $"{_chapterIdx + 1}/{_chapters.Count} · {ch.Title}";
        _ui.PlayerHpBar.Value = _playerHp;
        _ui.TapasyaBar.Value = _tapasya;
        _ui.DashCdBar.Value = (1.0 - (_dashCooldown / DashCooldownMax)) * 100.0;
        _ui.BossNameLabel.Text = $"{ch.BossName}" + (_bossChanting ? "  [CHANTING — PRESS RMB/G!]" : _bossBoundTimer > 0 ? "  [BOUND]" : "");
        _ui.BossHpBar.MaxValue = ch.BossMaxHp;
        _ui.BossHpBar.Value = _bossHp;
        _ui.BossChantBar.Visible = _bossChanting;
        if (_bossChanting)
            _ui.BossChantBar.Value = (_bossChantTimer / Math.Max(0.01, _bossChantDuration)) * 100.0;
        _ui.StabilityBar.Value = _stability.Stability;
        _ui.BossStatusLabel.Text = $"World Stability: {_stability.Stability:0}%  |  {_hsm.CurrentState}" + (_clones.Count > 0 ? $"  |  Clones: {_clones.Count}" : "");
        _ui.StatsMiniLabel.Text = $"Dharma: {_story.Dharma} · Adharma: {_story.AdharmaStrikes} · Ayudhas: {_ayudhas.AwakenedCount}/7";

        int[] active = _ringBuffer.SnapshotActive(_clockSeconds);
        string seq = active.Length == 0 ? "—" : string.Join(" · ", active.Select(s => $"{s}:{_registry.Syllables[s]}"));
        _ui.MantraBufferLabel.Text = $"Mantra: [ {seq} ]";
        _ui.ArmedAstraLabel.Text = _armedAstra is null ? "Armed: None" : $"ARMED: {_armedAstra.Name} ({_armedAstra.Sanskrit}) [LMB/F]";
        string lockTag = !_ayudhas.IsAwakened(_ayudhas.Active.Id) ? "LOCKED" : (_ayudhas.ActiveCooldownRemaining > 0 ? $"{_ayudhas.ActiveCooldownRemaining:0.0}s" : "READY");
        _ui.AyudhaLabel.Text = $"Ayudha: {_ayudhas.Active.Name} ({lockTag}) [Q/E·RMB/G]";
    }
}
