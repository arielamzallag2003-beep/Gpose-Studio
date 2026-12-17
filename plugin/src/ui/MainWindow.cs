using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Windowing;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.ImGuiFileDialog;
using Dalamud.Bindings.ImGui;

namespace GPoseStudio.Ui;

public sealed class MainWindow : Window, IDisposable
{
    private readonly GposeGate _gate;
    private readonly LiveOverlay _live;
    private readonly FileDialogManager _dialogs = new();
    private static readonly PluginConfig Defaults = new();
    private static readonly Vector4 AccentCol = new(0.62f, 0.74f, 0.95f, 1f);
    private string _lookFilter = "";
    private string _fontFilter = "";
    private string _pendingLoad = "";
    private string _lookSel = "";
    private string _confirmDelete = "";
    private readonly List<LookStore.Snapshot> _undo = new();
    private readonly List<LookStore.Snapshot> _redo = new();
    private LookStore.Snapshot _baseline = LookStore.Snapshot.None;
    private const int UndoDepth = 60;
    private int _applyPart;
    private int _savePart;

    private string _peekBackup = "";

    private LookStore.Snapshot _loadedSnapshot = LookStore.Snapshot.None;
    private bool _editedSinceLoad;

    private static readonly string[] UiScopeModes = { "Both", "Foreground only", "Background only" };
    private static readonly string[] UiBases = { "Linear", "Radial", "Diamond", "Conic", "Mirror", "Spiral" };
    private static readonly string[] UiNoises = { "None", "Fractal (fbm)", "Ridged veins", "Voronoi cells", "Turbulence", "Warped fractal", "Billow (puffy)", "Marble veins", "Rings / wood", "Cracks", "Dots / cells", "Weave" };
    private static readonly string[] UiBlends = { "Warp gradient (soft)", "Add (light)", "Multiply", "Overlay", "Mix to accent", "Shade (show field)" };
    private static readonly string[] UiFgPlace = { "Edges (vignette-in)", "Corners", "Top", "Bottom", "Left", "Right", "Radial (centre)", "Directional", "Full frame" };
    private static readonly string[] UiFgBlend = { "Over", "Add (glow)", "Screen", "Multiply (void)" };
    private static readonly string[] UiFgDepth = { "Everything", "Near / subject", "Far / background" };
    private static readonly string[] UiApplyPart =
        { "Everything", "Grade", "Background", "Light", "Subject", "Camera", "FX", "Overlays" };
    private static readonly string[] UiGroundMode = { "Placed blob", "Cast from silhouette" };
    private static readonly string[] UiGobo = { "Venetian blinds", "Window frame", "Lace / web", "Foliage dapple" };
    private static readonly string[] UiHalftoneMode = { "One ink on paper", "CMY colour print", "Line screen" };
    private static readonly string[] UiUpats = { "None", "Stripes", "Checker", "Dots", "Grid", "Rings", "Sunburst", "Hexagons", "Waves",
        "Triangles", "Diamonds", "Brick", "Fish scales", "Chevron", "Truchet weave", "Cells", "Quatrefoil", "Basket weave", "Spiral",
        "Data stream", "Circuit", "Seigaiha waves", "Girih star", "Gothic tracery", "Constellation",
        "Frost crystals", "Flames", "Wind", "Lightning" };
    private static readonly string[] UiPatBlend = { "Ink (replace)", "Glow (add)", "Shade (darken)" };
    private static readonly string[] UiPatMat = { "Flat (ink)", "Metal leaf", "Enamel", "Foil (iridescent)" };
    private static readonly string[] UiPatColMode = { "Solid", "Gradient (two colors)", "Palette (5 colors)", "Field palette", "Palette by intensity", "Field palette by intensity" };
    private static readonly string[] UiGrounds = { "Plain", "Mirror (reflects the sky)", "Perspective grid", "Water (rippled)", "Ice / cracked plane", "Molten (lava veins)" };
    private static readonly string[] UiOrbs = { "Off", "Disc (sun / moon)", "Ring (halo / eclipse)", "Glow only" };
    private static readonly string[] UiParts = { "Off", "Stars", "Snow", "Sparks / embers", "Bokeh (multi-colour)", "Bubbles", "Petals" };
    private static readonly string[] UiModes = { "Linear (angled split)", "Radial (portal)", "Depth (near / far)", "Whole frame (no split)" };
    private static readonly string[] UiStyles = { "Off", "Solid", "Vertical gradient", "Radial", "Horizontal", "Stripes", "Checker", "Dots", "Diagonal", "Spiral", "Grid lines", "Sunburst", "Concentric waves", "Noise clouds", "Nebula", "Starfield", "Void dimension", "Aquarium (underwater)", "Aurora borealis", "Synthwave", "Blood moon", "Tempe's red moon", "Forge", "Artisan's rest (8 crafts)", "Sunset", "Sin Eater (Light corruption)", "Custom (gradient + pattern + noise)", "Universal (procedural engine)", "Evercold (frost)", "Chinese ink (sumi-e)" };
    private static readonly int[] UiShown = { 0, 27, 26, 29, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 28 };
    private static readonly string[] UiGrad = { "Linear", "Radial", "Diamond", "Conic" };
    private static readonly string[] UiPats = { "None", "Stripes", "Checker", "Dots", "Grid", "Rings", "Sunburst", "Spiral" };
    private static readonly string[] UiTypes = { "— off —", "Ring", "Disc", "Polygon", "Star", "Cross", "Rectangle", "Arc", "Line", "Corner brackets", "Reticle", "Radar", "Rangefinder", "Telemetry", "AoE circle", "AoE donut", "AoE cone", "AoE line", "Image" };
    private static readonly string[] UiTypeTag = { "", "O", "\u25cf", "P", "\u2605", "+", "\u25ad", "(", "\u2014", "[", "\u2295", "R", "|", "\u2261", "A", "D", "C", "L", "IMG" };
    private static readonly string[] UiElemBlend = { "Auto", "Normal (over)", "Add (light)", "Screen", "Multiply", "Overlay", "Soft light" };
    private static readonly string[] UiElemFit = { "Fit inside", "Fill (crop)", "Stretch", "Tile" };
    private static readonly string[] UiMixes = { "Spatial seam (split the frame)", "Where B is bright (flames / energy)",
                           "Where B is dark (smoke / shadow / ink)", "Screen (both glow)",
                           "Max (brightest wins)", "Multiply (B darkens A)", "Marbled interleave" };
    private static readonly (string label, int bit)[] UiWarps = {
                    ("Swirl", 1), ("Bulge / pinch", 2), ("Kaleidoscope", 4), ("Wave", 8), ("Ripple", 16),
                };
    private static readonly string[] UiAligns = { "Left", "Center", "Right" };
    private readonly PluginConfig _scratch = new();
    private string _statusText = "";
    private DateTime _statusAt = DateTime.MinValue;
    private string _status
    {
        get => (DateTime.UtcNow - _statusAt).TotalSeconds > 8 ? "" : _statusText;
        set { _statusText = value; _statusAt = DateTime.UtcNow; }
    }
    private bool _dirty;
    private bool _savePending;
    private int _elemSlot;
    private int _textSel;
    private string _lookName = "";
    private List<string> _lookList = new();

    private long _looksScanAt;
    private string _looksStamp = "";
    private DateTime _loadedFileAt;
    private bool _loadedFileChanged;
    private const int LooksScanMs = 1000;

    public MainWindow(GposeGate gate, LiveOverlay live) : base("GPoseStudio###gposestudio_main")
    {
        _gate = gate;
        _live = live;
        _lookList = LookStore.List();
        Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
        Size = new Vector2(820, 720);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(480, 420),
            MaximumSize = new Vector2(1600, 1600),
        };
    }

    private const int SaveQuietMs = 500;
    private const int SaveMaxWaitMs = 4000;
    private long _saveQuietAt, _saveDeadline;

    private void FlushSave(PluginConfig cfg)
    {
        if (!_savePending) return;
        PushUndo(cfg);
        cfg.Save();
        _savePending = false;
    }

    public override void OnClose() => FlushSave(Plugin.Config);

    public override void OnOpen() => _lookList = LookStore.List();

    private void SaveSoon()
    {
        long now = Environment.TickCount64;
        if (!_savePending) _saveDeadline = now + SaveMaxWaitMs;
        _savePending = true;
        _saveQuietAt = now + SaveQuietMs;
    }

    private enum Page { Looks, Color, Camera, Light, Subject, Background, Effects, Overlays, Export }

    private static readonly (FontAwesomeIcon Icon, string Name, string Sub)[] PageInfo =
    {
        (FontAwesomeIcon.Palette, "Looks", "Start from a look, or keep the one you made"),
        (FontAwesomeIcon.SlidersH, "Color", "The grade, tone tools, curves, lookups and masks"),
        (FontAwesomeIcon.Camera, "Camera", "Depth of field, tilt-shift, lens, film and warp"),
        (FontAwesomeIcon.Lightbulb, "Light", "Glow, flares, spotlight, backlight, gobos and shadows"),
        (FontAwesomeIcon.User, "Subject", "Rim, skin, softening, wet skin and liquids"),
        (FontAwesomeIcon.Mountain, "Background", "Backdrops, sky, mist, fog and the foreground layer"),
        (FontAwesomeIcon.Magic, "Effects", "Ink, cel, halftone, analog, textures and pixel art"),
        (FontAwesomeIcon.LayerGroup, "Overlays", "Paint, elements, captions and composition guides"),
        (FontAwesomeIcon.FileExport, "Export", "Save the shot: size, format, frame and corners"),
    };

    private Theme.StyleScope _style;
    private string _snackText = "";
    private long _snackUntil;
    private const int SnackMs = 6000;

    public override void PreDraw()
    {
        var cfg = Plugin.Config;
        Theme.SetAccent(new Vector3(cfg.UiAccentR, cfg.UiAccentG, cfg.UiAccentB));
        _style = Theme.Push(cfg.UiCompact);
        base.PreDraw();
    }

    public override void PostDraw()
    {
        base.PostDraw();
        _style.Dispose();
        _style = default;
    }

    public override void Draw()
    {
        var cfg = Plugin.Config;
        _dirty = false;
        if (_baseline.IsNone) _baseline = LookStore.Snap(cfg);

        _rootPos = ImGui.GetWindowPos();
        bool iconsOnly = cfg.UiRailIcons || ImGui.GetWindowWidth() < 680f;
        float railW = iconsOnly ? 54f : 188f;
        var origin = ImGui.GetCursorScreenPos();
        float paneH = ImGui.GetContentRegionAvail().Y;
        using (var rail = ImRaii.Child("##gps_rail", new Vector2(railW, -1f), false,
                   ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
            if (rail) DrawRail(cfg, iconsOnly);
        float divX = origin.X + railW + ImGui.GetStyle().ItemSpacing.X * 0.5f;
        ImGui.GetWindowDrawList().AddLine(new Vector2(divX, origin.Y), new Vector2(divX, origin.Y + paneH),
                                          Theme.U(Theme.S.OutlineVariant, 0.5f), 1f);
        ImGui.SameLine();
        using (var body = ImRaii.Child("##gps_body", new Vector2(-1f, -1f), false,
                   ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            if (body)
            {
                DrawTopBar(cfg);
                var ed = BeginRegionEdit(cfg);
                using (var page = ImRaii.Child("##gps_page", new Vector2(-1f, -1f)))
                    if (page) DrawPage(cfg, ed);
                EndRegionEdit(cfg);
                DrawSnackbar();
            }
        }

        long nowMs = Environment.TickCount64;
        if (_dirty)
        {
            if (!_savePending) _saveDeadline = nowMs + SaveMaxWaitMs;
            _savePending = true;
            _saveQuietAt = nowMs + SaveQuietMs;
        }
        if (_savePending && !ImGui.IsAnyItemActive()
            && (nowMs >= _saveQuietAt || nowMs >= _saveDeadline))
            FlushSave(cfg);
        _dialogs.Draw();
    }

    private void DrawPage(PluginConfig cfg, PluginConfig ed)
    {
        if (_filter != FilterMode.None)
        {
            if (_filter == FilterMode.Favorites && cfg.Pinned.Count == 0)
                ImGui.TextDisabled("Nothing pinned yet. Right-click a group's title to pin it here.");
            DrawAllBodies(ed);
            return;
        }
        var page = (Page)Math.Clamp(cfg.UiPage, 0, PageInfo.Length - 1);
        if (page is not Page.Looks and not Page.Export) DrawActiveChips(cfg);
        switch (page)
        {
            case Page.Looks: LooksBody(cfg); break;
            case Page.Color: DrawPresets(ed); LookBody(ed); break;
            case Page.Camera: CameraBody(ed); break;
            case Page.Light: LightBody(ed); break;
            case Page.Subject: SubjectBody(ed); break;
            case Page.Background: BackgroundBody(ed); break;
            case Page.Effects: FxBody(ed); break;
            case Page.Overlays: OverlaysBody(cfg); break;
            case Page.Export: ExportBody(cfg); break;
        }
    }

    private void DrawRail(PluginConfig cfg, bool iconsOnly)
    {
        var s = Theme.S;
        float w = ImGui.GetContentRegionAvail().X;
        var dl = ImGui.GetWindowDrawList();

        var p = ImGui.GetCursorScreenPos();
        const float r = 15f;
        ImGui.InvisibleButton("##gps_brand", new Vector2(w, 40f));
        DragWindow();
        var logoC = iconsOnly ? new Vector2(p.X + w * 0.5f, p.Y + 20f) : new Vector2(p.X + r + 4f, p.Y + 20f);
        Logo.Draw(dl, logoC, r);
        bool inGpose = _gate.IsActive;
        if (iconsOnly)
            dl.AddCircleFilled(logoC + new Vector2(r * 0.8f, r * 0.8f), 4f, Theme.U(inGpose ? s.Success : s.Outline));
        else
        {
            float tx = p.X + r * 2f + 12f;
            dl.AddText(new Vector2(tx, p.Y + 4f), Theme.U(s.OnSurface), "GPose Studio");
            string state = inGpose ? "in gpose" : "idle";
            var stCol = inGpose ? s.Success : s.OnSurfaceVariant;
            dl.AddCircleFilled(new Vector2(tx + 4f, p.Y + 28f), 3.5f, Theme.U(stCol));
            dl.AddText(new Vector2(tx + 12f, p.Y + 20f), Theme.U(s.OnSurfaceVariant, 0.9f), $"v{PluginVersion}  ·  {state}");
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(inGpose ? "In gpose: the preview is live." : "Not in gpose: the preview waits for it.");
        ImGui.Dummy(new Vector2(0f, 4f));

        if (!iconsOnly)
        {
            ImGui.PushItemWidth(w);
            using (ImRaii.PushStyle(ImGuiStyleVar.FrameRounding, 999f))
            {
                var q = _search;
                if (ImGui.InputTextWithHint("##find", "⌕  Search settings", ref q, 64)) _search = q;
            }
            ImGui.PopItemWidth();
        }
        else
        {
            RailIconAt(w);
            if (Theme.IconButton("##railsearch", FontAwesomeIcon.Search, "Search settings", !string.IsNullOrWhiteSpace(_search), size: RailIcon))
                ImGui.OpenPopup("##railsearchpop");
        }
        using (var pop = ImRaii.Popup("##railsearchpop"))
        {
            if (pop)
            {
                var q = _search;
                ImGui.SetKeyboardFocusHere();
                ImGui.PushItemWidth(240f);
                if (ImGui.InputTextWithHint("##findpop", "Search settings", ref q, 64)) _search = q;
                ImGui.PopItemWidth();
            }
        }
        if (!string.IsNullOrWhiteSpace(_search)) _filter = FilterMode.Search;
        else if (_filter == FilterMode.Search) _filter = FilterMode.None;
        ImGui.Dummy(new Vector2(0f, 4f));

        float sp = ImGui.GetStyle().ItemSpacing.Y;
        float footerH = iconsOnly ? 4f * (RailIcon + sp) + 6f : 2f * ImGui.GetFrameHeightWithSpacing() + 30f + sp + 6f;
        float listH = Math.Max(36f, ImGui.GetContentRegionAvail().Y - footerH);
        using (var list = ImRaii.Child("##gps_nav", new Vector2(-1f, listH), false, ImGuiWindowFlags.NoScrollbar))
        {
            if (list)
            {
                for (int i = 0; i < PageInfo.Length; i++)
                {
                    var (icon, name, sub) = PageInfo[i];
                    bool sel = _filter == FilterMode.None && cfg.UiPage == i;
                    if (Theme.NavItem("##nav" + i, icon, name, sel, iconsOnly, sub))
                    {
                        cfg.UiPage = i; _search = ""; _filter = FilterMode.None; _dirty = true;
                    }
                    if (i == 0) ImGui.Dummy(new Vector2(0f, 2f));
                }
                ImGui.Dummy(new Vector2(0f, 2f));
                var sep = ImGui.GetCursorScreenPos();
                ImGui.GetWindowDrawList().AddLine(sep + new Vector2(8f, 0f), sep + new Vector2(ImGui.GetContentRegionAvail().X - 8f, 0f), Theme.U(s.OutlineVariant, 0.6f));
                ImGui.Dummy(new Vector2(0f, 4f));
                bool fav = _filter == FilterMode.Favorites;
                if (Theme.NavItem("##navfav", FontAwesomeIcon.Star, "Favorites", fav, iconsOnly,
                                  "The groups you pinned. Right-click any group's title to pin it.", cfg.Pinned.Count > 0 && !fav))
                {
                    _search = "";
                    _filter = fav ? FilterMode.None : FilterMode.Favorites;
                }
            }
        }

        var live = cfg.LivePreview;
        var bypass = cfg.Bypass;
        if (iconsOnly)
        {
            RailIconAt(w);
            if (Theme.IconButton("##rail_live", FontAwesomeIcon.Eye, "Live preview: apply the look over the game", live, size: RailIcon)) { cfg.LivePreview = !live; _live.Enabled = cfg.LivePreview; _dirty = true; }
            RailIconAt(w);
            if (Theme.IconButton("##rail_cmp", FontAwesomeIcon.Columns, "Compare: show the original (A/B)", bypass, size: RailIcon)) { cfg.Bypass = !bypass; _dirty = true; }
            RailIconAt(w);
            if (Theme.IconButton("##rail_plate", FontAwesomeIcon.SyncAlt, RefreshTip, size: RailIcon)) _live.RefreshPlate();
            RailIconAt(w);
            if (Theme.IconButton("##rail_set", FontAwesomeIcon.Cog, "Window settings: accent colour, spacing, rail", size: RailIcon)) ImGui.OpenPopup("##gps_uiset");
        }
        else
        {
            FooterSwitch("Live preview", ref live, "Apply the look over the game.", v => { cfg.LivePreview = v; _live.Enabled = v; });
            FooterSwitch("Compare", ref bypass, "Show the original, untouched (A/B compare).", v => cfg.Bypass = v);
            if (Theme.IconButton("##rail_plate", FontAwesomeIcon.SyncAlt, RefreshTip)) _live.RefreshPlate();
            ImGui.SameLine(0f, 4f);
            if (Theme.IconButton("##rail_set", FontAwesomeIcon.Cog, "Window settings: accent colour, spacing, rail")) ImGui.OpenPopup("##gps_uiset");
            ImGui.SameLine(0f, 4f);
            if (Theme.IconButton("##rail_icons", FontAwesomeIcon.AngleDoubleLeft, "Fold the rail to icons")) { cfg.UiRailIcons = true; _dirty = true; }
        }
        DrawUiSettings(cfg);
    }

    private const float RailIcon = 34f;
    private static void RailIconAt(float railW) => ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0f, (railW - RailIcon) * 0.5f));

    private void FooterSwitch(string label, ref bool v, string tip, Action<bool> set)
    {
        float w = ImGui.GetContentRegionAvail().X;
        var y = ImGui.GetCursorPosY();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(label);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tip);
        ImGui.SameLine(w - 32f);
        ImGui.SetCursorPosY(y);
        if (Theme.Switch("##fs" + label, ref v, tip)) { set(v); _dirty = true; }
    }

    private const string RefreshTip =
        "Take a new picture from the game.\n\n" +
        "The preview is a snapshot, not a live feed: it grabs one frame when you open it and\n" +
        "then leaves it alone, so the image you are grading stops moving and costs nothing\n" +
        "while you work. Pose with the preview closed, then open it, or press this.";

    private static readonly (string Name, Vector3 Rgb)[] Accents =
    {
        ("Violet", new(0.49f, 0.36f, 1.0f)), ("Blue", new(0.25f, 0.5f, 0.95f)), ("Teal", new(0.1f, 0.65f, 0.6f)),
        ("Green", new(0.35f, 0.65f, 0.25f)), ("Gold", new(0.85f, 0.65f, 0.2f)), ("Rose", new(0.9f, 0.35f, 0.55f)),
        ("Red", new(0.69f, 0.13f, 0.12f)), ("Slate", new(0.45f, 0.5f, 0.6f)),
    };

    private void DrawUiSettings(PluginConfig cfg)
    {
        using var pop = ImRaii.Popup("##gps_uiset");
        if (!pop) return;
        ImGui.TextUnformatted("Window");
        ImGui.TextDisabled("Accent colour: the whole window's colours grow from it.");
        for (int i = 0; i < Accents.Length; i++)
        {
            if (i > 0) ImGui.SameLine(0f, 4f);
            var (n, c) = Accents[i];
            if (ImGui.ColorButton(n + "##acc" + i, new Vector4(c, 1f), ImGuiColorEditFlags.NoTooltip, new Vector2(22f, 22f)))
            { cfg.UiAccentR = c.X; cfg.UiAccentG = c.Y; cfg.UiAccentB = c.Z; _dirty = true; }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(n);
        }
        var acc = new Vector3(cfg.UiAccentR, cfg.UiAccentG, cfg.UiAccentB);
        if (ImGui.ColorEdit3("Your own##accent", ref acc, ImGuiColorEditFlags.NoInputs)) { cfg.UiAccentR = acc.X; cfg.UiAccentG = acc.Y; cfg.UiAccentB = acc.Z; _dirty = true; }
        var compact = cfg.UiCompact;
        if (ImGui.Checkbox("Tighter spacing", ref compact)) { cfg.UiCompact = compact; _dirty = true; }
        var icons = cfg.UiRailIcons;
        if (ImGui.Checkbox("Rail as icons only", ref icons)) { cfg.UiRailIcons = icons; _dirty = true; }
        ImGui.TextDisabled("The rail folds to icons by itself when the window is narrow.");
    }

    private static string? _version;
    private static string PluginVersion => _version ??= typeof(MainWindow).Assembly.GetName().Version is { } v ? $"{v.Major}.{v.Minor}.{v.Build}" : "?";

    private Vector2 _rootPos;
    private void DragWindow()
    {
        if (ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left, 1f))
        {
            _rootPos += ImGui.GetIO().MouseDelta;
            ImGui.SetWindowPos(WindowName, _rootPos);
        }
    }

    private void DrawTopBar(PluginConfig cfg)
    {
        var s = Theme.S;
        string title, sub;
        if (_filter == FilterMode.Search) { title = "Search"; sub = $"Groups matching “{_search}”, from every page"; }
        else if (_filter == FilterMode.Favorites) { title = "Favorites"; sub = "The groups you pinned, from every page"; }
        else { var pi = PageInfo[Math.Clamp(cfg.UiPage, 0, PageInfo.Length - 1)]; title = pi.Name; sub = pi.Sub; }

        bool canUndo = _undo.Count > 0 || _savePending, canRedo = _redo.Count > 0 && !_savePending;
        bool inMask = _regionEdit >= 1 && _regionEdit <= PluginConfig.MaskCount;
        const int nIcons = 6;
        float iconsW = nIcons * 32f + ImGui.CalcTextSize(_undo.Count.ToString()).X + 6f;
        float w = ImGui.GetContentRegionAvail().X;
        var p = ImGui.GetCursorScreenPos();
        float titleW = Math.Max(60f, w - iconsW - 8f);

        ImGui.InvisibleButton("##gps_titledrag", new Vector2(titleW, 44f));
        DragWindow();
        var dl = ImGui.GetWindowDrawList();
        ImGui.SetWindowFontScale(1.3f);
        var titleSize = ImGui.CalcTextSize(title);
        dl.AddText(ImGui.GetFont(), ImGui.GetFontSize(), p + new Vector2(2f, 2f), Theme.U(s.OnSurface), title);
        ImGui.SetWindowFontScale(1f);
        dl.PushClipRect(p, p + new Vector2(titleW, 44f), true);
        dl.AddText(p + new Vector2(2f, titleSize.Y + 6f), Theme.U(s.OnSurfaceVariant, 0.85f), sub);
        dl.PopClipRect();

        string? undoBadge = canUndo ? _undo.Count.ToString() : null;
        float rowY = p.Y + 6f;
        float rowX = p.X + w - (nIcons * 30f + (nIcons - 1) * 2f + (undoBadge != null ? ImGui.CalcTextSize(undoBadge).X + 6f : 0f));
        void Next(float width) { ImGui.SetCursorScreenPos(new Vector2(rowX, rowY)); rowX += width + 2f; }
        Next(30f + (undoBadge != null ? ImGui.CalcTextSize(undoBadge).X + 6f : 0f));
        if (Theme.IconButton("##undo", FontAwesomeIcon.UndoAlt, canUndo ? $"Step back one edit ({_undo.Count} available).\nA whole slider drag counts as one step." : "Nothing to undo yet.",
                             enabled: canUndo, badge: undoBadge) && canUndo) Undo(cfg);
        Next(30f);
        if (Theme.IconButton("##redo", FontAwesomeIcon.RedoAlt, canRedo ? $"Step forward again ({_redo.Count} available)." : "Nothing to redo.", enabled: canRedo) && canRedo) Redo(cfg);
        Next(30f);
        var clip = cfg.DebugShowClipping;
        if (Theme.IconButton("##clip", FontAwesomeIcon.ExclamationTriangle,
                "Clipping: stripes where detail is being lost.\n  red   = highlights blown to white\n  blue  = shadows crushed to black\n\n" +
                "A blown highlight and a merely bright one look the same on screen, so grade with\nthis on for a moment before you commit.", clip))
        {
            cfg.DebugShowClipping = !clip;
            if (!clip) { cfg.DebugShowGate = false; cfg.DebugShowDepth = false; cfg.DebugShowMatte = false; cfg.DebugShowMask = false; cfg.DebugShowBlur = false; }
            _dirty = true;
        }
        Next(30f);
        if (Theme.IconButton("##blurcheck", FontAwesomeIcon.LowVision, BlurCheckTip, cfg.DebugShowBlur)) ToggleBlurCheck(cfg);
        Next(30f);
        if (inMask)
        {
            int rm = _regionEdit - 1;
            if (Theme.IconButton("##rsin", FontAwesomeIcon.Eraser, $"Clear inside mask {(char)('A' + rm)}: forget its own settings, so inside it follows the whole image again."))
            { cfg.SetMaskOverrides(rm, ""); _dirty = true; }
        }
        else if (Theme.IconButton("##reset", FontAwesomeIcon.TrashRestore, "Reset the look: everything back to its default and every group switched off,\nelement layers and captions included. Undo brings it back."))
        {
            PushUndo(cfg);
            cfg.ResetLook(keepPlaced: false);
            foreach (var (prop, _) in EnSwitches) prop.SetValue(cfg, false);
            _dirty = true;
        }
        Next(30f);
        if (Theme.IconButton("##close", FontAwesomeIcon.Times, "Close the window (the look stays on)")) IsOpen = false;

        ImGui.SetCursorScreenPos(new Vector2(p.X, p.Y + 48f));
        if (cfg.UiRailIcons && ImGui.GetWindowWidth() >= 680f)
        {
            if (Theme.Chip("Show the rail's names##unfold")) { cfg.UiRailIcons = false; _dirty = true; }
            ImGui.SameLine();
        }
        ImGui.Dummy(new Vector2(0f, 2f));
    }

    private const string BlurCheckTip =
        "Blur check: the preview heavily blurred, so only the big shapes are left.\n\n" +
        "Your character should still stand out. Anything else that catches your eye,\n" +
        "above all near the edges, will pull attention in the real picture too.\n" +
        "Only a view: it never ends up in an export.";

    private void ToggleBlurCheck(PluginConfig cfg)
    {
        cfg.DebugShowBlur = !cfg.DebugShowBlur;
        if (cfg.DebugShowBlur)
        {
            cfg.DebugShowGate = false; cfg.DebugShowDepth = false; cfg.DebugShowClipping = false; cfg.DebugShowMatte = false; cfg.DebugShowMask = false;
            if (!cfg.LivePreview) { cfg.LivePreview = true; _live.Enabled = true; }
        }
        _dirty = true;
    }

    private void DrawActiveChips(PluginConfig cfg)
    {
        var on = EnabledGroups(cfg);
        if (on.Count == 0) return;
        ImGui.TextDisabled($"On ({on.Count})");
        float avail = ImGui.GetContentRegionAvail().X;
        for (int i = 0; i < on.Count; i++)
        {
            ImGui.SameLine(0f, 4f);
            if (ImGui.GetCursorPosX() + ImGui.CalcTextSize(on[i].Label).X + 24f > avail) ImGui.NewLine();
            if (Theme.Chip(on[i].Label + "##on" + i, false, "Find this group")) _search = on[i].Label;
        }
        ImGui.Dummy(new Vector2(0f, 4f));
    }

    private void DrawSnackbar()
    {
        long now = Environment.TickCount64;
        if (_status.Length > 0 && _status != _snackText)
        {
            _snackText = _status;
            _snackUntil = _status.EndsWith("…", StringComparison.Ordinal) ? long.MaxValue : now + SnackMs;
        }
        if (_snackText.Length == 0) return;
        if (now > _snackUntil) { if (_status == _snackText) _status = ""; _snackText = ""; return; }

        var s = Theme.S;
        var wp = ImGui.GetWindowPos();
        var ws = ImGui.GetWindowSize();
        float maxW = Math.Min(ws.X - 24f, 520f);
        var text = _snackText;
        var ts = ImGui.CalcTextSize(text, false, maxW - 50f);
        var size = new Vector2(Math.Min(ts.X + 50f, maxW), ts.Y + 16f);
        var pos = new Vector2(wp.X + (ws.X - size.X) * 0.5f, wp.Y + ws.Y - size.Y - 10f);
        ImGui.SetCursorScreenPos(pos);
        using var snack = ImRaii.Child("##gps_snack", size, false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        if (!snack) return;
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(pos, pos + size, Theme.U(s.SurfaceHighest), 8f);
        dl.AddRect(pos, pos + size, Theme.U(s.OutlineVariant, 0.6f), 8f);
        dl.AddText(ImGui.GetFont(), ImGui.GetFontSize(), pos + new Vector2(12f, 8f), Theme.U(s.OnSurface), text, maxW - 50f);
        ImGui.SetCursorScreenPos(new Vector2(pos.X + size.X - 30f, pos.Y + (size.Y - 22f) * 0.5f));
        if (Theme.IconButton("##snackx", FontAwesomeIcon.Times, "Dismiss", size: 22f)) { _snackUntil = 0; }
    }

    private void DrawPresets(PluginConfig cfg)
    {
        void Preset(string name, string tip, Action<PluginConfig> apply)
        {
            if (Theme.Chip(name + "##preset", false, tip))
            {
                if (_edMask >= 0) MaskRegions.ResetOverridable(cfg); else cfg.ResetLook();
                apply(cfg);
                _dirty = true;
            }
            ImGui.SameLine(0f, 4f);
        }
        Preset("Neutral", "Back to a clean grade.", _ => { });
        Preset("Cinematic", "Contrast, cooled shadows, a soft vignette and bars.", c => { c.Contrast = 0.15f; c.Saturation = -0.08f; c.Lift = 0.04f; c.Gain = 0.05f; c.Temperature = 0.05f; c.Tint = -0.03f; c.Vignette = 0.32f; c.Letterbox = 0.5f; });
        Preset("Warm film", "Warm, lifted, grainy.", c => { c.Temperature = 0.12f; c.Exposure = 0.08f; c.Contrast = 0.10f; c.Saturation = 0.10f; c.Lift = 0.05f; c.Grain = 0.30f; c.Vignette = 0.25f; });
        Preset("Noir", "Black and white, hard and grainy.", c => { c.Saturation = -1f; c.Contrast = 0.28f; c.Gamma = -0.05f; c.Sharpen = 0.20f; c.Grain = 0.35f; c.Vignette = 0.42f; });
        Preset("Dreamy", "Bright, soft and lifted.", c => { c.Exposure = 0.18f; c.Contrast = -0.08f; c.Lift = 0.12f; c.Gain = 0.08f; c.Vibrance = 0.25f; c.Temperature = 0.04f; c.Vignette = 0.20f; });
        ImGui.NewLine();
        ImGui.TextDisabled("Tip: right-click any slider or swatch to reset just that one.");
        ImGui.Dummy(new Vector2(0f, 2f));
    }

    private void LookBody(PluginConfig cfg)
    {

        if (!Filtering)
        using (var tbl = ImRaii.Table("##image", 2, ImGuiTableFlags.BordersInnerV))
        {
            if (tbl)
            {

            ImGui.TableNextColumn();
            ImGui.TextDisabled("TONE");
            cfg.Exposure = Knob("Exposure", cfg.Exposure, -2f, 2f, Defaults.Exposure, "Overall brightness, in stops (2^x).");
            cfg.Contrast = Knob("Contrast", cfg.Contrast, -0.5f, 0.5f, Defaults.Contrast);
            cfg.Lift = Knob("Lift (shadows)", cfg.Lift, -0.5f, 0.5f, Defaults.Lift, "Raise/lower the darkest tones.");
            cfg.Gamma = Knob("Gamma (mids)", cfg.Gamma, -0.5f, 0.5f, Defaults.Gamma, "Midtone brightness.");
            cfg.Gain = Knob("Gain (highlights)", cfg.Gain, -0.5f, 0.5f, Defaults.Gain, "Lift/lower the brightest tones.");
            cfg.BlackPoint = Knob("Black point", cfg.BlackPoint, 0f, 0.3f, Defaults.BlackPoint, "Crush or raise the blacks.");
            cfg.WhitePoint = Knob("White point", cfg.WhitePoint, 0.6f, 1.2f, Defaults.WhitePoint, "Set the white level.");
            cfg.Clarity = Knob("Clarity", cfg.Clarity, 0f, 1f, Defaults.Clarity, "Local-contrast / detail punch.");
            cfg.HlRecovery = Knob("Highlight recovery", cfg.HlRecovery, 0f, 1f, Defaults.HlRecovery, "Soft shoulder to tame blown highlights.");
            cfg.Denoise = Knob("Denoise", cfg.Denoise, 0f, 1f, Defaults.Denoise, "Edge-preserving smoothing (removes noise/banding).");
            if (cfg.Denoise > 0f) cfg.DenoiseEdge = Knob("Denoise edge", cfg.DenoiseEdge, 0f, 1f, Defaults.DenoiseEdge, "How strongly edges are protected from the smoothing (0 = blur everything, 1 = keep detail).");

            ImGui.TableNextColumn();
            ImGui.TextDisabled("COLOR");
            cfg.Saturation = Knob("Saturation", cfg.Saturation, -1f, 1f, Defaults.Saturation, "-1 = grayscale.");
            cfg.Vibrance = Knob("Vibrance", cfg.Vibrance, -1f, 1f, Defaults.Vibrance, "Saturation that protects vivid tones / skin.");
            cfg.Temperature = Knob("Temperature", cfg.Temperature, -0.3f, 0.3f, Defaults.Temperature, "Cool <-> warm.");
            cfg.Tint = Knob("Tint", cfg.Tint, -0.3f, 0.3f, Defaults.Tint, "Green <-> magenta.");
            cfg.HueShift = Knob("Hue shift", cfg.HueShift, -0.25f, 0.25f, Defaults.HueShift, "Rotate every hue.");
            bool perc = cfg.PerceptualColor;
            if (ImGui.Checkbox("Perceptual (Oklab)##perceptual", ref perc)) { cfg.PerceptualColor = perc; _dirty = true; }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                "Runs the four knobs above in Oklab instead of RGB.\n\n" +
                "RGB scaling drags hue toward whichever channel is largest and shifts\n" +
                "brightness with it: desaturate by 60% and orange goes beige, a red coat\n" +
                "goes brown. In Oklab the hue and the lightness stay put and only the\n" +
                "colourfulness moves, and warming no longer brightens as a side effect.\n\n" +
                "Off by default because it changes what those knobs compute — every look\n" +
                "saved before this existed keeps the old maths. Turn it on for new ones.");
            }
        }

        DrawGradeGroups(cfg);

        using (var fg = GroupEn("Final grade (after everything)", cfg.EnFinalGrade && FinalGradeActive(cfg),
                                cfg.EnFinalGrade, v => cfg.EnFinalGrade = v,
                                zoneGet: () => cfg.ZoneFinal, zoneSet: v => cfg.ZoneFinal = v, maskOnly: true))
        if (fg.Show)
        {
            ImGui.TextDisabled(
                "The controls above grade the CAPTURED frame, before the backdrop, shadows and\n" +
                "glow are composited over it \u2014 so pulling Exposure up there moves your character\n" +
                "and leaves the backdrop where it was. These grade the finished picture instead.\n" +
                "Reach for them last, to push both halves into one image.");
            cfg.FinalExposure = Knob("Final exposure", cfg.FinalExposure, -2f, 2f, Defaults.FinalExposure, "Stops, over the whole composite.");
            cfg.FinalContrast = Knob("Final contrast", cfg.FinalContrast, -1f, 1f, Defaults.FinalContrast, "Around mid grey.");
            cfg.FinalSat = Knob("Final saturation", cfg.FinalSat, -1f, 1f, Defaults.FinalSat, "-1 = grayscale. Useful for pulling a loud backdrop back toward the subject.");
            cfg.FinalTemp = Knob("Final temperature", cfg.FinalTemp, -0.3f, 0.3f, Defaults.FinalTemp, "Cool <-> warm. The one control that can warm subject and backdrop together.");
            cfg.FinalLift = Knob("Final lift", cfg.FinalLift, -0.1f, 0.2f, Defaults.FinalLift, "Raises the blacks of the whole image \u2014 the usual way to seat a composite in one atmosphere.");
            cfg.FinalGamma = Knob("Final gamma", cfg.FinalGamma, -0.5f, 0.5f, Defaults.FinalGamma, "Midtones.");
            cfg.FinalGain = Knob("Final gain", cfg.FinalGain, -0.5f, 0.5f, Defaults.FinalGain, "Highlights.");
            ImGui.TextDisabled("Runs before film response and lens, so the film curve still answers\nthe graded image rather than grading its own output.");
        }
    }

    private GradeSuggest.Analysis? _an;
    private List<GradeSuggest.Suggestion>? _sugg;
    private int _suggOn = -1;
    private float _suggStrength = 1f;
    private LookStore.Snapshot _suggBase = LookStore.Snapshot.None, _suggResult = LookStore.Snapshot.None;
    private bool _analysing;

    private void DrawSuggest(PluginConfig cfg)
    {
        using var card = Theme.BeginCard("##suggest");
        Theme.SectionLabel("Suggest a grade");
        ImGui.TextDisabled("Reads the shot -- where your character is, their colours and the scene's, how bright\nand contrasty it is, any colour cast -- and offers grades built from it. Undo takes any back.");
        if (ImGui.Button((_an == null ? "Read the shot" : "Read it again") + "##suggread") && !_analysing)
        {
            _analysing = true;
            _live.AnalyseShot(cfg, (a, err) =>
            {
                _analysing = false;
                if (a == null) { _status = err; return; }
                _an = a; _sugg = GradeSuggest.Build(a); _suggOn = -1;
                _suggBase = LookStore.Snapshot.None;
            });
        }
        if (_analysing) { ImGui.SameLine(); ImGui.TextDisabled("Reading\u2026"); }
        if (_an == null || _sugg == null) return;
        var an = _an;

        SwatchRow(an.HasDepth ? "Character" : "Middle", an.Character, an.HasDepth ? "Your character, found by depth." : "No depth here: the middle of the frame stands in for the character.");
        SwatchRow("Scene", an.Scene, "The whole picture.");
        ImGui.TextUnformatted("Key colour"); ImGui.SameLine(LabelColumn());
        ImGui.ColorButton("##suggkey", new Vector4(an.Key, 1f), ImGuiColorEditFlags.NoTooltip, new Vector2(22f, 22f));
        ImGui.SameLine();
        ImGui.TextDisabled(an.KeyFromCharacter ? "the character's own colour (click a swatch to change it)" : "the scene's (the character is mostly neutral); click a swatch to change it");

        string Exposure() => an.P50 < 0.25f ? "dark" : an.P50 > 0.65f ? "bright" : "balanced";
        string Contrast() { float r = an.P99 - an.P01; return r < 0.6f ? "flat" : r > 0.92f ? "punchy" : "moderate"; }
        string Cast() => an.CastStrength < 0.025f ? "neutral" : "leans " + HueName(an.Cast);
        float stand = an.SubjectLuma - an.SceneLuma;
        string Stand() => MathF.Abs(stand) < 0.06f ? "blends in by light" : stand > 0 ? "lighter than the scene" : "darker than the scene";
        ImGui.TextDisabled($"Exposure {Exposure()} \u00b7 contrast {Contrast()} \u00b7 greys {Cast()} \u00b7 character {Stand()}");
        ImGui.Dummy(new Vector2(0f, 4f));

        for (int i = 0; i < _sugg.Count; i++)
        {
            var sg = _sugg[i];
            bool on = _suggOn == i;
            var p = ImGui.GetCursorScreenPos();
            var dl = ImGui.GetWindowDrawList();
            dl.AddRectFilledMultiColor(p + new Vector2(0f, 3f), p + new Vector2(56f, 31f),
                Theme.U(new Vector4(sg.Shadow, 1f)), Theme.U(new Vector4(sg.Highlight, 1f)), Theme.U(new Vector4(sg.Highlight, 1f)), Theme.U(new Vector4(sg.Shadow, 1f)));
            if (on) dl.AddRect(p + new Vector2(-2f, 1f), p + new Vector2(58f, 33f), Theme.U(Theme.S.Primary), 4f, ImDrawFlags.None, 2f);
            ImGui.Dummy(new Vector2(62f, 34f));
            ImGui.SameLine();
            ImGui.BeginGroup();
            using (ImRaii.PushColor(ImGuiCol.Text, on ? Theme.S.Primary : Theme.S.OnSurface)) ImGui.TextUnformatted(sg.Name);
            float wrap = ImGui.GetContentRegionAvail().X - 96f;
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + Math.Max(wrap, 120f));
            ImGui.TextDisabled(sg.Description);
            ImGui.PopTextWrapPos();
            ImGui.EndGroup();
            ImGui.SameLine(ImGui.GetWindowContentRegionMax().X - ImGui.GetWindowContentRegionMin().X - 84f);
            if (on)
            {
                if (ImGui.Button("Take off##sg" + i, new Vector2(84f, 0f))) TakeSuggestionOff(cfg);
            }
            else if (ImGui.Button("Use##sg" + i, new Vector2(84f, 0f))) UseSuggestion(cfg, i);
            ImGui.Dummy(new Vector2(0f, 2f));
        }
        if (_suggOn >= 0)
        {
            float k = Knob("Strength##sugg", _suggStrength, 0f, 1.5f, 1f, "How much of the suggestion: 1 as suggested, less to hint at it, more to push it.");
            if (MathF.Abs(k - _suggStrength) > 1e-4f) { _suggStrength = k; UseSuggestion(cfg, _suggOn, again: true); }
        }
    }

    private void SwatchRow(string label, List<GradeSuggest.Swatch> sw, string tip)
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(label);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tip);
        ImGui.SameLine(LabelColumn());
        for (int i = 0; i < sw.Count; i++)
        {
            if (i > 0) ImGui.SameLine(0f, 4f);
            var s = sw[i];
            if (ImGui.ColorButton($"##sw{label}{i}", new Vector4(s.Rgb, 1f), ImGuiColorEditFlags.NoTooltip, new Vector2(30f, 22f)) && _an != null)
            {
                _an.Key = s.Rgb; _an.KeyFromCharacter = label != "Scene";
                _sugg = GradeSuggest.Build(_an);
                if (_suggOn >= 0) UseSuggestion(Plugin.Config, _suggOn, again: true);
            }
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip($"{s.Share * 100f:0}% of the {(label == "Scene" ? "picture" : "character")}{(s.Skin ? ", skin" : "")}\nClick: build the grades on this colour.");
        }
    }

    private void UseSuggestion(PluginConfig cfg, int i, bool again = false)
    {
        if (_sugg == null || i < 0 || i >= _sugg.Count) return;
        bool untouched = !_suggBase.IsNone && !_suggResult.IsNone && LookStore.Snap(cfg).SameAs(_suggResult);
        if (untouched) LookStore.Restore(_suggBase, cfg);
        else
        {
            if (!again) PushUndo(cfg);
            _suggBase = LookStore.Snap(cfg);
        }
        GradeSuggest.Apply(cfg, _sugg[i], _suggStrength);
        _suggResult = LookStore.Snap(cfg);
        _suggOn = i;
        _dirty = true;
        if (!again) _status = $"{_sugg[i].Name} grade on. Use another to swap it, or Take off.";
    }

    private void TakeSuggestionOff(PluginConfig cfg)
    {
        if (!_suggBase.IsNone && LookStore.Snap(cfg).SameAs(_suggResult)) LookStore.Restore(_suggBase, cfg);
        else _status = "Changed since it went on: use Undo to step back past it.";
        _suggOn = -1; _suggBase = LookStore.Snapshot.None; _suggResult = LookStore.Snapshot.None;
        _dirty = true;
    }

    private static string HueName(Vector3 rgb)
    {
        var l = GradeSuggest.Oklab(rgb);
        float h = MathF.Atan2(l.Z, l.Y) * 180f / MathF.PI;
        if (h < 0) h += 360f;
        return h < 20 ? "magenta-red" : h < 45 ? "red" : h < 75 ? "orange" : h < 110 ? "yellow" : h < 160 ? "green" : h < 210 ? "teal" : h < 280 ? "blue" : h < 330 ? "purple" : "magenta";
    }

    private void DrawGradeGroups(PluginConfig cfg)
    {
        DrawSuggest(Plugin.Config);

        ImGui.Spacing();
        cfg.Dehaze = Knob("Dehaze", cfg.Dehaze, 0f, 1f, Defaults.Dehaze, "Punch up contrast + color (cuts through haze).");
        ImGui.Spacing();

        var scopeModes = UiScopeModes;
        int scope = cfg.ScopeMode < 0 || cfg.ScopeMode > 2 ? 0 : cfg.ScopeMode;
        ImGui.TextUnformatted("Apply grade to");
        ImGui.SameLine();
        ImGui.PushItemWidth(150f);
        if (ImGui.BeginCombo("##scope", scopeModes[scope]))
        {
            for (int m = 0; m < 3; m++)
                if (ImGui.Selectable(scopeModes[m], scope == m)) { cfg.ScopeMode = m; _dirty = true; }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        if (scope != 0)
        {
            if (!_live.DepthAvailable)
                ImGui.TextDisabled("Needs depth — enable live preview in gpose.");
            cfg.ScopeSplit = Knob("Scope split", cfg.ScopeSplit, 0.01f, 0.4f, Defaults.ScopeSplit, "Depth that divides subject from background.", "%.3f");
            cfg.ScopeSoft = Knob("Scope softness", cfg.ScopeSoft, 0.005f, 0.2f, Defaults.ScopeSoft, "Transition width.", "%.3f");
        }
        if (cfg.AnyMaskSetUp())
        {
            ImGui.TextUnformatted("Limit the grade to");
            ImGui.SameLine();
            MaskToggles("Grade", () => cfg.ZoneGrade, v => cfg.ZoneGrade = v);
            ImGui.NewLine();
        }
        ImGui.Spacing();
        ImGui.TextDisabled("Scene zones — every effect's F / C / B buttons route against these.");
        bool autoRange = cfg.DepthAutoRange;
        if (ImGui.Checkbox("Fit depth to the scene", ref autoRange)) cfg.DepthAutoRange = autoRange;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Measure how deep this shot actually is and spread that over the whole range,\n" +
            "instead of assuming a far plane a thousand units away.\n\n" +
            "Indoors a room is a few units deep, so without this everything piles into the\n" +
            "first fraction of a percent and the depth sliders below barely move anything.\n" +
            "Turn it on and they work the same way in an inn as on an open field.\n\n" +
            "The range is measured when the plate is taken, so Refresh plate after moving\n" +
            "the camera a long way.\n\n" +
            "It changes what every depth number means, so a look built without it will\n" +
            "want its depth settings redone. That is why it is off to begin with.");
        if (autoRange)
        {
            var dr = _live.MeasuredDepthRange;
            ImGui.SameLine();
            ImGui.TextDisabled(dr.Hi - dr.Lo >= 0.999f
                ? "(nothing measured yet)"
                : $"({dr.Lo:0.0000} – {dr.Hi:0.0000} of the far plane)");
        }
        cfg.ZoneNear = Knob("Foreground split", cfg.ZoneNear, 0f, 0.3f, Defaults.ZoneNear,
            "Depth in front of which the scene counts as FOREGROUND rather than your character.\n0 = no foreground zone at all (the usual portrait case: the character IS the nearest thing),\nwhich is why an effect's F button does nothing until you raise this.\nUse it when a prop, a hand or another character sits closer to camera than the subject.", "%.3f");
        if (cfg.ZoneNear > 0f)
            cfg.ZoneNearSoft = Knob("  Zone softness", cfg.ZoneNearSoft, 0.005f, 0.15f, Defaults.ZoneNearSoft, "Transition width of the foreground boundary.", "%.3f");
        ImGui.Spacing();
        DrawMasksGroup(Plugin.Config);
        ImGui.Separator();

        using (var grp = GroupEn("Color balance (3-way)", cfg.ColorBalance > 0f, cfg.EnColorBalance, v => cfg.EnColorBalance = v, true, zoneGet: () => cfg.ZoneCb, zoneSet: v => cfg.ZoneCb = v))
        if (grp.Show)
        {
            cfg.ColorBalance = Knob("Color balance", cfg.ColorBalance, 0f, 1f, Defaults.ColorBalance, "Strength of the per-range tinting.");
            var sh = ColorPick("Shadows", new Vector3(cfg.CbShadowR, cfg.CbShadowG, cfg.CbShadowB), new Vector3(Defaults.CbShadowR, Defaults.CbShadowG, Defaults.CbShadowB));
            cfg.CbShadowR = sh.X; cfg.CbShadowG = sh.Y; cfg.CbShadowB = sh.Z;
            var mi = ColorPick("Midtones", new Vector3(cfg.CbMidR, cfg.CbMidG, cfg.CbMidB), new Vector3(Defaults.CbMidR, Defaults.CbMidG, Defaults.CbMidB));
            cfg.CbMidR = mi.X; cfg.CbMidG = mi.Y; cfg.CbMidB = mi.Z;
            var hg = ColorPick("Highlights", new Vector3(cfg.CbHighR, cfg.CbHighG, cfg.CbHighB), new Vector3(Defaults.CbHighR, Defaults.CbHighG, Defaults.CbHighB));
            cfg.CbHighR = hg.X; cfg.CbHighG = hg.Y; cfg.CbHighB = hg.Z;
        }

        using (var grp = GroupEn("Teal & orange", cfg.TealOrange > 0f, cfg.EnTealOrange, v => cfg.EnTealOrange = v, zoneGet: () => cfg.ZoneTeal, zoneSet: v => cfg.ZoneTeal = v))
        if (grp.Show)
        {
            cfg.TealOrange = Knob("Teal & orange", cfg.TealOrange, 0f, 1f, Defaults.TealOrange, "Cinematic shadow/highlight split.");
            cfg.TealOrangePunch = Knob("Punch", cfg.TealOrangePunch, 1f, 1.6f, Defaults.TealOrangePunch, "Saturation boost.");
            var tos = ColorPick("Shadow hue", new Vector3(cfg.ToShadowR, cfg.ToShadowG, cfg.ToShadowB), new Vector3(Defaults.ToShadowR, Defaults.ToShadowG, Defaults.ToShadowB));
            cfg.ToShadowR = tos.X; cfg.ToShadowG = tos.Y; cfg.ToShadowB = tos.Z;
            var toh = ColorPick("Light hue", new Vector3(cfg.ToHighR, cfg.ToHighG, cfg.ToHighB), new Vector3(Defaults.ToHighR, Defaults.ToHighG, Defaults.ToHighB));
            cfg.ToHighR = toh.X; cfg.ToHighG = toh.Y; cfg.ToHighB = toh.Z;
        }

        using (var grp = GroupEn("Split tone", cfg.StAmount > 0f, cfg.EnSplitTone, v => cfg.EnSplitTone = v, zoneGet: () => cfg.ZoneSplitTone, zoneSet: v => cfg.ZoneSplitTone = v))
        if (grp.Show)
        {
            cfg.StAmount = Knob("Split tone", cfg.StAmount, 0f, 1f, Defaults.StAmount, "Tint shadows and highlights separately.");
            cfg.StBalance = Knob("Balance", cfg.StBalance, 0.2f, 0.8f, Defaults.StBalance, "Pivot between shadows and highlights.");
            var ss = ColorPick("Shadow tint", new Vector3(cfg.StShadowR, cfg.StShadowG, cfg.StShadowB), new Vector3(Defaults.StShadowR, Defaults.StShadowG, Defaults.StShadowB));
            cfg.StShadowR = ss.X; cfg.StShadowG = ss.Y; cfg.StShadowB = ss.Z;
            var sht = ColorPick("Highlight tint", new Vector3(cfg.StHighR, cfg.StHighG, cfg.StHighB), new Vector3(Defaults.StHighR, Defaults.StHighG, Defaults.StHighB));
            cfg.StHighR = sht.X; cfg.StHighG = sht.Y; cfg.StHighB = sht.Z;
        }

        using (var grp = GroupEn("Bleach bypass", cfg.Bleach > 0f, cfg.EnBleach, v => cfg.EnBleach = v, zoneGet: () => cfg.ZoneBleach, zoneSet: v => cfg.ZoneBleach = v))
        if (grp.Show)
        {
            cfg.Bleach = Knob("Bleach", cfg.Bleach, 0f, 1f, Defaults.Bleach, "Desaturated, high-contrast 'silver' film look.");
            cfg.BleachContrast = Knob("Bleach contrast", cfg.BleachContrast, 1f, 1.6f, Defaults.BleachContrast);
        }

        using (var grp = GroupEn("Gradient map (duotone)", cfg.GradMap > 0f, cfg.EnGradMap, v => cfg.EnGradMap = v, zoneGet: () => cfg.ZoneGradMap, zoneSet: v => cfg.ZoneGradMap = v))
        if (grp.Show)
        {
            cfg.GradMap = Knob("Gradient map", cfg.GradMap, 0f, 1f, Defaults.GradMap, "Remaps brightness to a 3-color ramp.");
            var gs = ColorPick("Dark tone", new Vector3(cfg.GmShadowR, cfg.GmShadowG, cfg.GmShadowB), new Vector3(Defaults.GmShadowR, Defaults.GmShadowG, Defaults.GmShadowB));
            cfg.GmShadowR = gs.X; cfg.GmShadowG = gs.Y; cfg.GmShadowB = gs.Z;
            var gm = ColorPick("Mid tone", new Vector3(cfg.GmMidR, cfg.GmMidG, cfg.GmMidB), new Vector3(Defaults.GmMidR, Defaults.GmMidG, Defaults.GmMidB));
            cfg.GmMidR = gm.X; cfg.GmMidG = gm.Y; cfg.GmMidB = gm.Z;
            var gh = ColorPick("Light tone", new Vector3(cfg.GmHighR, cfg.GmHighG, cfg.GmHighB), new Vector3(Defaults.GmHighR, Defaults.GmHighG, Defaults.GmHighB));
            cfg.GmHighR = gh.X; cfg.GmHighG = gh.Y; cfg.GmHighB = gh.Z;
            DrawGradientChoice(cfg);
        }

        DrawColorTools(cfg);
    }

    private int _curveChan;
    private int _curveDrag = -1;
    private List<string>? _lutFound, _acvFound, _blwFound;
    private List<(string Name, float[] Stops, float[] Alpha)>? _grdFound;
    private string _gradFilter = "";
    private string _lutStatus = "";
    private bool _lutBusy;

    private static readonly (string Name, float[] Pts)[] CurveBuiltins =
    {
        ("Linear", new[] { 0f, 0f, 1f, 1f }),
        ("Gentle S", new[] { 0f, 0f, 0.25f, 0.21f, 0.75f, 0.80f, 1f, 1f }),
        ("Strong S", new[] { 0f, 0f, 0.25f, 0.15f, 0.75f, 0.86f, 1f, 1f }),
        ("Matte (lifted blacks)", new[] { 0f, 0.08f, 0.3f, 0.3f, 1f, 0.97f }),
        ("Faded film", new[] { 0f, 0.12f, 0.5f, 0.5f, 1f, 0.9f }),
        ("Brighten mids", new[] { 0f, 0f, 0.45f, 0.56f, 1f, 1f }),
    };

    private void DrawColorTools(PluginConfig cfg)
    {
        using (var grp = GroupEn("Levels", cfg.EnLevels && cfg.LvAmount > 0f, cfg.EnLevels, v => cfg.EnLevels = v,
                                 zoneGet: () => cfg.ZoneLevels, zoneSet: v => cfg.ZoneLevels = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("Where black and white sit, and how bright the middle is: the first thing a\nflat or murky shot needs.");
            ImGui.PushItemWidth(260f);
            if (ImGui.BeginCombo("##lvpreset", "Presets\u2026"))
            {
                void P(string n, float ib, float iw, float g, float ob, float ow)
                {
                    if (!ImGui.Selectable(n + "##lv")) return;
                    cfg.LvInBlack = ib; cfg.LvInWhite = iw; cfg.LvGamma = g; cfg.LvOutBlack = ob; cfg.LvOutWhite = ow; cfg.EnLevels = true; _dirty = true;
                }
                P("Reset", 0f, 1f, 1f, 0f, 1f);
                P("More contrast", 0.06f, 0.94f, 1f, 0f, 1f);
                P("Brighter middle", 0f, 1f, 1.35f, 0f, 1f);
                P("Darker middle", 0f, 1f, 0.75f, 0f, 1f);
                P("Faded (lifted blacks)", 0f, 1f, 1f, 0.08f, 0.96f);
                P("Crushed shadows", 0.12f, 1f, 1f, 0f, 1f);
                P("Soft print", 0.02f, 1f, 1.1f, 0.05f, 0.92f);
                ImGui.EndCombo();
            }
            ImGui.PopItemWidth();
            DrawLevelsBar(cfg);
            cfg.LvInBlack = Knob("Input black", cfg.LvInBlack, 0f, 0.9f, Defaults.LvInBlack, "Everything this dark or darker becomes black.", "%.3f");
            cfg.LvInWhite = Knob("Input white", cfg.LvInWhite, 0.1f, 1f, Defaults.LvInWhite, "Everything this bright or brighter becomes white.", "%.3f");
            cfg.LvGamma = Knob("Middle", cfg.LvGamma, 0.2f, 3f, Defaults.LvGamma, "Above 1 brightens the middle tones, below darkens them; black and white stay.");
            cfg.LvOutBlack = Knob("Output black", cfg.LvOutBlack, 0f, 0.5f, Defaults.LvOutBlack, "How dark black is allowed to be: raise it for a faded, matte print.", "%.3f");
            cfg.LvOutWhite = Knob("Output white", cfg.LvOutWhite, 0.5f, 1f, Defaults.LvOutWhite, "How bright white is allowed to be.", "%.3f");
            cfg.LvAmount = Knob("Strength##lv", cfg.LvAmount, 0f, 1f, Defaults.LvAmount, "How much of it applies.");
        }

        using (var grp = GroupEn("Colour decision (CDL)", cfg.EnCdl && cfg.CdlAmount > 0f, cfg.EnCdl, v => cfg.EnCdl = v,
                                 zoneGet: () => cfg.ZoneCdl, zoneSet: v => cfg.ZoneCdl = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("The ten numbers colourists pass between programs: slope (gain), offset\n(lift) and power (gamma) for each of red, green and blue, then saturation.");
            ImGui.PushItemWidth(260f);
            if (ImGui.BeginCombo("##cdlpreset", "Presets\u2026"))
            {
                void P(string n, float[] s, float[] o, float[] pw, float sat)
                {
                    if (!ImGui.Selectable(n + "##cdl")) return;
                    cfg.CdlSlopeR = s[0]; cfg.CdlSlopeG = s[1]; cfg.CdlSlopeB = s[2];
                    cfg.CdlOffR = o[0]; cfg.CdlOffG = o[1]; cfg.CdlOffB = o[2];
                    cfg.CdlPowR = pw[0]; cfg.CdlPowG = pw[1]; cfg.CdlPowB = pw[2]; cfg.CdlSat = sat; cfg.EnCdl = true; _dirty = true;
                }
                P("Neutral", new[] { 1f, 1f, 1f }, new[] { 0f, 0f, 0f }, new[] { 1f, 1f, 1f }, 1f);
                P("Warm", new[] { 1.08f, 1.0f, 0.9f }, new[] { 0.01f, 0f, -0.01f }, new[] { 1f, 1f, 1.04f }, 1.05f);
                P("Cool", new[] { 0.92f, 1.0f, 1.08f }, new[] { -0.01f, 0f, 0.02f }, new[] { 1.04f, 1f, 0.97f }, 0.95f);
                P("Teal shadows, warm highlights", new[] { 1.1f, 1.0f, 0.92f }, new[] { -0.02f, 0.01f, 0.04f }, new[] { 1f, 1f, 1f }, 1.05f);
                P("Bleach bypass", new[] { 1.1f, 1.1f, 1.1f }, new[] { -0.03f, -0.03f, -0.03f }, new[] { 1.15f, 1.15f, 1.15f }, 0.45f);
                P("Night", new[] { 0.75f, 0.85f, 1.05f }, new[] { -0.02f, -0.01f, 0.01f }, new[] { 1.2f, 1.15f, 1.05f }, 0.7f);
                P("Golden hour", new[] { 1.15f, 1.02f, 0.85f }, new[] { 0.02f, 0.01f, -0.02f }, new[] { 0.95f, 1f, 1.08f }, 1.1f);
                ImGui.EndCombo();
            }
            ImGui.PopItemWidth();
            var sl = ColorTriple("Slope", new Vector3(cfg.CdlSlopeR, cfg.CdlSlopeG, cfg.CdlSlopeB), 0f, 2f, 1f, "Multiplies each channel: a gain. Above 1 brighter.");
            cfg.CdlSlopeR = sl.X; cfg.CdlSlopeG = sl.Y; cfg.CdlSlopeB = sl.Z;
            var of = ColorTriple("Offset", new Vector3(cfg.CdlOffR, cfg.CdlOffG, cfg.CdlOffB), -0.3f, 0.3f, 0f, "Adds to each channel: lifts or sinks the shadows most.");
            cfg.CdlOffR = of.X; cfg.CdlOffG = of.Y; cfg.CdlOffB = of.Z;
            var pw = ColorTriple("Power", new Vector3(cfg.CdlPowR, cfg.CdlPowG, cfg.CdlPowB), 0.2f, 3f, 1f, "Bends each channel's middle: above 1 darker mids, below brighter.");
            cfg.CdlPowR = pw.X; cfg.CdlPowG = pw.Y; cfg.CdlPowB = pw.Z;
            cfg.CdlSat = Knob("Saturation##cdl", cfg.CdlSat, 0f, 2f, Defaults.CdlSat, "After the three: 0 grey, 1 as it is, 2 doubled.");
            cfg.CdlAmount = Knob("Strength##cdl", cfg.CdlAmount, 0f, 1f, Defaults.CdlAmount, "How much of it applies.");
            if (ImGui.SmallButton("Copy as text##cdlcopy"))
                ImGui.SetClipboardText(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"({cfg.CdlSlopeR:0.####} {cfg.CdlSlopeG:0.####} {cfg.CdlSlopeB:0.####})({cfg.CdlOffR:0.####} {cfg.CdlOffG:0.####} {cfg.CdlOffB:0.####})({cfg.CdlPowR:0.####} {cfg.CdlPowG:0.####} {cfg.CdlPowB:0.####}) sat {cfg.CdlSat:0.####}"));
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Slope, offset and power as a colourist writes them, to paste into a grading program.");
        }

        using (var grp = GroupEn("Curves", cfg.EnCurves && cfg.CurvesAmount > 0f, cfg.EnCurves, v => cfg.EnCurves = v,
                                 zoneGet: () => cfg.ZoneCurves, zoneSet: v => cfg.ZoneCurves = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("Photoshop's curves: a master curve and one per channel. Click to add a\npoint, drag to move it, right-click to remove it.");
            _acvFound ??= GradePresets.PhotoshopPresetFiles(System.IO.Path.Combine("Presets", "Curves"), ".acv").ToList();
            ImGui.PushItemWidth(260f);
            if (ImGui.BeginCombo("##curvepreset", "Presets\u2026"))
            {
                foreach (var b in CurveBuiltins)
                    if (ImGui.Selectable(b.Name + "##cb"))
                    {
                        cfg.CurveRgb = (float[])b.Pts.Clone(); cfg.CurveR = new[] { 0f, 0f, 1f, 1f };
                        cfg.CurveG = new[] { 0f, 0f, 1f, 1f }; cfg.CurveB = new[] { 0f, 0f, 1f, 1f }; _dirty = true;
                    }
                if (_acvFound.Count > 0) { ImGui.Separator(); ImGui.TextDisabled("From your Photoshop"); }
                foreach (var f in _acvFound)
                    if (ImGui.Selectable(System.IO.Path.GetFileNameWithoutExtension(f) + "##acv" + f))
                    {
                        try
                        {
                            var c = GradePresets.ReadAcv(System.IO.File.ReadAllBytes(f));
                            float[] Id() => new[] { 0f, 0f, 1f, 1f };
                            cfg.CurveRgb = c.Count > 0 ? c[0] : Id(); cfg.CurveR = c.Count > 1 ? c[1] : Id();
                            cfg.CurveG = c.Count > 2 ? c[2] : Id(); cfg.CurveB = c.Count > 3 ? c[3] : Id();
                            _dirty = true;
                        }
                        catch { }
                    }
                ImGui.EndCombo();
            }
            ImGui.PopItemWidth();
            ImGui.SameLine();
            if (ImGui.SmallButton("Reset all##curves"))
            {
                cfg.CurveRgb = new[] { 0f, 0f, 1f, 1f }; cfg.CurveR = new[] { 0f, 0f, 1f, 1f };
                cfg.CurveG = new[] { 0f, 0f, 1f, 1f }; cfg.CurveB = new[] { 0f, 0f, 1f, 1f }; _dirty = true;
            }
            string[] chans = { "RGB", "Red", "Green", "Blue" };
            for (int k = 0; k < 4; k++)
            {
                if (k > 0) ImGui.SameLine();
                if (ImGui.RadioButton(chans[k] + "##cch", _curveChan == k)) _curveChan = k;
            }
            var pts = _curveChan switch { 1 => cfg.CurveR, 2 => cfg.CurveG, 3 => cfg.CurveB, _ => cfg.CurveRgb };
            var np = CurveEditor(pts, _curveChan);
            if (np != null)
            {
                switch (_curveChan) { case 1: cfg.CurveR = np; break; case 2: cfg.CurveG = np; break; case 3: cfg.CurveB = np; break; default: cfg.CurveRgb = np; break; }
                _dirty = true;
            }
            cfg.CurvesAmount = Knob("Amount##curves", cfg.CurvesAmount, 0f, 1f, Defaults.CurvesAmount, "How much of the curves to apply.");
        }

        using (var grp = GroupEn("Black & white", cfg.EnBw && cfg.BwAmount > 0f, cfg.EnBw, v => cfg.EnBw = v,
                                 zoneGet: () => cfg.ZoneBw, zoneSet: v => cfg.ZoneBw = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("Photoshop's black & white: how light each colour turns. Reds high and\nblues low is a red filter: skin glows, skies go dark.");
            _blwFound ??= GradePresets.PhotoshopPresetFiles(System.IO.Path.Combine("Presets", "Black and White"), ".blw").ToList();
            ImGui.PushItemWidth(260f);
            if (ImGui.BeginCombo("##bwpreset", "Presets\u2026"))
            {
                if (ImGui.Selectable("Default##bw")) SetBw(cfg, new[] { 0.4f, 0.6f, 0.4f, 0.6f, 0.2f, 0.8f });
                foreach (var f in _blwFound)
                    if (ImGui.Selectable(System.IO.Path.GetFileNameWithoutExtension(f) + "##blw" + f))
                    {
                        try
                        {
                            var (w, tint) = GradePresets.ReadBlw(System.IO.File.ReadAllBytes(f));
                            SetBw(cfg, w);
                            if (tint != null) { cfg.BwTintR = tint[0]; cfg.BwTintG = tint[1]; cfg.BwTintB = tint[2]; cfg.BwTint = 1f; }
                        }
                        catch { }
                    }
                ImGui.EndCombo();
            }
            ImGui.PopItemWidth();
            cfg.BwAmount = Knob("Amount##bw", cfg.BwAmount, 0f, 1f, Defaults.BwAmount, "How far to black and white.");
            cfg.BwReds = Knob("Reds", cfg.BwReds, -2f, 3f, Defaults.BwReds, "How light reds turn.");
            cfg.BwYellows = Knob("Yellows", cfg.BwYellows, -2f, 3f, Defaults.BwYellows, "How light yellows turn.");
            cfg.BwGreens = Knob("Greens", cfg.BwGreens, -2f, 3f, Defaults.BwGreens, "How light greens turn.");
            cfg.BwCyans = Knob("Cyans", cfg.BwCyans, -2f, 3f, Defaults.BwCyans, "How light cyans turn.");
            cfg.BwBlues = Knob("Blues", cfg.BwBlues, -2f, 3f, Defaults.BwBlues, "How light blues turn.");
            cfg.BwMagentas = Knob("Magentas", cfg.BwMagentas, -2f, 3f, Defaults.BwMagentas, "How light magentas turn.");
            cfg.BwTint = Knob("Tint", cfg.BwTint, 0f, 1f, Defaults.BwTint, "Colours the black and white, keeping its tones: sepia, cyanotype, selenium.");
            if (cfg.BwTint > 0f)
            {
                var t = ColorPick("  Tint colour", new Vector3(cfg.BwTintR, cfg.BwTintG, cfg.BwTintB), new Vector3(Defaults.BwTintR, Defaults.BwTintG, Defaults.BwTintB));
                cfg.BwTintR = t.X; cfg.BwTintG = t.Y; cfg.BwTintB = t.Z;
            }
        }

        using (var grp = GroupEn("Gradient overlay", cfg.EnGradOver && cfg.GradOverAmount > 0f, cfg.EnGradOver, v => cfg.EnGradOver = v,
                                 zoneGet: () => cfg.ZoneGradOver, zoneSet: v => cfg.ZoneGradOver = v, maskOnly: true))
        if (grp.Show)
        {
            ImGui.TextDisabled("A gradient laid over the picture through a blend mode: a graduated filter\nthat darkens a bright sky, a sunset wash, a coloured vignette.");
            ImGui.TextUnformatted("Gradient"); ImGui.SameLine(110f);
            DrawGradientBar(cfg.GradOverStops, 160f, 18f, cfg.GradOverAlpha);
            ImGui.SameLine();
            if (ImGui.BeginCombo("##gopick", cfg.GradOverName.Length > 0 ? cfg.GradOverName : "Choose\u2026", ImGuiComboFlags.HeightLarge))
            {
                foreach (var b in GradOverBuiltins)
                {
                    DrawGradientBar(b.Stops, 90f, 14f, b.Alpha); ImGui.SameLine();
                    if (ImGui.Selectable(b.Name + "##gob" + b.Name, b.Name == cfg.GradOverName))
                    {
                        cfg.GradOverStops = (float[])b.Stops.Clone(); cfg.GradOverAlpha = (float[])b.Alpha.Clone(); cfg.GradOverName = b.Name;
                        cfg.GradOverBlend = b.Blend; cfg.EnGradOver = true; _dirty = true;
                    }
                }
                ImGui.Separator();
                LoadPhotoshopGradients();
                ImGui.InputTextWithHint("##gofind", "Search Photoshop's gradients", ref _gradFilter, 48);
                foreach (var g in _grdFound!)
                {
                    if (_gradFilter.Length > 0 && !g.Name.Contains(_gradFilter, StringComparison.OrdinalIgnoreCase)) continue;
                    DrawGradientBar(g.Stops, 90f, 14f, g.Alpha); ImGui.SameLine();
                    if (ImGui.Selectable(g.Name + "##gog" + g.Name, g.Name == cfg.GradOverName))
                    {
                        cfg.GradOverStops = (float[])g.Stops.Clone(); cfg.GradOverAlpha = (float[])g.Alpha.Clone(); cfg.GradOverName = g.Name;
                        cfg.EnGradOver = true; _dirty = true;
                    }
                }
                ImGui.EndCombo();
            }
            int gt = cfg.GradOverType;
            if (ImGui.RadioButton("Linear##go", gt == 0)) { cfg.GradOverType = 0; _dirty = true; }
            ImGui.SameLine();
            if (ImGui.RadioButton("Radial##go", gt == 1)) { cfg.GradOverType = 1; _dirty = true; }
            ImGui.SameLine();
            bool rev = cfg.GradOverReverse; if (ImGui.Checkbox("Reverse##go", ref rev)) { cfg.GradOverReverse = rev; _dirty = true; }
            ImGui.TextUnformatted("Blend"); ImGui.SameLine(110f); ImGui.PushItemWidth(200f);
            string[] modes = { "Normal", "Multiply", "Screen", "Overlay", "Soft light", "Color", "Add (light)" };
            int bm = Math.Clamp(cfg.GradOverBlend, 0, modes.Length - 1);
            if (ImGui.BeginCombo("##goblend", modes[bm]))
            {
                for (int k = 0; k < modes.Length; k++) if (ImGui.Selectable(modes[k], k == bm)) { cfg.GradOverBlend = k; _dirty = true; }
                ImGui.EndCombo();
            }
            ImGui.PopItemWidth();
            cfg.GradOverAmount = Knob("Opacity##go", cfg.GradOverAmount, 0f, 1f, Defaults.GradOverAmount, "How strongly the gradient shows.");
            if (cfg.GradOverType == 0)
            {
                cfg.GradOverAngle = Knob("Angle##go", cfg.GradOverAngle, -180f, 180f, Defaults.GradOverAngle, "Which way it runs. 90 is top to bottom.", "%.0f\u00b0");
                cfg.GradOverPos = Knob("Position##go", cfg.GradOverPos, -1f, 1f, Defaults.GradOverPos, "Where along that way its middle sits.", "%.3f");
                cfg.GradOverLength = Knob("Length##go", cfg.GradOverLength, 0.02f, 3f, Defaults.GradOverLength, "Over how much of the frame it changes.", "%.2f");
            }
            else
            {
                cfg.GradOverCx = Knob("Centre X##go", cfg.GradOverCx, -0.2f, 1.2f, Defaults.GradOverCx, "Where the radial centre is, across.", "%.3f");
                cfg.GradOverCy = Knob("Centre Y##go", cfg.GradOverCy, -0.2f, 1.2f, Defaults.GradOverCy, "Where the radial centre is, down.", "%.3f");
                cfg.GradOverLength = Knob("Radius##go", cfg.GradOverLength, 0.02f, 3f, Defaults.GradOverLength, "How far out it reaches its end.", "%.2f");
            }
        }

        using (var grp = GroupEn("Color lookup (LUT)", cfg.EnLut && cfg.LutName.Length > 0, cfg.EnLut, v => cfg.EnLut = v,
                                 zoneGet: () => cfg.ZoneLut, zoneSet: v => cfg.ZoneLut = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("A 3D LUT (.cube or .3dl): film stocks, a colourist's grade, a show's look.\nYour own files only; they live in the plugin's config folder.");
            var names = LutLibrary.Names();
            string cur = cfg.LutName.Length == 0 ? "None" : System.IO.Path.GetFileNameWithoutExtension(cfg.LutName);
            bool missing = cfg.LutName.Length > 0 && !names.Contains(cfg.LutName);
            ImGui.PushItemWidth(-1f);
            if (ImGui.BeginCombo("##lut", missing ? cur + "  (not on this computer)" : cur))
            {
                if (ImGui.Selectable("None##lutnone", cfg.LutName.Length == 0)) { cfg.LutName = ""; _dirty = true; }
                foreach (var n in names)
                    if (ImGui.Selectable(System.IO.Path.GetFileNameWithoutExtension(n) + "##lut" + n, n == cfg.LutName)) { cfg.LutName = n; cfg.EnLut = true; _dirty = true; }
                ImGui.EndCombo();
            }
            ImGui.PopItemWidth();
            if (missing) ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f), "This look uses a LUT you do not have; add it to see the look as made.");
            cfg.LutAmount = Knob("Amount##lut", cfg.LutAmount, 0f, 1f, Defaults.LutAmount, "How much of the LUT to apply.");
            _lutFound ??= LutLibrary.FindCandidates();
            if (_lutBusy) ImGui.TextDisabled("Adding\u2026");
            else
            {
                if (_lutFound.Count > 0)
                {
                    if (ImGui.SmallButton($"Add the {_lutFound.Count} LUTs found##lutall")) ImportLuts(_lutFound.ToList());
                    if (ImGui.IsItemHovered()) ImGui.SetTooltip("From your Photoshop install and your Downloads:\n" + string.Join("\n", _lutFound.Select(System.IO.Path.GetFileName).Take(30)));
                    ImGui.SameLine();
                }
                if (ImGui.SmallButton("Add a LUT file\u2026##lutpick"))
                    _dialogs.OpenFileDialog("Choose a LUT (.cube or .3dl)", "LUT{.cube,.3dl}", (ok, path) =>
                    {
                        if (ok && !string.IsNullOrWhiteSpace(path)) ImportLuts(new List<string> { path });
                    });
            }
            if (_lutStatus.Length > 0) ImGui.TextDisabled(_lutStatus);
        }
    }

    private void SetBw(PluginConfig cfg, float[] w)
    {
        cfg.BwReds = w[0]; cfg.BwYellows = w[1]; cfg.BwGreens = w[2]; cfg.BwCyans = w[3]; cfg.BwBlues = w[4]; cfg.BwMagentas = w[5];
        cfg.BwTint = 0f; cfg.EnBw = true; _dirty = true;
    }

    private void ImportLuts(List<string> files)
    {
        if (_lutBusy) return;
        _lutBusy = true;
        System.Threading.Tasks.Task.Run(() =>
        {
            int ok = 0; var bad = new List<string>();
            foreach (var f in files) { var (good, msg) = LutLibrary.Import(f); if (good) ok++; else bad.Add(msg); }
            _lutStatus = $"Added {ok} LUT{(ok == 1 ? "" : "s")}." + (bad.Count > 0 ? " Skipped: " + string.Join("; ", bad.Take(3)) : "");
            _lutFound = null;
            _lutBusy = false;
        });
    }

    private float[]? CurveEditor(float[] pts, int chan)
    {
        const float size = 240f;
        var pos = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##curve", new Vector2(size, size), ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight);
        var dl = ImGui.GetWindowDrawList();
        Vector2 ToScreen(float x, float y) => pos + new Vector2(x * size, (1f - y) * size);
        dl.AddRectFilled(pos, pos + new Vector2(size, size), ImGui.GetColorU32(new Vector4(0.09f, 0.09f, 0.11f, 1f)));
        uint grid = ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.08f));
        for (int i = 1; i < 4; i++)
        {
            dl.AddLine(ToScreen(i / 4f, 0f), ToScreen(i / 4f, 1f), grid);
            dl.AddLine(ToScreen(0f, i / 4f), ToScreen(1f, i / 4f), grid);
        }
        dl.AddLine(ToScreen(0, 0), ToScreen(1, 1), ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.15f)));
        var col = chan switch { 1 => new Vector4(1f, 0.35f, 0.35f, 1f), 2 => new Vector4(0.4f, 1f, 0.45f, 1f), 3 => new Vector4(0.45f, 0.6f, 1f, 1f), _ => new Vector4(0.95f, 0.95f, 0.95f, 1f) };
        var table = GradePresets.CurveTable(pts);
        for (int i = 0; i < 255; i += 3)
            dl.AddLine(ToScreen(i / 255f, table[i]), ToScreen(Math.Min(i + 3, 255) / 255f, table[Math.Min(i + 3, 255)]), ImGui.GetColorU32(col), 2f);

        var list = Enumerable.Range(0, pts.Length / 2).Select(i => new Vector2(pts[i * 2], pts[i * 2 + 1])).OrderBy(v => v.X).ToList();
        var m = ImGui.GetMousePos();
        var mp = new Vector2(Math.Clamp((m.X - pos.X) / size, 0f, 1f), Math.Clamp(1f - (m.Y - pos.Y) / size, 0f, 1f));
        int near = -1;
        for (int i = 0; i < list.Count; i++) if (Vector2.Distance(ToScreen(list[i].X, list[i].Y), m) < 9f) near = i;
        bool changed = false;
        if (ImGui.IsItemActivated() && ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            if (near >= 0) _curveDrag = near;
            else if (list.Count < 16) { list.Add(mp); list = list.OrderBy(v => v.X).ToList(); _curveDrag = list.IndexOf(mp); changed = true; }
        }
        if (ImGui.IsItemActive() && _curveDrag >= 0 && _curveDrag < list.Count && ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            float lo = _curveDrag > 0 ? list[_curveDrag - 1].X + 0.01f : 0f;
            float hi = _curveDrag < list.Count - 1 ? list[_curveDrag + 1].X - 0.01f : 1f;
            var np = new Vector2(Math.Clamp(mp.X, lo, hi), mp.Y);
            if (np != list[_curveDrag]) { list[_curveDrag] = np; changed = true; }
        }
        if (!ImGui.IsItemActive()) _curveDrag = -1;
        if (ImGui.IsItemHovered() && ImGui.IsMouseClicked(ImGuiMouseButton.Right) && near >= 0 && list.Count > 2)
        {
            list.RemoveAt(near); changed = true;
        }
        for (int i = 0; i < list.Count; i++)
        {
            var c = ToScreen(list[i].X, list[i].Y);
            dl.AddCircleFilled(c, i == near || i == _curveDrag ? 6f : 4.5f, ImGui.GetColorU32(col));
            dl.AddCircle(c, i == near || i == _curveDrag ? 6f : 4.5f, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.8f)));
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip($"in {mp.X * 255:0}  out {table[(int)(mp.X * 255)] * 255:0}");
        if (!changed) return null;
        var outp = new float[list.Count * 2];
        for (int i = 0; i < list.Count; i++) { outp[i * 2] = list[i].X; outp[i * 2 + 1] = list[i].Y; }
        return outp;
    }

    private void DrawGradientChoice(PluginConfig cfg)
    {
        ImGui.Spacing();
        ImGui.TextUnformatted("Gradient"); ImGui.SameLine(110f);
        DrawGradientBar(cfg.GradMapStops.Length >= 8 ? cfg.GradMapStops : new[]
        {
            0f, cfg.GmShadowR, cfg.GmShadowG, cfg.GmShadowB, 0.5f, cfg.GmMidR, cfg.GmMidG, cfg.GmMidB, 1f, cfg.GmHighR, cfg.GmHighG, cfg.GmHighB,
        }, 200f, 18f);
        ImGui.SameLine();
        if (ImGui.BeginCombo("##gradpick", cfg.GradMapStops.Length >= 8 ? cfg.GradMapName : "The three tones above", ImGuiComboFlags.HeightLarge))
        {
            if (ImGui.Selectable("The three tones above##g3", cfg.GradMapStops.Length < 8)) { cfg.GradMapStops = Array.Empty<float>(); cfg.GradMapName = ""; _dirty = true; }
            LoadPhotoshopGradients();
            ImGui.InputTextWithHint("##gradfind", "Search gradients", ref _gradFilter, 48);
            foreach (var g in _grdFound)
            {
                if (_gradFilter.Length > 0 && !g.Name.Contains(_gradFilter, StringComparison.OrdinalIgnoreCase)) continue;
                DrawGradientBar(g.Stops, 90f, 14f);
                ImGui.SameLine();
                if (ImGui.Selectable(g.Name + "##grd" + g.Name, g.Name == cfg.GradMapName))
                {
                    cfg.GradMapStops = (float[])g.Stops.Clone(); cfg.GradMapName = g.Name;
                    if (cfg.GradMap <= 0f) cfg.GradMap = 1f;
                    _dirty = true;
                }
            }
            if (_grdFound.Count == 0) ImGui.TextDisabled("No Photoshop or Krita gradients found on this computer.");
            ImGui.EndCombo();
        }
    }

    private void LoadPhotoshopGradients()
    {
        if (_grdFound != null) return;
        _grdFound = new List<(string, float[], float[])>();
        foreach (var f in GradePresets.PhotoshopPresetFiles("Required", ".grd").Concat(GradePresets.PhotoshopPresetFiles("Presets", ".grd")))
        {
            try { _grdFound.AddRange(GradePresets.ReadGrd(System.IO.File.ReadAllBytes(f))); } catch { }
        }
        try { _grdFound.AddRange(KritaResources.Gradients()); } catch { }
        _grdFound = _grdFound.GroupBy(g => g.Name).Select(g => g.First()).ToList();
    }

    private static readonly (string Name, float[] Stops, float[] Alpha, int Blend)[] GradOverBuiltins =
    {
        ("Sky darkener", new[] { 0f, 0.05f, 0.07f, 0.12f, 1f, 0.05f, 0.07f, 0.12f }, new[] { 0f, 0.85f, 1f, 0f }, 1),
        ("Sunset wash", new[] { 0f, 1f, 0.55f, 0.25f, 1f, 0.55f, 0.25f, 0.55f }, new[] { 0f, 0.8f, 1f, 0f }, 4),
        ("Teal to orange", new[] { 0f, 0.1f, 0.55f, 0.6f, 1f, 1f, 0.55f, 0.2f }, Array.Empty<float>(), 4),
        ("Golden hour glow", new[] { 0f, 1f, 0.8f, 0.45f, 1f, 1f, 0.8f, 0.45f }, new[] { 0f, 0.7f, 1f, 0f }, 2),
        ("Night blue", new[] { 0f, 0.1f, 0.18f, 0.45f, 1f, 0.1f, 0.18f, 0.45f }, new[] { 0f, 0f, 1f, 0.9f }, 1),
        ("Ground shadow", new[] { 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f }, new[] { 0f, 0f, 1f, 0.7f }, 1),
    };

    private static void DrawGradientBar(float[] stops, float w, float h, float[]? alpha = null)
    {
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(w, h));
        var t = GradePresets.GradientTable(stops, 64);
        var at = GradePresets.AlphaTable(alpha ?? Array.Empty<float>(), 64);
        var dl = ImGui.GetWindowDrawList();
        for (int i = 0; i < (int)(w / 6f); i++)
            dl.AddRectFilled(pos + new Vector2(i * 6f, 0f), pos + new Vector2(Math.Min(i * 6f + 6f, w), h),
                ImGui.GetColorU32(i % 2 == 0 ? new Vector4(0.35f, 0.35f, 0.35f, 1f) : new Vector4(0.55f, 0.55f, 0.55f, 1f)));
        for (int i = 0; i < 63; i++)
        {
            uint a = ImGui.GetColorU32(new Vector4(t[i * 3], t[i * 3 + 1], t[i * 3 + 2], at[i]));
            uint b = ImGui.GetColorU32(new Vector4(t[(i + 1) * 3], t[(i + 1) * 3 + 1], t[(i + 1) * 3 + 2], at[i + 1]));
            dl.AddRectFilledMultiColor(pos + new Vector2(w * i / 63f, 0), pos + new Vector2(w * (i + 1) / 63f, h), a, b, b, a);
        }
    }

    private void FxBody(PluginConfig cfg)
    {

        using (var grp = GroupEn("Stylize", cfg.EdgeAura > 0f || cfg.Iridescent > 0f, cfg.EnStylize, v => cfg.EnStylize = v, zoneGet: () => cfg.ZoneStylize, zoneSet: v => cfg.ZoneStylize = v))
        if (grp.Show)
        {
            cfg.EdgeAura = Knob("Edge aura", cfg.EdgeAura, 0f, 2f, Defaults.EdgeAura, "Glowing outline on edges.");
            cfg.EdgeWidth = Knob("Edge width", cfg.EdgeWidth, 1f, 4f, Defaults.EdgeWidth);
            cfg.EdgeThreshold = Knob("Edge sensitivity", cfg.EdgeThreshold, 0.01f, 0.3f, Defaults.EdgeThreshold, null, "%.3f");
            var ec = ColorPick("Aura color", new Vector3(cfg.EdgeR, cfg.EdgeG, cfg.EdgeB), new Vector3(Defaults.EdgeR, Defaults.EdgeG, Defaults.EdgeB));
            cfg.EdgeR = ec.X; cfg.EdgeG = ec.Y; cfg.EdgeB = ec.Z;
            ImGui.Spacing();
            cfg.Iridescent = Knob("Iridescent sheen", cfg.Iridescent, 0f, 1f, Defaults.Iridescent, "Oil-slick rainbow sheen.");
            cfg.IridFreq = Knob("Sheen bands", cfg.IridFreq, 1f, 8f, Defaults.IridFreq);
            cfg.IridShift = Knob("Sheen hue", cfg.IridShift, 0f, 6.28f, Defaults.IridShift);
            ImGui.Spacing();
            cfg.CausticsAmt = Knob("Aether caustics", cfg.CausticsAmt, 0f, 1f, Defaults.CausticsAmt, "Rippling underwater-light pattern.");
            cfg.CausticsScale = Knob("Caustics scale", cfg.CausticsScale, 2f, 24f, Defaults.CausticsScale);
            var cc = ColorPick("Caustics color", new Vector3(cfg.CausticsR, cfg.CausticsG, cfg.CausticsB), new Vector3(Defaults.CausticsR, Defaults.CausticsG, Defaults.CausticsB));
            cfg.CausticsR = cc.X; cfg.CausticsG = cc.Y; cfg.CausticsB = cc.Z;
            ImGui.Spacing();
            cfg.KuwaharaAmt = Knob("Oil paint (Kuwahara)", cfg.KuwaharaAmt, 0f, 1f, Defaults.KuwaharaAmt, "Painterly oil-paint look. Heavy — use sparingly.");
            cfg.KuwaharaRadius = Knob("Brush size", cfg.KuwaharaRadius, 1f, 5f, Defaults.KuwaharaRadius, null, "%.0f");
            cfg.KuwaharaFlow = Knob("Brush follows form", cfg.KuwaharaFlow, 0f, 1f, Defaults.KuwaharaFlow,
                "Turns the brush to run ALONG the picture\u2019s own direction instead of straight\n" +
                "up and down.\n\n" +
                "At 0 this is the plain filter, which smears across hair and cloth and comes\n" +
                "out looking like plastic. Raise it and the strokes follow the form, which is\n" +
                "what makes it read as paint. Costs nothing extra \u2014 the same samples, taken\n" +
                "somewhere better.");
        }

        using (var grp = GroupEn("Ink / line work", cfg.InkAmount > 0f, cfg.EnInk, v => cfg.EnInk = v,
                                 zoneGet: () => cfg.ZoneInk, zoneSet: v => cfg.ZoneInk = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("Lines pulled out of the picture, not faked with contrast.");
            cfg.InkAmount = Knob("Ink", cfg.InkAmount, 0f, 1f, Defaults.InkAmount,
                "Master strength. 0 skips the whole thing, including its two pre-passes.\n\n" +
                "Clarity and Sharpen were what the comic and print looks used for ink before\n" +
                "this existed. They do not draw lines — they raise the contrast of everything,\n" +
                "which is why those looks came out crunchy rather than drawn.");
            if (cfg.InkAmount > 0f)
            {
                cfg.InkRadius = Knob("  Stroke scale", cfg.InkRadius, 0.4f, 4f, Defaults.InkRadius,
                    "Blur radius in pixels. Small catches fine detail, large keeps only big forms.");
                cfg.InkGate = Knob("  Shape vs texture", cfg.InkGate, 0f, 0.04f, Defaults.InkGate,
                    "How strong an edge must be before it earns a stroke.\n\n" +
                    "Stone, wood grain and cloth weave are edges too, and inking them covers the\n" +
                    "picture in speckle. Raise this until only silhouettes, folds and features draw.",
                    "%.3f");
                cfg.InkCoherence = Knob("  Stroke continuity", cfg.InkCoherence, 0f, 1f, Defaults.InkCoherence,
                    "Smears the ink ALONG each edge, so dashes join into lines and lone specks\n" +
                    "disappear. This is what makes it read as drawn rather than edge-detected.");
                cfg.InkSoft = Knob("  Edge hardness", cfg.InkSoft, 20f, 400f, Defaults.InkSoft,
                    "Low is a soft pencil, high is a hard pen.", "%.0f");
                cfg.InkThresh = Knob("  Threshold", cfg.InkThresh, -0.05f, 0.05f, Defaults.InkThresh,
                    "Where ink starts. Lower draws more.", "%.3f");
                cfg.InkTau = Knob("  Selectivity", cfg.InkTau, 0.90f, 1.0f, Defaults.InkTau,
                    "How much of the wider blur is subtracted. Near 1 keeps only true edges;\n" +
                    "lower lets broad tonal shifts darken too, which reads as shading.", "%.3f");
                cfg.InkPaper = Knob("  Paper", cfg.InkPaper, 0f, 1f, Defaults.InkPaper,
                    "Bleaches the picture toward white before the ink lands, so the result reads\n" +
                    "as a drawing on paper rather than lines over a photograph.");
                var ic = ColorPick("  Ink color", new Vector3(cfg.InkR, cfg.InkG, cfg.InkB),
                                   new Vector3(Defaults.InkR, Defaults.InkG, Defaults.InkB));
                cfg.InkR = ic.X; cfg.InkG = ic.Y; cfg.InkB = ic.Z;
            }
        }

        using (var grp = GroupEn("Cel shading", cfg.CelAmount > 0f, cfg.EnCel, v => cfg.EnCel = v,
                                 zoneGet: () => cfg.ZoneCel, zoneSet: v => cfg.ZoneCel = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("Flat tone bands, the way a painted cel has three or four values.");
            cfg.CelAmount = Knob("Cel", cfg.CelAmount, 0f, 1f, Defaults.CelAmount,
                "How far toward flat tone.\n\n" +
                "This is the one thing that separates a drawing from a graded photograph:\n" +
                "a cel has a handful of values and nothing between them, so light stops at\n" +
                "an edge instead of falling off across a cheek. Tints, rims and outlines\n" +
                "all leave the photograph\u2019s own shading underneath.");
            if (cfg.CelAmount > 0f)
            {
                cfg.CelSteps = Knob("  Bands", cfg.CelSteps, 2f, 8f, Defaults.CelSteps,
                    "How many values the picture is reduced to. Three to five is where cel\n" +
                    "shading lives; past six it stops reading as drawn.", "%.0f");
                cfg.CelSoft = Knob("  Step softness", cfg.CelSoft, 0f, 1f, Defaults.CelSoft,
                    "0 is a hard edge between bands, like ink on acetate. A little softness\n" +
                    "survives resizing and compression without turning back into a gradient.");
                cfg.CelChroma = Knob("  Colour lift", cfg.CelChroma, 0f, 0.6f, Defaults.CelChroma,
                    "Flat colour is saturated colour \u2014 a cel\u2019s fill is a swatch, not an\n" +
                    "average. Raises chroma as the gradient goes away.");
                cfg.CelTint = Knob("  Shadow tint", cfg.CelTint, 0f, 1f, Defaults.CelTint,
                    "Painted shadow has a colour of its own rather than being a darker copy\n" +
                    "of the fill. Cool violet by default.");
                var ct = ColorPick("  Shadow color", new Vector3(cfg.CelTintR, cfg.CelTintG, cfg.CelTintB),
                                   new Vector3(Defaults.CelTintR, Defaults.CelTintG, Defaults.CelTintB));
                cfg.CelTintR = ct.X; cfg.CelTintG = ct.Y; cfg.CelTintB = ct.Z;
            }
        }

        using (var grp = GroupEn("Technicolor", cfg.TechniAmount > 0f || cfg.Techni2Amount > 0f,
                                 cfg.EnTechnicolor, v => cfg.EnTechnicolor = v,
                                 zoneGet: () => cfg.ZoneTechnicolor, zoneSet: v => cfg.ZoneTechnicolor = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("Three-strip dye transfer: the 1930s process, reds toward pink.");
            cfg.TechniAmount = Knob("Technicolor", cfg.TechniAmount, 0f, 1f, Defaults.TechniAmount,
                "The classic one. Three dye negatives are built from pairs of channels and\n" +
                "multiplied together, which is what stacked dye layers physically do — and\n" +
                "it is why reds come back as pinks rather than simply getting warmer.\n\n" +
                "Because it is a PRODUCT, its slope is steep: it magnifies whatever small\n" +
                "variation you hand it. On a clean capture that is the look. On a frame that\n" +
                "already has faint banding in a smooth sky, it will find it and enlarge it.");
            if (cfg.TechniAmount > 0f)
            {
                cfg.TechniPower = Knob("  Dye power", cfg.TechniPower, 0.5f, 8f, Defaults.TechniPower,
                    "Divides the negatives before they are filtered, so HIGHER is subtler.\n" +
                    "4 is the SweetFX default and a sensible place to stay.", "%.2f");
                var neg = ColorPick("  Negative density",
                                    new Vector3(cfg.TechniNegR, cfg.TechniNegG, cfg.TechniNegB),
                                    new Vector3(Defaults.TechniNegR, Defaults.TechniNegG, Defaults.TechniNegB));
                cfg.TechniNegR = neg.X; cfg.TechniNegG = neg.Y; cfg.TechniNegB = neg.Z;
            }
            ImGui.Spacing();
            cfg.Techni2Amount = Knob("Technicolor II", cfg.Techni2Amount, 0f, 1f, Defaults.Techni2Amount,
                "A different simulation of the same process. Instead of filtering, it\n" +
                "subtracts cross-channel products, which deepens colour rather than tinting\n" +
                "it. Runs BEFORE the one above, and the two stack hard — start with one.");
            if (cfg.Techni2Amount > 0f)
            {
                cfg.Techni2Color = Knob("  Dye intensity", cfg.Techni2Color, 0f, 1f, Defaults.Techni2Color,
                    "Higher is darker and more intense.");
                cfg.Techni2Bright = Knob("  Brightness", cfg.Techni2Bright, 0.5f, 1.5f, Defaults.Techni2Bright,
                    "It darkens by default; this buys some back.");
                cfg.Techni2Sat = Knob("  Saturation", cfg.Techni2Sat, 0f, 1.5f, Defaults.Techni2Sat,
                    "This pass overshoots colour, so it ships with its own way back.\n" +
                    "1 leaves it alone, below 1 pulls toward grey.");
            }
        }

        using (var grp = GroupEn("Halftone / screentone", cfg.HalftoneAmt > 0f, cfg.EnHalftone,
                                 v => cfg.EnHalftone = v,
                                 zoneGet: () => cfg.ZoneHalftone, zoneSet: v => cfg.ZoneHalftone = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("A printed screen: dots on a rotated lattice, sized by tone.");
            Combo("Screen", "##htmode", UiHalftoneMode, cfg.HalftoneMode, v => cfg.HalftoneMode = v);
            cfg.HalftoneAmt = Knob("Amount", cfg.HalftoneAmt, 0f, 1f, Defaults.HalftoneAmt,
                "How far toward the printed version. Part way keeps the photograph underneath,\n" +
                "which is what a tinted comic page looks like.");
            if (cfg.HalftoneAmt > 0f)
            {
                cfg.HalftonePitch = Knob("  Pitch", cfg.HalftonePitch, 2f, 16f, Defaults.HalftonePitch,
                    "Dot spacing in pixels. Small is a fine magazine screen, large is newsprint\n" +
                    "or a photocopy. Remember it is in PIXELS, so a 2x export halves it visually.",
                    "%.1f");
                if (cfg.HalftoneMode != 1)
                    cfg.HalftoneAngle = Knob("  Angle", cfg.HalftoneAngle, 0f, 90f, Defaults.HalftoneAngle,
                        "Screen angle in degrees.\n\n" +
                        "Keep it off 0 and 90: there the dots line up with the pixel grid and the\n" +
                        "screen reads as a wire mesh over the picture. Printers use 15 to 45.\n" +
                        "CMY sets its own three angles and ignores this.", "%.0f");
                cfg.HalftoneSoft = Knob("  Dot edge", cfg.HalftoneSoft, 0.05f, 1f, Defaults.HalftoneSoft,
                    "Hard is crisp litho, soft is toner or a bad photocopy.");
                if (cfg.HalftoneMode != 1)
                {
                    var hi = ColorPick("  Ink", new Vector3(cfg.HtInkR, cfg.HtInkG, cfg.HtInkB),
                                       new Vector3(Defaults.HtInkR, Defaults.HtInkG, Defaults.HtInkB));
                    cfg.HtInkR = hi.X; cfg.HtInkG = hi.Y; cfg.HtInkB = hi.Z;
                    var hp = ColorPick("  Paper", new Vector3(cfg.HtPaperR, cfg.HtPaperG, cfg.HtPaperB),
                                       new Vector3(Defaults.HtPaperR, Defaults.HtPaperG, Defaults.HtPaperB));
                    cfg.HtPaperR = hp.X; cfg.HtPaperG = hp.Y; cfg.HtPaperB = hp.Z;
                }
            }
        }

        using (var grp = GroupEn("Analog / CRT horror", cfg.VhsStatic > 0f || cfg.VhsScan > 0f || cfg.VhsDropout > 0f || cfg.VhsRoll > 0f || cfg.VhsDesat > 0f || cfg.VhsVignette > 0f, cfg.EnVhs, v => cfg.EnVhs = v, zoneGet: () => cfg.ZoneVhs, zoneSet: v => cfg.ZoneVhs = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("Tip: the 'Dead Channel' preset (Background tab) sets this up.");
            cfg.VhsStatic = Knob("Static / snow", cfg.VhsStatic, 0f, 1f, Defaults.VhsStatic, "TV snow, in patches where the signal drops out.");
            cfg.VhsScan = Knob("Scanlines", cfg.VhsScan, 0f, 1f, Defaults.VhsScan, "Dark CRT scanlines.");
            if (cfg.VhsScan > 0f)
                cfg.VhsScanCount = Knob("Scanline density", cfg.VhsScanCount, 60f, 600f, Defaults.VhsScanCount, "Number of scanlines.", "%.0f");
            cfg.VhsDropout = Knob("Dropout tears", cfg.VhsDropout, 0f, 1f, Defaults.VhsDropout, "Horizontal tracking tears / signal dropout on scattered rows.");
            cfg.VhsRoll = Knob("Rolling bar", cfg.VhsRoll, 0f, 1f, Defaults.VhsRoll, "A bright vertical-hold band across the picture.");
            if (cfg.VhsRoll > 0f)
                cfg.VhsRollPos = Knob("Bar position", cfg.VhsRollPos, 0f, 1f, Defaults.VhsRollPos, "Vertical position of the rolling bar.");
            cfg.VhsDesat = Knob("Signal wash", cfg.VhsDesat, 0f, 1f, Defaults.VhsDesat, "Desaturate toward a sickly, washed-out broadcast.");
            cfg.VhsVignette = Knob("CRT vignette", cfg.VhsVignette, 0f, 1f, Defaults.VhsVignette, "Heavy darkening toward the corners.");
        }

        using (var grp = GroupEn("Magitek HUD", cfg.HudIntensity > 0f, cfg.EnHud, v => cfg.EnHud = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("A targeting-visor overlay over the whole frame (like the 'Magitek HUD' preset).");
            ImGui.TextDisabled("The preset's reticle/scanner are movable layers — see 'Elements' (Overlays tab).");
            cfg.HudIntensity = Knob("Intensity", cfg.HudIntensity, 0f, 2f, Defaults.HudIntensity, "Master brightness of the HUD (0 = off).");
            var hc = ColorPick("Color", new Vector3(cfg.HudR, cfg.HudG, cfg.HudB), new Vector3(Defaults.HudR, Defaults.HudG, Defaults.HudB));
            cfg.HudR = hc.X; cfg.HudG = hc.Y; cfg.HudB = hc.Z;
            cfg.HudScale = Knob("Element scale", cfg.HudScale, 0f, 1.5f, Defaults.HudScale, "Size of the HUD elements.");
            cfg.HudFrame = Knob("Frame & scales", cfg.HudFrame, 0f, 1f, Defaults.HudFrame, "Corner brackets, rangefinder scale and telemetry bars.");
            cfg.HudReticle = Knob("Reticle", cfg.HudReticle, 0f, 1f, Defaults.HudReticle, "Centre targeting reticle (ring, ticks, lock-box).");
            cfg.HudRadar = Knob("Radar", cfg.HudRadar, 0f, 1f, Defaults.HudRadar, "Corner radar scope with a sweeping line (animates).");
            cfg.HudHex = Knob("Tech mesh", cfg.HudHex, 0f, 1f, Defaults.HudHex, "Faint hex-like grid over the frame.");
            cfg.HudScanline = Knob("Scanlines", cfg.HudScanline, 0f, 1f, Defaults.HudScanline, "Visor scanlines.");
            cfg.HudFlicker = Knob("Flicker", cfg.HudFlicker, 0f, 1f, Defaults.HudFlicker, "Subtle signal flicker (animates).");
            cfg.HudChroma = Knob("Visor edge", cfg.HudChroma, 0f, 1f, Defaults.HudChroma, "Darken + tint toward the HUD colour at the frame edges.");
        }

        using (var grp = GroupEn("Underwater", cfg.UwTint > 0f || cfg.UwCaustic > 0f || cfg.UwMotes > 0f || cfg.UwShafts > 0f || cfg.UwFog > 0f, cfg.EnUnderwater, v => cfg.EnUnderwater = v, zoneGet: () => cfg.ZoneUnderwater, zoneSet: v => cfg.ZoneUnderwater = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("Submerges the whole frame — including the character.");
            cfg.UwTint = Knob("Water tint", cfg.UwTint, 0f, 1f, Defaults.UwTint, "Blue-green colour cast over everything.");
            if (cfg.UwTint > 0f)
            {
                var wc = ColorPick("Water color", new Vector3(cfg.UwTintR, cfg.UwTintG, cfg.UwTintB), new Vector3(Defaults.UwTintR, Defaults.UwTintG, Defaults.UwTintB));
                cfg.UwTintR = wc.X; cfg.UwTintG = wc.Y; cfg.UwTintB = wc.Z;
            }
            cfg.UwFog = Knob("Depth fog", cfg.UwFog, 0f, 1f, Defaults.UwFog, "Distant geometry dissolves into the water (needs depth).");
            cfg.UwCaustic = Knob("Caustics", cfg.UwCaustic, 0f, 1f, Defaults.UwCaustic, "Rippling refracted light dancing over the whole scene.");
            cfg.UwShafts = Knob("Light shafts", cfg.UwShafts, 0f, 1f, Defaults.UwShafts, "God-rays from the surface, over everything.");
            cfg.UwMotes = Knob("Marine snow", cfg.UwMotes, 0f, 1f, Defaults.UwMotes, "Faint floating particles drifting in the water.");
        }

        ImGui.TextDisabled("Particles & orbs — in progress, not in this build yet.");

        DrawPattern(cfg);
        DrawPixelArt(cfg);
    }

    private static (bool c2, bool c3, string c3role, bool scaleX, bool scaleY, bool angle, bool hardness, bool offset, bool ramp) BgCaps(int s)
    {
        switch (s)
        {
            case 1:  return (false, false, "", false, false, false, false, false, false);
            case 2: case 4: case 8: return (true, true, "middle stop", false, false, false, true, true, true);
            case 3:  return (true, true, "middle stop", false, false, false, true, true, true);
            case 12: return (true, true, "middle ring", true, false, true, true, true, true);
            case 13: return (true, true, "mid tone", true, true, false, true, true, true);
            case 5:  return (true, true, "middle band", true, false, true, false, true, false);
            case 9:  return (true, true, "middle arm", true, false, true, false, true, false);
            case 11: return (true, true, "middle ray", true, false, true, false, true, false);
            case 6:  return (true, true, "grout lines", true, true, false, false, true, false);
            case 7:  return (true, true, "dot ring", true, true, false, false, true, false);
            case 10: return (true, true, "intersections", true, true, false, false, true, false);
            case 14: return (true, true, "mid cloud", true, false, false, false, true, true);
            case 15: return (false, false, "", false, false, false, false, false, false);
            case 16: return (true, true, "vein tone", true, false, false, false, true, true);
            case 17: return (true, true, "water mid", true, false, false, false, true, true);
            case 18: return (true, true, "aurora mid", true, false, false, false, true, true);
            case 19: return (true, true, "sky mid", true, true, false, false, true, true);
            case 20: return (true, true, "sky mid", true, true, false, false, true, true);
            case 21: return (true, true, "sky mid", true, true, false, false, true, true);
            case 22: return (true, true, "ember mid", true, true, false, false, true, true);
            case 23: return (true, true, "dusk mid", true, false, false, false, true, true);
            case 24: return (true, true, "sky mid", true, true, false, false, true, true);
            case 25: return (true, true, "pale mid", true, true, false, false, true, true);
            case 26: return (true, true, "gradient mid", true, true, true, true, true, true);
            case 27: return (true, true, "gradient mid", true, true, true, true, true, true);
            case 28: return (true, true, "sky mid", true, true, false, false, true, true);
            case 29: return (true, false, "", true, true, false, false, true, false);
            default: return (true, true, "third colour", true, true, true, true, true, false);
        }
    }

    private void OverlaysBody(PluginConfig cfg)
    {

        if (Group("Composition guides", cfg.ShowGuides))
        {
            ImGui.TextDisabled("Overlay lines drawn straight on the game (in gpose) — visible\nwhile you pose, even with live preview off.");
            var sg = cfg.ShowGuides;
            if (ImGui.Checkbox("Show guides", ref sg)) { cfg.ShowGuides = sg; _dirty = true; }
            if (cfg.ShowGuides)
            {
                var t3 = cfg.GuideThirds; if (ImGui.Checkbox("Rule of thirds", ref t3)) { cfg.GuideThirds = t3; _dirty = true; }
                ImGui.SameLine(); var gr = cfg.GuideGolden; if (ImGui.Checkbox("Golden ratio", ref gr)) { cfg.GuideGolden = gr; _dirty = true; }
                var cc = cfg.GuideCenter; if (ImGui.Checkbox("Center cross", ref cc)) { cfg.GuideCenter = cc; _dirty = true; }
                ImGui.SameLine(); var hz = cfg.GuideHorizon; if (ImGui.Checkbox("Level / horizon", ref hz)) { cfg.GuideHorizon = hz; _dirty = true; }
                var dg = cfg.GuideDiagonals; if (ImGui.Checkbox("Diagonals", ref dg)) { cfg.GuideDiagonals = dg; _dirty = true; }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip("Corner to corner. Lines along these lead the eye and add energy.");
                ImGui.SameLine(); var tr = cfg.GuideTriangle; if (ImGui.Checkbox("Golden triangles", ref tr)) { cfg.GuideTriangle = tr; _dirty = true; }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip("For a pose that leans: follow the long line, and put the face where a short one meets it.");
                var sp = cfg.GuideSpiral; if (ImGui.Checkbox("Golden spiral", ref sp)) { cfg.GuideSpiral = sp; _dirty = true; }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip("The face goes where it coils; the rest of the scene follows the curve in.");
                ImGui.SameLine(); var em = cfg.GuideMargin; if (ImGui.Checkbox("Edge margin", ref em)) { cfg.GuideMargin = em; _dirty = true; }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip("Keep bright or busy things out of the band between this frame and the edge,\nand feet and hands from just touching it.");
                if (cfg.GuideSpiral || cfg.GuideTriangle)
                {
                    if (Theme.Chip("Turn the spiral / triangles##guideturn", false, "Step through the ways it can face.")) { cfg.GuideTurn = (cfg.GuideTurn + 1) & 3; _dirty = true; }
                }
                if (cfg.GuideHorizon)
                    cfg.GuideHorizonY = Knob("Horizon height", cfg.GuideHorizonY, 0f, 1f, 0.5f, "Vertical position of the level line.");
                cfg.GuideOpacity = Knob("Guide opacity", cfg.GuideOpacity, 0.1f, 1f, 1f, "Opacity of the guide lines.");
            }
            if (Theme.Chip("Blur check##guides", cfg.DebugShowBlur, BlurCheckTip)) ToggleBlurCheck(cfg);
            if (cfg.DebugShowBlur) ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f), "The blur check is on. Click it again to see the shot.");
            ImGui.Spacing();
        }

        DrawTextGroup(cfg);

        DrawElementsGroup(cfg);

        DrawPaintLayer(cfg, 1);
        DrawPaintLayer(cfg, 2);
    }

    private void BackgroundBody(PluginConfig cfg)
    {

        if (!_live.DepthAvailable)
            ImGui.TextDisabled(_live.Enabled ? "Depth not available yet…" : "Enable live preview to use background effects.");

        using (var grp = GroupEn("Background style", cfg.BgRecolor > 0f && cfg.BgStyle > 0, cfg.EnBackdrop, v => cfg.EnBackdrop = v, true,
                              zoneGet: () => cfg.ZoneBackdrop, zoneSet: v => cfg.ZoneBackdrop = v, maskOnly: true))
        if (grp.Show) DrawBgStyleGroup(cfg);

        using (var grp = GroupEn("Edge integration", cfg.EdgeErode > 0f || cfg.EdgeDespill > 0f || cfg.EdgeWrap > 0f, cfg.EnEdge, v => cfg.EnEdge = v))
        if (grp.Show)
        {
            if (!_live.DepthAvailable) ImGui.TextDisabled("Needs depth — enable live preview in gpose.");
            ImGui.TextDisabled("Blends the character INTO the background instead of pasting them on.\nThe bright outline you get around a cutout is the old background still\nstuck to the anti-aliased edge pixels — this removes it and lets the new\nbackdrop's light spill onto the rim. Needs a background style active.");
            cfg.EdgeErode = Knob("Trim fringe", cfg.EdgeErode, 0f, 1f, Defaults.EdgeErode, "Eats the contaminated rim so the backdrop replaces it outright. The direct fix for a bright outline tracing the hair and limbs.");
            cfg.EdgeDespill = Knob("Despill", cfg.EdgeDespill, 0f, 1f, Defaults.EdgeDespill, "Repaints whatever fringe is left with clean colour from just inside the subject, instead of the old background's colour.");
            cfg.EdgeWrap = Knob("Light wrap", cfg.EdgeWrap, 0f, 1f, Defaults.EdgeWrap, "Lets the backdrop's light spill onto the subject's edge — the compositing trick that makes subject and background look lit by the same room.");
            if (cfg.EdgeWrap > 0f || cfg.EdgeDespill > 0f || cfg.EdgeErode > 0f)
                cfg.EdgeWrapWidth = Knob("Reach", cfg.EdgeWrapWidth, 0f, 1f, Defaults.EdgeWrapWidth, "How far in from the silhouette the trim / despill / wrap reach.");
        }

        using (var grp = GroupEn("Background push", cfg.BgPushStrength > 0f, cfg.EnSubjectIso, v => cfg.EnSubjectIso = v, true, zoneGet: () => cfg.ZoneBgPush, zoneSet: v => cfg.ZoneBgPush = v))
        if (grp.Show)
        {
            cfg.BgPushStrength = Knob("Background push", cfg.BgPushStrength, 0f, 1f, Defaults.BgPushStrength, "Desaturate + darken the background so your subject pops.");
            cfg.BgPushStart = Knob("Push start", cfg.BgPushStart, 0f, 1f, Defaults.BgPushStart, "How far out the push begins.");
        }

        using (var grp = GroupEn("Background blur", cfg.BgBlur > 0f, cfg.EnBgBlur, v => cfg.EnBgBlur = v, zoneGet: () => cfg.ZoneBgBlur, zoneSet: v => cfg.ZoneBgBlur = v))
        if (grp.Show)
        {
            cfg.BgBlur = Knob("Background blur", cfg.BgBlur, 0f, 1f, Defaults.BgBlur, "Blurs the far background (portrait bokeh); the subject stays sharp.");
            cfg.BgBlurStart = Knob("Blur start", cfg.BgBlurStart, 0f, 0.5f, Defaults.BgBlurStart, "How far out the blur begins.");
            ImGui.TextDisabled("Blur spread is the shared \"Soft blur radius\" in Light ▸ Glow.");
        }

        using (var grp = GroupEn("Frost overlay", cfg.FrostAmount > 0f, cfg.EnFrost, v => cfg.EnFrost = v, zoneGet: () => cfg.ZoneFrost, zoneSet: v => cfg.ZoneFrost = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("Ice crystals creeping in from the screen edges, over everything.");
            cfg.FrostAmount = Knob("Frost amount", cfg.FrostAmount, 0f, 1f, Defaults.FrostAmount, "How thick the frost is (0 = off).");
            cfg.FrostCoverage = Knob("Coverage", cfg.FrostCoverage, 0f, 1f, Defaults.FrostCoverage, "How far the frost reaches inward from the edges.");
            cfg.FrostFeather = Knob("Crystal detail", cfg.FrostFeather, 0f, 1f, Defaults.FrostFeather, "Finer (1) vs broader (0) ice crystals.");
        }

        using (var grp = GroupEn("Distance fog", cfg.FogStrength > 0f, cfg.EnFog, v => cfg.EnFog = v,
                              zoneGet: () => cfg.ZoneFog, zoneSet: v => cfg.ZoneFog = v, maskOnly: true))
        if (grp.Show)
        {
            cfg.FogStrength = Knob("Distance fog", cfg.FogStrength, 0f, 1f, Defaults.FogStrength, "Fades distant geometry into atmosphere.");
            cfg.FogStart = Knob("Fog start", cfg.FogStart, 0f, 0.5f, Defaults.FogStart, "How far out the fog begins.");
            var fog = ColorPick("Fog color", new Vector3(cfg.FogColorR, cfg.FogColorG, cfg.FogColorB), new Vector3(Defaults.FogColorR, Defaults.FogColorG, Defaults.FogColorB));
            cfg.FogColorR = fog.X; cfg.FogColorG = fog.Y; cfg.FogColorB = fog.Z;
        }

        DrawSky(cfg);

        using (var grp = GroupEn("Mist", cfg.MistAmount > 0f, cfg.EnMist, v => cfg.EnMist = v,
                              zoneGet: () => cfg.ZoneMist, zoneSet: v => cfg.ZoneMist = v, maskOnly: true))
        if (grp.Show)
        {
            if (!_live.DepthAvailable)
                ImGui.TextDisabled("Needs depth to sit in the scene; without it, it is an even veil.");
            ImGui.TextDisabled("Real mist: it thickens with distance, can lie on the ground while a\nface stands clear of it, drifts in banks, glows where lamps are, and\nsoftens what it hides. Start from one of these:");
            DrawMistPresets(cfg);
            cfg.MistAmount = Knob("Amount", cfg.MistAmount, 0f, 1f, Defaults.MistAmount, "Overall strength.");
            cfg.MistThick = Knob("Thickness", cfg.MistThick, 0f, 1f, Defaults.MistThick,
                "How quickly it hides things with distance. Near 0 a faint haze that only\n" +
                "touches the far distance; at 1 a wall a few metres away.");
            cfg.MistStart = Knob("Clear air", cfg.MistStart, 0f, 20f, Defaults.MistStart,
                "Metres of clear air in front of the camera before the mist begins.", "%.1f m");
            ImGui.Spacing(); ImGui.TextDisabled("Where it lies");
            cfg.MistTop = Knob("Mist top", cfg.MistTop, -3f, 10f, Defaults.MistTop,
                "How high it reaches, in metres above the camera. Below 0 it lies on the\n" +
                "ground: the floor far off sits inside it while a standing figure rises out\n" +
                "of it. 10 is no top at all: it fills the air.", "%.1f m");
            if (cfg.MistTop < 9.9f)
                cfg.MistFall = Knob("  Top softness", cfg.MistFall, 0.05f, 4f, Defaults.MistFall,
                    "How gradually it thins out above its top, in metres.", "%.2f m");
            cfg.MistHorizon = Knob("Horizon", cfg.MistHorizon, 0f, 1f, Defaults.MistHorizon,
                "Where a level view meets the horizon on screen. Move it when the camera is\n" +
                "tilted, so the mist lies flat instead of on a slope.");
            ImGui.Spacing(); ImGui.TextDisabled("Banks");
            cfg.MistWisps = Knob("Banks", cfg.MistWisps, 0f, 1f, Defaults.MistWisps,
                "0 is an even veil. Higher breaks it into banks with clear gaps between them.\n" +
                "The banks sit in the scene, so near ones are large and far ones small.");
            if (cfg.MistWisps > 0f)
            {
                cfg.MistScale = Knob("  Bank size", cfg.MistScale, 0.2f, 4f, Defaults.MistScale, "Size of the banks.");
                cfg.MistStretch = Knob("  Stretch", cfg.MistStretch, 0.5f, 6f, Defaults.MistStretch, "How much longer than deep the banks are.");
                cfg.MistDrift = Knob("  Drift", cfg.MistDrift, -2f, 2f, Defaults.MistDrift,
                    "How far the banks move as Phase changes, and which way.");
            }
            ImGui.Spacing(); ImGui.TextDisabled("Light");
            var mc = ColorPick("Mist colour", new Vector3(cfg.MistR, cfg.MistG, cfg.MistB), new Vector3(Defaults.MistR, Defaults.MistG, Defaults.MistB));
            cfg.MistR = mc.X; cfg.MistG = mc.Y; cfg.MistB = mc.Z;
            cfg.MistGlow = Knob("Scene light in it", cfg.MistGlow, 0f, 1.5f, Defaults.MistGlow,
                "Mist is lit by what is around it: brighter beside bright things, and every\n" +
                "lamp spills a halo into it. 0 is flat colour.");
            cfg.MistSoften = Knob("Soften", cfg.MistSoften, 0f, 1f, Defaults.MistSoften,
                "Light scattered by mist blurs as well as fades, so what is deep in it goes soft.");
            cfg.MistSun = Knob("Light through it", cfg.MistSun, 0f, 2f, Defaults.MistSun,
                "A light behind the mist lighting it up: the glow around a low sun or a\nstreet lamp seen through fog.");
            if (cfg.MistSun > 0f)
            {
                cfg.MistSunX = Knob("  Light X", cfg.MistSunX, -0.2f, 1.2f, Defaults.MistSunX, "Where the light is, across the frame.");
                cfg.MistSunY = Knob("  Light Y", cfg.MistSunY, -0.2f, 1.2f, Defaults.MistSunY, "Where the light is, down the frame.");
            }
        }

        using (var grp = GroupEn("Solid backdrop (fill)", cfg.BgFill > 0f, cfg.EnBgFill, v => cfg.EnBgFill = v,
                              zoneGet: () => cfg.ZoneBgFill, zoneSet: v => cfg.ZoneBgFill = v, maskOnly: true))
        if (grp.Show)
        {
            ImGui.TextDisabled("Replaces the background with one flat colour — a clean empty backdrop.\nUse alone, or as a base a procedural background sits on so walls don't show through.");

            if (ImGui.Button("Black backdrop", new Vector2(140f, 0)))
            {
                PushUndo(cfg);
                bool hadBackdrop = cfg.EnBackdrop && cfg.BgRecolor > 0f && cfg.BgStyle > 0;
                cfg.EnBgFill = true;
                cfg.BgFill = 1f;
                cfg.BgFillR = cfg.BgFillG = cfg.BgFillB = 0f;
                cfg.BgFillStart = 0.05f;
                cfg.BgFillFeather = 0.014f;
                if (hadBackdrop) cfg.EnBackdrop = false;
                _status = hadBackdrop
                    ? "Background set to black. The procedural backdrop was switched off — it would have painted over it."
                    : "Background set to black. If a wall still shows, lower Start (depth) below.";
                _dirty = true;
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                "Subject on black, in one click.\n\n" +
                "Sets this fill to opaque black and cuts it in close behind the subject.\n" +
                "Switches off the procedural backdrop if one is on, since that would\npaint over the black.\n\n" +
                "Needs depth: without it there is no way to tell background from subject.");
            ImGui.SameLine();
            if (ImGui.Button("White", new Vector2(80f, 0)))
            {
                PushUndo(cfg);
                bool hadBackdrop = cfg.EnBackdrop && cfg.BgRecolor > 0f && cfg.BgStyle > 0;
                cfg.EnBgFill = true;
                cfg.BgFill = 1f;
                cfg.BgFillR = cfg.BgFillG = cfg.BgFillB = 1f;
                cfg.BgFillStart = 0.05f;
                cfg.BgFillFeather = 0.014f;
                if (hadBackdrop) cfg.EnBackdrop = false;
                _status = "Background set to white.";
                _dirty = true;
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("The same thing the other way up — a high-key studio backdrop.");

            if (!_live.DepthAvailable)
                ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f),
                    "No depth yet — enter gpose with live preview on, or this fills the whole frame.");
            else if (cfg.EnBgFill && cfg.BgFill > 0f)
                ImGui.TextDisabled("If a wall behind you is still showing, lower Start (depth).\nTick Show what this covers to see exactly where it reaches.");

            ImGui.Spacing();
            cfg.BgFill = Knob("Opacity", cfg.BgFill, 0f, 1f, Defaults.BgFill, "How opaque the fill is (1 = fully replaces the background with the colour).");
            var bf = ColorPick("Colour", new Vector3(cfg.BgFillR, cfg.BgFillG, cfg.BgFillB), new Vector3(Defaults.BgFillR, Defaults.BgFillG, Defaults.BgFillB));
            cfg.BgFillR = bf.X; cfg.BgFillG = bf.Y; cfg.BgFillB = bf.Z;
            cfg.BgFillStart = Knob("Start (depth)", cfg.BgFillStart, 0f, 0.5f, Defaults.BgFillStart, "How far out the fill begins. Lower it to swallow a wall/floor just behind the subject.");
            GateToggle(cfg, "fill");
            cfg.BgFillFeather = Knob("Cutoff softness", cfg.BgFillFeather, 0.003f, 0.3f, Defaults.BgFillFeather, "Depth transition width. LOW = a hard cut right behind the subject (covers a close wall cleanly); HIGH = a soft fade.", "%.3f");
        }

        using (var grp = GroupEn("Foreground layer", cfg.EnForegroundOn, cfg.EnForegroundOn, v => cfg.EnForegroundOn = v))
        if (grp.Show) DrawForegroundLayer(cfg);
    }

    private void DrawForegroundLayer(PluginConfig cfg)
    {
        ImGui.TextDisabled("A Universal field over everything (the subject too), masked to a\nplacement shape. Great for fog, mist or a creeping void.");

        Combo("Placement", "##fgplace", UiFgPlace, cfg.FgPlaceMode, v => cfg.FgPlaceMode = v);
        cfg.FgPlaceSize = Knob("Reach", cfg.FgPlaceSize, 0f, 0.98f, Defaults.FgPlaceSize, "How far the layer reaches in from its edge/shape.");
        cfg.FgPlaceSoft = Knob("Feather", cfg.FgPlaceSoft, 0.02f, 0.6f, Defaults.FgPlaceSoft, "Softness of the placement edge.");
        if (cfg.FgPlaceMode == 7)
            cfg.FgPlaceAngle = Knob("Direction", cfg.FgPlaceAngle, -3.14f, 3.14f, Defaults.FgPlaceAngle, "Angle of the directional wash.");
        cfg.FgOpacity = Knob("Opacity", cfg.FgOpacity, 0f, 1f, Defaults.FgOpacity, "Overall strength of the foreground layer.");
        Combo("Blend", "##fgblend", UiFgBlend, cfg.FgBlendMode, v => cfg.FgBlendMode = v);
        Combo("Over depth", "##fgdepth", UiFgDepth, cfg.FgDepthGate, v => cfg.FgDepthGate = v);

        ImGui.Spacing();
        ImGui.Separator();
        using var id = ImRaii.PushId("fgfield");
        cfg.CopyFgToScratch(_scratch, 0);
        _scratch.BgStyle = 27;

        ImGui.TextDisabled("The foreground field — its own colours, engine and placement.");
        var s1 = ColorPick("Color 1", new Vector3(_scratch.BgTopR, _scratch.BgTopG, _scratch.BgTopB), new Vector3(Defaults.BgTopR, Defaults.BgTopG, Defaults.BgTopB));
        _scratch.BgTopR = s1.X; _scratch.BgTopG = s1.Y; _scratch.BgTopB = s1.Z;
        var s2 = ColorPick("Color 2", new Vector3(_scratch.BgCol5R, _scratch.BgCol5G, _scratch.BgCol5B), new Vector3(Defaults.BgCol5R, Defaults.BgCol5G, Defaults.BgCol5B));
        _scratch.BgCol5R = s2.X; _scratch.BgCol5G = s2.Y; _scratch.BgCol5B = s2.Z;
        var s3 = ColorPick("Color 3", new Vector3(_scratch.BgMidR, _scratch.BgMidG, _scratch.BgMidB), new Vector3(Defaults.BgMidR, Defaults.BgMidG, Defaults.BgMidB));
        _scratch.BgMidR = s3.X; _scratch.BgMidG = s3.Y; _scratch.BgMidB = s3.Z;
        var s4 = ColorPick("Color 4", new Vector3(_scratch.BgCol6R, _scratch.BgCol6G, _scratch.BgCol6B), new Vector3(Defaults.BgCol6R, Defaults.BgCol6G, Defaults.BgCol6B));
        _scratch.BgCol6R = s4.X; _scratch.BgCol6G = s4.Y; _scratch.BgCol6B = s4.Z;
        var s5 = ColorPick("Color 5", new Vector3(_scratch.BgBotR, _scratch.BgBotG, _scratch.BgBotB), new Vector3(Defaults.BgBotR, Defaults.BgBotG, Defaults.BgBotB));
        _scratch.BgBotR = s5.X; _scratch.BgBotG = s5.Y; _scratch.BgBotB = s5.Z;

        DrawUniversalControls(_scratch);

        _scratch.BgScale = Knob("Scale", _scratch.BgScale, 1f, 40f, Defaults.BgScale, "Pattern density of the foreground field.", "%.0f");
        _scratch.BgScaleY = Knob("Scale Y", _scratch.BgScaleY, 1f, 40f, Defaults.BgScaleY, "Pattern size of the foreground field.", "%.0f");
        _scratch.BgAngle = Knob("Angle", _scratch.BgAngle, 0f, 3.14f, Defaults.BgAngle, "Rotation of the foreground field.");
        _scratch.BgSharp = Knob("Edge hardness", _scratch.BgSharp, 0f, 1f, Defaults.BgSharp, "Soft gradient (0) -> hard band (1).");
        _scratch.BgFbm = Knob("Detail", _scratch.BgFbm, 1f, 6f, Defaults.BgFbm, "Fractal octaves of the foreground field.", "%.0f");

        ImGui.Spacing();
        ImGui.TextDisabled("Atmosphere (extras layered on this field):");
        var fa4 = ColorPick("Star / glow color", new Vector3(_scratch.BgCol4R, _scratch.BgCol4G, _scratch.BgCol4B), new Vector3(Defaults.BgCol4R, Defaults.BgCol4G, Defaults.BgCol4B));
        _scratch.BgCol4R = fa4.X; _scratch.BgCol4G = fa4.Y; _scratch.BgCol4B = fa4.Z;
        _scratch.BgHaze = Knob("Haze", _scratch.BgHaze, 0f, 1f, Defaults.BgHaze, "Soft low-frequency glow — atmospheric depth in front.");
        _scratch.BgGlow = Knob("Glow", _scratch.BgGlow, 0f, 1f, Defaults.BgGlow, "Fake bloom on the field's bright wisps.");
        _scratch.BgStars = Knob("Stars / bokeh", _scratch.BgStars, 0f, 1f, Defaults.BgStars, "Sparkle points floating in front — dust or bokeh.");
        if (_scratch.BgStars > 0f)
        {
            _scratch.BgStarDensity = Knob("Star density", _scratch.BgStarDensity, 4f, 120f, Defaults.BgStarDensity, "How many points.", "%.0f");
            _scratch.BgStarSize = Knob("Star size", _scratch.BgStarSize, 0f, 1f, Defaults.BgStarSize, "How large each point is.");
        }
        _scratch.BgHueVar = Knob("Hue variation", _scratch.BgHueVar, 0f, 1f, Defaults.BgHueVar, "Vary the hue across the field.");
        _scratch.BgEmbers = Knob("Dust motes", _scratch.BgEmbers, 0f, 1f, Defaults.BgEmbers, "Drifting motes catching light.");
        if (_scratch.BgEmbers > 0f)
            _scratch.BgEmberSize = Knob("Mote size", _scratch.BgEmberSize, 0f, 1f, Defaults.BgEmberSize, "Size of each mote.");
        _scratch.BgGrain = Knob("Grain", _scratch.BgGrain, 0f, 1f, Defaults.BgGrain, "Fine noise over the field.");

        cfg.CopyFgFromScratch(_scratch, 0);

        ImGui.Spacing();
        ImGui.Separator();
        bool fgb = cfg.FgBActive;
        if (ImGui.Checkbox("Second foreground field (combine)", ref fgb))
        {
            cfg.SetFgBActive(fgb);
            if (fgb && cfg.FgSeamMix == 0) { cfg.FgSeamMix = 1; cfg.FgSeamMode = 3; }
            _dirty = true;
        }
        if (fgb)
        {
            using var id2 = ImRaii.PushId("fgfield2");
            cfg.CopyFgToScratch(_scratch, 1);
            _scratch.BgStyle = 27;
            ImGui.TextDisabled("The second foreground field — its own colours and engine.");
            var t1 = ColorPick("Color 1", new Vector3(_scratch.BgTopR, _scratch.BgTopG, _scratch.BgTopB), new Vector3(Defaults.BgTopR, Defaults.BgTopG, Defaults.BgTopB));
            _scratch.BgTopR = t1.X; _scratch.BgTopG = t1.Y; _scratch.BgTopB = t1.Z;
            var t2 = ColorPick("Color 2", new Vector3(_scratch.BgCol5R, _scratch.BgCol5G, _scratch.BgCol5B), new Vector3(Defaults.BgCol5R, Defaults.BgCol5G, Defaults.BgCol5B));
            _scratch.BgCol5R = t2.X; _scratch.BgCol5G = t2.Y; _scratch.BgCol5B = t2.Z;
            var t3 = ColorPick("Color 3", new Vector3(_scratch.BgMidR, _scratch.BgMidG, _scratch.BgMidB), new Vector3(Defaults.BgMidR, Defaults.BgMidG, Defaults.BgMidB));
            _scratch.BgMidR = t3.X; _scratch.BgMidG = t3.Y; _scratch.BgMidB = t3.Z;
            var t4 = ColorPick("Color 4", new Vector3(_scratch.BgCol6R, _scratch.BgCol6G, _scratch.BgCol6B), new Vector3(Defaults.BgCol6R, Defaults.BgCol6G, Defaults.BgCol6B));
            _scratch.BgCol6R = t4.X; _scratch.BgCol6G = t4.Y; _scratch.BgCol6B = t4.Z;
            var t5 = ColorPick("Color 5", new Vector3(_scratch.BgBotR, _scratch.BgBotG, _scratch.BgBotB), new Vector3(Defaults.BgBotR, Defaults.BgBotG, Defaults.BgBotB));
            _scratch.BgBotR = t5.X; _scratch.BgBotG = t5.Y; _scratch.BgBotB = t5.Z;

            DrawUniversalControls(_scratch);

            _scratch.BgScale = Knob("Scale", _scratch.BgScale, 1f, 40f, Defaults.BgScale, "Pattern density of the second foreground field.", "%.0f");
            _scratch.BgScaleY = Knob("Scale Y", _scratch.BgScaleY, 1f, 40f, Defaults.BgScaleY, "Pattern size of the second foreground field.", "%.0f");
            _scratch.BgAngle = Knob("Angle", _scratch.BgAngle, 0f, 3.14f, Defaults.BgAngle, "Rotation of the second foreground field.");
            _scratch.BgSharp = Knob("Edge hardness", _scratch.BgSharp, 0f, 1f, Defaults.BgSharp, "Soft gradient (0) -> hard band (1).");
            _scratch.BgFbm = Knob("Detail", _scratch.BgFbm, 1f, 6f, Defaults.BgFbm, "Fractal octaves of the second foreground field.", "%.0f");

            cfg.CopyFgFromScratch(_scratch, 1);

            ImGui.Spacing();
            using (ImRaii.PushId("fgseam")) DrawFgCombine(cfg);
        }
    }

    private void DrawFgCombine(PluginConfig cfg)
    {
        var mixes = UiMixes;
        int mx = Math.Clamp(cfg.FgSeamMix, 0, mixes.Length - 1);
        ImGui.TextUnformatted("Combine"); ImGui.SameLine(110f); ImGui.PushItemWidth(-1f);
        if (ImGui.BeginCombo("##fgmix", mixes[mx]))
        {
            for (int i = 0; i < mixes.Length; i++)
                if (ImGui.Selectable(mixes[i], mx == i))
                {
                    cfg.FgSeamMix = i;
                    if (i > 0 && cfg.FgSeamMode != 3) cfg.FgSeamMode = 3;
                    else if (i == 0 && cfg.FgSeamMode == 3) cfg.FgSeamMode = 0;
                    _dirty = true;
                }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        if (cfg.FgSeamMix == 1 || cfg.FgSeamMix == 2 || cfg.FgSeamMix == 5 || cfg.FgSeamMix == 6)
            cfg.FgSeamMixLevel = Knob("Level", cfg.FgSeamMixLevel, 0f, 1f, Defaults.FgSeamMixLevel, "Threshold the combine keys off (how bright/dark before B shows). Feather softens it.");
        ImGui.TextDisabled(cfg.FgSeamMix == 0 ? "Splits the layer along the seam below." : "Blends in one shared space; the seam below still confines it to a region.");
        ImGui.Separator();

        var modes = UiModes;
        int md = Math.Clamp(cfg.FgSeamMode, 0, modes.Length - 1);
        ImGui.TextUnformatted("Seam"); ImGui.SameLine(110f); ImGui.PushItemWidth(-1f);
        if (ImGui.BeginCombo("##fgmode", modes[md]))
        {
            for (int i = 0; i < modes.Length; i++)
                if (ImGui.Selectable(modes[i], md == i)) { cfg.FgSeamMode = i; _dirty = true; }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();

        if (cfg.FgSeamMode == 0)
        {
            cfg.FgSeamAngle = Knob("Angle", cfg.FgSeamAngle, 0f, 3.14f, Defaults.FgSeamAngle, "Orientation of the split. 0 = left/right; ~1.57 = top/bottom.");
            cfg.FgSeamOffset = Knob("Position", cfg.FgSeamOffset, -0.7f, 0.7f, Defaults.FgSeamOffset, "Slide the seam across (0 = centred).");
        }
        else if (cfg.FgSeamMode == 1)
        {
            cfg.FgSeamCx = Knob("Center X", cfg.FgSeamCx, 0f, 1f, Defaults.FgSeamCx, "Centre of B's region.");
            cfg.FgSeamCy = Knob("Center Y", cfg.FgSeamCy, 0f, 1f, Defaults.FgSeamCy, "Centre of B's region.");
            cfg.FgSeamRadius = Knob("Radius", cfg.FgSeamRadius, 0f, 1f, Defaults.FgSeamRadius, "Size of B's region.");
            cfg.FgSeamEllipse = Knob("Oval", cfg.FgSeamEllipse, 0.2f, 3f, Defaults.FgSeamEllipse, "Vertical squash (1 = a circle).");
        }
        else
        {
            cfg.FgSeamDepthSplit = Knob("Depth split", cfg.FgSeamDepthSplit, 0f, 1f, Defaults.FgSeamDepthSplit, "B fills past this depth; A fills what is nearer. Needs depth.");
        }

        cfg.FgSeamFeather = Knob("Feather", cfg.FgSeamFeather, 0.001f, 0.3f, Defaults.FgSeamFeather, "Half-width of the soft transition band (0 = a hard cut).");
        cfg.FgSeamNoiseAmt = Knob("Ragged edge", cfg.FgSeamNoiseAmt, 0f, 1f, Defaults.FgSeamNoiseAmt, "Perturb the seam with noise: low Scale = wandering edge, high Scale = granular dissolve.");
        if (cfg.FgSeamNoiseAmt > 0f)
            cfg.FgSeamNoiseScale = Knob("Ragged scale", cfg.FgSeamNoiseScale, 0.5f, 24f, Defaults.FgSeamNoiseScale, "Frequency of the seam noise.", "%.1f");
        cfg.FgSeamMatch = Knob("Brightness match", cfg.FgSeamMatch, 0f, 1f, Defaults.FgSeamMatch, "Ease a brightness step at the seam by nudging both sides together.");
        cfg.FgSeamDepthBend = Knob("Depth bend", cfg.FgSeamDepthBend, -1f, 1f, Defaults.FgSeamDepthBend, "Let scene depth push the seam so it reads as in-world. Needs depth.");
        if (cfg.FgSeamDepthBend != 0f) cfg.FgSeamDepthRef = Knob("Depth neutral", cfg.FgSeamDepthRef, 0f, 1f, Defaults.FgSeamDepthRef, "The depth the bend treats as flat.");
    }

    private void CameraBody(PluginConfig cfg)
    {

        using (var grp = GroupEn("Depth of field", cfg.DofStrength > 0f, cfg.EnDof, v => cfg.EnDof = v))
        if (grp.Show)
        {
            cfg.DofStrength = Knob("Focus blur", cfg.DofStrength, 0f, 1f, Defaults.DofStrength, "Blurs away from the focus plane.");
            cfg.DofFocus = Knob("Focus distance", cfg.DofFocus, 0f, 1f, Defaults.DofFocus, "Where the sharp plane sits (near = 0).");
            cfg.DofRange = Knob("Focus range", cfg.DofRange, 0.02f, 0.5f, Defaults.DofRange, "How deep the in-focus band is.");
        }

        using (var grp = GroupEn("Tilt-shift", cfg.TiltAmt > 0f, cfg.EnTiltShift, v => cfg.EnTiltShift = v))
        if (grp.Show)
        {
            cfg.TiltAmt = Knob("Tilt-shift", cfg.TiltAmt, 0f, 1f, Defaults.TiltAmt, "Blurs above and below a horizontal band (miniature look). No depth needed.");
            cfg.TiltFocus = Knob("Focus line", cfg.TiltFocus, 0f, 1f, Defaults.TiltFocus, "Vertical position of the sharp band.");
            cfg.TiltRange = Knob("Focus band", cfg.TiltRange, 0.05f, 0.5f, Defaults.TiltRange, "Height of the sharp band.");
        }

        using (var grp = GroupEn("Lens & film", cfg.Vignette > 0f || cfg.Sharpen > 0f || cfg.Chroma > 0f || cfg.Grain > 0f || cfg.Letterbox > 0f || cfg.Prism > 0f || cfg.LeakAmt > 0f, cfg.EnLens, v => cfg.EnLens = v, true))
        if (grp.Show)
        {
            cfg.Vignette = Knob("Vignette", cfg.Vignette, 0f, 1f, Defaults.Vignette, "Darkens the corners.");
            cfg.Sharpen = Knob("Sharpen", cfg.Sharpen, 0f, 1f, Defaults.Sharpen, "Crisp up detail (unsharp mask).");
            cfg.Chroma = Knob("Chromatic aberration", cfg.Chroma, 0f, 1f, Defaults.Chroma, "Color fringing toward the edges.");
            if (cfg.Chroma > 0f)
                cfg.ChromaRadial = Knob("  Corner-weighted", cfg.ChromaRadial, 0f, 1f, Defaults.ChromaRadial, "Push the fringing out to the corners and keep the centre clean — how a real lens behaves. 0 = the uniform ramp.");
            cfg.ChromaClean = Knob("Chromatic cleanup", cfg.ChromaClean, 0f, 1f, Defaults.ChromaClean, "Reduce color fringing/noise (keeps luma sharp).");
            cfg.Prism = Knob("Prism dispersion", cfg.Prism, 0f, 1f, Defaults.Prism, "Rainbow lens dispersion (stronger than CA).");
            cfg.Grain = Knob("Film grain", cfg.Grain, 0f, 1f, Defaults.Grain, "Adds static film grain.");
            cfg.Dither = Knob("Dither", cfg.Dither, 0f, 2f, Defaults.Dither,
                "Hides 8-bit banding in smooth gradients — skies, backdrops, soft light pools.\n" +
                "Measured in least significant bits: 1 is the correct amount, 0 is off.\n\n" +
                "This is a correctness fix rather than an effect, which is why it defaults to on.\n" +
                "If a look wants visible noise, that is Film grain, not this.");
            cfg.Letterbox = Knob("Letterbox", cfg.Letterbox, 0f, 1f, Defaults.Letterbox, "Cinematic black bars.");
            ImGui.Spacing();
            cfg.LeakAmt = Knob("Light leak", cfg.LeakAmt, 0f, 1f, Defaults.LeakAmt, "Directional colored light leak.");
            cfg.LeakAngle = Knob("Leak angle", cfg.LeakAngle, 0f, 6.28f, Defaults.LeakAngle);
            var lk = ColorPick("Leak color", new Vector3(cfg.LeakR, cfg.LeakG, cfg.LeakB), new Vector3(Defaults.LeakR, Defaults.LeakG, Defaults.LeakB));
            cfg.LeakR = lk.X; cfg.LeakG = lk.Y; cfg.LeakB = lk.Z;
            ImGui.Spacing();
            cfg.WashAmount = Knob("Atmosphere wash", cfg.WashAmount, 0f, 1f, Defaults.WashAmount, "Soft colored light glow from a point.");
            cfg.WashX = Knob("Wash X", cfg.WashX, 0f, 1f, Defaults.WashX);
            cfg.WashY = Knob("Wash Y", cfg.WashY, 0f, 1f, Defaults.WashY, "Height of the wash. 0 = bottom of frame, 1 = top.");
            var wc = ColorPick("Wash color", new Vector3(cfg.WashR, cfg.WashG, cfg.WashB), new Vector3(Defaults.WashR, Defaults.WashG, Defaults.WashB));
            cfg.WashR = wc.X; cfg.WashG = wc.Y; cfg.WashB = wc.Z;

            ImGui.Spacing();
            ImGui.TextDisabled("Film response — how a negative answers light, instead of a\nrenderer's hard clip. The quickest win against the 'CG' look.");
            cfg.FilmRolloff = Knob("Highlight rolloff", cfg.FilmRolloff, 0f, 1f, Defaults.FilmRolloff, "Soft shoulder: bright areas ease into white instead of clipping flat. Recovers detail in skin hotspots and bright backdrops.");
            cfg.FilmSat = Knob("Highlight desaturation", cfg.FilmSat, 0f, 1f, Defaults.FilmSat, "Saturated highlights wash toward white as they climb, the way film and sensors do. Stops neon/blown colour looking like paint.");
            cfg.FilmToe = Knob("Shadow toe", cfg.FilmToe, 0f, 1f, Defaults.FilmToe, "Lifts only the deepest shadows — film never reaches pure black. Subtle, but it kills the 'digital void' in dark areas.");

            ImGui.Spacing();
            ImGui.TextDisabled("Lens character — real glass isn't perfect edge to edge.");
            cfg.LensVig = Knob("Optical falloff", cfg.LensVig, 0f, 1f, Defaults.LensVig, "Natural corner light falloff with a touch of corner desaturation — the physical version of the artistic Vignette above.");
            cfg.LensCornerSoft = Knob("Corner softness", cfg.LensCornerSoft, 0f, 1f, Defaults.LensCornerSoft, "Field curvature: detail softens toward the corners while the centre stays sharp.");
        }

        using (var grp = GroupEn("Warp", cfg.FisheyeAmt != 0f || cfg.FisheyeZoom != 1f || cfg.SwirlAmt != 0f || cfg.MosaicSize >= 2f || cfg.KaleidoSegs >= 2f || cfg.WaveAmt > 0f || cfg.GlitchAmt > 0f || cfg.FlowAmt > 0f, cfg.EnWarp, v => cfg.EnWarp = v))
        if (grp.Show)
        {
            cfg.FisheyeAmt = Knob("Fisheye", cfg.FisheyeAmt, -0.8f, 0.8f, Defaults.FisheyeAmt, "Barrel (+) / pincushion (-) curvature.");
            cfg.FisheyeZoom = Knob("Zoom", cfg.FisheyeZoom, 0.7f, 1.4f, Defaults.FisheyeZoom);
            cfg.SwirlAmt = Knob("Swirl", cfg.SwirlAmt, -3.14f, 3.14f, Defaults.SwirlAmt, "Twist around the center.");
            cfg.SwirlRadius = Knob("Swirl radius", cfg.SwirlRadius, 0.05f, 1.2f, Defaults.SwirlRadius);
            cfg.MosaicSize = Knob("Pixelate", cfg.MosaicSize, 0f, 64f, Defaults.MosaicSize, "Cell size in pixels (0 = off).", "%.0f");
            cfg.KaleidoSegs = Knob("Kaleidoscope", cfg.KaleidoSegs, 0f, 16f, Defaults.KaleidoSegs, "Mirror segments (0 = off).", "%.0f");
            cfg.KaleidoRot = Knob("Kaleido rotate", cfg.KaleidoRot, 0f, 6.28f, Defaults.KaleidoRot);
            cfg.WaveAmt = Knob("Wave ripple", cfg.WaveAmt, 0f, 0.05f, Defaults.WaveAmt, "Wavy distortion.", "%.3f");
            cfg.WaveFreq = Knob("Wave frequency", cfg.WaveFreq, 2f, 60f, Defaults.WaveFreq, null, "%.0f");
            if (cfg.WaveAmt > 0f) cfg.WavePhase = Knob("Wave phase", cfg.WavePhase, 0f, 6.28f, Defaults.WavePhase, "Shifts the ripple along — animate by hand for a moving wave.");
            cfg.GlitchAmt = Knob("Glitch", cfg.GlitchAmt, 0f, 0.1f, Defaults.GlitchAmt, "Digital slice tearing.", "%.3f");
            cfg.GlitchBlocks = Knob("Glitch slices", cfg.GlitchBlocks, 4f, 80f, Defaults.GlitchBlocks, null, "%.0f");
            cfg.FlowAmt = Knob("Flow warp", cfg.FlowAmt, 0f, 0.08f, Defaults.FlowAmt, "Organic flowing distortion.", "%.3f");
            cfg.FlowScale = Knob("Flow scale", cfg.FlowScale, 1f, 20f, Defaults.FlowScale, null, "%.1f");
            if (cfg.FlowAmt > 0f) cfg.FlowSeed = Knob("Flow seed", cfg.FlowSeed, 0f, 20f, Defaults.FlowSeed, "Pick a different random flow pattern.", "%.1f");
        }

    }
    private void LightBody(PluginConfig cfg)
    {

        if (!_live.DepthAvailable)
            ImGui.TextDisabled(_live.Enabled ? "Depth not available yet…" : "Enable live preview for these.");

        using (var grp = GroupEn("Glow", cfg.BloomAmount > 0f || cfg.Halation > 0f || cfg.GodrayAmount > 0f || cfg.Orton > 0f || cfg.Glamour > 0f, cfg.EnGlow, v => cfg.EnGlow = v, true,
                              zoneGet: () => cfg.ZoneGlow, zoneSet: v => cfg.ZoneGlow = v, maskOnly: true))
        if (grp.Show)
        {
            cfg.BloomAmount = Knob("Bloom", cfg.BloomAmount, 0f, 1.5f, Defaults.BloomAmount, "Soft glow from bright areas.");
            cfg.BloomThreshold = Knob("Bloom threshold", cfg.BloomThreshold, 0.3f, 0.95f, Defaults.BloomThreshold, "How bright a pixel must be to bloom.");
            cfg.BloomRadius = Knob("Bloom radius", cfg.BloomRadius, 1f, 6f, Defaults.BloomRadius, "Spread of the glow.");
            ImGui.Spacing();
            cfg.Halation = Knob("Halation", cfg.Halation, 0f, 1f, Defaults.Halation, "Warm bleed around highlights (shares the bloom spread).");
            var hc = ColorPick("Halation tint", new Vector3(cfg.HalationR, cfg.HalationG, cfg.HalationB), new Vector3(Defaults.HalationR, Defaults.HalationG, Defaults.HalationB));
            cfg.HalationR = hc.X; cfg.HalationG = hc.Y; cfg.HalationB = hc.Z;
            ImGui.Spacing();
            cfg.GodrayAmount = Knob("God rays", cfg.GodrayAmount, 0f, 2f, Defaults.GodrayAmount, "Light shafts streaming from a point.");
            cfg.GodrayLightX = Knob("Light X", cfg.GodrayLightX, 0f, 1f, Defaults.GodrayLightX, "Light source horizontal position.");
            cfg.GodrayLightY = Knob("Light Y", cfg.GodrayLightY, 0f, 1f, Defaults.GodrayLightY, "Light source vertical position (0 = top).");
            cfg.GodrayThreshold = Knob("Ray threshold", cfg.GodrayThreshold, 0.3f, 0.95f, Defaults.GodrayThreshold);
            cfg.GodrayDecay = Knob("Ray length", cfg.GodrayDecay, 0.85f, 0.99f, Defaults.GodrayDecay);
            var gc = ColorPick("Ray color", new Vector3(cfg.GodrayR, cfg.GodrayG, cfg.GodrayB), new Vector3(Defaults.GodrayR, Defaults.GodrayG, Defaults.GodrayB));
            cfg.GodrayR = gc.X; cfg.GodrayG = gc.Y; cfg.GodrayB = gc.Z;
            ImGui.Spacing();
            cfg.Orton = Knob("Orton glow", cfg.Orton, 0f, 1f, Defaults.Orton, "Dreamy soft glow over the whole image.");
            cfg.Glamour = Knob("Glamour (pro-mist)", cfg.Glamour, 0f, 1f, Defaults.Glamour, "Cinematic soft diffusion.");
            cfg.GlamourMist = Knob("Glamour mist", cfg.GlamourMist, 0f, 1f, Defaults.GlamourMist, "Misty lifted blacks (with Glamour).");
            cfg.SoftBlurRadius = Knob("Soft blur radius", cfg.SoftBlurRadius, 1f, 6f, Defaults.SoftBlurRadius, "Spread for Orton / Glamour / background blur.");
            ImGui.Spacing();
            cfg.AnamAmount = Knob("Anamorphic flare", cfg.AnamAmount, 0f, 2f, Defaults.AnamAmount, "Wide horizontal light streak from bright spots.");
            cfg.AnamThreshold = Knob("Flare threshold", cfg.AnamThreshold, 0.3f, 0.95f, Defaults.AnamThreshold);
            cfg.AnamLength = Knob("Flare length", cfg.AnamLength, 4f, 30f, Defaults.AnamLength, null, "%.0f");
            var ac = ColorPick("Flare color", new Vector3(cfg.AnamR, cfg.AnamG, cfg.AnamB), new Vector3(Defaults.AnamR, Defaults.AnamG, Defaults.AnamB));
            cfg.AnamR = ac.X; cfg.AnamG = ac.Y; cfg.AnamB = ac.Z;
        }

        using (var grp = GroupEn("Spotlight pool", cfg.SpotAmount > 0f, cfg.EnSpot, v => cfg.EnSpot = v, zoneGet: () => cfg.ZoneSpot, zoneSet: v => cfg.ZoneSpot = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("A pool of light isolating the subject in darkness. Drag Position to place it.");
            cfg.SpotAmount = Knob("Darken outside", cfg.SpotAmount, 0f, 1f, Defaults.SpotAmount, "How dark it gets outside the pool (0 = off).");
            cfg.SpotX = Knob("Position X", cfg.SpotX, 0f, 1f, Defaults.SpotX, "Pool centre X.");
            cfg.SpotY = Knob("Position Y", cfg.SpotY, 0f, 1f, Defaults.SpotY, "Pool centre height. 0 = bottom of frame, 1 = top.");
            cfg.SpotRadius = Knob("Size", cfg.SpotRadius, 0.05f, 1.2f, Defaults.SpotRadius, "Pool radius.");
            cfg.SpotEllipse = Knob("Oval", cfg.SpotEllipse, 0.3f, 3f, Defaults.SpotEllipse, "Vertical squash (1 = a circle).");
            cfg.SpotSoft = Knob("Softness", cfg.SpotSoft, 0.02f, 1f, Defaults.SpotSoft, "Edge falloff of the pool.");
            cfg.SpotAngle = Knob("Angle", cfg.SpotAngle, -1.57f, 1.57f, Defaults.SpotAngle, "Rotation of the oval.");
            cfg.SpotWarm = Knob("Warmth", cfg.SpotWarm, 0f, 1f, Defaults.SpotWarm, "Warm tint inside the pool.");
        }

        using (var grp = GroupEn("Body backlight", cfg.BacklightAmount > 0f, cfg.EnBacklight, v => cfg.EnBacklight = v, zoneGet: () => cfg.ZoneBacklight, zoneSet: v => cfg.ZoneBacklight = v))
        if (grp.Show)
        {
            if (!_live.DepthAvailable) ImGui.TextDisabled("Needs depth — enable live preview in gpose.");
            ImGui.TextDisabled("A warm glow hugging the SUBJECT's silhouette — a backlit rim.");
            cfg.BacklightAmount = Knob("Amount", cfg.BacklightAmount, 0f, 2f, Defaults.BacklightAmount, "Glow strength (0 = off).");
            cfg.BacklightWidth = Knob("Width", cfg.BacklightWidth, 0f, 1f, Defaults.BacklightWidth, "How far the glow wraps in from the silhouette.");
            var bl = ColorPick("Backlight color", new Vector3(cfg.BacklightR, cfg.BacklightG, cfg.BacklightB), new Vector3(Defaults.BacklightR, Defaults.BacklightG, Defaults.BacklightB));
            cfg.BacklightR = bl.X; cfg.BacklightG = bl.Y; cfg.BacklightB = bl.Z;
        }

        using (var grp = GroupEn("Gobo (light patterns)", cfg.GoboAmount > 0f, cfg.EnGobo, v => cfg.EnGobo = v, zoneGet: () => cfg.ZoneGobo, zoneSet: v => cfg.ZoneGobo = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("Projected light/shadow across the scene — blinds, a window, lace, dappled leaves.");
            Combo("Pattern", "##gobopat", UiGobo, cfg.GoboPattern, v => cfg.GoboPattern = v);
            cfg.GoboAmount = Knob("Amount", cfg.GoboAmount, 0f, 1f, Defaults.GoboAmount, "Shadow strength (0 = off).");
            cfg.GoboScale = Knob("Scale", cfg.GoboScale, 1f, 30f, Defaults.GoboScale, "Pattern size / repeats.", "%.0f");
            cfg.GoboAngle = Knob("Angle", cfg.GoboAngle, 0f, 3.14f, Defaults.GoboAngle, "Rotation of the pattern.");
            cfg.GoboSoft = Knob("Softness", cfg.GoboSoft, 0.02f, 0.5f, Defaults.GoboSoft, "Edge softness of the shadows.");
        }

        using (var grp = GroupEn("Backdrop halo", cfg.HaloAmount > 0f, cfg.EnHalo, v => cfg.EnHalo = v, zoneGet: () => cfg.ZoneHalo, zoneSet: v => cfg.ZoneHalo = v))
        if (grp.Show)
        {
            cfg.HaloAmount = Knob("Backdrop halo", cfg.HaloAmount, 0f, 2f, Defaults.HaloAmount, "Soft glow in the background around your subject's silhouette.");
            cfg.HaloSplit = Knob("Halo split", cfg.HaloSplit, 0.02f, 0.4f, Defaults.HaloSplit, "Depth dividing subject from background.", "%.3f");
            var ha = ColorPick("Halo color", new Vector3(cfg.HaloR, cfg.HaloG, cfg.HaloB), new Vector3(Defaults.HaloR, Defaults.HaloG, Defaults.HaloB));
            cfg.HaloR = ha.X; cfg.HaloG = ha.Y; cfg.HaloB = ha.Z;
        }

        using (var grp = GroupEn("Contact shadow", cfg.ShadowAmount > 0f, cfg.EnShadow, v => cfg.EnShadow = v, zoneGet: () => cfg.ZoneShadow, zoneSet: v => cfg.ZoneShadow = v))
        if (grp.Show)
        {
            if (!_live.DepthAvailable) ImGui.TextDisabled("Needs depth — enable live preview in gpose.");
            ImGui.TextDisabled("The shadow your character casts onto whatever is behind them.\nFollows the actual silhouette — this is what stops a character on a\nprocedural background from looking pasted on.");
            cfg.ShadowAmount = Knob("Amount", cfg.ShadowAmount, 0f, 1f, Defaults.ShadowAmount, "How dark the cast shadow is (0 = off).");
            cfg.ShadowSpread = Knob("Spread", cfg.ShadowSpread, 0f, 1f, Defaults.ShadowSpread, "How far the shadow reaches from the body. Small = a tight contact shadow, large = a soft distant one.");
            cfg.ShadowOffsetX = Knob("Offset X", cfg.ShadowOffsetX, -1f, 1f, Defaults.ShadowOffsetX, "Push the shadow sideways — away from your light source.");
            cfg.ShadowOffsetY = Knob("Offset Y", cfg.ShadowOffsetY, -1f, 1f, Defaults.ShadowOffsetY, "Push the shadow up/down. Negative drops it below (light from above).");
            cfg.ShadowSoftness = Knob("Light size", cfg.ShadowSoftness, 0f, 1f, Defaults.ShadowSoftness, "Penumbra falloff: 0 = a defined edge (hard key light), 1 = a soft diffuse falloff (overcast / softbox).");
            cfg.ShadowContact = Knob("Contact darkness", cfg.ShadowContact, 0f, 1f, Defaults.ShadowContact, "An extra tight dark core right where the body meets the background — the occlusion that really sells the contact.");
            var sc = ColorPick("Shadow color", new Vector3(cfg.ShadowR, cfg.ShadowG, cfg.ShadowB), new Vector3(Defaults.ShadowR, Defaults.ShadowG, Defaults.ShadowB));
            cfg.ShadowR = sc.X; cfg.ShadowG = sc.Y; cfg.ShadowB = sc.Z;
            cfg.ShadowDepth = Knob("Subject depth", cfg.ShadowDepth, 0.02f, 0.4f, Defaults.ShadowDepth, "How near a pixel must be to count as the caster (the subject) rather than the surface being shadowed.", "%.3f");
        }

        using (var grp = GroupEn("Ground shadow", cfg.GroundShadow > 0f, cfg.EnGround, v => cfg.EnGround = v, zoneGet: () => cfg.ZoneGround, zoneSet: v => cfg.ZoneGround = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("A soft shadow decal you place under the subject to ground them.\nDrag Position/Size so it sits at the feet. Works on any backdrop.");
            cfg.GroundShadow = Knob("Opacity", cfg.GroundShadow, 0f, 1f, Defaults.GroundShadow, "How dark the shadow is (0 = off).");
            Combo("Mode", "##groundmode", UiGroundMode, cfg.GroundMode, v => cfg.GroundMode = v);
            if (cfg.GroundMode == 1)
            {
                cfg.GroundCastAngle = Knob("Light bearing", cfg.GroundCastAngle, 0f, 3.14f, Defaults.GroundCastAngle, "Which way the light comes from, so which way the shadow runs.");
                cfg.GroundCastLen = Knob("Length", cfg.GroundCastLen, 0f, 1f, Defaults.GroundCastLen, "How far the shadow reaches. A low light throws a long one.");
                ImGui.TextDisabled("  Cast from the actual silhouette, so it follows the pose.\n  Its edge widens as it runs; Softness below sets how much.");
            }
            else
            {
                cfg.GroundShadowX = Knob("Position X", cfg.GroundShadowX, -1.5f, 1.5f, Defaults.GroundShadowX, "Horizontal position (0 = centre). Reaches past both edges, for a subject standing off to the side.");
                cfg.GroundShadowY = Knob("Position Y", cfg.GroundShadowY, -0.5f, 2f, Defaults.GroundShadowY, "Vertical position, set to the subject's feet. 0 = bottom of frame, 1 = top.\nRuns past both, for a low camera or feet below the crop.");
                cfg.GroundShadowW = Knob("Width", cfg.GroundShadowW, 0.02f, 2f, Defaults.GroundShadowW, "Half-width of the shadow ellipse. Wide enough to take in the whole floor under a raking light.");
                cfg.GroundShadowH = Knob("Height", cfg.GroundShadowH, 0.005f, 1.2f, Defaults.GroundShadowH, "Half-height. Low for a flat ground-hugging shadow; raise it for a long one thrown toward the camera.");
            }
            cfg.GroundRipple = Knob("Softness", cfg.GroundRipple, 0f, 1f, Defaults.GroundRipple, "How soft the shadow's edge is.");
            var gt = ColorPick("Shadow tint", new Vector3(cfg.GroundTintR, cfg.GroundTintG, cfg.GroundTintB), new Vector3(Defaults.GroundTintR, Defaults.GroundTintG, Defaults.GroundTintB));
            cfg.GroundTintR = gt.X; cfg.GroundTintG = gt.Y; cfg.GroundTintB = gt.Z;
            ImGui.Separator();
            cfg.GroundLevel = Knob("Theme floor line", cfg.GroundLevel, 0.3f, 0.95f, Defaults.GroundLevel, "Only for themes that draw their own floor (Tempe, Forge, Synthwave, Sunset): the horizon / waterline height.");
        }

        DrawFlare(cfg);
    }
    private void SubjectBody(PluginConfig cfg)
    {

        if (!_live.DepthAvailable)
            ImGui.TextDisabled(_live.Enabled ? "Depth not available yet…" : "Enable live preview for these.");

        using (var grp = GroupEn("Rim & separation", cfg.RimStrength > 0f || cfg.SubjectPop > 0f, cfg.EnRim, v => cfg.EnRim = v, true, zoneGet: () => cfg.ZoneRim, zoneSet: v => cfg.ZoneRim = v))
        if (grp.Show)
        {
            cfg.RimStrength = Knob("Separation rim", cfg.RimStrength, 0f, 2f, Defaults.RimStrength, "Lights the subject's silhouette where it meets the background.");
            cfg.RimThreshold = Knob("Edge sensitivity", cfg.RimThreshold, 0.002f, 0.06f, Defaults.RimThreshold, "Lower = catches finer edges.", "%.3f");
            cfg.RimWidth = Knob("Rim width", cfg.RimWidth, 1f, 5f, Defaults.RimWidth, null, "%.0f");
            var rc = ColorPick("Rim color", new Vector3(cfg.RimR, cfg.RimG, cfg.RimB), new Vector3(Defaults.RimR, Defaults.RimG, Defaults.RimB));
            cfg.RimR = rc.X; cfg.RimG = rc.Y; cfg.RimB = rc.Z;

            ImGui.Spacing();
            ImGui.TextDisabled("Two outline colours — for two characters in one shot.");
            cfg.RimSplit = Knob("Split outline", cfg.RimSplit, 0f, 1f, Defaults.RimSplit,
                "Give each side of the frame its own outline colour. Depth can tell a subject from the\nbackground, but not one character from another at the same distance — so the divide is\nspatial: whoever stands left gets the first colour, whoever stands right gets the second.\nApplies to the rim AND the Body backlight, so both outlines agree. 0 = one colour.");
            if (cfg.RimSplit > 0f)
            {
                var r2 = ColorPick("  Second rim color", new Vector3(cfg.Rim2R, cfg.Rim2G, cfg.Rim2B), new Vector3(Defaults.Rim2R, Defaults.Rim2G, Defaults.Rim2B));
                cfg.Rim2R = r2.X; cfg.Rim2G = r2.Y; cfg.Rim2B = r2.Z;
                var b2 = ColorPick("  Second backlight", new Vector3(cfg.Backlight2R, cfg.Backlight2G, cfg.Backlight2B), new Vector3(Defaults.Backlight2R, Defaults.Backlight2G, Defaults.Backlight2B));
                cfg.Backlight2R = b2.X; cfg.Backlight2G = b2.Y; cfg.Backlight2B = b2.Z;
                cfg.RimSplitOffset = Knob("  Divide position", cfg.RimSplitOffset, -0.7f, 0.7f, Defaults.RimSplitOffset, "Slide the divide across the frame — line it up with your background seam.");
                cfg.RimSplitAngle = Knob("  Divide angle", cfg.RimSplitAngle, 0f, 3.14f, Defaults.RimSplitAngle, "0 = a left/right divide; ~1.57 = top/bottom.");
                cfg.RimSplitSoft = Knob("  Divide softness", cfg.RimSplitSoft, 0.005f, 0.4f, Defaults.RimSplitSoft, "How gradually one colour becomes the other.", "%.3f");
            }
            ImGui.Spacing();
            cfg.SubjectPop = Knob("Subject pop", cfg.SubjectPop, 0f, 1f, Defaults.SubjectPop, "Boost contrast + saturation on the near subject.");
        }

        using (var grp = GroupEn("Skin warmth & flush", cfg.SkinWarmth > 0f || cfg.SkinFlush > 0f, cfg.EnSkin, v => cfg.EnSkin = v, zoneGet: () => cfg.ZoneSkin, zoneSet: v => cfg.ZoneSkin = v))
        if (grp.Show)
        {
            if (!_live.DepthAvailable) ImGui.TextDisabled("Needs depth — enable live preview in gpose.");
            ImGui.TextDisabled("Warms the SUBJECT so skin reads alive, not flat.");
            cfg.SkinWarmth = Knob("Subsurface warmth", cfg.SkinWarmth, 0f, 1f, Defaults.SkinWarmth, "Warm glow in the midtone (fleshy) areas.");
            cfg.SkinFlush = Knob("Flush", cfg.SkinFlush, 0f, 1f, Defaults.SkinFlush, "Overall rosy tint on the subject.");
            var sk = ColorPick("Warmth / flush color", new Vector3(cfg.SkinTintR, cfg.SkinTintG, cfg.SkinTintB), new Vector3(Defaults.SkinTintR, Defaults.SkinTintG, Defaults.SkinTintB));
            cfg.SkinTintR = sk.X; cfg.SkinTintG = sk.Y; cfg.SkinTintB = sk.Z;
        }

        using (var grp = GroupEn("Beauty softening", cfg.BeautyAmount > 0f, cfg.EnBeauty, v => cfg.EnBeauty = v, zoneGet: () => cfg.ZoneBeauty, zoneSet: v => cfg.ZoneBeauty = v))
        if (grp.Show)
        {
            if (!_live.DepthAvailable) ImGui.TextDisabled("Needs depth — enable live preview in gpose.");
            ImGui.TextDisabled("A dreamy soft-focus bloom on the SUBJECT only (background stays crisp).\nSubject-masked version of Light ▸ Glow ▸ Glamour, which is full-frame.");
            cfg.BeautyAmount = Knob("Amount", cfg.BeautyAmount, 0f, 1f, Defaults.BeautyAmount, "Softening strength (0 = off).");
            cfg.BeautyRadius = Knob("Softness", cfg.BeautyRadius, 0f, 2f, Defaults.BeautyRadius, "How wide the diffusion spreads.");
            cfg.BeautyGlow = Knob("Highlight bloom", cfg.BeautyGlow, 0f, 1.5f, Defaults.BeautyGlow, "Extra glow lifted from the bright areas.");
        }

        using (var grp = GroupEn("Wet skin / sheen", cfg.WetAmount > 0f, cfg.EnWet, v => cfg.EnWet = v, zoneGet: () => cfg.ZoneWet, zoneSet: v => cfg.ZoneWet = v))
        if (grp.Show)
        {
            if (!_live.DepthAvailable)
                ImGui.TextDisabled("Needs depth — enable live preview in gpose.");
            ImGui.TextDisabled("A glossy wet-look on the SUBJECT (FFXIV's wet flag skips skin).");
            cfg.WetAmount = Knob("Amount", cfg.WetAmount, 0f, 1f, Defaults.WetAmount, "Master strength (0 = off).");
            cfg.WetCover = Knob("Coverage", cfg.WetCover, 0f, 1f, Defaults.WetCover,
                "1 is soaked all over. Lower leaves it wet in patches, as after a splash.");
            cfg.WetDeepen = Knob("Soak (darken)", cfg.WetDeepen, 0f, 1f, Defaults.WetDeepen, "The main wet cue: a water film darkens the whole surface (darks more than brights) and enriches saturation. Brightness comes back through the sheen. Wet hair/skin/fabric all read mostly through this.");
            ImGui.Spacing(); ImGui.TextDisabled("Sheen — how it catches light");
            cfg.WetHighlight = Knob("Highlight follow", cfg.WetHighlight, 0f, 2f, Defaults.WetHighlight, "Amplifies the character's EXISTING highlights, so the sheen tracks the real game / plugin key light wherever it falls. The most natural control.");
            cfg.WetFresnel = Knob("Edge sheen", cfg.WetFresnel, 0f, 2f, Defaults.WetFresnel, "Wet glow at grazing angles / relief edges. View-based, so it reads wet under any lighting.");
            cfg.WetShine = Knob("Directional glint", cfg.WetShine, 0f, 2f, Defaults.WetShine, "An added specular hotspot from the Light X/Y direction below (artistic control on top of the light-following sheen).");
            cfg.WetRough = Knob("Roughness", cfg.WetRough, 0f, 1f, Defaults.WetRough, "Tight glossy highlight (0) -> broad satin sheen (1).");
            cfg.WetShape = Knob("Follow body shape", cfg.WetShape, 0f, 1f, Defaults.WetShape,
                "Bends the sheen round the body, using depth: highlights run along the curve\n" +
                "of an arm or a shoulder instead of sitting on the skin like a print. The\n" +
                "biggest single step towards a wet body.");
            cfg.WetReflect = Knob("Reflect surroundings", cfg.WetReflect, 0f, 1f, Defaults.WetReflect,
                "Water is a mirror at a glancing angle. The sheen takes the colours around\n" +
                "the character instead of always being white: warm by a fire, blue at night.");
            if (cfg.WetShine > 0f)
            {
                cfg.WetLightX = Knob("Light X", cfg.WetLightX, -1f, 1f, Defaults.WetLightX, "Direction the directional glint catches from (left/right).");
                cfg.WetLightY = Knob("Light Y", cfg.WetLightY, -1f, 1f, Defaults.WetLightY, "Directional glint light (up/down).");
            }
            ImGui.Spacing(); ImGui.TextDisabled("Droplets");
            cfg.WetDroplets = Knob("Droplets", cfg.WetDroplets, 0f, 1f, Defaults.WetDroplets, "Beaded water on the skin (0 = smooth wet). Amount = coverage.");
            if (cfg.WetDroplets > 0f)
            {
                cfg.WetDropSize = Knob("  Bead size", cfg.WetDropSize, 0f, 1f, Defaults.WetDropSize, "Size of each droplet.");
                cfg.WetDropDensity = Knob("  Density", cfg.WetDropDensity, 0f, 1f, Defaults.WetDropDensity, "How many droplets (finer = more, smaller cells).");
                cfg.WetDropTrail = Knob("  Runs", cfg.WetDropTrail, 0f, 1f, Defaults.WetDropTrail, "Elongate droplets into downward runs / trickles.");
                cfg.WetRefract = Knob("  Lens drops", cfg.WetRefract, 0f, 1f, Defaults.WetRefract,
                    "Each bead shows what is under it, magnified, with a dark rim, a small bright\n" +
                    "caustic and a soft shadow beside it. What makes a drop look like water.");
            }
            ImGui.Spacing(); ImGui.TextDisabled("Running water");
            cfg.WetRuns = Knob("Runs", cfg.WetRuns, 0f, 1f, Defaults.WetRuns,
                "Thin threads of water finding their way down, each ending in a drop.");
            if (cfg.WetRuns > 0f)
                cfg.WetRunLen = Knob("  Length", cfg.WetRunLen, 0f, 1f, Defaults.WetRunLen, "How far each thread runs.");
            ImGui.Spacing();
            cfg.WetDepth = Knob("Subject depth", cfg.WetDepth, 0.02f, 0.4f, Defaults.WetDepth, "How near a pixel must be to count as the subject.", "%.3f");
        }

        ImGui.TextDisabled("Liquids \u2014 in progress, not in this build yet.");

    }

    private void ExportBody(PluginConfig cfg)
    {

        ImGui.TextDisabled("Aspect / crop");
        string[] an = LiveOverlay.AspectNames;
        int asp = cfg.ExportAspect < 0 || cfg.ExportAspect >= an.Length ? 0 : cfg.ExportAspect;
        ImGui.PushItemWidth(180f);
        if (ImGui.BeginCombo("##aspect", an[asp]))
        {
            for (int i = 0; i < an.Length; i++)
                if (ImGui.Selectable(an[i], asp == i)) { cfg.ExportAspect = i; _dirty = true; }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        if (cfg.ExportAspect != 0)
        {
            ImGui.SameLine();
            var sf = cfg.ShowExportFrame;
            if (ImGui.Checkbox("Show frame", ref sf)) { cfg.ShowExportFrame = sf; _dirty = true; }
            ImGui.TextDisabled("Export is cropped to this aspect (centered). The frame overlay in\ngpose shows exactly what will be saved.");
        }

        ImGui.Spacing();
        ImGui.TextDisabled("Quality");
        int[] scales = { 1, 2, 4 };
        int scIdx = Math.Max(0, Array.IndexOf(scales, Math.Clamp(cfg.ExportScale, 1, 4)));
        ImGui.PushItemWidth(180f);
        if (ImGui.BeginCombo("##exportscale", scales[scIdx] + "x  (supersampled)"))
        {
            for (int i = 0; i < scales.Length; i++)
                if (ImGui.Selectable(scales[i] + "x", scIdx == i)) { cfg.ExportScale = scales[i]; _dirty = true; }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        ImGui.TextDisabled(cfg.ExportScale > 1
            ? $"Renders the whole look at {cfg.ExportScale}x — backgrounds, patterns and\neffects gain real detail; the character is upscaled. Brief hitch on save."
            : "1x = the on-screen resolution. 2x / 4x render larger for a crisper image.");

        string[] fmts = { "PNG (lossless)", "JPEG (smaller)" };
        int fmt = Math.Clamp(cfg.ExportFormat, 0, 1);
        ImGui.TextUnformatted("Format"); ImGui.SameLine(70f); ImGui.PushItemWidth(180f);
        if (ImGui.BeginCombo("##exportfmt", fmts[fmt]))
        {
            for (int i = 0; i < fmts.Length; i++)
                if (ImGui.Selectable(fmts[i], fmt == i)) { cfg.ExportFormat = i; _dirty = true; }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        if (cfg.ExportFormat == 1)
        {
            cfg.ExportJpegQuality = (int)Knob("JPEG quality", cfg.ExportJpegQuality, 60f, 100f, Defaults.ExportJpegQuality,
                "Higher = better looking + bigger. 90-95 is visually near-lossless at a fraction of PNG's size; below ~80 artifacts start to show.", "%.0f");
            ImGui.TextDisabled("JPEG has no transparency and is lossy — use PNG if you need either.");
        }
        ImGui.Separator();

        using (var grp = GroupEn("Frame & corners", cfg.EnFrame, cfg.EnFrame, v => cfg.EnFrame = v))
        if (grp.Show)
        {
            ImGui.TextDisabled("A print-style mat and rounded corners on the SAVED image.\nEvery size is a share of the short side, so one setting looks right\non any layout — 16:9, 1:1 or 9:16 alike.");
            cfg.FrameMat = Knob("Mat width", cfg.FrameMat, 0f, 0.2f, Defaults.FrameMat, "The border band around the photo. 0 = no border.", "%.3f");
            if (cfg.FrameMat > 0f)
            {
                var mi = cfg.FrameMatInset;
                if (ImGui.Checkbox("Keep export size (inset mat)", ref mi)) { cfg.FrameMatInset = mi; _dirty = true; }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                    "On: the mat eats inward, so the saved file keeps exactly the size and\naspect your layout asked for — the picture is scaled down to fit inside\nthe border (area-averaged, so it stays clean).\nOff: the canvas grows outward by the mat, like a matted print, and the\noutput is a little larger than the chosen aspect.");
                var mc = ColorPick("Mat color", new Vector3(cfg.FrameMatR, cfg.FrameMatG, cfg.FrameMatB), new Vector3(Defaults.FrameMatR, Defaults.FrameMatG, Defaults.FrameMatB));
                cfg.FrameMatR = mc.X; cfg.FrameMatG = mc.Y; cfg.FrameMatB = mc.Z;
                cfg.FrameBottom = Knob("Bottom weight", cfg.FrameBottom, 0f, 1f, Defaults.FrameBottom, "Extra depth on the bottom band only — the classic gallery mat, which looks better balanced than an even border.");
                cfg.FrameShadow = Knob("Photo shadow", cfg.FrameShadow, 0f, 1f, Defaults.FrameShadow, "A soft shadow of the photo falling onto the mat, so the print sits above it instead of being flush.");
                cfg.FrameKeyline = Knob("Keyline", cfg.FrameKeyline, 0f, 0.01f, Defaults.FrameKeyline, "A hairline drawn where the photo meets the mat — the detail that makes a border look deliberate. 0 = none.", "%.4f");
                if (cfg.FrameKeyline > 0f)
                {
                    var kc = ColorPick("Keyline color", new Vector3(cfg.FrameKeyR, cfg.FrameKeyG, cfg.FrameKeyB), new Vector3(Defaults.FrameKeyR, Defaults.FrameKeyG, Defaults.FrameKeyB));
                    cfg.FrameKeyR = kc.X; cfg.FrameKeyG = kc.Y; cfg.FrameKeyB = kc.Z;
                }
            }
            ImGui.Spacing();
            cfg.FrameCorner = Knob("Photo corners", cfg.FrameCorner, 0f, 0.2f, Defaults.FrameCorner, "Corner radius of the photo itself. True anti-aliased arcs at any size or export scale.", "%.3f");
            if (cfg.FrameCorner > 0f || cfg.FrameOuterCorner > 0f)
                cfg.FrameSmooth = Knob("Corner smoothing", cfg.FrameSmooth, 0f, 1f, Defaults.FrameSmooth,
                    "Shapes the corner curve. 0 is a plain circular arc, which meets the straight edge with\nan abrupt change in curvature — the thing that makes a rounded rectangle look like a default.\nHigher eases it into a superellipse (a squircle): the continuous-curvature corner used by\nApple icons and Figma's corner smoothing. Around 0.6 reads deliberate without looking soft.");
            if (cfg.FrameMat > 0f)
                cfg.FrameOuterCorner = Knob("Outer corners", cfg.FrameOuterCorner, 0f, 0.2f, Defaults.FrameOuterCorner, "Corner radius of the outside of the mat.", "%.3f");
            var fa = cfg.FrameAlpha;
            if (ImGui.Checkbox("Transparent outside corners", ref fa)) { cfg.FrameAlpha = fa; _dirty = true; }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Rounded corners cut to real transparency instead of being filled\nwith the mat colour. PNG only — JPEG has no alpha and falls back\nto the mat colour automatically.");
            if (cfg.FrameAlpha && cfg.ExportFormat == 1)
                ImGui.TextDisabled("JPEG can't store transparency — corners will use the mat color.");
            ImGui.TextDisabled("Shown as an outline in the export frame overlay; the real\nframe is composed when you save.");
        }
        ImGui.Separator();

        var dir = cfg.OutputDirectory;
        ImGui.TextDisabled("Export folder");
        ImGui.PushItemWidth(-1f);
        if (ImGui.InputText("##dir", ref dir, 1024)) cfg.OutputDirectory = dir;
        if (ImGui.IsItemDeactivatedAfterEdit()) _dirty = true;
        ImGui.PopItemWidth();
        if (ImGui.Button("Browse…"))
        {
            _dialogs.OpenFolderDialog("Choose export folder", (ok, path) =>
            {
                if (ok && !string.IsNullOrWhiteSpace(path)) { cfg.OutputDirectory = path; cfg.Save(); }
            });
        }
        ImGui.SameLine();
        if (ImGui.Button("Open folder")) OpenOutputFolder();

        ImGui.Spacing();
        ImGui.Separator();
        using (ImRaii.Disabled(!_gate.IsActive))
        {
            if (ImGui.Button((cfg.ExportFormat == 1 ? "Capture GPose → Save JPEG" : "Capture GPose → Save PNG") + "###capture", new Vector2(-1f, 0))) RequestSave();
        }
        ImGui.TextDisabled(_gate.IsActive
            ? "Saves exactly what the preview shows (all effects baked in)."
            : "Enter GPose to capture.");

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextDisabled("Capture fix-ups — only if the image looks wrong");
        var cut = cfg.ExportTransparent;
        if (ImGui.Checkbox("Transparent background (PNG only)", ref cut))
        {
            cfg.ExportTransparent = cut;
            if (!cut) cfg.DebugShowMatte = false;
            _dirty = true;
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Export on nothing, for compositing elsewhere: the subject alone, or the inside\nof chosen masks.\n\n" +
            "Cutting around the subject switches the background style and the solid fill\n" +
            "off for the export only \u2014 the preview keeps showing the look as composed.\n\n" +
            "JPEG has no transparency, so this does nothing in that format.");

        if (cfg.ExportTransparent)
        {
            ImGui.Indent(10f);
            if (cfg.ExportFormat == 1)
                ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f),
                    "Format is JPEG, which has no transparency. Switch to PNG above.");

            bool byMasks = cfg.LiveMaskBits(cfg.ExportCutoutMasks) != 0;
            if (ImGui.RadioButton("  Keep the subject##cutsubj", !byMasks) && byMasks) { cfg.ExportCutoutMasks = 0; _dirty = true; }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Cut around the character by depth; the backdrop and fill go.");
            ImGui.SameLine();
            using (ImRaii.Disabled(!cfg.AnyMaskSetUp()))
            {
                if (ImGui.RadioButton("Keep inside masks##cutmask", byMasks) && !byMasks) { cfg.ExportCutoutMasks = cfg.DefaultCutoutMasks(); _dirty = true; }
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(cfg.AnyMaskSetUp()
                ? "Keep what is inside chosen masks \u2014 backdrop, fill, own settings and all \u2014 and make\neverything outside them transparent. Frames are chosen to start with."
                : "Set up a mask first (Masks, in the Color tab).");
            if (byMasks)
            {
                ImGui.TextUnformatted("  Keep inside");
                ImGui.SameLine();
                MaskToggles("ExportCut", () => cfg.ExportCutoutMasks, v => cfg.ExportCutoutMasks = v);
                ImGui.NewLine();
                bool keepSubject = cfg.ExportCutoutSubject;
                if (ImGui.Checkbox("  and the subject where it leaves them##cutks", ref keepSubject)) { cfg.ExportCutoutSubject = keepSubject; _dirty = true; }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip("A hand or a weapon reaching past the edge of the masks stays in the picture.");
                ImGui.TextDisabled("  Several masks: the button after the letters says how they combine.");
            }
            if (cfg.AnyMaskSetUp())
            {
                ImGui.TextUnformatted("  Remove inside");
                ImGui.SameLine();
                MaskToggles("ExportRemove", () => cfg.ExportExcludeMasks, v => cfg.ExportExcludeMasks = v);
                ImGui.NewLine();
                if (ZoneBits.MaskPart(cfg.ExportExcludeMasks) != 0)
                    ImGui.TextDisabled("  These masks come out transparent in the file, whatever is kept above.\n  Preview the matte does not show them; the saved PNG does.");
            }

            cfg.CutoutShrink = Knob("  Edge shrink", cfg.CutoutShrink, 0f, 1f, Defaults.CutoutShrink,
                "Pulls the matte inward. The depth silhouette is a little wider than the character, because the\nanti-aliased pixels along the edge are a blend of subject and whatever was behind it \u2014 keeping those\nfully opaque is what leaves a halo of old background around a cutout. Raise this until the halo goes.");
            cfg.CutoutFeather = Knob("  Edge softness", cfg.CutoutFeather, 0f, 1f, Defaults.CutoutFeather,
                "How sharply alpha falls off. A little softness hides the depth buffer's stair-stepping;\ntoo much makes the subject look like it is dissolving.");

            var mt = cfg.DebugShowMatte;
            if (ImGui.Checkbox("  Preview the matte", ref mt))
            {
                cfg.DebugShowMatte = mt;
                if (mt) { cfg.DebugShowGate = false; cfg.DebugShowDepth = false; cfg.DebugShowClipping = false; cfg.DebugShowMask = false; cfg.DebugShowBlur = false; }
                _dirty = true;
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                "Shows what will be transparent, over a checkerboard, so the edge can be\njudged here rather than after opening the file somewhere else.");
            if (cfg.DebugShowMatte)
                ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f), "  Matte preview is on \u2014 untick to see the shot.");

            ImGui.TextDisabled("  Hair and effect particles do not write depth, so they are kept whole\n  rather than cut cleanly. That is a limit of depth, not of the setting.");
            ImGui.Unindent(10f);
            ImGui.Spacing();
        }

        var emb = cfg.EmbedLookInPng;
        if (ImGui.Checkbox("Store the look inside exported PNGs", ref emb)) { cfg.EmbedLookInPng = emb; _dirty = true; }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Writes the settings into the file, so the image can be imported later\n" +
            "on the Looks tab to get its look back. Costs a few kilobytes and does\n" +
            "not touch a single pixel.\n\n" +
            "Only numbers travel. Element-layer image paths are left out, so nothing\n" +
            "about your folders goes into a picture you share. JPEG has nowhere to\n" +
            "put it, so it carries nothing either way.");
        ImGui.Spacing();

        var swap = cfg.SwapRedBlue;
        if (ImGui.Checkbox("Swap red/blue (fix blue tint)", ref swap)) { cfg.SwapRedBlue = swap; _dirty = true; }
        var flip = cfg.FlipVertical;
        if (ImGui.Checkbox("Flip vertically (fix upside-down)", ref flip)) { cfg.FlipVertical = flip; _dirty = true; }
    }

    private void DrawUniversalControls(PluginConfig cfg)
    {
        if (ImGui.Button("Randomize")) { Roll(cfg); _dirty = true; }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Roll whatever is not locked below — a coherent archetype + harmonious palette.\nKeep rolling until something catches your eye, then tweak.");
        ImGui.SameLine();
        using (ImRaii.Disabled(_rollUndo == null || _rollUndoId != ImGui.GetID("##rollscope")))
        {
            if (ImGui.Button("Undo")) { RestoreRoll(cfg); _dirty = true; }
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Restore the state from just before your last roll.");
        ImGui.SameLine();
        if (ImGui.SmallButton("?")) { }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Build any background from layers: a FIELD (gradient + noise + pattern),\na SCENE (horizon / ground / sun / mountains), ATMOSPHERE (light) and\nPARTICLES. Colours 1-5 + Accent are the shared palette above.");
        ImGui.TextDisabled("Lock:"); ImGui.SameLine();
        ImGui.Checkbox("Palette##lockpal", ref _lockPalette); ImGui.SameLine();
        ImGui.Checkbox("Structure##lockstruct", ref _lockStructure);

        if (ImGui.CollapsingHeader("Field##ufield", ImGuiTreeNodeFlags.DefaultOpen))
        {
            Combo("Base", "##univbase", UiBases, cfg.UnivBase, v => cfg.UnivBase = v);
            Combo("Noise", "##univnoise", UiNoises, cfg.UnivNoise, v => cfg.UnivNoise = v);
            if (cfg.UnivNoise > 0)
            {
                Combo("Combine", "##univblend", UiBlends, cfg.UnivBlend, v => cfg.UnivBlend = v);
                cfg.UnivNoiseAmt = Knob("Noise amount", cfg.UnivNoiseAmt, 0f, 1.5f, Defaults.UnivNoiseAmt, "How strongly the noise field expresses.");
                cfg.UnivNoiseScale = Knob("Noise scale", cfg.UnivNoiseScale, 0f, 3f, Defaults.UnivNoiseScale, "Noise frequency (higher = finer detail).");
            }
            cfg.UnivWarp = Knob("Domain warp", cfg.UnivWarp, 0f, 1.5f, Defaults.UnivWarp, "Distorts the whole field with a low-frequency swirl (organic look).");
            if (cfg.UnivWarp > 0f) cfg.UnivDetail = Knob("Warp detail", cfg.UnivDetail, 0f, 1f, Defaults.UnivDetail, "Finer (1) vs broader (0) warp.");
            Combo("Pattern", "##univpat", UiUpats, cfg.UnivPattern, v => cfg.UnivPattern = v);
            if (cfg.UnivPattern > 0)
            {
                Combo("  Blend", "##univpatblend", UiPatBlend, cfg.UnivPatBlend, v => cfg.UnivPatBlend = v);
                var pco = cfg.PatColOverride;
                if (ImGui.Checkbox("  Own pattern color", ref pco))
                {
                    cfg.PatColOverride = pco; _dirty = true;
                    if (pco && cfg.PatColR == 0f && cfg.PatColG == 0f && cfg.PatColB == 0f
                            && cfg.PatCol5R == 0f && cfg.PatCol5G == 0f && cfg.PatCol5B == 0f)
                    {
                        cfg.PatColR = Defaults.PatColR; cfg.PatColG = Defaults.PatColG; cfg.PatColB = Defaults.PatColB;
                        cfg.PatCol2R = Defaults.PatCol2R; cfg.PatCol2G = Defaults.PatCol2G; cfg.PatCol2B = Defaults.PatCol2B;
                        cfg.PatCol3R = Defaults.PatCol3R; cfg.PatCol3G = Defaults.PatCol3G; cfg.PatCol3B = Defaults.PatCol3B;
                        cfg.PatCol4R = Defaults.PatCol4R; cfg.PatCol4G = Defaults.PatCol4G; cfg.PatCol4B = Defaults.PatCol4B;
                        cfg.PatCol5R = Defaults.PatCol5R; cfg.PatCol5G = Defaults.PatCol5G; cfg.PatCol5B = Defaults.PatCol5B;
                        cfg.PatMatR = Defaults.PatMatR; cfg.PatMatG = Defaults.PatMatG; cfg.PatMatB = Defaults.PatMatB;
                        cfg.PatMatTint = Defaults.PatMatTint;
                    }
                }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                    "Patterns borrow the accent colour, which also drives stars, haze and glow —\nso a pattern could never be coloured on its own. Tick this to give it one.\nA Material below overrides it with its own colour.");
                if (cfg.PatColOverride)
                {
                    Combo("  Color mode", "##patcolmode", UiPatColMode, cfg.PatColMode, v => cfg.PatColMode = v);
                    if (cfg.PatColMode != 3 && cfg.PatColMode != 5)
                    {
                        var pc2 = ColorPick(cfg.PatColMode == 1 ? "  Color A" : ((cfg.PatColMode == 2 || cfg.PatColMode == 4) ? "  Stop 1" : "  Pattern color"), new Vector3(cfg.PatColR, cfg.PatColG, cfg.PatColB), new Vector3(Defaults.PatColR, Defaults.PatColG, Defaults.PatColB));
                        cfg.PatColR = pc2.X; cfg.PatColG = pc2.Y; cfg.PatColB = pc2.Z;
                    }
                    if (cfg.PatColMode == 1)
                    {
                        var pc3 = ColorPick("  Color B", new Vector3(cfg.PatCol2R, cfg.PatCol2G, cfg.PatCol2B), new Vector3(Defaults.PatCol2R, Defaults.PatCol2G, Defaults.PatCol2B));
                        cfg.PatCol2R = pc3.X; cfg.PatCol2G = pc3.Y; cfg.PatCol2B = pc3.Z;
                    }
                    if (cfg.PatColMode == 2 || cfg.PatColMode == 4)
                    {
                        var q2 = ColorPick("  Stop 2", new Vector3(cfg.PatCol2R, cfg.PatCol2G, cfg.PatCol2B), new Vector3(Defaults.PatCol2R, Defaults.PatCol2G, Defaults.PatCol2B));
                        cfg.PatCol2R = q2.X; cfg.PatCol2G = q2.Y; cfg.PatCol2B = q2.Z;
                        var q3 = ColorPick("  Stop 3", new Vector3(cfg.PatCol3R, cfg.PatCol3G, cfg.PatCol3B), new Vector3(Defaults.PatCol3R, Defaults.PatCol3G, Defaults.PatCol3B));
                        cfg.PatCol3R = q3.X; cfg.PatCol3G = q3.Y; cfg.PatCol3B = q3.Z;
                        var q4 = ColorPick("  Stop 4", new Vector3(cfg.PatCol4R, cfg.PatCol4G, cfg.PatCol4B), new Vector3(Defaults.PatCol4R, Defaults.PatCol4G, Defaults.PatCol4B));
                        cfg.PatCol4R = q4.X; cfg.PatCol4G = q4.Y; cfg.PatCol4B = q4.Z;
                        var q5 = ColorPick("  Stop 5", new Vector3(cfg.PatCol5R, cfg.PatCol5G, cfg.PatCol5B), new Vector3(Defaults.PatCol5R, Defaults.PatCol5G, Defaults.PatCol5B));
                        cfg.PatCol5R = q5.X; cfg.PatCol5G = q5.Y; cfg.PatCol5B = q5.Z;
                        if (ImGui.SmallButton("Rainbow##patrainbow"))
                        {
                            cfg.PatColR = 0.95f; cfg.PatColG = 0.25f; cfg.PatColB = 0.25f;
                            cfg.PatCol2R = 0.98f; cfg.PatCol2G = 0.72f; cfg.PatCol2B = 0.20f;
                            cfg.PatCol3R = 0.35f; cfg.PatCol3G = 0.85f; cfg.PatCol3B = 0.40f;
                            cfg.PatCol4R = 0.25f; cfg.PatCol4G = 0.60f; cfg.PatCol4B = 0.95f;
                            cfg.PatCol5R = 0.70f; cfg.PatCol5G = 0.35f; cfg.PatCol5B = 0.90f;
                            _dirty = true;
                        }
                        ImGui.SameLine();
                        if (ImGui.SmallButton("Sunset##patsunset"))
                        {
                            cfg.PatColR = 0.16f; cfg.PatColG = 0.10f; cfg.PatColB = 0.28f;
                            cfg.PatCol2R = 0.55f; cfg.PatCol2G = 0.18f; cfg.PatCol2B = 0.38f;
                            cfg.PatCol3R = 0.90f; cfg.PatCol3G = 0.36f; cfg.PatCol3B = 0.30f;
                            cfg.PatCol4R = 0.98f; cfg.PatCol4G = 0.68f; cfg.PatCol4B = 0.32f;
                            cfg.PatCol5R = 1.00f; cfg.PatCol5G = 0.92f; cfg.PatCol5B = 0.70f;
                            _dirty = true;
                        }
                        ImGui.SameLine();
                        if (ImGui.SmallButton("Fire##patfire"))
                        {
                            cfg.PatColR = 0.14f; cfg.PatColG = 0.02f; cfg.PatColB = 0.02f;
                            cfg.PatCol2R = 0.74f; cfg.PatCol2G = 0.11f; cfg.PatCol2B = 0.02f;
                            cfg.PatCol3R = 0.98f; cfg.PatCol3G = 0.42f; cfg.PatCol3B = 0.05f;
                            cfg.PatCol4R = 1.00f; cfg.PatCol4G = 0.80f; cfg.PatCol4B = 0.24f;
                            cfg.PatCol5R = 1.00f; cfg.PatCol5G = 0.97f; cfg.PatCol5B = 0.88f;
                            _dirty = true;
                        }
                        ImGui.SameLine(); ImGui.TextDisabled("presets");
                        if (cfg.PatColMode == 4)
                            ImGui.TextDisabled("  Stop 1 is the faintest part of the pattern, stop 5 the strongest.\n  With Flames + Fire that is ember red at the edges to white at the core.");
                    }
                    if (cfg.PatColMode == 5)
                        ImGui.TextDisabled("  Each field colours its own pattern, from its own 5 colors,\n  mapped to the pattern\u2019s density. Use this when two fields need\n  different pattern colors \u2014 green wind in front, purple bolts behind.");
                    if (cfg.PatColMode == 3)
                        ImGui.TextDisabled("  Uses the field's own 5 colors. Cohesive, but it can read as\n  camouflage against its own background \u2014 Palette gives you the\n  same arrangement in colors of your choosing.");
                }
                Combo("  Material", "##patmat", UiPatMat, cfg.PatMat, v => cfg.PatMat = v);
                if (cfg.PatMat > 0)
                {
                    var pmc = ColorPick("  Material color", new Vector3(cfg.PatMatR, cfg.PatMatG, cfg.PatMatB), new Vector3(Defaults.PatMatR, Defaults.PatMatG, Defaults.PatMatB));
                    cfg.PatMatR = pmc.X; cfg.PatMatG = pmc.Y; cfg.PatMatB = pmc.Z;
                    cfg.PatMatTint = Knob("  Material tint", cfg.PatMatTint, 0f, 1f, Defaults.PatMatTint,
                        "How far the material colour takes over the pattern colour. 1 = pure material (the old\nbehaviour). Lower it and your pattern colour shows through the body while the metal keeps\nits travel and its catch — that is how a coloured metal or a patina reads.");
                    ImGui.TextDisabled("  Roughness / sheen / highlight are shared by all fields.");
                    cfg.PatMatRough = Knob("  Roughness", cfg.PatMatRough, 0f, 1f, Defaults.PatMatRough, "Tight mirror highlight (0) -> broad satin (1).");
                    cfg.PatMatSheen = Knob("  Sheen", cfg.PatMatSheen, 0f, 2f, Defaults.PatMatSheen, "How strongly the catch reads. It can no longer burn to white — the top end rolls off — so this is safe to push.");
                    cfg.PatMatPos = Knob("  Highlight position", cfg.PatMatPos, 0f, 1f, Defaults.PatMatPos, "Slides the catch across the frame. Put it where you want the eye to go — usually just off your subject, not on them.");
                    cfg.PatMatRange = Knob("  Sweep range", cfg.PatMatRange, 0f, 1f, Defaults.PatMatRange, "How far the metal travels from shadow to catch across the frame. Low = an even sheet; high = a dramatic raking light.");
                    ImGui.TextDisabled("  Lit by the field's own light direction (Material group),\n  so the pattern agrees with whatever lights the backdrop.\n  Needs the Glow blend to show its highlights fully.");
                }
                cfg.UnivPatStrength = Knob("  Strength", cfg.UnivPatStrength, 0f, 1f, Defaults.UnivPatStrength,
                    "How strongly the pattern shows. Glow/Shade blend keep the field underneath (they compose cleanly); Ink replaces toward the accent colour. Scale = density, Scale Y = feature size.");
            }
            ImGui.TextDisabled("Shaping (shared knobs, in the groups below): Current flow = stretch/rise,\nFilament contrast = crush to veins, Vortex twist = swirl.");
        }

        if (ImGui.CollapsingHeader("Scene##uscene"))
        {
            cfg.UnivHorizon = Knob("Horizon", cfg.UnivHorizon, 0f, 0.95f, Defaults.UnivHorizon,
                "Splits the frame into sky and ground at this height. 0 = no horizon (a pure field). This one control turns the engine into a scene.");
            if (cfg.UnivHorizon > 0f)
                Combo("Ground", "##univground", UiGrounds, cfg.UnivGround, v => cfg.UnivGround = v);
            Combo("Orb (sun/moon)", "##univorb", UiOrbs, cfg.UnivOrb, v => cfg.UnivOrb = v);
            if (cfg.UnivOrb > 0)
            {
                cfg.UnivOrbX = Knob("Orb X", cfg.UnivOrbX, 0f, 1f, Defaults.UnivOrbX, "Horizontal position of the sun / moon.");
                cfg.UnivOrbY = Knob("Orb Y", cfg.UnivOrbY, 0f, 1f, Defaults.UnivOrbY, "Vertical position — just above the horizon for a sunset.");
                cfg.UnivOrbSize = Knob("Orb size", cfg.UnivOrbSize, 0.01f, 0.6f, Defaults.UnivOrbSize, "Radius. Core glow rides on the Glow knob.");
            }
            cfg.UnivRidges = Knob("Ridges", cfg.UnivRidges, 0f, 1f, Defaults.UnivRidges,
                "Layered mountain silhouettes receding into the distance (0 = off). Offset X/Y slides them.");
        }

        if (ImGui.CollapsingHeader("Atmosphere##uatmo"))
        {
            cfg.UnivCaustic = Knob("Caustics##univatmo", cfg.UnivCaustic, 0f, 1.5f, Defaults.UnivCaustic, "Rippling refracted-light web — water surface, ice, aether. Drifts with Current flow + Animation speed, tinted by Accent.");
            cfg.UnivShafts = Knob("Light shafts##univatmo", cfg.UnivShafts, 0f, 1.5f, Defaults.UnivShafts, "Volumetric god-ray beams fanning from the orb (or the top when no orb). Accent-tinted.");
            ImGui.TextDisabled("Haze, core glow, hue variation and stars live in the Glow group below.");
        }

        if (ImGui.CollapsingHeader("Particles##upart"))
        {
            Combo("Type", "##univpart", UiParts, cfg.UnivParticle, v => cfg.UnivParticle = v);
            if (cfg.UnivParticle > 0)
                ImGui.TextDisabled("Count / size come from Star count + Star size in the Glow group.");
        }

        var uac = ColorPick("Accent color", new Vector3(cfg.BgCol4R, cfg.BgCol4G, cfg.BgCol4B), new Vector3(Defaults.BgCol4R, Defaults.BgCol4G, Defaults.BgCol4B));
        cfg.BgCol4R = uac.X; cfg.BgCol4G = uac.Y; cfg.BgCol4B = uac.Z;
    }

    private void Combo(string label, string id, string[] items, int cur, Action<int> set)
    {
        int v = Math.Clamp(cur, 0, items.Length - 1);
        ImGui.TextUnformatted(label); ImGui.SameLine(120f); ImGui.PushItemWidth(-1f);
        if (ImGui.BeginCombo(id, items[v]))
        {
            for (int i = 0; i < items.Length; i++)
                if (ImGui.Selectable(items[i], v == i)) { set(i); _dirty = true; }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
    }

    private readonly Random _rng = new();
    private bool _lockPalette, _lockStructure;
    private Dictionary<string, object>? _rollUndo;
    private uint _rollUndoId;

    private static bool IsRollField(System.Reflection.PropertyInfo p) =>
        p.CanRead && p.CanWrite && (p.PropertyType == typeof(float) || p.PropertyType == typeof(int))
        && (p.Name.StartsWith("Univ") || p.Name.StartsWith("Bg"));

    private void SnapshotRoll(PluginConfig cfg)
    {
        _rollUndo = new Dictionary<string, object>();
        _rollUndoId = ImGui.GetID("##rollscope");
        foreach (var p in typeof(PluginConfig).GetProperties())
            if (IsRollField(p)) _rollUndo[p.Name] = p.GetValue(cfg)!;
    }

    private void RestoreRoll(PluginConfig cfg)
    {
        if (_rollUndo == null || _rollUndoId != ImGui.GetID("##rollscope")) return;
        foreach (var p in typeof(PluginConfig).GetProperties())
            if (IsRollField(p) && _rollUndo.TryGetValue(p.Name, out var v)) p.SetValue(cfg, v);
        _rollUndo = null;
    }

    private void Roll(PluginConfig cfg)
    {
        if (_lockPalette && _lockStructure) return;
        SnapshotRoll(cfg);
        if (!_lockStructure) RandomizeStructure(cfg);
        if (!_lockPalette) RandomizePalette(cfg);
    }

    private void RandomizePalette(PluginConfig cfg)
    {
        float baseHue = (float)_rng.NextDouble();
        float spread = 0.03f + (float)_rng.NextDouble() * 0.14f;
        float sat = 0.45f + (float)_rng.NextDouble() * 0.4f;
        Vector3 Ramp(int i)
        {
            float h = baseHue + (i - 2) * spread;
            float s = sat * (1f - i * 0.10f);
            float v = 0.06f + i / 4f * 0.9f;
            return Hsv(h, Math.Clamp(s, 0f, 1f), v);
        }
        var c1 = Ramp(0); cfg.BgTopR = c1.X; cfg.BgTopG = c1.Y; cfg.BgTopB = c1.Z;
        var c2 = Ramp(1); cfg.BgCol5R = c2.X; cfg.BgCol5G = c2.Y; cfg.BgCol5B = c2.Z;
        var c3 = Ramp(2); cfg.BgMidR = c3.X; cfg.BgMidG = c3.Y; cfg.BgMidB = c3.Z;
        var c4 = Ramp(3); cfg.BgCol6R = c4.X; cfg.BgCol6G = c4.Y; cfg.BgCol6B = c4.Z;
        var c5 = Ramp(4); cfg.BgBotR = c5.X; cfg.BgBotG = c5.Y; cfg.BgBotB = c5.Z;
        bool comp = _rng.NextDouble() < 0.4;
        var acc = Hsv(baseHue + (comp ? 0.5f : 0.12f), 0.7f, 0.95f);
        cfg.BgCol4R = acc.X; cfg.BgCol4G = acc.Y; cfg.BgCol4B = acc.Z;
    }

    private void RandomizeStructure(PluginConfig cfg)
    {
        float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
        bool Chance(double p) => _rng.NextDouble() < p;

        cfg.UnivHorizon = 0f; cfg.UnivGround = 0; cfg.UnivOrb = 0; cfg.UnivRidges = 0f;
        cfg.UnivCaustic = 0f; cfg.UnivShafts = 0f; cfg.UnivParticle = 0; cfg.UnivPattern = 0;
        cfg.BgTwist = 0f; cfg.BgNebContrast = 0f; cfg.BgHaze = 0f; cfg.BgHueVar = 0f;
        cfg.BgScale = R(4f, 12f); cfg.BgScaleY = R(4f, 12f); cfg.BgAngle = R(0f, 3.14f);
        cfg.BgGlow = R(0.2f, 0.8f); cfg.BgStars = 0f; cfg.BgFlow = 0f;

        int arch = _rng.Next(6);
        switch (arch)
        {
            case 0:
                cfg.UnivBase = _rng.Next(2, 6); cfg.UnivNoise = Chance(0.5) ? 5 : 2; cfg.UnivBlend = 0;
                cfg.UnivNoiseAmt = R(0.5f, 1.3f); cfg.UnivNoiseScale = R(0.4f, 1.4f);
                cfg.UnivWarp = R(0.4f, 1.2f); cfg.UnivDetail = R(0.2f, 0.7f);
                cfg.BgNebContrast = R(0.2f, 0.6f); cfg.BgHueVar = R(0f, 0.4f);
                cfg.BgStars = Chance(0.6) ? R(0.3f, 0.8f) : 0f; cfg.BgFlow = R(0f, 0.4f);
                if (Chance(0.4)) { cfg.UnivOrb = 3; cfg.UnivOrbX = R(0.3f, 0.7f); cfg.UnivOrbY = R(0.2f, 0.5f); cfg.UnivOrbSize = R(0.08f, 0.2f); }
                break;
            case 1:
                cfg.UnivBase = 0; cfg.UnivNoise = 1; cfg.UnivBlend = 0; cfg.UnivNoiseAmt = R(0.1f, 0.4f); cfg.UnivNoiseScale = R(0.3f, 0.8f);
                cfg.UnivHorizon = R(0.45f, 0.7f); cfg.UnivGround = _rng.Next(1, 6);
                cfg.UnivOrb = Chance(0.7) ? 1 : 3; cfg.UnivOrbX = R(0.25f, 0.75f); cfg.UnivOrbY = cfg.UnivHorizon - R(0.05f, 0.2f); cfg.UnivOrbSize = R(0.06f, 0.22f);
                cfg.UnivRidges = Chance(0.6) ? R(0.4f, 1f) : 0f;
                cfg.BgNebContrast = R(0.2f, 0.5f);
                break;
            case 2:
                cfg.UnivBase = 1; cfg.UnivNoise = Chance(0.5) ? 1 : 0; cfg.UnivNoiseAmt = R(0.2f, 0.6f);
                cfg.UnivCaustic = R(0.5f, 1.3f); cfg.UnivShafts = R(0.4f, 1.1f);
                cfg.UnivOrb = 3; cfg.UnivOrbX = R(0.3f, 0.7f); cfg.UnivOrbY = R(0f, 0.25f); cfg.UnivOrbSize = R(0.1f, 0.25f);
                cfg.UnivParticle = Chance(0.5) ? 5 : 0; cfg.BgHaze = R(0.2f, 0.5f); cfg.BgFlow = R(0.1f, 0.4f);
                break;
            case 3:
                cfg.UnivBase = _rng.Next(0, 6); cfg.UnivNoise = Chance(0.5) ? _rng.Next(1, 12) : 0; cfg.UnivBlend = _rng.Next(0, 6);
                cfg.UnivNoiseAmt = R(0.2f, 1f); cfg.UnivPattern = _rng.Next(1, 29);
                cfg.UnivPatBlend = _rng.Next(0, 3); cfg.UnivPatStrength = R(0.3f, 0.9f);
                cfg.UnivWarp = Chance(0.5) ? R(0.2f, 1f) : 0f; cfg.BgSharp = R(0f, 0.6f);
                cfg.BgTwist = Chance(0.4) ? R(-0.6f, 0.6f) : 0f;
                break;
            case 4:
                cfg.UnivBase = Chance(0.5) ? 5 : 1; cfg.UnivNoise = 2; cfg.UnivBlend = 0;
                cfg.UnivNoiseAmt = R(0.4f, 1f); cfg.UnivNoiseScale = R(0.5f, 1.5f);
                cfg.BgNebContrast = R(0.4f, 0.8f); cfg.BgTwist = R(-0.8f, 0.8f);
                cfg.BgStars = R(0.4f, 0.9f); cfg.BgHueVar = R(0f, 0.3f);
                cfg.UnivOrb = Chance(0.5) ? 2 : 0; cfg.UnivOrbX = 0.5f; cfg.UnivOrbY = R(0.3f, 0.5f); cfg.UnivOrbSize = R(0.1f, 0.3f);
                break;
            default:
                cfg.UnivBase = _rng.Next(0, 3); cfg.UnivNoise = Chance(0.5) ? 1 : 0; cfg.UnivNoiseAmt = R(0.1f, 0.4f);
                cfg.UnivParticle = _rng.Next(1, 7); cfg.BgStars = Chance(0.4) ? R(0.2f, 0.5f) : 0f;
                cfg.BgHaze = R(0.1f, 0.4f); cfg.BgGlow = R(0.4f, 1f);
                break;
        }
    }

    private static Vector3 Hsv(float h, float s, float v)
    {
        h = h - (float)Math.Floor(h);
        float i = h * 6f, f = i - (float)Math.Floor(i);
        float p = v * (1f - s), q = v * (1f - s * f), t = v * (1f - s * (1f - f));
        switch ((int)i % 6)
        {
            case 0: return new Vector3(v, t, p);
            case 1: return new Vector3(q, v, p);
            case 2: return new Vector3(p, v, t);
            case 3: return new Vector3(p, q, v);
            case 4: return new Vector3(t, p, v);
            default: return new Vector3(v, p, q);
        }
    }

    private void DrawSecondLayer(PluginConfig cfg)
    {
        ImGui.Spacing();
        ImGui.Separator();
        bool on = cfg.BgBStyle > 0;
        if (ImGui.Checkbox("Second field (combine)", ref on))
        {
            cfg.BgBStyle = on ? 27 : 0;
            if (on && cfg.BlendMix == 0) { cfg.BlendMix = 1; cfg.BlendMode = 3; }
            _dirty = true;
        }
        if (!on)
        {
            ImGui.TextDisabled("Adds a second procedural field mixed into this one background —\nsame engine, same controls, no themes.");
            return;
        }

        using var id = ImRaii.PushId("uni2");

        if (ImGui.Button("Copy first field \u2192 here"))
        {
            cfg.SaveBgBFrom(cfg);
            _dirty = true;
            _status = "Copied the first field into the second.";
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Overwrite this field with the first one, then adjust from there.\nUndo puts it back.");
        ImGui.SameLine();
        if (ImGui.Button("Copy here \u2192 first field"))
        {
            cfg.LoadBgBInto(cfg);
            _dirty = true;
            _status = "Copied the second field into the first.";
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Overwrite the FIRST field with this one. Undo puts it back.");
        ImGui.Spacing();

        cfg.LoadBgBInto(_scratch);
        _scratch.BgStyle = 27;

        ImGui.TextDisabled("The second field — its own colours, engine and placement.");
        var s1 = ColorPick("Color 1", new Vector3(_scratch.BgTopR, _scratch.BgTopG, _scratch.BgTopB), new Vector3(Defaults.BgTopR, Defaults.BgTopG, Defaults.BgTopB));
        _scratch.BgTopR = s1.X; _scratch.BgTopG = s1.Y; _scratch.BgTopB = s1.Z;
        var s2 = ColorPick("Color 2", new Vector3(_scratch.BgCol5R, _scratch.BgCol5G, _scratch.BgCol5B), new Vector3(Defaults.BgCol5R, Defaults.BgCol5G, Defaults.BgCol5B));
        _scratch.BgCol5R = s2.X; _scratch.BgCol5G = s2.Y; _scratch.BgCol5B = s2.Z;
        var s3 = ColorPick("Color 3", new Vector3(_scratch.BgMidR, _scratch.BgMidG, _scratch.BgMidB), new Vector3(Defaults.BgMidR, Defaults.BgMidG, Defaults.BgMidB));
        _scratch.BgMidR = s3.X; _scratch.BgMidG = s3.Y; _scratch.BgMidB = s3.Z;
        var s4 = ColorPick("Color 4", new Vector3(_scratch.BgCol6R, _scratch.BgCol6G, _scratch.BgCol6B), new Vector3(Defaults.BgCol6R, Defaults.BgCol6G, Defaults.BgCol6B));
        _scratch.BgCol6R = s4.X; _scratch.BgCol6G = s4.Y; _scratch.BgCol6B = s4.Z;
        var s5 = ColorPick("Color 5", new Vector3(_scratch.BgBotR, _scratch.BgBotG, _scratch.BgBotB), new Vector3(Defaults.BgBotR, Defaults.BgBotG, Defaults.BgBotB));
        _scratch.BgBotR = s5.X; _scratch.BgBotG = s5.Y; _scratch.BgBotB = s5.Z;

        DrawUniversalControls(_scratch);

        _scratch.BgScale = Knob("Scale", _scratch.BgScale, 1f, 40f, Defaults.BgScale, "Pattern density of the second field.", "%.0f");
        _scratch.BgScaleY = Knob("Scale Y", _scratch.BgScaleY, 1f, 40f, Defaults.BgScaleY, "Pattern size of the second field.", "%.0f");
        _scratch.BgAngle = Knob("Angle", _scratch.BgAngle, 0f, 3.14f, Defaults.BgAngle, "Rotation of the second field.");
        _scratch.BgSharp = Knob("Edge hardness", _scratch.BgSharp, 0f, 1f, Defaults.BgSharp, "Soft gradient (0) -> hard band (1).");
        _scratch.BgFbm = Knob("Detail", _scratch.BgFbm, 1f, 6f, Defaults.BgFbm, "Fractal octaves of the second field.", "%.0f");

        cfg.SaveBgBFrom(_scratch);

        ImGui.Spacing();
        using (ImRaii.PushId("seam")) DrawBlendControls(cfg);
    }

    private void DrawBlendControls(PluginConfig cfg)
    {
        var mixes = UiMixes;
        int mx = Math.Clamp(cfg.BlendMix, 0, mixes.Length - 1);
        ImGui.TextUnformatted("Combine"); ImGui.SameLine(110f); ImGui.PushItemWidth(-1f);
        if (ImGui.BeginCombo("##blendmix", mixes[mx]))
        {
            for (int i = 0; i < mixes.Length; i++)
                if (ImGui.Selectable(mixes[i], mx == i))
                {
                    cfg.BlendMix = i;
                    if (i > 0 && cfg.BlendMode != 3) cfg.BlendMode = 3;
                    else if (i == 0 && cfg.BlendMode == 3) cfg.BlendMode = 0;
                    _dirty = true;
                }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        if (cfg.BlendMix == 1 || cfg.BlendMix == 2 || cfg.BlendMix == 5 || cfg.BlendMix == 6)
            cfg.BlendMixLevel = Knob("Level", cfg.BlendMixLevel, 0f, 1f, Defaults.BlendMixLevel,
                "Threshold the combine keys off — for 'where B is bright', how bright a pixel must be before B shows. Feather controls how soft that cutoff is.");
        ImGui.TextDisabled(cfg.BlendMix == 0
            ? "Splits the frame along the seam below."
            : "Blends in one shared space; the seam below still confines it to a region.");
        ImGui.Separator();

        var modes = UiModes;
        int md = Math.Clamp(cfg.BlendMode, 0, modes.Length - 1);
        ImGui.TextUnformatted("Seam"); ImGui.SameLine(110f); ImGui.PushItemWidth(-1f);
        if (ImGui.BeginCombo("##blendmode", modes[md]))
        {
            for (int i = 0; i < modes.Length; i++)
                if (ImGui.Selectable(modes[i], md == i)) { cfg.BlendMode = i; _dirty = true; }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();

        if (cfg.BlendMode == 0)
        {
            cfg.BlendAngle = Knob("Angle", cfg.BlendAngle, 0f, 3.14f, Defaults.BlendAngle, "Orientation of the split. 0 = a left/right seam; ~1.57 = top/bottom.");
            cfg.BlendOffset = Knob("Position", cfg.BlendOffset, -0.7f, 0.7f, Defaults.BlendOffset, "Slide the seam across the frame (0 = centred).");
        }
        else if (cfg.BlendMode == 1)
        {
            cfg.BlendCx = Knob("Center X", cfg.BlendCx, 0f, 1f, Defaults.BlendCx, "Centre of B's region.");
            cfg.BlendCy = Knob("Center Y", cfg.BlendCy, 0f, 1f, Defaults.BlendCy, "Centre of B's region. 0 = bottom of frame, 1 = top.");
            cfg.BlendRadius = Knob("Radius", cfg.BlendRadius, 0f, 1f, Defaults.BlendRadius, "Size of B's region.");
            cfg.BlendEllipse = Knob("Oval", cfg.BlendEllipse, 0.2f, 3f, Defaults.BlendEllipse, "Vertical squash (1 = a circle).");
        }
        else
        {
            cfg.BlendDepthSplit = Knob("Depth split", cfg.BlendDepthSplit, 0f, 1f, Defaults.BlendDepthSplit, "B fills the scene past this depth; A fills what is nearer. Needs depth.");
        }

        cfg.BlendFeather = Knob("Feather", cfg.BlendFeather, 0.001f, 0.3f, Defaults.BlendFeather, "Half-width of the soft transition band (0 = a hard cut).");
        cfg.BlendNoiseAmt = Knob("Ragged edge", cfg.BlendNoiseAmt, 0f, 1f, Defaults.BlendNoiseAmt, "Perturb the seam with noise: a low Scale gives a wandering organic edge, a high Scale a granular dissolve.");
        if (cfg.BlendNoiseAmt > 0f)
            cfg.BlendNoiseScale = Knob("Ragged scale", cfg.BlendNoiseScale, 0.5f, 24f, Defaults.BlendNoiseScale, "Frequency of the seam noise: low = organic waves, high = fine dissolve.", "%.1f");
        cfg.BlendMatch = Knob("Brightness match", cfg.BlendMatch, 0f, 1f, Defaults.BlendMatch, "Ease a brightness step at the seam by nudging both sides toward each other — useful when the two styles have very different exposure.");
        cfg.BlendDepthBend = Knob("Depth bend", cfg.BlendDepthBend, -1f, 1f, Defaults.BlendDepthBend, "Let scene depth push the seam, so it reads as being in the world rather than on the lens. Needs depth.");
        if (cfg.BlendDepthBend != 0f) cfg.BlendDepthRef = Knob("Depth neutral", cfg.BlendDepthRef, 0f, 1f, Defaults.BlendDepthRef, "The depth the bend treats as flat — nearer bends one way, farther the other.");
    }

    private void DrawBgStyleGroup(PluginConfig cfg)
    {
            var styles = UiStyles;
            int st = cfg.BgStyle < 0 || cfg.BgStyle >= styles.Length ? 0 : cfg.BgStyle;
            var shown = UiShown;
            ImGui.TextUnformatted("Style"); ImGui.SameLine(110f);
            ImGui.PushItemWidth(-1f);
            if (ImGui.BeginCombo("##bgstyle", styles[st]))
            {
                bool inShown = Array.IndexOf(shown, st) >= 0;
                if (!inShown) { ImGui.Selectable(styles[st] + "  (legacy — use Custom)", true); ImGui.Separator(); }
                foreach (int s in shown)
                    if (ImGui.Selectable(styles[s], st == s)) { cfg.BgStyle = s; _dirty = true; }
                ImGui.EndCombo();
            }
            ImGui.PopItemWidth();
            ImGui.TextUnformatted("Preset"); ImGui.SameLine(110f);
            ImGui.PushItemWidth(-1f);
            if (ImGui.BeginCombo("##preset", "Load a theme…"))
            {
                foreach (var (name, _cat, _) in LookStore.Builtins)
                {
                    if (ImGui.Selectable(name))
                    {
                        LookStore.SeedBuiltins();
                        var keepB = new PluginConfig();
                        cfg.CopyBTo(keepB);
                        LookStore.Load(name, cfg);
                        cfg.CopyBFrom(keepB);
                        st = cfg.BgStyle; _dirty = true;
                    }
                }
                ImGui.EndCombo();
            }
            ImGui.PopItemWidth();
            var caps = BgCaps(st);
            {
                if (!ReferenceEquals(cfg, _scratch))
                {
                cfg.BgRecolor = Knob("Strength", cfg.BgRecolor, 0f, 1f, Defaults.BgRecolor, "How strongly the background style is applied (1 = fully replaces the background).");
                cfg.BgRecolorStart = Knob("Start (depth)", cfg.BgRecolorStart, 0f, 0.5f, Defaults.BgRecolorStart, "How far out the background begins. Lower it to catch a wall or object just behind the subject.");
                GateToggle(cfg, "backdrop");
                cfg.BgRecolorFeather = Knob("Cutoff softness", cfg.BgRecolorFeather, 0.003f, 0.3f, Defaults.BgRecolorFeather, "Width of the depth transition. LOW = a hard cut right behind the subject, so a wall/object just behind it still gets replaced without bleeding onto the subject. HIGH = a soft fade. To cover walls: lower Start and lower this together.", "%.3f");
                cfg.BgKeepVfx = Knob("Keep VFX", cfg.BgKeepVfx, 0f, 1f, Defaults.BgKeepVfx, "Keeps glowing effect particles that float AROUND the subject (they don't write depth, so the background would otherwise paint over them). 0 = off.");
                }
                else ImGui.TextDisabled("Strength, depth gate and Keep VFX are set once for the\nwhole backdrop, on the first field.");
                ImGui.Spacing();
                ImGui.TextDisabled("Key light on the backdrop — a real studio backdrop is never flat.");
                cfg.BackdropLightAmt = Knob("Backdrop light", cfg.BackdropLightAmt, -1f, 1f, Defaults.BackdropLightAmt, "Lights the backdrop with a hotspot that falls off outward, so it looks lit by the same lamp as your subject. Negative flips it (bright edges, dark centre).");
                if (cfg.BackdropLightAmt != 0f)
                {
                    cfg.BackdropLightX = Knob("  Light X", cfg.BackdropLightX, 0f, 1f, Defaults.BackdropLightX, "Hotspot position — put it where your key light is.");
                    cfg.BackdropLightY = Knob("  Light Y", cfg.BackdropLightY, 0f, 1f, Defaults.BackdropLightY, "Hotspot height. 0 = bottom of frame, 1 = top.");
                    cfg.BackdropLightSize = Knob("  Spread", cfg.BackdropLightSize, 0.1f, 1.5f, Defaults.BackdropLightSize, "How broad the pool of light on the backdrop is.");
                }
                cfg.Phase = Knob("Pattern phase", cfg.Phase, 0f, 60f, Defaults.Phase,
                    "WHERE the procedural pattern sits, in seconds, as a value you pick.\n\n" +
                    "Clouds, motes, water, sparks and spinning elements all run off one time\n" +
                    "value. It used to be a clock that ran while the preview was open, which\n" +
                    "meant the moment you got was whenever you happened to press save. Now it\n" +
                    "is a number: scrub it to choose the moment, and it saves with the look, so\n" +
                    "the same look gives the same picture every time.", "%.2f");
            }
            var b1 = ColorPick("Color 1", new Vector3(cfg.BgTopR, cfg.BgTopG, cfg.BgTopB), new Vector3(Defaults.BgTopR, Defaults.BgTopG, Defaults.BgTopB));
            cfg.BgTopR = b1.X; cfg.BgTopG = b1.Y; cfg.BgTopB = b1.Z;
            if (caps.ramp)
            {
                var r2 = ColorPick("Color 2", new Vector3(cfg.BgCol5R, cfg.BgCol5G, cfg.BgCol5B), new Vector3(Defaults.BgCol5R, Defaults.BgCol5G, Defaults.BgCol5B));
                cfg.BgCol5R = r2.X; cfg.BgCol5G = r2.Y; cfg.BgCol5B = r2.Z;
                var r3 = ColorPick("Color 3", new Vector3(cfg.BgMidR, cfg.BgMidG, cfg.BgMidB), new Vector3(Defaults.BgMidR, Defaults.BgMidG, Defaults.BgMidB));
                cfg.BgMidR = r3.X; cfg.BgMidG = r3.Y; cfg.BgMidB = r3.Z;
                var r4 = ColorPick("Color 4", new Vector3(cfg.BgCol6R, cfg.BgCol6G, cfg.BgCol6B), new Vector3(Defaults.BgCol6R, Defaults.BgCol6G, Defaults.BgCol6B));
                cfg.BgCol6R = r4.X; cfg.BgCol6G = r4.Y; cfg.BgCol6B = r4.Z;
                var r5 = ColorPick("Color 5", new Vector3(cfg.BgBotR, cfg.BgBotG, cfg.BgBotB), new Vector3(Defaults.BgBotR, Defaults.BgBotG, Defaults.BgBotB));
                cfg.BgBotR = r5.X; cfg.BgBotG = r5.Y; cfg.BgBotB = r5.Z;
                ImGui.TextDisabled(st == 18
                    ? "Color 1 = night sky; Colors 2-5 = aurora light (green -> pink)."
                    : st == 19
                    ? "Colors 1-5 = sky (top -> horizon). Neon grid uses the glow color; Scale = grid density, Scale Y = sun size."
                    : st == 20
                    ? "Colors 1-5 = sky (top -> horizon); glow color = the moon. Scale = clouds, Scale Y = moon size, Offset = moon position."
                    : st == 21
                    ? "Tempe's variant: Colors 1-5 = the crimson abyss; glow color = the moon's red iris (the relic). Her teal aether is baked in. Scale = clouds, Scale Y = moon size, Offset = moon position. Floor height is 'Theme floor line' (Light ▸ Ground shadow)."
                    : st == 22
                    ? "Forge: Colors 1-5 = sooty ambient (top -> ember low); glow color = the sparks. Scale = spark density, Scale Y = furnace size, Offset = furnace position. Molten trough sits at the Ground level."
                    : st == 23
                    ? "Artisan's Rest: Colors 1-5 = the dusk sky; glow color = the hearth warmth. Bokeh lights are the 8 craft-class colors. Scale = bokeh density, Offset = glow position."
                    : st == 24
                    ? "Sunset: Colors 1-5 = the sky (top -> horizon); glow color = the sun. Scale = cloud scale, Scale Y = horizon height, Offset X = sun position, Core glow = bloom."
                    : st == 25
                    ? "Sin Eater: Colors 1-5 = the cold void; glow color = the Light. Background only (VFX-safe). Scale = crystal density, Scale Y = halo size, Offset = the Light's position."
                    : st == 28
                    ? "Evercold: Colors 1-5 = the cold sky (top -> icy horizon); glow color = the cold light / ice glow. Scale = frost density, Scale Y = snow horizon height, Offset X = cold sun position. Snow drifts with Animation speed."
                    : "5-colour gradient: Color 1 (dark) -> Color 5 (bright).");
            }
            else
            {
                if (caps.c2)
                {
                    var b2 = ColorPick("Color 2", new Vector3(cfg.BgBotR, cfg.BgBotG, cfg.BgBotB), new Vector3(Defaults.BgBotR, Defaults.BgBotG, Defaults.BgBotB));
                    cfg.BgBotR = b2.X; cfg.BgBotG = b2.Y; cfg.BgBotB = b2.Z;
                }
                if (caps.c3)
                {
                    var b3 = ColorPick("Color 3", new Vector3(cfg.BgMidR, cfg.BgMidG, cfg.BgMidB), new Vector3(Defaults.BgMidR, Defaults.BgMidG, Defaults.BgMidB));
                    cfg.BgMidR = b3.X; cfg.BgMidG = b3.Y; cfg.BgMidB = b3.Z;
                    ImGui.TextDisabled($"Color 3 = {caps.c3role} for this style.");
                }
            }
            if (caps.scaleX)
                cfg.BgScale = Knob(caps.scaleY ? "Scale X" : "Scale", cfg.BgScale, 1f, 40f, Defaults.BgScale, "Pattern density (higher = finer / more repeats).", "%.0f");
            if (caps.scaleY)
                cfg.BgScaleY = Knob("Scale Y", cfg.BgScaleY, 1f, 40f, Defaults.BgScaleY, "Vertical density — set different from Scale X for stretched checker / oval dots / a rectangular grid.", "%.0f");
            if (caps.angle)
                cfg.BgAngle = Knob("Pattern angle", cfg.BgAngle, 0f, 3.14f, Defaults.BgAngle, "Rotation / phase of the pattern.");
            if (caps.hardness)
                cfg.BgSharp = Knob("Edge hardness", cfg.BgSharp, 0f, 1f, Defaults.BgSharp, "Soft gradient (0) -> hard band (1).");
            if (caps.offset)
            {
                cfg.BgOffX = Knob("Offset X", cfg.BgOffX, -1f, 1f, Defaults.BgOffX, "Pan the whole pattern horizontally (moves gradient / radial / spiral centre).");
                cfg.BgOffY = Knob("Offset Y", cfg.BgOffY, -1f, 1f, Defaults.BgOffY, "Pan the whole pattern vertically.");
            }
            cfg.BgGrain = Knob("Background grain", cfg.BgGrain, 0f, 1f, Defaults.BgGrain, "Film grain on the background only.");

            if (st == 26)
            {
                var grad = UiGrad;
                int gt = cfg.BgGradType < 0 || cfg.BgGradType >= grad.Length ? 0 : cfg.BgGradType;
                ImGui.TextUnformatted("Gradient"); ImGui.SameLine(110f); ImGui.PushItemWidth(-1f);
                if (ImGui.BeginCombo("##gradtype", grad[gt])) { for (int i = 0; i < grad.Length; i++) if (ImGui.Selectable(grad[i], gt == i)) { cfg.BgGradType = i; _dirty = true; } ImGui.EndCombo(); }
                ImGui.PopItemWidth();
                var pats = UiPats;
                int pm = cfg.BgPatMode < 0 || cfg.BgPatMode >= pats.Length ? 0 : cfg.BgPatMode;
                ImGui.TextUnformatted("Pattern"); ImGui.SameLine(110f); ImGui.PushItemWidth(-1f);
                if (ImGui.BeginCombo("##patmode", pats[pm])) { for (int i = 0; i < pats.Length; i++) if (ImGui.Selectable(pats[i], pm == i)) { cfg.BgPatMode = i; _dirty = true; } ImGui.EndCombo(); }
                ImGui.PopItemWidth();
                if (cfg.BgPatMode > 0)
                {
                    cfg.BgPatStrength = Knob("Pattern strength", cfg.BgPatStrength, 0f, 1f, 0.5f, "How strongly the pattern shows over the gradient.");
                    cfg.BgPatAngle = Knob("Pattern rotation", cfg.BgPatAngle, -3.14f, 3.14f, 0f, "Rotate the pattern.");
                    var pc = ColorPick("Pattern color", new Vector3(cfg.BgCol4R, cfg.BgCol4G, cfg.BgCol4B), new Vector3(1f, 1f, 1f));
                    cfg.BgCol4R = pc.X; cfg.BgCol4G = pc.Y; cfg.BgCol4B = pc.Z;
                }
                cfg.BgNebContrast = Knob("Noise clouds", cfg.BgNebContrast, 0f, 1f, Defaults.BgNebContrast, "Fractal-noise overlay over the gradient.");
                if (cfg.BgNebContrast > 0f) cfg.BgNebWarp = Knob("Noise warp", cfg.BgNebWarp, 0f, 1f, Defaults.BgNebWarp, "Swirl the noise.");
                ImGui.TextDisabled("Scale = pattern density, Scale Y = pattern size, Angle = gradient direction,\nHardness = gradient edge. Stars/vignette/grain (glow group) apply too.");
            }

            if (st == 27)
            {
                DrawUniversalControls(cfg);
                DrawSecondLayer(cfg);
            }

            bool isNebulaOrNoise = st == 13 || st == 14 || st == 16;
            bool isNebulaFamily = st == 14 || st == 16;

            ImGui.Spacing();
            if (ImGui.CollapsingHeader("Glow & atmosphere"))
            {
                var b4 = ColorPick("Star / glow color", new Vector3(cfg.BgCol4R, cfg.BgCol4G, cfg.BgCol4B), new Vector3(Defaults.BgCol4R, Defaults.BgCol4G, Defaults.BgCol4B));
                cfg.BgCol4R = b4.X; cfg.BgCol4G = b4.Y; cfg.BgCol4B = b4.Z;
                if (isNebulaFamily)
                {
                    cfg.BgFbm = Knob("Detail", cfg.BgFbm, 1f, 6f, Defaults.BgFbm, "Fractal octaves — more = finer, wispier structure.", "%.0f");
                    cfg.BgNebWarp = Knob("Aether tendrils", cfg.BgNebWarp, 0f, 1f, Defaults.BgNebWarp, "Domain-warps the clouds/arms into flowing, marbled turbulence.");
                    cfg.BgNebContrast = Knob("Filament contrast", cfg.BgNebContrast, 0f, 1f, Defaults.BgNebContrast, "Crushes toward black, leaving thin glowing filaments — the void look.");
                    cfg.BgFlow = Knob("Current flow", cfg.BgFlow, 0f, 1f, Defaults.BgFlow, "Stretches the structure into streaming directional currents.");
                    cfg.BgTwist = Knob(st == 16 ? "Churn" : "Vortex twist", cfg.BgTwist, -1f, 1f, Defaults.BgTwist, st == 16 ? "Swirls the aether around the subject (no hole/portal)." : "Spirals the whole field into the centre — a portal vortex.");
                    cfg.BgHaze = Knob("Depth haze", cfg.BgHaze, 0f, 1f, Defaults.BgHaze, "Soft low-frequency glow behind the structure for atmospheric depth.");
                }
                if (st == 18)
                {
                    cfg.BgFbm = Knob("Detail", cfg.BgFbm, 1f, 6f, Defaults.BgFbm, "Fractal detail of the curtains' motion.", "%.0f");
                    cfg.BgNebWarp = Knob("Curtain wave", cfg.BgNebWarp, 0f, 1f, Defaults.BgNebWarp, "How much the light curtains ripple and braid.");
                    cfg.BgTwist = Knob("Drift", cfg.BgTwist, -1f, 1f, Defaults.BgTwist, "Sideways shear/drift of the curtains.");
                    cfg.BgHueVar = Knob("Hue drift", cfg.BgHueVar, 0f, 1f, Defaults.BgHueVar, "Shimmering hue variation across the light.");
                }
                if (st == 20 || st == 21)
                {
                    cfg.BgFbm = Knob("Cloud detail", cfg.BgFbm, 1f, 6f, Defaults.BgFbm, "Fractal detail of the drifting clouds.", "%.0f");
                    cfg.BgNebWarp = Knob("Cloud wisps", cfg.BgNebWarp, 0f, 1f, Defaults.BgNebWarp, "How torn / wispy the clouds are.");
                    cfg.BgNebContrast = Knob("Cloud density", cfg.BgNebContrast, 0f, 1f, Defaults.BgNebContrast, "How much of the sky the clouds cover.");
                    cfg.BgTwist = Knob("Cloud drift", cfg.BgTwist, -1f, 1f, Defaults.BgTwist, "Sideways drift of the clouds.");
                }
                if (st == 25)
                {
                    ImGui.TextDisabled("Background only — leaves the subject & its VFX untouched.");
                    cfg.BgNebContrast = Knob("Colour drain", cfg.BgNebContrast, 0f, 1f, Defaults.BgNebContrast, "Drains the colour into cold shadow — higher = colder / greyer.");
                    cfg.BgHaze = Knob("Grief mist", cfg.BgHaze, 0f, 1f, Defaults.BgHaze, "Cold soul-wisps drifting through the dark.");
                    cfg.BgNebWarp = Knob("Crystal jaggedness", cfg.BgNebWarp, 0f, 1f, Defaults.BgNebWarp, "How jagged / warped the crystalline fractures & light-dendrites are.");
                    cfg.BgDisperse = Knob("Halo prism", cfg.BgDisperse, 0f, 1f, Defaults.BgDisperse, "Chromatic split of the eclipse ring (cold prismatic sheen).");
                    cfg.BgSparkle = Knob("Light feathers", cfg.BgSparkle, 0f, 1f, Defaults.BgSparkle, "Drifting soft light-feathers that catch the god-rays.");
                    cfg.BgEmbers = Knob("Grief motes", cfg.BgEmbers, 0f, 1f, Defaults.BgEmbers, "Drifting soul-blue flecks (glint in the light).");
                    cfg.BgEmberSize = Knob("Mote size", cfg.BgEmberSize, 0f, 1f, Defaults.BgEmberSize, "Size of the drifting flecks.");
                    cfg.BgFlow = Knob("Fall speed", cfg.BgFlow, -1f, 1f, Defaults.BgFlow, "How fast the motes & feathers fall / drift.");
                    cfg.BgGrain = Knob("Cold grain", cfg.BgGrain, 0f, 1f, Defaults.BgGrain, "Cold film grain over the void.");
                    ImGui.TextDisabled("Scale = crystal density, Scale Y = halo size, Offset = the Light.");
                }
                if (st == 24)
                {
                    cfg.BgNebContrast = Knob("Cloud density", cfg.BgNebContrast, 0f, 1f, Defaults.BgNebContrast, "How much cloud streaks the sky.");
                    cfg.BgNebWarp = Knob("Cloud wisps", cfg.BgNebWarp, 0f, 1f, Defaults.BgNebWarp, "How torn / wispy the clouds are.");
                    cfg.BgTwist = Knob("Cloud drift", cfg.BgTwist, -1f, 1f, Defaults.BgTwist, "Sideways drift of the clouds.");
                    cfg.BgFlow = Knob("Water shimmer", cfg.BgFlow, -1f, 1f, Defaults.BgFlow, "Animates the sun-glitter on the water.");
                    ImGui.TextDisabled("Scale Y = horizon height, Offset X = sun position.");
                }
                if (st == 23)
                {
                    ImGui.TextDisabled("Soft bokeh in the 8 crafting-class colors, drifting over a calm dusk.");
                    cfg.BgTwist = Knob("Drift X", cfg.BgTwist, -1f, 1f, Defaults.BgTwist, "Sideways drift of the bokeh lights.");
                    cfg.BgFlow = Knob("Drift Y", cfg.BgFlow, -1f, 1f, Defaults.BgFlow, "Vertical drift of the bokeh lights.");
                }
                if (st == 22)
                {
                    cfg.BgEmbers = Knob("Sparks", cfg.BgEmbers, 0f, 1f, Defaults.BgEmbers, "Rising, twinkling forge sparks (size = Ember size below).");
                    cfg.BgEmberSize = Knob("Spark size", cfg.BgEmberSize, 0f, 1f, Defaults.BgEmberSize, "Size of the sparks.");
                    cfg.BgNebWarp = Knob("Flame turbulence", cfg.BgNebWarp, 0f, 1f, Defaults.BgNebWarp, "How much the furnace flames writhe.");
                    cfg.BgFlow = Knob("Flow", cfg.BgFlow, -1f, 1f, Defaults.BgFlow, "Drift of the flames, sparks and molten metal.");
                    cfg.BgTwist = Knob("Spark drift", cfg.BgTwist, -1f, 1f, Defaults.BgTwist, "Sideways lean of the rising sparks.");
                    cfg.BgHaze = Knob("Heat shimmer", cfg.BgHaze, 0f, 1f, Defaults.BgHaze, "Rippling heat-haze distortion above the forge.");
                    ImGui.TextDisabled("Molten trough height = 'Theme floor line' (Light ▸ Ground shadow).");
                }
                if (st == 21)
                    ImGui.TextDisabled("Floor height = 'Theme floor line' (Light ▸ Ground shadow).");
                if (isNebulaOrNoise)
                    cfg.BgHueVar = Knob("Hue variation", cfg.BgHueVar, 0f, 1f, Defaults.BgHueVar, "Drifts the hue across the clouds for richer, multi-toned colour.");
                cfg.BgStars = Knob("Stars", cfg.BgStars, 0f, 1f, Defaults.BgStars, "Procedural starfield over the background (works on any style).");
                if (cfg.BgStars > 0f || st == 15)
                {
                    cfg.BgStarDensity = Knob("Star count", cfg.BgStarDensity, 8f, 120f, Defaults.BgStarDensity, "How many stars.", "%.0f");
                    cfg.BgStarSize = Knob("Star size", cfg.BgStarSize, 0f, 1f, Defaults.BgStarSize, "Star / sparkle size.");
                    if (st != 25) cfg.BgSparkle = Knob("Sparkle spikes", cfg.BgSparkle, 0f, 1f, Defaults.BgSparkle, "Diffraction cross-spikes on the brightest stars.");
                }
            if (st != 22 && st != 25)
            {
            cfg.BgEmbers = Knob("Embers / motes", cfg.BgEmbers, 0f, 1f, Defaults.BgEmbers, "Drifting dust motes catching the light — atmosphere & life.");
                if (cfg.BgEmbers > 0f)
                    cfg.BgEmberSize = Knob("Ember size", cfg.BgEmberSize, 0f, 1f, Defaults.BgEmberSize, "Size of the soft motes.");
                }
            cfg.BgGlow = Knob("Core glow", cfg.BgGlow, 0f, 2f, Defaults.BgGlow, "Makes the bright wisps and stars self-illuminate (fake bloom).");
                cfg.BgVignette = Knob("Center glow / falloff", cfg.BgVignette, 0f, 1f, Defaults.BgVignette, "Bright centre fading to dark edges, like a spotlight behind the subject.");
                cfg.BgVoidCore = Knob("Void core (dark)", cfg.BgVoidCore, 0f, 1f, Defaults.BgVoidCore, "A dark absorbing centre that swallows light — the opposite of the centre glow.");
                cfg.BgVoidRing = Knob("Void ring", cfg.BgVoidRing, 0f, 1f, Defaults.BgVoidRing, "A glowing accretion ring around the void core (uses the star / glow colour).");
                if (cfg.BgVoidCore > 0f || cfg.BgVoidRing > 0f || cfg.BgRing2 > 0f)
                {
                    cfg.BgRingWidth = Knob("Ring width", cfg.BgRingWidth, 0.2f, 3f, Defaults.BgRingWidth, "Thickness of the accretion ring.");
                    cfg.BgDisperse = Knob("Ring dispersion", cfg.BgDisperse, 0f, 1f, Defaults.BgDisperse, "Chromatic rainbow fringing across the ring — cinematic.");
                    cfg.BgRing2 = Knob("Outer halo ring", cfg.BgRing2, 0f, 1f, Defaults.BgRing2, "A faint second ring further out, for depth.");
                }
                if (cfg.BgVignette > 0f || cfg.BgVoidCore > 0f || cfg.BgVoidRing > 0f || cfg.BgRing2 > 0f)
                    cfg.BgVignetteSize = Knob("Center / core radius", cfg.BgVignetteSize, 0.15f, 1.5f, Defaults.BgVignetteSize, "Radius of the centre glow, void core and rings.");
                cfg.BgBright = Knob("Brightness", cfg.BgBright, -0.9f, 2f, Defaults.BgBright, "Overall background exposure.");

                bool aquatic = st == 17 || cfg.BgCausticAmt > 0f || cfg.BgShafts > 0f || cfg.BgBubbles > 0f;
                if (aquatic)
                {
                    ImGui.Spacing();
                    ImGui.TextUnformatted("Underwater");
                    cfg.BgCausticAmt = Knob("Caustics", cfg.BgCausticAmt, 0f, 2f, Defaults.BgCausticAmt, "Rippling refracted-light web (scale = Scale, ripple = Aether tendrils).");
                    cfg.BgShafts = Knob("Light shafts", cfg.BgShafts, 0f, 2f, Defaults.BgShafts, "God-ray beams descending from the surface.");
                    cfg.BgBubbles = Knob("Bubbles", cfg.BgBubbles, 0f, 1f, Defaults.BgBubbles, "Rising bubbles (size = Ember size).");
                }
            }

            ImGui.Spacing();
            if (ImGui.CollapsingHeader("Warps (stack any combination)"))
            {
                var warps = UiWarps;
                foreach (var (label, bit) in warps)
                {
                    bool on = (cfg.BgWarp & bit) != 0;
                    if (ImGui.Checkbox(label, ref on))
                    {
                        cfg.BgWarp = on ? (cfg.BgWarp | bit) : (cfg.BgWarp & ~bit);
                        _dirty = true;
                    }
                }
                if ((cfg.BgWarp & (1 | 2 | 4)) != 0)
                {
                    cfg.BgWarpAmt = Knob("Swirl/bulge amount", cfg.BgWarpAmt, 0f, 2f, Defaults.BgWarpAmt, "Strength of the swirl and bulge/pinch warps.");
                    cfg.BgWarpScale = Knob("Kaleido segments", cfg.BgWarpScale, 2f, 24f, Defaults.BgWarpScale, "Number of mirrored kaleidoscope segments.", "%.0f");
                }
                if ((cfg.BgWarp & (8 | 16)) != 0)
                {
                    cfg.BgWarpAmt2 = Knob("Wave/ripple amount", cfg.BgWarpAmt2, 0f, 2f, Defaults.BgWarpAmt2, "Strength of the wave and ripple warps.");
                    cfg.BgWarpScale2 = Knob("Wave/ripple frequency", cfg.BgWarpScale2, 1f, 24f, Defaults.BgWarpScale2, "How many wave / ripple cycles across the screen.", "%.0f");
                }
                if (cfg.BgWarp != 0)
                {
                    cfg.BgWarpX = Knob("Warp centre X", cfg.BgWarpX, 0f, 1f, Defaults.BgWarpX, "Pivot of swirl / bulge / kaleido / ripple.");
                    cfg.BgWarpY = Knob("Warp centre Y", cfg.BgWarpY, 0f, 1f, Defaults.BgWarpY, "Pivot of swirl / bulge / kaleido / ripple.");
                }
            }

            ImGui.Spacing();
            if (ImGui.CollapsingHeader("Material (light the pattern like a surface)"))
            {
                cfg.BgNormal = Knob("Normal / bump", cfg.BgNormal, 0f, 1f, Defaults.BgNormal, "Embosses the pattern edges into 3D relief that catches the light.");
                cfg.BgSpecular = Knob("Specular", cfg.BgSpecular, 0f, 2f, Defaults.BgSpecular, "Glossy highlight intensity.");
                cfg.BgRoughness = Knob("Roughness", cfg.BgRoughness, 0f, 1f, Defaults.BgRoughness, "Tight sharp highlight (0) -> broad soft sheen (1).");
                cfg.BgMetallic = Knob("Metallic", cfg.BgMetallic, 0f, 1f, Defaults.BgMetallic, "0 = dielectric/glass (white highlight, faint reflection), 1 = metal (coloured reflection, dark base).");
                cfg.BgReflect = Knob("Reflection", cfg.BgReflect, 0f, 2f, Defaults.BgReflect, "Environment reflection — the surface mirrors a faux sky along its relief. This is what sells metal & glass.");
                if (cfg.BgReflect > 0f)
                {
                    cfg.BgEnvSharp = Knob("Reflection sharpness", cfg.BgEnvSharp, 0f, 1f, Defaults.BgEnvSharp, "Blurry sheen (0) -> tight mirror hotspot (1).");
                    var env = ColorPick("Reflected sky", new Vector3(cfg.BgEnvR, cfg.BgEnvG, cfg.BgEnvB), new Vector3(Defaults.BgEnvR, Defaults.BgEnvG, Defaults.BgEnvB));
                    cfg.BgEnvR = env.X; cfg.BgEnvG = env.Y; cfg.BgEnvB = env.Z;
                }
                cfg.BgClearcoat = Knob("Clearcoat", cfg.BgClearcoat, 0f, 2f, Defaults.BgClearcoat, "A second razor-sharp gloss highlight — wet glass / lacquer.");
                cfg.BgAniso = Knob("Brushed (anisotropy)", cfg.BgAniso, 0f, 1f, Defaults.BgAniso, "Stretches the highlight into a brushed-metal streak.");
                cfg.BgFresnel = Knob("Fresnel edge", cfg.BgFresnel, 0f, 2f, Defaults.BgFresnel, "Rim sheen on grazing angles / relief edges (glass rim).");
                if (cfg.BgFresnel > 0f)
                    cfg.BgMatDisp = Knob("Edge dispersion", cfg.BgMatDisp, 0f, 1f, Defaults.BgMatDisp, "Splits the fresnel rim into RGB — a prismatic glass edge.");
                cfg.BgLightInt = Knob("Diffuse shading", cfg.BgLightInt, 0f, 1f, Defaults.BgLightInt, "How much the light direction shades the base (0 = flat/evenly lit).");
                if (cfg.BgNormal > 0f || cfg.BgSpecular > 0f || cfg.BgMetallic > 0f || cfg.BgFresnel > 0f || cfg.BgLightInt > 0f || cfg.BgReflect > 0f || cfg.BgClearcoat > 0f)
                {
                    cfg.BgLightX = Knob("Light X", cfg.BgLightX, -1f, 1f, Defaults.BgLightX, "Light direction, left/right.");
                    cfg.BgLightY = Knob("Light Y", cfg.BgLightY, -1f, 1f, Defaults.BgLightY, "Light direction, up/down.");
                    cfg.BgLightZ = Knob("Light height", cfg.BgLightZ, 0.05f, 1f, Defaults.BgLightZ, "Light height above the surface (low = long raking highlights).");
                }
            }
    }

    private void DrawElementsGroup(PluginConfig cfg)
    {
        int S = PluginConfig.ElemStride;
        bool anyActive = false;
        for (int L = 0; L < 8; L++) if (cfg.Elem[L * S] >= 0.5f && Math.Abs(cfg.Elem[L * S + 11]) > 0f) { anyActive = true; break; }
        using var grp = GroupEn("Elements (layers)", anyActive, cfg.EnElements, v => cfg.EnElements = v);
        if (!grp.Show) return;

        ImGui.TextDisabled("8 stackable layers — a shape, a HUD part, or an image composited over the shot.");

        for (int L = 0; L < 8; L++)
        {
            if (L > 0) ImGui.SameLine(0f, 3f);
            int lt = (int)(cfg.Elem[L * S] + 0.5f);
            if (lt < 0 || lt >= UiTypes.Length) lt = 0;
            bool act = lt > 0 && Math.Abs(cfg.Elem[L * S + 11]) > 0f;
            bool sel = _elemSlot == L;
            ImGui.PushStyleColor(ImGuiCol.Button, sel ? new Vector4(0.35f, 0.5f, 0.75f, 1f)
                                : act ? new Vector4(0.26f, 0.30f, 0.34f, 1f)
                                      : new Vector4(0.20f, 0.20f, 0.22f, 1f));
            string tag = lt > 0 ? UiTypeTag[lt] : "\u00b7";
            if (ImGui.Button($"{L + 1} {tag}##eslot" + L, new Vector2(48f, 0))) _elemSlot = L;
            ImGui.PopStyleColor();
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(lt == 0 ? "Empty slot." : UiTypes[lt] + (act ? "" : "  (intensity is 0, so it draws nothing)"));
        }

        int b = _elemSlot * S;
        var types = UiTypes;
        int ty = (int)(cfg.Elem[b] + 0.5f); if (ty < 0 || ty >= types.Length) ty = 0;
        ImGui.TextUnformatted("Type"); ImGui.SameLine(90f);
        ImGui.PushItemWidth(-1f);
        if (ImGui.BeginCombo("##etype", types[ty]))
        {
            for (int t = 0; t < types.Length; t++)
                if (ImGui.Selectable(types[t], ty == t)) { cfg.Elem[b] = t; _dirty = true; }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        if (ty == 0) return;

        if (ty == 18) DrawElementImage(cfg, _elemSlot);

        bool telOrImg = ty >= 14 && ty <= 18;
        cfg.Elem[b + 11] = Knob(telOrImg ? "Opacity" : "Intensity", cfg.Elem[b + 11], ty == 18 ? 0f : -2f, 2f, 1f, ty == 18 ? "Opacity." : "Brightness — negative subtracts (cut).");
        var ec = ColorPick(ty == 18 ? "Tint" : "Color", new Vector3(cfg.Elem[b + 8], cfg.Elem[b + 9], cfg.Elem[b + 10]), new Vector3(0.9f, 0.3f, 0.2f));
        cfg.Elem[b + 8] = ec.X; cfg.Elem[b + 9] = ec.Y; cfg.Elem[b + 10] = ec.Z;
        cfg.Elem[b + 1] = Knob("Position X", cfg.Elem[b + 1], -0.6f, 0.6f, 0f, "Horizontal position.");
        cfg.Elem[b + 2] = Knob("Position Y", cfg.Elem[b + 2], -0.6f, 0.6f, 0f, "Vertical position.");
        cfg.Elem[b + 3] = Knob(ty == 12 ? "Half-width" : (ty == 9 ? "Corner X" : "Size"), cfg.Elem[b + 3], 0.02f, 0.9f, 0.22f, ty == 18 ? "Image width." : "Radius / scale (X).");
        if (ty == 9) cfg.Elem[b + 4] = Knob("Corner Y", cfg.Elem[b + 4], 0.01f, 0.9f, 0.44f, "How far the brackets sit toward the top/bottom edge.");
        else if (ty == 12) cfg.Elem[b + 4] = Knob("Tick spacing", cfg.Elem[b + 4], 0.02f, 0.12f, 0.05f, "Distance between rangefinder ticks.");
        else if (ty >= 14 && ty <= 17) cfg.Elem[b + 4] = Knob("Flatten", cfg.Elem[b + 4], 0f, 1f, 0.5f, "Flatten vertically for ground perspective.");
        else if (ty == 1 || ty == 2 || ty == 3 || ty == 4 || ty == 5 || ty == 6 || ty == 7 || ty == 10 || ty == 11 || ty == 18)
            cfg.Elem[b + 15] = Knob(ty == 6 ? "Height" : "Size Y", cfg.Elem[b + 15], 0f, 0.9f, 0f, "Independent vertical size (0 = same as Size X).");
        if (ty != 18) cfg.Elem[b + 7] = Knob("Thickness", cfg.Elem[b + 7], 0.002f, 0.1f, 0.006f, "Line thickness (outlines).");
        cfg.Elem[b + 5] = Knob("Rotation", cfg.Elem[b + 5], -3.15f, 3.15f, 0f, "Rotation.");
        cfg.Elem[b + 6] = Knob("Spin", cfg.Elem[b + 6], -2f, 2f, 0f, "Rotation speed over time (animates).");
        if (ty == 3 || ty == 4) cfg.Elem[b + 14] = Knob(ty == 4 ? "Points" : "Sides", cfg.Elem[b + 14], 3f, 12f, 6f, "Polygon sides / star points.", "%.0f");
        else if (ty == 7) cfg.Elem[b + 14] = Knob("Arc span", cfg.Elem[b + 14], 1f, 12f, 6f, "How much of the ring the arc covers.");
        else if (ty == 16) cfg.Elem[b + 14] = Knob("Cone angle", cfg.Elem[b + 14], 1f, 12f, 4f, "Width of the cone.");

        if (ty >= 1 && ty <= 8)
        {
            cfg.Elem[b + 16] = Knob("Glow", cfg.Elem[b + 16], 0f, 2f, 0f, "Soft neon halo bleeding out from the edge (0 = off).");
            if (cfg.Elem[b + 16] > 0.001f)
                cfg.Elem[b + 17] = Knob("Glow width", cfg.Elem[b + 17] > 0.0005f ? cfg.Elem[b + 17] : 0.045f, 0.01f, 0.2f, 0.045f, "How far the halo spreads.");
        }

        Combo("Blend", "##eblend", UiElemBlend, (int)(cfg.Elem[b + PluginConfig.ElemBlend] + 0.5f),
              v => cfg.Elem[b + PluginConfig.ElemBlend] = v);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Add is a light source: it can only brighten, whatever colour you give it.\n" +
            "Normal paints over. Multiply darkens. Screen brightens without blowing out.\n" +
            "Overlay and Soft light keep the shot's own light and shade showing through,\nwhich is what makes an overlay look part of the photograph.");

        cfg.Elem[b + PluginConfig.ElemFeather] = Knob(ty == 18 ? "Edge softness" : "Softness",
            cfg.Elem[b + PluginConfig.ElemFeather], 0f, ty == 18 ? 0.5f : 0.08f, 0f,
            ty == 18 ? "Fades the image's own rectangular edge. A hard rectangle across a\nphotograph is the one thing that always reads as pasted on."
                     : "Widens the edge of the shape itself, so it can sit on a photograph\nwithout announcing that it is vector art.",
            ty == 18 ? "%.3f" : "%.4f");

        if (cfg.AnyMaskSetUp())
        {
            int slot = _elemSlot;
            ImGui.TextUnformatted("Limit to");
            ImGui.SameLine();
            MaskToggles("Elem" + slot, () => cfg.ElemMasks(slot), v => cfg.SetElemMasks(slot, v));
            ImGui.NewLine();

            int fm = cfg.ElemFollowMask(slot);
            ImGui.TextUnformatted("Follow"); ImGui.SameLine(90f);
            ImGui.PushItemWidth(-1f);
            if (ImGui.BeginCombo("##efollow", fm < 0 ? "— nothing —" : "Mask " + PluginConfig.MaskLetter(fm)))
            {
                if (ImGui.Selectable("— nothing —", fm < 0)) { PushUndo(cfg); cfg.SetElemFollowMask(slot, -1); _dirty = true; }
                for (int m = 0; m < PluginConfig.MaskCount; m++)
                {
                    if (!PluginConfig.MaskPlaceable(cfg.MaskMode(m))) continue;
                    if (ImGui.Selectable("Mask " + PluginConfig.MaskLetter(m), fm == m)) { PushUndo(cfg); cfg.SetElemFollowMask(slot, m); _dirty = true; }
                }
                ImGui.EndCombo();
            }
            ImGui.PopItemWidth();
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                "Moves, turns and resizes this layer along with a mask, keeping where it sits\n" +
                "relative to it: a ring around a disc stays around the disc wherever you place it.\n" +
                "Works however the mask is moved, linked group included.");
        }

        bool front = cfg.Elem[b + 13] > 0.5f;
        if (ImGui.Checkbox("In front of subject##e", ref front)) { cfg.Elem[b + 13] = front ? 1f : 0f; _dirty = true; }
        cfg.Elem[b + PluginConfig.ElemDepth] = Knob("Stands at depth",
            cfg.Elem[b + PluginConfig.ElemDepth], 0f, 1f, 0f,
            "Where this layer STANDS in the scene, as a distance from the camera.\n\n" +
            "0 is off, and is how every layer has always behaved: flat, in front of\n" +
            "whatever it is drawn over, belonging to no particular distance.\n\n" +
            "Above 0 it takes a place in the world. Anything in the shot nearer than\n" +
            "this hides it, so your character can stand in front of it. And where it\n" +
            "does draw it hands its own distance on, so fog, depth of field, the F/C/B\n" +
            "zone buttons and every depth mask treat it as a thing standing there\n" +
            "rather than as paint on the lens.\n\n" +
            "Needs depth, and indoors it needs Fit depth on to mean anything.", "%.3f");
        bool inScene = cfg.ElemFlag(_elemSlot, PluginConfig.ElemFlagInScene);
        if (ImGui.Checkbox("Affected by effects##e", ref inScene))
        { cfg.SetElemFlag(_elemSlot, PluginConfig.ElemFlagInScene, inScene); _dirty = true; }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Put this layer INTO the shot instead of on top of the finished picture.\n\n" +
            "Off, it is composited last and nothing reaches it: no grade, no bloom, no\n" +
            "ink, no lens, no vignette. That is what you want for a caption, a HUD part\n" +
            "or a frame, because an overlay should not be graded.\n\n" +
            "On, it composites before the grade, so everything downstream treats it as\n" +
            "part of the scene: graded, bloomed, inked, vignetted, grained. That is what\n" +
            "a painted plate needs, because an ungraded plate over a graded shot always\n" +
            "reads as pasted on.");
        if (ty == 3 || ty == 4 || ty == 5 || ty == 6)
        {
            ImGui.SameLine();
            bool fl = cfg.Elem[b + 12] > 0.5f;
            if (ImGui.Checkbox("Filled##e", ref fl)) { cfg.Elem[b + 12] = fl ? 1f : 0f; _dirty = true; }
        }

        ImGui.Spacing();
        if (ImGui.SmallButton("Clear layer")) { cfg.ClearElemSlot(_elemSlot); _dirty = true; }
        ImGui.SameLine();
        if (ImGui.SmallButton("Duplicate to\u2026")) ImGui.OpenPopup("##edup");
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Copy this whole layer, image and all, into another slot.\nBuilding a second one by hand is a dozen numbers and one of them wrong.");
        if (ImGui.BeginPopup("##edup"))
        {
            for (int L = 0; L < 8; L++)
            {
                if (L == _elemSlot) continue;
                int lt = (int)(cfg.Elem[L * PluginConfig.ElemStride] + 0.5f);
                if (ImGui.Selectable($"Slot {L + 1}" + (lt > 0 ? "  (overwrites " + UiTypes[Math.Clamp(lt, 0, UiTypes.Length - 1)] + ")" : "  (empty)")))
                {
                    PushUndo(cfg);
                    cfg.CopyElemSlot(_elemSlot, L);
                    _elemSlot = L;
                    _dirty = true;
                }
            }
            ImGui.EndPopup();
        }
    }

    private void DrawElementImage(PluginConfig cfg, int slot)
    {
        string cur = cfg.ElemImages != null && slot < cfg.ElemImages.Length ? (cfg.ElemImages[slot] ?? "") : "";
        bool portable = ElementImages.IsStoredName(cur);

        if (cur.Length == 0) ImGui.TextDisabled("No image on this layer yet.");
        else
        {
            ImGui.TextUnformatted(System.IO.Path.GetFileName(cur));
            if (!portable)
                ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f),
                    "Linked from elsewhere on this PC — it breaks if that file moves.");
        }

        if (ImGui.Button("Import image\u2026", new Vector2(140f, 0)))
            _dialogs.OpenFileDialog("Choose an image", "Images{.png,.jpg,.jpeg,.bmp,.gif,.tga,.dds}", (ok, path) =>
            {
                if (!ok || string.IsNullOrWhiteSpace(path)) return;
                if (cfg.ElemImages == null || slot >= cfg.ElemImages.Length) return;
                if (ElementImages.Import(path, out var name, out var err))
                {
                    cfg.ElemImages[slot] = name;
                    _status = $"Imported \u2018{name}\u2019 into the plugin's own folder.";
                    SaveSoon();
                }
                else _status = err;
            });
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Copies the file into the plugin's folder and uses that copy from then on.\n" +
            "The original can be moved or deleted afterwards without breaking the layer.");

        if (cur.Length > 0)
        {
            ImGui.SameLine();
            if (ImGui.Button("Remove", new Vector2(80f, 0))) { cfg.ElemImages![slot] = ""; _dirty = true; }
            if (!portable)
            {
                ImGui.SameLine();
                if (ImGui.Button("Make portable", new Vector2(120f, 0)))
                {
                    if (ElementImages.Import(cur, out var name, out var err))
                    { cfg.ElemImages![slot] = name; _status = $"Copied in as \u2018{name}\u2019."; _dirty = true; }
                    else _status = err;
                }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip("Copy this file into the plugin's folder, so the layer stops\ndepending on where it currently sits.");
            }
        }
        ImGui.SameLine();
        if (ImGui.Button("Folder", new Vector2(80f, 0))) OpenFolder(ElementImages.FolderPath);

        int slotSel = slot;
        Combo("Fit", "##efit", UiElemFit, cfg.ElemFit(slotSel), v => cfg.SetElemFit(slotSel, v));
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Fit inside keeps the whole image and leaves gaps.\nFill crops it to cover the box.\n" +
            "Stretch ignores the image's shape.\nTile repeats it across the frame — for textures, dust and grain plates.");

        bool fh = cfg.ElemFlag(slotSel, PluginConfig.ElemFlagFlipH);
        if (ImGui.Checkbox("Flip horizontally##eimg", ref fh)) { cfg.SetElemFlag(slotSel, PluginConfig.ElemFlagFlipH, fh); _dirty = true; }
        ImGui.SameLine();
        bool fv = cfg.ElemFlag(slotSel, PluginConfig.ElemFlagFlipV);
        if (ImGui.Checkbox("Flip vertically##eimg", ref fv)) { cfg.SetElemFlag(slotSel, PluginConfig.ElemFlagFlipV, fv); _dirty = true; }
    }

    private float Knob(string label, float v, float min, float max, float def, string? tip = null, string fmt = "%.2f",
                       ImGuiSliderFlags flags = ImGuiSliderFlags.None)
    {
        float lw = LabelColumn();
        var pos = ImGui.GetCursorScreenPos();
        bool moved = MathF.Abs(v - def) > 1e-5f;
        ImGui.AlignTextToFramePadding();
        using (ImRaii.PushColor(ImGuiCol.Text, moved ? Theme.S.Primary : Theme.S.OnSurface))
        {
            ImGui.PushClipRect(pos, pos + new Vector2(lw - 6f, ImGui.GetFrameHeight() + 2f), true);
            ImGui.TextUnformatted(Shown(label));
            ImGui.PopClipRect();
        }
        if (ImGui.IsItemHovered() && tip != null) ImGui.SetTooltip(Shown(label).Trim() + "\n" + tip);
        ImGui.SameLine(0f, 0f);
        ImGui.SetCursorScreenPos(new Vector2(pos.X + lw, pos.Y));
        var t = v;
        ImGui.PushItemWidth(-1f);
        if (ImGui.SliderFloat("##" + label, ref t, min, max, fmt, flags)) _dirty = true;
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right)) { t = def; _dirty = true; }
        bool hovered = ImGui.IsItemHovered();
        ImGui.PopItemWidth();
        if (hovered)
            ImGui.SetTooltip((tip != null ? tip + "\n" : "")
                             + "Ctrl-click: type a value. Right-click: reset to default");
        return t;
    }

    private static float LabelColumn() => Math.Clamp(ImGui.GetContentRegionAvail().X * 0.38f, 96f, 220f);

    private static string Shown(string label)
    {
        int k = label.IndexOf("##", StringComparison.Ordinal);
        return k < 0 ? label : label.Substring(0, k);
    }

    private void DrawTextGroup(PluginConfig cfg)
    {
        cfg.Texts ??= new List<TextMarker>();
        using var grp = GroupEn("Text markers", cfg.Texts.Count > 0, cfg.EnText, v => cfg.EnText = v);
        if (!grp.Show) return;

        ImGui.TextDisabled("Captions over the shot, and in the file. They are rasterised once and\nshown as that same image, so the preview is what gets saved.");
        if (ImGui.SmallButton("+ Add text")) { cfg.Texts.Add(new TextMarker()); _textSel = cfg.Texts.Count - 1; _dirty = true; }
        ImGui.SameLine();
        if (ImGui.SmallButton("+ Add dialogue box"))
        {
            cfg.Texts.Add(new TextMarker
            {
                Box = "normal", Speaker = "Name", Text = "What they say goes here. *Italic* and **bold** work too.",
                X = 0.5f, Y = 0.80f, Size = TextMarker.DialogueSize100, BoxIcon = 1,
            });
            _textSel = cfg.Texts.Count - 1;
            _dirty = true;
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "The game's own dialogue box, with somebody's name and what they say.\n" +
            "Drawn from the game itself: its box art, its font, its layout.");
        if (cfg.Texts.Count == 0) return;
        if (_textSel < 0 || _textSel >= cfg.Texts.Count) _textSel = 0;

        for (int i = 0; i < cfg.Texts.Count; i++)
        {
            if (i > 0) ImGui.SameLine(0f, 3f);
            var ti = cfg.Texts[i];
            var raw = (ti?.Text ?? "").Replace("\n", " ").Replace("*", "").Trim();
            if (ti != null && !string.IsNullOrEmpty(ti.Box))
                raw = "\u201c " + (string.IsNullOrEmpty(ti.Speaker) ? "" : ti.Speaker + ": ") + raw;
            var label = raw.Length == 0 ? "(empty)" : (raw.Length > 12 ? raw.Substring(0, 12) + "\u2026" : raw);
            bool sel = _textSel == i;
            ImGui.PushStyleColor(ImGuiCol.Button, sel ? new Vector4(0.35f, 0.5f, 0.75f, 1f)
                                                      : new Vector4(0.22f, 0.22f, 0.24f, 1f));
            if (ImGui.Button(label + "##tsel" + i)) _textSel = i;
            ImGui.PopStyleColor();
            if (ImGui.IsItemHovered() && raw.Length > 12) ImGui.SetTooltip(raw);
        }

        var t = cfg.Texts[_textSel];
        if (!string.IsNullOrEmpty(t.Box)) { DrawDialogueBox(cfg, t); DrawTextFooter(cfg, t); return; }
        string txt = t.Text ?? "";
        ImGui.TextUnformatted("Content");
        if (ImGui.InputTextMultiline("##ttext", ref txt, 512,
                                     new Vector2(-1f, ImGui.GetTextLineHeight() * 3.4f)))
        { t.Text = txt; _dirty = true; }

        bool placing = cfg.PlacingText == _textSel + 1;
        if (placing) ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.30f, 0.62f, 0.34f, 1f));
        if (ImGui.Button(placing ? "Placing\u2026 (Esc to finish)##tplace" : "Place on screen##tplace", new Vector2(220f, 0)))
        { cfg.PlacingText = placing ? 0 : _textSel + 1; _dirty = true; }
        if (placing) ImGui.PopStyleColor();
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Drag the caption onto the shot. Two sliders can put it anywhere, and\nneither of them can tell you whether it is sitting on somebody's face.\n\n" +
            "While this is on, the mouse belongs to the caption rather than to the\ngpose camera. Escape gives it back.");

        t.X = Knob("Position X", t.X, 0f, 1f, 0.5f, "Horizontal position (0 = left, 1 = right).\nThe caption is anchored at its middle, so editing the wording does not move it.", "%.3f");
        t.Y = Knob("Position Y", t.Y, 0f, 1f, 0.5f, "Vertical position (0 = top, 1 = bottom).", "%.3f");
        t.Rotation = Knob("Rotation", t.Rotation, -3.15f, 3.15f, 0f, "Turns the caption. The plate and the shadow turn with it.");
        t.Yaw = Knob("Turn away", t.Yaw, -1.2f, 1.2f, 0f,
            "Turns the caption about the UP axis, like a sign angled away from you:\n" +
            "one end nearer and larger, the other smaller, the edges converging.\n" +
            "Rotation turns it in the plane of the picture; this turns it out of that\n" +
            "plane, which is what makes a title stand IN the shot rather than on it.");
        t.Size = Knob("Size", t.Size, 0.005f, 0.30f, 0.06f,
            "Text height as a fraction of the frame height, not pixels \u2014 so a caption is\nthe same size relative to the picture at 1x and at 4x.", "%.3f");

        var tc = ColorPick("Colour", new Vector3(t.R, t.G, t.B), new Vector3(1f, 1f, 1f));
        t.R = tc.X; t.G = tc.Y; t.B = tc.Z;
        t.A = Knob("Opacity", t.A, 0f, 1f, 1f, "Text opacity.");

        var aligns = UiAligns;
        int al = Math.Clamp(t.Align, 0, 2);
        ImGui.TextUnformatted("Align"); ImGui.SameLine(90f); ImGui.PushItemWidth(150f);
        if (ImGui.BeginCombo("##talign", aligns[al]))
        {
            for (int a = 0; a < 3; a++) if (ImGui.Selectable(aligns[a], al == a)) { t.Align = a; _dirty = true; }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("How the lines line up against each other. The caption as a whole\nstays centred on its position.");

        ImGui.TextUnformatted("Font"); ImGui.SameLine(90f); ImGui.PushItemWidth(-1f);
        var famNow = string.IsNullOrWhiteSpace(t.Font) ? "Default sans" : t.Font;
        if (ImGui.BeginCombo("##tfont", famNow))
        {
            var ff = _fontFilter;
            ImGui.PushItemWidth(-1f);
            if (ImGui.InputTextWithHint("##tfontfilter", "Search fonts\u2026", ref ff, 48)) _fontFilter = ff;
            ImGui.PopItemWidth();
            if (ImGui.Selectable("Default sans", string.IsNullOrWhiteSpace(t.Font))) { t.Font = ""; _dirty = true; }
            foreach (var name in TextRender.Families)
            {
                if (_fontFilter.Length > 0 && !name.Contains(_fontFilter, StringComparison.OrdinalIgnoreCase)) continue;
                if (ImGui.Selectable(name, name == t.Font)) { t.Font = name; _dirty = true; }
            }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Every font installed on this PC. A look from somebody else naming a font\nyou do not have falls back to the default rather than refusing to draw.");

        bool bold = t.Bold;
        if (ImGui.Checkbox("Bold##t", ref bold)) { t.Bold = bold; _dirty = true; }
        ImGui.SameLine();
        bool ital = t.Italic;
        if (ImGui.Checkbox("Italic##t", ref ital)) { t.Italic = ital; _dirty = true; }

        bool ol = t.Outline;
        if (ImGui.Checkbox("Outline##t", ref ol)) { t.Outline = ol; _dirty = true; }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "A real outline around the letterforms, drawn under them.\nThis is what keeps a caption readable over a busy or bright shot.");
        if (t.Outline)
        {
            ImGui.Indent(10f);
            t.OutlineWidth = Knob("  Outline width", t.OutlineWidth, 0.01f, 0.30f, 0.10f,
                "As a fraction of the text height, so it holds up at any size.", "%.3f");
            var oc = ColorPick("  Outline colour", new Vector3(t.OutlineR, t.OutlineG, t.OutlineB), new Vector3(0f, 0f, 0f));
            t.OutlineR = oc.X; t.OutlineG = oc.Y; t.OutlineB = oc.Z;
            ImGui.Unindent(10f);
        }

        if (ImGui.CollapsingHeader("Typography##t"))
        {
            ImGui.Indent(10f);
            t.LineHeight = Knob("  Line height", t.LineHeight, 0.6f, 2.5f, 1.15f,
                "Distance between lines, as a multiple of the text height.\nOnly does anything once a caption has more than one line.");
            t.Tracking = Knob("  Letter spacing", t.Tracking, -0.1f, 0.6f, 0f,
                "Space added between letters, as a fraction of the text height.\nAt zero the line keeps the font's own kerning, which is what you\nwant for a sentence; open it up for a title.", "%.3f");
            ImGui.Unindent(10f);
        }

        if (ImGui.CollapsingHeader("Shadow##t"))
        {
            ImGui.Indent(10f);
            t.ShadowAmount = Knob("  Shadow", t.ShadowAmount, 0f, 1f, 0f, "Opacity of the drop shadow (0 = off).");
            if (t.ShadowAmount > 0.002f)
            {
                t.ShadowDist = Knob("  Distance", t.ShadowDist, 0f, 0.5f, 0.06f, "How far it falls, as a fraction of the text height.", "%.3f");
                t.ShadowAngle = Knob("  Direction", t.ShadowAngle, -3.15f, 3.15f, 1.05f, "Which way it falls.");
                t.ShadowSoft = Knob("  Softness", t.ShadowSoft, 0f, 0.4f, 0.06f,
                    "A real blur. This is the control that separates a shadow from a\nsecond copy of the text sitting behind the first.", "%.3f");
                var sc = ColorPick("  Shadow colour", new Vector3(t.ShadowR, t.ShadowG, t.ShadowB), new Vector3(0f, 0f, 0f));
                t.ShadowR = sc.X; t.ShadowG = sc.Y; t.ShadowB = sc.Z;
            }
            ImGui.Unindent(10f);
        }

        if (ImGui.CollapsingHeader("Plate##t"))
        {
            ImGui.Indent(10f);
            ImGui.TextDisabled("A panel behind the words. The one thing that holds up over a shot that\nis busy AND bright, where an outline only adds more edges.");
            t.Plate = Knob("  Plate", t.Plate, 0f, 1f, 0f, "Opacity of the panel (0 = off).");
            if (t.Plate > 0.002f)
            {
                var pc = ColorPick("  Plate colour", new Vector3(t.PlateR, t.PlateG, t.PlateB), new Vector3(0f, 0f, 0f));
                t.PlateR = pc.X; t.PlateG = pc.Y; t.PlateB = pc.Z;
                t.PlatePad = Knob("  Padding", t.PlatePad, 0f, 1.5f, 0.35f, "Space around the text, as a fraction of the text height.");
                t.PlateRound = Knob("  Corner", t.PlateRound, 0f, 1f, 0.30f, "0 = square corners, 1 = fully rounded ends.");
                t.PlateExtend = Knob("  Run on", t.PlateExtend, 0f, 6f, 0f,
                    "Carries the panel past the words at both ends, in text heights.\n" +
                    "Padding makes a label that hugs its text; this makes a banner.", "%.2f");
                t.PlateFade = Knob("  Fade ends", t.PlateFade, 0f, 0.49f, 0f,
                    "How much of each end dissolves instead of stopping, as a fraction\n" +
                    "of the panel's length. A banner that fades out has no edge to notice.", "%.3f");
            }
            ImGui.Unindent(10f);
        }

        DrawTextFooter(cfg, t);
    }

    private void DrawTextFooter(PluginConfig cfg, TextMarker t)
    {
        ImGui.Spacing();
        if (ImGui.SmallButton("Duplicate##t"))
        {
            var copy = t.Clone();
            copy.X = Math.Clamp(t.X + 0.03f, 0f, 1f);
            copy.Y = Math.Clamp(t.Y + 0.05f, 0f, 1f);
            cfg.Texts.Insert(_textSel + 1, copy);
            _textSel++;
            _dirty = true;
        }
        ImGui.SameLine();
        if (ImGui.SmallButton("Delete this text"))
        { cfg.Texts.RemoveAt(_textSel); _textSel = Math.Max(0, _textSel - 1); cfg.PlacingText = 0; _dirty = true; }

        if (cfg.ExportAspect != 0)
            ImGui.TextDisabled("Position is against the whole screen; the export is cropped to the\nchosen aspect. Tick Show export frame to see what is kept.");
        ImGui.Spacing();
    }

    private string _packStatus = "";
    private bool _packBusy;
    private string? _packFound;
    private DateTime _packLooked = DateTime.MinValue;

    private void DrawDialogueBox(PluginConfig cfg, TextMarker t)
    {
        ImGui.TextDisabled("The game's own dialogue box: its art, its font and its layout, read\nfrom the game, so it looks exactly like the one in a cutscene.");

        ImGui.TextUnformatted("Skin"); ImGui.SameLine(90f);
        int skin = Math.Clamp(t.BoxSkin, 0, 1);
        if (ImGui.RadioButton("Game##tbskin", skin == 0)) { t.BoxSkin = 0; _dirty = true; }
        ImGui.SameLine();
        if (ImGui.RadioButton("Material UI##tbskin", skin == 1)) { t.BoxSkin = 1; _dirty = true; }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "The boxes from the Material UI mod, as the Custom Textboxes pack has them.\n" +
            "Not shipped with the plugin: import your copy of the pack once and they are here.");
        if (t.BoxSkin == 1) DrawPackImport();

        var style = TalkBox.StyleFor(t.Box);
        ImGui.TextUnformatted("Style"); ImGui.SameLine(90f); ImGui.PushItemWidth(-1f);
        if (ImGui.BeginCombo("##tbstyle", style.Label))
        {
            foreach (var st in TalkBox.Styles)
            {
                bool hasMaterial = st.Id != "shimmer";
                string label = st.Label + (t.BoxSkin == 1 && !hasMaterial ? "   (game art)" : "");
                if (ImGui.Selectable(label + "##tbs" + st.Id, st.Id == style.Id)) { t.Box = st.Id; _dirty = true; }
                if (ImGui.IsItemHovered() && st.Hint.Length > 0) ImGui.SetTooltip(st.Hint);
            }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();

        string who = t.Speaker ?? "";
        ImGui.TextUnformatted("Name"); ImGui.SameLine(90f); ImGui.PushItemWidth(-1f);
        if (ImGui.InputTextWithHint("##tbname", "Who is speaking (leave empty for none)", ref who, 64)) { t.Speaker = who; _dirty = true; }
        ImGui.PopItemWidth();

        string txt = t.Text ?? "";
        ImGui.TextUnformatted("Says");
        ImGui.SameLine();
        ImGui.TextDisabled("*italic*  **bold**");
        if (ImGui.InputTextMultiline("##tbtext", ref txt, 1024, new Vector2(-1f, ImGui.GetTextLineHeight() * 4.4f)))
        { t.Text = txt; _dirty = true; }
        int lines = TalkBox.LineCount(t.Text);
        if (lines > TalkBox.GameLines)
            ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f),
                $"{lines} lines. The game's box holds {TalkBox.GameLines}; the rest hangs below it.");
        else
            ImGui.TextDisabled("It wraps where the game wraps. Enter starts a new line.");

        int icon = Math.Clamp(t.BoxIcon, 0, 2);
        ImGui.TextUnformatted("Icon"); ImGui.SameLine(90f); ImGui.PushItemWidth(200f);
        if (ImGui.BeginCombo("##tbicon", TalkBox.Icons[icon]))
        {
            for (int k = 0; k < TalkBox.Icons.Length; k++)
                if (ImGui.Selectable(TalkBox.Icons[k], k == icon)) { t.BoxIcon = k; _dirty = true; }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("The little mark in the bottom-right corner that says there is more to read.");

        ImGui.Spacing();
        bool placing = cfg.PlacingText == _textSel + 1;
        if (placing) ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.30f, 0.62f, 0.34f, 1f));
        if (ImGui.Button(placing ? "Placing\u2026 (Esc to finish)##tbplace" : "Place on screen##tbplace", new Vector2(220f, 0)))
        { cfg.PlacingText = placing ? 0 : _textSel + 1; _dirty = true; }
        if (placing) ImGui.PopStyleColor();
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Drag the box onto the shot. While this is on, the mouse belongs to the box\nrather than to the gpose camera. Escape gives it back.");
        ImGui.SameLine();
        if (ImGui.SmallButton("Where the game puts it##tbhome")) { t.X = 0.5f; t.Y = 0.80f; _dirty = true; }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Bottom centre, where a cutscene shows it.");

        t.X = Knob("Position X", t.X, 0f, 1f, 0.5f, "Horizontal position of the middle of the box (0 = left, 1 = right).", "%.3f");
        t.Y = Knob("Position Y", t.Y, 0f, 1f, 0.80f, "Vertical position of the middle of the box (0 = top, 1 = bottom).", "%.3f");

        float pct = t.Size / TextMarker.DialogueSize100 * 100f;
        float newPct = Knob("UI scale %", pct, 50f, 300f, 100f,
            "The size of the box, as the game's UI scale on a 1080-line screen: 100 is the\n" +
            "box at 100% UI at 1080p. It is kept as a share of the frame, so a 4K export\n" +
            "has the same box in the same place, just sharper.", "%.0f");
        if (Math.Abs(newPct - pct) > 0.001f) t.Size = newPct / 100f * TextMarker.DialogueSize100;

        t.A = Knob("Opacity", t.A, 0f, 1f, 1f, "Opacity of the whole box.");
        t.Yaw = Knob("Turn away", t.Yaw, -1.2f, 1.2f, 0f,
            "Turns the box about the UP axis, like a sign angled away from you.");
    }

    private void DrawPackImport()
    {
        bool have = TextboxPack.Installed;
        if ((DateTime.UtcNow - _packLooked).TotalSeconds > 5)
        {
            _packLooked = DateTime.UtcNow;
            _packFound = have ? null : TextboxPack.FindDownloaded();
        }
        ImGui.Indent(90f);
        if (_packBusy) ImGui.TextDisabled("Importing\u2026");
        else if (!have)
        {
            ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f), "Needs the Custom Textboxes pack (shown with the game's art until then).");
            if (_packFound != null)
            {
                if (ImGui.Button("Import " + System.IO.Path.GetFileName(_packFound) + "##tbimp")) ImportPack(_packFound);
                if (ImGui.IsItemHovered()) ImGui.SetTooltip("Found in your Downloads folder:\n" + _packFound);
                ImGui.SameLine();
            }
            if (ImGui.Button("Choose the pack\u2026##tbpick")) PickPack();
        }
        else
        {
            ImGui.TextDisabled("Material UI boxes imported.");
            ImGui.SameLine();
            if (ImGui.SmallButton("Import again\u2026##tbre")) PickPack();
        }
        if (_packStatus.Length > 0) ImGui.TextDisabled(_packStatus);
        ImGui.Unindent(90f);
    }

    private void PickPack()
        => _dialogs.OpenFileDialog("Choose the Custom Textboxes pack (.zip or .psd)", "Textbox pack{.zip,.psd}", (ok, path) =>
        {
            if (ok && !string.IsNullOrWhiteSpace(path)) ImportPack(path);
        });

    private void ImportPack(string path)
    {
        if (_packBusy) return;
        _packBusy = true;
        _packStatus = "";
        System.Threading.Tasks.Task.Run(() =>
        {
            var (ok, msg) = TextboxPack.Import(path);
            if (ok) TalkBox.ForgetPack();
            _packStatus = msg;
            _packBusy = false;
            _dirty = true;
        });
    }

    private static void DrawLevelsBar(PluginConfig cfg)
    {
        var dl = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos() + new Vector2(110f, 2f);
        float w = 260f, h = 12f;
        dl.AddRectFilledMultiColor(p, p + new Vector2(w, h), 0xFF000000, 0xFFFFFFFF, 0xFFFFFFFF, 0xFF000000);
        void Mark(float t, uint col) { float x = p.X + Math.Clamp(t, 0f, 1f) * w; dl.AddTriangleFilled(new Vector2(x, p.Y + h + 7f), new Vector2(x - 5f, p.Y + h + 14f), new Vector2(x + 5f, p.Y + h + 14f), col); }
        Mark(cfg.LvInBlack, 0xFF202020); Mark(cfg.LvInWhite, 0xFFF0F0F0);
        float mid = cfg.LvInBlack + (cfg.LvInWhite - cfg.LvInBlack) * MathF.Pow(0.5f, Math.Max(cfg.LvGamma, 0.05f));
        Mark(mid, 0xFF808080);
        ImGui.Dummy(new Vector2(w + 110f, h + 16f));
    }

    private Vector3 ColorTriple(string label, Vector3 v, float min, float max, float def, string tip)
    {
        ImGui.TextUnformatted(label); ImGui.SameLine(110f);
        float w = 84f;
        var outp = v;
        for (int k = 0; k < 3; k++)
        {
            if (k > 0) ImGui.SameLine();
            ImGui.PushItemWidth(w);
            float x = k == 0 ? v.X : k == 1 ? v.Y : v.Z;
            ImGui.PushStyleColor(ImGuiCol.FrameBg, k == 0 ? new Vector4(0.35f, 0.12f, 0.12f, 1f) : k == 1 ? new Vector4(0.12f, 0.3f, 0.14f, 1f) : new Vector4(0.12f, 0.16f, 0.36f, 1f));
            if (ImGui.DragFloat($"##{label}{k}", ref x, (max - min) / 400f, min, max, "%.3f")) _dirty = true;
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(tip + "\nDouble-click to type; right-click resets.");
            if (ImGui.IsItemClicked(ImGuiMouseButton.Right)) { x = def; _dirty = true; }
            ImGui.PopStyleColor();
            ImGui.PopItemWidth();
            if (k == 0) outp.X = x; else if (k == 1) outp.Y = x; else outp.Z = x;
        }
        return outp;
    }

    private static readonly (string Name, uint[] Hex)[] BuiltInPalettes =
    {
        ("Four greens", new uint[] { 0x0f380f, 0x306230, 0x8bac0f, 0x9bbc0f }),
        ("Four greys", new uint[] { 0x000000, 0x555555, 0xaaaaaa, 0xffffff }),
        ("Black and white", new uint[] { 0x000000, 0xffffff }),
        ("Sepia six", new uint[] { 0x2b1d0e, 0x4e3820, 0x7a5a35, 0xa9855a, 0xd4b896, 0xf3e6cf }),
        ("Dusk eight", new uint[] { 0x1a1c2c, 0x3b2d4f, 0x6b3e75, 0xb05a7a, 0xe07a5f, 0xf2b880, 0xf7e2b0, 0x5d8aa8 }),
        ("Neon eight", new uint[] { 0x0d0221, 0x261447, 0x2de2e6, 0xff3864, 0xf6019d, 0xfd1d53, 0xffd319, 0xf9f871 }),
        ("Forest eight", new uint[] { 0x10140e, 0x24331b, 0x3c5a2a, 0x6b8f3a, 0xa3b86c, 0xd9d4a0, 0x7a5c3a, 0x3e2a1c }),
        ("Ice six", new uint[] { 0x0b1320, 0x1d3557, 0x3c6e9f, 0x7fb3d5, 0xc4e2f0, 0xf4fbff }),
        ("Ember six", new uint[] { 0x120606, 0x3d0c0c, 0x7a1a0f, 0xc2410c, 0xf59e0b, 0xfde68a }),
    };

    private void SetPalette(PluginConfig cfg, string name, IReadOnlyList<(float R, float G, float B)> cols)
    {
        int n = Math.Min(cols.Count, 32);
        var arr = new float[96];
        for (int k = 0; k < n; k++) { arr[k * 3] = cols[k].R; arr[k * 3 + 1] = cols[k].G; arr[k * 3 + 2] = cols[k].B; }
        cfg.PalColors = arr; cfg.PalCount = n; cfg.PalName = name; cfg.EnPal = true; _dirty = true;
    }

    private void DrawPixelArt(PluginConfig cfg)
    {
        using var grp = GroupEn("Pixel art", cfg.EnPal && cfg.PalAmount > 0f, cfg.EnPal, v => cfg.EnPal = v,
                                zoneGet: () => cfg.ZonePal, zoneSet: v => cfg.ZonePal = v, maskOnly: true);
        if (!grp.Show) return;
        ImGui.TextDisabled("Big pixels and a limited palette, ordered-dithered the way old games were.\nEither on its own works too: a palette at pixel size 1, or big pixels with no palette.");
        cfg.PalPixel = Knob("Pixel size", cfg.PalPixel, 1f, 24f, Defaults.PalPixel, "How big one pixel is, in pixels of a 1080-high picture (it scales with an export).\n1 keeps every pixel.", "%.0f");
        ImGui.TextUnformatted("Palette"); ImGui.SameLine(110f); ImGui.PushItemWidth(-1f);
        if (ImGui.BeginCombo("##palpick", cfg.PalCount >= 2 ? $"{cfg.PalName} ({cfg.PalCount})" : "None (keep the colours)", ImGuiComboFlags.HeightLarge))
        {
            if (ImGui.Selectable("None (keep the colours)##palnone", cfg.PalCount < 2)) { cfg.PalCount = 0; cfg.PalName = ""; _dirty = true; }
            foreach (var (name, hex) in BuiltInPalettes)
                if (ImGui.Selectable(name + "##palb" + name, name == cfg.PalName))
                    SetPalette(cfg, name, hex.Select(h => (((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f)).ToList());
            DrawSwatchBooksLoad();
            ImGui.Separator();
            foreach (var (name, cols) in _swatchBooks!)
            {
                if (cols.Count < 2) continue;
                if (ImGui.Selectable($"{name} ({Math.Min(cols.Count, 32)}{(cols.Count > 32 ? " of " + cols.Count : "")})##palsw" + name, name == cfg.PalName))
                    SetPalette(cfg, name, cols.Select(c => (c.R, c.G, c.B)).ToList());
            }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        if (cfg.PalCount >= 2)
        {
            ImGui.Dummy(new Vector2(104f, 0f)); ImGui.SameLine();
            for (int k = 0; k < cfg.PalCount && k < 32; k++)
            {
                if (k > 0) ImGui.SameLine(0f, 2f);
                var col = new Vector3(cfg.PalColors[k * 3], cfg.PalColors[k * 3 + 1], cfg.PalColors[k * 3 + 2]);
                if (ImGui.ColorEdit3("##palc" + k, ref col, ImGuiColorEditFlags.NoInputs | ImGuiColorEditFlags.NoLabel))
                {
                    var a = (float[])cfg.PalColors.Clone();
                    a[k * 3] = col.X; a[k * 3 + 1] = col.Y; a[k * 3 + 2] = col.Z;
                    cfg.PalColors = a; _dirty = true;
                }
            }
            cfg.PalDither = Knob("Dither", cfg.PalDither, 0f, 1.5f, Defaults.PalDither, "Ordered dithering between the palette's colours: 0 flat bands, 1 the classic checker.");
        }
        cfg.PalAmount = Knob("Strength##pal", cfg.PalAmount, 0f, 1f, Defaults.PalAmount, "How much of it applies.");
    }

    private void DrawFlare(PluginConfig cfg)
    {
        using var grp = GroupEn("Lens flare", cfg.EnFlare && cfg.FlareAmount > 0f, cfg.EnFlare, v => cfg.EnFlare = v,
                                zoneGet: () => cfg.ZoneFlare, zoneSet: v => cfg.ZoneFlare = v, maskOnly: true);
        if (!grp.Show) return;
        ImGui.TextDisabled("What a bright light does inside a lens: a glow, a starburst from the blades,\na halo ring, and ghosts mirrored through the middle of the frame.");
        cfg.FlareAmount = Knob("Strength##fl", cfg.FlareAmount, 0f, 2f, Defaults.FlareAmount, "How bright the flare is.");
        cfg.FlareX = Knob("Light X##fl", cfg.FlareX, -0.2f, 1.2f, Defaults.FlareX, "Where the light is, across the frame. Put it on the sun or a lamp.", "%.3f");
        cfg.FlareY = Knob("Light Y##fl", cfg.FlareY, -0.2f, 1.2f, Defaults.FlareY, "Where the light is, down the frame.", "%.3f");
        cfg.FlareSize = Knob("Size##fl", cfg.FlareSize, 0.05f, 1.5f, Defaults.FlareSize, "How large the glow, star and halo are.");
        var fc = ColorPick("Colour##fl", new Vector3(cfg.FlareR, cfg.FlareG, cfg.FlareB), new Vector3(Defaults.FlareR, Defaults.FlareG, Defaults.FlareB));
        cfg.FlareR = fc.X; cfg.FlareG = fc.Y; cfg.FlareB = fc.Z;
        cfg.FlareStar = Knob("Starburst##fl", cfg.FlareStar, 0f, 2f, Defaults.FlareStar, "Rays from the aperture blades.");
        if (cfg.FlareStar > 0f) cfg.FlareRays = Knob("  Blades##fl", cfg.FlareRays, 3f, 12f, Defaults.FlareRays, "How many blades the aperture has: the number of ray pairs.", "%.0f");
        cfg.FlareHalo = Knob("Halo##fl", cfg.FlareHalo, 0f, 2f, Defaults.FlareHalo, "A faint ring round the light.");
        cfg.FlareGhosts = Knob("Ghosts##fl", cfg.FlareGhosts, 0f, 2f, Defaults.FlareGhosts, "Reflections between the lens elements, along the line through the centre.");
    }

    private List<string>? _patFound;
    private bool _patBusy;
    private string _patStatus = "";
    private string _patFilter = "";
    private static readonly string[] BlendNames = { "Normal", "Multiply", "Screen", "Overlay", "Soft light", "Color", "Add (light)" };

    private float _patMakeDensity = 0.4f;

    private void DrawPattern(PluginConfig cfg)
    {
        using var grp = GroupEn("Texture overlay (paper, canvas)", cfg.EnPattern && cfg.PatternName.Length > 0, cfg.EnPattern, v => cfg.EnPattern = v,
                                zoneGet: () => cfg.ZonePattern, zoneSet: v => cfg.ZonePattern = v, maskOnly: true);
        if (!grp.Show) return;
        ImGui.TextDisabled("The medium the picture is on: paper, canvas, linen, film. With Ink, Halftone,\nCel or Kuwahara it is what turns a filter into a print or a painting.");
        var names = Patterns.Names();
        ImGui.PushItemWidth(-1f);
        if (ImGui.BeginCombo("##pattern", cfg.PatternName.Length == 0 ? "Choose a texture\u2026" : cfg.PatternName, ImGuiComboFlags.HeightLarge))
        {
            ImGui.InputTextWithHint("##patfind", "Search", ref _patFilter, 48);
            int k = 0;
            foreach (var n in names)
            {
                if (_patFilter.Length > 0 && !n.Contains(_patFilter, StringComparison.OrdinalIgnoreCase)) continue;
                if (k % 5 != 0) ImGui.SameLine();
                k++;
                ImGui.BeginGroup();
                var at = ImGui.GetCursorScreenPos();
                bool shown = false;
                if (ImGui.IsRectVisible(at, at + new Vector2(72f, 72f)))
                {
                    try
                    {
                        var wrap = Services.TextureProvider.GetFromFile(Patterns.PickerImage(n)).GetWrapOrDefault();
                        if (wrap != null)
                        {
                            shown = true;
                            if (ImGui.ImageButton(wrap.Handle, new Vector2(64f, 64f))) { cfg.PatternName = n; cfg.EnPattern = true; _dirty = true; ImGui.CloseCurrentPopup(); }
                        }
                    }
                    catch { }
                }
                if (!shown) ImGui.Dummy(new Vector2(72f, 72f));
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(n);
                ImGui.EndGroup();
            }
            if (names.Count == 0) ImGui.TextDisabled("No textures yet: add some below.");
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        if (_patBusy) ImGui.TextDisabled("Adding\u2026");
        else
        {
            _patFound ??= Patterns.FindCandidates();
            if (_patFound.Count > 0)
            {
                if (ImGui.SmallButton($"Add the patterns found ({_patFound.Count} sets)##patall"))
                {
                    var todo = _patFound.ToList();
                    _patBusy = true;
                    System.Threading.Tasks.Task.Run(() =>
                    {
                        var msgs = todo.Select(f => Patterns.Import(f).Message).ToList();
                        _patStatus = string.Join("\n", msgs.Take(4));
                        _patFound = null; _patBusy = false;
                    });
                }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(string.Join("\n", _patFound.Select(System.IO.Path.GetFileName)));
                ImGui.SameLine();
            }
            ImGui.PushItemWidth(150f);
            if (ImGui.BeginCombo("##patmake", "Make a texture\u2026"))
            {
                ImGui.TextDisabled("Seamless tiles made here: no files needed.");
                foreach (var kind in Patterns.Makeable)
                    if (ImGui.Selectable(kind + "##mk" + kind))
                    {
                        try
                        {
                            cfg.PatternName = Patterns.MakeAndStore(kind, _patMakeDensity, Environment.TickCount);
                            cfg.EnPattern = true;
                            if (cfg.PatternBlend == 0) cfg.PatternBlend = 4;
                            _patStatus = $"Made {cfg.PatternName}.";
                            _dirty = true;
                        }
                        catch (Exception ex) { _patStatus = "Could not make it: " + ex.Message; }
                    }
                ImGui.SliderFloat("Fine to coarse##mkd", ref _patMakeDensity, 0f, 1f, "%.2f");
                ImGui.EndCombo();
            }
            ImGui.PopItemWidth();
            ImGui.SameLine();
            if (ImGui.SmallButton("Add a .pat, .png or Krita .bundle\u2026##patpick"))
                _dialogs.OpenFileDialog("Choose a texture (.pat, .png, or a Krita .bundle)", "Textures{.pat,.png,.bundle}", (ok, path) =>
                {
                    if (ok && !string.IsNullOrWhiteSpace(path)) _patStatus = Patterns.Import(path).Message;
                });
        }
        if (_patStatus.Length > 0) ImGui.TextDisabled(_patStatus);
        if (cfg.PatternName.Length > 0 && !names.Contains(cfg.PatternName))
            ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f), "This look's texture is not on this computer.");
        cfg.PatternAmount = Knob("Strength##pat", cfg.PatternAmount, 0f, 1f, Defaults.PatternAmount, "How strongly the texture shows.");
        cfg.PatternScale = Knob("Size##pat", cfg.PatternScale, 0.02f, 2f, Defaults.PatternScale, "How big one tile is, as a share of the frame's height.", "%.3f");
        cfg.PatternContrast = Knob("Contrast##pat", cfg.PatternContrast, 0f, 4f, Defaults.PatternContrast, "How deep the texture's grain is.");
        ImGui.TextUnformatted("Blend"); ImGui.SameLine(110f); ImGui.PushItemWidth(200f);
        int pb = Math.Clamp(cfg.PatternBlend, 0, BlendNames.Length - 1);
        if (ImGui.BeginCombo("##patblend", BlendNames[pb]))
        {
            for (int k = 0; k < BlendNames.Length; k++) if (ImGui.Selectable(BlendNames[k], k == pb)) { cfg.PatternBlend = k; _dirty = true; }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        bool mono = cfg.PatternMono;
        if (ImGui.Checkbox("Texture only, not its colour##pat", ref mono)) { cfg.PatternMono = mono; _dirty = true; }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Uses the texture's light and shade only, so a coloured paper adds its grain without tinting.");
    }

    private List<(string Path, string Name)>? _psSkies;
    private bool _skyBusy;
    private string _skyStatus = "";

    private void DrawSky(PluginConfig cfg)
    {
        using var grp = GroupEn("Sky replacement", cfg.EnSky && cfg.SkyName.Length > 0, cfg.EnSky, v => cfg.EnSky = v,
                                zoneGet: () => cfg.ZoneSky, zoneSet: v => cfg.ZoneSky = v, maskOnly: true);
        if (!grp.Show) return;
        if (!_live.DepthAvailable) ImGui.TextDisabled("Needs depth: the sky is found by being farthest away.");
        ImGui.TextDisabled("Puts a photographed sky where the game's sky is, before every effect, and\nlets it light the scene. Your own pictures, or the skies in your Photoshop.");
        var names = SkyLibrary.Names();
        bool missing = cfg.SkyName.Length > 0 && !names.Contains(cfg.SkyName);
        ImGui.PushItemWidth(-1f);
        if (ImGui.BeginCombo("##sky", cfg.SkyName.Length == 0 ? "Choose a sky\u2026" : cfg.SkyName + (missing ? "  (not on this computer)" : ""), ImGuiComboFlags.HeightLarge))
        {
            foreach (var n in names)
            {
                var at = ImGui.GetCursorScreenPos();
                if (ImGui.IsRectVisible(at, at + new Vector2(96f, 54f)))
                {
                    try
                    {
                        var wrap = Services.TextureProvider.GetFromFile(SkyLibrary.PickerImage(n)).GetWrapOrDefault();
                        if (wrap != null) { ImGui.Image(wrap.Handle, new Vector2(96f, 54f)); ImGui.SameLine(); }
                    }
                    catch { }
                }
                if (ImGui.Selectable(n + "##sky" + n, n == cfg.SkyName, ImGuiSelectableFlags.None, new Vector2(0, 54f))) { cfg.SkyName = n; cfg.EnSky = true; _dirty = true; }
            }
            if (names.Count == 0) ImGui.TextDisabled("No skies yet: add some below.");
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        if (_skyBusy) ImGui.TextDisabled("Adding skies\u2026");
        else
        {
            _psSkies ??= SkyLibrary.PhotoshopSkies().Where(s => !names.Contains(s.Name)).ToList();
            if (_psSkies.Count > 0)
            {
                if (ImGui.SmallButton($"Add Photoshop's {_psSkies.Count} skies##psskies"))
                {
                    var todo = _psSkies.ToList();
                    _skyBusy = true;
                    System.Threading.Tasks.Task.Run(() =>
                    {
                        int ok = 0;
                        foreach (var (p, n) in todo) if (SkyLibrary.Import(p, n).Ok) ok++;
                        _skyStatus = $"Added {ok} skies.";
                        _psSkies = null; _skyBusy = false;
                    });
                }
                ImGui.SameLine();
            }
            if (ImGui.SmallButton("Add a picture\u2026##skypick"))
                _dialogs.OpenFileDialog("Choose a sky picture", "Pictures{.jpg,.jpeg,.png,.bmp,.webp}", (ok, path) =>
                {
                    if (!ok || string.IsNullOrWhiteSpace(path)) return;
                    var (good, msg) = SkyLibrary.Import(path);
                    _skyStatus = msg;
                    if (good) { cfg.SkyName = System.IO.Path.GetFileNameWithoutExtension(path); cfg.EnSky = true; _dirty = true; }
                });
        }
        if (_skyStatus.Length > 0) ImGui.TextDisabled(_skyStatus);
        if (missing) ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f), "This look's sky is not on this computer; add it (or pick another).");

        cfg.SkyAmount = Knob("Amount##sky", cfg.SkyAmount, 0f, 1f, Defaults.SkyAmount, "How much of the new sky shows.");
        cfg.SkyReach = Knob("Reach##sky", cfg.SkyReach, 0.9f, 0.9999f, Defaults.SkyReach,
            "How far away counts as sky. At the top only the sky itself; lower also takes\nfar mountains and haze, for a sky that comes down to a nearer horizon.", "%.4f");
        cfg.SkyEdge = Knob("Edge softness##sky", cfg.SkyEdge, 0.5f, 8f, Defaults.SkyEdge, "Pixels over which the old sky gives way to the new one: hair and leaves.", "%.1f px");
        ImGui.Spacing(); ImGui.TextDisabled("Placing it");
        cfg.SkyScale = Knob("Zoom##sky", cfg.SkyScale, 1f, 4f, Defaults.SkyScale, "Enlarges the picture: pick a part of it.");
        cfg.SkyOffX = Knob("Move across##sky", cfg.SkyOffX, -0.5f, 0.5f, Defaults.SkyOffX, "Slides the picture sideways.", "%.3f");
        cfg.SkyOffY = Knob("Move up/down##sky", cfg.SkyOffY, -0.5f, 0.5f, Defaults.SkyOffY, "Slides the picture up or down: bring its horizon to the scene's.", "%.3f");
        bool flip = cfg.SkyFlip; if (ImGui.Checkbox("Mirror##sky", ref flip)) { cfg.SkyFlip = flip; _dirty = true; }
        ImGui.Spacing(); ImGui.TextDisabled("Matching it");
        cfg.SkyBright = Knob("Brightness##sky", cfg.SkyBright, 0.2f, 2f, Defaults.SkyBright, "Brightness of the sky picture.");
        cfg.SkyTemp = Knob("Temperature##sky", cfg.SkyTemp, -1f, 1f, Defaults.SkyTemp, "Cooler or warmer sky.");
        cfg.SkyBlur = Knob("Soft focus##sky", cfg.SkyBlur, 0f, 1f, Defaults.SkyBlur, "Blurs the sky, as a lens focused on the subject would.");
        cfg.SkyMatch = Knob("Light the scene##sky", cfg.SkyMatch, 0f, 1f, Defaults.SkyMatch,
            "Casts the new sky's colour on everything under it, so a sunset sky warms the\ncharacter and a stormy one cools them. The step that stops it looking pasted.");
        cfg.SkyWrap = Knob("Edge light##sky", cfg.SkyWrap, 0f, 1f, Defaults.SkyWrap, "The sky's light wrapping round the edges of what stands in front of it.");
    }

    private static readonly (string Name, string Tip, Action<PluginConfig> Set)[] MistPresets =
    {
        ("Ground mist", "Morning mist lying on the ground: the far floor sits in it, a figure stands out of it.",
            c => { c.MistThick = 0.55f; c.MistTop = -0.4f; c.MistFall = 0.8f; c.MistWisps = 0.6f; c.MistScale = 1f; c.MistStretch = 2.5f;
                   c.MistR = 0.80f; c.MistG = 0.84f; c.MistB = 0.88f; c.MistGlow = 0.5f; c.MistSoften = 0.35f; c.MistSun = 0f; c.MistStart = 0.5f; }),
        ("Fog bank", "A thick fog that fills the air; things vanish a few metres off.",
            c => { c.MistThick = 0.8f; c.MistTop = 10f; c.MistWisps = 0.35f; c.MistScale = 1.6f; c.MistStretch = 2f;
                   c.MistR = 0.74f; c.MistG = 0.77f; c.MistB = 0.80f; c.MistGlow = 0.6f; c.MistSoften = 0.6f; c.MistSun = 0f; c.MistStart = 1f; }),
        ("Swamp", "Low, greenish, patchy mist over standing water.",
            c => { c.MistThick = 0.6f; c.MistTop = -0.8f; c.MistFall = 0.6f; c.MistWisps = 0.8f; c.MistScale = 0.8f; c.MistStretch = 3f;
                   c.MistR = 0.62f; c.MistG = 0.70f; c.MistB = 0.58f; c.MistGlow = 0.35f; c.MistSoften = 0.3f; c.MistSun = 0f; c.MistStart = 0.5f; }),
        ("Lamplit night", "Dark mist that only shows where light falls in it: every lamp gets a halo.",
            c => { c.MistThick = 0.6f; c.MistTop = 10f; c.MistWisps = 0.45f; c.MistScale = 1.2f; c.MistStretch = 2f;
                   c.MistR = 0.10f; c.MistG = 0.12f; c.MistB = 0.17f; c.MistGlow = 1.3f; c.MistSoften = 0.45f; c.MistSun = 0f; c.MistStart = 1f; }),
        ("Sun through haze", "A warm haze with a low sun glowing through it.",
            c => { c.MistThick = 0.45f; c.MistTop = 3f; c.MistFall = 2.5f; c.MistWisps = 0.3f; c.MistScale = 2f; c.MistStretch = 2f;
                   c.MistR = 0.90f; c.MistG = 0.80f; c.MistB = 0.66f; c.MistGlow = 0.4f; c.MistSoften = 0.3f; c.MistSun = 1f; c.MistSunX = 0.78f; c.MistSunY = 0.32f; c.MistStart = 1f; }),
        ("Haunted", "Cold, drifting wisps close to the ground.",
            c => { c.MistThick = 0.5f; c.MistTop = -0.2f; c.MistFall = 1.2f; c.MistWisps = 0.95f; c.MistScale = 0.6f; c.MistStretch = 4f;
                   c.MistR = 0.66f; c.MistG = 0.76f; c.MistB = 0.86f; c.MistGlow = 0.7f; c.MistSoften = 0.4f; c.MistSun = 0f; c.MistStart = 0f; }),
    };

    private void DrawMistPresets(PluginConfig cfg)
    {
        for (int k = 0; k < MistPresets.Length; k++)
        {
            if (k > 0 && k % 3 != 0) ImGui.SameLine();
            if (ImGui.SmallButton(MistPresets[k].Name + "##mist")) { MistPresets[k].Set(cfg); cfg.EnMist = true; if (cfg.MistAmount <= 0f) cfg.MistAmount = 1f; _dirty = true; }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(MistPresets[k].Tip);
        }
        ImGui.Spacing();
    }

    private static readonly (string Name, float R, float G, float B, float Op, float Gl, float Dry, float Glow)[] LiqMaterials =
    {
        ("Fresh blood", 0.42f, 0.01f, 0.02f, 0.75f, 0.85f, 0f, 0f),
        ("Dried blood", 0.50f, 0.05f, 0.04f, 0.90f, 0.30f, 0.75f, 0f),
        ("Water", 0.86f, 0.93f, 1.00f, 0.05f, 0.95f, 0f, 0f),
        ("Sweat", 0.95f, 0.90f, 0.80f, 0.02f, 0.80f, 0f, 0f),
        ("Saliva", 0.92f, 0.95f, 1.00f, 0.10f, 1.00f, 0f, 0f),
        ("Black ichor", 0.05f, 0.03f, 0.06f, 0.95f, 0.95f, 0f, 0f),
        ("Slime", 0.45f, 0.85f, 0.20f, 0.35f, 1.00f, 0f, 0.12f),
        ("Aether", 0.35f, 0.80f, 1.00f, 0.25f, 0.90f, 0f, 0.9f),
        ("Lava", 1.00f, 0.38f, 0.06f, 1.00f, 0.45f, 0f, 1.0f),
        ("Mud", 0.34f, 0.25f, 0.17f, 1.00f, 0.25f, 0.3f, 0f),
        ("Honey", 0.92f, 0.58f, 0.10f, 0.40f, 1.00f, 0f, 0f),
        ("Ink", 0.06f, 0.08f, 0.22f, 0.90f, 0.60f, 0f, 0f),
        ("Milk", 0.97f, 0.96f, 0.92f, 0.90f, 0.70f, 0f, 0f),
        ("Paint (your colour)", -1f, -1f, -1f, 1.00f, 0.50f, 0f, 0f),
    };

    private static readonly (string Name, float Coat, float Spl, float Drips, float Spray, float Run, float Size, float Spread)[] LiqPatterns =
    {
        ("Splattered", 0f, 0.5f, 0.35f, 0.35f, 0.45f, 0.45f, 1.5f),
        ("Dripping", 0f, 0.15f, 0.85f, 0.1f, 0.8f, 0.4f, 1.5f),
        ("Soaked", 0.75f, 0.1f, 0.6f, 0f, 0.6f, 0.5f, 1.5f),
        ("Fine spray", 0f, 0.12f, 0.1f, 0.9f, 0.3f, 0.35f, 1.5f),
        ("Wound", 0.35f, 0.5f, 0.7f, 0.4f, 0.7f, 0.35f, 0.25f),
        ("Only what I paint", 0f, 0f, 0f, 0f, 0.5f, 0.45f, 1.5f),
    };

    private static readonly Dictionary<string, System.Reflection.PropertyInfo> _liqProps = new();
    private static System.Reflection.PropertyInfo LiqProp(int n, string key)
    {
        string name = key.StartsWith("En") || key.StartsWith("Zone") ? key + n : "Liq" + n + key;
        if (!_liqProps.TryGetValue(name, out var pi))
            _liqProps[name] = pi = typeof(PluginConfig).GetProperty(name) ?? throw new InvalidOperationException(name);
        return pi;
    }
    private static float LiqF(PluginConfig c, int n, string k) => (float)LiqProp(n, k).GetValue(c)!;
    private static void LiqSet(PluginConfig c, int n, string k, object v) => LiqProp(n, k).SetValue(c, v);

    private float LiqKnob(PluginConfig cfg, int n, string key, string label, float min, float max, string tip, string fmt = "%.2f")
    {
        float v = LiqF(cfg, n, key);
        float nv = Knob(label + "##liq" + n, v, min, max, LiqF(Defaults, n, key), tip, fmt);
        if (nv != v) LiqSet(cfg, n, key, nv);
        return nv;
    }

    private int _paintClearArmed;
    private string _brushFilter = "";
    private string _brushPack = "";
    private bool _brushBusy;
    private string _brushStatus = "";
    private List<string>? _brushFound;
    private DateTime _brushLooked = DateTime.MinValue;

    private void DrawBrushPanel(PluginConfig cfg, int target)
    {
        var (dabs, tips) = LiveOverlay.PaintTargetGet(cfg, target);
        bool painting = cfg.PaintingTarget == target;
        if (painting) ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.30f, 0.62f, 0.34f, 1f));
        if (ImGui.Button((painting ? "Painting\u2026 (Esc to finish)" : "Paint it on") + "##paint" + target, new Vector2(200f, 0)))
        {
            cfg.PaintingTarget = painting ? 0 : target;
            if (!painting) { cfg.PlacingText = 0; cfg.PlacingMask = 0; cfg.PickingLiqPoint = 0; }
            _dirty = true;
        }
        if (painting) ImGui.PopStyleColor();
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Paint onto the shot with the brush below, exactly where you want it.\n" +
            "Left drag paints, right drag erases, the mouse wheel sizes the brush and\n" +
            "Ctrl+Z takes back the last stroke. While this is on, the mouse belongs to the\n" +
            "brush rather than to the gpose camera; Escape gives it back.");
        int strokes = Painting.StrokeCount(dabs);
        if (strokes > 0)
        {
            ImGui.SameLine();
            if (ImGui.SmallButton("Undo stroke##paint" + target)) { LiveOverlay.PaintTargetSet(cfg, target, Painting.UndoStroke(dabs), tips); _dirty = true; }
            ImGui.SameLine();
            bool armed = _paintClearArmed == target;
            if (ImGui.SmallButton((armed ? "Really clear?" : "Clear painting") + "##paintclr" + target))
            {
                if (armed) { LiveOverlay.PaintTargetSet(cfg, target, Array.Empty<float>(), Array.Empty<string>()); _paintClearArmed = 0; _dirty = true; }
                else _paintClearArmed = target;
            }
            if (!ImGui.IsItemHovered() && armed && ImGui.IsMouseClicked(ImGuiMouseButton.Left)) _paintClearArmed = 0;
            ImGui.SameLine();
            float used = Painting.Used(dabs);
            if (used >= 1f) ImGui.TextColored(new Vector4(1f, 0.55f, 0.35f, 1f), $"{strokes} strokes, full");
            else ImGui.TextDisabled($"{strokes} stroke{(strokes == 1 ? "" : "s")}, {used * 100f:0}% full");
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                "How much of this painting's room the strokes use. When it is full a new stroke\n" +
                "stops where the room runs out; nothing already painted is ever removed.\n" +
                "Undo or clear strokes to make room. Dense brushes (low spacing) use it fastest.");
        }

        DrawBrushPicker(cfg, target);
        cfg.PaintBrush = Knob("Brush size##paint" + target, cfg.PaintBrush, 0.002f, 0.6f, Defaults.PaintBrush,
            "The brush's size as a share of the frame's height. The mouse wheel changes it\nwhile painting.", "%.3f");
        cfg.PaintFlow = Knob("Flow##paint" + target, cfg.PaintFlow, 0.02f, 1f, Defaults.PaintFlow,
            "How much each stamp lays down. Low flow builds up gradually as you go over it.");
        cfg.PaintSpacing = Knob("Spacing##paint" + target, cfg.PaintSpacing, 0.1f, 4f, Defaults.PaintSpacing,
            "Times the brush's own spacing between stamps. Lower for a continuous stroke,\nhigher to lay separate stamps (leaves, lights, stars).", "%.2f");
        if (target >= 3)
        {
            var pc = ColorPick("Brush colour##paint" + target, new Vector3(cfg.PaintR, cfg.PaintG, cfg.PaintB), new Vector3(Defaults.PaintR, Defaults.PaintG, Defaults.PaintB));
            cfg.PaintR = pc.X; cfg.PaintG = pc.Y; cfg.PaintB = pc.Z;
            DrawSwatches(cfg, target);
        }
    }

    private List<(string Name, List<(string Name, float R, float G, float B)> Colours)>? _swatchBooks;
    private int _swatchBook;
    private static readonly (string Name, float R, float G, float B)[] BuiltInSwatches =
    {
        ("Cloud white", 0.95f, 0.95f, 1f), ("Warm cloud", 1f, 0.86f, 0.76f), ("Dusk pink", 0.95f, 0.6f, 0.65f), ("Storm grey", 0.45f, 0.48f, 0.55f),
        ("Aurora green", 0.2f, 1f, 0.55f), ("Aurora violet", 0.6f, 0.3f, 1f), ("Sky blue", 0.45f, 0.65f, 0.95f), ("Sunset orange", 1f, 0.55f, 0.2f),
        ("Grass", 0.22f, 0.36f, 0.13f), ("Sunlit grass", 0.5f, 0.6f, 0.22f), ("Dark leaf", 0.08f, 0.16f, 0.07f), ("Bark", 0.3f, 0.2f, 0.13f),
        ("Fresh blood", 0.42f, 0.01f, 0.02f), ("Ember", 1f, 0.42f, 0.08f), ("Aether", 0.35f, 0.8f, 1f), ("Shadow", 0.05f, 0.05f, 0.08f),
    };

    private void DrawSwatchBooksLoad()
    {
        if (_swatchBooks != null) return;
        _swatchBooks = new() { ("For painting", BuiltInSwatches.ToList()) };
        foreach (var f in GradePresets.PhotoshopPresetFiles("Required", ".aco").Concat(GradePresets.PhotoshopPresetFiles(System.IO.Path.Combine("Presets", "Color Swatches"), ".aco")))
        {
            try
            {
                var l = GradePresets.ReadAco(System.IO.File.ReadAllBytes(f));
                if (l.Count > 0) _swatchBooks.Add((System.IO.Path.GetFileNameWithoutExtension(f), l));
            }
            catch { }
        }
        try { foreach (var (n, l) in KritaResources.Palettes()) _swatchBooks.Add((n + " (Krita)", l)); } catch { }
    }

    private void DrawSwatches(PluginConfig cfg, int target)
    {
        DrawSwatchBooksLoad();
        ImGui.TextUnformatted("Swatches"); ImGui.SameLine(110f); ImGui.PushItemWidth(-1f);
        _swatchBook = Math.Clamp(_swatchBook, 0, _swatchBooks!.Count - 1);
        if (ImGui.BeginCombo("##swbook" + target, _swatchBooks[_swatchBook].Name))
        {
            for (int k = 0; k < _swatchBooks.Count; k++) if (ImGui.Selectable(_swatchBooks[k].Name + "##swb" + k, k == _swatchBook)) _swatchBook = k;
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        var book = _swatchBooks[_swatchBook].Colours;
        ImGui.BeginChild("##swatches" + target, new Vector2(0f, Math.Min(120f, 22f * ((book.Count + 15) / 16) + 6f)), false);
        for (int i = 0; i < book.Count; i++)
        {
            var (n, r, g, b) = book[i];
            if (i % 16 != 0) ImGui.SameLine(0f, 3f);
            if (ImGui.ColorButton((n.Length > 0 ? n : "#" + i) + "##sw" + i, new Vector4(r, g, b, 1f), ImGuiColorEditFlags.NoAlpha, new Vector2(18f, 18f)))
            { cfg.PaintR = r; cfg.PaintG = g; cfg.PaintB = b; _dirty = true; }
        }
        ImGui.EndChild();
    }

    private void DrawBrushPicker(PluginConfig cfg, int target)
    {
        var cur = BrushLibrary.Find(cfg.PaintTipKey) ?? BrushLibrary.Find(BrushLibrary.RoundKey)!;
        ImGui.TextUnformatted("Brush"); ImGui.SameLine(110f);
        TipThumb(cur, 34f);
        ImGui.SameLine();
        if (ImGui.Button(cur.Name + "  \u25be##brushpick" + target)) ImGui.OpenPopup("##brushes" + target);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(cur.Pack + (cur.Pack == "Built in" ? "" : "\n" +
            $"spacing {cur.Spacing:0.##}, scatter {cur.Scatter:0.##}, size jitter {cur.SizeJitter:0.##}, angle jitter {cur.AngleJitter:0.##}" +
            (cur.Follow ? ", follows the stroke" : "")));
        ImGui.SetNextWindowSizeConstraints(new Vector2(520f, 200f), new Vector2(760f, 640f));
        if (ImGui.BeginPopup("##brushes" + target))
        {
            DrawBrushImport();
            ImGui.Separator();
            var packs = BrushLibrary.Packs.ToList();
            ImGui.PushItemWidth(220f);
            if (ImGui.BeginCombo("##brushpack" + target, _brushPack.Length == 0 ? "All sets" : _brushPack))
            {
                if (ImGui.Selectable("All sets", _brushPack.Length == 0)) _brushPack = "";
                foreach (var pk in packs) if (ImGui.Selectable(pk, pk == _brushPack)) _brushPack = pk;
                ImGui.EndCombo();
            }
            ImGui.SameLine();
            ImGui.InputTextWithHint("##brushfind" + target, "Search brushes", ref _brushFilter, 64);
            ImGui.PopItemWidth();
            if (_brushPack.Length > 0 && _brushPack != "Built in")
            {
                ImGui.SameLine();
                if (ImGui.SmallButton("Remove set##brushrm")) { BrushLibrary.RemovePack(_brushPack); _brushPack = ""; }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip("Forget this set. Paintings that used it keep their strokes and paint them round.");
            }
            ImGui.BeginChild("##brushgrid" + target, new Vector2(0f, 420f), false);
            float cell = 64f, avail = ImGui.GetContentRegionAvail().X;
            int cols = Math.Max(1, (int)(avail / (cell + 8f)));
            int k = 0;
            foreach (var e in BrushLibrary.All)
            {
                if (e.Hidden) continue;
                if (_brushPack.Length > 0 && e.Pack != _brushPack) continue;
                if (_brushFilter.Length > 0 && !e.Name.Contains(_brushFilter, StringComparison.OrdinalIgnoreCase)
                    && !e.Pack.Contains(_brushFilter, StringComparison.OrdinalIgnoreCase)) continue;
                if (k % cols != 0) ImGui.SameLine();
                k++;
                ImGui.BeginGroup();
                var pos = ImGui.GetCursorScreenPos();
                bool sel = e.Key == cfg.PaintTipKey;
                if (ImGui.InvisibleButton("##b" + e.Key, new Vector2(cell, cell))) { cfg.PaintTipKey = e.Key; _dirty = true; ImGui.CloseCurrentPopup(); }
                bool hov = ImGui.IsItemHovered();
                var dl = ImGui.GetWindowDrawList();
                dl.AddRectFilled(pos, pos + new Vector2(cell, cell), ImGui.GetColorU32(sel ? new Vector4(0.22f, 0.40f, 0.26f, 1f) : hov ? new Vector4(0.24f, 0.24f, 0.28f, 1f) : new Vector4(0.12f, 0.12f, 0.14f, 1f)), 4f);
                DrawTipInto(dl, e, pos + new Vector2(4f, 4f), cell - 8f);
                if (hov) ImGui.SetTooltip(e.Name + "\n" + e.Pack + (e.Frames is { Count: > 1 } ? $"\n{e.Frames.Count} tips, chosen {(e.FrameMode == "angular" ? "by the stroke's direction" : e.FrameMode == "incremental" ? "in turn" : "at random")} each stamp" : ""));
                ImGui.EndGroup();
            }
            if (k == 0) ImGui.TextDisabled("No brushes match.");
            ImGui.EndChild();
            ImGui.EndPopup();
        }
    }

    private void TipThumb(BrushLibrary.Entry e, float size)
    {
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size, size));
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(pos, pos + new Vector2(size, size), ImGui.GetColorU32(new Vector4(0.12f, 0.12f, 0.14f, 1f)), 3f);
        DrawTipInto(dl, e, pos + new Vector2(2f, 2f), size - 4f);
    }

    private static void DrawTipInto(ImDrawListPtr dl, BrushLibrary.Entry e, Vector2 at, float size)
    {
        // Off screen in a scrolled grid: nothing to load.
        if (!ImGui.IsRectVisible(at, at + new Vector2(size, size))) return;
        string file = BrushLibrary.ThumbFile(e.Key);
        if (file.Length == 0)
        {
            // The built-in rounds are drawn, not loaded.
            var c = at + new Vector2(size, size) * 0.5f;
            uint white = ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 1f));
            if (e.Key == BrushLibrary.SoftKey)
                for (int i = 6; i >= 1; i--) dl.AddCircleFilled(c, size * 0.45f * i / 6f, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.16f)), 24);
            else dl.AddCircleFilled(c, size * 0.42f, white, 24);
            return;
        }
        try
        {
            var wrap = Services.TextureProvider.GetFromFile(file).GetWrapOrDefault();
            if (wrap == null) return;
            float w = e.W, h = e.H, s = size / Math.Max(w, h);
            var off = new Vector2((size - w * s) * 0.5f, (size - h * s) * 0.5f);
            dl.AddImage(wrap.Handle, at + off, at + off + new Vector2(w * s, h * s));
        }
        catch { }
    }

    // Bringing brushes in: whatever is in Downloads or Photoshop's own preset folders, one
    private void DrawBrushImport()
    {
        if ((DateTime.UtcNow - _brushLooked).TotalSeconds > 5 || _brushFound == null)
        {
            _brushLooked = DateTime.UtcNow;
            _brushFound = BrushLibrary.FindCandidates();
        }
        ImGui.TextUnformatted("Your brushes");
        ImGui.SameLine();
        ImGui.TextDisabled("(.abr from Photoshop, .brushset from Procreate, Krita's .bundle / .gbr / .gih, or any .png; kept in your config, never shared)");
        if (_brushBusy) ImGui.TextDisabled("Importing\u2026");
        else
        {
            if (ImGui.SmallButton("Import a brush file\u2026##brimp"))
                _dialogs.OpenFileDialog("Choose brushes (.abr, .brushset, Krita .bundle / .gbr / .gih, or a .png to use as one)", "Brushes{.abr,.brushset,.brush,.bundle,.gbr,.gih,.png}", (ok, path) =>
                {
                    if (ok && !string.IsNullOrWhiteSpace(path)) ImportBrushes(new List<string> { path });
                });
            if (_brushFound.Count > 0)
            {
                ImGui.SameLine();
                if (ImGui.SmallButton($"Import all {_brushFound.Count} found##brall")) ImportBrushes(_brushFound.ToList());
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(string.Join("\n", _brushFound.Select(System.IO.Path.GetFileName)));
                foreach (var f in _brushFound.Take(8))
                {
                    if (ImGui.SmallButton("+ " + BrushLibrary.PackName(f) + "##brf" + f)) ImportBrushes(new List<string> { f });
                    if (ImGui.IsItemHovered()) ImGui.SetTooltip(f);
                    ImGui.SameLine();
                }
                ImGui.NewLine();
            }
        }
        if (_brushStatus.Length > 0) ImGui.TextDisabled(_brushStatus);
    }

    private void ImportBrushes(List<string> files)
    {
        if (_brushBusy) return;
        _brushBusy = true;
        _brushStatus = "";
        System.Threading.Tasks.Task.Run(() =>
        {
            var msgs = new List<string>();
            foreach (var f in files)
            {
                var (_, msg, _) = BrushLibrary.Import(f);
                msgs.Add(msg);
            }
            _brushStatus = string.Join("\n", msgs.Take(6)) + (msgs.Count > 6 ? $"\n\u2026and {msgs.Count - 6} more." : "");
            _brushFound = null;
            _brushBusy = false;
        });
    }

    private static readonly string[] PaintBlends = { "Normal", "Light (add)", "Screen", "Multiply" };

    private void DrawPaintLayer(PluginConfig cfg, int n)
    {
        int target = n + 2;
        var (dabs, _) = LiveOverlay.PaintTargetGet(cfg, target);
        bool en = n == 1 ? cfg.EnPaint1 : cfg.EnPaint2;
        using var grp = GroupEn("Paint layer " + n, en && dabs.Length > 0, en, v => { if (n == 1) cfg.EnPaint1 = v; else cfg.EnPaint2 = v; });
        if (!grp.Show) return;
        ImGui.TextDisabled("Brushwork in colour, painted onto the shot: clouds and aurora in the sky\n" +
                           "behind the character, grass at their feet, light, smoke, anything your\n" +
                           "brushes draw. It can stand at a depth, so the character is in front of it.");
        DrawBrushPanel(cfg, target);

        ImGui.Spacing(); ImGui.TextDisabled("The layer");
        float Get(string k) => (float)typeof(PluginConfig).GetProperty("Paint" + n + k)!.GetValue(cfg)!;
        void Set(string k, object v) => typeof(PluginConfig).GetProperty("Paint" + n + k)!.SetValue(cfg, v);
        float Def(string k) => (float)typeof(PluginConfig).GetProperty("Paint" + n + k)!.GetValue(Defaults)!;
        float K(string k, string label, float min, float max, string tip, string fmt = "%.2f")
        {
            float v = Get(k), nv = Knob(label + "##pl" + n, v, min, max, Def(k), tip, fmt);
            if (nv != v) Set(k, nv);
            return nv;
        }
        K("Opacity", "Opacity", 0f, 1f, "How strongly the layer shows.");
        float depth = K("Depth", "Stands at depth", 0f, 1f,
            "How far into the scene the layer stands. 0 is in front of everything. Higher puts\n" +
            "it behind whatever is nearer than that: paint the sky and set it far, and the\n" +
            "character stands in front of it; paint grass and set it just in front of them.", "%.3f");
        ImGui.SameLine();
        if (ImGui.SmallButton("Front##pld" + n)) Set("Depth", 0f);
        ImGui.SameLine();
        if (ImGui.SmallButton("Behind them##pld" + n)) Set("Depth", Math.Max(cfg.WetDepth, 0.02f));
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Just past the subject's depth (the same split the subject effects use).");
        ImGui.SameLine();
        if (ImGui.SmallButton("Sky##pld" + n)) Set("Depth", 0.97f);
        if (depth > 0f) K("DepthSoft", "  Edge softness", 0.0005f, 0.1f, "How softly the layer gives way to what is in front of it.", "%.4f");
        int blend = (int)typeof(PluginConfig).GetProperty("Paint" + n + "Blend")!.GetValue(cfg)!;
        ImGui.TextUnformatted("Blend"); ImGui.SameLine(110f); ImGui.PushItemWidth(200f);
        if (ImGui.BeginCombo("##plblend" + n, PaintBlends[Math.Clamp(blend, 0, 3)]))
        {
            for (int k = 0; k < PaintBlends.Length; k++)
                if (ImGui.Selectable(PaintBlends[k], k == blend)) { Set("Blend", k); _dirty = true; }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Light adds to what is behind: aurora, glows, lamps, magic. Multiply darkens: shadows, stains.");
        float glow = K("Glow", "Glow", 0f, 2f, "A soft halo of the layer's own colour around what is painted.");
        if (glow > 0f) K("GlowSize", "  Glow size", 0f, 1f, "How far the halo spreads.");
        K("Soften", "Soften", 0f, 1f, "Sees the layer slightly out of focus: painted detail sits back into a soft background.");
        bool inScene = (bool)typeof(PluginConfig).GetProperty("Paint" + n + "InScene")!.GetValue(cfg)!;
        if (ImGui.Checkbox("Takes the picture's effects##plin" + n, ref inScene)) { Set("InScene", inScene); _dirty = true; }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "On: painted into the scene, so mist, fog, the grade, bloom and every other effect\n" +
            "treat it as part of the shot. Off: laid over the finished picture, untouched.");
    }

    private void DrawLiquid(PluginConfig cfg, int n)
    {
        bool en = (bool)LiqProp(n, "EnLiq").GetValue(cfg)!;
        float amt = LiqF(cfg, n, "Amount");
        using var grp = GroupEn("Liquid " + n, en && amt > 0f, en, v => LiqSet(cfg, n, "EnLiq", v),
                                zoneGet: () => (int)LiqProp(n, "ZoneLiq").GetValue(cfg)!,
                                zoneSet: v => LiqSet(cfg, n, "ZoneLiq", v));
        if (!grp.Show) return;
        ImGui.TextDisabled("Blood, water, paint, slime... on the character, the scene or the lens.\n" +
                           "Pick what it is and where it lies, then tune.");

        ImGui.TextUnformatted("Material"); ImGui.SameLine(110f); ImGui.PushItemWidth(-1f);
        if (ImGui.BeginCombo("##liqmat" + n, "Choose\u2026"))
        {
            foreach (var m in LiqMaterials)
                if (ImGui.Selectable(m.Name + "##lm" + n))
                {
                    if (m.R >= 0f) { LiqSet(cfg, n, "R", m.R); LiqSet(cfg, n, "G", m.G); LiqSet(cfg, n, "B", m.B); }
                    LiqSet(cfg, n, "Opacity", m.Op); LiqSet(cfg, n, "Gloss", m.Gl);
                    LiqSet(cfg, n, "Dry", m.Dry); LiqSet(cfg, n, "Glow", m.Glow);
                    _dirty = true;
                }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        var col = ColorPick("Colour##liq" + n, new Vector3(LiqF(cfg, n, "R"), LiqF(cfg, n, "G"), LiqF(cfg, n, "B")),
                            new Vector3(LiqF(Defaults, n, "R"), LiqF(Defaults, n, "G"), LiqF(Defaults, n, "B")));
        LiqSet(cfg, n, "R", col.X); LiqSet(cfg, n, "G", col.Y); LiqSet(cfg, n, "B", col.Z);

        ImGui.Spacing();
        bool lens = (bool)LiqProp(n, "OnLens").GetValue(cfg)!;
        bool atPoint = (bool)LiqProp(n, "AtPoint").GetValue(cfg)!;
        int zone = (int)LiqProp(n, "ZoneLiq").GetValue(cfg)!;
        int mode = lens ? 3 : atPoint ? 1 : (zone & 7) == 2 ? 0 : (zone & 7) == 7 ? 2 : -1;
        ImGui.TextUnformatted("Lies on"); ImGui.SameLine(110f);
        string[] modes = { "The character", "One surface", "Everything", "The lens" };
        string[] modeTips =
        {
            "On the character: whatever stands within reach of a point on them (the middle\nof the frame until you pick one), so it stops at their outline instead of\nspilling onto what is behind them.",
            "On whatever is under one point you pick -- a wound, a cheek, a wall -- and\nnothing in front of it or behind it, at any distance.",
            "On everything it lands on: the character and the scene behind, walls and floor.",
            "On the camera: over everything, out of focus, bending the picture behind it.",
        };
        for (int m = 0; m < 4; m++)
        {
            if (m > 0) ImGui.SameLine();
            if (ImGui.RadioButton(modes[m] + "##liqon" + n, mode == m))
            {
                LiqSet(cfg, n, "OnLens", m == 3);
                LiqSet(cfg, n, "AtPoint", m == 1);
                if (m == 0) LiqSet(cfg, n, "ZoneLiq", (zone & ~7) | 2);
                if (m == 2) LiqSet(cfg, n, "ZoneLiq", (zone & ~7) | 7);
                _dirty = true;
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(modeTips[m]);
        }
        if (mode == -1) ImGui.TextDisabled("              (set by the zone buttons on the header)");
        lens = (bool)LiqProp(n, "OnLens").GetValue(cfg)!;
        atPoint = (bool)LiqProp(n, "AtPoint").GetValue(cfg)!;
        if (!lens)
        {
            if (mode == -1)
                LiqKnob(cfg, n, "Depth", "Subject depth", 0.02f, 0.4f,
                    "How near a pixel must be to count as the subject, for the zone buttons' mix.", "%.3f");
            if (mode == 0)
            {
                bool picking = cfg.PickingLiqPoint == n;
                if (ImGui.Button((picking ? "Click on the shot\u2026" : "Pick the character") + "##liqpickc" + n, new Vector2(150f, 0)))
                {
                    cfg.PickingLiqPoint = picking ? 0 : n;
                    if (!picking) { cfg.PaintingTarget = 0; cfg.PlacingText = 0; cfg.PlacingMask = 0; }
                    _dirty = true;
                }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip("Click once on the character. Until you do, the nearest thing in the\nmiddle of the frame is taken to be them.");
                ImGui.SameLine();
                if ((bool)LiqProp(n, "Picked").GetValue(cfg)!)
                {
                    if (ImGui.SmallButton("Back to automatic##liqauto" + n)) { LiqSet(cfg, n, "Picked", false); _dirty = true; }
                    if (ImGui.IsItemHovered()) ImGui.SetTooltip("Forget the picked point: the nearest thing in the middle of the frame is the character again.");
                }
                else ImGui.TextDisabled("automatic");
                float around = LiqF(cfg, n, "Around");
                float na = Knob("Reach##liqar" + n, around * 100f, 5f, 100f, LiqF(Defaults, n, "Around") * 100f,
                    "How far in front of and behind that point still counts as the character, as a\nshare of their distance from the camera. Raise it for arms held out, horns, a\ncape; lower it if the floor or the wall behind joins in. Show where helps.", "%.0f%%") / 100f;
                if (na != around) LiqSet(cfg, n, "Around", na);
            }
            LiqKnob(cfg, n, "Stick", "Stick to surface", 0f, 1f,
                "Keeps painted liquid on the surface under the brush's centre: blood on a wall\nright beside the character stays off them, a drip ends where the body does.\n0 (off) paints everything under the brush; higher is stricter. On the\ncharacter it is not needed: their outline is the limit there.");
            if (atPoint)
            {
                bool picking = cfg.PickingLiqPoint == n;
                if (ImGui.Button((picking ? "Click on the shot\u2026" : "Pick the point") + "##liqpick" + n, new Vector2(150f, 0)))
                {
                    cfg.PickingLiqPoint = picking ? 0 : n;
                    if (!picking) { cfg.PaintingTarget = 0; cfg.PlacingText = 0; cfg.PlacingMask = 0; }
                    _dirty = true;
                }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip("Click once on the shot: the liquid gathers round that point, on that surface.");
                LiqKnob(cfg, n, "FocusX", "  Point X", 0f, 1f, "Where it lies, across the frame.", "%.3f");
                LiqKnob(cfg, n, "FocusY", "  Point Y", 0f, 1f, "Where it lies, down the frame.", "%.3f");
            }
            bool show = (bool)LiqProp(n, "ShowWhere").GetValue(cfg)!;
            if (ImGui.Checkbox("Show where it can go##liq" + n, ref show)) { LiqSet(cfg, n, "ShowWhere", show); _dirty = true; }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Tints green everywhere this liquid is allowed, while you tune it.\nNot saved in a look.");
        }

        ImGui.Spacing();
        ImGui.TextUnformatted("Pattern"); ImGui.SameLine(110f); ImGui.PushItemWidth(-1f);
        if (ImGui.BeginCombo("##liqpat" + n, "Choose\u2026"))
        {
            foreach (var pt in LiqPatterns)
                if (ImGui.Selectable(pt.Name + "##lp" + n))
                {
                    LiqSet(cfg, n, "Coat", pt.Coat); LiqSet(cfg, n, "Splatter", pt.Spl); LiqSet(cfg, n, "Drips", pt.Drips);
                    LiqSet(cfg, n, "Spray", pt.Spray); LiqSet(cfg, n, "RunLength", pt.Run); LiqSet(cfg, n, "Size", pt.Size);
                    LiqSet(cfg, n, "Spread", pt.Spread);
                    _dirty = true;
                }
            ImGui.EndCombo();
        }
        ImGui.PopItemWidth();
        if (ImGui.SmallButton("Re-roll##liq" + n)) { LiqSet(cfg, n, "Seed", LiqF(cfg, n, "Seed") + 1f); _dirty = true; }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Same pattern, laid out differently.");
        ImGui.SameLine();
        bool wipeArmed = _liqWipeArmed == n;
        if (ImGui.SmallButton((wipeArmed ? "Really wipe it all?" : "Wipe clean") + "##liqwipe" + n))
        {
            if (wipeArmed)
            {
                foreach (var k in new[] { "Coat", "Splatter", "Drips", "Spray" }) LiqSet(cfg, n, k, 0f);
                LiveOverlay.PaintTargetSet(cfg, n, Array.Empty<float>(), Array.Empty<string>());
                _liqWipeArmed = 0;
                _dirty = true;
            }
            else _liqWipeArmed = n;
        }
        if (!ImGui.IsItemHovered() && wipeArmed && ImGui.IsMouseClicked(ImGuiMouseButton.Left)) _liqWipeArmed = 0;
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Removes every drop of this liquid: the pattern and everything painted.\nThe material stays, ready to paint again.");
        LiqKnob(cfg, n, "Splatter", "Splatter", 0f, 1f, "Impacts: splats with lobed edges and the droplets they throw.");
        LiqKnob(cfg, n, "Drips", "Drips", 0f, 1f, "Runs coming down from the splats and from above, each ending in a drop.");
        if (LiqF(cfg, n, "Drips") > 0f)
            LiqKnob(cfg, n, "RunLength", "  Drip length", 0f, 1f, "Thick liquid stops short; runny liquid runs far.");
        LiqKnob(cfg, n, "Coat", "Coat", 0f, 1f, "A sheet of it, with a ragged edge: soaked, smeared, covered.");
        LiqKnob(cfg, n, "Spray", "Spray", 0f, 1f, "A fine mist of droplets, too small to see as shapes.");
        LiqKnob(cfg, n, "Size", "Size", 0f, 1f, "How big the splats, drips and patches are.");
        float spread = LiqKnob(cfg, n, "Spread", "Spread", 0.05f, 1.5f,
            "How far from its centre it reaches, in frame heights. At the top it is\neverywhere; lower gathers it round one point, a wound or an impact.");
        if (spread < 1.5f && !atPoint)
        {
            LiqKnob(cfg, n, "FocusX", "  Centre X", 0f, 1f, "Where it gathers, across the frame.", "%.3f");
            LiqKnob(cfg, n, "FocusY", "  Centre Y", 0f, 1f, "Where it gathers, down the frame.", "%.3f");
        }

        ImGui.Spacing(); ImGui.TextDisabled("Painted by hand");
        DrawBrushPanel(cfg, n);
        if (((float[])LiqProp(n, "Paint").GetValue(cfg)!).Length > 0)
        {
            LiqKnob(cfg, n, "PaintDrips", "Drips from paint", 0f, 1f, "Runs coming down from what you painted, each ending in a drop.");
            if (LiqF(cfg, n, "PaintDrips") > 0f)
                LiqKnob(cfg, n, "PaintRun", "  Drip length", 0f, 1f, "How far they run before they stop.");
        }

        ImGui.Spacing(); ImGui.TextDisabled("How it looks");
        LiqKnob(cfg, n, "Amount", "Amount", 0f, 1f, "Overall strength.");
        LiqKnob(cfg, n, "Opacity", "Body", 0f, 1f,
            "0 is a clear film that only tints what is under it, deeper where it is\nthicker. 1 hides it completely, as paint or mud does.");
        LiqKnob(cfg, n, "Gloss", "Gloss", 0f, 1f, "How wet it looks: the highlights on every drop, and the surroundings in it.");
        LiqKnob(cfg, n, "Dry", "Dried", 0f, 1f, "Old rather than fresh: darker, browner, matte, with a darker ring at the edge.");
        LiqKnob(cfg, n, "Thickness", "Thickness", 0f, 1f, "How far each drop stands up from the surface: flat stains low, beads high.");
        LiqKnob(cfg, n, "Glow", "Glow", 0f, 2f, "It gives off light of its own colour: aether, lava, something magical.");
    }

    private int _liqWipeArmed;

    private bool Group(string title, bool active, bool open = false)
    {
        if (_filter != FilterMode.None && !MatchesFilter(title)) return false;
        var flags = (open || _filter != FilterMode.None) ? ImGuiTreeNodeFlags.DefaultOpen : ImGuiTreeNodeFlags.None;
        return ImGui.CollapsingHeader((active ? title + "   ●" : title) + "###" + title, flags);
    }

    private bool Filtering => _filter != FilterMode.None;

    private void ZoneToggles(string title, Func<int> get, Action<int> set)
    {
        int bits = get();
        using var pad = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(7f, 3f));
        ReadOnlySpan<string> letters = new[] { "F", "C", "B" };
        for (int k = 0; k < 3; k++)
        {
            int bit = 1 << k;
            bool on = (bits & bit) != 0;
            if (on) ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.26f, 0.52f, 0.85f, 1f));
            else ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.22f, 0.22f, 0.24f, 1f));
            if (ImGui.SmallButton(letters[k] + "##z" + title + k))
            {
                set(ZoneBits.ToggleZone(bits, bit));
                _dirty = true;
            }
            ImGui.PopStyleColor();
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(k == 0 ? "Foreground — anything nearer than your character.\nNeeds a Foreground split above 0 (Color tab)."
                               : k == 1 ? "Character — the subject."
                                        : "Background — everything behind the subject.");
            ImGui.SameLine(0f, 2f);
        }

        ImGui.Dummy(new Vector2(6f, 0f));
        ImGui.SameLine(0f, 2f);
        MaskToggles(title, get, set);
    }

    private void MaskToggles(string title, Func<int> get, Action<int> set)
    {
        int bits = get();
        var cfg = Plugin.Config;
        using var pad = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(7f, 3f));
        int ticked = 0;
        for (int k = 0; k < PluginConfig.MaskCount; k++)
        {
            if (cfg.MaskMode(k) == 0) continue;
            int bit = ZoneBits.MaskBit(k);
            bool on = (bits & bit) != 0;
            if (on) ticked++;
            ImGui.PushStyleColor(ImGuiCol.Button, on ? new Vector4(0.30f, 0.62f, 0.34f, 1f)
                                                     : new Vector4(0.22f, 0.22f, 0.24f, 1f));
            if (ImGui.SmallButton(((char)('A' + k)).ToString() + "##m" + title + k))
            {
                set(ZoneBits.ToggleMask(bits, bit));
                _dirty = true;
            }
            ImGui.PopStyleColor();
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip($"Limit this to mask {(char)('A' + k)}.\n" +
                                 "With two or more ticked, the button after the letters says how they combine.\nSet masks up under Masks, in the Color tab.");
            ImGui.SameLine(0f, 2f);
        }

        if (ticked >= 2)
        {
            int mode = ZoneBits.MaskMode(bits);
            ImGui.PushStyleColor(ImGuiCol.Button, mode == ZoneBits.MaskBoth ? new Vector4(0.22f, 0.22f, 0.24f, 1f)
                                                                            : new Vector4(0.62f, 0.45f, 0.20f, 1f));
            if (ImGui.SmallButton(UiMaskCombine[mode] + "##mc" + title))
            {
                set(ZoneBits.WithMaskMode(bits, (mode + 1) % 4));
                _dirty = true;
            }
            ImGui.PopStyleColor();
            if (ImGui.IsItemHovered())
            {
                string Row(int m, string text) => (m == mode ? "\u25b8 " : "   ") + text;
                ImGui.SetTooltip("How the ticked masks combine for this effect. Click to change.\n\n" +
                                 Row(0, "both      inside all of them") + "\n" +
                                 Row(1, "either    inside any of them") + "\n" +
                                 Row(2, "only one  where just one covers; overlaps cancel") + "\n" +
                                 Row(3, "minus     inside the first letter, outside the others"));
            }
            ImGui.SameLine(0f, 2f);
        }
    }

    private static readonly string[] UiMaskCombine = { "both", "either", "only one", "minus" };

    private GroupScope GroupEn(string title, bool active, bool enabled, Action<bool> setEnabled, bool open = false,
                              Func<int>? zoneGet = null, Action<int>? zoneSet = null, bool maskOnly = false)
    {
        if (_filter != FilterMode.None && !MatchesFilter(title))
            return new GroupScope(false, null, default);

        var card = Theme.BeginCard(title);
        bool dirtyBefore = _dirty;
        _dirty = false;
        bool pinned = Plugin.Config.Pinned.Contains(title);
        var flags = ((open || _filter != FilterMode.None) ? ImGuiTreeNodeFlags.DefaultOpen : ImGuiTreeNodeFlags.None)
                    | ImGuiTreeNodeFlags.AllowItemOverlap;
        string label = (pinned ? "\u2605 " : "") + title;
        bool show;
        using (ImRaii.PushColor(ImGuiCol.Header, new Vector4(0f)))
        using (ImRaii.PushColor(ImGuiCol.Text, active ? Theme.S.OnSurface : Theme.A(Theme.S.OnSurface, 0.82f)))
            show = ImGui.CollapsingHeader(label + "###" + title, flags);
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
        {
            if (pinned) Plugin.Config.Pinned.Remove(title); else Plugin.Config.Pinned.Add(title);
            _dirty = true;
        }
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(pinned ? "Right-click: unpin from Favorites" : "Right-click: pin to Favorites");
        var hmin = ImGui.GetItemRectMin();
        float hh = ImGui.GetItemRectSize().Y;
        if (active)
        {
            float tx = hmin.X + ImGui.GetTreeNodeToLabelSpacing() + ImGui.CalcTextSize(label).X + 8f;
            ImGui.GetWindowDrawList().AddCircleFilled(new Vector2(tx, hmin.Y + hh * 0.5f), 3.5f, Theme.U(Theme.S.Primary));
        }
        float rightW = 36f + (zoneGet != null && zoneSet != null ? ZoneTogglesWidth(maskOnly, zoneGet()) : 0f);
        ImGui.SameLine();
        ImGui.SetCursorPosX(Math.Max(ImGui.GetCursorPosX(), ImGui.GetWindowContentRegionMax().X - rightW));
        if (zoneGet != null && zoneSet != null)
        {
            if (maskOnly) MaskToggles(title, zoneGet, zoneSet);
            else ZoneToggles(title, zoneGet, zoneSet);
        }
        var e = enabled;
        bool switched = Theme.Switch("##en" + title, ref e, "Turn this group on or off. Touching any of its settings turns it on.");
        if (switched) setEnabled(e);
        return new GroupScope(show, show ? (IDisposable?)ImRaii.PushId(title) : null, card,
                              this, dirtyBefore || switched, !enabled && !switched ? () => setEnabled(true) : null);
    }

    private int _maskSel;

    private static readonly string[] UiMaskMode =
        { "Off", "Ellipse", "Linear gradient", "Depth band", "Rectangle", "Ring",
          "Brightness range", "Colour range", "Subject (depth)", "Polygon", "Star",
          "Wedge (cone of light)", "Stripes", "Cross", "Subject edge", "Saturation range", "Noise patches" };
    private static readonly string[] UiMaskEdge = { "Across the edge", "Inward (nothing past the edge)", "Outward (the whole inside)" };
    private static readonly string[] UiMaskDepthLimit = { "Anywhere", "Only on the subject", "Only behind the subject" };
    private static readonly string[] UiMaskMirror = { "No copy", "Mirrored left-right", "Mirrored top-bottom", "Both (four copies)" };
    private static readonly string[] UiMaskShapes = UiMaskMode[1..];
    private static readonly (string Label, PluginConfig.MaskPreset Kind, string Tip)[] UiMaskPresets =
    {
        ("Face", PluginConfig.MaskPreset.Face, "An ellipse the size of a head, in the upper third. Drag it onto the face."),
        ("Diamond", PluginConfig.MaskPreset.Diamond, "A square turned 45 degrees \u2014 the panel shape of a layout."),
        ("Left half", PluginConfig.MaskPreset.LeftHalf, "A soft divide down the middle, covering the left."),
        ("Top half", PluginConfig.MaskPreset.TopHalf, "A soft divide across the middle, covering the top."),
        ("Subject", PluginConfig.MaskPreset.Subject, "The character, by depth \u2014 the same line the backdrop and the cutout use.\nNothing to place: it follows the pose."),
        ("Highlights", PluginConfig.MaskPreset.Highlights, "The bright parts of the shot, whatever shape they are."),
        ("Shadows", PluginConfig.MaskPreset.Shadows, "The dark parts of the shot."),
        ("Skin tones", PluginConfig.MaskPreset.SkinTones, "Everything near the hue of skin, ignoring greys. Check it with\nShow \u2014 warm wood and gold will be caught too."),
        ("Hexagon", PluginConfig.MaskPreset.Hexagon, "A six-sided panel. Sides go from a triangle to twelve."),
        ("Star", PluginConfig.MaskPreset.Star, "A five-pointed star, point up. Points and how deep the notches go are yours."),
        ("Light cone", PluginConfig.MaskPreset.LightCone, "A wedge opening from above the top-left corner: light through a window.\nAim a glow, a brighter grade or a warm tint at it."),
        ("Stripes", PluginConfig.MaskPreset.Stripes, "Slanted bands across the frame: blinds, bars, a halftone of light and shade."),
        ("Cross", PluginConfig.MaskPreset.Cross, "Two bars crossing. Lengthen the upright for a Latin cross."),
        ("Subject edge", PluginConfig.MaskPreset.SubjectEdge, "A band along the character\u2019s silhouette \u2014 outside it for a halo,\ninside it for a rim. Follows the pose; nothing to place."),
        ("Vivid colours", PluginConfig.MaskPreset.Vivid, "Everything strongly coloured, whatever the hue. Aimed at a desaturate and\ninverted, it keeps the colour only where there was a lot of it."),
        ("Patches", PluginConfig.MaskPreset.Patches, "Soft organic patches of noise \u2014 dappled light, uneven wear, mist."),
    };

    private void DrawMasksGroup(PluginConfig cfg)
    {
        if (_filter != FilterMode.None && !MatchesFilter("Masks")) return;
        if (!ImGui.CollapsingHeader("Masks###Masks")) return;

        ImGui.Indent(10f);
        ImGui.TextDisabled("Shapes an effect can be limited to, panels for a layout, and places with\nsettings of their own. Up to eight, A to H. Press a mask\u2019s letter on any\neffect\u2019s header to aim that effect at it.");

        int inUse = 0, firstInUse = -1;
        for (int k = 0; k < PluginConfig.MaskCount; k++)
        {
            if (cfg.MaskMode(k) == 0) continue;
            if (firstInUse < 0) firstInUse = k;
            inUse++;
            DrawMaskRow(cfg, k);
        }
        if (inUse == 0) ImGui.TextDisabled("No masks yet.");
        if (cfg.MaskMode(Math.Clamp(_maskSel, 0, PluginConfig.MaskCount - 1)) == 0 && firstInUse >= 0) _maskSel = firstInUse;

        int free = cfg.FirstFreeMask();
        using (ImRaii.Disabled(free < 0))
        {
            if (ImGui.Button(free < 0 ? "All eight masks are in use###mnew" : $"+ New mask ({PluginConfig.MaskLetter(free)})###mnew", new Vector2(210f, 0)))
                ImGui.OpenPopup("##masknew");
        }
        if (ImGui.BeginPopup("##masknew"))
        {
            ImGui.TextDisabled("Start from");
            if (ImGui.Selectable("Ellipse##mnplain")) NewMask(cfg, free, null, "an ellipse");
            if (ImGui.Selectable("Rectangle##mnrect")) NewMask(cfg, free, null, "a rectangle", mode: 4);
            ImGui.Separator();
            foreach (var (qLabel, qKind, qTip) in UiMaskPresets)
            {
                if (ImGui.Selectable(qLabel + "##mn" + qLabel)) NewMask(cfg, free, qKind, qLabel.ToLowerInvariant());
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(qTip);
            }
            ImGui.EndPopup();
        }
        ImGui.SameLine();
        if (ImGui.Button("Templates…###mtpl", new Vector2(110f, 0))) ImGui.OpenPopup("##masktpl");
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Ready-made layouts of several masks working together: panels, light, grading.\n" +
            "They set up masks, frames and the masks’ own settings only, never the rest of\n" +
            "the look. Replaces all eight masks; Undo brings yours back.");
        if (ImGui.BeginPopup("##masktpl"))
        {
            string group = "";
            foreach (var info in MaskTemplates.All)
            {
                if (info.Group != group)
                {
                    if (group.Length > 0) ImGui.Separator();
                    group = info.Group;
                    ImGui.TextDisabled(group);
                }
                if (ImGui.Selectable(info.Name + "##tpl" + info.Kind))
                {
                    PushUndo(cfg);
                    MaskTemplates.Apply(cfg, info.Kind);
                    _maskSel = 0;
                    _regionEdit = 0;
                    _status = $"Masks set up as {info.Name}. Place them on the shot; Undo brings your masks back.";
                    _dirty = true;
                }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(info.Tip);
            }
            ImGui.EndPopup();
        }

        int m = Math.Clamp(_maskSel, 0, PluginConfig.MaskCount - 1);
        if (cfg.MaskMode(m) != 0)
        {
            ImGui.Spacing();
            ImGui.Separator();
            DrawMaskEditor(cfg, m);
        }

        ImGui.Spacing();
        ImGui.Separator();
        if (ImGui.TreeNode("Overlapping own settings###mOverlap"))
        {
            DrawRegionStacking(cfg);
            ImGui.TreePop();
        }
        if (ImGui.TreeNode((cfg.AnyMaskFrame() ? "Frames (on)" : "Frames") + "###mFrames"))
        {
            DrawFramesShared(cfg);
            ImGui.TreePop();
        }
        ImGui.TextDisabled("A transparent PNG can keep just the inside of chosen masks \u2014 Export tab.");

        ImGui.Unindent(10f);
    }

    private void NewMask(PluginConfig cfg, int slot, PluginConfig.MaskPreset? preset, string what, int mode = 1)
    {
        if (slot < 0) return;
        cfg.ClearMask(slot);
        if (preset is { } kind) cfg.ApplyMaskPreset(slot, kind);
        else cfg.SetMaskMode(slot, mode);
        _maskSel = slot;
        _status = $"Mask {PluginConfig.MaskLetter(slot)} is {what}. Press {PluginConfig.MaskLetter(slot)} on an effect\u2019s header to aim it there.";
        _dirty = true;
    }

    private void DrawMaskRow(PluginConfig cfg, int k)
    {
        char letter = PluginConfig.MaskLetter(k);
        using var id = ImRaii.PushId("maskrow" + k);
        int mode = cfg.MaskMode(k);
        bool sel = _maskSel == k;

        var (cr, cg, cb) = cfg.MaskOutColor(k);
        ImGui.ColorButton("##chip", new Vector4(cr, cg, cb, 1f), ImGuiColorEditFlags.NoTooltip, new Vector2(10f, 20f));
        ImGui.SameLine(0f, 4f);
        ImGui.PushStyleColor(ImGuiCol.Button, sel ? new Vector4(0.30f, 0.62f, 0.34f, 1f) : new Vector4(0.22f, 0.22f, 0.24f, 1f));
        if (ImGui.Button($"{letter}   {UiMaskMode[Math.Clamp(mode, 0, UiMaskMode.Length - 1)]}###sel", new Vector2(170f, 0)))
        {
            _maskSel = k;
            if (cfg.DebugShowMask) { cfg.MaskShowWhich = k + 1; _dirty = true; }
        }
        ImGui.PopStyleColor();

        ImGui.SameLine();
        var tags = new List<string>(4);
        if (cfg.MaskFrame(k)) tags.Add("frame");
        if (cfg.MaskInvert(k)) tags.Add("inverted");
        int own = MaskRegions.Count(cfg.MaskOverrides(k));
        if (own > 0) tags.Add(own + " own");
        int users = cfg.MaskSubscribers(k);
        tags.Add(users == 0 ? "not used yet" : "used by " + users);
        ImGui.TextDisabled(string.Join(" \u00b7 ", tags));

        ImGui.SameLine();
        float right = ImGui.GetContentRegionMax().X - 196f;
        if (right > ImGui.GetCursorPosX()) ImGui.SetCursorPosX(right);
        bool showing = cfg.DebugShowMask && cfg.MaskShowWhich == k + 1;
        if (ImGui.SmallButton(showing ? "hide" : "show"))
        {
            cfg.DebugShowMask = !showing;
            cfg.MaskShowWhich = k + 1;
            if (!showing) { cfg.DebugShowGate = false; cfg.DebugShowDepth = false; cfg.DebugShowClipping = false; cfg.DebugShowMatte = false; cfg.DebugShowBlur = false; }
            _dirty = true;
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Paint what this mask covers, green over a dimmed frame.");
        ImGui.SameLine(0f, 2f);
        using (ImRaii.Disabled(!PluginConfig.MaskPlaceable(mode)))
        {
            bool placing = cfg.PlacingMask == k + 1;
            if (ImGui.SmallButton(placing ? "placing" : "place"))
            {
                cfg.PlacingMask = placing ? 0 : k + 1;
                _maskSel = k;
                _dirty = true;
            }
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(PluginConfig.MaskPlaceable(mode)
            ? "Drag it onto the shot. The mouse belongs to the mask until Escape."
            : "Chosen by brightness, colour or depth \u2014 nothing on screen to drag.");
        ImGui.SameLine(0f, 2f);
        bool linked = cfg.MaskLinked(k);
        if (linked) ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.62f, 0.45f, 0.20f, 1f));
        if (ImGui.SmallButton(linked ? "linked" : "link")) { cfg.SetMaskLinked(k, !linked); _dirty = true; }
        if (linked) ImGui.PopStyleColor();
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Linked masks are placed together: place any of them and the whole group moves,\n" +
            "turns and resizes about its centre \u2014 for a layout made of several masks, like a cross.");
        ImGui.SameLine(0f, 2f);
        if (ImGui.SmallButton("delete")) ImGui.OpenPopup("##maskdel");
        if (ImGui.BeginPopup("##maskdel"))
        {
            ImGui.TextUnformatted($"Delete mask {letter}?");
            ImGui.TextDisabled("Its shape, frame and own settings go, and everything aimed at it\nstops being limited to it. Undo brings it back.");
            if (ImGui.Button("Delete##maskdelyes"))
            {
                if (_regionEdit == k + 1) _regionEdit = 0;
                cfg.ClearMask(k);
                _status = $"Mask {letter} deleted.";
                _dirty = true;
                ImGui.CloseCurrentPopup();
            }
            ImGui.SameLine();
            if (ImGui.Button("Keep it##maskdelno")) ImGui.CloseCurrentPopup();
            ImGui.EndPopup();
        }
    }

    private void DrawMaskEditor(PluginConfig cfg, int m)
    {
        char letter = PluginConfig.MaskLetter(m);
        int md = cfg.MaskMode(m);
        ImGui.TextColored(AccentCol, $"Mask {letter}");
        if (cfg.DebugShowMask)
        {
            ImGui.SameLine();
            ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f),
                $"showing {PluginConfig.MaskLetter(Math.Clamp(cfg.MaskShowWhich, 1, PluginConfig.MaskCount) - 1)} \u2014 hide to see the shot");
        }

        ImGui.SetNextItemOpen(true, ImGuiCond.Once);
        if (ImGui.TreeNode("Shape###mshape" + letter))
        {
            Combo("Shape", "##maskmode" + letter, UiMaskShapes, Math.Clamp(md - 1, 0, UiMaskShapes.Length - 1), v =>
            {
                cfg.SetMaskMode(m, v + 1);
                if (!PluginConfig.MaskPlaceable(v + 1) && cfg.PlacingMask == m + 1) cfg.PlacingMask = 0;
            });
            ImGui.TextDisabled("Reshape as:");
            for (int q = 0; q < UiMaskPresets.Length; q++)
            {
                if (q > 0 && q % 4 == 0) ImGui.TextDisabled("      ");
                ImGui.SameLine(0f, 4f);
                var (qLabel, qKind, qTip) = UiMaskPresets[q];
                if (ImGui.SmallButton(qLabel + "##mq" + letter + q))
                {
                    cfg.ApplyMaskPreset(m, qKind);
                    if (!PluginConfig.MaskPlaceable(cfg.MaskMode(m)) && cfg.PlacingMask == m + 1) cfg.PlacingMask = 0;
                    _dirty = true;
                }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(qTip);
            }
            md = cfg.MaskMode(m);
            if (!_live.Enabled && PluginConfig.MaskPlaceable(md))
                ImGui.TextDisabled("Turn live preview on to place it on the shot.");
            DrawMaskShapeKnobs(cfg, m, md, letter);
            ImGui.TreePop();
        }

        if (ImGui.TreeNode((cfg.MaskFrame(m) ? "Frame (on)" : "Frame") + "###mframe" + letter))
        {
            bool fr = cfg.MaskFrame(m);
            if (ImGui.Checkbox("Use as a frame##mkf" + letter, ref fr)) { cfg.SetMaskFrame(m, fr); _dirty = true; }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                "Turns the mask into a window onto the picture. Outside every frame the\n" +
                "image is replaced by the fill (Frames, below), and the subject can break out.\n\n" +
                "Frames add together where plain masks narrow: two panels are two windows,\nand a pixel in either one is a pixel you can see.");
            if (fr)
            {
                if (PluginConfig.MaskHasEdge(md))
                {
                    cfg.SetMaskOutline(m, Knob("Outline##mko" + letter, cfg.MaskOutline(m), 0f, 0.03f, 0.004f,
                        "A line exactly on the edge of the frame, in frame heights. 0 for none.\nIt sits behind a subject breaking out, the way a hand reaches over it.", "%.4f"));
                    var (orr, og, ob) = cfg.MaskOutColor(m);
                    var oc = ColorPick("Outline colour##mkoc" + letter, new Vector3(orr, og, ob), MaskOutlineDefault(m));
                    cfg.SetMaskOutColor(m, oc.X, oc.Y, oc.Z);
                    cfg.SetMaskOutGlow(m, Knob("Glow##mkg" + letter, cfg.MaskOutGlow(m), 0f, 1f, 0f,
                        "The outline colour falling away either side of the line: a neon edge.\nWorks with no outline at all, as a soft glow along the frame."));
                    cfg.SetMaskShadow(m, Knob("Drop shadow##mksh" + letter, cfg.MaskShadow(m), 0f, 1f, 0f,
                        "A shadow down and to the right of the frame, over the fill, so the panel\nreads as lying on the page rather than cut out of it."));
                }
                else ImGui.TextDisabled("A selection by brightness, colour or depth has no edge to outline.");
                if (cfg.MaskFeather(m) > 0.03f)
                    ImGui.TextDisabled("A frame usually wants a hard edge \u2014 lower Feather for a clean panel.");
            }
            ImGui.TreePop();
        }

        int own = MaskRegions.Count(cfg.MaskOverrides(m));
        if (ImGui.TreeNode((own > 0 ? $"Own settings ({own})" : "Own settings") + "###mown" + letter))
        {
            DrawMaskOwnSettings(cfg, m, letter);
            ImGui.TreePop();
        }

        var users = cfg.MaskUsers(m);
        if (ImGui.TreeNode($"Used by ({users.Count})###musers{letter}"))
        {
            if (users.Count == 0)
                ImGui.TextDisabled($"Nothing yet \u2014 press {letter} on an effect\u2019s header, beside F / C / B.");
            foreach (var u in users)
            {
                if (ImGui.SmallButton("x##mu" + letter + u)) { cfg.RemoveMaskUser(m, u); _dirty = true; }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip("Stop limiting this to the mask.");
                ImGui.SameLine();
                ImGui.TextUnformatted(MaskUserLabel(u));
            }
            ImGui.TreePop();
        }
    }

    private static string MaskUserLabel(string name) => name switch
    {
        nameof(PluginConfig.ExportCutoutMasks) => "Transparent export",
        nameof(PluginConfig.ExportExcludeMasks) => "Removed from transparent export",
        "ZoneGrade" => "Grade",
        "ZoneCb" => "Color balance",
        "ZoneTeal" => "Teal & orange",
        "ZoneSplitTone" => "Split tone",
        "ZoneGradMap" => "Gradient map",
        "ZoneBgFill" => "Solid backdrop",
        "ZoneBackdrop" => "Background style",
        "ZoneBgPush" => "Background push",
        "ZoneBgBlur" => "Background blur",
        "ZoneFinal" => "Final grade",
        "ZoneNear" or "ZoneNearSoft" => "Foreground split",
        _ when name.StartsWith("ElemFollow", StringComparison.Ordinal) && int.TryParse(name.AsSpan(10), out int fslot) => $"Element layer {fslot + 1} (follows it)",
        _ when name.StartsWith("Elem", StringComparison.Ordinal) && int.TryParse(name.AsSpan(4), out int slot) => $"Element layer {slot + 1}",
        _ when name.StartsWith("Zone", StringComparison.Ordinal) => MaskRegions.Label(name.Substring(4)),
        _ => name,
    };

    private const float ShapeMax = 6f;

    private const ImGuiSliderFlags LogSlider = ImGuiSliderFlags.Logarithmic;

    private void DrawMaskShapeKnobs(PluginConfig cfg, int m, int md, char letter)
    {
        void Centre(string what, float defY, float lo = -1f, float hi = 2f)
        {
            cfg.SetMaskCx(m, Knob(what + " X##mk" + letter, cfg.MaskCx(m), lo, hi, 0.5f, "Across the frame. 0 = left edge, 1 = right.", "%.3f"));
            cfg.SetMaskCy(m, Knob(what + " Y##mk" + letter, cfg.MaskCy(m), lo, hi, defY, "Down the frame. 0 = top, 1 = bottom.", "%.3f"));
        }
        void Rotation(string tip) => cfg.SetMaskAngle(m, Knob("Rotation##mk" + letter, cfg.MaskAngle(m), -3.15f, 3.15f, 0f, tip));
        void Squash(string label, string tip)
        {
            float shown = Math.Clamp(cfg.MaskEllipse(m), 0.05f, 12f);
            float v = Knob(label + "##mkq" + letter, shown, 0.05f, 12f, 1f, tip, "%.2f", LogSlider);
            if (v != shown) cfg.SetMaskEllipse(m, v);
        }
        void Sides(string label, float def, string tip)
        {
            float shown = MaskGeometry.Sides(cfg.MaskSides(m));
            float v = MathF.Round(Knob(label + "##mkn" + letter, shown, 3f, 12f, def, tip, "%.0f"));
            if (v != shown) cfg.SetMaskSides(m, v);
        }
        void Detail(string label, float lo, float hi, float def, string tip)
        {
            float shown = Math.Clamp(MaskGeometry.Detail(cfg.MaskDetail(m)), lo, hi);
            float v = Knob(label + "##mkd" + letter, shown, lo, hi, def, tip, "%.3f");
            if (v != shown) cfg.SetMaskDetail(m, v);
        }
        void Round() => cfg.SetMaskRound(m, Knob("Corner round##mkr" + letter, cfg.MaskRound(m), 0f, 1f, 0f, "Rounds the corners. The sides stay where they are."));

        switch (md)
        {
            case 1:
                cfg.SetMaskCx(m, Knob("Centre X##mk" + letter, cfg.MaskCx(m), -1f, 2f, 0.5f, "Across the frame. 0 = left edge, 1 = right.\nPast either is off-frame, which is how a big shape reaches in from outside.", "%.3f"));
                cfg.SetMaskCy(m, Knob("Centre Y##mk" + letter, cfg.MaskCy(m), -1f, 2f, 0.45f, "Down the frame. 0 = top, 1 = bottom.", "%.3f"));
                cfg.SetMaskSize(m, Knob("Radius##mk" + letter, cfg.MaskSize(m), 0.01f, ShapeMax, 0.25f, "Measured in frame HEIGHTS, so the mask keeps its size and its shape\nwhen the export aspect changes. The frame is 0.5 tall in these units.", "%.3f", LogSlider));
                cfg.SetMaskEllipse(m, Knob("Squash##mk" + letter, cfg.MaskEllipse(m), 0.05f, 12f, 1.2f, "Height against width. Above 1 is taller than wide \u2014 a head.\nBelow 1 is wider than tall \u2014 a band across the body.", "%.2f", LogSlider));
                cfg.SetMaskAngle(m, Knob("Rotation##mk" + letter, cfg.MaskAngle(m), -3.15f, 3.15f, 0f, "Turns the ellipse. Does nothing while Squash is exactly 1, because\na circle has no orientation to turn."));
                break;
            case 2:
                cfg.SetMaskCx(m, Knob("Edge X##mk" + letter, cfg.MaskCx(m), -1f, 2f, 0.5f, "A point the dividing line passes through.", "%.3f"));
                cfg.SetMaskCy(m, Knob("Edge Y##mk" + letter, cfg.MaskCy(m), -1f, 2f, 0.5f, "A point the dividing line passes through.", "%.3f"));
                cfg.SetMaskAngle(m, Knob("Direction##mk" + letter, cfg.MaskAngle(m), -3.15f, 3.15f, 0f, "Turns the divide. The short arrow drawn on screen points INTO the covered\nside, so follow the arrow rather than guessing; 0 covers the left of a\nvertical divide."));
                break;
            case 3:
                cfg.SetMaskCy(m, Knob("Centre depth##mk" + letter, cfg.MaskCy(m), 0f, 1f, 0.5f, "The distance the band sits at. Turn on Raw depth (Background tab)\nto read off where things in this scene actually are.", "%.3f"));
                cfg.SetMaskSize(m, Knob("Band width##mk" + letter, cfg.MaskSize(m), 0.005f, 0.5f, 0.25f, "How much distance either side of the centre the band reaches.", "%.3f"));
                if (!_live.DepthAvailable)
                    ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f), "No depth yet \u2014 this mask covers everything until there is.");
                break;
            case 4:
                cfg.SetMaskCx(m, Knob("Centre X##mk" + letter, cfg.MaskCx(m), -1f, 2f, 0.5f, "Across the frame. 0 = left edge, 1 = right. Past either is off-frame.", "%.3f"));
                cfg.SetMaskCy(m, Knob("Centre Y##mk" + letter, cfg.MaskCy(m), -1f, 2f, 0.5f, "Down the frame. 0 = top, 1 = bottom.", "%.3f"));
                cfg.SetMaskSize(m, Knob("Half-width##mk" + letter, cfg.MaskSize(m), 0.01f, ShapeMax, 0.26f, "Half the width, in frame HEIGHTS, so it keeps its shape when the export aspect changes.", "%.3f", LogSlider));
                cfg.SetMaskEllipse(m, Knob("Height ratio##mk" + letter, cfg.MaskEllipse(m), 0.02f, 12f, 1f, "Height against width. 1 is a square, which turned 45 degrees is a diamond.\nFar from 1 is a bar: a long thin one turned sideways is a letterbox.", "%.2f", LogSlider));
                cfg.SetMaskAngle(m, Knob("Rotation##mk" + letter, cfg.MaskAngle(m), -3.15f, 3.15f, 0f, "Turns the rectangle. 0.785 is 45 degrees."));
                Round();
                if (ImGui.SmallButton("Make it a diamond##mkd" + letter))
                { cfg.SetMaskEllipse(m, 1f); cfg.SetMaskAngle(m, (float)(Math.PI / 4.0)); _dirty = true; }
                break;
            case 5:
            {
                cfg.SetMaskCx(m, Knob("Centre X##mk" + letter, cfg.MaskCx(m), -1f, 2f, 0.5f, "Across the frame. 0 = left edge, 1 = right. Past either is off-frame.", "%.3f"));
                cfg.SetMaskCy(m, Knob("Centre Y##mk" + letter, cfg.MaskCy(m), -1f, 2f, 0.5f, "Down the frame. 0 = top, 1 = bottom.", "%.3f"));
                cfg.SetMaskSize(m, Knob("Outer radius##mk" + letter, cfg.MaskSize(m), 0.01f, ShapeMax, 0.30f, "The outside of the ring, in frame heights.", "%.3f", LogSlider));
                float shownInner = Math.Clamp(cfg.MaskEllipse(m), 0f, 0.95f);
                float inner = Knob("Inner size##mk" + letter, shownInner, 0f, 0.95f, 0.6f, "The hole, as a fraction of the outer radius. 0 fills it in.");
                if (inner != shownInner) cfg.SetMaskEllipse(m, inner);
                break;
            }
            case 6:
                cfg.SetMaskCy(m, Knob("Brightness##mk" + letter, cfg.MaskCy(m), 0f, 1f, 0.8f, "Which brightness this selects. High for highlights, low for shadows.\nRead from the shot before any grading, so it does not move as you grade.", "%.3f"));
                cfg.SetMaskSize(m, Knob("Range##mk" + letter, cfg.MaskSize(m), 0.01f, 0.5f, 0.2f, "How far either side of that brightness still counts.", "%.3f"));
                break;
            case 7:
            {
                float hue = cfg.MaskCx(m);
                var sw = HueSwatch(hue);
                ImGui.ColorButton("##huesw" + letter, new Vector4(sw.X, sw.Y, sw.Z, 1f), ImGuiColorEditFlags.NoTooltip, new Vector2(18f, 18f));
                ImGui.SameLine();
                ImGui.TextDisabled("the colour this selects");
                cfg.SetMaskCx(m, Knob("Hue##mk" + letter, hue, 0f, 1f, 0.055f, "Round the colour wheel. 0.05 is skin and warm wood, 0.33 green,\n0.6 sky blue, 0.9 magenta.", "%.3f"));
                cfg.SetMaskSize(m, Knob("Hue range##mk" + letter, cfg.MaskSize(m), 0.005f, 0.5f, 0.06f, "How far round the wheel still counts.", "%.3f"));
                float shownGreys = Math.Clamp(cfg.MaskEllipse(m), 0f, 1f);
                float greys = Knob("Ignore greys below##mk" + letter, shownGreys, 0f, 1f, 0.15f, "Grey has a hue only by rounding, so without a floor a colour selection\npicks up every shadow and highlight in the frame.");
                if (greys != shownGreys) cfg.SetMaskEllipse(m, greys);
                break;
            }
            case 8:
                ImGui.TextDisabled("The character, by depth: everything nearer than Start (depth) in the\nBackground tab \u2014 the line the backdrop and the cutout already use.");
                if (!_live.DepthAvailable)
                    ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f), "No depth yet \u2014 this mask covers everything until there is.");
                break;
            case 9:
                Centre("Centre", 0.5f);
                cfg.SetMaskSize(m, Knob("Radius##mk" + letter, cfg.MaskSize(m), 0.01f, ShapeMax, 0.24f, "To the corners, in frame heights.", "%.3f", LogSlider));
                Sides("Sides", 6f, "3 is a triangle standing on its base, 4 a square, 6 a hexagon.");
                Squash("Squash", "Height against width.");
                Rotation("Turns the polygon. A triangle turned by 3.14 points down.");
                Round();
                break;
            case 10:
                Centre("Centre", 0.45f);
                cfg.SetMaskSize(m, Knob("Radius##mk" + letter, cfg.MaskSize(m), 0.01f, ShapeMax, 0.24f, "To the tips of the points, in frame heights.", "%.3f", LogSlider));
                Sides("Points", 5f, "How many points.");
                Detail("Inner radius", 0.05f, 0.98f, 0.45f, "How deep the notches between the points go, as a fraction of the radius.\nLow is a spiky star, high is nearly a polygon.");
                Squash("Squash", "Height against width.");
                Rotation("Turns the star. One point starts straight up.");
                Round();
                break;
            case 11:
                Centre("Apex", 0f, -0.5f, 1.5f);
                cfg.SetMaskAngle(m, Knob("Direction##mk" + letter, cfg.MaskAngle(m), -3.15f, 3.15f, 1.0f, "Which way it opens. 0 is to the right, 1.57 straight down."));
                Detail("Opening", 0.01f, 1f, 0.10f, "How wide, as a fraction of a half turn either side: 0.1 is 18 degrees each way,\n0.5 a half plane. An apex off the frame with a narrow opening is a beam.");
                cfg.SetMaskSize(m, Knob("Reach##mk" + letter, cfg.MaskSize(m), 0.05f, 12f, 1.4f, "How far from the apex it ends, in frame heights. Past the frame is endless.", "%.3f", LogSlider));
                break;
            case 12:
                Centre("Through", 0.5f);
                cfg.SetMaskAngle(m, Knob("Direction##mk" + letter, cfg.MaskAngle(m), -3.15f, 3.15f, 0.35f, "The way ACROSS the bands. 0 gives vertical bands."));
                cfg.SetMaskSize(m, Knob("Spacing##mk" + letter, cfg.MaskSize(m), 0.005f, 4f, 0.12f, "From one band to the next, in frame heights.", "%.3f", LogSlider));
                Detail("Band width", 0.02f, 0.98f, 0.35f, "How much of each step is band.");
                break;
            case 13:
                Centre("Centre", 0.5f);
                cfg.SetMaskSize(m, Knob("Arm reach##mk" + letter, cfg.MaskSize(m), 0.01f, ShapeMax, 0.26f, "From the centre to the end of the crossbar, in frame heights.", "%.3f", LogSlider));
                Squash("Upright length", "The upright against the crossbar. Above 1 is a Latin cross.");
                Detail("Thickness", 0.02f, 1f, 0.5f, "How thick the bars are against their reach.");
                Rotation("Turns the cross. 0.785 is a saltire.");
                Round();
                break;
            case 14:
                ImGui.TextDisabled("Along the character\u2019s silhouette, by depth. Nothing to place: it follows the pose.");
                cfg.SetMaskSize(m, Knob("Width##mk" + letter, cfg.MaskSize(m), 0.001f, 1f, 0.015f, "How far from the silhouette it reaches, in frame heights.", "%.4f", LogSlider));
                Detail("Side", 0.02f, 1f, 0.5f, "Low keeps the outside, a halo round the figure. High keeps the inside, a rim\nalong it. The middle keeps both.");
                if (!_live.DepthAvailable)
                    ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f), "No depth yet \u2014 this mask covers everything until there is.");
                break;
            case 15:
                cfg.SetMaskCy(m, Knob("Saturation##mk" + letter, cfg.MaskCy(m), 0f, 1f, 0.75f, "Which saturation this selects. High for vivid colour, low for greys and\nwashed-out areas. Read from the shot before any grading.", "%.3f"));
                cfg.SetMaskSize(m, Knob("Range##mk" + letter, cfg.MaskSize(m), 0.01f, 0.5f, 0.25f, "How far either side of that saturation still counts.", "%.3f"));
                break;
            case 16:
                Centre("Offset", 0.5f, -1f, 2f);
                cfg.SetMaskSize(m, Knob("Patch size##mk" + letter, cfg.MaskSize(m), 0.01f, 4f, 0.18f, "Roughly how big one patch is, in frame heights.", "%.3f", LogSlider));
                Detail("Coverage", 0.02f, 0.98f, 0.5f, "How much of the frame the patches cover.");
                Squash("Stretch", "Stretches the patches: below 1 into streaks across, above 1 into columns.");
                Rotation("Turns the stretch.");
                break;
        }

        if (md == 14)
            cfg.SetMaskFeather(m, Knob("Feather##mk" + letter, cfg.MaskFeather(m), 0.001f, 0.5f, 0.02f,
                "How soft the band's outer edge is, up to half its width. Near zero is a crisp\nsticker outline; higher is a glow falling away from the figure.", "%.4f"));
        else
            cfg.SetMaskFeather(m, Knob("Feather##mk" + letter, cfg.MaskFeather(m), 0.001f, 3f, 0.08f, "How far the edge takes to fade out. A hard mask on a photograph reads as a\ncut-out, so this rarely wants to be near zero \u2014 unless it is a frame.", "%.4f", LogSlider));
        bool inv = cfg.MaskInvert(m);
        if (ImGui.Checkbox("Invert##mk" + letter, ref inv)) { cfg.SetMaskInvert(m, inv); _dirty = true; }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Everything except the shape. Combined with other masks (the button after the\nletters on an effect), inverting reaches the regions a shape alone cannot.");

        bool changed = cfg.MaskEdge(m) != 0 || cfg.MaskStrength(m) < 1f || cfg.MaskRough(m) > 0f
                       || cfg.MaskMirror(m) != 0 || cfg.MaskDepthLimit(m) != 0;
        if (ImGui.TreeNode((changed ? "Edge, strength, mirror (changed)" : "Edge, strength, mirror") + "###mopt" + letter))
        {
            if (md != 14)
            {
                Combo("Feather lies", "##mke" + letter, UiMaskEdge, Math.Clamp(cfg.MaskEdge(m), 0, 2), v => cfg.SetMaskEdge(m, v));
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                    "Across the edge fades half outside the shape and half inside, as masks always did.\n" +
                    "Inward keeps everything past the edge out: a panel that never leaks.\n" +
                    "Outward keeps the whole inside at full strength and fades beyond it.");
            }
            cfg.SetMaskStrength(m, Knob("Strength##mks" + letter, cfg.MaskStrength(m), 0f, 1f, 1f,
                "How much the mask lets through at its fullest. Half is an effect at half\nstrength inside the shape \u2014 without touching the effect itself."));
            if (PluginConfig.MaskPlaceable(md))
            {
                cfg.SetMaskRough(m, Knob("Rough edge##mkro" + letter, cfg.MaskRough(m), 0f, 0.1f, 0f,
                    "Tears the edge with noise, in frame heights: painted, burnt or torn paper\nrather than a clean cut. A little goes a long way.", "%.3f"));
                if (cfg.MaskRough(m) > 0f)
                    cfg.SetMaskRoughScale(m, Knob("Roughness scale##mkrs" + letter, cfg.MaskRoughScale(m), 1f, 40f, 8f,
                        "How fine the tearing is: low is broad waves, high a ragged fringe."));
                Combo("Mirror", "##mkmi" + letter, UiMaskMirror, Math.Clamp(cfg.MaskMirror(m), 0, 3), v => cfg.SetMaskMirror(m, v));
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                    "Adds copies reflected across the middle of the frame. One mask then makes a\n" +
                    "symmetrical layout \u2014 twin panels, matching beams \u2014 and moving it moves them all.");
            }
            Combo("Only on", "##mkdl" + letter, UiMaskDepthLimit, Math.Clamp(cfg.MaskDepthLimit(m), 0, 2), v => cfg.SetMaskDepthLimit(m, v));
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                "Keeps the mask to the character or to what is behind them, by the depth split \u2014\n" +
                "a shape that lights the figure but not the wall, without spending a second mask on it.");
            ImGui.TreePop();
        }
    }

    private void DrawFramesShared(PluginConfig cfg)
    {
        ImGui.TextDisabled("Masks used as panels: the picture shows through them, the rest is fill,\nand the subject can reach out over the edges.");
        if (ImGui.Button("Two diamond frames##fr2d", new Vector2(170f, 0)))
        {
            cfg.SetUpTwoDiamondFrames();
            _maskSel = 0;
            _status = "Masks A and B are now two diamond frames. Place them, then pose into them.";
            _dirty = true;
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Sets masks A and B up as two overlapping diamonds, each a window with its\n" +
            "own outline, on paper, with the subject breaking out over both.\n" +
            "Replaces whatever A and B held. Undo brings them back.");
        if (!cfg.AnyMaskFrame())
        {
            ImGui.TextDisabled("No mask is a frame yet \u2014 tick Use as a frame on one, under Frame.");
            return;
        }
        ImGui.SameLine();
        if (ImGui.Button("Remove frames##frclr", new Vector2(120f, 0))) { cfg.ClearMaskFrames(); _dirty = true; }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Masks stay as they are; they just stop being frames.");

        var fill = ColorPick("Fill", new Vector3(cfg.MaskFillR, cfg.MaskFillG, cfg.MaskFillB), new Vector3(0.97f, 0.96f, 0.94f));
        cfg.MaskFillR = fill.X; cfg.MaskFillG = fill.Y; cfg.MaskFillB = fill.Z;
        cfg.MaskFillA = Knob("Fill opacity##frfa", cfg.MaskFillA, 0f, 1f, 1f,
            "1 replaces everything outside the frames. Lower lets the scene show through,\nfor panels that are emphasised rather than cut out.");
        bool bo = cfg.MaskBreakOut;
        if (ImGui.Checkbox("Subject breaks out of the frames##frbo", ref bo)) { cfg.MaskBreakOut = bo; _dirty = true; }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "The character stays visible outside the frames too, in front of the fill and\n" +
            "the outline \u2014 a hand reaching over the edge of its own panel.\n\n" +
            "Uses the depth split, the same one the cutout uses.");
        if (bo && !_live.DepthAvailable)
            ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f), "No depth yet \u2014 breaking out needs it.");
        if (!bo)
        {
            bool under = cfg.MaskOutlineBehind;
            if (ImGui.Checkbox("Outlines behind the characters##frunder", ref under)) { cfg.MaskOutlineBehind = under; _dirty = true; }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                "The characters are cut at the frames, but inside them the outlines pass\n" +
                "behind the characters instead of across them.");
        }

        bool stacked = cfg.MaskFramesStacked;
        if (ImGui.Checkbox("Upper frames cover lower frames\u2019 outlines##frstack", ref stacked)) { cfg.MaskFramesStacked = stacked; _dirty = true; }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Frames lie on each other like cards: where a lower frame\u2019s outline passes\n" +
            "inside a frame above it, that part of the line is hidden.");
        var frameOrder = cfg.MaskFrameStack();
        if (stacked && frameOrder.Length >= 2)
        {
            ImGui.TextDisabled("Order, top first:");
            for (int r = frameOrder.Length - 1; r >= 0; r--)
            {
                int i = frameOrder[r];
                char fl = PluginConfig.MaskLetter(i);
                using (ImRaii.Disabled(r == frameOrder.Length - 1))
                    if (ImGui.SmallButton("up##frup" + fl)) { cfg.MoveMaskFrame(i, true); _dirty = true; }
                ImGui.SameLine(0f, 2f);
                using (ImRaii.Disabled(r == 0))
                    if (ImGui.SmallButton("down##frdn" + fl)) { cfg.MoveMaskFrame(i, false); _dirty = true; }
                ImGui.SameLine();
                var (fr, fg, fb) = cfg.MaskOutColor(i);
                ImGui.ColorButton("##frc" + fl, new Vector4(fr, fg, fb, 1f), ImGuiColorEditFlags.NoTooltip, new Vector2(10f, 16f));
                ImGui.SameLine(0f, 4f);
                ImGui.TextUnformatted($"Mask {fl}  {UiMaskMode[Math.Clamp(cfg.MaskMode(i), 0, UiMaskMode.Length - 1)]}");
            }
        }
    }

    private static readonly string[] UiRegionOverlap = { "Top one wins", "Combine their settings", "Cancel each other" };

    private void DrawRegionStacking(PluginConfig cfg)
    {
        var active = cfg.MaskRegionStack().Where(cfg.MaskRegionActive).ToArray();
        if (active.Length < 2)
        {
            ImGui.TextDisabled("This matters once two masks have settings of their own.");
            return;
        }

        Combo("Overlap", "##rgoverlap", UiRegionOverlap, Math.Clamp(cfg.MaskRegionOverlap, 0, 2), v => cfg.MaskRegionOverlap = v);
        ImGui.TextDisabled(cfg.MaskRegionOverlap switch
        {
            1 => "In the overlap both sets of settings apply together. Where both change the\nsame setting, the one higher in the order decides. Each overlap renders once more.",
            2 => "In the overlap neither applies, and the whole image shows through.",
            _ => "In the overlap only the one higher in the order applies.",
        });
        if (cfg.MaskRegionOverlap == 1 && active.Length > MaskRegions.MaxCombined)
            ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f),
                $"Combine handles up to {MaskRegions.MaxCombined} masks with own settings — with {active.Length}, the top one wins.");
        if (cfg.MaskRegionOverlap == 2) return;

        ImGui.TextDisabled("Order, top first:");
        for (int r = active.Length - 1; r >= 0; r--)
        {
            int i = active[r];
            char L = (char)('A' + i);
            using (ImRaii.Disabled(r == active.Length - 1))
                if (ImGui.SmallButton("up##rgup" + L)) { cfg.MoveMaskRegion(i, true); _dirty = true; }
            ImGui.SameLine(0f, 2f);
            using (ImRaii.Disabled(r == 0))
                if (ImGui.SmallButton("down##rgdn" + L)) { cfg.MoveMaskRegion(i, false); _dirty = true; }
            ImGui.SameLine();
            int n = MaskRegions.Count(cfg.MaskOverrides(i));
            ImGui.TextUnformatted($"Mask {L}  \u2014 {n} setting{(n == 1 ? "" : "s")} of its own");
        }
    }

    private static Vector3 MaskOutlineDefault(int m)
    {
        var (r, g, b) = PluginConfig.MaskOutlineDefault(m);
        return new Vector3(r, g, b);
    }

    private static Vector3 HueSwatch(float h)
    {
        h = h - (float)Math.Floor(h);
        float r = Math.Clamp(Math.Abs(h * 6f - 3f) - 1f, 0f, 1f);
        float g = Math.Clamp(2f - Math.Abs(h * 6f - 2f), 0f, 1f);
        float b = Math.Clamp(2f - Math.Abs(h * 6f - 4f), 0f, 1f);
        return new Vector3(r, g, b);
    }

    private int _regionEdit;
    private int _edMask = -1;
    private readonly MaskRegions.EditSession _regionSession = new();

    private PluginConfig BeginRegionEdit(PluginConfig cfg)
    {
        _edMask = -1;
        if (_regionEdit < 1 || _regionEdit > PluginConfig.MaskCount) { _regionEdit = 0; return cfg; }
        int m = _regionEdit - 1;
        if (cfg.MaskMode(m) == 0)
        {
            _regionEdit = 0;
            _status = $"Mask {(char)('A' + m)} is off, so editing is back on the whole image.";
            return cfg;
        }
        DrawRegionBanner(cfg, m);
        if (_regionEdit != m + 1) return cfg;
        _regionSession.Begin(cfg, cfg.MaskOverrides(m));
        _edMask = m;
        return _regionSession.Variant;
    }

    private void EndRegionEdit(PluginConfig cfg)
    {
        if (_edMask < 0) return;
        int m = _edMask;
        _edMask = -1;
        var next = _regionSession.End(cfg, cfg.MaskOverrides(m));
        if (next != null && !string.Equals(next, cfg.MaskOverrides(m), StringComparison.Ordinal))
        {
            cfg.SetMaskOverrides(m, next);
            _dirty = true;
        }
    }

    private void DrawRegionBanner(PluginConfig cfg, int m)
    {
        char L = (char)('A' + m);
        int n = MaskRegions.Count(cfg.MaskOverrides(m));
        ImGui.Separator();
        ImGui.TextColored(new Vector4(0.45f, 0.95f, 0.55f, 1f), $"\u25a0  Editing inside mask {L}");
        ImGui.SameLine();
        ImGui.TextDisabled(n == 0 ? "\u2014 nothing differs yet" : n == 1 ? "\u2014 1 setting differs" : $"\u2014 {n} settings differ");
        ImGui.TextDisabled("The controls below change the picture only inside this mask. Looks, masks,\ntext, elements, export, undo and saving still act on the whole image.");
        if (!cfg.MaskRegionOn(m) || cfg.MaskRegionMix(m) <= 0f)
            ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f), $"Mask {L}\u2019s own settings are switched off, so nothing changed here will show.");

        ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.30f, 0.62f, 0.34f, 1f));
        if (ImGui.Button("Back to whole image##rgback", new Vector2(170f, 0))) _regionEdit = 0;
        ImGui.PopStyleColor();
        ImGui.SameLine();
        bool showing = cfg.DebugShowMask && cfg.MaskShowWhich == m + 1;
        if (ImGui.Button((showing ? "Hide mask " : "Show mask ") + L + "##rgshow", new Vector2(110f, 0)))
        {
            cfg.DebugShowMask = !showing;
            cfg.MaskShowWhich = m + 1;
            if (!showing) { cfg.DebugShowGate = false; cfg.DebugShowDepth = false; cfg.DebugShowClipping = false; cfg.DebugShowMatte = false; cfg.DebugShowBlur = false; }
            _dirty = true;
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Where the mask reaches. While the mask view is on it is all you see,\nso hide it again to see what the settings inside do.");
        ImGui.SameLine();
        using (ImRaii.Disabled(n == 0))
            if (ImGui.Button($"Clear inside {L}##rgclr", new Vector2(110f, 0))) { cfg.SetMaskOverrides(m, ""); _dirty = true; }
        ImGui.Separator();
    }

    private void DrawMaskOwnSettings(PluginConfig cfg, int m, char letter)
    {
        var names = MaskRegions.Names(cfg.MaskOverrides(m));
        bool editing = _regionEdit == m + 1;
        if (names.Length == 0 && !editing)
            ImGui.TextDisabled("Inside this mask the picture can have its own settings \u2014 the same effects\nwith other values: a brighter face, a black and white panel, a warmer half.");

        if (editing) ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.30f, 0.62f, 0.34f, 1f));
        if (ImGui.Button(editing ? $"Editing inside {letter} \u2014 back to whole image##rgtog{letter}"
                                 : $"Edit inside {letter}\u2026##rgtog{letter}", new Vector2(300f, 0)))
        {
            _regionEdit = editing ? 0 : m + 1;
            _status = editing ? "Editing the whole image."
                              : $"Editing inside mask {letter}: every effect control now changes only what is inside it.";
        }
        if (editing) ImGui.PopStyleColor();
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Switches every effect control, in every tab, to act inside this mask only.\n" +
            "What you change becomes this mask\u2019s own settings; everything you leave\n" +
            "alone keeps following the whole image.\n\nA banner at the top of the window says which you are editing.");

        ImGui.TextDisabled("Quick:");
        void Q(string label, string tip, Action<PluginConfig> change)
        {
            ImGui.SameLine(0f, 4f);
            if (ImGui.SmallButton(label + "##rq" + letter)) EditInside(cfg, m, change);
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(tip);
        }
        Q("Brighter", "Half a stop brighter inside this mask. Press again for more.", c => c.Exposure = Math.Clamp(c.Exposure + 0.5f, -2f, 2f));
        Q("Darker", "Half a stop darker inside this mask.", c => c.Exposure = Math.Clamp(c.Exposure - 0.5f, -2f, 2f));
        Q("Black & white", "No colour inside this mask.", c => c.Saturation = -1f);
        Q("Warmer", "Warmer inside this mask. Press again for more.", c => c.Temperature = Math.Clamp(c.Temperature + 0.1f, -0.3f, 0.3f));
        Q("Cooler", "Cooler inside this mask.", c => c.Temperature = Math.Clamp(c.Temperature - 0.1f, -0.3f, 0.3f));

        if (names.Length == 0) return;

        bool on = cfg.MaskRegionOn(m);
        if (ImGui.Checkbox($"Show them##rgon{letter}", ref on)) { cfg.SetMaskRegionOn(m, on); _dirty = true; }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Off compares against the whole image without losing anything.");
        ImGui.SameLine();
        if (ImGui.SmallButton($"Clear##rgclr2{letter}")) SetOverridesNow(cfg, m, "");
        cfg.SetMaskRegionMix(m, Knob($"Strength##rgmix{letter}", cfg.MaskRegionMix(m), 0f, 1f, 1f,
            "How fully the mask\u2019s own settings replace the whole image inside it.\n1 is completely; lower blends the two."));
        if (ImGui.TreeNode((names.Length == 1 ? "1 setting differs" : names.Length + " settings differ") + "###rglist" + letter))
        {
            foreach (var n in names)
            {
                if (ImGui.SmallButton("x##rgx" + letter + n))
                    SetOverridesNow(cfg, m, MaskRegions.Remove(cfg.MaskOverrides(m), n));
                if (ImGui.IsItemHovered()) ImGui.SetTooltip("Stop differing: follow the whole image again.");
                ImGui.SameLine();
                ImGui.TextUnformatted(MaskRegions.Label(n));
            }
            ImGui.TreePop();
        }
        ImGui.TextDisabled("Each mask with its own settings renders the shot once more.");
    }

    private void EditInside(PluginConfig cfg, int m, Action<PluginConfig> change)
    {
        if (_edMask == m) { change(_regionSession.Variant); _dirty = true; return; }
        var s = new MaskRegions.EditSession();
        s.Begin(cfg, cfg.MaskOverrides(m));
        change(s.Variant);
        var next = s.End(cfg, cfg.MaskOverrides(m));
        if (next != null) { cfg.SetMaskOverrides(m, next); _dirty = true; }
    }

    private void SetOverridesNow(PluginConfig cfg, int m, string ov)
    {
        cfg.SetMaskOverrides(m, ov);
        if (_edMask == m) _regionSession.Begin(cfg, ov);
        _dirty = true;
    }

    private static readonly (System.Reflection.PropertyInfo Prop, string Label)[] EnSwitches =
        Array.ConvertAll(
            Array.FindAll(typeof(PluginConfig).GetProperties(),
                p => p.PropertyType == typeof(bool) && p.Name.StartsWith("En", StringComparison.Ordinal) && p.Name.Length >= 3),
            p => (p, EnLabel(p.Name)));

    private static List<(string Prop, string Label)> EnabledGroups(PluginConfig cfg)
    {
        var outp = new List<(string, string)>();
        foreach (var (p, label) in EnSwitches)
            if (p.GetValue(cfg) is bool b && b) outp.Add((p.Name, label));
        return outp;
    }

    private static string EnLabel(string prop) => prop switch
    {
        "EnRim" => "Rim & separation",
        "EnBgFill" => "Solid backdrop",
        "EnBgBlur" => "Background blur",
        "EnSubjectIso" => "Background push",
        "EnVhs" => "Analog",
        "EnHud" => "Magitek HUD",
        "EnEdge" => "Edge integration",
        "EnBeauty" => "Beauty softening",
        "EnSkin" => "Skin warmth",
        "EnSpot" => "Spotlight",
        "EnGobo" => "Gobo",
        "EnWet" => "Wet skin",
        "EnDof" => "Depth of field",
        "EnForegroundOn" => "Foreground layer",
        "EnFrame" => "Frame & corners",
        "EnText" => "Text markers",
        "EnElements" => "Elements",
        "EnColorBalance" => "Color balance",
        "EnTealOrange" => "Teal & orange",
        "EnSplitTone" => "Split tone",
        "EnGradMap" => "Gradient map",
        "EnBackdrop" => "Background style",
        "EnTiltShift" => "Tilt-shift",
        "EnFinalGrade" => "Final grade",
        "EnBacklight" => "Body backlight",
        "EnHalo" => "Backdrop halo",
        "EnShadow" => "Contact shadow",
        "EnGround" => "Ground shadow",
        _ => prop.Substring(2),
    };

    private enum FilterMode { None, Search, Favorites }
    private FilterMode _filter = FilterMode.None;
    private string _search = string.Empty;

    private bool MatchesFilter(string title) => _filter switch
    {
        FilterMode.Search => title.Contains(_search, StringComparison.OrdinalIgnoreCase),
        FilterMode.Favorites => Plugin.Config.Pinned.Contains(title),
        _ => true,
    };

    private void DrawAllBodies(PluginConfig cfg)
    {
        LookBody(cfg); CameraBody(cfg); LightBody(cfg); SubjectBody(cfg);
        BackgroundBody(cfg); FxBody(cfg); OverlaysBody(Plugin.Config);
    }

    private readonly struct GroupScope : IDisposable
    {
        public readonly bool Show;
        private readonly IDisposable? _id;
        private readonly Theme.CardScope _card;
        private readonly MainWindow? _owner;
        private readonly bool _dirtyBefore;
        private readonly Action? _turnOn;
        public GroupScope(bool show, IDisposable? id, Theme.CardScope card, MainWindow? owner = null, bool dirtyBefore = false, Action? turnOn = null)
        { Show = show; _id = id; _card = card; _owner = owner; _dirtyBefore = dirtyBefore; _turnOn = turnOn; }
        public void Dispose()
        {
            _id?.Dispose();
            _card.Dispose();
            if (_owner == null) return;
            if (_owner._dirty && _turnOn != null) _turnOn();
            _owner._dirty |= _dirtyBefore;
        }
    }

    private float ZoneTogglesWidth(bool maskOnly, int bits)
    {
        float bw = ImGui.CalcTextSize("F").X + 14f + 2f;
        int n = maskOnly ? 0 : 3;
        int ticked = 0;
        var cfg = Plugin.Config;
        for (int k = 0; k < PluginConfig.MaskCount; k++)
        {
            if (cfg.MaskMode(k) == 0) continue;
            n++;
            if ((bits & ZoneBits.MaskBit(k)) != 0) ticked++;
        }
        float w = n * bw + (maskOnly ? 0f : 8f);
        if (ticked >= 2) w += ImGui.CalcTextSize("only one").X + 16f;
        return w;
    }

    private Vector3 ColorPick(string label, Vector3 v, Vector3 def)
    {
        float lw = LabelColumn();
        var pos = ImGui.GetCursorScreenPos();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(Shown(label));
        ImGui.SameLine(0f, 0f);
        ImGui.SetCursorScreenPos(new Vector2(pos.X + lw, pos.Y));
        if (ImGui.ColorEdit3("##" + label, ref v, ImGuiColorEditFlags.NoInputs)) _dirty = true;
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right)) { v = def; _dirty = true; }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Right-click: reset to default");
        return v;
    }

    private void RequestSave()
    {
        _status = "Saving…";
        _live.RequestExport(Plugin.Config.OutputDirectory, result =>
            _status = result.StartsWith("error:") ? result : $"Saved: {result}");
    }

    private void MarkLookFileSeen()
    {
        _loadedFileAt = LookStore.WriteTimeOf(_lookSel);
        _loadedFileChanged = false;
    }

    private bool ReloadSelected(PluginConfig cfg)
    {
        if (_lookSel.Length == 0 || !_lookList.Contains(_lookSel)) return false;
        PushUndo(cfg);
        if (!LookStore.Load(_lookSel, cfg, LookStore.Part.All)) return false;
        _dirty = true;
        _loadedSnapshot = LookStore.Snap(cfg);
        _editedSinceLoad = false;
        MarkLookFileSeen();
        return true;
    }

    private void ScanLooksFolder(PluginConfig cfg)
    {
        long now = Environment.TickCount64;
        if (now < _looksScanAt) return;
        _looksScanAt = now + LooksScanMs;

        var stamp = LookStore.FolderStamp();
        if (stamp == _looksStamp) return;

        bool first = _looksStamp.Length == 0;
        _looksStamp = stamp;
        _lookList = LookStore.List();
        if (first) { MarkLookFileSeen(); return; }

        var at = LookStore.WriteTimeOf(_lookSel);
        if (_lookSel.Length == 0 || at == default || at <= _loadedFileAt) return;

        if (!_editedSinceLoad && !_dirty && !_savePending && _peekBackup.Length == 0)
        {
            if (ReloadSelected(cfg)) _status = $"‘{_lookSel}’ changed on disk — reloaded.";
        }
        else _loadedFileChanged = true;
    }

    private void LooksBody(PluginConfig cfg)
    {
        ScanLooksFolder(cfg);

        var cat = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (bn, bc, _) in LookStore.Builtins) cat[bn] = bc;
        var legacyCat = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (ln, lc, _) in LookStore.Legacy)
            if (!cat.ContainsKey(ln)) legacyCat[ln] = lc;

        bool usable = LookStore.IsNameUsable(_lookName, out var nameError);
        string trimmed = usable ? LookName.Clean(_lookName) : _lookName.Trim();
        bool exists = trimmed.Length > 0 && _lookList.Contains(trimmed);
        bool has = _lookSel.Length > 0 && _lookList.Contains(_lookSel);
        bool isBuiltin = has && cat.ContainsKey(_lookSel);

        if (has)
        {
            ImGui.TextDisabled("Loaded:");
            ImGui.SameLine();
            ImGui.TextColored(AccentCol, _lookSel);
            if (_editedSinceLoad) { ImGui.SameLine(); ImGui.TextDisabled("(edited)"); }

            using (ImRaii.Disabled(_dirty || _savePending))
                ImGui.Button("Hold to preview", new Vector2(120f, 0));
            bool holding = ImGui.IsItemActive() && !_dirty && !_savePending;
            if (holding && _peekBackup.Length == 0)
            {
                _peekBackup = LookStore.Capture(cfg);
                if (cfg.LoadFromBase) cfg.ResetLook();
                LookStore.Load(_lookSel, cfg, (LookStore.Part)_applyPart);
            }
            else if (!holding && _peekBackup.Length > 0)
            {
                LookStore.Apply(_peekBackup, cfg, LookStore.Part.All);
                _peekBackup = "";
            }
            if (ImGui.IsItemHovered() && _peekBackup.Length == 0) ImGui.SetTooltip(
                "Hold to see this look on the shot in front of you.\nRelease and it goes back. Nothing is saved either way.");

            if (_editedSinceLoad)
            {
                ImGui.SameLine();
                if (ImGui.Button("Revert##lookrevert", new Vector2(78f, 0)))
                {
                    if (LookStore.Load(_lookSel, cfg, LookStore.Part.All))
                    {
                        _dirty = true;
                        _loadedSnapshot = LookStore.Snap(cfg);
                        _editedSinceLoad = false;
                        MarkLookFileSeen();
                        _status = $"Reverted to the saved \u2018{_lookSel}\u2019.";
                    }
                    else _status = $"Could not re-read \u2018{_lookSel}\u2019.";
                }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                    "Throw away every change since this look was loaded.\nUndo still steps back from here.");
            }

            ImGui.SameLine();
            if (isBuiltin)
            {
                if (ImGui.Button("Reset##looksel", new Vector2(70f, 0)))
                {
                    LookStore.RegenerateBuiltin(_lookSel);
                    LookStore.Load(_lookSel, cfg);
                    _dirty = true;
                    _lookList = LookStore.List();
                    MarkLookFileSeen();
                    _status = $"Reset \u2018{_lookSel}\u2019 to its original.";
                }
                if (ImGui.IsItemHovered()) ImGui.SetTooltip("Put this built-in look back the way it shipped.");
            }
            else if (_confirmDelete == _lookSel)
            {
                if (ImGui.Button("Confirm delete##lookdel", new Vector2(126f, 0)))
                {
                    if (LookStore.Delete(_lookSel, out var delError))
                    {
                        _status = $"Deleted \u2018{_lookSel}\u2019.";
                        cfg.PinnedLooks.Remove(_lookSel);
                        _lookSel = ""; _confirmDelete = "";
                        MarkLookFileSeen();
                    }
                    else _status = delError;
                    _lookList = LookStore.List();
                }
                ImGui.SameLine();
                if (ImGui.Button("Keep##lookkeep", new Vector2(60f, 0))) _confirmDelete = "";
            }
            else if (ImGui.Button("Delete##looksel", new Vector2(70f, 0))) _confirmDelete = _lookSel;

            if (_loadedFileChanged)
            {
                ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f), "The file changed on disk.");
                ImGui.SameLine();
                if (ImGui.SmallButton("Reload it##lookdisk"))
                    _status = ReloadSelected(cfg)
                        ? $"Reloaded ‘{_lookSel}’ from disk."
                        : $"Could not re-read ‘{_lookSel}’.";
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                    "Something outside this panel wrote this look. Reloading takes what the file\n" +
                    "says now and drops the changes on screen. Undo brings them back.");
            }
        }
        else
        {
            ImGui.TextDisabled("Nothing loaded.");
            ImGui.TextDisabled("Click a look below to load it.");
        }

        if (_applyPart != 0)
        {
            ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f),
                $"Clicking a look loads only its {UiApplyPart[_applyPart].ToLowerInvariant()}.");
            ImGui.SameLine();
            if (ImGui.SmallButton("Load everything again##applyreset2")) _applyPart = 0;
        }
        if (cfg.LoadFromBase)
        {
            ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f), "Clicking a look clears everything else first.");
            ImGui.SameLine();
            if (ImGui.SmallButton("Stop clearing##basereset")) { cfg.LoadFromBase = false; _dirty = true; }
        }

        ImGui.Separator();

        if (ImGui.CollapsingHeader("Save, import, export"))
        {
            ImGui.Indent(10f);
            ImGui.PushItemWidth(-96f);
            ImGui.InputTextWithHint("##lookname", "Save current settings as\u2026", ref _lookName, 64);
            ImGui.PopItemWidth();
            ImGui.SameLine();
            using (ImRaii.Disabled(!usable))
                if (ImGui.Button(exists ? "Overwrite" : "Save", new Vector2(84f, 0)))
                {
                    var part = (LookStore.Part)_savePart;
                    if (LookStore.Save(_lookName, cfg, out var saveError, part))
                    {
                        if (part == LookStore.Part.All)
                        {
                            _loadedSnapshot = LookStore.Snap(cfg);
                            _editedSinceLoad = false;
                        }
                        _status = part == LookStore.Part.All
                            ? $"Saved \u2018{trimmed}\u2019."
                            : $"Saved the {UiApplyPart[_savePart]} of \u2018{trimmed}\u2019 \u2014 loading it leaves everything else alone.";
                        _lookList = LookStore.List();
                        _lookSel = trimmed;
                        MarkLookFileSeen();
                    }
                    else _status = saveError;
                }
            if (_lookName.Trim().Length > 0 && !usable)
                ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f), nameError);
            else if (exists)
                ImGui.TextDisabled($"\u2018{trimmed}\u2019 already exists \u2014 saving replaces it.");
            else if (usable && trimmed != _lookName.Trim())
                ImGui.TextDisabled($"Will be saved as \u2018{trimmed}\u2019.");

            if (ImGui.Button("Import\u2026", new Vector2(84f, 0)))
            {
                _dialogs.OpenFileDialog("Import a look, or an image with one embedded",
                    "Look or image{.json,.png}", (ok, path) =>
                    {
                        if (!ok || string.IsNullOrWhiteSpace(path)) return;
                        PushUndo(cfg);
                        string? beforeImport = cfg.LoadFromBase ? LookStore.Capture(cfg) : null;
                        if (cfg.LoadFromBase) cfg.ResetLook();
                        if (LookStore.LoadFromFile(path, cfg, (LookStore.Part)_applyPart, out var impErr))
                        {
                            SaveSoon();
                            _status = $"Imported from \u2018{Path.GetFileName(path)}\u2019. Save it to keep it.";
                        }
                        else
                        {
                            if (beforeImport != null) LookStore.Apply(beforeImport, cfg, LookStore.Part.All);
                            _status = impErr;
                        }
                    });
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                "Load a .json look, or a .png exported with its look inside it.\n" +
                "Applies the same slice as clicking a look does, so set that first.\n" +
                "Nothing is saved until you name it and press Save.");

            ImGui.SameLine();
            using (ImRaii.Disabled(!has))
                if (ImGui.Button("Export\u2026", new Vector2(84f, 0)))
                {
                    var picked = _lookSel;
                    _dialogs.SaveFileDialog("Export the selected look", ".json", picked, ".json",
                        (ok, path) =>
                        {
                            if (!ok || string.IsNullOrWhiteSpace(path)) return;
                            if (LookStore.SaveToFile(path, cfg, out var expErr))
                                _status = $"Exported to \u2018{Path.GetFileName(path)}\u2019.";
                            else _status = expErr;
                        });
                }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                "Write the current settings to a file you can send to someone.\n" +
                "Element-layer image paths are left out: they would not resolve\non another machine, and they name folders on this one.");
            ImGui.SameLine();
            if (ImGui.Button("Folder", new Vector2(84f, 0))) OpenFolder(LookStore.FolderPath);

            ImGui.Spacing();
            ImGui.TextDisabled("Clicking a look loads");
            ImGui.SameLine();
            ImGui.PushItemWidth(170f);
            if (ImGui.BeginCombo("##applypart", UiApplyPart[Math.Clamp(_applyPart, 0, UiApplyPart.Length - 1)]))
            {
                for (int k = 0; k < UiApplyPart.Length; k++)
                    if (ImGui.Selectable(UiApplyPart[k], _applyPart == k)) _applyPart = k;
                ImGui.EndCombo();
            }
            ImGui.PopItemWidth();
            if (_applyPart != 0)
            {
                ImGui.SameLine();
                if (ImGui.SmallButton("All##applyreset")) _applyPart = 0;
            }

            bool fromBase = cfg.LoadFromBase;
            if (ImGui.Checkbox("Clear everything else first", ref fromBase)) { cfg.LoadFromBase = fromBase; _dirty = true; }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(
                "Put every setting back to its default before the look is applied, so what\n" +
                "you get is the look and nothing inherited from the last one.\n\n" +
                "Changes nothing for a whole look, which already overwrites everything it\n" +
                "mentions. It is for the ones that mention less: a saved part, or a file\n" +
                "written before half these settings existed \u2014 those leave the rest as they\n" +
                "found it, which is how a look ends up being the look plus a leftover.\n\n" +
                "Element images and text captions are content, not settings, and survive it.");

            ImGui.TextDisabled("Pressing Save writes");
            ImGui.SameLine();
            ImGui.PushItemWidth(170f);
            if (ImGui.BeginCombo("##savepart", UiApplyPart[Math.Clamp(_savePart, 0, UiApplyPart.Length - 1)]))
            {
                for (int k = 0; k < UiApplyPart.Length; k++)
                    if (ImGui.Selectable(UiApplyPart[k], _savePart == k)) _savePart = k;
                ImGui.EndCombo();
            }
            ImGui.PopItemWidth();
            if (_savePart != 0)
            {
                ImGui.SameLine();
                if (ImGui.SmallButton("All##savereset")) _savePart = 0;
            }
            ImGui.TextDisabled("Saving one part is how a grade or a gobo setup becomes reusable on its\nown: the file holds fewer keys, so loading it leaves the rest alone.");
            ImGui.Unindent(10f);
        }

        if (ImGui.CollapsingHeader("New here? Start with this"))
        {
            ImGui.Indent(10f);
            ImGui.TextWrapped(
                "1.  Click a look below. That loads it, and the other tabs are then just " +
                "its settings for you to nudge.");
            ImGui.TextWrapped(
                "2.  Tick Live preview at the top. It is a still frame, not live video, so " +
                "set your pose and camera first and then preview.");
            ImGui.TextWrapped(
                "3.  Purple, black, or upside down? That is a capture quirk, not you. " +
                "Export tab, Capture fix-ups: untick Swap red/blue and Flip vertically. " +
                "Set once, kept forever.");
            ImGui.TextWrapped(
                "4.  Bypass at the top shows the same frame without effects, for a quick " +
                "before and after.");
            ImGui.TextWrapped(
                "5.  The F / C / B buttons on an effect choose what it touches: Foreground, " +
                "Character, Background. The green letters beside them limit it to a mask.");
            ImGui.Spacing();
            ImGui.TextWrapped(
                "The one control worth knowing early is Start (depth) in the Background tab. " +
                "It decides how far away counts as background. Set too far it selects nothing " +
                "and the backdrop never appears, which looks broken but is not \u2014 tick " +
                "Show what this covers beside it and lower the value until the wall behind " +
                "your subject turns magenta.");
            ImGui.Spacing();
            ImGui.TextWrapped(
                "The search box at the very top of the window searches every control in " +
                "every tab at once.");
            ImGui.Unindent(10f);
        }

        ImGui.PushItemWidth(-226f);
        var f = _lookFilter;
        if (ImGui.InputTextWithHint("##lookfilter", "Search looks\u2026", ref f, 64)) _lookFilter = f;
        ImGui.PopItemWidth();
        ImGui.SameLine();
        using (ImRaii.Disabled(_lookFilter.Length == 0))
            if (ImGui.Button("Clear", new Vector2(60f, 0))) { _lookFilter = ""; _confirmDelete = ""; }
        ImGui.SameLine();
        if (ImGui.Button("Reload", new Vector2(70f, 0)))
        {
            _looksStamp = LookStore.FolderStamp();
            _lookList = LookStore.List();
            _confirmDelete = "";
            if (_lookSel.Length > 0 && _lookList.Contains(_lookSel))
                _status = ReloadSelected(cfg)
                    ? $"Re-read the looks folder and reloaded \u2018{_lookSel}\u2019."
                    : $"Re-read the looks folder. \u2018{_lookSel}\u2019 could not be read.";
            else _status = $"Re-read the looks folder \u2014 {_lookList.Count} looks.";
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Read the looks folder again, and the loaded look with it, for looks written\n" +
            "or edited outside the game. It happens on its own within a second or so;\n" +
            "this is for not waiting. Undoable.");
        ImGui.SameLine();
        ImGui.TextDisabled($"{_lookList.Count}");
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Looks saved on this machine.\nRight-click any of them to pin it to the top.");

        bool Match(string n)
        {
            if (_lookFilter.Length == 0) return true;
            if (n.Contains(_lookFilter, StringComparison.OrdinalIgnoreCase)) return true;
            if (cat.TryGetValue(n, out var c1) && c1.Contains(_lookFilter, StringComparison.OrdinalIgnoreCase)) return true;
            return legacyCat.TryGetValue(n, out var c2) && c2.Contains(_lookFilter, StringComparison.OrdinalIgnoreCase);
        }

        void Row(string n)
        {
            bool pinned = cfg.PinnedLooks.Contains(n);
            if (ImGui.Selectable((pinned ? "\u2605 " : "") + n, _lookSel == n))
            {
                _confirmDelete = "";
                _lookSel = n;
                _pendingLoad = n;
            }
            if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
            {
                if (pinned) cfg.PinnedLooks.Remove(n); else cfg.PinnedLooks.Add(n);
                _dirty = true;
            }
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(pinned ? "Right-click: unpin" : "Right-click: pin to the top");
        }

        void Group(string title, IEnumerable<string> names)
        {
            var list = names.ToList();
            if (list.Count == 0) return;
            ImGui.TextColored(AccentCol, title);
            ImGui.Indent(10f);
            foreach (var n in list) Row(n);
            ImGui.Unindent(10f);
            ImGui.Spacing();
        }

        var shown = _lookList.Where(Match).ToList();
        Group("\u2605 Pinned", shown.Where(n => cfg.PinnedLooks.Contains(n)));
        var rest = shown.Where(n => !cfg.PinnedLooks.Contains(n)).ToList();

        foreach (var g in rest.Where(n => cat.ContainsKey(n))
                              .GroupBy(n => cat[n]).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
            Group(g.Key, g);

        Group("Yours", rest.Where(n => !cat.ContainsKey(n) && !legacyCat.ContainsKey(n)));

        var legacyHere = rest.Where(n => legacyCat.ContainsKey(n)).ToList();
        var legacyMissing = LookStore.Legacy.Where(l => !_lookList.Contains(l.Name)).ToList();
        if (legacyHere.Count > 0 || legacyMissing.Count > 0)
        {
            if (ImGui.CollapsingHeader($"Earlier looks ({legacyHere.Count + legacyMissing.Count})###earlier"))
            {
                ImGui.Indent(10f);
                ImGui.TextDisabled(
                    "The set this shipped with before it was rebuilt. The ones you have are\n" +
                    "ordinary looks of yours now: never refreshed, never overwritten again.");
                ImGui.Spacing();
                foreach (var g in legacyHere.GroupBy(n => legacyCat[n]).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
                {
                    ImGui.TextDisabled(g.Key);
                    ImGui.Indent(10f);
                    foreach (var n in g) Row(n);
                    ImGui.Unindent(10f);
                }
                if (legacyMissing.Count > 0)
                {
                    ImGui.Spacing();
                    ImGui.TextDisabled("Not installed here");
                    ImGui.Indent(10f);
                    foreach (var (name, _, _) in legacyMissing)
                    {
                        ImGui.TextUnformatted(name);
                        ImGui.SameLine(240f);
                        if (ImGui.SmallButton("Install##lg" + name))
                        {
                            if (LookStore.InstallLegacy(name, out var lgErr))
                            {
                                _lookList = LookStore.List();
                                _status = $"Added \u2018{name}\u2019 to your looks.";
                            }
                            else _status = lgErr;
                        }
                    }
                    ImGui.Unindent(10f);
                }
                ImGui.Unindent(10f);
            }
        }

        if (shown.Count == 0)
            ImGui.TextDisabled(_lookList.Count == 0 ? "No looks yet." : "Nothing matches that search.");

        if (_pendingLoad.Length > 0)
        {
            var n = _pendingLoad;
            _pendingLoad = "";
            var part = (LookStore.Part)_applyPart;
            string? beforeLoad = cfg.LoadFromBase ? LookStore.Capture(cfg) : null;
            if (cfg.LoadFromBase) cfg.ResetLook();
            if (LookStore.Load(n, cfg, part, out int applied))
            {
                if (applied == 0)
                {
                    if (beforeLoad != null) LookStore.Apply(beforeLoad, cfg, LookStore.Part.All);
                    _status = $"\u2018{n}\u2019 has nothing in the {UiApplyPart[_applyPart]} part.";
                }
                else
                {
                    _dirty = true;
                    if (part == LookStore.Part.All)
                    {
                        _loadedSnapshot = LookStore.Snap(cfg);
                        _editedSinceLoad = false;
                    }
                    MarkLookFileSeen();
                    _status = part == LookStore.Part.All
                        ? $"Loaded \u2018{n}\u2019."
                        : $"Loaded the {UiApplyPart[_applyPart].ToLowerInvariant()} from \u2018{n}\u2019.";
                }
            }
            else
            {
                if (beforeLoad != null) LookStore.Apply(beforeLoad, cfg, LookStore.Part.All);
                _status = $"Could not load \u2018{n}\u2019.";
            }
        }

    }

    private void GateToggle(PluginConfig cfg, string id)
    {
        if (ReferenceEquals(cfg, _scratch)) return;
        var g = Plugin.Config.DebugShowGate;
        if (ImGui.Checkbox("Show what this covers##" + id, ref g))
        {
            Plugin.Config.DebugShowGate = g;
            if (g) { Plugin.Config.DebugShowDepth = false; Plugin.Config.DebugShowClipping = false; Plugin.Config.DebugShowMatte = false; Plugin.Config.DebugShowMask = false; Plugin.Config.DebugShowBlur = false; }
            _dirty = true;
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "Paints the frame by what the depth gate selects:\n" +
            "  magenta = the backdrop reaches here\n" +
            "  cyan    = the solid fill reaches here\n\n" +
            "If nothing is tinted, Start (depth) is set beyond everything in the scene —\n" +
            "lower it until the wall behind your subject lights up.");
        ImGui.SameLine();
        var d = Plugin.Config.DebugShowDepth;
        if (ImGui.Checkbox("Raw depth##" + id, ref d))
        {
            Plugin.Config.DebugShowDepth = d;
            if (d) { Plugin.Config.DebugShowGate = false; Plugin.Config.DebugShowClipping = false; Plugin.Config.DebugShowMatte = false; Plugin.Config.DebugShowMask = false; Plugin.Config.DebugShowBlur = false; }
            _dirty = true;
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(
            "The depth buffer itself, near black to far white.\n" +
            "Read a value off it to know what to set Start (depth) to.\n" +
            "Red means the game gave us no depth this frame.");
        if (Plugin.Config.DebugShowGate || Plugin.Config.DebugShowDepth)
            ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f), "Depth preview is on — untick to see the shot.");
        if (Plugin.Config.DebugShowGate)
        {
            var pc = Plugin.Config;
            bool anyBackdrop = pc.EnBackdrop && pc.BgRecolor > 0f && pc.BgStyle > 0;
            bool anyFill = pc.EnBgFill && pc.BgFill > 0f;
            if (!anyBackdrop && !anyFill)
                ImGui.TextColored(new Vector4(1f, 0.62f, 0.25f, 1f),
                    "Nothing to tint: pick a Background style, or raise the fill's Opacity.");
        }
    }

    private void PushUndo(PluginConfig cfg)
    {
        var now = LookStore.Snap(cfg);
        _editedSinceLoad = !_loadedSnapshot.IsNone && !now.SameAs(_loadedSnapshot);
        if (_baseline.IsNone) { _baseline = now; return; }
        if (now.SameAs(_baseline)) return;
        _undo.Add(_baseline);
        if (_undo.Count > UndoDepth) _undo.RemoveAt(0);
        _redo.Clear();
        _baseline = now;
    }

    private void Undo(PluginConfig cfg)
    {
        if (_savePending) PushUndo(cfg);
        if (_undo.Count == 0) { _status = "Nothing to undo."; return; }
        _redo.Add(LookStore.Snap(cfg));
        var j = _undo[_undo.Count - 1];
        _undo.RemoveAt(_undo.Count - 1);
        LookStore.Restore(j, cfg);
        _baseline = j;
        _savePending = true;
        _status = $"Undo ({_undo.Count} left).";
    }

    private void Redo(PluginConfig cfg)
    {
        if (_savePending) PushUndo(cfg);
        if (_redo.Count == 0) { _status = "Nothing to redo."; return; }
        _undo.Add(LookStore.Snap(cfg));
        var j = _redo[_redo.Count - 1];
        _redo.RemoveAt(_redo.Count - 1);
        LookStore.Restore(j, cfg);
        _baseline = j;
        _savePending = true;
        _status = "Redo.";
    }

    private static bool FinalGradeActive(PluginConfig c) =>
        c.FinalExposure != 0f || c.FinalContrast != 0f || c.FinalSat != 0f || c.FinalTemp != 0f
        || c.FinalLift != 0f || c.FinalGamma != 0f || c.FinalGain != 0f;

    private void OpenOutputFolder() => OpenFolder(Plugin.Config.OutputDirectory);

    private void OpenFolder(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Services.Log.Error(ex, "OpenFolder failed");
            _status = $"Could not open folder: {ex.Message}";
        }
    }

    public void Dispose()
    {
        if (_savePending) Plugin.Config.Save();
    }
}

