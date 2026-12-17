using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;

namespace GPoseStudio.Ui;

internal static class Theme
{
    public sealed class Scheme
    {
        public Vector4 Primary, OnPrimary, PrimaryContainer, OnPrimaryContainer;
        public Vector4 Secondary, SecondaryContainer, OnSecondaryContainer, Tertiary;
        public Vector4 Surface, SurfaceLow, SurfaceContainer, SurfaceHigh, SurfaceHighest;
        public Vector4 OnSurface, OnSurfaceVariant, Outline, OutlineVariant;
        public Vector4 Error, Success, Warning;
    }

    public static readonly Vector3 DefaultAccent = new(0.49f, 0.36f, 1.0f);

    private static Vector3 _seed = new(-1f);
    private static Scheme _s = Build(DefaultAccent);
    public static Scheme S => _s;

    public static void SetAccent(Vector3 rgb)
    {
        if (rgb == _seed) return;
        _seed = rgb;
        _s = Build(rgb);
    }

    private static Scheme Build(Vector3 seed)
    {
        ToLch(seed, out _, out float c, out float h);
        if (c < 8f) { c = 40f; }
        float c2 = Math.Max(c * 0.33f, 10f), cn = 4f, cnv = 8f;
        Vector4 T(float hue, float chroma, float tone) => FromLch(tone, chroma, hue);
        return new Scheme
        {
            Primary = T(h, Math.Max(c, 36f), 80f), OnPrimary = T(h, c, 20f),
            PrimaryContainer = T(h, c, 30f), OnPrimaryContainer = T(h, c, 90f),
            Secondary = T(h, c2, 80f), SecondaryContainer = T(h, c2, 30f), OnSecondaryContainer = T(h, c2, 90f),
            Tertiary = T(h + 60f, Math.Max(c * 0.8f, 24f), 80f),
            Surface = T(h, cn, 6f), SurfaceLow = T(h, cn, 10f), SurfaceContainer = T(h, cn, 12f),
            SurfaceHigh = T(h, cn, 17f), SurfaceHighest = T(h, cn, 22f),
            OnSurface = T(h, cn, 90f), OnSurfaceVariant = T(h, cnv, 80f),
            Outline = T(h, cnv, 60f), OutlineVariant = T(h, cnv, 30f),
            Error = T(25f, 60f, 75f), Success = T(140f, 45f, 78f), Warning = T(80f, 60f, 80f),
        };
    }

    private static void ToLch(Vector3 rgb, out float l, out float c, out float h)
    {
        static float Lin(float v) => v <= 0.04045f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f);
        float r = Lin(rgb.X), g = Lin(rgb.Y), b = Lin(rgb.Z);
        float x = (0.4124f * r + 0.3576f * g + 0.1805f * b) / 0.95047f;
        float y = 0.2126f * r + 0.7152f * g + 0.0722f * b;
        float z = (0.0193f * r + 0.1192f * g + 0.9505f * b) / 1.08883f;
        static float F(float t) => t > 0.008856f ? MathF.Cbrt(t) : 7.787f * t + 16f / 116f;
        float fx = F(x), fy = F(y), fz = F(z);
        l = 116f * fy - 16f;
        float A = 500f * (fx - fy), B = 200f * (fy - fz);
        c = MathF.Sqrt(A * A + B * B);
        h = MathF.Atan2(B, A) * 180f / MathF.PI;
        if (h < 0f) h += 360f;
    }

    private static Vector4 FromLch(float l, float c, float h)
    {
        for (int k = 0; k < 24; k++, c *= 0.85f)
        {
            if (TryRgb(l, c, h, out var rgb)) return new Vector4(rgb, 1f);
        }
        TryRgb(l, 0f, h, out var grey);
        return new Vector4(grey, 1f);
    }

    private static bool TryRgb(float l, float c, float h, out Vector3 rgb)
    {
        float hr = h * MathF.PI / 180f;
        float A = c * MathF.Cos(hr), B = c * MathF.Sin(hr);
        float fy = (l + 16f) / 116f, fx = fy + A / 500f, fz = fy - B / 200f;
        static float Fi(float t) => t * t * t > 0.008856f ? t * t * t : (t - 16f / 116f) / 7.787f;
        float x = Fi(fx) * 0.95047f, y = Fi(fy), z = Fi(fz) * 1.08883f;
        float r = 3.2406f * x - 1.5372f * y - 0.4986f * z;
        float g = -0.9689f * x + 1.8758f * y + 0.0415f * z;
        float b = 0.0557f * x - 0.2040f * y + 1.0570f * z;
        bool ok = r >= -0.002f && g >= -0.002f && b >= -0.002f && r <= 1.002f && g <= 1.002f && b <= 1.002f;
        static float Gam(float v) { v = Math.Clamp(v, 0f, 1f); return v <= 0.0031308f ? v * 12.92f : 1.055f * MathF.Pow(v, 1f / 2.4f) - 0.055f; }
        rgb = new Vector3(Gam(r), Gam(g), Gam(b));
        return ok;
    }

    public static Vector4 A(Vector4 c, float alpha) => c with { W = alpha };
    public static uint U(Vector4 c) => ImGui.GetColorU32(c);
    public static uint U(Vector4 c, float alpha) => ImGui.GetColorU32(c with { W = alpha });

    public readonly struct StyleScope : IDisposable
    {
        private readonly int _colors, _vars;
        public StyleScope(int colors, int vars) { _colors = colors; _vars = vars; }
        public void Dispose()
        {
            if (_vars > 0) ImGui.PopStyleVar(_vars);
            if (_colors > 0) ImGui.PopStyleColor(_colors);
        }
    }

    public static StyleScope Push(bool compact)
    {
        var s = _s;
        int colors = 0, vars = 0;
        void C(ImGuiCol k, Vector4 v) { ImGui.PushStyleColor(k, v); colors++; }
        void V2(ImGuiStyleVar k, Vector2 v) { ImGui.PushStyleVar(k, v); vars++; }
        void V1(ImGuiStyleVar k, float v) { ImGui.PushStyleVar(k, v); vars++; }
        Vector4 Mix(Vector4 a, Vector4 b, float t) => Vector4.Lerp(a, b, t) with { W = a.W };

        C(ImGuiCol.Text, s.OnSurface);
        C(ImGuiCol.TextDisabled, A(s.OnSurfaceVariant, 0.62f));
        C(ImGuiCol.WindowBg, A(s.Surface, 0.97f));
        C(ImGuiCol.ChildBg, new Vector4(0f));
        C(ImGuiCol.PopupBg, A(s.SurfaceHigh, 0.99f));
        C(ImGuiCol.Border, A(s.OutlineVariant, 0.8f));
        C(ImGuiCol.BorderShadow, new Vector4(0f));
        C(ImGuiCol.FrameBg, A(s.SurfaceHighest, 0.9f));
        C(ImGuiCol.FrameBgHovered, Mix(s.SurfaceHighest, s.OnSurface, 0.08f));
        C(ImGuiCol.FrameBgActive, Mix(s.SurfaceHighest, s.Primary, 0.18f));
        C(ImGuiCol.TitleBg, s.SurfaceLow);
        C(ImGuiCol.TitleBgActive, s.SurfaceContainer);
        C(ImGuiCol.TitleBgCollapsed, A(s.SurfaceLow, 0.85f));
        C(ImGuiCol.ScrollbarBg, new Vector4(0f));
        C(ImGuiCol.ScrollbarGrab, A(s.Outline, 0.45f));
        C(ImGuiCol.ScrollbarGrabHovered, A(s.Outline, 0.7f));
        C(ImGuiCol.ScrollbarGrabActive, A(s.Primary, 0.8f));
        C(ImGuiCol.CheckMark, s.Primary);
        C(ImGuiCol.SliderGrab, s.Primary);
        C(ImGuiCol.SliderGrabActive, s.OnPrimaryContainer);
        C(ImGuiCol.Button, A(s.SecondaryContainer, 0.85f));
        C(ImGuiCol.ButtonHovered, Mix(s.SecondaryContainer, s.OnSecondaryContainer, 0.12f));
        C(ImGuiCol.ButtonActive, Mix(s.SecondaryContainer, s.OnSecondaryContainer, 0.2f));
        C(ImGuiCol.Header, A(s.SecondaryContainer, 0.55f));
        C(ImGuiCol.HeaderHovered, A(s.OnSurface, 0.08f));
        C(ImGuiCol.HeaderActive, A(s.Primary, 0.18f));
        C(ImGuiCol.Separator, A(s.OutlineVariant, 0.7f));
        C(ImGuiCol.SeparatorHovered, A(s.Primary, 0.6f));
        C(ImGuiCol.SeparatorActive, s.Primary);
        C(ImGuiCol.ResizeGrip, new Vector4(0f));
        C(ImGuiCol.ResizeGripHovered, A(s.Primary, 0.35f));
        C(ImGuiCol.ResizeGripActive, A(s.Primary, 0.65f));
        C(ImGuiCol.Tab, A(s.SurfaceContainer, 0.9f));
        C(ImGuiCol.TabHovered, A(s.SecondaryContainer, 0.9f));
        C(ImGuiCol.TabActive, s.SecondaryContainer);
        C(ImGuiCol.TabUnfocused, A(s.SurfaceLow, 0.9f));
        C(ImGuiCol.TabUnfocusedActive, A(s.SecondaryContainer, 0.7f));
        C(ImGuiCol.PlotLines, s.Primary);
        C(ImGuiCol.PlotHistogram, s.Tertiary);
        C(ImGuiCol.TableHeaderBg, s.SurfaceHigh);
        C(ImGuiCol.TableBorderStrong, A(s.Outline, 0.55f));
        C(ImGuiCol.TableBorderLight, A(s.OutlineVariant, 0.55f));
        C(ImGuiCol.TableRowBgAlt, A(s.OnSurface, 0.035f));
        C(ImGuiCol.TextSelectedBg, A(s.Primary, 0.35f));
        C(ImGuiCol.DragDropTarget, s.Tertiary);
        C(ImGuiCol.NavHighlight, A(s.Primary, 0.7f));
        C(ImGuiCol.ModalWindowDimBg, new Vector4(0f, 0f, 0f, 0.55f));

        V2(ImGuiStyleVar.WindowPadding, compact ? new Vector2(10f, 8f) : new Vector2(14f, 12f));
        V2(ImGuiStyleVar.FramePadding, compact ? new Vector2(6f, 3f) : new Vector2(9f, 5f));
        V2(ImGuiStyleVar.CellPadding, compact ? new Vector2(4f, 2f) : new Vector2(8f, 5f));
        V2(ImGuiStyleVar.ItemSpacing, compact ? new Vector2(6f, 4f) : new Vector2(8f, 6f));
        V2(ImGuiStyleVar.ItemInnerSpacing, compact ? new Vector2(4f, 3f) : new Vector2(7f, 5f));
        V1(ImGuiStyleVar.IndentSpacing, 18f);
        V1(ImGuiStyleVar.ScrollbarSize, 10f);
        V1(ImGuiStyleVar.GrabMinSize, 14f);
        V1(ImGuiStyleVar.WindowBorderSize, 0f);
        V1(ImGuiStyleVar.ChildBorderSize, 0f);
        V1(ImGuiStyleVar.PopupBorderSize, 1f);
        V1(ImGuiStyleVar.FrameBorderSize, 0f);
        V1(ImGuiStyleVar.WindowRounding, 16f);
        V1(ImGuiStyleVar.ChildRounding, 12f);
        V1(ImGuiStyleVar.FrameRounding, 8f);
        V1(ImGuiStyleVar.PopupRounding, 12f);
        V1(ImGuiStyleVar.ScrollbarRounding, 999f);
        V1(ImGuiStyleVar.GrabRounding, 999f);
        V1(ImGuiStyleVar.TabRounding, 8f);
        return new StyleScope(colors, vars);
    }

    public static unsafe void IconAt(ImDrawListPtr dl, FontAwesomeIcon icon, Vector2 min, Vector2 max, uint col)
    {
        using var f = ImRaii.PushFont(UiBuilder.IconFont);
        var str = icon.ToIconString();
        var font = ImGui.GetFont();
        var g = font.FindGlyph(str[0]);
        var mid = (min + max) * 0.5f;
        if (g != null)
        {
            float k = ImGui.GetFontSize() / Math.Max(font.FontSize, 1f);
            var gc = new Vector2((g->X0 + g->X1) * 0.5f, (g->Y0 + g->Y1) * 0.5f) * k;
            dl.AddText(new Vector2(MathF.Round(mid.X - gc.X), MathF.Round(mid.Y - gc.Y)), col, str);
            return;
        }
        var sz = ImGui.CalcTextSize(str);
        dl.AddText(mid - sz * 0.5f, col, str);
    }

    public static void TurnArrow(ImDrawListPtr dl, Vector2 c, float r, bool redo, uint col)
    {
        float th = Math.Max(1.6f, r * 0.3f);
        c.Y += r * 0.25f;
        float a0 = redo ? 0f : -MathF.PI / 2f, a1 = redo ? MathF.PI * 1.5f : MathF.PI;
        dl.PathClear();
        if (redo) dl.PathArcTo(c, r, a0, a1 - 0.2f, 24);
        else dl.PathArcTo(c, r, a0 + 0.2f, a1, 24);
        dl.PathStroke(col, ImDrawFlags.None, th);
        float dir = redo ? 1f : -1f;
        float h = r * 0.75f;
        var tipBase = new Vector2(c.X, c.Y - r);
        var tip = tipBase + new Vector2(dir * h, 0f);
        var b1 = tipBase + new Vector2(-dir * h * 0.15f, -h * 0.8f);
        var b2 = tipBase + new Vector2(-dir * h * 0.15f, h * 0.8f);
        dl.AddTriangleFilled(tip, b1, b2, col);
    }

    public static float IconWidth(FontAwesomeIcon icon)
    {
        using var f = ImRaii.PushFont(UiBuilder.IconFont);
        return ImGui.CalcTextSize(icon.ToIconString()).X;
    }

    public static bool IconButton(string id, FontAwesomeIcon icon, string tip, bool on = false, bool enabled = true, string? badge = null, float size = 30f)
    {
        var s = _s;
        var p = ImGui.GetCursorScreenPos();
        float w = size;
        string? b = badge;
        float bw = 0f;
        if (b != null) { bw = ImGui.CalcTextSize(b).X + 6f; w += bw; }
        bool pressed = ImGui.InvisibleButton(id, new Vector2(w, size)) && enabled;
        bool hov = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled);
        var dl = ImGui.GetWindowDrawList();
        var bg = on ? s.SecondaryContainer : new Vector4(0f);
        if (hov && enabled) bg = on ? Vector4.Lerp(s.SecondaryContainer, s.OnSecondaryContainer, 0.12f) : A(s.OnSurface, 0.08f);
        if (bg.W > 0f) dl.AddRectFilled(p, p + new Vector2(w, size), U(bg), size * 0.5f);
        var fg = !enabled ? A(s.OnSurfaceVariant, 0.38f) : on ? s.OnSecondaryContainer : s.OnSurfaceVariant;
        if (icon is FontAwesomeIcon.UndoAlt or FontAwesomeIcon.RedoAlt)
            TurnArrow(dl, p + new Vector2(size, size) * 0.5f, size * 0.22f, icon == FontAwesomeIcon.RedoAlt, U(fg));
        else
            IconAt(dl, icon, p, p + new Vector2(size, size), U(fg));
        if (b != null) dl.AddText(new Vector2(p.X + size - 4f, p.Y + (size - ImGui.GetTextLineHeight()) * 0.5f), U(fg), b);
        if (hov) ImGui.SetTooltip(tip);
        return pressed;
    }

    public static bool Switch(string id, ref bool v, string? tip = null)
    {
        var s = _s;
        float h = 18f, w = 32f;
        var p = ImGui.GetCursorScreenPos();
        p.Y += (ImGui.GetFrameHeight() - h) * 0.5f;
        var at = ImGui.GetCursorScreenPos();
        bool clicked = ImGui.InvisibleButton(id, new Vector2(w, ImGui.GetFrameHeight()));
        if (clicked) v = !v;
        bool hov = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        var track = v ? s.Primary : A(s.SurfaceHighest, 1f);
        if (hov) track = Vector4.Lerp(track, s.OnSurface, 0.08f) with { W = 1f };
        dl.AddRectFilled(p, p + new Vector2(w, h), U(track), h * 0.5f);
        if (!v) dl.AddRect(p, p + new Vector2(w, h), U(s.Outline), h * 0.5f, ImDrawFlags.None, 1.5f);
        float r = v ? h * 0.5f - 3f : h * 0.5f - 4.5f;
        var c = new Vector2(v ? p.X + w - h * 0.5f : p.X + h * 0.5f, p.Y + h * 0.5f);
        dl.AddCircleFilled(c, r, U(v ? s.OnPrimary : s.Outline), 16);
        if (hov && tip != null) ImGui.SetTooltip(tip);
        _ = at;
        return clicked;
    }

    public static bool Chip(string label, bool selected = false, string? tip = null)
    {
        var s = _s;
        var text = Shown(label);
        var sz = ImGui.CalcTextSize(text);
        var p = ImGui.GetCursorScreenPos();
        var size = new Vector2(sz.X + 20f, sz.Y + 8f);
        bool pressed = ImGui.InvisibleButton("##chip" + label, size);
        bool hov = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        var bg = selected ? s.SecondaryContainer : new Vector4(0f);
        if (hov) bg = selected ? Vector4.Lerp(s.SecondaryContainer, s.OnSecondaryContainer, 0.12f) : A(s.OnSurface, 0.08f);
        if (bg.W > 0f) dl.AddRectFilled(p, p + size, U(bg), 8f);
        if (!selected) dl.AddRect(p, p + size, U(s.OutlineVariant), 8f, ImDrawFlags.None, 1f);
        dl.AddText(p + new Vector2(10f, 4f), U(selected ? s.OnSecondaryContainer : s.OnSurfaceVariant), text);
        if (hov && tip != null) ImGui.SetTooltip(tip);
        return pressed;
    }

    private static string Shown(string label)
    {
        int k = label.IndexOf("##", StringComparison.Ordinal);
        return k < 0 ? label : label[..k];
    }

    public static bool NavItem(string id, FontAwesomeIcon icon, string label, bool selected, bool iconsOnly, string tip, bool dot = false)
    {
        var s = _s;
        float h = 34f;
        float w = ImGui.GetContentRegionAvail().X;
        var p = ImGui.GetCursorScreenPos();
        bool pressed = ImGui.InvisibleButton(id, new Vector2(w, h));
        bool hov = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        var bg = selected ? s.SecondaryContainer : new Vector4(0f);
        if (hov) bg = selected ? Vector4.Lerp(s.SecondaryContainer, s.OnSecondaryContainer, 0.1f) : A(s.OnSurface, 0.07f);
        if (bg.W > 0f) dl.AddRectFilled(p, p + new Vector2(w, h), U(bg), h * 0.5f);
        var fg = selected ? s.OnSecondaryContainer : s.OnSurfaceVariant;
        if (iconsOnly)
            IconAt(dl, icon, p, p + new Vector2(w, h), U(fg));
        else
        {
            IconAt(dl, icon, p + new Vector2(8f, 0f), p + new Vector2(34f, h), U(fg));
            dl.AddText(new Vector2(p.X + 40f, p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f), U(selected ? s.OnSecondaryContainer : s.OnSurface), label);
        }
        if (dot) dl.AddCircleFilled(new Vector2(p.X + (iconsOnly ? w - 8f : w - 12f), p.Y + (iconsOnly ? 8f : h * 0.5f)), 3f, U(s.Primary));
        if (hov && (iconsOnly || tip.Length > 0)) ImGui.SetTooltip(iconsOnly ? label + (tip.Length > 0 ? "\n" + tip : "") : tip);
        return pressed;
    }

    private static readonly System.Collections.Generic.Dictionary<uint, float> _cardH = new();
    private static int _cardDepth;

    public readonly struct CardScope : IDisposable
    {
        private readonly uint _key;
        private readonly float _startY;
        private readonly bool _on;
        public CardScope(uint key, float startY) { _key = key; _startY = startY; _on = true; }
        public void Dispose()
        {
            if (!_on) return;
            ImGui.Dummy(new Vector2(0f, 2f));
            float y1 = ImGui.GetCursorScreenPos().Y - ImGui.GetStyle().ItemSpacing.Y + 4f;
            _cardH[_key] = y1 - _startY;
            _cardDepth--;
            ImGui.Dummy(new Vector2(0f, 2f));
        }
    }

    public static CardScope BeginCard(string id)
    {
        uint key = ImGui.GetID("##card" + id);
        var dl = ImGui.GetWindowDrawList();
        float x0 = ImGui.GetWindowPos().X + ImGui.GetWindowContentRegionMin().X - (_cardDepth == 0 ? 6f : 2f);
        float x1 = ImGui.GetWindowPos().X + ImGui.GetWindowContentRegionMax().X + (_cardDepth == 0 ? 6f : 2f);
        float y = ImGui.GetCursorScreenPos().Y - 4f;
        if (_cardH.TryGetValue(key, out var h) && h > 0f)
            dl.AddRectFilled(new Vector2(x0, y), new Vector2(x1, y + h), U(_cardDepth == 0 ? _s.SurfaceContainer : _s.SurfaceHigh), _cardDepth == 0 ? 12f : 8f);
        _cardDepth++;
        ImGui.Dummy(new Vector2(0f, 2f));
        return new CardScope(key, y);
    }

    public static void SectionLabel(string text)
    {
        ImGui.Dummy(new Vector2(0f, 2f));
        using var c = ImRaii.PushColor(ImGuiCol.Text, _s.Primary);
        ImGui.TextUnformatted(text);
    }
}
