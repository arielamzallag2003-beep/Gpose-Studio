using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Plugin.Services;
using Dalamud.Bindings.ImGui;

namespace GPoseStudio;

public sealed class LiveOverlay : IDisposable
{
    private readonly GposeGate _gate;
    private GpuRenderer? _gpu;
    private bool _gpuFailed;
    private IDalamudTextureWrap? _capture;
    private IDalamudTextureWrap? _incoming;
    private bool _capturing;
    private bool _needCapture = true;
    private bool _depthSnapWanted = true;

    private long _captureStartedAt;
    private const long CaptureStuckMs = 1500;
    private long _lastStuckLog;

    private int _framesSinceRender;
    private const int RevalidateEveryFrames = 30;
    private bool _disposed;
    private readonly nint[] _lastMemeSrvs = new nint[8];
    private readonly IDalamudTextureWrap?[] _memeWraps = new IDalamudTextureWrap?[8];
    private bool _loggedDepth;
    private GpuRenderer.Params _lastParams;
    private nint _lastOutSrv;
    private nint _lastDepthSrv;

    private string? _elemRoot;

    private nint _depthSeenSrv;
    private int _depthSettled;
    private const int DepthSettleFrames = 3;
    private bool _loggedDepthSettle;
    private bool _haveRender;
    private bool _captureChanged;
    private GposePanel.Rect[] _gposeRects = Array.Empty<GposePanel.Rect>();

    private volatile bool _exportPending;
    private string _exportDir = "";
    private Action<string>? _exportDone;

    private bool _enabled;
    public bool Enabled
    {
        get => _enabled;
        set { if (value && !_enabled) { _needCapture = true; _depthSnapWanted = true; } _enabled = value; }
    }

    public void RefreshPlate() { _needCapture = true; _depthSnapWanted = true; }

    public (float Lo, float Hi) MeasuredDepthRange => _gpu?.DepthRange ?? (0f, 1f);

    public bool DepthAvailable { get; private set; }

    public LiveOverlay(GposeGate gate)
    {
        _gate = gate;
        Services.PluginInterface.UiBuilder.Draw += OnDraw;
        Services.Framework.Update += OnFrameworkUpdate;
    }

    private void OnFrameworkUpdate(IFramework _)
    {
        if (_disposed) return;
        _gposeRects = (Enabled && _gate.IsActive)
            ? GposePanel.GetRects()
            : Array.Empty<GposePanel.Rect>();
    }

    public void RequestExport(string dir, Action<string> onDone)
    {
        _exportDir = dir;
        _exportDone = onDone;
        _exportPending = true;
    }

    private void OnDraw()
    {
        if (_disposed) return;

        while (_onRender.TryDequeue(out var job))
        {
            try { job(); }
            catch (Exception ex) { Services.Log.Error(ex, "deferred render-thread work failed"); }
        }

        DrawGuides(Plugin.Config);
        DrawTexts(Plugin.Config);
        DrawMaskPlacement(Plugin.Config);
        DrawTextPlacement(Plugin.Config);
        DrawPainting(Plugin.Config);
        Plugin.Config.PickingLiqPoint = 0;

        {
            var vp = ImGui.GetMainViewport();
            float asp = (_capture is { Width: > 0, Height: > 0 })
                ? (float)_capture.Width / _capture.Height
                : (vp.Size.Y > 0f ? vp.Size.X / vp.Size.Y : 1f);
            Plugin.Config.SyncElemFollowers(asp);
        }

        bool active = _gate.IsActive && !_gpuFailed;
        bool showLive = Enabled;
        bool want = active && (showLive || _exportPending);
        if (!want)
        {
            if (_exportPending) { _exportPending = false; _exportDone?.Invoke("error: enter GPose to export"); }
            Teardown();
            return;
        }

        try
        {
            _gpu ??= new GpuRenderer(Services.PluginInterface.UiBuilder.DeviceHandle);

            var incoming = Interlocked.Exchange(ref _incoming, null);
            if (incoming != null)
            {
                ReleaseCapture(_capture);
                _capture = incoming;
                _captureChanged = true;
            }

            bool captureStuck = _capturing && Environment.TickCount64 - _captureStartedAt > CaptureStuckMs;
            bool needPlate = _needCapture || (_exportPending && _capture is null);
            if ((!_capturing || captureStuck) && needPlate)
            {
                if (captureStuck && Environment.TickCount64 - _lastStuckLog > 5000)
                {
                    _lastStuckLog = Environment.TickCount64;
                    Services.Log.Warning(
                        "capture did not return within {0} ms; starting another so the frame keeps refreshing.",
                        CaptureStuckMs);
                }
                _capturing = true;
                _captureStartedAt = Environment.TickCount64;
                StartCapture(ImGui.GetMainViewport().ID);
            }

            if (_capture is null) return;

            var srcPtr = (nint)_capture.Handle.Handle;
            int w = _capture.Width, h = _capture.Height;
            if (srcPtr == 0 || w <= 0 || h <= 0) return;

            var depth = DepthBuffer.TryGet();
            DepthAvailable = depth.Srv != 0;

            if (depth.Srv != _depthSeenSrv)
            {
                _depthSeenSrv = depth.Srv;
                _depthSettled = 0;
            }
            else if (_depthSettled < DepthSettleFrames)
            {
                _depthSettled++;
            }
            bool depthTrusted = depth.Srv != 0 && _depthSettled >= DepthSettleFrames;

            nint depthSrv = depthTrusted ? depth.Srv : 0;

            nint snap = _gpu.DepthSnapshotSrv;
            if (depthSrv != 0 && (_depthSnapWanted || snap == 0))
            {
                snap = _gpu.SnapshotDepth(depthSrv, depth.ScaleX, depth.ScaleY, w, h);
                _depthSnapWanted = snap == 0;
            }
            float depthSx = depth.ScaleX, depthSy = depth.ScaleY;
            if (snap != 0) { depthSrv = snap; depthSx = 1f; depthSy = 1f; }
            if (!depthTrusted && depth.Srv != 0 && !_loggedDepthSettle)
            {
                _loggedDepthSettle = true;
                Services.Log.Debug("depth view changed; skipping depth effects until it settles.");
            }
            if (!_loggedDepth)
            {
                _loggedDepth = true;
                Services.Log.Info(depth.Srv != 0
                    ? $"Scene depth SRV acquired: 0x{depth.Srv:X}, uvScale=({depth.ScaleX:0.###},{depth.ScaleY:0.###})"
                    : "Scene depth SRV not available (game exposes no depth SRV) — fog disabled.");
            }

            var cfg = Plugin.Config;

            var memeSrvs = new nint[8];
            bool memeChanged = false;
            var images = cfg.ElemImages;
            var elemRoot = _elemRoot ??= ElementImages.FolderPath;
            for (int L = 0; L < 8; L++)
            {
                nint mh = 0;
                IDalamudTextureWrap? wrap = null;
                string path = ElementImages.Resolve(elemRoot, images != null && L < images.Length ? images[L] : null);
                if (path.Length > 0)
                {
                    try
                    {
                        wrap = Services.TextureProvider.GetFromFile(path).GetWrapOrDefault();
                        if (wrap != null) { nint hh = (nint)wrap.Handle.Handle; if (hh != 0) mh = hh; else wrap = null; }
                    }
                    catch { wrap = null; mh = 0; }
                }
                _memeWraps[L] = wrap;
                memeSrvs[L] = mh;
                if (mh != _lastMemeSrvs[L]) memeChanged = true;
            }

            PaintUpload.Update(cfg, (float)w / Math.Max(h, 1));
            GradeUpload.Update(cfg);
            SkyUpload.Update(cfg);
            PatternUpload.Update(cfg);
            var p = BuildParams(cfg, w, h, depthSx, depthSy, depthTrusted, AnimTime(cfg));

            if (_exportPending)
                ExportFrame(cfg, p, srcPtr, depthSrv, w, h, depth.ScaleX, depth.ScaleY, depthTrusted, memeSrvs);

            _framesSinceRender++;
            bool inputsMoved = _captureChanged || memeChanged
                               || depthSrv != _lastDepthSrv || _framesSinceRender >= RevalidateEveryFrames;
            bool needRender = !_haveRender || _captureChanged || memeChanged
                              || depthSrv != _lastDepthSrv
                              || _framesSinceRender >= RevalidateEveryFrames
                              || !ParamsEqual(in p, in _lastParams);
            nint outSrv;
            if (needRender)
            {
                outSrv = _gpu.Render(srcPtr, depthSrv, w, h, p, memeSrvs);
                if (outSrv == 0) return;
                _lastParams = p; _lastOutSrv = outSrv; _haveRender = true; _captureChanged = false;
                _lastDepthSrv = depthSrv;
                _framesSinceRender = 0;
                Array.Copy(memeSrvs, _lastMemeSrvs, 8);
            }
            else
            {
                outSrv = _lastOutSrv;
            }

            if (showLive)
            {
                var vp = ImGui.GetMainViewport();
                var layers = cfg.DebugShowBlur && p.DebugView == 0 ? new List<nint> { outSrv } : null;
                if (layers == null) BlitOverGame(new ImTextureID(outSrv), vp.Pos, vp.Size, _gposeRects);
                DrawRegions(cfg, in p, srcPtr, depthSrv, w, h, depth.ScaleX, depth.ScaleY, depthTrusted,
                            memeSrvs, inputsMoved, vp.Pos, vp.Size, layers);
                if (layers != null) BlitOverGame(new ImTextureID(_gpu.BlurCheck(layers, w, h)), vp.Pos, vp.Size, _gposeRects);
            }
            else ReleaseRegions();

        }
        catch (Exception ex)
        {
            Services.Log.Error(ex, "LiveOverlay GPU render failed — disabling live preview");
            _gpuFailed = true;
            Enabled = false;
            Plugin.Config.LivePreview = false;
            if (_exportPending) { _exportPending = false; _exportDone?.Invoke($"error: {ex.Message}"); }
            Teardown();
        }
    }

    private GpuRenderer.Params BuildParams(PluginConfig cfg, int w, int h, float depthScaleX, float depthScaleY,
                                           bool depthTrusted, float time)
    {
        var p = new GpuRenderer.Params
        {
            Exposure = cfg.Exposure,
            Contrast = cfg.Contrast,
            Saturation = cfg.Saturation,
            Temperature = cfg.Temperature,
            Tint = cfg.Tint,
            Lift = cfg.Lift,
            Gamma = cfg.Gamma,
            Gain = cfg.Gain,
            Vibrance = cfg.Vibrance,
            Vignette = cfg.Vignette,
            Sharpen = cfg.Sharpen,
            Chroma = cfg.Chroma,
            Grain = cfg.Grain,
            Letterbox = cfg.Letterbox,
            SwapRedBlue = cfg.SwapRedBlue ? 1 : 0,
            Flip = cfg.FlipVertical ? 1 : 0,
            FogStart = cfg.FogStart,
            FogStrength = cfg.FogStrength,
            FogColorR = cfg.FogColorR,
            FogColorG = cfg.FogColorG,
            FogColorB = cfg.FogColorB,
            BgPushStart = cfg.BgPushStart,
            BgPushStrength = cfg.BgPushStrength,
            DofFocus = cfg.DofFocus,
            DofRange = cfg.DofRange,
            DofStrength = cfg.DofStrength,
            DepthUvScaleX = depthScaleX,
            DepthUvScaleY = depthScaleY,
            DepthLo = cfg.DepthAutoRange ? MeasuredDepthRange.Lo : 0f,
            DepthRangeInv = cfg.DepthAutoRange
                ? 1f / Math.Max(1e-4f, MeasuredDepthRange.Hi - MeasuredDepthRange.Lo)
                : 1f,
            TexelX = 1f / w,
            TexelY = 1f / h,
            HasDepth = depthTrusted ? 1 : 0,
            DebugView = cfg.DebugShowGate ? 2 : (cfg.DebugShowDepth ? 1 : (cfg.DebugShowClipping ? 3 : (cfg.DebugShowMatte && cfg.ExportTransparent ? 4 : (cfg.DebugShowMask ? 5 : 0)))),
            BlackPoint = cfg.BlackPoint,
            WhitePoint = cfg.WhitePoint,
            HueShift = cfg.HueShift,
            Bleach = cfg.Bleach,
            BleachContrast = cfg.BleachContrast,
            TealOrange = cfg.TealOrange,
            TealOrangePunch = cfg.TealOrangePunch,
            ToShadowR = cfg.ToShadowR, ToShadowG = cfg.ToShadowG, ToShadowB = cfg.ToShadowB,
            ToHighR = cfg.ToHighR, ToHighG = cfg.ToHighG, ToHighB = cfg.ToHighB,
            ColorBalance = cfg.ColorBalance,
            CbShadowR = cfg.CbShadowR, CbShadowG = cfg.CbShadowG, CbShadowB = cfg.CbShadowB,
            CbMidR = cfg.CbMidR, CbMidG = cfg.CbMidG, CbMidB = cfg.CbMidB,
            CbHighR = cfg.CbHighR, CbHighG = cfg.CbHighG, CbHighB = cfg.CbHighB,
            FisheyeAmt = cfg.FisheyeAmt,
            FisheyeZoom = cfg.FisheyeZoom,
            SwirlAmt = cfg.SwirlAmt,
            SwirlRadius = cfg.SwirlRadius,
            MosaicSize = cfg.MosaicSize,
            KaleidoSegs = cfg.KaleidoSegs,
            KaleidoRot = cfg.KaleidoRot,
            BloomAmount = cfg.BloomAmount,
            BloomThreshold = cfg.BloomThreshold,
            BloomRadius = cfg.BloomRadius,
            Halation = cfg.Halation,
            HalationR = cfg.HalationR, HalationG = cfg.HalationG, HalationB = cfg.HalationB,
            GodrayAmount = cfg.GodrayAmount,
            GodrayLightX = cfg.GodrayLightX,
            GodrayLightY = cfg.GodrayLightY,
            GodrayDecay = cfg.GodrayDecay,
            GodrayThreshold = cfg.GodrayThreshold,
            GodrayR = cfg.GodrayR, GodrayG = cfg.GodrayG, GodrayB = cfg.GodrayB,
            RimStrength = cfg.RimStrength, RimThreshold = cfg.RimThreshold, RimWidth = cfg.RimWidth,
            RimR = cfg.RimR, RimG = cfg.RimG, RimB = cfg.RimB,
            BgRecolor = cfg.BgRecolor, BgRecolorStart = cfg.BgRecolorStart, BgRecolorFeather = cfg.BgRecolorFeather,
            BgTopR = cfg.BgTopR, BgTopG = cfg.BgTopG, BgTopB = cfg.BgTopB,
            BgBotR = cfg.BgBotR, BgBotG = cfg.BgBotG, BgBotB = cfg.BgBotB,
            BgBlur = cfg.BgBlur, BgBlurStart = cfg.BgBlurStart,
            Orton = cfg.Orton, Glamour = cfg.Glamour, GlamourMist = cfg.GlamourMist,
            SoftBlurRadius = cfg.SoftBlurRadius,
            GradMap = cfg.GradMap,
            GmShadowR = cfg.GmShadowR, GmShadowG = cfg.GmShadowG, GmShadowB = cfg.GmShadowB,
            GmMidR = cfg.GmMidR, GmMidG = cfg.GmMidG, GmMidB = cfg.GmMidB,
            GmHighR = cfg.GmHighR, GmHighG = cfg.GmHighG, GmHighB = cfg.GmHighB,
            Dehaze = cfg.Dehaze,
            WaveAmt = cfg.WaveAmt, WaveFreq = cfg.WaveFreq, WavePhase = cfg.WavePhase,
            GlitchAmt = cfg.GlitchAmt, GlitchBlocks = cfg.GlitchBlocks,
            StShadowR = cfg.StShadowR, StShadowG = cfg.StShadowG, StShadowB = cfg.StShadowB,
            StHighR = cfg.StHighR, StHighG = cfg.StHighG, StHighB = cfg.StHighB,
            StBalance = cfg.StBalance, StAmount = cfg.StAmount,
            Clarity = cfg.Clarity,
            TiltAmt = cfg.TiltAmt, TiltFocus = cfg.TiltFocus, TiltRange = cfg.TiltRange,
            FlowAmt = cfg.FlowAmt, FlowScale = cfg.FlowScale, FlowSeed = cfg.FlowSeed,
            ScopeMode = cfg.ScopeMode, ScopeSplit = cfg.ScopeSplit, ScopeSoft = cfg.ScopeSoft,
            EdgeAura = cfg.EdgeAura, EdgeWidth = cfg.EdgeWidth, EdgeThreshold = cfg.EdgeThreshold,
            EdgeR = cfg.EdgeR, EdgeG = cfg.EdgeG, EdgeB = cfg.EdgeB,
            Iridescent = cfg.Iridescent, IridFreq = cfg.IridFreq, IridShift = cfg.IridShift,
            Prism = cfg.Prism,
            LeakAmt = cfg.LeakAmt, LeakAngle = cfg.LeakAngle,
            LeakR = cfg.LeakR, LeakG = cfg.LeakG, LeakB = cfg.LeakB,
            AnamAmount = cfg.AnamAmount, AnamThreshold = cfg.AnamThreshold, AnamLength = cfg.AnamLength,
            AnamR = cfg.AnamR, AnamG = cfg.AnamG, AnamB = cfg.AnamB,
            HlRecovery = cfg.HlRecovery, SubjectPop = cfg.SubjectPop,
            HaloAmount = cfg.HaloAmount, HaloSplit = cfg.HaloSplit,
            HaloR = cfg.HaloR, HaloG = cfg.HaloG, HaloB = cfg.HaloB,
            FrostAmount = cfg.FrostAmount, FrostCoverage = cfg.FrostCoverage, FrostFeather = cfg.FrostFeather,
            WashAmount = cfg.WashAmount, WashX = cfg.WashX, WashY = cfg.WashY,
            WashR = cfg.WashR, WashG = cfg.WashG, WashB = cfg.WashB,
            CausticsAmt = cfg.CausticsAmt, CausticsScale = cfg.CausticsScale,
            CausticsR = cfg.CausticsR, CausticsG = cfg.CausticsG, CausticsB = cfg.CausticsB,
            ChromaClean = cfg.ChromaClean, Denoise = cfg.Denoise, DenoiseEdge = cfg.DenoiseEdge,
            KuwaharaAmt = cfg.KuwaharaAmt, KuwaharaRadius = cfg.KuwaharaRadius,
            BgFill = cfg.BgFill, BgFillStart = cfg.BgFillStart, BgFillFeather = cfg.BgFillFeather,
            BgFillR = cfg.BgFillR, BgFillG = cfg.BgFillG, BgFillB = cfg.BgFillB,
            ShadowAmount = cfg.ShadowAmount, ShadowSpread = cfg.ShadowSpread, ShadowOffsetX = cfg.ShadowOffsetX, ShadowOffsetY = cfg.ShadowOffsetY,
            ShadowSoftness = cfg.ShadowSoftness, ShadowR = cfg.ShadowR, ShadowG = cfg.ShadowG, ShadowB = cfg.ShadowB,
            ShadowContact = cfg.ShadowContact, ShadowDepth = cfg.ShadowDepth,
            EdgeErode = cfg.EdgeErode, EdgeDespill = cfg.EdgeDespill, EdgeWrap = cfg.EdgeWrap, EdgeWrapWidth = cfg.EdgeWrapWidth,
            FilmRolloff = cfg.FilmRolloff, FilmToe = cfg.FilmToe, FilmSat = cfg.FilmSat,
            LensVig = cfg.LensVig, LensCornerSoft = cfg.LensCornerSoft, ChromaRadial = cfg.ChromaRadial,
            DitherAmt = cfg.Dither, Perceptual = cfg.PerceptualColor ? 1f : 0f,
            InkAmount = cfg.InkAmount, InkRadius = cfg.InkRadius, InkTau = cfg.InkTau,
            InkSoft = cfg.InkSoft, InkThresh = cfg.InkThresh, InkGate = cfg.InkGate,
            InkCoherence = cfg.InkCoherence, InkPaper = cfg.InkPaper,
            InkR = cfg.InkR, InkG = cfg.InkG, InkB = cfg.InkB, ZoneInk = cfg.ZoneInk,
            HalftoneAmt = cfg.HalftoneAmt, HalftonePitch = cfg.HalftonePitch,
            HalftoneAngle = cfg.HalftoneAngle, HalftoneSoft = cfg.HalftoneSoft,
            HalftoneMode = cfg.HalftoneMode, ZoneHalftone = cfg.ZoneHalftone,
            KuwaharaFlow = cfg.KuwaharaFlow,
            HtInkR = cfg.HtInkR, HtInkG = cfg.HtInkG, HtInkB = cfg.HtInkB,
            HtPaperR = cfg.HtPaperR, HtPaperG = cfg.HtPaperG, HtPaperB = cfg.HtPaperB,
            CelAmount = cfg.CelAmount, CelSteps = cfg.CelSteps, CelSoft = cfg.CelSoft,
            CelChroma = cfg.CelChroma, CelTint = cfg.CelTint,
            CelTintR = cfg.CelTintR, CelTintG = cfg.CelTintG, CelTintB = cfg.CelTintB,
            ZoneCel = cfg.ZoneCel,
            TechniAmount = cfg.TechniAmount, TechniPower = cfg.TechniPower,
            TechniNegR = cfg.TechniNegR, TechniNegG = cfg.TechniNegG, TechniNegB = cfg.TechniNegB,
            Techni2Amount = cfg.Techni2Amount, Techni2Color = cfg.Techni2Color,
            Techni2Bright = cfg.Techni2Bright, Techni2Sat = cfg.Techni2Sat,
            ZoneTechnicolor = cfg.ZoneTechnicolor,
            BackdropLightAmt = cfg.BackdropLightAmt, BackdropLightX = cfg.BackdropLightX,
            BackdropLightY = cfg.BackdropLightY, BackdropLightSize = cfg.BackdropLightSize,
            ZoneNear = cfg.ZoneNear, ZoneNearSoft = cfg.ZoneNearSoft, ZoneWet = cfg.ZoneWet, ZoneBeauty = cfg.ZoneBeauty,
            ZoneSkin = cfg.ZoneSkin, ZoneBacklight = cfg.ZoneBacklight, ZoneShadow = cfg.ZoneShadow, ZoneBokeh = cfg.ZoneBokeh,
            ZoneBgPush = cfg.ZoneBgPush, ZoneBgBlur = cfg.ZoneBgBlur,
            ZoneGobo = cfg.ZoneGobo, ZoneSpot = cfg.ZoneSpot, ZoneFrost = cfg.ZoneFrost, ZoneStylize = cfg.ZoneStylize,
            ZoneUnderwater = cfg.ZoneUnderwater, ZoneVhs = cfg.ZoneVhs, ZoneRim = cfg.ZoneRim, ZoneGround = cfg.ZoneGround,
            ZoneHalo = cfg.ZoneHalo, ZoneCb = cfg.ZoneCb, ZoneTeal = cfg.ZoneTeal, ZoneSplitTone = cfg.ZoneSplitTone,
            ZoneBleach = cfg.ZoneBleach, ZoneGradMap = cfg.ZoneGradMap,
            RimSplit = cfg.RimSplit, RimSplitAngle = cfg.RimSplitAngle,
            RimSplitOffset = cfg.RimSplitOffset, RimSplitSoft = cfg.RimSplitSoft,
            Rim2R = cfg.Rim2R, Rim2G = cfg.Rim2G, Rim2B = cfg.Rim2B,
            Backlight2R = cfg.Backlight2R, Backlight2G = cfg.Backlight2G, Backlight2B = cfg.Backlight2B,
            PatMat = cfg.PatMat, PatMatR = cfg.PatMatR, PatMatG = cfg.PatMatG, PatMatB = cfg.PatMatB,
            PatMatRough = cfg.PatMatRough, PatMatSheen = cfg.PatMatSheen,
            PatMatPos = cfg.PatMatPos, PatMatRange = cfg.PatMatRange,
            PatColOverride = cfg.PatColOverride ? 1 : 0,
            PatColR = cfg.PatColR, PatColG = cfg.PatColG, PatColB = cfg.PatColB,
            PatColMode = cfg.PatColMode, PatCol2R = cfg.PatCol2R, PatCol2G = cfg.PatCol2G, PatCol2B = cfg.PatCol2B,
            PatMatTint = cfg.PatMatTint,
            Cutout = cfg.DebugShowMatte && cfg.ExportTransparent ? 1 : 0,
            CutoutFeather = cfg.CutoutFeather, CutoutShrink = cfg.CutoutShrink,
            MaskShow = (cfg.PlacingMask >= 1 && cfg.PlacingMask <= PluginConfig.MaskCount)
                ? cfg.PlacingMask : Math.Clamp(cfg.MaskShowWhich, 1, PluginConfig.MaskCount),
            GradeMask = cfg.ZoneGrade,
            ZoneBgFill = cfg.ZoneBgFill, ZoneBackdrop = cfg.ZoneBackdrop,
            ZoneFog = cfg.ZoneFog, ZoneGlow = cfg.ZoneGlow, ZoneFinal = cfg.ZoneFinal,
            FrameBreakOut = cfg.MaskBreakOut ? 1 : 0,
            CutoutMasks = cfg.LiveMaskBits(cfg.ExportCutoutMasks), CutoutSubject = cfg.ExportCutoutSubject ? 1 : 0,
            FrameFlags = (cfg.MaskFramesStacked ? 1 : 0) | (cfg.MaskOutlineBehind ? 2 : 0),
            FrameFillR = cfg.MaskFillR, FrameFillG = cfg.MaskFillG, FrameFillB = cfg.MaskFillB, FrameFillA = cfg.MaskFillA,
            RegionMask = 0, RegionOpacity = 1f,
            EnFinal = cfg.EnFinalGrade ? 1 : 0, FinalExposure = cfg.FinalExposure,
            FinalContrast = cfg.FinalContrast, FinalSat = cfg.FinalSat,
            FinalTemp = cfg.FinalTemp, FinalLift = cfg.FinalLift,
            FinalGamma = cfg.FinalGamma, FinalGain = cfg.FinalGain,
            GroundMode = cfg.GroundMode, GroundCastAngle = cfg.GroundCastAngle,
            GroundCastLen = cfg.GroundCastLen,
            BgBPatColOverride = cfg.BgBPatColOverride ? 1 : 0, BgBPatColMode = cfg.BgBPatColMode, BgBPatColR = cfg.BgBPatColR, BgBPatColG = cfg.BgBPatColG,
            BgBPatColB = cfg.BgBPatColB, BgBPatCol2R = cfg.BgBPatCol2R, BgBPatCol2G = cfg.BgBPatCol2G, BgBPatCol2B = cfg.BgBPatCol2B,
            BgBPatCol3R = cfg.BgBPatCol3R, BgBPatCol3G = cfg.BgBPatCol3G, BgBPatCol3B = cfg.BgBPatCol3B, BgBPatCol4R = cfg.BgBPatCol4R,
            BgBPatCol4G = cfg.BgBPatCol4G, BgBPatCol4B = cfg.BgBPatCol4B, BgBPatCol5R = cfg.BgBPatCol5R, BgBPatCol5G = cfg.BgBPatCol5G,
            BgBPatCol5B = cfg.BgBPatCol5B, BgBPatMat = cfg.BgBPatMat, BgBPatMatR = cfg.BgBPatMatR, BgBPatMatG = cfg.BgBPatMatG,
            BgBPatMatB = cfg.BgBPatMatB, BgBPatMatTint = cfg.BgBPatMatTint,
            PatCol3R = cfg.PatCol3R, PatCol3G = cfg.PatCol3G, PatCol3B = cfg.PatCol3B,
            PatCol4R = cfg.PatCol4R, PatCol4G = cfg.PatCol4G, PatCol4B = cfg.PatCol4B,
            PatCol5R = cfg.PatCol5R, PatCol5G = cfg.PatCol5G, PatCol5B = cfg.PatCol5B,
            BgStyle = cfg.BgStyle, BgScale = cfg.BgScale, BgAngle = cfg.BgAngle, BgGrain = cfg.BgGrain,
            BgWarp = cfg.BgWarp, BgWarpAmt = cfg.BgWarpAmt, BgWarpScale = cfg.BgWarpScale,
            BgWarpAmt2 = cfg.BgWarpAmt2, BgWarpScale2 = cfg.BgWarpScale2,
            BgWarpX = cfg.BgWarpX, BgWarpY = cfg.BgWarpY,
            BgOffX = cfg.BgOffX, BgOffY = cfg.BgOffY, BgScaleY = cfg.BgScaleY, BgSharp = cfg.BgSharp,
            BgMidR = cfg.BgMidR, BgMidG = cfg.BgMidG, BgMidB = cfg.BgMidB,
            BgMetallic = cfg.BgMetallic, BgRoughness = cfg.BgRoughness, BgSpecular = cfg.BgSpecular,
            BgNormal = cfg.BgNormal, BgFresnel = cfg.BgFresnel,
            BgLightX = cfg.BgLightX, BgLightY = cfg.BgLightY, BgLightZ = cfg.BgLightZ, BgLightInt = cfg.BgLightInt,
            BgCol4R = cfg.BgCol4R, BgCol4G = cfg.BgCol4G, BgCol4B = cfg.BgCol4B, BgFbm = cfg.BgFbm,
            BgStars = cfg.BgStars, BgStarDensity = cfg.BgStarDensity, BgStarSize = cfg.BgStarSize, BgGlow = cfg.BgGlow,
            BgVignette = cfg.BgVignette, BgVignetteSize = cfg.BgVignetteSize, BgHueVar = cfg.BgHueVar, BgBright = cfg.BgBright,
            BgNebWarp = cfg.BgNebWarp, BgNebContrast = cfg.BgNebContrast, BgVoidCore = cfg.BgVoidCore, BgVoidRing = cfg.BgVoidRing,
            BgTwist = cfg.BgTwist, BgHaze = cfg.BgHaze, BgSparkle = cfg.BgSparkle, BgDisperse = cfg.BgDisperse,
            BgRingWidth = cfg.BgRingWidth, BgRing2 = cfg.BgRing2, BgEmbers = cfg.BgEmbers, BgFlow = cfg.BgFlow,
            BgCol5R = cfg.BgCol5R, BgCol5G = cfg.BgCol5G, BgCol5B = cfg.BgCol5B,
            BgCol6R = cfg.BgCol6R, BgCol6G = cfg.BgCol6G, BgCol6B = cfg.BgCol6B, BgEmberSize = cfg.BgEmberSize,
            BgPad0 = cfg.BgKeepVfx,
            VhsStatic = cfg.VhsStatic, VhsScan = cfg.VhsScan, VhsScanCount = cfg.VhsScanCount, VhsDropout = cfg.VhsDropout,
            VhsRoll = cfg.VhsRoll, VhsRollPos = cfg.VhsRollPos, VhsDesat = cfg.VhsDesat, VhsVignette = cfg.VhsVignette,
            BgReflect = cfg.BgReflect, BgMatDisp = cfg.BgMatDisp, BgAniso = cfg.BgAniso, BgEnvSharp = cfg.BgEnvSharp,
            BgEnvR = cfg.BgEnvR, BgEnvG = cfg.BgEnvG, BgEnvB = cfg.BgEnvB, BgClearcoat = cfg.BgClearcoat,
            BgCausticAmt = cfg.BgCausticAmt, BgShafts = cfg.BgShafts, BgBubbles = cfg.BgBubbles,
            UwTint = cfg.UwTint, UwTintR = cfg.UwTintR, UwTintG = cfg.UwTintG, UwTintB = cfg.UwTintB,
            UwCaustic = cfg.UwCaustic, UwMotes = cfg.UwMotes, UwShafts = cfg.UwShafts, UwFog = cfg.UwFog,
            GroundLevel = cfg.GroundLevel, GroundShadow = cfg.GroundShadow, GroundRipple = cfg.GroundRipple,
            GroundTintR = cfg.GroundTintR, GroundTintG = cfg.GroundTintG, GroundTintB = cfg.GroundTintB,
            GroundShadowX = cfg.GroundShadowX, GroundShadowY = cfg.GroundShadowY, GroundShadowW = cfg.GroundShadowW, GroundShadowH = cfg.GroundShadowH,
            BgGradType = cfg.BgGradType, BgPatMode = cfg.BgPatMode, BgPatStrength = cfg.BgPatStrength, BgPatAngle = cfg.BgPatAngle,
            UnivBase = cfg.UnivBase, UnivNoise = cfg.UnivNoise, UnivPattern = cfg.UnivPattern, UnivBlend = cfg.UnivBlend,
            UnivNoiseAmt = cfg.UnivNoiseAmt, UnivNoiseScale = cfg.UnivNoiseScale, UnivWarp = cfg.UnivWarp, UnivDetail = cfg.UnivDetail,
            AnimSpeed = 1f,
            HudIntensity = cfg.HudIntensity, HudR = cfg.HudR, HudG = cfg.HudG, HudB = cfg.HudB,
            HudReticle = cfg.HudReticle, HudRadar = cfg.HudRadar, HudScanline = cfg.HudScanline, HudHex = cfg.HudHex,
            HudChroma = cfg.HudChroma, HudFlicker = cfg.HudFlicker, HudScale = cfg.HudScale, HudFrame = cfg.HudFrame,
            BgBTopR = cfg.BgBTopR, BgBTopG = cfg.BgBTopG, BgBTopB = cfg.BgBTopB, BgBBotR = cfg.BgBBotR,
            BgBBotG = cfg.BgBBotG, BgBBotB = cfg.BgBBotB, BgBStyle = cfg.BgBStyle, BgBScale = cfg.BgBScale,
            BgBAngle = cfg.BgBAngle, BgBGrain = cfg.BgBGrain, BgBWarp = cfg.BgBWarp, BgBWarpAmt = cfg.BgBWarpAmt,
            BgBWarpScale = cfg.BgBWarpScale, BgBOffX = cfg.BgBOffX, BgBOffY = cfg.BgBOffY, BgBScaleY = cfg.BgBScaleY,
            BgBSharp = cfg.BgBSharp, BgBWarpX = cfg.BgBWarpX, BgBWarpY = cfg.BgBWarpY, BgBWarpAmt2 = cfg.BgBWarpAmt2,
            BgBWarpScale2 = cfg.BgBWarpScale2, BgBMidR = cfg.BgBMidR, BgBMidG = cfg.BgBMidG, BgBMidB = cfg.BgBMidB,
            BgBMetallic = cfg.BgBMetallic, BgBRoughness = cfg.BgBRoughness, BgBSpecular = cfg.BgBSpecular, BgBNormal = cfg.BgBNormal,
            BgBFresnel = cfg.BgBFresnel, BgBLightX = cfg.BgBLightX, BgBLightY = cfg.BgBLightY, BgBLightZ = cfg.BgBLightZ,
            BgBLightInt = cfg.BgBLightInt, BgBCol4R = cfg.BgBCol4R, BgBCol4G = cfg.BgBCol4G, BgBCol4B = cfg.BgBCol4B,
            BgBFbm = cfg.BgBFbm, BgBStars = cfg.BgBStars, BgBStarDensity = cfg.BgBStarDensity, BgBStarSize = cfg.BgBStarSize,
            BgBGlow = cfg.BgBGlow, BgBHueVar = cfg.BgBHueVar, BgBNebWarp = cfg.BgBNebWarp, BgBNebContrast = cfg.BgBNebContrast,
            BgBTwist = cfg.BgBTwist, BgBHaze = cfg.BgBHaze, BgBSparkle = cfg.BgBSparkle, BgBDisperse = cfg.BgBDisperse,
            BgBEmbers = cfg.BgBEmbers, BgBFlow = cfg.BgBFlow, BgBCol5R = cfg.BgBCol5R, BgBCol5G = cfg.BgBCol5G,
            BgBCol5B = cfg.BgBCol5B, BgBCol6R = cfg.BgBCol6R, BgBCol6G = cfg.BgBCol6G, BgBCol6B = cfg.BgBCol6B,
            BgBEmberSize = cfg.BgBEmberSize, BgBReflect = cfg.BgBReflect, BgBMatDisp = cfg.BgBMatDisp, BgBAniso = cfg.BgBAniso,
            BgBEnvSharp = cfg.BgBEnvSharp, BgBEnvR = cfg.BgBEnvR, BgBEnvG = cfg.BgBEnvG, BgBEnvB = cfg.BgBEnvB,
            BgBClearcoat = cfg.BgBClearcoat, BgBGradType = cfg.BgBGradType, BgBPatMode = cfg.BgBPatMode, BgBPatStrength = cfg.BgBPatStrength,
            BgBPatAngle = cfg.BgBPatAngle, BgBUnivBase = cfg.BgBUnivBase, BgBUnivNoise = cfg.BgBUnivNoise, BgBUnivPattern = cfg.BgBUnivPattern,
            BgBUnivBlend = cfg.BgBUnivBlend, BgBUnivNoiseAmt = cfg.BgBUnivNoiseAmt, BgBUnivNoiseScale = cfg.BgBUnivNoiseScale, BgBUnivWarp = cfg.BgBUnivWarp,
            BgBUnivDetail = cfg.BgBUnivDetail, BgBPad0 = cfg.BgBPad0, BgBPad1 = cfg.BgBPad1, BgBPad2 = cfg.BgBPad2,
            BlendMode = cfg.BlendMode, BlendAngle = cfg.BlendAngle, BlendOffset = cfg.BlendOffset, BlendCx = cfg.BlendCx,
            BlendCy = cfg.BlendCy, BlendRadius = cfg.BlendRadius, BlendEllipse = cfg.BlendEllipse, BlendDepthSplit = cfg.BlendDepthSplit,
            BlendDepthRef = cfg.BlendDepthRef, BlendDepthBend = cfg.BlendDepthBend, BlendFeather = cfg.BlendFeather, BlendNoiseAmt = cfg.BlendNoiseAmt,
            BlendNoiseScale = cfg.BlendNoiseScale, BlendMatch = cfg.BlendMatch, BlendMix = cfg.BlendMix, BlendMixLevel = cfg.BlendMixLevel,
            UnivHorizon = cfg.UnivHorizon, UnivGround = cfg.UnivGround, UnivOrb = cfg.UnivOrb, UnivOrbX = cfg.UnivOrbX, UnivOrbY = cfg.UnivOrbY, UnivOrbSize = cfg.UnivOrbSize, UnivRidges = cfg.UnivRidges, UnivParticle = cfg.UnivParticle,
            BgBUnivHorizon = cfg.BgBUnivHorizon, BgBUnivGround = cfg.BgBUnivGround, BgBUnivOrb = cfg.BgBUnivOrb, BgBUnivOrbX = cfg.BgBUnivOrbX, BgBUnivOrbY = cfg.BgBUnivOrbY, BgBUnivOrbSize = cfg.BgBUnivOrbSize, BgBUnivRidges = cfg.BgBUnivRidges, BgBUnivParticle = cfg.BgBUnivParticle,
            UnivCaustic = cfg.UnivCaustic, UnivShafts = cfg.UnivShafts,
            BgBUnivCaustic = cfg.BgBUnivCaustic, BgBUnivShafts = cfg.BgBUnivShafts,
            UnivPatBlend = cfg.UnivPatBlend, UnivPatStrength = cfg.UnivPatStrength,
            BgBUnivPatBlend = cfg.BgBUnivPatBlend, BgBUnivPatStrength = cfg.BgBUnivPatStrength,
            WetAmount = cfg.WetAmount, WetShine = cfg.WetShine, WetRough = cfg.WetRough, WetDeepen = cfg.WetDeepen, WetDroplets = cfg.WetDroplets, WetLightX = cfg.WetLightX, WetLightY = cfg.WetLightY, WetDepth = cfg.WetDepth,
            WetHighlight = cfg.WetHighlight, WetFresnel = cfg.WetFresnel, WetDropSize = cfg.WetDropSize, WetDropDensity = cfg.WetDropDensity, WetDropTrail = cfg.WetDropTrail,
            WetShape = cfg.WetShape, WetReflect = cfg.WetReflect, WetRuns = cfg.WetRuns, WetRunLen = cfg.WetRunLen,
            WetCover = cfg.WetCover, WetRefract = cfg.WetRefract,
            MistAmount = cfg.MistAmount, MistThick = cfg.MistThick, MistTop = cfg.MistTop, MistFall = Math.Max(cfg.MistFall, 0.05f),
            MistHorizon = cfg.MistHorizon, MistWisps = cfg.MistWisps, MistScale = cfg.MistScale, MistDrift = cfg.MistDrift,
            MistR = cfg.MistR, MistG = cfg.MistG, MistB = cfg.MistB, MistGlow = cfg.MistGlow,
            MistSoften = cfg.MistSoften, MistSunX = cfg.MistSunX, MistSunY = cfg.MistSunY, MistSun = cfg.MistSun,
            MistStart = cfg.MistStart, MistStretch = cfg.MistStretch, ZoneMist = cfg.ZoneMist,
            EnForeground = cfg.EnForegroundOn ? 1 : 0, FgPlaceMode = cfg.FgPlaceMode, FgPlaceSoft = cfg.FgPlaceSoft, FgPlaceSize = cfg.FgPlaceSize,
            FgPlaceAngle = cfg.FgPlaceAngle, FgOpacity = cfg.FgOpacity, FgBlendMode = cfg.FgBlendMode, FgDepthGate = cfg.FgDepthGate,
            FgSeamMode = cfg.FgSeamMode, FgSeamAngle = cfg.FgSeamAngle, FgSeamOffset = cfg.FgSeamOffset, FgSeamCx = cfg.FgSeamCx,
            FgSeamCy = cfg.FgSeamCy, FgSeamRadius = cfg.FgSeamRadius, FgSeamEllipse = cfg.FgSeamEllipse, FgSeamDepthSplit = cfg.FgSeamDepthSplit,
            FgSeamDepthRef = cfg.FgSeamDepthRef, FgSeamDepthBend = cfg.FgSeamDepthBend, FgSeamFeather = cfg.FgSeamFeather, FgSeamNoiseAmt = cfg.FgSeamNoiseAmt,
            FgSeamNoiseScale = cfg.FgSeamNoiseScale, FgSeamMix = cfg.FgSeamMix, FgSeamMixLevel = cfg.FgSeamMixLevel, FgSeamMatch = cfg.FgSeamMatch,
            GoboPattern = cfg.GoboPattern, GoboAmount = cfg.GoboAmount, GoboScale = cfg.GoboScale, GoboAngle = cfg.GoboAngle,
            GoboSoft = cfg.GoboSoft, BeautyAmount = cfg.BeautyAmount, BeautyRadius = cfg.BeautyRadius, BeautyGlow = cfg.BeautyGlow,
            SkinWarmth = cfg.SkinWarmth, SkinFlush = cfg.SkinFlush, SkinTintR = cfg.SkinTintR, SkinTintG = cfg.SkinTintG,
            SkinTintB = cfg.SkinTintB, BacklightAmount = cfg.BacklightAmount, BacklightWidth = cfg.BacklightWidth, BacklightR = cfg.BacklightR,
            BacklightG = cfg.BacklightG, BacklightB = cfg.BacklightB, SpotAmount = cfg.SpotAmount, SpotX = cfg.SpotX,
            SpotY = cfg.SpotY, SpotRadius = cfg.SpotRadius, SpotEllipse = cfg.SpotEllipse, SpotSoft = cfg.SpotSoft,
            SpotAngle = cfg.SpotAngle, SpotWarm = cfg.SpotWarm, ParticleType = cfg.ParticleType, ParticleAmount = cfg.ParticleAmount,
            ParticleSize = cfg.ParticleSize, ParticleFall = cfg.ParticleFall, ParticleR = cfg.ParticleR, ParticleG = cfg.ParticleG,
            ParticleB = cfg.ParticleB, BokehShape = cfg.BokehShape, BokehAmount = cfg.BokehAmount,
            ParticleSoft = cfg.ParticleSoft, ParticleTumble = cfg.ParticleTumble,
            ParticleBlend = cfg.ParticleSolid ? 1 : 0,
            BokehDensity = cfg.BokehDensity, BokehRim = cfg.BokehRim,
            BokehCatEye = cfg.BokehCatEye, BokehThreshold = cfg.BokehThreshold,
            BokehBlades = cfg.BokehBlades, BokehRotate = cfg.BokehRotate,
            BokehSource = cfg.BokehSource, BokehHueVar = cfg.BokehHueVar,
            BokehR = cfg.BokehR, BokehG = cfg.BokehG, BokehB = cfg.BokehB,
            Time = time,
            Bypass = cfg.Bypass ? 1 : 0,
        };
        unsafe
        {
            for (int mi = 0; mi < PluginConfig.MaskCount; mi++)
            {
                int o = mi * 8, mode = cfg.MaskMode(mi);
                p.MaskP[o] = mode; p.MaskP[o + 1] = cfg.MaskCx(mi); p.MaskP[o + 2] = cfg.MaskCy(mi); p.MaskP[o + 3] = cfg.MaskSize(mi);
                p.MaskP[o + 4] = cfg.MaskEllipse(mi); p.MaskP[o + 5] = cfg.MaskAngle(mi);
                p.MaskP[o + 6] = cfg.MaskFeather(mi); p.MaskP[o + 7] = cfg.MaskInvert(mi) ? 1f : 0f;
                var (outR, outG, outB) = cfg.MaskOutColor(mi);
                p.MaskF[o] = cfg.MaskFrame(mi) && mode != 0 ? 1f : 0f;
                p.MaskF[o + 1] = cfg.MaskOutline(mi);
                p.MaskF[o + 2] = outR; p.MaskF[o + 3] = outG; p.MaskF[o + 4] = outB;
                p.MaskF[o + 5] = cfg.MaskFrameRank(mi);
                p.MaskF[o + 6] = Math.Clamp(cfg.MaskOutGlow(mi), 0f, 1f);
                p.MaskF[o + 7] = Math.Clamp(cfg.MaskShadow(mi), 0f, 1f);
                int x = mi * 12;
                p.MaskX[x] = cfg.MaskSides(mi); p.MaskX[x + 1] = cfg.MaskDetail(mi);
                p.MaskX[x + 2] = cfg.MaskRound(mi); p.MaskX[x + 3] = Math.Max(cfg.MaskRough(mi), 0f);
                p.MaskX[x + 4] = cfg.MaskRoughScale(mi); p.MaskX[x + 5] = 1f - Math.Clamp(cfg.MaskStrength(mi), 0f, 1f);
                p.MaskX[x + 6] = cfg.MaskDepthLimit(mi); p.MaskX[x + 7] = cfg.MaskMirror(mi);
                p.MaskX[x + 8] = cfg.MaskEdge(mi);
            }
        }
        if (cfg.EnElements)
            unsafe { for (int k = 0; k < 8 * PluginConfig.ElemStride; k++) p.Elem[k] = cfg.Elem[k]; }
        if (cfg.EnForegroundOn && cfg.FgField != null)
            unsafe { int n = Math.Min(224, cfg.FgField.Length); for (int k = 0; k < n; k++) p.FgField[k] = cfg.FgField[k]; }
        unsafe
        {
            for (int n = 0; n < 2; n++)
            {
                bool on = n == 0 ? cfg.EnLiq1 : cfg.EnLiq2;
                on = false;
                if (!on) continue;
                float[] v = n == 0
                    ? new[] { cfg.Liq1Amount, cfg.Liq1R, cfg.Liq1G, cfg.Liq1B,
                              cfg.Liq1Coat, cfg.Liq1Splatter, cfg.Liq1Drips, cfg.Liq1OnLens ? 1f : 0f,
                              cfg.Liq1Opacity, cfg.Liq1Gloss, cfg.Liq1Dry, cfg.Liq1Glow,
                              cfg.Liq1Size, cfg.Liq1Seed, cfg.Liq1RunLength, cfg.Liq1Spread,
                              cfg.Liq1FocusX, cfg.Liq1FocusY, cfg.ZoneLiq1, LiquidPaint.OnCharacter(cfg.ZoneLiq1, cfg.Liq1OnLens, cfg.Liq1AtPoint) ? cfg.Liq1Around : cfg.Liq1Depth,
                              cfg.Liq1Spray, cfg.Liq1Paint.Length > 0 ? 1f : 0f, Painting.Revision(cfg.Liq1Paint, cfg.Liq1Tips), cfg.Liq1Thickness,
                              cfg.Liq1Stick, cfg.Liq1PaintDrips, cfg.Liq1PaintRun,
                              (cfg.Liq1AtPoint ? 1f : 0f) + (cfg.Liq1ShowWhere ? 2f : 0f) + (LiquidPaint.OnCharacter(cfg.ZoneLiq1, cfg.Liq1OnLens, cfg.Liq1AtPoint) ? 4f : 0f) + (cfg.Liq1Picked ? 8f : 0f) }
                    : new[] { cfg.Liq2Amount, cfg.Liq2R, cfg.Liq2G, cfg.Liq2B,
                              cfg.Liq2Coat, cfg.Liq2Splatter, cfg.Liq2Drips, cfg.Liq2OnLens ? 1f : 0f,
                              cfg.Liq2Opacity, cfg.Liq2Gloss, cfg.Liq2Dry, cfg.Liq2Glow,
                              cfg.Liq2Size, cfg.Liq2Seed, cfg.Liq2RunLength, cfg.Liq2Spread,
                              cfg.Liq2FocusX, cfg.Liq2FocusY, cfg.ZoneLiq2, LiquidPaint.OnCharacter(cfg.ZoneLiq2, cfg.Liq2OnLens, cfg.Liq2AtPoint) ? cfg.Liq2Around : cfg.Liq2Depth,
                              cfg.Liq2Spray, cfg.Liq2Paint.Length > 0 ? 1f : 0f, Painting.Revision(cfg.Liq2Paint, cfg.Liq2Tips), cfg.Liq2Thickness,
                              cfg.Liq2Stick, cfg.Liq2PaintDrips, cfg.Liq2PaintRun,
                              (cfg.Liq2AtPoint ? 1f : 0f) + (cfg.Liq2ShowWhere ? 2f : 0f) + (LiquidPaint.OnCharacter(cfg.ZoneLiq2, cfg.Liq2OnLens, cfg.Liq2AtPoint) ? 4f : 0f) + (cfg.Liq2Picked ? 8f : 0f) };
                for (int k = 0; k < 28; k++) p.Liq[n * 28 + k] = v[k];
            }
        }
        unsafe
        {
            for (int L = 0; L < 2; L++)
            {
                bool on = L == 0 ? cfg.EnPaint1 : cfg.EnPaint2;
                var dabs = L == 0 ? cfg.Paint1Dabs : cfg.Paint2Dabs;
                if (!on || dabs.Length == 0) continue;
                int o = L * 12;
                p.PaintL[o] = Math.Clamp(L == 0 ? cfg.Paint1Opacity : cfg.Paint2Opacity, 0f, 1f);
                p.PaintL[o + 1] = L == 0 ? cfg.Paint1Depth : cfg.Paint2Depth;
                p.PaintL[o + 2] = Math.Max(L == 0 ? cfg.Paint1DepthSoft : cfg.Paint2DepthSoft, 0.0005f);
                p.PaintL[o + 3] = L == 0 ? cfg.Paint1Blend : cfg.Paint2Blend;
                p.PaintL[o + 4] = L == 0 ? cfg.Paint1Glow : cfg.Paint2Glow;
                p.PaintL[o + 5] = L == 0 ? cfg.Paint1GlowSize : cfg.Paint2GlowSize;
                p.PaintL[o + 6] = (L == 0 ? cfg.Paint1InScene : cfg.Paint2InScene) ? 1f : 0f;
                p.PaintL[o + 7] = L == 0 ? cfg.Paint1Soften : cfg.Paint2Soften;
                p.PaintL[o + 8] = PaintUpload.Shown(L);
            }
        }
        p.SkyAmount = cfg.EnSky && cfg.SkyName.Length > 0 ? Math.Clamp(cfg.SkyAmount, 0f, 1f) : 0f;
        p.SkyReach = cfg.SkyReach; p.SkyEdge = cfg.SkyEdge; p.SkyScale = cfg.SkyScale;
        p.SkyOffX = cfg.SkyOffX; p.SkyOffY = cfg.SkyOffY; p.SkyFlip = cfg.SkyFlip ? 1f : 0f; p.SkyAspect = SkyUpload.Aspect;
        p.SkyBright = cfg.SkyBright; p.SkyMatch = cfg.SkyMatch; p.SkyBlur = cfg.SkyBlur; p.SkyRev = SkyUpload.Rev;
        p.SkyTemp = cfg.SkyTemp; p.SkyWrap = cfg.SkyWrap; p.ZoneSky = cfg.ZoneSky;
        p.LvAmount = cfg.EnLevels ? Math.Clamp(cfg.LvAmount, 0f, 1f) : 0f;
        p.LvInBlack = cfg.LvInBlack; p.LvInWhite = cfg.LvInWhite; p.LvGamma = cfg.LvGamma;
        p.LvOutBlack = cfg.LvOutBlack; p.LvOutWhite = cfg.LvOutWhite; p.ZoneLevels = cfg.ZoneLevels;
        p.CdlAmount = cfg.EnCdl ? Math.Clamp(cfg.CdlAmount, 0f, 1f) : 0f;
        p.CdlSlopeR = cfg.CdlSlopeR; p.CdlSlopeG = cfg.CdlSlopeG; p.CdlSlopeB = cfg.CdlSlopeB;
        p.CdlOffR = cfg.CdlOffR; p.CdlOffG = cfg.CdlOffG; p.CdlOffB = cfg.CdlOffB;
        p.CdlPowR = Math.Max(cfg.CdlPowR, 0.01f); p.CdlPowG = Math.Max(cfg.CdlPowG, 0.01f); p.CdlPowB = Math.Max(cfg.CdlPowB, 0.01f);
        p.CdlSat = cfg.CdlSat; p.ZoneCdl = cfg.ZoneCdl;
        p.PalAmount = cfg.EnPal ? Math.Clamp(cfg.PalAmount, 0f, 1f) : 0f;
        p.PalCount = Math.Clamp(cfg.PalCount, 0, 32); p.PalDither = cfg.PalDither; p.PalPixel = Math.Clamp(cfg.PalPixel, 1f, 64f);
        p.ZonePal = cfg.ZonePal;
        unsafe
        {
            var pc = cfg.PalColors ?? Array.Empty<float>();
            for (int k = 0; k < 32; k++)
            {
                p.Pal[k * 4] = k * 3 + 2 < pc.Length ? pc[k * 3] : 0f;
                p.Pal[k * 4 + 1] = k * 3 + 2 < pc.Length ? pc[k * 3 + 1] : 0f;
                p.Pal[k * 4 + 2] = k * 3 + 2 < pc.Length ? pc[k * 3 + 2] : 0f;
                p.Pal[k * 4 + 3] = 1f;
            }
        }
        p.FlareAmount = cfg.EnFlare ? Math.Clamp(cfg.FlareAmount, 0f, 2f) : 0f;
        p.FlareX = cfg.FlareX; p.FlareY = cfg.FlareY; p.FlareSize = cfg.FlareSize;
        p.FlareR = cfg.FlareR; p.FlareG = cfg.FlareG; p.FlareB = cfg.FlareB; p.FlareGhosts = cfg.FlareGhosts;
        p.FlareStar = cfg.FlareStar; p.FlareRays = cfg.FlareRays; p.FlareHalo = cfg.FlareHalo; p.ZoneFlare = cfg.ZoneFlare;
        p.PatAmount = cfg.EnPattern && cfg.PatternName.Length > 0 ? Math.Clamp(cfg.PatternAmount, 0f, 1f) : 0f;
        p.PatScale = cfg.PatternScale; p.PatBlend = cfg.PatternBlend; p.PatMono = cfg.PatternMono ? 1f : 0f;
        p.ZonePat = cfg.ZonePattern; p.PatRev = PatternUpload.Rev; p.PatAspect = PatternUpload.Aspect; p.PatContrast = cfg.PatternContrast;
        p.GoAmount = cfg.EnGradOver && cfg.GradOverStops.Length >= 8 ? Math.Clamp(cfg.GradOverAmount, 0f, 1f) : 0f;
        p.GoType = cfg.GradOverType; p.GoAngle = cfg.GradOverAngle; p.GoPos = cfg.GradOverPos;
        p.GoLength = cfg.GradOverLength; p.GoCx = cfg.GradOverCx; p.GoCy = cfg.GradOverCy; p.GoBlend = cfg.GradOverBlend;
        p.ZoneGo = cfg.ZoneGradOver; p.GoReverse = cfg.GradOverReverse ? 1f : 0f; p.GoPad0 = GradeUpload.StripRev;
        p.LutSize = GradeUpload.LutSize;
        p.LutAmount = cfg.EnLut && p.LutSize > 1 ? Math.Clamp(cfg.LutAmount, 0f, 1f) : 0f;
        p.ZoneLut = cfg.ZoneLut; p.LutRev = GradeUpload.LutRev;
        p.CurvesAmount = cfg.EnCurves ? Math.Clamp(cfg.CurvesAmount, 0f, 1f) : 0f;
        p.ZoneCurves = cfg.ZoneCurves; p.StripRev = GradeUpload.StripRev;
        p.GradStripOn = cfg.GradMapStops.Length >= 8 ? 1f : 0f;
        p.BwAmount = cfg.EnBw ? Math.Clamp(cfg.BwAmount, 0f, 1f) : 0f;
        p.BwReds = cfg.BwReds; p.BwYellows = cfg.BwYellows; p.BwGreens = cfg.BwGreens;
        p.BwCyans = cfg.BwCyans; p.BwBlues = cfg.BwBlues; p.BwMagentas = cfg.BwMagentas; p.ZoneBw = cfg.ZoneBw;
        p.BwTintR = cfg.BwTintR; p.BwTintG = cfg.BwTintG; p.BwTintB = cfg.BwTintB; p.BwTintAmt = cfg.BwTint;
        GateGroups(ref p, cfg);
        return p;
    }

    private static float AspectRatio(int a) => a switch
    {
        1 => 16f / 9f, 2 => 3f / 2f, 3 => 4f / 3f, 4 => 1f,
        5 => 4f / 5f, 6 => 9f / 16f, 7 => 21f / 9f, _ => -1f,
    };
    public static readonly string[] AspectNames = { "Full (native)", "16:9", "3:2", "4:3", "1:1 square", "4:5 portrait", "9:16 tall", "21:9 cinema" };

    private static (float x0, float y0, float x1, float y1) CropFrac(int aspect, float vpAspect)
    {
        float target = AspectRatio(aspect);
        if (target <= 0f) return (0f, 0f, 1f, 1f);
        if (target > vpAspect) { float h = vpAspect / target, y = (1f - h) * 0.5f; return (0f, y, 1f, y + h); }
        float w = target / vpAspect, x = (1f - w) * 0.5f; return (x, 0f, x + w, 1f);
    }

    private void DrawGuides(PluginConfig cfg)
    {
        if (!_gate.IsActive) return;
        bool wantFrame = cfg.ExportAspect != 0 && cfg.ShowExportFrame;
        bool wantBorder = cfg.EnFrame;
        if (!cfg.ShowGuides && !wantFrame && !wantBorder) return;

        var vp = ImGui.GetMainViewport();
        var dl = ImGui.GetForegroundDrawList(vp);
        Vector2 o = vp.Pos, s = vp.Size;
        var (fx0, fy0, fx1, fy1) = CropFrac(cfg.ExportAspect, s.X / s.Y);
        float rx0 = o.X + s.X * fx0, ry0 = o.Y + s.Y * fy0, rx1 = o.X + s.X * fx1, ry1 = o.Y + s.Y * fy1;

        if (wantFrame)
        {
            uint dark = ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.5f));
            if (fy0 > 0f) dl.AddRectFilled(new Vector2(o.X, o.Y), new Vector2(o.X + s.X, ry0), dark);
            if (fy1 < 1f) dl.AddRectFilled(new Vector2(o.X, ry1), new Vector2(o.X + s.X, o.Y + s.Y), dark);
            if (fx0 > 0f) dl.AddRectFilled(new Vector2(o.X, ry0), new Vector2(rx0, ry1), dark);
            if (fx1 < 1f) dl.AddRectFilled(new Vector2(rx1, ry0), new Vector2(o.X + s.X, ry1), dark);
            dl.AddRect(new Vector2(rx0, ry0), new Vector2(rx1, ry1), ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.6f)), 0f, ImDrawFlags.None, 1.5f);
        }

        if (wantBorder)
        {
            float shortPx = Math.Min(rx1 - rx0, ry1 - ry0);
            float pr = Math.Clamp(cfg.FrameCorner, 0f, 0.5f) * shortPx;
            uint matC = ImGui.ColorConvertFloat4ToU32(new Vector4(cfg.FrameMatR, cfg.FrameMatG, cfg.FrameMatB, 0.92f));
            if (cfg.FrameMat > 0f)
            {
                float m = cfg.FrameMat * shortPx;
                float bw = m * Math.Clamp(cfg.FrameBottom, 0f, 1f);
                float ox0 = rx0 - m, oy0 = ry0 - m, ox1 = rx1 + m, oy1 = ry1 + m + bw;
                dl.AddRectFilled(new Vector2(ox0, oy0), new Vector2(ox1, ry0), matC);
                dl.AddRectFilled(new Vector2(ox0, ry1), new Vector2(ox1, oy1), matC);
                dl.AddRectFilled(new Vector2(ox0, ry0), new Vector2(rx0, ry1), matC);
                dl.AddRectFilled(new Vector2(rx1, ry0), new Vector2(ox1, ry1), matC);
                dl.AddRect(new Vector2(ox0, oy0), new Vector2(ox1, oy1),
                           ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.35f)),
                           Math.Clamp(cfg.FrameOuterCorner, 0f, 0.5f) * shortPx, ImDrawFlags.None, 1.5f);
            }
            if (pr > 0.5f)
                dl.AddRect(new Vector2(rx0, ry0), new Vector2(rx1, ry1),
                           ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.5f)), pr, ImDrawFlags.None, 2f);
        }

        if (cfg.ShowGuides)
        {
            float fw = rx1 - rx0, fh = ry1 - ry0;
            float a = Math.Clamp(cfg.GuideOpacity, 0f, 1f);
            uint col = ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.28f * a));
            void V(float f, uint c, float th) => dl.AddLine(new Vector2(rx0 + fw * f, ry0), new Vector2(rx0 + fw * f, ry1), c, th);
            void H(float f, uint c, float th) => dl.AddLine(new Vector2(rx0, ry0 + fh * f), new Vector2(rx1, ry0 + fh * f), c, th);
            if (cfg.GuideThirds) { V(1f / 3f, col, 1.2f); V(2f / 3f, col, 1.2f); H(1f / 3f, col, 1.2f); H(2f / 3f, col, 1.2f); }
            if (cfg.GuideGolden) { V(0.382f, col, 1.2f); V(0.618f, col, 1.2f); H(0.382f, col, 1.2f); H(0.618f, col, 1.2f); }
            if (cfg.GuideCenter) { V(0.5f, col, 1.2f); H(0.5f, col, 1.2f); }
            foreach (var l in GuideLines.For(cfg, fh > 0f ? fw / fh : 1f))
                dl.AddLine(new Vector2(rx0 + fw * l.X0, ry0 + fh * l.Y0), new Vector2(rx0 + fw * l.X1, ry0 + fh * l.Y1), col, 1.2f);
            if (cfg.GuideHorizon) H(Math.Clamp(cfg.GuideHorizonY, 0f, 1f), ImGui.GetColorU32(new Vector4(1f, 0.78f, 0.24f, 0.55f * a)), 1.6f);
        }
    }

    private int _maskDrag;
    private Vector2 _maskGrab;

    private readonly List<PluginConfig.MaskPose> _groupStart = new();
    private Vector2 _groupCentre;
    private const float GroupHandleReach = 0.16f;
    private const float DragSizeMax = 6f;
    private const float DragReachMax = 12f;
    private const float WedgeHandleReach = 0.45f;

    private void DrawGroupPlacement(PluginConfig cfg, int[] group)
    {
        var vp = ImGui.GetMainViewport();
        float W = vp.Size.X, H = vp.Size.Y;
        float asp = (_capture is { Width: > 0, Height: > 0 })
            ? (float)_capture.Width / _capture.Height
            : (H > 0f ? W / H : 1f);
        float kx = asp > 1e-4f ? W / asp : H, ky = H;

        Vector2 GroupCentre()
        {
            float x = 0f, y = 0f;
            foreach (var i in group) { x += cfg.MaskCx(i); y += cfg.MaskCy(i); }
            return new Vector2(x / group.Length, y / group.Length);
        }
        Vector2 ToPx(Vector2 uv) => new(vp.Pos.X + uv.X * W, vp.Pos.Y + uv.Y * H);

        Vector2 centre = ToPx(GroupCentre());
        Vector2 handle = centre + new Vector2(0f, -GroupHandleReach * ky);

        ImGui.SetNextWindowPos(vp.Pos);
        ImGui.SetNextWindowSize(vp.Size);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, new Vector4(0f, 0f, 0f, 0f));
        bool begun = ImGui.Begin("##gps_mask_place",
            ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize |
            ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoBringToFrontOnFocus |
            ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav);
        if (begun)
        {
            ImGui.InvisibleButton("##gps_mask_grab", vp.Size);
            Vector2 mouse = ImGui.GetMousePos();

            if (ImGui.IsItemActivated())
            {
                float d1 = Vector2.Distance(mouse, centre), d2 = Vector2.Distance(mouse, handle);
                _maskDrag = (d2 <= 18f && d2 <= d1) ? 2 : 1;
                _maskGrab = mouse;
                _groupCentre = GroupCentre();
                _groupStart.Clear();
                foreach (var i in group) _groupStart.Add(cfg.PoseOf(i));
            }
            if (ImGui.IsItemActive() && _maskDrag != 0 && _groupStart.Count == group.Length)
            {
                if (_maskDrag == 1)
                {
                    cfg.MoveMaskGroup(group, _groupStart, _groupCentre.X, _groupCentre.Y,
                                      (mouse.X - _maskGrab.X) / Math.Max(W, 1f), (mouse.Y - _maskGrab.Y) / Math.Max(H, 1f),
                                      0f, 1f, asp);
                }
                else
                {
                    Vector2 c0 = ToPx(_groupCentre);
                    float vx = (mouse.X - c0.X) / Math.Max(kx, 1f), vy = (mouse.Y - c0.Y) / Math.Max(ky, 1f);
                    float turn = MathF.Atan2(vy, vx) - MathF.Atan2(-1f, 0f);
                    float scale = Math.Clamp(MathF.Sqrt(vx * vx + vy * vy) / GroupHandleReach, 0.05f, 20f);
                    cfg.MoveMaskGroup(group, _groupStart, _groupCentre.X, _groupCentre.Y, 0f, 0f, turn, scale, asp);
                }
            }
            if (ImGui.IsItemDeactivated()) { _maskDrag = 0; cfg.Save(); }
            if (ImGui.IsKeyPressed(ImGuiKey.Escape)) { cfg.PlacingMask = 0; _maskDrag = 0; }

            centre = ToPx(GroupCentre());
            handle = (_maskDrag == 2 && ImGui.IsItemActive()) ? mouse : centre + new Vector2(0f, -GroupHandleReach * ky);

            var dl = ImGui.GetWindowDrawList();
            uint line = ImGui.GetColorU32(new Vector4(0.35f, 1f, 0.55f, 0.95f));
            uint dark = ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.75f));
            foreach (var i in group)
                DrawMaskOutline(dl, cfg.MaskMode(i), ToPx(new Vector2(cfg.MaskCx(i), cfg.MaskCy(i))),
                                cfg.MaskSize(i), cfg.MaskEllipse(i), cfg.MaskAngle(i),
                                cfg.MaskSides(i), cfg.MaskDetail(i), cfg.MaskRound(i), kx, ky, W + H, line, dark);
            dl.AddLine(centre, handle, dark, 3.5f);
            dl.AddLine(centre, handle, line, 1.5f);
            foreach (var h in new[] { centre, handle })
            {
                dl.AddCircleFilled(h, 7.5f, dark);
                dl.AddCircleFilled(h, 5f, line);
            }

            var letters = new System.Text.StringBuilder();
            foreach (var i in group) { if (letters.Length > 0) letters.Append(", "); letters.Append(PluginConfig.MaskLetter(i)); }
            string hint = $"Moving linked masks {letters} \u2014 drag anywhere to move them, the dot to turn and resize them together. Esc when done.";
            var font = ImGui.GetFont();
            var at = new Vector2(vp.Pos.X + 24f, vp.Pos.Y + 24f);
            dl.AddText(font, 18f, at + new Vector2(1f, 1f), dark, hint);
            dl.AddText(font, 18f, at, line, hint);
        }
        ImGui.End();
        ImGui.PopStyleColor();
        ImGui.PopStyleVar();
    }

    private static void DrawMaskOutline(ImDrawListPtr dl, int mode, Vector2 centre, float size, float ell, float ang,
                                        float sides, float detail, float round,
                                        float kx, float ky, float reach, uint line, uint dark)
    {
        float ca = MathF.Cos(ang), sa = MathF.Sin(ang);
        Vector2 ToScreen(float lx, float ly) => centre + new Vector2((lx * ca - ly * sa) * kx, (lx * sa + ly * ca) * ky);
        void Poly(Vector2[] pts)
        {
            for (int k = 0; k + 1 < pts.Length; k++) dl.AddLine(pts[k], pts[k + 1], dark, 3.5f);
            for (int k = 0; k + 1 < pts.Length; k++) dl.AddLine(pts[k], pts[k + 1], line, 1.8f);
        }
        void Oval(float rad, float squash)
        {
            if (rad <= 1e-4f) return;
            const int N = 72;
            var pts = new Vector2[N + 1];
            for (int k = 0; k <= N; k++)
            {
                float th = k * (MathF.Tau / N);
                pts[k] = ToScreen(MathF.Cos(th) * rad, MathF.Sin(th) * rad * squash);
            }
            Poly(pts);
        }
        switch (mode)
        {
            case 1: Oval(size, ell); break;
            case 16: Oval(size, ell); break;
            case 5: Oval(size, 1f); Oval(size * Math.Clamp(ell, 0f, 0.95f), 1f); break;
            case 9 or 10 or 13 or 11:
            {
                var ct = mode == 11 ? MaskGeometry.Wedge(Math.Min(size, 3f), detail)
                                    : MaskGeometry.Contour(mode, 0f, size, ell, sides, detail, round, 120);
                if (ct.Count < 2) break;
                var pts = new Vector2[ct.Count];
                for (int k = 0; k < ct.Count; k++) pts[k] = ToScreen(ct[k].X, ct[k].Y);
                Poly(pts);
                break;
            }
            case 4:
            {
                float hx = size, hy = size * ell;
                Poly(new[] { ToScreen(-hx, -hy), ToScreen(hx, -hy), ToScreen(hx, hy), ToScreen(-hx, hy), ToScreen(-hx, -hy) });
                break;
            }
            case 2 or 12:
            {
                Vector2 perp = new(-sa * kx, ca * ky);
                perp = perp.Length() > 1e-4f ? perp / perp.Length() : new Vector2(0f, 1f);
                dl.AddLine(centre - perp * reach, centre + perp * reach, dark, 3.5f);
                dl.AddLine(centre - perp * reach, centre + perp * reach, line, 1.8f);
                break;
            }
        }
    }

    private void DrawMaskPlacement(PluginConfig cfg)
    {
        int m = cfg.PlacingMask;
        if (m < 1 || m > PluginConfig.MaskCount) return;
        if (!_gate.IsActive) { cfg.PlacingMask = 0; return; }

        int mi = m - 1;
        int mode = cfg.MaskMode(mi);
        if (!PluginConfig.MaskPlaceable(mode)) { cfg.PlacingMask = 0; return; }

        var group = cfg.LinkedPlaceable(mi);
        if (group.Length > 1) { DrawGroupPlacement(cfg, group); return; }

        float cx = cfg.MaskCx(mi), cy = cfg.MaskCy(mi), size = cfg.MaskSize(mi);
        float ell = cfg.MaskEllipse(mi), ang = cfg.MaskAngle(mi), feath = cfg.MaskFeather(mi);
        float sides = cfg.MaskSides(mi), detail = cfg.MaskDetail(mi), round = cfg.MaskRound(mi);
        int mirror = cfg.MaskMirror(mi);

        var vp = ImGui.GetMainViewport();
        float W = vp.Size.X, H = vp.Size.Y;
        float asp = (_capture is { Width: > 0, Height: > 0 })
            ? (float)_capture.Width / _capture.Height
            : (H > 0f ? W / H : 1f);
        float kx = asp > 1e-4f ? W / asp : H;
        float ky = H;
        Vector2 centre = new(vp.Pos.X + cx * W, vp.Pos.Y + cy * H);
        Vector2 dir = new((float)Math.Cos(ang), (float)Math.Sin(ang));

        Vector2 Handle2() => mode switch
        {
            1 or 4 or 9 or 10 or 13 => centre + new Vector2(-dir.Y * kx, dir.X * ky) * (size * ell),
            5 or 16 => centre + new Vector2(-dir.Y * kx, dir.X * ky) * size,
            11     => centre + new Vector2(dir.X * kx, dir.Y * ky) * Math.Min(size, WedgeHandleReach),
            _      => centre - new Vector2(dir.X * kx, dir.Y * ky) * 0.14f,
        };

        ImGui.SetNextWindowPos(vp.Pos);
        ImGui.SetNextWindowSize(vp.Size);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, new Vector4(0f, 0f, 0f, 0f));
        bool begun = ImGui.Begin("##gps_mask_place",
            ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize |
            ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoBringToFrontOnFocus |
            ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav);
        if (begun)
        {
            ImGui.InvisibleButton("##gps_mask_grab", vp.Size);

            Vector2 mouse = ImGui.GetMousePos();
            Vector2 handle2 = Handle2();

            if (ImGui.IsItemActivated())
            {
                float d1 = Vector2.Distance(mouse, centre), d2 = Vector2.Distance(mouse, handle2);
                _maskDrag = (d2 <= 18f && d2 <= d1) ? 2 : 1;
                _maskGrab = mouse - (_maskDrag == 2 ? handle2 : centre);
            }
            if (ImGui.IsItemActive() && _maskDrag != 0)
            {
                Vector2 t = mouse - _maskGrab;
                if (_maskDrag == 1)
                {
                    cx = Math.Clamp((t.X - vp.Pos.X) / Math.Max(W, 1f), -0.5f, 1.5f);
                    cy = Math.Clamp((t.Y - vp.Pos.Y) / Math.Max(H, 1f), -0.5f, 1.5f);
                }
                else
                {
                    Vector2 r = new((t.X - centre.X) / Math.Max(kx, 1f), (t.Y - centre.Y) / Math.Max(ky, 1f));
                    if (mode is 1 or 4 or 9 or 10 or 13)
                    {
                        size = Math.Clamp(r.Length() / Math.Max(ell, 0.05f), 0.01f, DragSizeMax);
                        ang = (float)Math.Atan2(-r.X, r.Y);
                    }
                    else if (mode is 5 or 16)
                    {
                        size = Math.Clamp(r.Length(), 0.01f, DragSizeMax);
                        ang = (float)Math.Atan2(-r.X, r.Y);
                    }
                    else if (mode == 11)
                    {
                        ang = (float)Math.Atan2(r.Y, r.X);
                        float len = r.Length();
                        if (size <= WedgeHandleReach || len < WedgeHandleReach * 0.95f) size = Math.Clamp(len, 0.01f, DragReachMax);
                    }
                    else ang = (float)Math.Atan2(-r.Y, -r.X);
                }
                cfg.SetMaskCx(mi, cx); cfg.SetMaskCy(mi, cy);
                cfg.SetMaskSize(mi, size); cfg.SetMaskAngle(mi, ang);
            }
            if (ImGui.IsItemDeactivated()) { _maskDrag = 0; cfg.Save(); }

            if (ImGui.IsKeyPressed(ImGuiKey.Escape)) { cfg.PlacingMask = 0; _maskDrag = 0; }

            centre = new Vector2(vp.Pos.X + cx * W, vp.Pos.Y + cy * H);
            dir = new Vector2((float)Math.Cos(ang), (float)Math.Sin(ang));
            handle2 = Handle2();

            var dl = ImGui.GetWindowDrawList();
            uint line = ImGui.GetColorU32(new Vector4(0.35f, 1f, 0.55f, 0.95f));
            uint dark = ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.75f));
            uint faint = ImGui.GetColorU32(new Vector4(0.35f, 1f, 0.55f, 0.40f));
            float f = Math.Max(feath, 1e-4f);
            float ca = (float)Math.Cos(ang), sa = (float)Math.Sin(ang);
            Vector2 ToScreen(float lx, float ly) => centre + new Vector2((lx * ca - ly * sa) * kx, (lx * sa + ly * ca) * ky);

            Vector2 mid = vp.Pos + vp.Size * 0.5f;
            void Poly(Vector2[] pts, uint col, float thick, bool halo)
            {
                if (halo) for (int k = 0; k + 1 < pts.Length; k++) dl.AddLine(pts[k], pts[k + 1], dark, thick + 1.7f);
                for (int k = 0; k + 1 < pts.Length; k++) dl.AddLine(pts[k], pts[k + 1], col, thick);
                if (mirror == 0) return;
                for (int cp = 1; cp < 4; cp++)
                {
                    if ((cp & mirror) != cp) continue;
                    for (int k = 0; k + 1 < pts.Length; k++)
                    {
                        Vector2 a = pts[k], b = pts[k + 1];
                        if ((cp & 1) != 0) { a.X = 2f * mid.X - a.X; b.X = 2f * mid.X - b.X; }
                        if ((cp & 2) != 0) { a.Y = 2f * mid.Y - a.Y; b.Y = 2f * mid.Y - b.Y; }
                        dl.AddLine(a, b, faint, 1.2f);
                    }
                }
            }
            void Oval(float rad, float squash, uint col, float thick, bool halo)
            {
                if (rad <= 1e-4f) return;
                const int N = 96;
                var pts = new Vector2[N + 1];
                for (int k = 0; k <= N; k++)
                {
                    double th = k * (Math.PI * 2.0 / N);
                    pts[k] = ToScreen((float)Math.Cos(th) * rad, (float)Math.Sin(th) * rad * squash);
                }
                Poly(pts, col, thick, halo);
            }
            void Box(float hx, float hy, uint col, float thick, bool halo)
            {
                if (hx <= 1e-4f || hy <= 1e-4f) return;
                Poly(new[] { ToScreen(-hx, -hy), ToScreen(hx, -hy), ToScreen(hx, hy), ToScreen(-hx, hy), ToScreen(-hx, -hy) },
                     col, thick, halo);
            }

            if (mode == 1)
            {
                Oval(size + f, ell, faint, 1.2f, false);
                Oval(size - f, ell, faint, 1.2f, false);
                Oval(size, ell, line, 1.8f, true);
            }
            else if (mode == 4)
            {
                Box(size + f, size * ell + f, faint, 1.2f, false);
                Box(size - f, size * ell - f, faint, 1.2f, false);
                Box(size, size * ell, line, 1.8f, true);
            }
            else if (mode == 5)
            {
                float inner = size * Math.Clamp(ell, 0f, 0.95f);
                Oval(size, 1f, line, 1.8f, true);
                if (inner > 1e-4f) Oval(inner, 1f, line, 1.8f, true);
                Oval(size + f, 1f, faint, 1.2f, false);
                if (inner > f) Oval(inner - f, 1f, faint, 1.2f, false);
            }
            else if (mode is 9 or 10 or 13)
            {
                void Level(float lv, uint col, float thick, bool halo)
                {
                    var ct = MaskGeometry.Contour(mode, lv, size, ell, sides, detail, round);
                    if (ct.Count < 2) return;
                    var pts = new Vector2[ct.Count];
                    for (int k = 0; k < ct.Count; k++) pts[k] = ToScreen(ct[k].X, ct[k].Y);
                    Poly(pts, col, thick, halo);
                }
                Level(-f, faint, 1.2f, false);
                Level(f, faint, 1.2f, false);
                Level(0f, line, 1.8f, true);
            }
            else if (mode == 11)
            {
                var ct = MaskGeometry.Wedge(Math.Min(size, 3f), detail);
                var pts = new Vector2[ct.Count];
                for (int k = 0; k < ct.Count; k++) pts[k] = ToScreen(ct[k].X, ct[k].Y);
                Poly(pts, line, 1.8f, true);
            }
            else if (mode == 16)
            {
                Oval(size, ell, line, 1.8f, true);
            }
            else if (mode == 12)
            {
                float period = Math.Max(size, 0.01f);
                float halfBand = Math.Clamp(MaskGeometry.Detail(detail), 0.02f, 0.98f) * 0.5f * period;
                float span = (W + H) / Math.Max(Math.Min(kx, ky), 1f);
                int count = Math.Min((int)(span / period) + 1, 60);
                for (int k = -count; k <= count; k++)
                    foreach (float e in new[] { k * period - halfBand, k * period + halfBand })
                        Poly(new[] { ToScreen(e, -span), ToScreen(e, span) }, k == 0 ? line : faint, k == 0 ? 1.8f : 1.2f, k == 0);
            }
            else
            {
                Vector2 perp = new(-dir.Y * kx, dir.X * ky);
                perp = perp.Length() > 1e-4f ? perp / perp.Length() : new Vector2(0f, 1f);
                Vector2 step = new(dir.X * kx, dir.Y * ky);
                float reach = W + H;
                void Edge(Vector2 at, uint col, float thick, bool halo)
                {
                    Vector2 a = at - perp * reach, b = at + perp * reach;
                    if (halo) dl.AddLine(a, b, dark, thick + 1.7f);
                    dl.AddLine(a, b, col, thick);
                }
                Edge(centre - step * f, faint, 1.2f, false);
                Edge(centre + step * f, faint, 1.2f, false);
                Edge(centre, line, 1.8f, true);
                dl.AddLine(centre, centre - step * 0.10f, line, 1.8f);
            }
            foreach (var h in new[] { centre, handle2 })
            {
                dl.AddCircleFilled(h, 6.5f, dark);
                dl.AddCircleFilled(h, 4.5f, line);
            }

            var font = ImGui.GetFont();
            string hint = mode == 2
                ? $"Placing mask {(char)('A' + m - 1)} \u2014 drag the middle to move the edge, the outer dot to aim it. Esc when done."
                : $"Placing mask {(char)('A' + m - 1)} \u2014 drag the middle to move it, the edge dot to size and turn it. Esc when done.";
            if (!cfg.DebugShowMask)
                hint += "   (tick Show what this covers to see the fill)";
            var at = new Vector2(vp.Pos.X + 24f, vp.Pos.Y + 24f);
            dl.AddText(font, 18f, at + new Vector2(1f, 1f), dark, hint);
            dl.AddText(font, 18f, at, line, hint);
        }
        ImGui.End();
        ImGui.PopStyleColor();
        ImGui.PopStyleVar();
    }

    private static List<TextMarker> SnapshotTexts(PluginConfig cfg)
    {
        var outp = new List<TextMarker>();
        if (cfg.Texts == null) return outp;
        foreach (var t in cfg.Texts)
            if (t != null && t.HasContent()) outp.Add(t.Clone());
        return outp;
    }

    private static string TextKey(TextMarker t, float frameH)
        => t.PixelKey(TextRender.PixelSize(t, frameH))
           + (t.BoxSkin == 1 && !string.IsNullOrEmpty(t.Box) ? "|pack" + TalkBox.PackGeneration : "");

    private readonly Dictionary<int, (string Key, IDalamudTextureWrap Tex, int W, int H, int OffX, int OffY)> _textCache = new();

    private void DisposeTextCache()
    {
        foreach (var e in _textCache.Values) e.Tex.Dispose();
        _textCache.Clear();
    }

    private void DrawTexts(PluginConfig cfg)
    {
        if (!_gate.IsActive || !cfg.EnText || cfg.Texts == null || cfg.Texts.Count == 0)
        {
            if (_textCache.Count > 0) DisposeTextCache();
            return;
        }

        var vp = ImGui.GetMainViewport();
        var dl = ImGui.GetForegroundDrawList(vp);
        float frameH = Math.Max(vp.Size.Y, 1f);

        var live = new HashSet<int>();
        for (int i = 0; i < cfg.Texts.Count; i++)
        {
            var t = cfg.Texts[i];
            if (t == null || !t.HasContent() || t.A <= 0.002f) continue;
            live.Add(i);

            var key = TextKey(t, frameH);
            if (!_textCache.TryGetValue(i, out var entry) || entry.Key != key)
            {
                entry.Tex?.Dispose();
                _textCache.Remove(i);
                var r = TextRender.Rasterise(t, TextRender.PixelSize(t, frameH));
                if (r.IsEmpty) continue;
                try
                {
                    var tex = Services.TextureProvider.CreateFromRaw(
                        RawImageSpecification.Rgba32(r.W, r.H), r.Rgba, $"gposestudio-text-{i}");
                    _textCache[i] = (key, tex, r.W, r.H, r.OffX, r.OffY);
                    entry = _textCache[i];
                }
                catch (Exception ex)
                {
                    Services.Log.Warning($"could not upload caption {i + 1}: {ex.Message}");
                    continue;
                }
            }

            var at = new Vector2(vp.Pos.X + t.X * vp.Size.X + entry.OffX,
                                 vp.Pos.Y + t.Y * vp.Size.Y + entry.OffY);
            dl.AddImage(entry.Tex.Handle, at, at + new Vector2(entry.W, entry.H));
        }

        if (_textCache.Count > live.Count)
        {
            var stale = new List<int>();
            foreach (var k in _textCache.Keys) if (!live.Contains(k)) stale.Add(k);
            foreach (var k in stale) { _textCache[k].Tex.Dispose(); _textCache.Remove(k); }
        }
    }

    private Vector2 _textGrab;

    private StrokeBuilder? _stroke;
    private bool _strokeErase;
    private Vector2 _strokeLast;
    private readonly Dictionary<string, IDalamudTextureWrap?> _tipThumbs = new();

    private nint TipHandle(string key)
    {
        string file = BrushLibrary.TipFile(key);
        if (file.Length == 0) return 0;
        try
        {
            var wrap = Services.TextureProvider.GetFromFile(file).GetWrapOrDefault();
            return wrap == null ? 0 : (nint)wrap.Handle.Handle;
        }
        catch { return 0; }
    }

    private static string PaintTargetName(int t) => t switch { 1 => "liquid 1", 2 => "liquid 2", 3 => "paint layer 1", _ => "paint layer 2" };

    private static bool PaintTargetOn(PluginConfig c, int t) => t switch
    {
        1 or 2 => false,
        3 => c.EnPaint1, 4 => c.EnPaint2, _ => false,
    };

    internal static (float[] Dabs, string[] Tips) PaintTargetGet(PluginConfig c, int t) => Painting.Get(c, t);
    internal static void PaintTargetSet(PluginConfig c, int t, float[] dabs, string[] tips) => Painting.Set(c, t, dabs, tips);

    private long _paintSaveAt;
    private void SavePaintSoon() => _paintSaveAt = Environment.TickCount64 + 1500;

    private void DrawPainting(PluginConfig cfg)
    {
        int n = cfg.PaintingTarget;
        if ((n < 1 || n > 4 || !_gate.IsActive || !PaintTargetOn(cfg, n)) && _paintSaveAt != 0) { _paintSaveAt = 0; cfg.Save(); }
        if (n < 1 || n > 4) { cfg.PaintingTarget = 0; return; }
        if (!_gate.IsActive || !PaintTargetOn(cfg, n)) { cfg.PaintingTarget = 0; _stroke = null; return; }

        var vp = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(vp.Pos);
        ImGui.SetNextWindowSize(vp.Size);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, new Vector4(0f, 0f, 0f, 0f));
        bool begun = ImGui.Begin("##gps_paint",
            ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize |
            ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoBringToFrontOnFocus |
            ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoScrollWithMouse);
        if (begun)
        {
            ImGui.InvisibleButton("##gps_paint_canvas", vp.Size, ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight);
            var mouse = ImGui.GetMousePos();
            float fw = Math.Max(vp.Size.X, 1f), fh = Math.Max(vp.Size.Y, 1f), aspect = fw / fh;
            var at = new Vector2((mouse.X - vp.Pos.X) / fw, (mouse.Y - vp.Pos.Y) / fh);

            float wheel = ImGui.GetIO().MouseWheel;
            if (ImGui.IsItemHovered() && wheel != 0f)
                cfg.PaintBrush = Math.Clamp(cfg.PaintBrush * MathF.Pow(1.15f, wheel), 0.002f, 0.6f);
            float r = cfg.PaintBrush;
            var brush = BrushLibrary.Find(cfg.PaintTipKey) ?? BrushLibrary.Find(BrushLibrary.RoundKey);
            bool layer = n >= 3;

            if (ImGui.IsItemActivated())
            {
                _strokeErase = ImGui.IsMouseDown(ImGuiMouseButton.Right);
                var (had, tips) = PaintTargetGet(cfg, n);
                var tipsCopy = (string[])tips.Clone();
                int tip = Painting.TipIndex(ref tipsCopy, brush?.Key ?? BrushLibrary.RoundKey);
                int[]? frames = brush?.Frames is { Count: > 1 } fr ? fr.Select(k => Painting.TipIndex(ref tipsCopy, k)).ToArray() : null;
                _stroke = new StrokeBuilder(brush, tip, r, aspect,
                    layer ? cfg.PaintR : 1f, layer ? cfg.PaintG : 1f, layer ? cfg.PaintB : 1f,
                    cfg.PaintFlow, _strokeErase, Environment.TickCount, cfg.PaintSpacing,
                    buildUp: layer, limit: Painting.Room(had), frames: frames);
                _stroke.MoveTo(at.X, at.Y);
                _strokeLast = at;
            }
            if (ImGui.IsItemActive() && _stroke != null && (at - _strokeLast).LengthSquared() > 1e-10f)
            {
                _stroke.LineTo(at.X, at.Y);
                _strokeLast = at;
            }
            if (ImGui.IsItemDeactivated() && _stroke != null)
            {
                var (dabs, tips) = PaintTargetGet(cfg, n);
                var tipsCopy = (string[])tips.Clone();
                Painting.TipIndex(ref tipsCopy, brush?.Key ?? BrushLibrary.RoundKey);
                if (brush?.Frames is { Count: > 1 } fr2) foreach (var k in fr2) Painting.TipIndex(ref tipsCopy, k);
                PaintTargetSet(cfg, n, Painting.Append(dabs, _stroke.Dabs), tipsCopy);
                _stroke = null;
                SavePaintSoon();
            }
            if (ImGui.GetIO().KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.Z) && _stroke == null)
            {
                var (dabs, tips) = PaintTargetGet(cfg, n);
                PaintTargetSet(cfg, n, Painting.UndoStroke(dabs), tips);
                SavePaintSoon();
            }
            if (ImGui.IsKeyPressed(ImGuiKey.Escape)) { cfg.PaintingTarget = 0; _stroke = null; }
            if (_paintSaveAt != 0 && _stroke == null && Environment.TickCount64 >= _paintSaveAt) { _paintSaveAt = 0; cfg.Save(); }

            var dl = ImGui.GetWindowDrawList();
            var col = layer ? new Vector4(cfg.PaintR, cfg.PaintG, cfg.PaintB, 0.85f * cfg.PaintFlow)
                            : (n == 1 ? new Vector4(cfg.Liq1R, cfg.Liq1G, cfg.Liq1B, 0.8f) : new Vector4(cfg.Liq2R, cfg.Liq2G, cfg.Liq2B, 0.8f));
            if (_strokeErase) col = new Vector4(1f, 1f, 1f, 0.25f);
            uint fill = ImGui.GetColorU32(col);
            if (_stroke != null)
            {
                nint tex = TipHandle(brush?.Key ?? "");
                var d = _stroke.Dabs;
                float tw = brush?.W ?? 1, th = brush?.H ?? 1, round = brush?.Roundness ?? 1f;
                for (int i = 0; i + Painting.Stride <= d.Count; i += Painting.Stride)
                {
                    var c = vp.Pos + new Vector2(d[i] * fw, d[i + 1] * fh);
                    float rr = d[i + 2] * fh;
                    if (tex == 0) { dl.AddCircleFilled(c, rr, fill, 20); continue; }
                    float sw = tw >= th ? rr : rr * tw / th, sh = (th >= tw ? rr : rr * th / tw) * round;
                    float ca = MathF.Cos(d[i + 5]), sa = MathF.Sin(d[i + 5]);
                    Vector2 X = new(ca * sw, sa * sw), Y = new(-sa * sh, ca * sh);
                    int flips = Painting.Flips(d[i + 3]);
                    float u0 = (flips & 1) != 0 ? 1f : 0f, u1 = 1f - u0, v0 = (flips & 2) != 0 ? 1f : 0f, v1 = 1f - v0;
                    dl.AddImageQuad(new ImTextureID(tex), c - X - Y, c + X - Y, c + X + Y, c - X + Y,
                                    new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1), fill);
                }
            }
            uint dark = ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.8f));
            uint line = ImGui.GetColorU32(_strokeErase && ImGui.IsItemActive()
                ? new Vector4(1f, 0.45f, 0.4f, 0.95f) : new Vector4(0.35f, 1f, 0.55f, 0.95f));
            dl.AddCircle(mouse, r * fh, dark, 48, 3f);
            dl.AddCircle(mouse, r * fh, line, 48, 1.4f);

            var font = ImGui.GetFont();
            string bname = brush?.Name ?? "Round";
            string hint = $"Painting {PaintTargetName(n)} with {bname} \u2014 left drag paints, right drag erases, wheel sizes the brush, Ctrl+Z undoes a stroke. Esc when done.";
            var (cur, _) = PaintTargetGet(cfg, n);
            if (Painting.Room(cur) == 0 || (_stroke?.Full ?? false))
            {
                string nm = PaintTargetName(n);
                hint += $"\n{char.ToUpper(nm[0]) + nm[1..]} is full: undo or clear some strokes to paint more. Nothing already painted is removed.";
                line = ImGui.GetColorU32(new Vector4(1f, 0.55f, 0.35f, 1f));
            }
            var tp = new Vector2(vp.Pos.X + 24f, vp.Pos.Y + 24f);
            dl.AddText(font, 18f, tp + new Vector2(1f, 1f), dark, hint);
            dl.AddText(font, 18f, tp, line, hint);
        }
        ImGui.End();
        ImGui.PopStyleColor();
        ImGui.PopStyleVar();
    }

    private void DrawLiquidPointPick(PluginConfig cfg)
    {
        int n = cfg.PickingLiqPoint;
        if (n == 0) return;
        if (n < 1 || n > 2 || !_gate.IsActive || !(n == 1 ? cfg.EnLiq1 : cfg.EnLiq2)) { cfg.PickingLiqPoint = 0; return; }

        var vp = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(vp.Pos);
        ImGui.SetNextWindowSize(vp.Size);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, new Vector4(0f, 0f, 0f, 0f));
        bool begun = ImGui.Begin("##gps_liq_pick",
            ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize |
            ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoBringToFrontOnFocus |
            ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoScrollWithMouse);
        if (begun)
        {
            ImGui.InvisibleButton("##gps_liq_pick_canvas", vp.Size);
            var mouse = ImGui.GetMousePos();
            float fw = Math.Max(vp.Size.X, 1f), fh = Math.Max(vp.Size.Y, 1f);
            float x = Math.Clamp((mouse.X - vp.Pos.X) / fw, 0f, 1f), y = Math.Clamp((mouse.Y - vp.Pos.Y) / fh, 0f, 1f);
            if (ImGui.IsItemClicked())
            {
                if (n == 1) { cfg.Liq1FocusX = x; cfg.Liq1FocusY = y; cfg.Liq1Picked = true; } else { cfg.Liq2FocusX = x; cfg.Liq2FocusY = y; cfg.Liq2Picked = true; }
                cfg.PickingLiqPoint = 0;
                cfg.Save();
            }
            if (ImGui.IsKeyPressed(ImGuiKey.Escape)) cfg.PickingLiqPoint = 0;

            var dl = ImGui.GetWindowDrawList();
            uint dark = ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.8f));
            uint line = ImGui.GetColorU32(new Vector4(0.35f, 1f, 0.55f, 0.95f));
            foreach (var (w, col) in new[] { (3f, dark), (1.4f, line) })
            {
                dl.AddLine(mouse - new Vector2(18f, 0f), mouse - new Vector2(5f, 0f), col, w);
                dl.AddLine(mouse + new Vector2(5f, 0f), mouse + new Vector2(18f, 0f), col, w);
                dl.AddLine(mouse - new Vector2(0f, 18f), mouse - new Vector2(0f, 5f), col, w);
                dl.AddLine(mouse + new Vector2(0f, 5f), mouse + new Vector2(0f, 18f), col, w);
            }
            bool onChar = n == 1 ? LiquidPaint.OnCharacter(cfg.ZoneLiq1, cfg.Liq1OnLens, cfg.Liq1AtPoint) : LiquidPaint.OnCharacter(cfg.ZoneLiq2, cfg.Liq2OnLens, cfg.Liq2AtPoint);
            string hint = onChar ? $"Click on the character liquid {n} should lie on. Esc to cancel."
                                 : $"Click the surface liquid {n} should lie on \u2014 a wound, a cheek, a wall. Esc to cancel.";
            var tp = new Vector2(vp.Pos.X + 24f, vp.Pos.Y + 24f);
            dl.AddText(ImGui.GetFont(), 18f, tp + new Vector2(1f, 1f), dark, hint);
            dl.AddText(ImGui.GetFont(), 18f, tp, line, hint);
        }
        ImGui.End();
        ImGui.PopStyleColor();
        ImGui.PopStyleVar();
    }

    private void DrawTextPlacement(PluginConfig cfg)
    {
        int n = cfg.PlacingText;
        if (n < 1 || cfg.Texts == null || n > cfg.Texts.Count) { cfg.PlacingText = 0; return; }
        if (!_gate.IsActive || !cfg.EnText) { cfg.PlacingText = 0; return; }

        var t = cfg.Texts[n - 1];
        if (t == null) { cfg.PlacingText = 0; return; }

        var vp = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(vp.Pos);
        ImGui.SetNextWindowSize(vp.Size);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, new Vector4(0f, 0f, 0f, 0f));
        bool begun = ImGui.Begin("##gps_text_place",
            ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize |
            ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoBringToFrontOnFocus |
            ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav);
        if (begun)
        {
            ImGui.InvisibleButton("##gps_text_grab", vp.Size);
            var centre = new Vector2(vp.Pos.X + t.X * vp.Size.X, vp.Pos.Y + t.Y * vp.Size.Y);

            if (ImGui.IsItemActivated()) _textGrab = ImGui.GetMousePos() - centre;
            if (ImGui.IsItemActive())
            {
                var p = ImGui.GetMousePos() - _textGrab;
                t.X = Math.Clamp((p.X - vp.Pos.X) / Math.Max(vp.Size.X, 1f), 0f, 1f);
                t.Y = Math.Clamp((p.Y - vp.Pos.Y) / Math.Max(vp.Size.Y, 1f), 0f, 1f);
                centre = new Vector2(vp.Pos.X + t.X * vp.Size.X, vp.Pos.Y + t.Y * vp.Size.Y);
            }
            if (ImGui.IsItemDeactivated()) cfg.Save();
            if (ImGui.IsKeyPressed(ImGuiKey.Escape)) cfg.PlacingText = 0;

            var dl = ImGui.GetWindowDrawList();
            uint line = ImGui.GetColorU32(new Vector4(0.35f, 1f, 0.55f, 0.95f));
            uint dark = ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.75f));
            if (_textCache.TryGetValue(n - 1, out var e))
            {
                var a0 = centre + new Vector2(e.OffX, e.OffY);
                var b0 = a0 + new Vector2(e.W, e.H);
                dl.AddRect(a0, b0, dark, 0f, ImDrawFlags.None, 3f);
                dl.AddRect(a0, b0, line, 0f, ImDrawFlags.None, 1.4f);
            }
            dl.AddCircleFilled(centre, 6.5f, dark);
            dl.AddCircleFilled(centre, 4.5f, line);

            var font = ImGui.GetFont();
            string hint = $"Placing caption {n} \u2014 drag it anywhere. Esc when done.";
            var at = new Vector2(vp.Pos.X + 24f, vp.Pos.Y + 24f);
            dl.AddText(font, 18f, at + new Vector2(1f, 1f), dark, hint);
            dl.AddText(font, 18f, at, line, hint);
        }
        ImGui.End();
        ImGui.PopStyleColor();
        ImGui.PopStyleVar();
    }

    private static (int w, int h, byte[] rgba) CropForExport(int w, int h, byte[] rgba, int aspect)
    {
        if (AspectRatio(aspect) <= 0f) return (w, h, rgba);
        var (fx0, fy0, fx1, fy1) = CropFrac(aspect, (float)w / h);
        int cx0 = (int)Math.Round(fx0 * w), cy0 = (int)Math.Round(fy0 * h);
        int cw = Math.Clamp((int)Math.Round((fx1 - fx0) * w), 1, w - cx0);
        int ch = Math.Clamp((int)Math.Round((fy1 - fy0) * h), 1, h - cy0);
        var outp = new byte[cw * ch * 4];
        for (int y = 0; y < ch; y++)
            Array.Copy(rgba, ((cy0 + y) * w + cx0) * 4, outp, y * cw * 4, cw * 4);
        return (cw, ch, outp);
    }

    private static void BurnGuidesInto(byte[] rgba, int w, int h, PluginConfig cfg, int scale)
    {
        if (w <= 0 || h <= 0) return;
        float a = Math.Clamp(cfg.GuideOpacity, 0f, 1f);
        if (a <= 0f) return;
        int th = Math.Max(1, (int)Math.Round(1.2f * scale));
        int thH = Math.Max(1, (int)Math.Round(1.6f * scale));

        void Band(int x0, int y0, int x1, int y1, float r, float g, float b, float al)
        {
            if (al <= 0f) return;
            x0 = Math.Clamp(x0, 0, w); x1 = Math.Clamp(x1, 0, w);
            y0 = Math.Clamp(y0, 0, h); y1 = Math.Clamp(y1, 0, h);
            byte R = (byte)(r * 255f + 0.5f), G = (byte)(g * 255f + 0.5f), B = (byte)(b * 255f + 0.5f);
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    int i = (y * w + x) * 4;
                    rgba[i]     = (byte)(rgba[i]     * (1f - al) + R * al);
                    rgba[i + 1] = (byte)(rgba[i + 1] * (1f - al) + G * al);
                    rgba[i + 2] = (byte)(rgba[i + 2] * (1f - al) + B * al);
                }
        }
        void V(float f, float r, float g, float b, float al, int t)
        { int x = (int)Math.Round(f * w); Band(x - t / 2, 0, x - t / 2 + t, h, r, g, b, al); }
        void H(float f, float r, float g, float b, float al, int t)
        { int y = (int)Math.Round(f * h); Band(0, y - t / 2, w, y - t / 2 + t, r, g, b, al); }

        float gc = 0.28f * a;
        if (cfg.GuideThirds) { V(1f / 3f, 1, 1, 1, gc, th); V(2f / 3f, 1, 1, 1, gc, th); H(1f / 3f, 1, 1, 1, gc, th); H(2f / 3f, 1, 1, 1, gc, th); }
        if (cfg.GuideGolden) { V(0.382f, 1, 1, 1, gc, th); V(0.618f, 1, 1, 1, gc, th); H(0.382f, 1, 1, 1, gc, th); H(0.618f, 1, 1, 1, gc, th); }
        if (cfg.GuideCenter) { V(0.5f, 1, 1, 1, gc, th); H(0.5f, 1, 1, 1, gc, th); }
        GuideLines.Burn(rgba, w, h, GuideLines.For(cfg, (float)w / h), 1.2f * scale, gc);
        if (cfg.GuideHorizon) H(Math.Clamp(cfg.GuideHorizonY, 0f, 1f), 1f, 0.78f, 0.24f, 0.55f * a, thH);
    }

    internal void AnalyseShot(PluginConfig cfg, Action<GradeSuggest.Analysis?, string> done)
    {
        var cap = _capture;
        if (cap is null) { done(null, "No picture yet: enter gpose and open the preview first."); return; }
        bool swap = cfg.SwapRedBlue;
        var depth = _gpu?.DepthGrid;
        var grid = depth?.Grid is { } g ? (float[])g.Clone() : null;
        int gw = depth?.W ?? 0, gh = depth?.H ?? 0;
        _captureHolds++;
        _ = Task.Run(async () =>
        {
            GradeSuggest.Analysis? an = null;
            string error = "";
            try
            {
                var (spec, bytes) = await Services.TextureReadback.GetRawImageAsync(cap).ConfigureAwait(false);
                an = GradeSuggest.Analyse(bytes, spec.Width, spec.Height, swap, grid, gw, gh);
            }
            catch (Exception ex)
            {
                Services.Log.Error(ex, "AnalyseShot failed");
                error = "Could not read the picture: " + ex.Message;
            }
            _onRender.Enqueue(() =>
            {
                if (--_captureHolds == 0)
                {
                    foreach (var held in _heldCaptures) held.Dispose();
                    _heldCaptures.Clear();
                }
                done(an, error);
            });
        });
    }

    private readonly System.Collections.Concurrent.ConcurrentQueue<Action> _onRender = new();
    private int _captureHolds;
    private readonly List<IDalamudTextureWrap> _heldCaptures = new();

    private void ReleaseCapture(IDalamudTextureWrap? wrap)
    {
        if (wrap == null) return;
        if (_captureHolds > 0) _heldCaptures.Add(wrap);
        else wrap.Dispose();
    }

    private static bool ParamsEqual(in GpuRenderer.Params a, in GpuRenderer.Params b)
    {
        var sa = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref Unsafe.AsRef(in a), 1));
        var sb = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref Unsafe.AsRef(in b), 1));
        return sa.SequenceEqual(sb);
    }

    private static void GateGroups(ref GpuRenderer.Params p, PluginConfig c)
    {
        if (!c.EnColorBalance) p.ColorBalance = 0f;
        if (!c.EnTealOrange) p.TealOrange = 0f;
        if (!c.EnSplitTone) p.StAmount = 0f;
        if (!c.EnBleach) p.Bleach = 0f;
        if (!c.EnGradMap) p.GradMap = 0f;
        if (!c.EnGlow) { p.BloomAmount = 0f; p.Halation = 0f; p.GodrayAmount = 0f; p.Orton = 0f; p.Glamour = 0f; p.AnamAmount = 0f; }
        if (!c.EnLens) { p.Vignette = 0f; p.Sharpen = 0f; p.Chroma = 0f; p.Grain = 0f; p.Letterbox = 0f; p.Prism = 0f; p.LeakAmt = 0f; p.WashAmount = 0f; p.ChromaClean = 0f;
                         p.FilmRolloff = 0f; p.FilmToe = 0f; p.FilmSat = 0f; p.LensVig = 0f; p.LensCornerSoft = 0f; }
        if (!c.EnWarp) { p.FisheyeAmt = 0f; p.FisheyeZoom = 1f; p.SwirlAmt = 0f; p.MosaicSize = 0f; p.KaleidoSegs = 0f; p.WaveAmt = 0f; p.GlitchAmt = 0f; p.FlowAmt = 0f; }
        if (!c.EnStylize) { p.EdgeAura = 0f; p.Iridescent = 0f; p.CausticsAmt = 0f; p.KuwaharaAmt = 0f; }
        if (!c.EnInk) p.InkAmount = 0f;
        if (!c.EnHalftone) p.HalftoneAmt = 0f;
        if (!c.EnCel) p.CelAmount = 0f;
        if (!c.EnTechnicolor) { p.TechniAmount = 0f; p.Techni2Amount = 0f; }
        if (!c.EnFog) p.FogStrength = 0f;
        if (!c.EnMist) p.MistAmount = 0f;
        if (!c.EnSubjectIso) p.BgPushStrength = 0f;
        if (!c.EnRim) { p.RimStrength = 0f; p.SubjectPop = 0f; }
        if (!c.EnBackdrop) { p.BgRecolor = 0f; p.BgWarp = 0; }
        if (!c.EnHalo) p.HaloAmount = 0f;
        if (!c.EnFrost) p.FrostAmount = 0f;
        if (!c.EnBgFill) p.BgFill = 0f;
        if (!c.EnBgBlur) p.BgBlur = 0f;
        if (!c.EnTiltShift) p.TiltAmt = 0f;
        if (!c.EnDof) p.DofStrength = 0f;
        if (!c.EnVhs) { p.VhsStatic = 0f; p.VhsScan = 0f; p.VhsDropout = 0f; p.VhsRoll = 0f; p.VhsDesat = 0f; p.VhsVignette = 0f; }
        if (!c.EnUnderwater) { p.UwTint = 0f; p.UwCaustic = 0f; p.UwMotes = 0f; p.UwShafts = 0f; p.UwFog = 0f; }
        if (!c.EnGround) p.GroundShadow = 0f;
        if (!c.EnHud) p.HudIntensity = 0f;
        if (!c.EnWet) p.WetAmount = 0f;
        if (!c.EnShadow) p.ShadowAmount = 0f;
        if (!c.EnEdge) { p.EdgeErode = 0f; p.EdgeDespill = 0f; p.EdgeWrap = 0f; }
        if (!c.EnGobo) p.GoboAmount = 0f;
        if (!c.EnBeauty) p.BeautyAmount = 0f;
        if (!c.EnSkin) { p.SkinWarmth = 0f; p.SkinFlush = 0f; }
        if (!c.EnBacklight) p.BacklightAmount = 0f;
        if (!c.EnSpot) p.SpotAmount = 0f;
        if (!c.EnParticles) { p.ParticleAmount = 0f; p.BokehAmount = 0f; }
        p.ParticleAmount = 0f; p.BokehAmount = 0f;
    }

    private float AnimTime(PluginConfig cfg) => cfg.Phase;

    private void StartCapture(uint viewportId)
    {
        var args = new ImGuiViewportTextureArgs
        {
            ViewportId = viewportId,
            TakeBeforeImGuiRender = true,
            KeepTransparency = false,
        };

        _ = Task.Run(async () =>
        {
            try
            {
                var wrap = await Services.TextureProvider
                    .CreateFromImGuiViewportAsync(args, "gposestudio-live").ConfigureAwait(false);
                if (_disposed) { wrap.Dispose(); return; }
                var prev = Interlocked.Exchange(ref _incoming, wrap);
                prev?.Dispose();
            }
            catch (Exception ex)
            {
                Services.Log.Error(ex, "LiveOverlay capture failed");
            }
            finally
            {
                _needCapture = false;
                _depthSnapWanted = true;
                _capturing = false;
            }
        });
    }

    private static void BlitOverGame(ImTextureID tex, Vector2 pos, Vector2 size, GposePanel.Rect[] holes)
    {
        var dl = ImGui.GetBackgroundDrawList();
        var max = pos + size;

        var clamped = new List<(float x0, float y0, float x1, float y1)>(holes.Length);
        var ys = new SortedSet<float> { pos.Y, max.Y };
        foreach (var r in holes)
        {
            float x0 = Math.Max(r.X, pos.X), y0 = Math.Max(r.Y, pos.Y);
            float x1 = Math.Min(r.X + r.W, max.X), y1 = Math.Min(r.Y + r.H, max.Y);
            if (x1 <= x0 || y1 <= y0) continue;
            if ((x1 - x0) >= size.X * 0.7f && (y1 - y0) >= size.Y * 0.7f) continue;
            clamped.Add((x0, y0, x1, y1));
            ys.Add(y0); ys.Add(y1);
        }
        if (clamped.Count == 0) { dl.AddImage(tex, pos, max); return; }

        var yb = new List<float>(ys);
        var ex = new List<(float a, float b)>();
        for (int i = 0; i + 1 < yb.Count; i++)
        {
            float ya = yb[i], yc = yb[i + 1];
            if (yc <= ya) continue;
            float mid = (ya + yc) * 0.5f;

            ex.Clear();
            foreach (var c in clamped)
                if (c.y0 <= mid && c.y1 >= mid) ex.Add((c.x0, c.x1));
            ex.Sort((p1, p2) => p1.a.CompareTo(p2.a));

            float cursor = pos.X;
            foreach (var e in ex)
            {
                if (e.a > cursor) Region(dl, tex, pos, size, new Vector2(cursor, ya), new Vector2(e.a, yc));
                cursor = Math.Max(cursor, e.b);
            }
            if (cursor < max.X) Region(dl, tex, pos, size, new Vector2(cursor, ya), new Vector2(max.X, yc));
        }
    }

    private static void Region(ImDrawListPtr dl, ImTextureID tex, Vector2 fullPos, Vector2 fullSize, Vector2 a, Vector2 b)
    {
        if (b.X <= a.X || b.Y <= a.Y) return;
        dl.AddImage(tex, a, b, (a - fullPos) / fullSize, (b - fullPos) / fullSize);
    }

    private static bool IsEffectivelyBlack(byte[] rgba)
    {
        int px = rgba.Length / 4;
        if (px <= 0) return false;
        int step = Math.Max(1, px / 4096);
        for (int i = 0; i < px; i += step)
        {
            int o = i * 4;
            if (rgba[o] > 8 || rgba[o + 1] > 8 || rgba[o + 2] > 8) return false;
        }
        return true;
    }

    private static void SaveImageAsync(int w, int h, byte[] rgba, string dir, Action<string>? done)
    {
        bool jpeg = Plugin.Config.ExportFormat == 1;
        int quality = Plugin.Config.ExportJpegQuality;
        bool framed = Plugin.Config.EnFrame;
        var fopts = Plugin.Config.FrameOpts();
        string? embed = (!jpeg && Plugin.Config.EmbedLookInPng)
                        ? LookStore.Capture(Plugin.Config, forSharing: true) : null;
        _ = Task.Run(async () =>
        {
            try
            {
                if (framed)
                    (w, h, rgba) = Frame.Compose(w, h, rgba, in fopts, allowAlpha: !jpeg);
                Directory.CreateDirectory(dir);
                string ext = jpeg ? "jpg" : "png";
                var path = Path.Combine(dir, $"gpose_{DateTime.Now:yyyyMMdd_HHmmss_fff}.{ext}");
                byte[] bytes = jpeg ? Jpeg.Encode(w, h, rgba, quality) : Png.Encode(w, h, rgba, embed);
                var tmp = path + ".tmp";
                await File.WriteAllBytesAsync(tmp, bytes).ConfigureAwait(false);
                File.Move(tmp, path, overwrite: true);
                done?.Invoke(path);
            }
            catch (Exception ex)
            {
                Services.Log.Error(ex, "image save failed");
                done?.Invoke($"error: {ex.Message}");
            }
        });
    }

    private const int PieceSlots = 256;
    private readonly GpuRenderer?[] _regionGpu = new GpuRenderer?[PieceSlots];
    private readonly PluginConfig?[] _regionCfg = new PluginConfig?[PieceSlots];
    private readonly string?[] _regionFrom = new string?[PieceSlots];
    private readonly GpuRenderer.Params[] _regionBase = new GpuRenderer.Params[PieceSlots];
    private readonly GpuRenderer.Params[] _regionParams = new GpuRenderer.Params[PieceSlots];
    private readonly bool[] _regionHave = new bool[PieceSlots];
    private readonly nint[] _regionOut = new nint[PieceSlots];
    private readonly float[] _regionMix = new float[PieceSlots];
    private readonly int[] _regionOutside = new int[PieceSlots];
    private readonly string?[]?[] _mergeFrom = new string?[PieceSlots][];
    private readonly string?[] _mergeOut = new string?[PieceSlots];

    private static int PieceKey(int insideBits) => (insideBits >> 3) & 255;

    private static List<MaskRegions.Piece> RegionPieces(PluginConfig cfg)
    {
        var active = new List<int>(3);
        foreach (var i in cfg.MaskRegionStack()) if (cfg.MaskRegionActive(i)) active.Add(i);
        return MaskRegions.PlanPieces(active, cfg.MaskRegionOverlap);
    }

    private string PieceOverrides(PluginConfig cfg, in MaskRegions.Piece piece, int key)
    {
        if (piece.Masks.Length == 1) return cfg.MaskOverrides(piece.Masks[0]);
        var src = new string?[piece.Masks.Length];
        for (int k = 0; k < src.Length; k++) src[k] = cfg.MaskOverrides(piece.Masks[k]);
        var prev = _mergeFrom[key];
        bool same = prev != null && prev.Length == src.Length && _mergeOut[key] != null;
        for (int k = 0; same && k < src.Length; k++) same = ReferenceEquals(prev![k], src[k]);
        if (!same) { _mergeFrom[key] = src; _mergeOut[key] = MaskRegions.Merge(src); }
        return _mergeOut[key]!;
    }

    private static float PieceMix(PluginConfig cfg, in MaskRegions.Piece piece)
    {
        float sum = 0f;
        foreach (var i in piece.Masks) sum += cfg.MaskRegionMix(i);
        return sum / Math.Max(piece.Masks.Length, 1);
    }

    private void DrawRegions(PluginConfig cfg, in GpuRenderer.Params baseP, nint srcPtr, nint depthSrv, int w, int h,
                             float depthScaleX, float depthScaleY, bool depthTrusted, nint[] memeSrvs, bool inputsMoved,
                             Vector2 pos, Vector2 size, List<nint>? collect = null)
    {
        bool suppressed = baseP.DebugView != 0 || baseP.Bypass != 0;
        Span<bool> used = stackalloc bool[PieceSlots];
        if (!suppressed)
        {
            foreach (var piece in RegionPieces(cfg))
            {
                int k = PieceKey(piece.Inside);
                used[k] = true;
                string ov = PieceOverrides(cfg, piece, k);
                float mix = PieceMix(cfg, piece);
                if (!_regionHave[k] || inputsMoved || !ReferenceEquals(ov, _regionFrom[k])
                    || mix != _regionMix[k] || piece.Outside != _regionOutside[k] || !ParamsEqual(in baseP, in _regionBase[k]))
                {
                    var rc = _regionCfg[k] ??= new PluginConfig();
                    MaskRegions.BuildVariant(cfg, ov, rc);
                    _regionFrom[k] = ov;
                    _regionBase[k] = baseP;
                    _regionMix[k] = mix;
                    _regionOutside[k] = piece.Outside;
                    var rp = RegionParams(rc, piece.Inside, piece.Outside, mix, in baseP, w, h, depthScaleX, depthScaleY, depthTrusted);
                    if (!_regionHave[k] || inputsMoved || !ParamsEqual(in rp, in _regionParams[k]))
                    {
                        var gpu = _regionGpu[k] ??= new GpuRenderer(Services.PluginInterface.UiBuilder.DeviceHandle);
                        nint o = gpu.Render(srcPtr, depthSrv, w, h, rp, memeSrvs);
                        if (o == 0) { _regionHave[k] = false; continue; }
                        _regionOut[k] = o;
                        _regionParams[k] = rp;
                        _regionHave[k] = true;
                    }
                }
                if (_regionHave[k] && _regionOut[k] != 0 && collect != null) collect.Add(_regionOut[k]);
                else if (_regionHave[k] && _regionOut[k] != 0)
                    BlitOverGame(new ImTextureID(_regionOut[k]), pos, size, _gposeRects);
            }
        }
        for (int k = 0; k < PieceSlots; k++) if (!used[k]) ReleaseRegion(k);
    }

    private GpuRenderer.Params RegionParams(PluginConfig rc, int inside, int outside, float mix, in GpuRenderer.Params baseP,
                                            int w, int h, float depthScaleX, float depthScaleY, bool depthTrusted)
    {
        float t = rc.Phase;
        var rp = BuildParams(rc, w, h, depthScaleX, depthScaleY, depthTrusted, t);
        rp.RegionMask = inside;
        rp.RegionExclude = outside;
        rp.RegionOpacity = Math.Clamp(mix, 0f, 1f);
        rp.DebugView = 0;
        rp.Cutout = 0;
        rp.Bypass = 0;
        return rp;
    }

    private void CompositeRegionsForExport(PluginConfig cfg, in GpuRenderer.Params exportP, int iw, int ih, byte[] rgba,
                                           nint srcPtr, nint depthSrv, int w, int h, int scale,
                                           float depthScaleX, float depthScaleY, bool depthTrusted, nint[] memeSrvs, bool cutout)
    {
        var gpu = _gpu;
        if (gpu == null || exportP.Bypass != 0) return;
        foreach (var piece in RegionPieces(cfg))
        {
            var rc = new PluginConfig();
            MaskRegions.BuildVariant(cfg, PieceOverrides(cfg, piece, PieceKey(piece.Inside)), rc);
            var rp = RegionParams(rc, piece.Inside, piece.Outside, PieceMix(cfg, piece), in exportP,
                                  w, h, depthScaleX, depthScaleY, depthTrusted);
            if (cutout && cfg.LiveMaskBits(cfg.ExportCutoutMasks) == 0) { rp.BgRecolor = 0f; rp.BgFill = 0f; }
            if (gpu.Render(srcPtr, depthSrv, w * scale, h * scale, rp, memeSrvs, scale) == 0) continue;
            var rr = gpu.ReadbackLastOutput();
            if (rr is not { } reg || reg.Width != iw || reg.Height != ih) continue;
            var src = reg.Rgba;
            Parallel.For(0, ih, y =>
            {
                int row = y * iw * 4;
                for (int x = 0; x < iw; x++)
                {
                    int o = row + x * 4;
                    int al = src[o + 3];
                    if (al == 0) continue;
                    int ia = 255 - al;
                    rgba[o]     = (byte)((rgba[o]     * ia + src[o]     * al + 127) / 255);
                    rgba[o + 1] = (byte)((rgba[o + 1] * ia + src[o + 1] * al + 127) / 255);
                    rgba[o + 2] = (byte)((rgba[o + 2] * ia + src[o + 2] * al + 127) / 255);
                }
            });
        }
    }

    private void RemoveMasksFromExport(PluginConfig cfg, in GpuRenderer.Params exportP, int iw, int ih, byte[] rgba,
                                       nint srcPtr, nint depthSrv, int w, int h, int scale, nint[] memeSrvs)
    {
        var gpu = _gpu;
        int bits = cfg.LiveMaskBits(cfg.ExportExcludeMasks);
        if (gpu == null || ZoneBits.MaskPart(bits) == 0) return;
        var rp = exportP;
        rp.Cutout = 0;
        rp.Bypass = 0;
        rp.DebugView = 0;
        rp.RegionMask = bits;
        rp.RegionExclude = 0;
        rp.RegionOpacity = 1f;
        if (gpu.Render(srcPtr, depthSrv, w * scale, h * scale, rp, memeSrvs, scale) == 0) return;
        var rr = gpu.ReadbackLastOutput();
        if (rr is not { } cover || cover.Width != iw || cover.Height != ih) return;
        var coverage = cover.Rgba;
        Parallel.For(0, ih, y =>
        {
            int row = y * iw * 4;
            for (int x = 0; x < iw; x++)
            {
                int o = row + x * 4 + 3;
                int c = coverage[o];
                if (c == 0) continue;
                rgba[o] = (byte)((rgba[o] * (255 - c) + 127) / 255);
            }
        });
    }

    private void ReleaseRegion(int k)
    {
        if (_regionGpu[k] == null && !_regionHave[k]) return;
        _regionGpu[k]?.Dispose();
        _regionGpu[k] = null;
        _regionHave[k] = false;
        _regionOut[k] = 0;
        _regionFrom[k] = null;
        _regionOutside[k] = 0;
        _mergeFrom[k] = null;
        _mergeOut[k] = null;
    }

    private void ReleaseRegions() { for (int k = 0; k < PieceSlots; k++) ReleaseRegion(k); }

    private void ExportFrame(PluginConfig cfg, GpuRenderer.Params p, nint srcPtr, nint depthSrv, int w, int h,
                             float depthScaleX, float depthScaleY, bool depthTrusted, nint[] memeSrvs)
    {
        _exportPending = false;
        var gpu = _gpu;
        if (gpu == null) return;
        bool jpegOut = Plugin.Config.ExportFormat == 1;
        var dir = _exportDir;
        var done = _exportDone;

        bool debugWasOn = p.DebugView != 0;
        if (debugWasOn) p.DebugView = 0;

        bool cutout = Plugin.Config.ExportTransparent && !jpegOut;
        if (cutout)
        {
            p.Cutout = 1;
            if (Plugin.Config.LiveMaskBits(Plugin.Config.ExportCutoutMasks) == 0)
            {
                p.BgRecolor = 0f;
                p.BgFill = 0f;
            }
        }

        int scale = Math.Clamp(Plugin.Config.ExportScale, 1, 4);
        while (scale > 1 && ((long)w * scale > 16384 || (long)h * scale > 16384)) scale >>= 1;

        if (gpu.Render(srcPtr, depthSrv, w * scale, h * scale, p, memeSrvs, scale) == 0)
        {
            done?.Invoke("error: the export render failed");
            _haveRender = false; _lastOutSrv = 0; _lastDepthSrv = 0;
            return;
        }

        var rb = gpu.ReadbackLastOutput();
        if (rb is { } img)
        {
            CompositeRegionsForExport(cfg, in p, img.Width, img.Height, img.Rgba, srcPtr, depthSrv, w, h, scale,
                                      depthScaleX, depthScaleY, depthTrusted, memeSrvs, cutout);
            if (cutout) RemoveMasksFromExport(cfg, in p, img.Width, img.Height, img.Rgba, srcPtr, depthSrv, w, h, scale, memeSrvs);
            if (!cutout && IsEffectivelyBlack(img.Rgba))
                done?.Invoke("warning: the exported image is black. Change any control to force a re-render, then export again.");

            var (cw, ch, crgba) = CropForExport(img.Width, img.Height, img.Rgba, Plugin.Config.ExportAspect);
            if (Plugin.Config.ShowGuides)
                BurnGuidesInto(crgba, cw, ch, Plugin.Config, scale);
            if (Plugin.Config.EnText && Plugin.Config.Texts is { Count: > 0 })
            {
                var (tx0, ty0, tx1, ty1) = CropFrac(Plugin.Config.ExportAspect, (float)img.Width / img.Height);
                TextRender.Compose(crgba, cw, ch, SnapshotTexts(Plugin.Config), tx0, ty0, tx1, ty1);
            }
            SaveImageAsync(cw, ch, crgba, dir, done);
        }
        else done?.Invoke("error: GPU readback failed");

        _haveRender = false; _lastOutSrv = 0; _lastDepthSrv = 0;
        if (scale > 1) _captureChanged = true;
    }

    private void Teardown()
    {
        DepthAvailable = false;
        ReleaseCapture(_capture);
        _capture = null;
        var staged = Interlocked.Exchange(ref _incoming, null);
        staged?.Dispose();
        _haveRender = false;
        _lastOutSrv = 0;
        _lastDepthSrv = 0;
        _captureChanged = false;
        _framesSinceRender = 0;
        _capturing = false;
        _captureStartedAt = 0;
        _depthSeenSrv = 0;
        _depthSettled = 0;
        ReleaseRegions();
    }

    public void Dispose()
    {
        _disposed = true;
        Services.PluginInterface.UiBuilder.Draw -= OnDraw;
        Services.Framework.Update -= OnFrameworkUpdate;
        DisposeTextCache();
        Teardown();
        foreach (var held in _heldCaptures) held.Dispose();
        _heldCaptures.Clear();
        _gpu?.Dispose();
        _gpu = null;
    }
}
