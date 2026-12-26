using Godot;
using AstraShesha.Core;

namespace AstraShesha.Game;

/// <summary>
/// Builds polished copper-and-gold UI panels for Title, HUD, Dialogue, Pause Menu,
/// Chapter Select, Tamra-Patra Ledger, Floating Combat Text, Fade Curtain, and Endings.
/// </summary>
public sealed class GameUiRefs
{
    public Control TitlePanel = null!;
    public TextureRect StoryBackdrop = null!;
    public ColorRect StoryDim = null!;
    public Control ChapterSelectPanel = null!;
    public Control HudPanel = null!;
    public Control FloatingLayer = null!;
    public Control DialoguePanel = null!;
    public Control LedgerPanel = null!;
    public Control PausePanel = null!;
    public Control EndingPanel = null!;
    public ColorRect FadeCurtain = null!;

    public Label ChapterBanner = null!;
    public Label HintBanner = null!;
    public Label ToastLabel = null!;
    public ProgressBar PlayerHpBar = null!;
    public ProgressBar TapasyaBar = null!;
    public ProgressBar DashCdBar = null!;
    public ProgressBar BossHpBar = null!;
    public ProgressBar BossChantBar = null!;
    public Label BossNameLabel = null!;
    public Label BossStatusLabel = null!;
    public ProgressBar StabilityBar = null!;
    public Label MantraBufferLabel = null!;
    public Label ArmedAstraLabel = null!;
    public Label AyudhaLabel = null!;
    public Label StatsMiniLabel = null!;
    public Button MuteBtn = null!;
    public Button PauseMuteBtn = null!;

    public Label DialogueSpeaker = null!;
    public Label DialogueText = null!;
    public Button DialogueNextBtn = null!;
    public HBoxContainer ChoiceBox = null!;
    public Button ChoiceABtn = null!;
    public Button ChoiceBBtn = null!;

    public Label LedgerBody = null!;
    public Label EndingTitle = null!;
    public Label EndingBody = null!;
}

public static class GameUiBuilder
{
    private static readonly Color Gold = new("#F4B942");
    private static readonly Color Copper = new("#C85A2B");
    private static readonly Color Bone = new("#FFF6E5");
    private static readonly Color DarkGlass = new(0.06f, 0.045f, 0.06f, 0.88f);

    public static StyleBoxFlat MakePanelStyle(Color border, Color bg, int borderW = 2, int radius = 10)
    {
        return new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = border,
            BorderWidthLeft = borderW,
            BorderWidthRight = borderW,
            BorderWidthTop = borderW,
            BorderWidthBottom = borderW,
            CornerRadiusTopLeft = radius,
            CornerRadiusTopRight = radius,
            CornerRadiusBottomLeft = radius,
            CornerRadiusBottomRight = radius,
            ContentMarginLeft = 16,
            ContentMarginRight = 16,
            ContentMarginTop = 12,
            ContentMarginBottom = 12
        };
    }

    private static Button MakeStyledButton(string text, int fontSize = 18, float minW = 210f, float minH = 44f)
    {
        var btn = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(minW, minH),
            FocusMode = Control.FocusModeEnum.None,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand
        };
        btn.AddThemeFontSizeOverride("font_size", fontSize);
        btn.AddThemeColorOverride("font_color", Bone);
        btn.AddThemeStyleboxOverride("normal", MakePanelStyle(Copper, new Color(0.14f, 0.08f, 0.06f, 0.92f), 2, 8));
        btn.AddThemeStyleboxOverride("hover", MakePanelStyle(Gold, new Color(0.28f, 0.14f, 0.08f, 0.96f), 2, 8));
        btn.AddThemeStyleboxOverride("pressed", MakePanelStyle(Bone, new Color(0.42f, 0.19f, 0.09f, 0.98f), 2, 8));
        return btn;
    }

    private static Button MakeChipButton(string text, float minW = 84f)
    {
        var btn = MakeStyledButton(text, 12, minW, 30f);
        btn.AddThemeStyleboxOverride("normal", MakePanelStyle(new Color(0.78f, 0.35f, 0.17f, 0.85f), new Color(0.08f, 0.055f, 0.065f, 0.86f), 1, 6));
        btn.AddThemeStyleboxOverride("hover", MakePanelStyle(Gold, new Color(0.22f, 0.12f, 0.08f, 0.94f), 1, 6));
        return btn;
    }

    private static ProgressBar MakeBar(Color fill, float maxVal = 100f, float minW = 260f, float minH = 18f)
    {
        var bar = new ProgressBar
        {
            MaxValue = maxVal,
            Value = maxVal,
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(minW, minH)
        };
        bar.AddThemeStyleboxOverride("background", MakePanelStyle(new Color(0.4f, 0.3f, 0.2f, 0.55f), new Color(0.08f, 0.06f, 0.07f, 0.85f), 1, 5));
        bar.AddThemeStyleboxOverride("fill", MakePanelStyle(fill, fill, 0, 4));
        return bar;
    }

    public static GameUiRefs Build(
        CanvasLayer hudLayer,
        Texture2D logoTex,
        IReadOnlyList<ChapterDef> chapters,
        Action onPlay,
        Action<int> onSelectChapter,
        Action onToggleLedger,
        Action onToggleMute,
        Action onTogglePause,
        Action onRestartChapter,
        Action onNextDialogue,
        Action onChoiceA,
        Action onChoiceB,
        Action onRestart)
    {
        var refs = new GameUiRefs();

        // 0. FULL-SCREEN CINEMATIC STORY BACKDROP + subtle vignette dim
        var backdrop = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            Modulate = new Color(1f, 1f, 1f, 0.96f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        backdrop.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        hudLayer.AddChild(backdrop);
        refs.StoryBackdrop = backdrop;

        var dim = new ColorRect
        {
            Color = new Color(0.04f, 0.025f, 0.04f, 0.42f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false
        };
        dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        hudLayer.AddChild(dim);
        refs.StoryDim = dim;

        // 1. TITLE OVERLAY
        var title = new Control { MouseFilter = Control.MouseFilterEnum.Stop };
        title.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        hudLayer.AddChild(title);
        refs.TitlePanel = title;

        var titleCenter = new VBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            CustomMinimumSize = new Vector2(560, 0)
        };
        titleCenter.SetAnchorsPreset(Control.LayoutPreset.Center);
        titleCenter.OffsetLeft = -280;
        titleCenter.OffsetRight = 280;
        titleCenter.OffsetTop = -245;
        titleCenter.OffsetBottom = 245;
        titleCenter.AddThemeConstantOverride("separation", 14);
        title.AddChild(titleCenter);

        var logoHero = new TextureRect
        {
            Texture = logoTex,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(450, 245)
        };
        titleCenter.AddChild(logoHero);

        var tagline = new Label
        {
            Text = "The heroes died. Their weapons didn't.",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        tagline.AddThemeColorOverride("font_color", Gold);
        tagline.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.85f));
        tagline.AddThemeConstantOverride("shadow_offset_y", 2);
        tagline.AddThemeFontSizeOverride("font_size", 19);
        titleCenter.AddChild(tagline);

        var btnRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        btnRow.AddThemeConstantOverride("separation", 14);
        var playBtn = MakeStyledButton("▶  PLAY STORY", 19, 220f, 48f);
        playBtn.Pressed += onPlay;
        var chBtn = MakeStyledButton("CHAPTER SELECT", 16, 200f, 48f);
        chBtn.Pressed += () => refs.ChapterSelectPanel.Visible = !refs.ChapterSelectPanel.Visible;
        btnRow.AddChild(playBtn);
        btnRow.AddChild(chBtn);
        titleCenter.AddChild(btnRow);

        var controlsNote = new Label
        {
            Text = "WASD / Arrows Move  ·  Space/Shift Dash  ·  1-4 + LMB/F Astra  ·  Q/E + RMB/G Ayudha  ·  Esc Pause",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        controlsNote.AddThemeFontSizeOverride("font_size", 12);
        controlsNote.AddThemeColorOverride("font_color", new Color(0.95f, 0.90f, 0.82f, 0.86f));
        controlsNote.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.8f));
        controlsNote.AddThemeConstantOverride("shadow_offset_y", 1);
        titleCenter.AddChild(controlsNote);

        var chPanel = new PanelContainer { Visible = false };
        chPanel.AddThemeStyleboxOverride("panel", MakePanelStyle(Gold, DarkGlass, 2, 10));
        var chVbox = new VBoxContainer();
        chVbox.AddThemeConstantOverride("separation", 7);
        foreach (var ch in chapters)
        {
            int idx = ch.Index;
            var b = MakeStyledButton($"{ch.Index + 1}.  {ch.Title}", 14, 420f, 34f);
            b.Pressed += () => onSelectChapter(idx);
            chVbox.AddChild(b);
        }
        chPanel.AddChild(chVbox);
        titleCenter.AddChild(chPanel);
        refs.ChapterSelectPanel = chPanel;

        // 2. FLOATING COMBAT TEXT LAYER (under HUD controls, over 3D world)
        var floating = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        floating.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        hudLayer.AddChild(floating);
        refs.FloatingLayer = floating;

        // 3. IN-GAME HUD
        var hud = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        hud.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        hudLayer.AddChild(hud);
        refs.HudPanel = hud;

        // Top-right Brahmastra Logo badge + quick action chips
        var trBox = new VBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Begin
        };
        trBox.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        trBox.OffsetLeft = -270;
        trBox.OffsetRight = -16;
        trBox.OffsetTop = 10;
        trBox.OffsetBottom = 132;
        trBox.AddThemeConstantOverride("separation", 6);
        var miniLogo = new TextureRect
        {
            Texture = logoTex,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(128, 70),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd
        };
        trBox.AddChild(miniLogo);

        var chipRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        chipRow.AddThemeConstantOverride("separation", 6);
        var ledgerBtn = MakeChipButton("Tab · Lore", 82f);
        ledgerBtn.Pressed += onToggleLedger;
        refs.MuteBtn = MakeChipButton("M · SFX", 76f);
        refs.MuteBtn.Pressed += onToggleMute;
        var pauseBtn = MakeChipButton("Esc · Pause", 86f);
        pauseBtn.Pressed += onTogglePause;
        chipRow.AddChild(ledgerBtn);
        chipRow.AddChild(refs.MuteBtn);
        chipRow.AddChild(pauseBtn);
        trBox.AddChild(chipRow);
        hud.AddChild(trBox);

        // Top-left Player Bars
        var tl = new PanelContainer { Position = new Vector2(18, 16) };
        tl.AddThemeStyleboxOverride("panel", MakePanelStyle(Copper, DarkGlass, 1, 8));
        var tlBox = new VBoxContainer();
        tlBox.AddThemeConstantOverride("separation", 4);
        refs.ChapterBanner = new Label { Text = "Prologue" };
        refs.ChapterBanner.AddThemeColorOverride("font_color", Gold);
        refs.ChapterBanner.AddThemeFontSizeOverride("font_size", 13);
        tlBox.AddChild(refs.ChapterBanner);

        var hpLbl = new Label { Text = "SVARAN · Vitality" };
        hpLbl.AddThemeFontSizeOverride("font_size", 11);
        hpLbl.AddThemeColorOverride("font_color", Bone);
        tlBox.AddChild(hpLbl);
        refs.PlayerHpBar = MakeBar(new Color("#C85A2B"), 100f, 232f, 13f);
        tlBox.AddChild(refs.PlayerHpBar);

        var tpLbl = new Label { Text = "Tapasya (Astra Fuel)" };
        tpLbl.AddThemeFontSizeOverride("font_size", 11);
        tpLbl.AddThemeColorOverride("font_color", Bone);
        tlBox.AddChild(tpLbl);
        refs.TapasyaBar = MakeBar(new Color("#6FD3C1"), 100f, 232f, 10f);
        tlBox.AddChild(refs.TapasyaBar);

        var dashLbl = new Label { Text = "Dash Ready [Space / Shift]" };
        dashLbl.AddThemeFontSizeOverride("font_size", 10);
        dashLbl.AddThemeColorOverride("font_color", new Color("#D7CEC1"));
        tlBox.AddChild(dashLbl);
        refs.DashCdBar = MakeBar(new Color("#F4B942"), 100f, 232f, 6f);
        tlBox.AddChild(refs.DashCdBar);

        refs.StatsMiniLabel = new Label { Text = "Dharma: 0 · Adharma: 0 · Ayudhas: 1/7" };
        refs.StatsMiniLabel.AddThemeFontSizeOverride("font_size", 11);
        refs.StatsMiniLabel.AddThemeColorOverride("font_color", new Color("#D7CEC1"));
        tlBox.AddChild(refs.StatsMiniLabel);

        tl.AddChild(tlBox);
        hud.AddChild(tl);

        // Top-center Boss & World Stability Bar
        var bossBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        bossBox.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        bossBox.OffsetLeft = -230;
        bossBox.OffsetRight = 230;
        bossBox.OffsetTop = 14;
        bossBox.OffsetBottom = 114;
        bossBox.AddThemeConstantOverride("separation", 4);
        refs.BossNameLabel = new Label { Text = "BOSS", HorizontalAlignment = HorizontalAlignment.Center };
        refs.BossNameLabel.AddThemeColorOverride("font_color", Bone);
        refs.BossNameLabel.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.85f));
        refs.BossNameLabel.AddThemeConstantOverride("shadow_offset_y", 2);
        refs.BossNameLabel.AddThemeFontSizeOverride("font_size", 16);
        bossBox.AddChild(refs.BossNameLabel);
        refs.BossHpBar = MakeBar(new Color("#A81E2C"), 100f, 440f, 15f);
        bossBox.AddChild(refs.BossHpBar);

        refs.BossChantBar = MakeBar(new Color("#FF6B4A"), 100f, 340f, 7f);
        refs.BossChantBar.Visible = false;
        refs.BossChantBar.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        bossBox.AddChild(refs.BossChantBar);

        refs.StabilityBar = MakeBar(new Color("#F4B942"), 100f, 320f, 8f);
        refs.StabilityBar.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        bossBox.AddChild(refs.StabilityBar);

        refs.BossStatusLabel = new Label { Text = "World Stability: 100%", HorizontalAlignment = HorizontalAlignment.Center };
        refs.BossStatusLabel.AddThemeColorOverride("font_color", Gold);
        refs.BossStatusLabel.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.85f));
        refs.BossStatusLabel.AddThemeConstantOverride("shadow_offset_y", 1);
        refs.BossStatusLabel.AddThemeFontSizeOverride("font_size", 12);
        bossBox.AddChild(refs.BossStatusLabel);
        hud.AddChild(bossBox);

        // Center Toast banner
        refs.ToastLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center, Text = "" };
        refs.ToastLabel.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        refs.ToastLabel.OffsetLeft = -380;
        refs.ToastLabel.OffsetRight = 380;
        refs.ToastLabel.OffsetTop = 122;
        refs.ToastLabel.OffsetBottom = 158;
        refs.ToastLabel.AddThemeColorOverride("font_color", new Color("#FFF6E5"));
        refs.ToastLabel.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.9f));
        refs.ToastLabel.AddThemeConstantOverride("shadow_offset_y", 2);
        refs.ToastLabel.AddThemeFontSizeOverride("font_size", 19);
        hud.AddChild(refs.ToastLabel);

        // Bottom-center Mantra + Ayudha action dock
        var dock = new PanelContainer();
        dock.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        dock.OffsetLeft = -465;
        dock.OffsetRight = 465;
        dock.OffsetTop = -114;
        dock.OffsetBottom = -14;
        dock.AddThemeStyleboxOverride("panel", MakePanelStyle(Gold, DarkGlass, 2, 10));
        var dockVbox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        dockVbox.AddThemeConstantOverride("separation", 3);

        var rowTop = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        rowTop.AddThemeConstantOverride("separation", 22);
        refs.MantraBufferLabel = new Label { Text = "Mantra: [ — ]" };
        refs.MantraBufferLabel.AddThemeFontSizeOverride("font_size", 14);
        refs.MantraBufferLabel.AddThemeColorOverride("font_color", new Color("#8FC4C9"));
        rowTop.AddChild(refs.MantraBufferLabel);

        refs.ArmedAstraLabel = new Label { Text = "Armed: None (Press 1-4)" };
        refs.ArmedAstraLabel.AddThemeFontSizeOverride("font_size", 15);
        refs.ArmedAstraLabel.AddThemeColorOverride("font_color", Gold);
        rowTop.AddChild(refs.ArmedAstraLabel);

        refs.AyudhaLabel = new Label { Text = "Ayudha: Trishula" };
        refs.AyudhaLabel.AddThemeFontSizeOverride("font_size", 14);
        refs.AyudhaLabel.AddThemeColorOverride("font_color", Bone);
        rowTop.AddChild(refs.AyudhaLabel);
        dockVbox.AddChild(rowTop);

        refs.HintBanner = new Label
        {
            Text = "Weave [1-4] + LMB/F Cast  ·  [Q/E] Ayudha + RMB/G  ·  [Space/Shift] Dash  ·  [R] Samhara  ·  [X] Bow",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        refs.HintBanner.AddThemeFontSizeOverride("font_size", 12);
        refs.HintBanner.AddThemeColorOverride("font_color", new Color("#D7CEC1"));
        dockVbox.AddChild(refs.HintBanner);

        var quickKeys = new Label
        {
            Text = "Combos: [1][1] Agneyastra · [2][2] Varunastra · [3][1] Garudastra · [1][3][1] Brahmastra · [2][1] Nagastra · [3][3] Vayavyastra",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        quickKeys.AddThemeFontSizeOverride("font_size", 11);
        quickKeys.AddThemeColorOverride("font_color", Copper);
        dockVbox.AddChild(quickKeys);

        dock.AddChild(dockVbox);
        hud.AddChild(dock);

        // 4. DIALOGUE / CHOICE PANEL
        var dlg = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        dlg.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        dlg.OffsetLeft = -450;
        dlg.OffsetRight = 450;
        dlg.OffsetTop = -228;
        dlg.OffsetBottom = -24;
        dlg.AddThemeStyleboxOverride("panel", MakePanelStyle(Gold, new Color(0.08f, 0.05f, 0.05f, 0.94f), 2, 12));
        var dBox = new VBoxContainer();
        dBox.AddThemeConstantOverride("separation", 10);
        refs.DialogueSpeaker = new Label { Text = "SVARAN" };
        refs.DialogueSpeaker.AddThemeColorOverride("font_color", Gold);
        refs.DialogueSpeaker.AddThemeFontSizeOverride("font_size", 17);
        dBox.AddChild(refs.DialogueSpeaker);

        refs.DialogueText = new Label
        {
            Text = "...",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(840, 72)
        };
        refs.DialogueText.AddThemeColorOverride("font_color", Bone);
        refs.DialogueText.AddThemeFontSizeOverride("font_size", 16);
        dBox.AddChild(refs.DialogueText);

        var nextBtn = MakeStyledButton("CONTINUE  ▸  [Space / Enter]", 14, 240f, 38f);
        nextBtn.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        nextBtn.Pressed += onNextDialogue;
        dBox.AddChild(nextBtn);
        refs.DialogueNextBtn = nextBtn;

        var cBox = new HBoxContainer { Visible = false, Alignment = BoxContainer.AlignmentMode.Center };
        cBox.AddThemeConstantOverride("separation", 16);
        var cA = MakeStyledButton("Choice A", 14, 398f, 44f);
        cA.Pressed += onChoiceA;
        var cB = MakeStyledButton("Choice B", 14, 398f, 44f);
        cB.Pressed += onChoiceB;
        cBox.AddChild(cA);
        cBox.AddChild(cB);
        dBox.AddChild(cBox);
        refs.ChoiceBox = cBox;
        refs.ChoiceABtn = cA;
        refs.ChoiceBBtn = cB;

        dlg.AddChild(dBox);
        hudLayer.AddChild(dlg);
        refs.DialoguePanel = dlg;

        // 5. TAMRA-PATRA LEDGER (Tab)
        var ledger = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        ledger.SetAnchorsPreset(Control.LayoutPreset.Center);
        ledger.OffsetLeft = -420;
        ledger.OffsetRight = 420;
        ledger.OffsetTop = -250;
        ledger.OffsetBottom = 250;
        ledger.AddThemeStyleboxOverride("panel", MakePanelStyle(Gold, DarkGlass, 3, 12));
        var lBox = new VBoxContainer();
        lBox.AddThemeConstantOverride("separation", 10);
        var lTitle = new Label { Text = "TAMRA-PATRA LEDGER  (Press [Tab] to close)", HorizontalAlignment = HorizontalAlignment.Center };
        lTitle.AddThemeColorOverride("font_color", Gold);
        lTitle.AddThemeFontSizeOverride("font_size", 20);
        lBox.AddChild(lTitle);
        refs.LedgerBody = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(780, 340) };
        refs.LedgerBody.AddThemeColorOverride("font_color", Bone);
        refs.LedgerBody.AddThemeFontSizeOverride("font_size", 14);
        lBox.AddChild(refs.LedgerBody);
        var closeBtn = MakeStyledButton("CLOSE LEDGER", 15, 200f, 40f);
        closeBtn.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        closeBtn.Pressed += onToggleLedger;
        lBox.AddChild(closeBtn);
        ledger.AddChild(lBox);
        hudLayer.AddChild(ledger);
        refs.LedgerPanel = ledger;

        // 6. PAUSE MENU OVERLAY (Esc)
        var pause = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        pause.SetAnchorsPreset(Control.LayoutPreset.Center);
        pause.OffsetLeft = -210;
        pause.OffsetRight = 210;
        pause.OffsetTop = -190;
        pause.OffsetBottom = 190;
        pause.AddThemeStyleboxOverride("panel", MakePanelStyle(Gold, new Color(0.06f, 0.04f, 0.055f, 0.96f), 3, 12));
        var pBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        pBox.AddThemeConstantOverride("separation", 12);
        var pTitle = new Label { Text = "PAUSED", HorizontalAlignment = HorizontalAlignment.Center };
        pTitle.AddThemeColorOverride("font_color", Gold);
        pTitle.AddThemeFontSizeOverride("font_size", 24);
        pBox.AddChild(pTitle);

        var resBtn = MakeStyledButton("▶  RESUME", 16, 260f, 42f);
        resBtn.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        resBtn.Pressed += onTogglePause;
        var retryBtn = MakeStyledButton("↺  RESTART CHAPTER", 15, 260f, 40f);
        retryBtn.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        retryBtn.Pressed += onRestartChapter;
        refs.PauseMuteBtn = MakeStyledButton("🔊  AUDIO: ON [M]", 15, 260f, 40f);
        refs.PauseMuteBtn.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        refs.PauseMuteBtn.Pressed += onToggleMute;
        var titleBtn = MakeStyledButton("⌂  TITLE SCREEN", 15, 260f, 40f);
        titleBtn.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        titleBtn.Pressed += onRestart;
        pBox.AddChild(resBtn);
        pBox.AddChild(retryBtn);
        pBox.AddChild(refs.PauseMuteBtn);
        pBox.AddChild(titleBtn);
        pause.AddChild(pBox);
        hudLayer.AddChild(pause);
        refs.PausePanel = pause;

        // 7. ENDING PANEL
        var end = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        end.SetAnchorsPreset(Control.LayoutPreset.Center);
        end.OffsetLeft = -420;
        end.OffsetRight = 420;
        end.OffsetTop = -210;
        end.OffsetBottom = 210;
        end.AddThemeStyleboxOverride("panel", MakePanelStyle(Gold, DarkGlass, 3, 14));
        var eBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        eBox.AddThemeConstantOverride("separation", 14);
        refs.EndingTitle = new Label { Text = "ENDING", HorizontalAlignment = HorizontalAlignment.Center };
        refs.EndingTitle.AddThemeColorOverride("font_color", Gold);
        refs.EndingTitle.AddThemeFontSizeOverride("font_size", 26);
        eBox.AddChild(refs.EndingTitle);
        refs.EndingBody = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(760, 180) };
        refs.EndingBody.AddThemeColorOverride("font_color", Bone);
        refs.EndingBody.AddThemeFontSizeOverride("font_size", 16);
        eBox.AddChild(refs.EndingBody);
        var restartBtn = MakeStyledButton("PLAY AGAIN", 18, 220f, 46f);
        restartBtn.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        restartBtn.Pressed += onRestart;
        eBox.AddChild(restartBtn);
        end.AddChild(eBox);
        hudLayer.AddChild(end);
        refs.EndingPanel = end;

        // 8. FULL-SCREEN FADE CURTAIN (topmost visual transition)
        var fade = new ColorRect
        {
            Color = new Color(0.03f, 0.02f, 0.03f, 0.0f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        fade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        hudLayer.AddChild(fade);
        refs.FadeCurtain = fade;

        return refs;
    }
}
