using System;
using System.Collections.Generic;
using System.IO;
using Dalamud.Configuration;

namespace GPoseStudio;

public sealed class PluginConfig : IPluginConfiguration
{
    public const int CurrentVersion = 4;

    public int Version { get; set; } = 1;

    public string OutputDirectory { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "GPoseStudio");

    public bool SwapRedBlue { get; set; } = true;
    public bool FlipVertical { get; set; } = false;

    public bool LivePreview { get; set; } = false;

    public float UiAccentR { get; set; } = 0.49f;
    public float UiAccentG { get; set; } = 0.36f;
    public float UiAccentB { get; set; } = 1.0f;
    public bool UiRailIcons { get; set; } = false;
    public bool UiCompact { get; set; } = false;
    public int UiPage { get; set; } = 0;
    public float Phase { get; set; } = 0f;

    public float Exposure { get; set; } = 0f;
    public float Contrast { get; set; } = 0f;
    public float Saturation { get; set; } = 0f;
    public float Temperature { get; set; } = 0f;
    public float Tint { get; set; } = 0f;
    public float Lift { get; set; } = 0f;
    public float Gamma { get; set; } = 0f;
    public float Gain { get; set; } = 0f;
    public float Vibrance { get; set; } = 0f;
    public float Vignette { get; set; } = 0f;
    public float Sharpen { get; set; } = 0f;
    public float Chroma { get; set; } = 0f;
    public float Grain { get; set; } = 0f;
    public float Dither { get; set; } = 1f;
    public bool EnInk { get; set; } = false;
    public float InkAmount { get; set; } = 0.7f;
    public float InkRadius { get; set; } = 1.2f;
    public float InkTau { get; set; } = 1.0f;
    public float InkSoft { get; set; } = 200f;
    public float InkThresh { get; set; } = -0.01f;
    public float InkGate { get; set; } = 0.014f;
    public float InkCoherence { get; set; } = 0.5f;
    public float InkPaper { get; set; } = 0f;
    public float InkR { get; set; } = 0.10f;
    public float InkG { get; set; } = 0.07f;
    public float InkB { get; set; } = 0.06f;
    public int ZoneInk { get; set; } = 3;

    public bool EnHalftone { get; set; } = false;
    public float HalftoneAmt { get; set; } = 0.8f;
    public float HalftonePitch { get; set; } = 4.5f;
    public float HalftoneAngle { get; set; } = 22f;
    public float HalftoneSoft { get; set; } = 0.45f;
    public int HalftoneMode { get; set; } = 0;
    public float HtInkR { get; set; } = 0.08f;
    public float HtInkG { get; set; } = 0.06f;
    public float HtInkB { get; set; } = 0.06f;
    public float HtPaperR { get; set; } = 1.00f;
    public float HtPaperG { get; set; } = 0.98f;
    public float HtPaperB { get; set; } = 0.95f;
    public int ZoneHalftone { get; set; } = 7;

    public bool EnCel { get; set; } = false;
    public float CelAmount { get; set; } = 0.85f;
    public float CelSteps { get; set; } = 4f;
    public float CelSoft { get; set; } = 0.30f;
    public float CelChroma { get; set; } = 0.15f;
    public float CelTint { get; set; } = 0.35f;
    public float CelTintR { get; set; } = 0.62f;
    public float CelTintG { get; set; } = 0.52f;
    public float CelTintB { get; set; } = 0.95f;
    public int ZoneCel { get; set; } = 3;
    public bool PerceptualColor { get; set; } = false;
    public float Letterbox { get; set; } = 0f;

    public float BlackPoint { get; set; } = 0f;
    public float WhitePoint { get; set; } = 1f;
    public float HueShift { get; set; } = 0f;

    public float Bleach { get; set; } = 0f;
    public float BleachContrast { get; set; } = 1.25f;

    public float TealOrange { get; set; } = 0f;
    public float TealOrangePunch { get; set; } = 1.18f;
    public float ToShadowR { get; set; } = 0.0f; public float ToShadowG { get; set; } = 0.55f; public float ToShadowB { get; set; } = 0.62f;
    public float ToHighR { get; set; } = 1.0f; public float ToHighG { get; set; } = 0.62f; public float ToHighB { get; set; } = 0.22f;

    public float ColorBalance { get; set; } = 0f;
    public float CbShadowR { get; set; } = 0.5f; public float CbShadowG { get; set; } = 0.5f; public float CbShadowB { get; set; } = 0.5f;
    public float CbMidR { get; set; } = 0.5f; public float CbMidG { get; set; } = 0.5f; public float CbMidB { get; set; } = 0.5f;
    public float CbHighR { get; set; } = 0.5f; public float CbHighG { get; set; } = 0.5f; public float CbHighB { get; set; } = 0.5f;

    public float FisheyeAmt { get; set; } = 0f;
    public float FisheyeZoom { get; set; } = 1f;
    public float SwirlAmt { get; set; } = 0f;
    public float SwirlRadius { get; set; } = 0.45f;
    public float MosaicSize { get; set; } = 0f;
    public float KaleidoSegs { get; set; } = 0f;
    public float KaleidoRot { get; set; } = 0f;

    public float BloomAmount { get; set; } = 0f;
    public float BloomThreshold { get; set; } = 0.7f;
    public float BloomRadius { get; set; } = 2.5f;

    public float Halation { get; set; } = 0f;
    public float HalationR { get; set; } = 1.0f; public float HalationG { get; set; } = 0.45f; public float HalationB { get; set; } = 0.30f;

    public float GodrayAmount { get; set; } = 0f;
    public float GodrayLightX { get; set; } = 0.5f;
    public float GodrayLightY { get; set; } = 0.35f;
    public float GodrayDecay { get; set; } = 0.96f;
    public float GodrayThreshold { get; set; } = 0.6f;
    public float GodrayR { get; set; } = 1.0f; public float GodrayG { get; set; } = 0.95f; public float GodrayB { get; set; } = 0.85f;

    public float FogStart { get; set; } = 0f;
    public float FogStrength { get; set; } = 0f;
    public float FogColorR { get; set; } = 0.62f;
    public float FogColorG { get; set; } = 0.68f;
    public float FogColorB { get; set; } = 0.78f;
    public float BgPushStart { get; set; } = 0.05f;
    public float BgPushStrength { get; set; } = 0f;
    public float DofFocus { get; set; } = 0.03f;
    public float DofRange { get; set; } = 0.08f;
    public float DofStrength { get; set; } = 0f;

    public float RimStrength { get; set; } = 0f;
    public float RimThreshold { get; set; } = 0.01f;
    public float RimWidth { get; set; } = 2f;
    public float RimR { get; set; } = 1f; public float RimG { get; set; } = 1f; public float RimB { get; set; } = 1f;

    public float BgRecolor { get; set; } = 0f;
    public float BgRecolorStart { get; set; } = 0.15f;
    public float BgRecolorFeather { get; set; } = 0.08f;
    public float BgTopR { get; set; } = 0.30f; public float BgTopG { get; set; } = 0.40f; public float BgTopB { get; set; } = 0.62f;
    public float BgBotR { get; set; } = 0.10f; public float BgBotG { get; set; } = 0.12f; public float BgBotB { get; set; } = 0.20f;

    public float BgBlur { get; set; } = 0f;
    public float BgBlurStart { get; set; } = 0.06f;
    public float Orton { get; set; } = 0f;
    public float Glamour { get; set; } = 0f;
    public float GlamourMist { get; set; } = 0.3f;
    public float SoftBlurRadius { get; set; } = 3f;

    public float GradMap { get; set; } = 0f;
    public float GmShadowR { get; set; } = 0.10f; public float GmShadowG { get; set; } = 0.05f; public float GmShadowB { get; set; } = 0.22f;
    public float GmMidR { get; set; } = 0.72f; public float GmMidG { get; set; } = 0.18f; public float GmMidB { get; set; } = 0.42f;
    public float GmHighR { get; set; } = 1.0f; public float GmHighG { get; set; } = 0.86f; public float GmHighB { get; set; } = 0.55f;

    public float Dehaze { get; set; } = 0f;
    public float WaveAmt { get; set; } = 0f;
    public float WaveFreq { get; set; } = 24f;
    public float WavePhase { get; set; } = 0f;
    public float GlitchAmt { get; set; } = 0f;
    public float GlitchBlocks { get; set; } = 24f;

    public float StShadowR { get; set; } = 0.45f; public float StShadowG { get; set; } = 0.48f; public float StShadowB { get; set; } = 0.55f;
    public float StHighR { get; set; } = 0.55f; public float StHighG { get; set; } = 0.50f; public float StHighB { get; set; } = 0.42f;
    public float StBalance { get; set; } = 0.5f;
    public float StAmount { get; set; } = 0f;
    public float Clarity { get; set; } = 0f;
    public float TiltAmt { get; set; } = 0f;
    public float TiltFocus { get; set; } = 0.5f;
    public float TiltRange { get; set; } = 0.2f;
    public float FlowAmt { get; set; } = 0f;
    public float FlowScale { get; set; } = 6f;
    public float FlowSeed { get; set; } = 3f;

    public int ScopeMode { get; set; } = 0;
    public float ScopeSplit { get; set; } = 0.08f;
    public float ScopeSoft { get; set; } = 0.05f;

    public float EdgeAura { get; set; } = 0f;
    public float EdgeWidth { get; set; } = 1.5f;
    public float EdgeThreshold { get; set; } = 0.07f;
    public float EdgeR { get; set; } = 0.5f; public float EdgeG { get; set; } = 0.82f; public float EdgeB { get; set; } = 1.0f;

    public float Iridescent { get; set; } = 0f;
    public float IridFreq { get; set; } = 3f;
    public float IridShift { get; set; } = 0f;

    public float Prism { get; set; } = 0f;

    public float LeakAmt { get; set; } = 0f;
    public float LeakAngle { get; set; } = 0.8f;
    public float LeakR { get; set; } = 1.0f; public float LeakG { get; set; } = 0.6f; public float LeakB { get; set; } = 0.3f;

    public float AnamAmount { get; set; } = 0f;
    public float AnamThreshold { get; set; } = 0.6f;
    public float AnamLength { get; set; } = 12f;
    public float AnamR { get; set; } = 0.42f; public float AnamG { get; set; } = 0.62f; public float AnamB { get; set; } = 1.0f;

    public float HlRecovery { get; set; } = 0f;
    public float SubjectPop { get; set; } = 0f;

    public float HaloAmount { get; set; } = 0f;
    public float HaloSplit { get; set; } = 0.1f;
    public float HaloR { get; set; } = 1.0f; public float HaloG { get; set; } = 0.95f; public float HaloB { get; set; } = 0.85f;

    public float FrostAmount { get; set; } = 0f;
    public float FrostCoverage { get; set; } = 0.4f;
    public float FrostFeather { get; set; } = 0.4f;

    public float WashAmount { get; set; } = 0f;
    public float WashX { get; set; } = 0.5f;
    public float WashY { get; set; } = 0.3f;
    public float WashR { get; set; } = 1.0f; public float WashG { get; set; } = 0.92f; public float WashB { get; set; } = 0.78f;

    public float CausticsAmt { get; set; } = 0f;
    public float CausticsScale { get; set; } = 9f;
    public float CausticsR { get; set; } = 0.68f; public float CausticsG { get; set; } = 0.90f; public float CausticsB { get; set; } = 1.0f;

    public float ChromaClean { get; set; } = 0f;
    public float Denoise { get; set; } = 0f;
    public float DenoiseEdge { get; set; } = 0.06f;

    public float KuwaharaAmt { get; set; } = 0f;
    public float KuwaharaFlow { get; set; } = 0f;
    public float KuwaharaRadius { get; set; } = 4f;

    public float BgFill { get; set; } = 0f;
    public float BgFillStart { get; set; } = 0.1f;
    public float BgFillFeather { get; set; } = 0.05f;
    public float BgFillR { get; set; } = 0.5f;
    public float BgFillG { get; set; } = 0.5f;
    public float BgFillB { get; set; } = 0.5f;

    public int BgStyle { get; set; } = 0;
    public float BgScale { get; set; } = 8f;
    public float BgAngle { get; set; } = 0f;
    public float BgGrain { get; set; } = 0f;
    public int BgWarp { get; set; } = 0;
    public float BgWarpAmt { get; set; } = 0.5f;
    public float BgWarpScale { get; set; } = 4f;
    public float BgWarpAmt2 { get; set; } = 0.5f;
    public float BgWarpScale2 { get; set; } = 4f;
    public float BgWarpX { get; set; } = 0.5f;
    public float BgWarpY { get; set; } = 0.5f;
    public float BgOffX { get; set; } = 0f;
    public float BgOffY { get; set; } = 0f;
    public float BgScaleY { get; set; } = 8f;
    public float BgSharp { get; set; } = 0f;
    public float BgMidR { get; set; } = 0.20f; public float BgMidG { get; set; } = 0.26f; public float BgMidB { get; set; } = 0.41f;
    public float BgMetallic { get; set; } = 0f;
    public float BgRoughness { get; set; } = 0.5f;
    public float BgSpecular { get; set; } = 0f;
    public float BgNormal { get; set; } = 0f;
    public float BgFresnel { get; set; } = 0f;
    public float BgLightX { get; set; } = -0.4f;
    public float BgLightY { get; set; } = 0.5f;
    public float BgLightZ { get; set; } = 0.7f;
    public float BgLightInt { get; set; } = 0f;
    public float BgCol4R { get; set; } = 1.0f; public float BgCol4G { get; set; } = 0.92f; public float BgCol4B { get; set; } = 0.80f;
    public float BgFbm { get; set; } = 4f;
    public float BgStars { get; set; } = 0f;
    public float BgStarDensity { get; set; } = 40f;
    public float BgStarSize { get; set; } = 0.3f;
    public float BgGlow { get; set; } = 0f;
    public float BgVignette { get; set; } = 0f;
    public float BgVignetteSize { get; set; } = 0.6f;
    public float BgHueVar { get; set; } = 0f;
    public float BgBright { get; set; } = 0f;
    public float BgNebWarp { get; set; } = 0f;
    public float BgNebContrast { get; set; } = 0f;
    public float BgVoidCore { get; set; } = 0f;
    public float BgVoidRing { get; set; } = 0f;
    public float BgTwist { get; set; } = 0f;
    public float BgHaze { get; set; } = 0f;
    public float BgSparkle { get; set; } = 0f;
    public float BgDisperse { get; set; } = 0f;
    public float BgRingWidth { get; set; } = 1f;
    public float BgRing2 { get; set; } = 0f;
    public float BgEmbers { get; set; } = 0f;
    public float BgFlow { get; set; } = 0f;
    public float BgCol5R { get; set; } = 0.25f; public float BgCol5G { get; set; } = 0.33f; public float BgCol5B { get; set; } = 0.515f;
    public float BgCol6R { get; set; } = 0.15f; public float BgCol6G { get; set; } = 0.19f; public float BgCol6B { get; set; } = 0.305f;
    public float BgEmberSize { get; set; } = 0.3f;
    public float BgKeepVfx { get; set; } = 0.85f;
    public float VhsStatic { get; set; } = 0f;
    public float VhsScan { get; set; } = 0f;
    public float VhsScanCount { get; set; } = 300f;
    public float VhsDropout { get; set; } = 0f;
    public float VhsRoll { get; set; } = 0f;
    public float VhsRollPos { get; set; } = 0.3f;
    public float VhsDesat { get; set; } = 0f;
    public float VhsVignette { get; set; } = 0f;
    public float BgCausticAmt { get; set; } = 0f;
    public float BgShafts { get; set; } = 0f;
    public float BgBubbles { get; set; } = 0f;
    public float UwTint { get; set; } = 0f;
    public float UwTintR { get; set; } = 0.10f; public float UwTintG { get; set; } = 0.38f; public float UwTintB { get; set; } = 0.45f;
    public float UwCaustic { get; set; } = 0f;
    public float UwMotes { get; set; } = 0f;
    public float UwShafts { get; set; } = 0f;
    public float UwFog { get; set; } = 0f;
    public float BgReflect { get; set; } = 0f;
    public float BgMatDisp { get; set; } = 0f;
    public float BgAniso { get; set; } = 0f;
    public float BgEnvSharp { get; set; } = 0.5f;
    public float BgEnvR { get; set; } = 0.6f; public float BgEnvG { get; set; } = 0.7f; public float BgEnvB { get; set; } = 1.0f;
    public float BgClearcoat { get; set; } = 0f;
    public int BgGradType { get; set; } = 0;
    public int BgPatMode { get; set; } = 0;
    public float BgPatStrength { get; set; } = 0.5f;
    public float BgPatAngle { get; set; } = 0f;
    public int UnivBase { get; set; } = 1;
    public int UnivNoise { get; set; } = 1;
    public int UnivPattern { get; set; } = 0;
    public int UnivBlend { get; set; } = 5;
    public float UnivNoiseAmt { get; set; } = 0.6f;
    public float UnivNoiseScale { get; set; } = 0.5f;
    public float UnivWarp { get; set; } = 0.3f;
    public float UnivDetail { get; set; } = 0.3f;
    public float BgBTopR { get; set; } = 0.30f;
    public float BgBTopG { get; set; } = 0.40f;
    public float BgBTopB { get; set; } = 0.62f;
    public float BgBBotR { get; set; } = 0.10f;
    public float BgBBotG { get; set; } = 0.12f;
    public float BgBBotB { get; set; } = 0.20f;
    public int BgBStyle { get; set; } = 0;
    public float BgBScale { get; set; } = 8f;
    public float BgBAngle { get; set; } = 0f;
    public float BgBGrain { get; set; } = 0f;
    public int BgBWarp { get; set; } = 0;
    public float BgBWarpAmt { get; set; } = 0.5f;
    public float BgBWarpScale { get; set; } = 4f;
    public float BgBOffX { get; set; } = 0f;
    public float BgBOffY { get; set; } = 0f;
    public float BgBScaleY { get; set; } = 8f;
    public float BgBSharp { get; set; } = 0f;
    public float BgBWarpX { get; set; } = 0.5f;
    public float BgBWarpY { get; set; } = 0.5f;
    public float BgBWarpAmt2 { get; set; } = 0.5f;
    public float BgBWarpScale2 { get; set; } = 4f;
    public float BgBMidR { get; set; } = 0.20f;
    public float BgBMidG { get; set; } = 0.26f;
    public float BgBMidB { get; set; } = 0.41f;
    public float BgBMetallic { get; set; } = 0f;
    public float BgBRoughness { get; set; } = 0.5f;
    public float BgBSpecular { get; set; } = 0f;
    public float BgBNormal { get; set; } = 0f;
    public float BgBFresnel { get; set; } = 0f;
    public float BgBLightX { get; set; } = -0.4f;
    public float BgBLightY { get; set; } = 0.5f;
    public float BgBLightZ { get; set; } = 0.7f;
    public float BgBLightInt { get; set; } = 0f;
    public float BgBCol4R { get; set; } = 1.0f;
    public float BgBCol4G { get; set; } = 0.92f;
    public float BgBCol4B { get; set; } = 0.80f;
    public float BgBFbm { get; set; } = 4f;
    public float BgBStars { get; set; } = 0f;
    public float BgBStarDensity { get; set; } = 40f;
    public float BgBStarSize { get; set; } = 0.3f;
    public float BgBGlow { get; set; } = 0f;
    public float BgBHueVar { get; set; } = 0f;
    public float BgBNebWarp { get; set; } = 0f;
    public float BgBNebContrast { get; set; } = 0f;
    public float BgBTwist { get; set; } = 0f;
    public float BgBHaze { get; set; } = 0f;
    public float BgBSparkle { get; set; } = 0f;
    public float BgBDisperse { get; set; } = 0f;
    public float BgBEmbers { get; set; } = 0f;
    public float BgBFlow { get; set; } = 0f;
    public float BgBCol5R { get; set; } = 0.25f;
    public float BgBCol5G { get; set; } = 0.33f;
    public float BgBCol5B { get; set; } = 0.515f;
    public float BgBCol6R { get; set; } = 0.15f;
    public float BgBCol6G { get; set; } = 0.19f;
    public float BgBCol6B { get; set; } = 0.305f;
    public float BgBEmberSize { get; set; } = 0.3f;
    public float BgBReflect { get; set; } = 0f;
    public float BgBMatDisp { get; set; } = 0f;
    public float BgBAniso { get; set; } = 0f;
    public float BgBEnvSharp { get; set; } = 0.5f;
    public float BgBEnvR { get; set; } = 0.6f;
    public float BgBEnvG { get; set; } = 0.7f;
    public float BgBEnvB { get; set; } = 1.0f;
    public float BgBClearcoat { get; set; } = 0f;
    public int BgBGradType { get; set; } = 0;
    public int BgBPatMode { get; set; } = 0;
    public float BgBPatStrength { get; set; } = 0.5f;
    public float BgBPatAngle { get; set; } = 0f;
    public int BgBUnivBase { get; set; } = 1;
    public int BgBUnivNoise { get; set; } = 1;
    public int BgBUnivPattern { get; set; } = 0;
    public int BgBUnivBlend { get; set; } = 5;
    public float BgBUnivNoiseAmt { get; set; } = 0.6f;
    public float BgBUnivNoiseScale { get; set; } = 0.5f;
    public float BgBUnivWarp { get; set; } = 0.3f;
    public float BgBUnivDetail { get; set; } = 0.3f;
    public float BgBPad0 { get; set; } = 0f;
    public float BgBPad1 { get; set; } = 0f;
    public float BgBPad2 { get; set; } = 0f;
    public int BlendMode { get; set; } = 0;
    public float BlendAngle { get; set; } = 0f;
    public float BlendOffset { get; set; } = 0f;
    public float BlendCx { get; set; } = 0.5f;
    public float BlendCy { get; set; } = 0.5f;
    public float BlendRadius { get; set; } = 0.3f;
    public float BlendEllipse { get; set; } = 1f;
    public float BlendDepthSplit { get; set; } = 0.5f;
    public float BlendDepthRef { get; set; } = 0.5f;
    public float BlendDepthBend { get; set; } = 0f;
    public float BlendFeather { get; set; } = 0.14f;
    public float BlendNoiseAmt { get; set; } = 0.12f;
    public float BlendNoiseScale { get; set; } = 3f;
    public float BlendMatch { get; set; } = 0f;
    public int BlendMix { get; set; } = 0;
    public float BlendMixLevel { get; set; } = 0.45f;
    public float UnivHorizon { get; set; } = 0f;
    public int UnivGround { get; set; } = 0;
    public int UnivOrb { get; set; } = 0;
    public float UnivOrbX { get; set; } = 0.5f;
    public float UnivOrbY { get; set; } = 0.32f;
    public float UnivOrbSize { get; set; } = 0.12f;
    public float UnivRidges { get; set; } = 0f;
    public int UnivParticle { get; set; } = 0;
    public float UnivCaustic { get; set; } = 0f;
    public float UnivShafts { get; set; } = 0f;
    public float BgBUnivCaustic { get; set; } = 0f;
    public float BgBUnivShafts { get; set; } = 0f;
    public int UnivPatBlend { get; set; } = 0;
    public float UnivPatStrength { get; set; } = 0.5f;
    public int BgBUnivPatBlend { get; set; } = 0;
    public float BgBUnivPatStrength { get; set; } = 0.5f;
    public float WetAmount { get; set; } = 0f;
    public float WetShine { get; set; } = 0.6f;
    public float WetRough { get; set; } = 0.25f;
    public float WetDeepen { get; set; } = 0.4f;
    public float WetDroplets { get; set; } = 0f;
    public float WetLightX { get; set; } = 0f;
    public float WetLightY { get; set; } = 0.4f;
    public float WetDepth { get; set; } = 0.12f;
    public float WetHighlight { get; set; } = 0.5f;
    public float WetFresnel { get; set; } = 0.4f;
    public float WetDropSize { get; set; } = 0.5f;
    public float WetDropDensity { get; set; } = 0.5f;
    public float WetDropTrail { get; set; } = 0f;
    public bool EnWet { get; set; } = true;
    public float WetShape { get; set; } = 0f;
    public float WetReflect { get; set; } = 0f;
    public float WetRuns { get; set; } = 0f;
    public float WetRunLen { get; set; } = 0.5f;
    public float WetCover { get; set; } = 1f;
    public float WetRefract { get; set; } = 0f;
    public float BgBUnivHorizon { get; set; } = 0f;
    public int BgBUnivGround { get; set; } = 0;
    public int BgBUnivOrb { get; set; } = 0;
    public float BgBUnivOrbX { get; set; } = 0.5f;
    public float BgBUnivOrbY { get; set; } = 0.32f;
    public float BgBUnivOrbSize { get; set; } = 0.12f;
    public float BgBUnivRidges { get; set; } = 0f;
    public int BgBUnivParticle { get; set; } = 0;

    public void LoadBgBInto(PluginConfig s)
    {
        s.UnivPatBlend = BgBUnivPatBlend; s.UnivPatStrength = BgBUnivPatStrength;
        s.UnivCaustic = BgBUnivCaustic; s.UnivShafts = BgBUnivShafts;
        s.UnivHorizon = BgBUnivHorizon; s.UnivGround = BgBUnivGround; s.UnivOrb = BgBUnivOrb; s.UnivOrbX = BgBUnivOrbX; s.UnivOrbY = BgBUnivOrbY; s.UnivOrbSize = BgBUnivOrbSize; s.UnivRidges = BgBUnivRidges; s.UnivParticle = BgBUnivParticle;
        s.BgTopR = BgBTopR; s.BgTopG = BgBTopG; s.BgTopB = BgBTopB;
        s.BgBotR = BgBBotR; s.BgBotG = BgBBotG; s.BgBotB = BgBBotB;
        s.BgStyle = BgBStyle; s.BgScale = BgBScale; s.BgAngle = BgBAngle;
        s.BgGrain = BgBGrain; s.BgWarp = BgBWarp; s.BgWarpAmt = BgBWarpAmt;
        s.BgWarpScale = BgBWarpScale; s.BgOffX = BgBOffX; s.BgOffY = BgBOffY;
        s.BgScaleY = BgBScaleY; s.BgSharp = BgBSharp; s.BgWarpX = BgBWarpX;
        s.BgWarpY = BgBWarpY; s.BgWarpAmt2 = BgBWarpAmt2; s.BgWarpScale2 = BgBWarpScale2;
        s.BgMidR = BgBMidR; s.BgMidG = BgBMidG; s.BgMidB = BgBMidB;
        s.BgMetallic = BgBMetallic; s.BgRoughness = BgBRoughness; s.BgSpecular = BgBSpecular;
        s.BgNormal = BgBNormal; s.BgFresnel = BgBFresnel; s.BgLightX = BgBLightX;
        s.BgLightY = BgBLightY; s.BgLightZ = BgBLightZ; s.BgLightInt = BgBLightInt;
        s.BgCol4R = BgBCol4R; s.BgCol4G = BgBCol4G; s.BgCol4B = BgBCol4B;
        s.BgFbm = BgBFbm; s.BgStars = BgBStars; s.BgStarDensity = BgBStarDensity;
        s.BgStarSize = BgBStarSize; s.BgGlow = BgBGlow; s.BgHueVar = BgBHueVar;
        s.BgNebWarp = BgBNebWarp; s.BgNebContrast = BgBNebContrast; s.BgTwist = BgBTwist;
        s.BgHaze = BgBHaze; s.BgSparkle = BgBSparkle; s.BgDisperse = BgBDisperse;
        s.BgEmbers = BgBEmbers; s.BgFlow = BgBFlow; s.BgCol5R = BgBCol5R;
        s.BgCol5G = BgBCol5G; s.BgCol5B = BgBCol5B; s.BgCol6R = BgBCol6R;
        s.BgCol6G = BgBCol6G; s.BgCol6B = BgBCol6B; s.BgEmberSize = BgBEmberSize;
        s.BgReflect = BgBReflect; s.BgMatDisp = BgBMatDisp; s.BgAniso = BgBAniso;
        s.BgEnvSharp = BgBEnvSharp; s.BgEnvR = BgBEnvR; s.BgEnvG = BgBEnvG;
        s.BgEnvB = BgBEnvB; s.BgClearcoat = BgBClearcoat; s.BgGradType = BgBGradType;
        s.BgPatMode = BgBPatMode; s.BgPatStrength = BgBPatStrength; s.BgPatAngle = BgBPatAngle;
        s.UnivBase = BgBUnivBase; s.UnivNoise = BgBUnivNoise; s.UnivPattern = BgBUnivPattern;
        s.UnivBlend = BgBUnivBlend; s.UnivNoiseAmt = BgBUnivNoiseAmt; s.UnivNoiseScale = BgBUnivNoiseScale;
        s.UnivWarp = BgBUnivWarp; s.UnivDetail = BgBUnivDetail;
        s.PatColOverride = BgBPatColOverride; s.PatColMode = BgBPatColMode;
        s.PatColR = BgBPatColR; s.PatColG = BgBPatColG; s.PatColB = BgBPatColB;
        s.PatCol2R = BgBPatCol2R; s.PatCol2G = BgBPatCol2G; s.PatCol2B = BgBPatCol2B;
        s.PatCol3R = BgBPatCol3R; s.PatCol3G = BgBPatCol3G; s.PatCol3B = BgBPatCol3B;
        s.PatCol4R = BgBPatCol4R; s.PatCol4G = BgBPatCol4G; s.PatCol4B = BgBPatCol4B;
        s.PatCol5R = BgBPatCol5R; s.PatCol5G = BgBPatCol5G; s.PatCol5B = BgBPatCol5B;
        s.PatMat = BgBPatMat; s.PatMatR = BgBPatMatR; s.PatMatG = BgBPatMatG;
        s.PatMatB = BgBPatMatB; s.PatMatTint = BgBPatMatTint;
    }

    public void SaveBgBFrom(PluginConfig s)
    {
        BgBUnivPatBlend = s.UnivPatBlend; BgBUnivPatStrength = s.UnivPatStrength;
        BgBUnivCaustic = s.UnivCaustic; BgBUnivShafts = s.UnivShafts;
        BgBUnivHorizon = s.UnivHorizon; BgBUnivGround = s.UnivGround; BgBUnivOrb = s.UnivOrb; BgBUnivOrbX = s.UnivOrbX; BgBUnivOrbY = s.UnivOrbY; BgBUnivOrbSize = s.UnivOrbSize; BgBUnivRidges = s.UnivRidges; BgBUnivParticle = s.UnivParticle;
        BgBTopR = s.BgTopR; BgBTopG = s.BgTopG; BgBTopB = s.BgTopB;
        BgBBotR = s.BgBotR; BgBBotG = s.BgBotG; BgBBotB = s.BgBotB;
        BgBStyle = s.BgStyle; BgBScale = s.BgScale; BgBAngle = s.BgAngle;
        BgBGrain = s.BgGrain; BgBWarp = s.BgWarp; BgBWarpAmt = s.BgWarpAmt;
        BgBWarpScale = s.BgWarpScale; BgBOffX = s.BgOffX; BgBOffY = s.BgOffY;
        BgBScaleY = s.BgScaleY; BgBSharp = s.BgSharp; BgBWarpX = s.BgWarpX;
        BgBWarpY = s.BgWarpY; BgBWarpAmt2 = s.BgWarpAmt2; BgBWarpScale2 = s.BgWarpScale2;
        BgBMidR = s.BgMidR; BgBMidG = s.BgMidG; BgBMidB = s.BgMidB;
        BgBMetallic = s.BgMetallic; BgBRoughness = s.BgRoughness; BgBSpecular = s.BgSpecular;
        BgBNormal = s.BgNormal; BgBFresnel = s.BgFresnel; BgBLightX = s.BgLightX;
        BgBLightY = s.BgLightY; BgBLightZ = s.BgLightZ; BgBLightInt = s.BgLightInt;
        BgBCol4R = s.BgCol4R; BgBCol4G = s.BgCol4G; BgBCol4B = s.BgCol4B;
        BgBFbm = s.BgFbm; BgBStars = s.BgStars; BgBStarDensity = s.BgStarDensity;
        BgBStarSize = s.BgStarSize; BgBGlow = s.BgGlow; BgBHueVar = s.BgHueVar;
        BgBNebWarp = s.BgNebWarp; BgBNebContrast = s.BgNebContrast; BgBTwist = s.BgTwist;
        BgBHaze = s.BgHaze; BgBSparkle = s.BgSparkle; BgBDisperse = s.BgDisperse;
        BgBEmbers = s.BgEmbers; BgBFlow = s.BgFlow; BgBCol5R = s.BgCol5R;
        BgBCol5G = s.BgCol5G; BgBCol5B = s.BgCol5B; BgBCol6R = s.BgCol6R;
        BgBCol6G = s.BgCol6G; BgBCol6B = s.BgCol6B; BgBEmberSize = s.BgEmberSize;
        BgBReflect = s.BgReflect; BgBMatDisp = s.BgMatDisp; BgBAniso = s.BgAniso;
        BgBEnvSharp = s.BgEnvSharp; BgBEnvR = s.BgEnvR; BgBEnvG = s.BgEnvG;
        BgBEnvB = s.BgEnvB; BgBClearcoat = s.BgClearcoat; BgBGradType = s.BgGradType;
        BgBPatMode = s.BgPatMode; BgBPatStrength = s.BgPatStrength; BgBPatAngle = s.BgPatAngle;
        BgBUnivBase = s.UnivBase; BgBUnivNoise = s.UnivNoise; BgBUnivPattern = s.UnivPattern;
        BgBUnivBlend = s.UnivBlend; BgBUnivNoiseAmt = s.UnivNoiseAmt; BgBUnivNoiseScale = s.UnivNoiseScale;
        BgBUnivWarp = s.UnivWarp; BgBUnivDetail = s.UnivDetail;
        BgBPatColOverride = s.PatColOverride; BgBPatColMode = s.PatColMode;
        BgBPatColR = s.PatColR; BgBPatColG = s.PatColG; BgBPatColB = s.PatColB;
        BgBPatCol2R = s.PatCol2R; BgBPatCol2G = s.PatCol2G; BgBPatCol2B = s.PatCol2B;
        BgBPatCol3R = s.PatCol3R; BgBPatCol3G = s.PatCol3G; BgBPatCol3B = s.PatCol3B;
        BgBPatCol4R = s.PatCol4R; BgBPatCol4G = s.PatCol4G; BgBPatCol4B = s.PatCol4B;
        BgBPatCol5R = s.PatCol5R; BgBPatCol5G = s.PatCol5G; BgBPatCol5B = s.PatCol5B;
        BgBPatMat = s.PatMat; BgBPatMatR = s.PatMatR; BgBPatMatG = s.PatMatG;
        BgBPatMatB = s.PatMatB; BgBPatMatTint = s.PatMatTint;
    }

    public void CopyBTo(PluginConfig d)
    {
        d.BgBUnivPatBlend = BgBUnivPatBlend; d.BgBUnivPatStrength = BgBUnivPatStrength;
        d.BgBUnivCaustic = BgBUnivCaustic; d.BgBUnivShafts = BgBUnivShafts;
        d.BgBTopR = BgBTopR; d.BgBTopG = BgBTopG; d.BgBTopB = BgBTopB; d.BgBBotR = BgBBotR;
        d.BgBBotG = BgBBotG; d.BgBBotB = BgBBotB; d.BgBStyle = BgBStyle; d.BgBScale = BgBScale;
        d.BgBAngle = BgBAngle; d.BgBGrain = BgBGrain; d.BgBWarp = BgBWarp; d.BgBWarpAmt = BgBWarpAmt;
        d.BgBWarpScale = BgBWarpScale; d.BgBOffX = BgBOffX; d.BgBOffY = BgBOffY; d.BgBScaleY = BgBScaleY;
        d.BgBSharp = BgBSharp; d.BgBWarpX = BgBWarpX; d.BgBWarpY = BgBWarpY; d.BgBWarpAmt2 = BgBWarpAmt2;
        d.BgBWarpScale2 = BgBWarpScale2; d.BgBMidR = BgBMidR; d.BgBMidG = BgBMidG; d.BgBMidB = BgBMidB;
        d.BgBMetallic = BgBMetallic; d.BgBRoughness = BgBRoughness; d.BgBSpecular = BgBSpecular; d.BgBNormal = BgBNormal;
        d.BgBFresnel = BgBFresnel; d.BgBLightX = BgBLightX; d.BgBLightY = BgBLightY; d.BgBLightZ = BgBLightZ;
        d.BgBLightInt = BgBLightInt; d.BgBCol4R = BgBCol4R; d.BgBCol4G = BgBCol4G; d.BgBCol4B = BgBCol4B;
        d.BgBFbm = BgBFbm; d.BgBStars = BgBStars; d.BgBStarDensity = BgBStarDensity; d.BgBStarSize = BgBStarSize;
        d.BgBGlow = BgBGlow; d.BgBHueVar = BgBHueVar; d.BgBNebWarp = BgBNebWarp; d.BgBNebContrast = BgBNebContrast;
        d.BgBTwist = BgBTwist; d.BgBHaze = BgBHaze; d.BgBSparkle = BgBSparkle; d.BgBDisperse = BgBDisperse;
        d.BgBEmbers = BgBEmbers; d.BgBFlow = BgBFlow; d.BgBCol5R = BgBCol5R; d.BgBCol5G = BgBCol5G;
        d.BgBCol5B = BgBCol5B; d.BgBCol6R = BgBCol6R; d.BgBCol6G = BgBCol6G; d.BgBCol6B = BgBCol6B;
        d.BgBEmberSize = BgBEmberSize; d.BgBReflect = BgBReflect; d.BgBMatDisp = BgBMatDisp; d.BgBAniso = BgBAniso;
        d.BgBEnvSharp = BgBEnvSharp; d.BgBEnvR = BgBEnvR; d.BgBEnvG = BgBEnvG; d.BgBEnvB = BgBEnvB;
        d.BgBClearcoat = BgBClearcoat; d.BgBGradType = BgBGradType; d.BgBPatMode = BgBPatMode; d.BgBPatStrength = BgBPatStrength;
        d.BgBPatAngle = BgBPatAngle; d.BgBUnivBase = BgBUnivBase; d.BgBUnivNoise = BgBUnivNoise; d.BgBUnivPattern = BgBUnivPattern;
        d.BgBUnivBlend = BgBUnivBlend; d.BgBUnivNoiseAmt = BgBUnivNoiseAmt; d.BgBUnivNoiseScale = BgBUnivNoiseScale; d.BgBUnivWarp = BgBUnivWarp;
        d.BgBUnivDetail = BgBUnivDetail; d.BlendMode = BlendMode; d.BlendAngle = BlendAngle; d.BlendOffset = BlendOffset;
        d.BlendCx = BlendCx; d.BlendCy = BlendCy; d.BlendRadius = BlendRadius; d.BlendEllipse = BlendEllipse;
        d.BlendDepthSplit = BlendDepthSplit; d.BlendDepthRef = BlendDepthRef; d.BlendDepthBend = BlendDepthBend; d.BlendFeather = BlendFeather;
        d.BlendNoiseAmt = BlendNoiseAmt; d.BlendNoiseScale = BlendNoiseScale; d.BlendMatch = BlendMatch; d.BlendMix = BlendMix;
        d.BlendMixLevel = BlendMixLevel;
        d.BgBUnivHorizon = BgBUnivHorizon; d.BgBUnivGround = BgBUnivGround; d.BgBUnivOrb = BgBUnivOrb; d.BgBUnivOrbX = BgBUnivOrbX; d.BgBUnivOrbY = BgBUnivOrbY; d.BgBUnivOrbSize = BgBUnivOrbSize; d.BgBUnivRidges = BgBUnivRidges; d.BgBUnivParticle = BgBUnivParticle;
        d.BgBPatColOverride = BgBPatColOverride; d.BgBPatColMode = BgBPatColMode;
        d.BgBPatColR = BgBPatColR; d.BgBPatColG = BgBPatColG; d.BgBPatColB = BgBPatColB;
        d.BgBPatCol2R = BgBPatCol2R; d.BgBPatCol2G = BgBPatCol2G; d.BgBPatCol2B = BgBPatCol2B;
        d.BgBPatCol3R = BgBPatCol3R; d.BgBPatCol3G = BgBPatCol3G; d.BgBPatCol3B = BgBPatCol3B;
        d.BgBPatCol4R = BgBPatCol4R; d.BgBPatCol4G = BgBPatCol4G; d.BgBPatCol4B = BgBPatCol4B;
        d.BgBPatCol5R = BgBPatCol5R; d.BgBPatCol5G = BgBPatCol5G; d.BgBPatCol5B = BgBPatCol5B;
        d.BgBPatMat = BgBPatMat; d.BgBPatMatR = BgBPatMatR; d.BgBPatMatG = BgBPatMatG;
        d.BgBPatMatB = BgBPatMatB; d.BgBPatMatTint = BgBPatMatTint;
    }
    public void CopyBFrom(PluginConfig s)
    {
        BgBUnivPatBlend = s.BgBUnivPatBlend; BgBUnivPatStrength = s.BgBUnivPatStrength;
        BgBUnivCaustic = s.BgBUnivCaustic; BgBUnivShafts = s.BgBUnivShafts;
        BgBTopR = s.BgBTopR; BgBTopG = s.BgBTopG; BgBTopB = s.BgBTopB; BgBBotR = s.BgBBotR;
        BgBBotG = s.BgBBotG; BgBBotB = s.BgBBotB; BgBStyle = s.BgBStyle; BgBScale = s.BgBScale;
        BgBAngle = s.BgBAngle; BgBGrain = s.BgBGrain; BgBWarp = s.BgBWarp; BgBWarpAmt = s.BgBWarpAmt;
        BgBWarpScale = s.BgBWarpScale; BgBOffX = s.BgBOffX; BgBOffY = s.BgBOffY; BgBScaleY = s.BgBScaleY;
        BgBSharp = s.BgBSharp; BgBWarpX = s.BgBWarpX; BgBWarpY = s.BgBWarpY; BgBWarpAmt2 = s.BgBWarpAmt2;
        BgBWarpScale2 = s.BgBWarpScale2; BgBMidR = s.BgBMidR; BgBMidG = s.BgBMidG; BgBMidB = s.BgBMidB;
        BgBMetallic = s.BgBMetallic; BgBRoughness = s.BgBRoughness; BgBSpecular = s.BgBSpecular; BgBNormal = s.BgBNormal;
        BgBFresnel = s.BgBFresnel; BgBLightX = s.BgBLightX; BgBLightY = s.BgBLightY; BgBLightZ = s.BgBLightZ;
        BgBLightInt = s.BgBLightInt; BgBCol4R = s.BgBCol4R; BgBCol4G = s.BgBCol4G; BgBCol4B = s.BgBCol4B;
        BgBFbm = s.BgBFbm; BgBStars = s.BgBStars; BgBStarDensity = s.BgBStarDensity; BgBStarSize = s.BgBStarSize;
        BgBGlow = s.BgBGlow; BgBHueVar = s.BgBHueVar; BgBNebWarp = s.BgBNebWarp; BgBNebContrast = s.BgBNebContrast;
        BgBTwist = s.BgBTwist; BgBHaze = s.BgBHaze; BgBSparkle = s.BgBSparkle; BgBDisperse = s.BgBDisperse;
        BgBEmbers = s.BgBEmbers; BgBFlow = s.BgBFlow; BgBCol5R = s.BgBCol5R; BgBCol5G = s.BgBCol5G;
        BgBCol5B = s.BgBCol5B; BgBCol6R = s.BgBCol6R; BgBCol6G = s.BgBCol6G; BgBCol6B = s.BgBCol6B;
        BgBEmberSize = s.BgBEmberSize; BgBReflect = s.BgBReflect; BgBMatDisp = s.BgBMatDisp; BgBAniso = s.BgBAniso;
        BgBEnvSharp = s.BgBEnvSharp; BgBEnvR = s.BgBEnvR; BgBEnvG = s.BgBEnvG; BgBEnvB = s.BgBEnvB;
        BgBClearcoat = s.BgBClearcoat; BgBGradType = s.BgBGradType; BgBPatMode = s.BgBPatMode; BgBPatStrength = s.BgBPatStrength;
        BgBPatAngle = s.BgBPatAngle; BgBUnivBase = s.BgBUnivBase; BgBUnivNoise = s.BgBUnivNoise; BgBUnivPattern = s.BgBUnivPattern;
        BgBUnivBlend = s.BgBUnivBlend; BgBUnivNoiseAmt = s.BgBUnivNoiseAmt; BgBUnivNoiseScale = s.BgBUnivNoiseScale; BgBUnivWarp = s.BgBUnivWarp;
        BgBUnivDetail = s.BgBUnivDetail; BlendMode = s.BlendMode; BlendAngle = s.BlendAngle; BlendOffset = s.BlendOffset;
        BlendCx = s.BlendCx; BlendCy = s.BlendCy; BlendRadius = s.BlendRadius; BlendEllipse = s.BlendEllipse;
        BlendDepthSplit = s.BlendDepthSplit; BlendDepthRef = s.BlendDepthRef; BlendDepthBend = s.BlendDepthBend; BlendFeather = s.BlendFeather;
        BlendNoiseAmt = s.BlendNoiseAmt; BlendNoiseScale = s.BlendNoiseScale; BlendMatch = s.BlendMatch; BlendMix = s.BlendMix;
        BlendMixLevel = s.BlendMixLevel;
        BgBUnivHorizon = s.BgBUnivHorizon; BgBUnivGround = s.BgBUnivGround; BgBUnivOrb = s.BgBUnivOrb; BgBUnivOrbX = s.BgBUnivOrbX; BgBUnivOrbY = s.BgBUnivOrbY; BgBUnivOrbSize = s.BgBUnivOrbSize; BgBUnivRidges = s.BgBUnivRidges; BgBUnivParticle = s.BgBUnivParticle;
        BgBPatColOverride = s.BgBPatColOverride; BgBPatColMode = s.BgBPatColMode;
        BgBPatColR = s.BgBPatColR; BgBPatColG = s.BgBPatColG; BgBPatColB = s.BgBPatColB;
        BgBPatCol2R = s.BgBPatCol2R; BgBPatCol2G = s.BgBPatCol2G; BgBPatCol2B = s.BgBPatCol2B;
        BgBPatCol3R = s.BgBPatCol3R; BgBPatCol3G = s.BgBPatCol3G; BgBPatCol3B = s.BgBPatCol3B;
        BgBPatCol4R = s.BgBPatCol4R; BgBPatCol4G = s.BgBPatCol4G; BgBPatCol4B = s.BgBPatCol4B;
        BgBPatCol5R = s.BgBPatCol5R; BgBPatCol5G = s.BgBPatCol5G; BgBPatCol5B = s.BgBPatCol5B;
        BgBPatMat = s.BgBPatMat; BgBPatMatR = s.BgBPatMatR; BgBPatMatG = s.BgBPatMatG;
        BgBPatMatB = s.BgBPatMatB; BgBPatMatTint = s.BgBPatMatTint;
    }
    public bool EnFinalGrade { get; set; } = false;
    public float FinalExposure { get; set; } = 0f;
    public float FinalContrast { get; set; } = 0f;
    public float FinalSat { get; set; } = 0f;
    public float FinalTemp { get; set; } = 0f;
    public float FinalLift { get; set; } = 0f;
    public float FinalGamma { get; set; } = 0f;
    public float FinalGain { get; set; } = 0f;
    public int GroundMode { get; set; } = 0;
    public float GroundCastAngle { get; set; } = 1.2f;
    public float GroundCastLen { get; set; } = 0.35f;
    public float GroundLevel { get; set; } = 0.72f;
    public float GroundShadow { get; set; } = 0f;
    public float GroundRipple { get; set; } = 0.45f;
    public float GroundTintR { get; set; } = 0.06f; public float GroundTintG { get; set; } = 0.06f; public float GroundTintB { get; set; } = 0.08f;
    public float GroundShadowX { get; set; } = 0f;
    public float GroundShadowY { get; set; } = 0.82f;
    public float GroundShadowW { get; set; } = 0.22f;
    public float GroundShadowH { get; set; } = 0.05f;
    public float AnimSpeed { get; set; } = 0f;
    public const int ElemStride = 24;

    public const int ElemBlend = 20;
    public const int ElemFlags = 21;
    public const int ElemFeather = 22;
    public const int ElemFlagFlipH = 1;
    public const int ElemFlagFlipV = 2;
    public const int ElemFitShift = 2;
    public const int ElemMaskShift = 4;
    public const int ElemMaskModeShift = 12;
    public const int ElemFlagInScene = 16384;
    public float[] Elem { get; set; } = NewElems();
    private static float[] NewElems()
    {
        var e = new float[8 * ElemStride];
        for (int L = 0; L < 8; L++)
        {
            int i = L * ElemStride;
            e[i + 3] = 0.22f;
            e[i + 4] = 0.12f;
            e[i + 7] = 0.006f;
            e[i + 8] = 0.9f; e[i + 9] = 0.3f; e[i + 10] = 0.2f;
            e[i + 11] = 1f;
            e[i + 14] = 6f;
        }
        return e;
    }

    public bool EnForegroundOn { get; set; } = false;
    public int FgPlaceMode { get; set; } = 0;
    public float FgPlaceSoft { get; set; } = 0.25f;
    public float FgPlaceSize { get; set; } = 0.35f;
    public float FgPlaceAngle { get; set; } = 0f;
    public float FgOpacity { get; set; } = 0.7f;
    public int FgBlendMode { get; set; } = 0;
    public int FgDepthGate { get; set; } = 0;
    public int FgSeamMode { get; set; } = 0;
    public float FgSeamAngle { get; set; } = 0f;
    public float FgSeamOffset { get; set; } = 0f;
    public float FgSeamCx { get; set; } = 0.5f;
    public float FgSeamCy { get; set; } = 0.5f;
    public float FgSeamRadius { get; set; } = 0.4f;
    public float FgSeamEllipse { get; set; } = 1f;
    public float FgSeamDepthSplit { get; set; } = 0.5f;
    public float FgSeamDepthRef { get; set; } = 0.5f;
    public float FgSeamDepthBend { get; set; } = 0f;
    public float FgSeamFeather { get; set; } = 0.15f;
    public float FgSeamNoiseAmt { get; set; } = 0f;
    public float FgSeamNoiseScale { get; set; } = 1f;
    public int FgSeamMix { get; set; } = 0;
    public float FgSeamMixLevel { get; set; } = 0.5f;
    public float FgSeamMatch { get; set; } = 0f;
    public float[] FgField { get; set; } = new float[2 * FgFieldCount + 2];

    private const int FgFieldCount = 111;

    public PluginConfig()
    {
        CopyFgFromScratch(this, 0);
        CopyFgFromScratch(this, 1);
        FgField[6]  = 27;
        FgField[36] = 4;
        FgField[70] = 1;
        FgField[72] = 5;
        FgField[FgFieldCount + 6] = 0;
    }

    public void CopyFgToScratch(PluginConfig s, int idx) {
        int o = idx * FgFieldCount;
        s.BgTopR = FgField[o + 0];
        s.BgTopG = FgField[o + 1];
        s.BgTopB = FgField[o + 2];
        s.BgBotR = FgField[o + 3];
        s.BgBotG = FgField[o + 4];
        s.BgBotB = FgField[o + 5];
        s.BgStyle = (int)FgField[o + 6];
        s.BgScale = FgField[o + 7];
        s.BgAngle = FgField[o + 8];
        s.BgGrain = FgField[o + 9];
        s.BgWarp = (int)FgField[o + 10];
        s.BgWarpAmt = FgField[o + 11];
        s.BgWarpScale = FgField[o + 12];
        s.BgOffX = FgField[o + 13];
        s.BgOffY = FgField[o + 14];
        s.BgScaleY = FgField[o + 15];
        s.BgSharp = FgField[o + 16];
        s.BgWarpX = FgField[o + 17];
        s.BgWarpY = FgField[o + 18];
        s.BgWarpAmt2 = FgField[o + 19];
        s.BgWarpScale2 = FgField[o + 20];
        s.BgMidR = FgField[o + 21];
        s.BgMidG = FgField[o + 22];
        s.BgMidB = FgField[o + 23];
        s.BgMetallic = FgField[o + 24];
        s.BgRoughness = FgField[o + 25];
        s.BgSpecular = FgField[o + 26];
        s.BgNormal = FgField[o + 27];
        s.BgFresnel = FgField[o + 28];
        s.BgLightX = FgField[o + 29];
        s.BgLightY = FgField[o + 30];
        s.BgLightZ = FgField[o + 31];
        s.BgLightInt = FgField[o + 32];
        s.BgCol4R = FgField[o + 33];
        s.BgCol4G = FgField[o + 34];
        s.BgCol4B = FgField[o + 35];
        s.BgFbm = FgField[o + 36];
        s.BgStars = FgField[o + 37];
        s.BgStarDensity = FgField[o + 38];
        s.BgStarSize = FgField[o + 39];
        s.BgGlow = FgField[o + 40];
        s.BgHueVar = FgField[o + 41];
        s.BgNebWarp = FgField[o + 42];
        s.BgNebContrast = FgField[o + 43];
        s.BgTwist = FgField[o + 44];
        s.BgHaze = FgField[o + 45];
        s.BgSparkle = FgField[o + 46];
        s.BgDisperse = FgField[o + 47];
        s.BgEmbers = FgField[o + 48];
        s.BgFlow = FgField[o + 49];
        s.BgCol5R = FgField[o + 50];
        s.BgCol5G = FgField[o + 51];
        s.BgCol5B = FgField[o + 52];
        s.BgCol6R = FgField[o + 53];
        s.BgCol6G = FgField[o + 54];
        s.BgCol6B = FgField[o + 55];
        s.BgEmberSize = FgField[o + 56];
        s.BgReflect = FgField[o + 57];
        s.BgMatDisp = FgField[o + 58];
        s.BgAniso = FgField[o + 59];
        s.BgEnvSharp = FgField[o + 60];
        s.BgEnvR = FgField[o + 61];
        s.BgEnvG = FgField[o + 62];
        s.BgEnvB = FgField[o + 63];
        s.BgClearcoat = FgField[o + 64];
        s.BgGradType = (int)FgField[o + 65];
        s.BgPatMode = (int)FgField[o + 66];
        s.BgPatStrength = FgField[o + 67];
        s.BgPatAngle = FgField[o + 68];
        s.UnivBase = (int)FgField[o + 69];
        s.UnivNoise = (int)FgField[o + 70];
        s.UnivPattern = (int)FgField[o + 71];
        s.UnivBlend = (int)FgField[o + 72];
        s.UnivNoiseAmt = FgField[o + 73];
        s.UnivNoiseScale = FgField[o + 74];
        s.UnivWarp = FgField[o + 75];
        s.UnivDetail = FgField[o + 76];
        s.UnivHorizon = FgField[o + 77];
        s.UnivGround = (int)FgField[o + 78];
        s.UnivOrb = (int)FgField[o + 79];
        s.UnivOrbX = FgField[o + 80];
        s.UnivOrbY = FgField[o + 81];
        s.UnivOrbSize = FgField[o + 82];
        s.UnivRidges = FgField[o + 83];
        s.UnivParticle = (int)FgField[o + 84];
        s.UnivCaustic = FgField[o + 85];
        s.UnivShafts = FgField[o + 86];
        s.UnivPatBlend = (int)FgField[o + 87];
        s.UnivPatStrength = FgField[o + 88];
        s.PatColOverride = FgField[o + 89] != 0f;
        s.PatColMode = (int)FgField[o + 90];
        s.PatColR = FgField[o + 91];
        s.PatColG = FgField[o + 92];
        s.PatColB = FgField[o + 93];
        s.PatCol2R = FgField[o + 94];
        s.PatCol2G = FgField[o + 95];
        s.PatCol2B = FgField[o + 96];
        s.PatCol3R = FgField[o + 97];
        s.PatCol3G = FgField[o + 98];
        s.PatCol3B = FgField[o + 99];
        s.PatCol4R = FgField[o + 100];
        s.PatCol4G = FgField[o + 101];
        s.PatCol4B = FgField[o + 102];
        s.PatCol5R = FgField[o + 103];
        s.PatCol5G = FgField[o + 104];
        s.PatCol5B = FgField[o + 105];
        s.PatMat = (int)FgField[o + 106];
        s.PatMatR = FgField[o + 107];
        s.PatMatG = FgField[o + 108];
        s.PatMatB = FgField[o + 109];
        s.PatMatTint = FgField[o + 110];
    }
    public void CopyFgFromScratch(PluginConfig s, int idx) {
        int o = idx * FgFieldCount;
        FgField[o + 0] = s.BgTopR;
        FgField[o + 1] = s.BgTopG;
        FgField[o + 2] = s.BgTopB;
        FgField[o + 3] = s.BgBotR;
        FgField[o + 4] = s.BgBotG;
        FgField[o + 5] = s.BgBotB;
        FgField[o + 6] = s.BgStyle;
        FgField[o + 7] = s.BgScale;
        FgField[o + 8] = s.BgAngle;
        FgField[o + 9] = s.BgGrain;
        FgField[o + 10] = s.BgWarp;
        FgField[o + 11] = s.BgWarpAmt;
        FgField[o + 12] = s.BgWarpScale;
        FgField[o + 13] = s.BgOffX;
        FgField[o + 14] = s.BgOffY;
        FgField[o + 15] = s.BgScaleY;
        FgField[o + 16] = s.BgSharp;
        FgField[o + 17] = s.BgWarpX;
        FgField[o + 18] = s.BgWarpY;
        FgField[o + 19] = s.BgWarpAmt2;
        FgField[o + 20] = s.BgWarpScale2;
        FgField[o + 21] = s.BgMidR;
        FgField[o + 22] = s.BgMidG;
        FgField[o + 23] = s.BgMidB;
        FgField[o + 24] = s.BgMetallic;
        FgField[o + 25] = s.BgRoughness;
        FgField[o + 26] = s.BgSpecular;
        FgField[o + 27] = s.BgNormal;
        FgField[o + 28] = s.BgFresnel;
        FgField[o + 29] = s.BgLightX;
        FgField[o + 30] = s.BgLightY;
        FgField[o + 31] = s.BgLightZ;
        FgField[o + 32] = s.BgLightInt;
        FgField[o + 33] = s.BgCol4R;
        FgField[o + 34] = s.BgCol4G;
        FgField[o + 35] = s.BgCol4B;
        FgField[o + 36] = s.BgFbm;
        FgField[o + 37] = s.BgStars;
        FgField[o + 38] = s.BgStarDensity;
        FgField[o + 39] = s.BgStarSize;
        FgField[o + 40] = s.BgGlow;
        FgField[o + 41] = s.BgHueVar;
        FgField[o + 42] = s.BgNebWarp;
        FgField[o + 43] = s.BgNebContrast;
        FgField[o + 44] = s.BgTwist;
        FgField[o + 45] = s.BgHaze;
        FgField[o + 46] = s.BgSparkle;
        FgField[o + 47] = s.BgDisperse;
        FgField[o + 48] = s.BgEmbers;
        FgField[o + 49] = s.BgFlow;
        FgField[o + 50] = s.BgCol5R;
        FgField[o + 51] = s.BgCol5G;
        FgField[o + 52] = s.BgCol5B;
        FgField[o + 53] = s.BgCol6R;
        FgField[o + 54] = s.BgCol6G;
        FgField[o + 55] = s.BgCol6B;
        FgField[o + 56] = s.BgEmberSize;
        FgField[o + 57] = s.BgReflect;
        FgField[o + 58] = s.BgMatDisp;
        FgField[o + 59] = s.BgAniso;
        FgField[o + 60] = s.BgEnvSharp;
        FgField[o + 61] = s.BgEnvR;
        FgField[o + 62] = s.BgEnvG;
        FgField[o + 63] = s.BgEnvB;
        FgField[o + 64] = s.BgClearcoat;
        FgField[o + 65] = s.BgGradType;
        FgField[o + 66] = s.BgPatMode;
        FgField[o + 67] = s.BgPatStrength;
        FgField[o + 68] = s.BgPatAngle;
        FgField[o + 69] = s.UnivBase;
        FgField[o + 70] = s.UnivNoise;
        FgField[o + 71] = s.UnivPattern;
        FgField[o + 72] = s.UnivBlend;
        FgField[o + 73] = s.UnivNoiseAmt;
        FgField[o + 74] = s.UnivNoiseScale;
        FgField[o + 75] = s.UnivWarp;
        FgField[o + 76] = s.UnivDetail;
        FgField[o + 77] = s.UnivHorizon;
        FgField[o + 78] = s.UnivGround;
        FgField[o + 79] = s.UnivOrb;
        FgField[o + 80] = s.UnivOrbX;
        FgField[o + 81] = s.UnivOrbY;
        FgField[o + 82] = s.UnivOrbSize;
        FgField[o + 83] = s.UnivRidges;
        FgField[o + 84] = s.UnivParticle;
        FgField[o + 85] = s.UnivCaustic;
        FgField[o + 86] = s.UnivShafts;
        FgField[o + 87] = s.UnivPatBlend;
        FgField[o + 88] = s.UnivPatStrength;
        FgField[o + 89] = s.PatColOverride ? 1f : 0f;
        FgField[o + 90] = s.PatColMode;
        FgField[o + 91] = s.PatColR;
        FgField[o + 92] = s.PatColG;
        FgField[o + 93] = s.PatColB;
        FgField[o + 94] = s.PatCol2R;
        FgField[o + 95] = s.PatCol2G;
        FgField[o + 96] = s.PatCol2B;
        FgField[o + 97] = s.PatCol3R;
        FgField[o + 98] = s.PatCol3G;
        FgField[o + 99] = s.PatCol3B;
        FgField[o + 100] = s.PatCol4R;
        FgField[o + 101] = s.PatCol4G;
        FgField[o + 102] = s.PatCol4B;
        FgField[o + 103] = s.PatCol5R;
        FgField[o + 104] = s.PatCol5G;
        FgField[o + 105] = s.PatCol5B;
        FgField[o + 106] = s.PatMat;
        FgField[o + 107] = s.PatMatR;
        FgField[o + 108] = s.PatMatG;
        FgField[o + 109] = s.PatMatB;
        FgField[o + 110] = s.PatMatTint;
    }

    public bool FgBActive => FgField != null && FgField.Length > FgFieldCount + 6 && FgField[FgFieldCount + 6] > 0.5f;
    public void SetFgBActive(bool on)
    {
        if (FgField != null && FgField.Length > FgFieldCount + 6)
            FgField[FgFieldCount + 6] = on ? 27f : 0f;
    }

    public List<string> Pinned { get; set; } = new();
    public List<string> PinnedLooks { get; set; } = new();

    public bool EnFrame { get; set; } = false;
    public float FrameCorner { get; set; } = 0.02f;
    public float FrameMat { get; set; } = 0.04f;
    public float FrameOuterCorner { get; set; } = 0.01f;
    public float FrameKeyline { get; set; } = 0.002f;
    public float FrameShadow { get; set; } = 0.35f;
    public float FrameBottom { get; set; } = 0f;
    public float FrameMatR { get; set; } = 0.96f;
    public float FrameMatG { get; set; } = 0.955f;
    public float FrameMatB { get; set; } = 0.94f;
    public float FrameKeyR { get; set; } = 0.15f;
    public float FrameKeyG { get; set; } = 0.15f;
    public float FrameKeyB { get; set; } = 0.16f;
    public bool FrameAlpha { get; set; } = false;
    public float FrameSmooth { get; set; } = 0.6f;
    public bool FrameMatInset { get; set; } = false;

    public bool EnEdge { get; set; } = false;
    public float EdgeErode { get; set; } = 0f;
    public float EdgeDespill { get; set; } = 0f;
    public float EdgeWrap { get; set; } = 0f;
    public float EdgeWrapWidth { get; set; } = 0.3f;
    public float FilmRolloff { get; set; } = 0f;
    public float FilmToe { get; set; } = 0f;
    public float FilmSat { get; set; } = 0f;
    public float LensVig { get; set; } = 0f;
    public float LensCornerSoft { get; set; } = 0f;
    public float ChromaRadial { get; set; } = 0f;
    public float BackdropLightAmt { get; set; } = 0f;
    public float BackdropLightX { get; set; } = 0.5f;
    public float BackdropLightY { get; set; } = 0.4f;
    public float BackdropLightSize { get; set; } = 0.55f;

    public float ZoneNear { get; set; } = 0f;
    public float ZoneNearSoft { get; set; } = 0.02f;
    public int ZoneWet { get; set; } = 2;
    public int ZoneBeauty { get; set; } = 2;
    public int ZoneSkin { get; set; } = 2;
    public int ZoneBacklight { get; set; } = 2;
    public int ZoneShadow { get; set; } = 4;
    public int ZoneBokeh { get; set; } = 4;
    public int ZoneBgPush { get; set; } = 4;
    public int ZoneBgBlur { get; set; } = 4;
    public int ZoneGobo { get; set; } = 7;
    public int ZoneSpot { get; set; } = 7;
    public int ZoneFrost { get; set; } = 7;
    public int ZoneStylize { get; set; } = 7;
    public int ZoneUnderwater { get; set; } = 7;
    public int ZoneVhs { get; set; } = 7;
    public int ZoneRim { get; set; } = 7;
    public int ZoneGround { get; set; } = 7;
    public int ZoneHalo { get; set; } = 7;
    public int ZoneCb { get; set; } = 7;
    public int ZoneTeal { get; set; } = 7;
    public int ZoneSplitTone { get; set; } = 7;
    public int ZoneBleach { get; set; } = 7;
    public int ZoneGradMap { get; set; } = 7;
    public int ZoneGrade { get; set; } = 7;
    public int ZoneBgFill { get; set; } = 7;
    public int ZoneBackdrop { get; set; } = 7;
    public int ZoneFog { get; set; } = 7;
    public int ZoneGlow { get; set; } = 7;
    public int ZoneFinal { get; set; } = 7;

    public int MaskAMode { get; set; } = 0;
    public float MaskACx { get; set; } = 0.5f;
    public float MaskACy { get; set; } = 0.45f;
    public float MaskASize { get; set; } = 0.25f;
    public float MaskAEllipse { get; set; } = 1.2f;
    public float MaskAAngle { get; set; } = 0f;
    public float MaskAFeather { get; set; } = 0.08f;
    public bool MaskAInvert { get; set; } = false;
    public int MaskBMode { get; set; } = 0;
    public float MaskBCx { get; set; } = 0.5f;
    public float MaskBCy { get; set; } = 0.5f;
    public float MaskBSize { get; set; } = 0.25f;
    public float MaskBEllipse { get; set; } = 1f;
    public float MaskBAngle { get; set; } = 0f;
    public float MaskBFeather { get; set; } = 0.12f;
    public bool MaskBInvert { get; set; } = false;
    public int MaskCMode { get; set; } = 0;
    public float MaskCCx { get; set; } = 0.5f;
    public float MaskCCy { get; set; } = 0.5f;
    public float MaskCSize { get; set; } = 0.25f;
    public float MaskCEllipse { get; set; } = 1f;
    public float MaskCAngle { get; set; } = 0f;
    public float MaskCFeather { get; set; } = 0.12f;
    public bool MaskCInvert { get; set; } = false;
    public int MaskDMode { get; set; } = 0;
    public float MaskDCx { get; set; } = 0.5f;
    public float MaskDCy { get; set; } = 0.5f;
    public float MaskDSize { get; set; } = 0.25f;
    public float MaskDEllipse { get; set; } = 1f;
    public float MaskDAngle { get; set; } = 0f;
    public float MaskDFeather { get; set; } = 0.12f;
    public bool MaskDInvert { get; set; } = false;
    public int MaskEMode { get; set; } = 0;
    public float MaskECx { get; set; } = 0.5f;
    public float MaskECy { get; set; } = 0.5f;
    public float MaskESize { get; set; } = 0.25f;
    public float MaskEEllipse { get; set; } = 1f;
    public float MaskEAngle { get; set; } = 0f;
    public float MaskEFeather { get; set; } = 0.12f;
    public bool MaskEInvert { get; set; } = false;
    public int MaskFMode { get; set; } = 0;
    public float MaskFCx { get; set; } = 0.5f;
    public float MaskFCy { get; set; } = 0.5f;
    public float MaskFSize { get; set; } = 0.25f;
    public float MaskFEllipse { get; set; } = 1f;
    public float MaskFAngle { get; set; } = 0f;
    public float MaskFFeather { get; set; } = 0.12f;
    public bool MaskFInvert { get; set; } = false;
    public int MaskGMode { get; set; } = 0;
    public float MaskGCx { get; set; } = 0.5f;
    public float MaskGCy { get; set; } = 0.5f;
    public float MaskGSize { get; set; } = 0.25f;
    public float MaskGEllipse { get; set; } = 1f;
    public float MaskGAngle { get; set; } = 0f;
    public float MaskGFeather { get; set; } = 0.12f;
    public bool MaskGInvert { get; set; } = false;
    public int MaskHMode { get; set; } = 0;
    public float MaskHCx { get; set; } = 0.5f;
    public float MaskHCy { get; set; } = 0.5f;
    public float MaskHSize { get; set; } = 0.25f;
    public float MaskHEllipse { get; set; } = 1f;
    public float MaskHAngle { get; set; } = 0f;
    public float MaskHFeather { get; set; } = 0.12f;
    public bool MaskHInvert { get; set; } = false;
    public bool MaskALinked { get; set; } = false;
    public bool MaskBLinked { get; set; } = false;
    public bool MaskCLinked { get; set; } = false;
    public bool MaskDLinked { get; set; } = false;
    public bool MaskELinked { get; set; } = false;
    public bool MaskFLinked { get; set; } = false;
    public bool MaskGLinked { get; set; } = false;
    public bool MaskHLinked { get; set; } = false;
    public int MaskAFrameRank { get; set; } = 0;
    public int MaskBFrameRank { get; set; } = 1;
    public int MaskCFrameRank { get; set; } = 2;
    public int MaskDFrameRank { get; set; } = 3;
    public int MaskEFrameRank { get; set; } = 4;
    public int MaskFFrameRank { get; set; } = 5;
    public int MaskGFrameRank { get; set; } = 6;
    public int MaskHFrameRank { get; set; } = 7;

    public float MaskASides { get; set; } = 5f;
    public float MaskBSides { get; set; } = 5f;
    public float MaskCSides { get; set; } = 5f;
    public float MaskDSides { get; set; } = 5f;
    public float MaskESides { get; set; } = 5f;
    public float MaskFSides { get; set; } = 5f;
    public float MaskGSides { get; set; } = 5f;
    public float MaskHSides { get; set; } = 5f;
    public float MaskADetail { get; set; } = 0.5f;
    public float MaskBDetail { get; set; } = 0.5f;
    public float MaskCDetail { get; set; } = 0.5f;
    public float MaskDDetail { get; set; } = 0.5f;
    public float MaskEDetail { get; set; } = 0.5f;
    public float MaskFDetail { get; set; } = 0.5f;
    public float MaskGDetail { get; set; } = 0.5f;
    public float MaskHDetail { get; set; } = 0.5f;
    public float MaskARound { get; set; } = 0f;
    public float MaskBRound { get; set; } = 0f;
    public float MaskCRound { get; set; } = 0f;
    public float MaskDRound { get; set; } = 0f;
    public float MaskERound { get; set; } = 0f;
    public float MaskFRound { get; set; } = 0f;
    public float MaskGRound { get; set; } = 0f;
    public float MaskHRound { get; set; } = 0f;
    public float MaskARough { get; set; } = 0f;
    public float MaskBRough { get; set; } = 0f;
    public float MaskCRough { get; set; } = 0f;
    public float MaskDRough { get; set; } = 0f;
    public float MaskERough { get; set; } = 0f;
    public float MaskFRough { get; set; } = 0f;
    public float MaskGRough { get; set; } = 0f;
    public float MaskHRough { get; set; } = 0f;
    public float MaskARoughScale { get; set; } = 8f;
    public float MaskBRoughScale { get; set; } = 8f;
    public float MaskCRoughScale { get; set; } = 8f;
    public float MaskDRoughScale { get; set; } = 8f;
    public float MaskERoughScale { get; set; } = 8f;
    public float MaskFRoughScale { get; set; } = 8f;
    public float MaskGRoughScale { get; set; } = 8f;
    public float MaskHRoughScale { get; set; } = 8f;
    public float MaskAStrength { get; set; } = 1f;
    public float MaskBStrength { get; set; } = 1f;
    public float MaskCStrength { get; set; } = 1f;
    public float MaskDStrength { get; set; } = 1f;
    public float MaskEStrength { get; set; } = 1f;
    public float MaskFStrength { get; set; } = 1f;
    public float MaskGStrength { get; set; } = 1f;
    public float MaskHStrength { get; set; } = 1f;
    public int MaskADepthLimit { get; set; } = 0;
    public int MaskBDepthLimit { get; set; } = 0;
    public int MaskCDepthLimit { get; set; } = 0;
    public int MaskDDepthLimit { get; set; } = 0;
    public int MaskEDepthLimit { get; set; } = 0;
    public int MaskFDepthLimit { get; set; } = 0;
    public int MaskGDepthLimit { get; set; } = 0;
    public int MaskHDepthLimit { get; set; } = 0;
    public int MaskAMirror { get; set; } = 0;
    public int MaskBMirror { get; set; } = 0;
    public int MaskCMirror { get; set; } = 0;
    public int MaskDMirror { get; set; } = 0;
    public int MaskEMirror { get; set; } = 0;
    public int MaskFMirror { get; set; } = 0;
    public int MaskGMirror { get; set; } = 0;
    public int MaskHMirror { get; set; } = 0;
    public int MaskAEdge { get; set; } = 0;
    public int MaskBEdge { get; set; } = 0;
    public int MaskCEdge { get; set; } = 0;
    public int MaskDEdge { get; set; } = 0;
    public int MaskEEdge { get; set; } = 0;
    public int MaskFEdge { get; set; } = 0;
    public int MaskGEdge { get; set; } = 0;
    public int MaskHEdge { get; set; } = 0;
    public float MaskAOutGlow { get; set; } = 0f;
    public float MaskBOutGlow { get; set; } = 0f;
    public float MaskCOutGlow { get; set; } = 0f;
    public float MaskDOutGlow { get; set; } = 0f;
    public float MaskEOutGlow { get; set; } = 0f;
    public float MaskFOutGlow { get; set; } = 0f;
    public float MaskGOutGlow { get; set; } = 0f;
    public float MaskHOutGlow { get; set; } = 0f;
    public float MaskAShadow { get; set; } = 0f;
    public float MaskBShadow { get; set; } = 0f;
    public float MaskCShadow { get; set; } = 0f;
    public float MaskDShadow { get; set; } = 0f;
    public float MaskEShadow { get; set; } = 0f;
    public float MaskFShadow { get; set; } = 0f;
    public float MaskGShadow { get; set; } = 0f;
    public float MaskHShadow { get; set; } = 0f;
    public bool MaskFramesStacked { get; set; } = false;
    public bool MaskOutlineBehind { get; set; } = false;

    public bool MaskAFrame { get; set; } = false;
    public float MaskAOutline { get; set; } = 0.004f;
    public float MaskAOutR { get; set; } = 0.42f;
    public float MaskAOutG { get; set; } = 0.76f;
    public float MaskAOutB { get; set; } = 0.86f;
    public bool MaskBFrame { get; set; } = false;
    public float MaskBOutline { get; set; } = 0.004f;
    public float MaskBOutR { get; set; } = 0.90f;
    public float MaskBOutG { get; set; } = 0.55f;
    public float MaskBOutB { get; set; } = 0.74f;
    public bool MaskCFrame { get; set; } = false;
    public float MaskCOutline { get; set; } = 0.004f;
    public float MaskCOutR { get; set; } = 0.95f;
    public float MaskCOutG { get; set; } = 0.80f;
    public float MaskCOutB { get; set; } = 0.40f;
    public bool MaskDFrame { get; set; } = false;
    public float MaskDOutline { get; set; } = 0.004f;
    public float MaskDOutR { get; set; } = 0.55f;
    public float MaskDOutG { get; set; } = 0.85f;
    public float MaskDOutB { get; set; } = 0.45f;
    public bool MaskEFrame { get; set; } = false;
    public float MaskEOutline { get; set; } = 0.004f;
    public float MaskEOutR { get; set; } = 0.95f;
    public float MaskEOutG { get; set; } = 0.6f;
    public float MaskEOutB { get; set; } = 0.35f;
    public bool MaskFFrame { get; set; } = false;
    public float MaskFOutline { get; set; } = 0.004f;
    public float MaskFOutR { get; set; } = 0.7f;
    public float MaskFOutG { get; set; } = 0.58f;
    public float MaskFOutB { get; set; } = 0.95f;
    public bool MaskGFrame { get; set; } = false;
    public float MaskGOutline { get; set; } = 0.004f;
    public float MaskGOutR { get; set; } = 0.4f;
    public float MaskGOutG { get; set; } = 0.85f;
    public float MaskGOutB { get; set; } = 0.8f;
    public bool MaskHFrame { get; set; } = false;
    public float MaskHOutline { get; set; } = 0.004f;
    public float MaskHOutR { get; set; } = 0.85f;
    public float MaskHOutG { get; set; } = 0.85f;
    public float MaskHOutB { get; set; } = 0.85f;
    public float MaskFillR { get; set; } = 0.97f;
    public float MaskFillG { get; set; } = 0.96f;
    public float MaskFillB { get; set; } = 0.94f;
    public float MaskFillA { get; set; } = 1f;
    public bool MaskBreakOut { get; set; } = true;

    public string MaskAOverrides { get; set; } = "";
    public string MaskBOverrides { get; set; } = "";
    public string MaskCOverrides { get; set; } = "";
    public string MaskDOverrides { get; set; } = "";
    public string MaskEOverrides { get; set; } = "";
    public string MaskFOverrides { get; set; } = "";
    public string MaskGOverrides { get; set; } = "";
    public string MaskHOverrides { get; set; } = "";
    public bool MaskARegionOn { get; set; } = true;
    public bool MaskBRegionOn { get; set; } = true;
    public bool MaskCRegionOn { get; set; } = true;
    public bool MaskDRegionOn { get; set; } = true;
    public bool MaskERegionOn { get; set; } = true;
    public bool MaskFRegionOn { get; set; } = true;
    public bool MaskGRegionOn { get; set; } = true;
    public bool MaskHRegionOn { get; set; } = true;
    public float MaskARegionMix { get; set; } = 1f;
    public float MaskBRegionMix { get; set; } = 1f;
    public float MaskCRegionMix { get; set; } = 1f;
    public float MaskDRegionMix { get; set; } = 1f;
    public float MaskERegionMix { get; set; } = 1f;
    public float MaskFRegionMix { get; set; } = 1f;
    public float MaskGRegionMix { get; set; } = 1f;
    public float MaskHRegionMix { get; set; } = 1f;
    public int MaskRegionOverlap { get; set; } = 0;
    public int MaskARegionRank { get; set; } = 0;
    public int MaskBRegionRank { get; set; } = 1;
    public int MaskCRegionRank { get; set; } = 2;
    public int MaskDRegionRank { get; set; } = 3;
    public int MaskERegionRank { get; set; } = 4;
    public int MaskFRegionRank { get; set; } = 5;
    public int MaskGRegionRank { get; set; } = 6;
    public int MaskHRegionRank { get; set; } = 7;

    public int MaskMode(int i) => (i switch { 0 => MaskAMode, 1 => MaskBMode, 2 => MaskCMode, 3 => MaskDMode, 4 => MaskEMode, 5 => MaskFMode, 6 => MaskGMode, _ => MaskHMode });
    public float MaskCx(int i) => (i switch { 0 => MaskACx, 1 => MaskBCx, 2 => MaskCCx, 3 => MaskDCx, 4 => MaskECx, 5 => MaskFCx, 6 => MaskGCx, _ => MaskHCx });
    public float MaskCy(int i) => (i switch { 0 => MaskACy, 1 => MaskBCy, 2 => MaskCCy, 3 => MaskDCy, 4 => MaskECy, 5 => MaskFCy, 6 => MaskGCy, _ => MaskHCy });
    public float MaskSize(int i) => (i switch { 0 => MaskASize, 1 => MaskBSize, 2 => MaskCSize, 3 => MaskDSize, 4 => MaskESize, 5 => MaskFSize, 6 => MaskGSize, _ => MaskHSize });
    public float MaskEllipse(int i) => (i switch { 0 => MaskAEllipse, 1 => MaskBEllipse, 2 => MaskCEllipse, 3 => MaskDEllipse, 4 => MaskEEllipse, 5 => MaskFEllipse, 6 => MaskGEllipse, _ => MaskHEllipse });
    public float MaskAngle(int i) => (i switch { 0 => MaskAAngle, 1 => MaskBAngle, 2 => MaskCAngle, 3 => MaskDAngle, 4 => MaskEAngle, 5 => MaskFAngle, 6 => MaskGAngle, _ => MaskHAngle });
    public float MaskFeather(int i) => (i switch { 0 => MaskAFeather, 1 => MaskBFeather, 2 => MaskCFeather, 3 => MaskDFeather, 4 => MaskEFeather, 5 => MaskFFeather, 6 => MaskGFeather, _ => MaskHFeather });
    public bool MaskInvert(int i) => (i switch { 0 => MaskAInvert, 1 => MaskBInvert, 2 => MaskCInvert, 3 => MaskDInvert, 4 => MaskEInvert, 5 => MaskFInvert, 6 => MaskGInvert, _ => MaskHInvert });

    public void SetMaskMode(int i, int v) { switch (i) { case 0: MaskAMode = v; break; case 1: MaskBMode = v; break; case 2: MaskCMode = v; break; case 3: MaskDMode = v; break; case 4: MaskEMode = v; break; case 5: MaskFMode = v; break; case 6: MaskGMode = v; break; default: MaskHMode = v; break; } }
    public void SetMaskCx(int i, float v) { switch (i) { case 0: MaskACx = v; break; case 1: MaskBCx = v; break; case 2: MaskCCx = v; break; case 3: MaskDCx = v; break; case 4: MaskECx = v; break; case 5: MaskFCx = v; break; case 6: MaskGCx = v; break; default: MaskHCx = v; break; } }
    public void SetMaskCy(int i, float v) { switch (i) { case 0: MaskACy = v; break; case 1: MaskBCy = v; break; case 2: MaskCCy = v; break; case 3: MaskDCy = v; break; case 4: MaskECy = v; break; case 5: MaskFCy = v; break; case 6: MaskGCy = v; break; default: MaskHCy = v; break; } }
    public void SetMaskSize(int i, float v) { switch (i) { case 0: MaskASize = v; break; case 1: MaskBSize = v; break; case 2: MaskCSize = v; break; case 3: MaskDSize = v; break; case 4: MaskESize = v; break; case 5: MaskFSize = v; break; case 6: MaskGSize = v; break; default: MaskHSize = v; break; } }
    public void SetMaskEllipse(int i, float v) { switch (i) { case 0: MaskAEllipse = v; break; case 1: MaskBEllipse = v; break; case 2: MaskCEllipse = v; break; case 3: MaskDEllipse = v; break; case 4: MaskEEllipse = v; break; case 5: MaskFEllipse = v; break; case 6: MaskGEllipse = v; break; default: MaskHEllipse = v; break; } }
    public void SetMaskAngle(int i, float v) { switch (i) { case 0: MaskAAngle = v; break; case 1: MaskBAngle = v; break; case 2: MaskCAngle = v; break; case 3: MaskDAngle = v; break; case 4: MaskEAngle = v; break; case 5: MaskFAngle = v; break; case 6: MaskGAngle = v; break; default: MaskHAngle = v; break; } }
    public void SetMaskFeather(int i, float v) { switch (i) { case 0: MaskAFeather = v; break; case 1: MaskBFeather = v; break; case 2: MaskCFeather = v; break; case 3: MaskDFeather = v; break; case 4: MaskEFeather = v; break; case 5: MaskFFeather = v; break; case 6: MaskGFeather = v; break; default: MaskHFeather = v; break; } }
    public void SetMaskInvert(int i, bool v) { switch (i) { case 0: MaskAInvert = v; break; case 1: MaskBInvert = v; break; case 2: MaskCInvert = v; break; case 3: MaskDInvert = v; break; case 4: MaskEInvert = v; break; case 5: MaskFInvert = v; break; case 6: MaskGInvert = v; break; default: MaskHInvert = v; break; } }

    public bool MaskFrame(int i) => (i switch { 0 => MaskAFrame, 1 => MaskBFrame, 2 => MaskCFrame, 3 => MaskDFrame, 4 => MaskEFrame, 5 => MaskFFrame, 6 => MaskGFrame, _ => MaskHFrame });
    public void SetMaskFrame(int i, bool v) { switch (i) { case 0: MaskAFrame = v; break; case 1: MaskBFrame = v; break; case 2: MaskCFrame = v; break; case 3: MaskDFrame = v; break; case 4: MaskEFrame = v; break; case 5: MaskFFrame = v; break; case 6: MaskGFrame = v; break; default: MaskHFrame = v; break; } }
    public float MaskOutline(int i) => (i switch { 0 => MaskAOutline, 1 => MaskBOutline, 2 => MaskCOutline, 3 => MaskDOutline, 4 => MaskEOutline, 5 => MaskFOutline, 6 => MaskGOutline, _ => MaskHOutline });
    public void SetMaskOutline(int i, float v) { switch (i) { case 0: MaskAOutline = v; break; case 1: MaskBOutline = v; break; case 2: MaskCOutline = v; break; case 3: MaskDOutline = v; break; case 4: MaskEOutline = v; break; case 5: MaskFOutline = v; break; case 6: MaskGOutline = v; break; default: MaskHOutline = v; break; } }
    public (float R, float G, float B) MaskOutColor(int i) => i switch
    {
        0 => (MaskAOutR, MaskAOutG, MaskAOutB),
        1 => (MaskBOutR, MaskBOutG, MaskBOutB),
        2 => (MaskCOutR, MaskCOutG, MaskCOutB),
        3 => (MaskDOutR, MaskDOutG, MaskDOutB),
        4 => (MaskEOutR, MaskEOutG, MaskEOutB),
        5 => (MaskFOutR, MaskFOutG, MaskFOutB),
        6 => (MaskGOutR, MaskGOutG, MaskGOutB),
        _ => (MaskHOutR, MaskHOutG, MaskHOutB),
    };
    public void SetMaskOutColor(int i, float r, float g, float b)
    {
        switch (i)
        {
            case 0: MaskAOutR = r; MaskAOutG = g; MaskAOutB = b; break;
            case 1: MaskBOutR = r; MaskBOutG = g; MaskBOutB = b; break;
            case 2: MaskCOutR = r; MaskCOutG = g; MaskCOutB = b; break;
            case 3: MaskDOutR = r; MaskDOutG = g; MaskDOutB = b; break;
            case 4: MaskEOutR = r; MaskEOutG = g; MaskEOutB = b; break;
            case 5: MaskFOutR = r; MaskFOutG = g; MaskFOutB = b; break;
            case 6: MaskGOutR = r; MaskGOutG = g; MaskGOutB = b; break;
            default: MaskHOutR = r; MaskHOutG = g; MaskHOutB = b; break;
        }
    }
    public static (float R, float G, float B) MaskOutlineDefault(int i) => i switch
    {
        0 => (0.42f, 0.76f, 0.86f),
        1 => (0.9f, 0.55f, 0.74f),
        2 => (0.95f, 0.8f, 0.4f),
        3 => (0.55f, 0.85f, 0.45f),
        4 => (0.95f, 0.6f, 0.35f),
        5 => (0.7f, 0.58f, 0.95f),
        6 => (0.4f, 0.85f, 0.8f),
        _ => (0.85f, 0.85f, 0.85f),
    };

    public const int MaskCount = ZoneBits.MaskCount;
    public static char MaskLetter(int i) => (char)('A' + i);

    public bool AnyMaskFrame()
    {
        for (int i = 0; i < MaskCount; i++) if (MaskFrame(i) && MaskMode(i) != 0) return true;
        return false;
    }

    public bool AnyMaskSetUp()
    {
        for (int i = 0; i < MaskCount; i++) if (MaskMode(i) != 0) return true;
        return false;
    }

    public bool MaskLinked(int i) => i switch { 0 => MaskALinked, 1 => MaskBLinked, 2 => MaskCLinked, 3 => MaskDLinked, 4 => MaskELinked, 5 => MaskFLinked, 6 => MaskGLinked, _ => MaskHLinked };
    public void SetMaskLinked(int i, bool v) { switch (i) { case 0: MaskALinked = v; break; case 1: MaskBLinked = v; break; case 2: MaskCLinked = v; break; case 3: MaskDLinked = v; break; case 4: MaskELinked = v; break; case 5: MaskFLinked = v; break; case 6: MaskGLinked = v; break; default: MaskHLinked = v; break; } }

    public int MaskFrameRank(int i) => i switch { 0 => MaskAFrameRank, 1 => MaskBFrameRank, 2 => MaskCFrameRank, 3 => MaskDFrameRank, 4 => MaskEFrameRank, 5 => MaskFFrameRank, 6 => MaskGFrameRank, _ => MaskHFrameRank };
    public void SetMaskFrameRank(int i, int v) { switch (i) { case 0: MaskAFrameRank = v; break; case 1: MaskBFrameRank = v; break; case 2: MaskCFrameRank = v; break; case 3: MaskDFrameRank = v; break; case 4: MaskEFrameRank = v; break; case 5: MaskFFrameRank = v; break; case 6: MaskGFrameRank = v; break; default: MaskHFrameRank = v; break; } }

    public float MaskSides(int i) => (i switch { 0 => MaskASides, 1 => MaskBSides, 2 => MaskCSides, 3 => MaskDSides, 4 => MaskESides, 5 => MaskFSides, 6 => MaskGSides, _ => MaskHSides });
    public void SetMaskSides(int i, float v) { switch (i) { case 0: MaskASides = v; break; case 1: MaskBSides = v; break; case 2: MaskCSides = v; break; case 3: MaskDSides = v; break; case 4: MaskESides = v; break; case 5: MaskFSides = v; break; case 6: MaskGSides = v; break; default: MaskHSides = v; break; } }
    public float MaskDetail(int i) => (i switch { 0 => MaskADetail, 1 => MaskBDetail, 2 => MaskCDetail, 3 => MaskDDetail, 4 => MaskEDetail, 5 => MaskFDetail, 6 => MaskGDetail, _ => MaskHDetail });
    public void SetMaskDetail(int i, float v) { switch (i) { case 0: MaskADetail = v; break; case 1: MaskBDetail = v; break; case 2: MaskCDetail = v; break; case 3: MaskDDetail = v; break; case 4: MaskEDetail = v; break; case 5: MaskFDetail = v; break; case 6: MaskGDetail = v; break; default: MaskHDetail = v; break; } }
    public float MaskRound(int i) => (i switch { 0 => MaskARound, 1 => MaskBRound, 2 => MaskCRound, 3 => MaskDRound, 4 => MaskERound, 5 => MaskFRound, 6 => MaskGRound, _ => MaskHRound });
    public void SetMaskRound(int i, float v) { switch (i) { case 0: MaskARound = v; break; case 1: MaskBRound = v; break; case 2: MaskCRound = v; break; case 3: MaskDRound = v; break; case 4: MaskERound = v; break; case 5: MaskFRound = v; break; case 6: MaskGRound = v; break; default: MaskHRound = v; break; } }
    public float MaskRough(int i) => (i switch { 0 => MaskARough, 1 => MaskBRough, 2 => MaskCRough, 3 => MaskDRough, 4 => MaskERough, 5 => MaskFRough, 6 => MaskGRough, _ => MaskHRough });
    public void SetMaskRough(int i, float v) { switch (i) { case 0: MaskARough = v; break; case 1: MaskBRough = v; break; case 2: MaskCRough = v; break; case 3: MaskDRough = v; break; case 4: MaskERough = v; break; case 5: MaskFRough = v; break; case 6: MaskGRough = v; break; default: MaskHRough = v; break; } }
    public float MaskRoughScale(int i) => (i switch { 0 => MaskARoughScale, 1 => MaskBRoughScale, 2 => MaskCRoughScale, 3 => MaskDRoughScale, 4 => MaskERoughScale, 5 => MaskFRoughScale, 6 => MaskGRoughScale, _ => MaskHRoughScale });
    public void SetMaskRoughScale(int i, float v) { switch (i) { case 0: MaskARoughScale = v; break; case 1: MaskBRoughScale = v; break; case 2: MaskCRoughScale = v; break; case 3: MaskDRoughScale = v; break; case 4: MaskERoughScale = v; break; case 5: MaskFRoughScale = v; break; case 6: MaskGRoughScale = v; break; default: MaskHRoughScale = v; break; } }
    public float MaskStrength(int i) => (i switch { 0 => MaskAStrength, 1 => MaskBStrength, 2 => MaskCStrength, 3 => MaskDStrength, 4 => MaskEStrength, 5 => MaskFStrength, 6 => MaskGStrength, _ => MaskHStrength });
    public void SetMaskStrength(int i, float v) { switch (i) { case 0: MaskAStrength = v; break; case 1: MaskBStrength = v; break; case 2: MaskCStrength = v; break; case 3: MaskDStrength = v; break; case 4: MaskEStrength = v; break; case 5: MaskFStrength = v; break; case 6: MaskGStrength = v; break; default: MaskHStrength = v; break; } }
    public int MaskDepthLimit(int i) => (i switch { 0 => MaskADepthLimit, 1 => MaskBDepthLimit, 2 => MaskCDepthLimit, 3 => MaskDDepthLimit, 4 => MaskEDepthLimit, 5 => MaskFDepthLimit, 6 => MaskGDepthLimit, _ => MaskHDepthLimit });
    public void SetMaskDepthLimit(int i, int v) { switch (i) { case 0: MaskADepthLimit = v; break; case 1: MaskBDepthLimit = v; break; case 2: MaskCDepthLimit = v; break; case 3: MaskDDepthLimit = v; break; case 4: MaskEDepthLimit = v; break; case 5: MaskFDepthLimit = v; break; case 6: MaskGDepthLimit = v; break; default: MaskHDepthLimit = v; break; } }
    public int MaskMirror(int i) => (i switch { 0 => MaskAMirror, 1 => MaskBMirror, 2 => MaskCMirror, 3 => MaskDMirror, 4 => MaskEMirror, 5 => MaskFMirror, 6 => MaskGMirror, _ => MaskHMirror });
    public void SetMaskMirror(int i, int v) { switch (i) { case 0: MaskAMirror = v; break; case 1: MaskBMirror = v; break; case 2: MaskCMirror = v; break; case 3: MaskDMirror = v; break; case 4: MaskEMirror = v; break; case 5: MaskFMirror = v; break; case 6: MaskGMirror = v; break; default: MaskHMirror = v; break; } }
    public int MaskEdge(int i) => (i switch { 0 => MaskAEdge, 1 => MaskBEdge, 2 => MaskCEdge, 3 => MaskDEdge, 4 => MaskEEdge, 5 => MaskFEdge, 6 => MaskGEdge, _ => MaskHEdge });
    public void SetMaskEdge(int i, int v) { switch (i) { case 0: MaskAEdge = v; break; case 1: MaskBEdge = v; break; case 2: MaskCEdge = v; break; case 3: MaskDEdge = v; break; case 4: MaskEEdge = v; break; case 5: MaskFEdge = v; break; case 6: MaskGEdge = v; break; default: MaskHEdge = v; break; } }
    public float MaskOutGlow(int i) => (i switch { 0 => MaskAOutGlow, 1 => MaskBOutGlow, 2 => MaskCOutGlow, 3 => MaskDOutGlow, 4 => MaskEOutGlow, 5 => MaskFOutGlow, 6 => MaskGOutGlow, _ => MaskHOutGlow });
    public void SetMaskOutGlow(int i, float v) { switch (i) { case 0: MaskAOutGlow = v; break; case 1: MaskBOutGlow = v; break; case 2: MaskCOutGlow = v; break; case 3: MaskDOutGlow = v; break; case 4: MaskEOutGlow = v; break; case 5: MaskFOutGlow = v; break; case 6: MaskGOutGlow = v; break; default: MaskHOutGlow = v; break; } }
    public float MaskShadow(int i) => (i switch { 0 => MaskAShadow, 1 => MaskBShadow, 2 => MaskCShadow, 3 => MaskDShadow, 4 => MaskEShadow, 5 => MaskFShadow, 6 => MaskGShadow, _ => MaskHShadow });
    public void SetMaskShadow(int i, float v) { switch (i) { case 0: MaskAShadow = v; break; case 1: MaskBShadow = v; break; case 2: MaskCShadow = v; break; case 3: MaskDShadow = v; break; case 4: MaskEShadow = v; break; case 5: MaskFShadow = v; break; case 6: MaskGShadow = v; break; default: MaskHShadow = v; break; } }

    public int[] MaskFrameStack()
    {
        var frames = new List<int>(MaskCount);
        for (int i = 0; i < MaskCount; i++) if (MaskFrame(i) && MaskMode(i) != 0) frames.Add(i);
        frames.Sort((x, y) => MaskFrameRank(x) != MaskFrameRank(y) ? MaskFrameRank(x).CompareTo(MaskFrameRank(y)) : x.CompareTo(y));
        return frames.ToArray();
    }

    public void MoveMaskFrame(int i, bool up)
    {
        var order = MaskFrameStack();
        int pos = Array.IndexOf(order, i), j = pos + (up ? 1 : -1);
        if (pos >= 0 && j >= 0 && j < order.Length) (order[pos], order[j]) = (order[j], order[pos]);
        for (int r = 0; r < order.Length; r++) SetMaskFrameRank(order[r], r);
    }

    public readonly record struct MaskPose(float Cx, float Cy, float Size, float Angle);
    public MaskPose PoseOf(int i) => new(MaskCx(i), MaskCy(i), MaskSize(i), MaskAngle(i));

    public int[] LinkedPlaceable(int i)
    {
        if (!MaskLinked(i)) return new[] { i };
        var group = new List<int>(MaskCount);
        for (int k = 0; k < MaskCount; k++)
            if (k == i || (MaskLinked(k) && MaskPlaceable(MaskMode(k)))) group.Add(k);
        return group.ToArray();
    }

    public void MoveMaskGroup(IReadOnlyList<int> members, IReadOnlyList<MaskPose> start,
                              float centreX, float centreY, float dx, float dy, float turn, float scale, float asp)
    {
        float c = MathF.Cos(turn), sn = MathF.Sin(turn), a = Math.Max(asp, 1e-4f);
        for (int k = 0; k < members.Count && k < start.Count; k++)
        {
            var p = start[k];
            int i = members[k];
            float ox = (p.Cx - centreX) * a, oy = p.Cy - centreY;
            float rx = (ox * c - oy * sn) * scale, ry = (ox * sn + oy * c) * scale;
            SetMaskCx(i, centreX + dx + rx / a);
            SetMaskCy(i, centreY + dy + ry);
            float ang = p.Angle + turn;
            ang -= MathF.Tau * MathF.Floor((ang + MathF.PI) / MathF.Tau);
            SetMaskAngle(i, ang);
            SetMaskSize(i, Math.Clamp(p.Size * scale, 0.005f, 3f));
        }
    }

    public int LiveMaskBits(int bits)
    {
        int live = 0;
        for (int i = 0; i < MaskCount; i++) if (MaskMode(i) != 0) live |= ZoneBits.MaskBit(i);
        int masks = ZoneBits.MaskPart(bits) & live;
        return masks == 0 ? 0 : (bits & ~ZoneBits.Masks) | masks;
    }

    public int FirstFreeMask()
    {
        for (int i = 0; i < MaskCount; i++) if (MaskMode(i) == 0) return i;
        return -1;
    }

    private static readonly System.Reflection.PropertyInfo[] MaskSlotProps =
        System.Array.FindAll(typeof(PluginConfig).GetProperties(),
            p => p.CanWrite && p.Name.Length > 5 && p.Name.StartsWith("Mask", System.StringComparison.Ordinal)
                 && p.Name[4] >= 'A' && p.Name[4] <= 'H' && char.IsUpper(p.Name[5]));

    public void ClearMask(int i)
    {
        var def = new PluginConfig();
        char letter = MaskLetter(i);
        foreach (var p in MaskSlotProps)
            if (p.Name[4] == letter) p.SetValue(this, p.GetValue(def));
        int bit = ZoneBits.MaskBit(i);
        foreach (var p in ZoneProps) p.SetValue(this, ((int?)p.GetValue(this) ?? 0) & ~bit);
        for (int slot = 0; slot < 8; slot++)
        {
            SetElemMasks(slot, ElemMasks(slot) & ~bit);
            if (ElemFollowMask(slot) == i) SetElemFollowMask(slot, -1);
        }
        ExportCutoutMasks &= ~bit;
        ExportExcludeMasks &= ~bit;
        if (PlacingMask == i + 1) PlacingMask = 0;
        if (MaskShowWhich == i + 1) DebugShowMask = false;
    }

    public void ResetMaskSettingsMissingFrom(Func<string, bool> has)
    {
        PluginConfig? def = null;
        for (int i = 0; i < MaskCount; i++)
        {
            char letter = MaskLetter(i);
            if (!has("Mask" + letter + "Mode")) continue;
            foreach (var p in MaskSlotProps)
                if (p.Name[4] == letter && !has(p.Name)) p.SetValue(this, p.GetValue(def ??= new PluginConfig()));
        }
    }

    public List<string> MaskUsers(int i)
    {
        int bit = ZoneBits.MaskBit(i);
        var users = new List<string>();
        foreach (var p in ZoneProps)
            if ((((int?)p.GetValue(this) ?? 0) & bit) != 0) users.Add(p.Name);
        for (int slot = 0; slot < 8; slot++)
        {
            if (Elem == null || Elem[slot * ElemStride] < 0.5f) continue;
            if ((ElemMasks(slot) & bit) != 0) users.Add("Elem" + slot);
            if (ElemFollowMask(slot) == i) users.Add("ElemFollow" + slot);
        }
        if ((ExportCutoutMasks & bit) != 0) users.Add(nameof(ExportCutoutMasks));
        if ((ExportExcludeMasks & bit) != 0) users.Add(nameof(ExportExcludeMasks));
        return users;
    }

    public void RemoveMaskUser(int i, string name)
    {
        int bit = ZoneBits.MaskBit(i);
        if (name == nameof(ExportCutoutMasks)) { ExportCutoutMasks &= ~bit; return; }
        if (name == nameof(ExportExcludeMasks)) { ExportExcludeMasks &= ~bit; return; }
        if (name.StartsWith("ElemFollow", System.StringComparison.Ordinal) && int.TryParse(name.AsSpan(10), out int fslot) && fslot is >= 0 and < 8)
        {
            if (ElemFollowMask(fslot) == i) SetElemFollowMask(fslot, -1);
            return;
        }
        if (name.StartsWith("Elem", System.StringComparison.Ordinal) && int.TryParse(name.AsSpan(4), out int slot) && slot is >= 0 and < 8)
        {
            SetElemMasks(slot, ElemMasks(slot) & ~bit);
            return;
        }
        foreach (var p in ZoneProps)
            if (p.Name == name) { p.SetValue(this, ((int?)p.GetValue(this) ?? 0) & ~bit); return; }
    }

    public int DefaultCutoutMasks()
    {
        int frames = 0, shapes = 0;
        for (int i = 0; i < MaskCount; i++)
        {
            if (MaskMode(i) == 0) continue;
            shapes |= ZoneBits.MaskBit(i);
            if (MaskFrame(i)) frames |= ZoneBits.MaskBit(i);
        }
        return ZoneBits.WithMaskMode(frames != 0 ? frames : shapes, ZoneBits.MaskEither);
    }

    public static bool MaskPlaceable(int mode) => MaskHasEdge(mode) || mode == 16;
    public static bool MaskHasEdge(int mode) => mode is 1 or 2 or 4 or 5 or (>= 9 and <= 13);
    public static bool MaskNeedsDepth(int mode) => mode is 3 or 8 or 14;

    public enum MaskPreset
    {
        Face, Diamond, LeftHalf, TopHalf, Subject, Highlights, Shadows, SkinTones,
        Hexagon, Star, LightCone, Stripes, Cross, SubjectEdge, Vivid, Patches,
    }

    public void ApplyMaskPreset(int i, MaskPreset p)
    {
        const float Quarter = (float)(Math.PI / 4.0), HalfPi = (float)(Math.PI / 2.0);
        (int mode, float cx, float cy, float size, float ell, float ang, float feath, float sides, float detail) v = p switch
        {
            MaskPreset.Face       => (1, 0.50f, 0.34f, 0.17f, 1.30f, 0f, 0.10f, 5f, 0.5f),
            MaskPreset.Diamond    => (4, 0.50f, 0.50f, 0.26f, 1.00f, Quarter, 0.004f, 5f, 0.5f),
            MaskPreset.LeftHalf   => (2, 0.50f, 0.50f, 0.25f, 1.00f, 0f, 0.12f, 5f, 0.5f),
            MaskPreset.TopHalf    => (2, 0.50f, 0.50f, 0.25f, 1.00f, HalfPi, 0.12f, 5f, 0.5f),
            MaskPreset.Subject    => (8, 0.50f, 0.50f, 0.25f, 1.00f, 0f, 0.02f, 5f, 0.5f),
            MaskPreset.Highlights => (6, 0.50f, 0.80f, 0.20f, 1.00f, 0f, 0.08f, 5f, 0.5f),
            MaskPreset.Shadows    => (6, 0.50f, 0.12f, 0.14f, 1.00f, 0f, 0.08f, 5f, 0.5f),
            MaskPreset.SkinTones  => (7, 0.055f, 0.50f, 0.06f, 0.15f, 0f, 0.03f, 5f, 0.5f),
            MaskPreset.Hexagon    => (9, 0.50f, 0.50f, 0.24f, 1.00f, 0f, 0.004f, 6f, 0.5f),
            MaskPreset.Star       => (10, 0.50f, 0.45f, 0.24f, 1.00f, 0f, 0.004f, 5f, 0.45f),
            MaskPreset.LightCone  => (11, 0.18f, -0.05f, 1.40f, 1.00f, 1.0f, 0.06f, 5f, 0.10f),
            MaskPreset.Stripes    => (12, 0.50f, 0.50f, 0.12f, 1.00f, 0.35f, 0.01f, 5f, 0.35f),
            MaskPreset.Cross      => (13, 0.50f, 0.50f, 0.26f, 1.00f, 0f, 0.004f, 5f, 0.5f),
            MaskPreset.SubjectEdge => (14, 0.50f, 0.50f, 0.015f, 1.00f, 0f, 0.02f, 5f, 0.5f),
            MaskPreset.Vivid      => (15, 0.50f, 0.75f, 0.25f, 1.00f, 0f, 0.06f, 5f, 0.5f),
            MaskPreset.Patches    => (16, 0.50f, 0.50f, 0.18f, 1.00f, 0f, 0.05f, 5f, 0.5f),
            _                     => (0, 0.50f, 0.50f, 0.25f, 1.00f, 0f, 0.08f, 5f, 0.5f),
        };
        SetMaskMode(i, v.mode); SetMaskCx(i, v.cx); SetMaskCy(i, v.cy); SetMaskSize(i, v.size);
        SetMaskEllipse(i, v.ell); SetMaskAngle(i, v.ang); SetMaskFeather(i, v.feath); SetMaskInvert(i, false);
        SetMaskSides(i, v.sides); SetMaskDetail(i, v.detail); SetMaskRound(i, 0f);
        SetMaskRough(i, 0f); SetMaskRoughScale(i, 8f); SetMaskStrength(i, 1f);
        SetMaskDepthLimit(i, 0); SetMaskMirror(i, 0); SetMaskEdge(i, 0);
    }

    public void SetUpTwoDiamondFrames()
    {
        const float Quarter = (float)(Math.PI / 4.0);
        ApplyMaskPreset(0, MaskPreset.Diamond);
        MaskACx = 0.56f; MaskACy = 0.38f; MaskASize = 0.22f; MaskAAngle = Quarter;
        ApplyMaskPreset(1, MaskPreset.Diamond);
        MaskBCx = 0.44f; MaskBCy = 0.62f; MaskBSize = 0.22f; MaskBAngle = Quarter;
        MaskAFrame = true; MaskBFrame = true;
        MaskAOutline = 0.004f; MaskBOutline = 0.004f;
        MaskBreakOut = true;
        MaskFillA = 1f;
    }

    public void ClearMaskFrames() { for (int i = 0; i < MaskCount; i++) SetMaskFrame(i, false); }

    public string MaskOverrides(int i) => (i switch { 0 => MaskAOverrides, 1 => MaskBOverrides, 2 => MaskCOverrides, 3 => MaskDOverrides, 4 => MaskEOverrides, 5 => MaskFOverrides, 6 => MaskGOverrides, _ => MaskHOverrides }) ?? "";
    public void SetMaskOverrides(int i, string? v) { switch (i) { case 0: MaskAOverrides = v ?? ""; break; case 1: MaskBOverrides = v ?? ""; break; case 2: MaskCOverrides = v ?? ""; break; case 3: MaskDOverrides = v ?? ""; break; case 4: MaskEOverrides = v ?? ""; break; case 5: MaskFOverrides = v ?? ""; break; case 6: MaskGOverrides = v ?? ""; break; default: MaskHOverrides = v ?? ""; break; } }
    public bool MaskRegionOn(int i) => (i switch { 0 => MaskARegionOn, 1 => MaskBRegionOn, 2 => MaskCRegionOn, 3 => MaskDRegionOn, 4 => MaskERegionOn, 5 => MaskFRegionOn, 6 => MaskGRegionOn, _ => MaskHRegionOn });
    public void SetMaskRegionOn(int i, bool v) { switch (i) { case 0: MaskARegionOn = v; break; case 1: MaskBRegionOn = v; break; case 2: MaskCRegionOn = v; break; case 3: MaskDRegionOn = v; break; case 4: MaskERegionOn = v; break; case 5: MaskFRegionOn = v; break; case 6: MaskGRegionOn = v; break; default: MaskHRegionOn = v; break; } }
    public float MaskRegionMix(int i) => (i switch { 0 => MaskARegionMix, 1 => MaskBRegionMix, 2 => MaskCRegionMix, 3 => MaskDRegionMix, 4 => MaskERegionMix, 5 => MaskFRegionMix, 6 => MaskGRegionMix, _ => MaskHRegionMix });
    public void SetMaskRegionMix(int i, float v) { switch (i) { case 0: MaskARegionMix = v; break; case 1: MaskBRegionMix = v; break; case 2: MaskCRegionMix = v; break; case 3: MaskDRegionMix = v; break; case 4: MaskERegionMix = v; break; case 5: MaskFRegionMix = v; break; case 6: MaskGRegionMix = v; break; default: MaskHRegionMix = v; break; } }

    public bool MaskRegionActive(int i)
        => MaskMode(i) != 0 && MaskRegionOn(i) && MaskRegionMix(i) > 0f && MaskOverrides(i).Length > 2;

    public int MaskRegionRank(int i) => (i switch { 0 => MaskARegionRank, 1 => MaskBRegionRank, 2 => MaskCRegionRank, 3 => MaskDRegionRank, 4 => MaskERegionRank, 5 => MaskFRegionRank, 6 => MaskGRegionRank, _ => MaskHRegionRank });
    public void SetMaskRegionRank(int i, int v) { switch (i) { case 0: MaskARegionRank = v; break; case 1: MaskBRegionRank = v; break; case 2: MaskCRegionRank = v; break; case 3: MaskDRegionRank = v; break; case 4: MaskERegionRank = v; break; case 5: MaskFRegionRank = v; break; case 6: MaskGRegionRank = v; break; default: MaskHRegionRank = v; break; } }

    public int[] MaskRegionStack()
    {
        var order = new[] { 0, 1, 2, 3, 4, 5, 6, 7 };
        Array.Sort(order, (x, y) => MaskRegionRank(x) != MaskRegionRank(y)
            ? MaskRegionRank(x).CompareTo(MaskRegionRank(y)) : x.CompareTo(y));
        return order;
    }

    public void MoveMaskRegion(int i, bool up)
    {
        var order = MaskRegionStack();
        int pos = Array.IndexOf(order, i), step = up ? 1 : -1, j = pos + step;
        while (j >= 0 && j < order.Length && !MaskRegionActive(order[j])) j += step;
        if (pos >= 0 && j >= 0 && j < order.Length) (order[pos], order[j]) = (order[j], order[pos]);
        for (int r = 0; r < order.Length; r++) SetMaskRegionRank(order[r], r);
    }

    private static readonly System.Reflection.PropertyInfo[] ZoneProps =
        System.Array.FindAll(typeof(PluginConfig).GetProperties(),
            p => p.PropertyType == typeof(int) && p.Name.StartsWith("Zone", System.StringComparison.Ordinal));

    public int MaskSubscribers(int i) => MaskUsers(i).Count;

    public float RimSplit { get; set; } = 0f;
    public float RimSplitAngle { get; set; } = 0f;
    public float RimSplitOffset { get; set; } = 0f;
    public float RimSplitSoft { get; set; } = 0.06f;
    public float Rim2R { get; set; } = 1f;
    public float Rim2G { get; set; } = 0.45f;
    public float Rim2B { get; set; } = 0.40f;
    public float Backlight2R { get; set; } = 1f;
    public float Backlight2G { get; set; } = 0.45f;
    public float Backlight2B { get; set; } = 0.40f;

    public int PatMat { get; set; } = 0;
    public float PatMatR { get; set; } = 1.00f;
    public float PatMatG { get; set; } = 0.78f;
    public float PatMatB { get; set; } = 0.36f;
    public float PatMatRough { get; set; } = 0.35f;
    public float PatMatSheen { get; set; } = 1.0f;
    public float PatMatPos { get; set; } = 0.60f;
    public float PatMatRange { get; set; } = 0.45f;
    public bool PatColOverride { get; set; } = false;
    public float PatColR { get; set; } = 0.90f;
    public float PatColG { get; set; } = 0.86f;
    public float PatColB { get; set; } = 0.78f;
    public int PatColMode { get; set; } = 0;
    public float PatCol2R { get; set; } = 0.42f;
    public float PatCol2G { get; set; } = 0.62f;
    public float PatCol2B { get; set; } = 0.86f;
    public float PatMatTint { get; set; } = 1.0f;
    public bool BgBPatColOverride { get; set; } = false;
    public int BgBPatColMode { get; set; } = 0;
    public float BgBPatColR { get; set; } = 0f;
    public float BgBPatColG { get; set; } = 0f;
    public float BgBPatColB { get; set; } = 0f;
    public float BgBPatCol2R { get; set; } = 0f;
    public float BgBPatCol2G { get; set; } = 0f;
    public float BgBPatCol2B { get; set; } = 0f;
    public float BgBPatCol3R { get; set; } = 0f;
    public float BgBPatCol3G { get; set; } = 0f;
    public float BgBPatCol3B { get; set; } = 0f;
    public float BgBPatCol4R { get; set; } = 0f;
    public float BgBPatCol4G { get; set; } = 0f;
    public float BgBPatCol4B { get; set; } = 0f;
    public float BgBPatCol5R { get; set; } = 0f;
    public float BgBPatCol5G { get; set; } = 0f;
    public float BgBPatCol5B { get; set; } = 0f;
    public int BgBPatMat { get; set; } = 0;
    public float BgBPatMatR { get; set; } = 0f;
    public float BgBPatMatG { get; set; } = 0f;
    public float BgBPatMatB { get; set; } = 0f;
    public float BgBPatMatTint { get; set; } = 0f;
    public float PatCol3R { get; set; } = 0.35f; public float PatCol3G { get; set; } = 0.80f; public float PatCol3B { get; set; } = 0.55f;
    public float PatCol4R { get; set; } = 0.95f; public float PatCol4G { get; set; } = 0.72f; public float PatCol4B { get; set; } = 0.30f;
    public float PatCol5R { get; set; } = 0.85f; public float PatCol5G { get; set; } = 0.35f; public float PatCol5B { get; set; } = 0.55f;

    public bool EnShadow { get; set; } = false;
    public float ShadowAmount { get; set; } = 0f;
    public float ShadowSpread { get; set; } = 0.25f;
    public float ShadowOffsetX { get; set; } = 0.15f;
    public float ShadowOffsetY { get; set; } = -0.12f;
    public float ShadowSoftness { get; set; } = 0.5f;
    public float ShadowR { get; set; } = 0.06f;
    public float ShadowG { get; set; } = 0.06f;
    public float ShadowB { get; set; } = 0.09f;
    public float ShadowContact { get; set; } = 0.35f;
    public float ShadowDepth { get; set; } = 0.10f;

    public bool EnGobo { get; set; } = false;
    public bool EnBeauty { get; set; } = false;
    public bool EnSkin { get; set; } = false;
    public bool EnBacklight { get; set; } = false;
    public bool EnSpot { get; set; } = false;
    public bool EnParticles { get; set; } = false;
    public int GoboPattern { get; set; } = 0;
    public float GoboAmount { get; set; } = 0f;
    public float GoboScale { get; set; } = 6f;
    public float GoboAngle { get; set; } = 0.3f;
    public float GoboSoft { get; set; } = 0.3f;
    public float BeautyAmount { get; set; } = 0f;
    public float BeautyRadius { get; set; } = 1f;
    public float BeautyGlow { get; set; } = 0.5f;
    public float SkinWarmth { get; set; } = 0f;
    public float SkinFlush { get; set; } = 0f;
    public float SkinTintR { get; set; } = 0.95f;
    public float SkinTintG { get; set; } = 0.55f;
    public float SkinTintB { get; set; } = 0.5f;
    public float BacklightAmount { get; set; } = 0f;
    public float BacklightWidth { get; set; } = 0.3f;
    public float BacklightR { get; set; } = 1f;
    public float BacklightG { get; set; } = 0.85f;
    public float BacklightB { get; set; } = 0.6f;
    public float SpotAmount { get; set; } = 0f;
    public float SpotX { get; set; } = 0.5f;
    public float SpotY { get; set; } = 0.45f;
    public float SpotRadius { get; set; } = 0.5f;
    public float SpotEllipse { get; set; } = 1.3f;
    public float SpotSoft { get; set; } = 0.4f;
    public float SpotAngle { get; set; } = 0f;
    public float SpotWarm { get; set; } = 0.3f;
    public int ParticleType { get; set; } = 0;
    public float ParticleAmount { get; set; } = 0f;
    public float ParticleSize { get; set; } = 0.5f;
    public float ParticleSoft { get; set; } = 0.55f;
    public float ParticleTumble { get; set; } = 0.65f;
    public bool ParticleSolid { get; set; } = false;
    public bool FreezeAnimation { get; set; } = false;
    public bool HoldFrame { get; set; } = false;
    public float ParticleFall { get; set; } = 0.5f;
    public float ParticleR { get; set; } = 1f;
    public float ParticleG { get; set; } = 0.6f;
    public float ParticleB { get; set; } = 0.7f;
    public int BokehShape { get; set; } = 0;
    public float BokehDensity { get; set; } = 0.35f;
    public float BokehRim { get; set; } = 0.55f;
    public float BokehCatEye { get; set; } = 0.60f;
    public float BokehThreshold { get; set; } = 0.52f;
    public float BokehBlades { get; set; } = 6f;
    public float BokehRotate { get; set; } = 0f;
    public int BokehSource { get; set; } = 0;
    public float BokehHueVar { get; set; } = 0.06f;
    public float BokehR { get; set; } = 1f;
    public float BokehG { get; set; } = 0.96f;
    public float BokehB { get; set; } = 0.90f;
    public float BokehAmount { get; set; } = 0f;
    public void SetElem(int slot, int type, float x, float y, float w, float thick,
                        float r, float g, float bcol, float inten,
                        float spin = 0f, bool front = true, float sides = 6f, float h = 0.12f, bool fill = false, float rot = 0f, float glow = 0f)
    {
        int i = slot * ElemStride;
        Elem[i + 0] = type; Elem[i + 1] = x; Elem[i + 2] = y; Elem[i + 3] = w; Elem[i + 4] = h;
        Elem[i + 5] = rot; Elem[i + 6] = spin; Elem[i + 7] = thick;
        Elem[i + 8] = r; Elem[i + 9] = g; Elem[i + 10] = bcol; Elem[i + 11] = inten;
        Elem[i + 12] = fill ? 1f : 0f; Elem[i + 13] = front ? 1f : 0f; Elem[i + 14] = sides; Elem[i + 15] = 0f;
        Elem[i + 16] = glow; Elem[i + 17] = 0f; Elem[i + 18] = 0f; Elem[i + 19] = 0f;
        Elem[i + 20] = 0f; Elem[i + 21] = 0f; Elem[i + 22] = 0f; Elem[i + 23] = 0f;
    }
    public float HudIntensity { get; set; } = 0f;
    public float HudR { get; set; } = 0.95f; public float HudG { get; set; } = 0.24f; public float HudB { get; set; } = 0.16f;
    public float HudReticle { get; set; } = 1f;
    public float HudRadar { get; set; } = 1f;
    public float HudScanline { get; set; } = 0.5f;
    public float HudHex { get; set; } = 0.5f;
    public float HudChroma { get; set; } = 0.5f;
    public float HudFlicker { get; set; } = 0.3f;
    public float HudScale { get; set; } = 0.5f;
    public float HudFrame { get; set; } = 1f;

    public bool ShowGuides { get; set; } = false;
    public bool GuideThirds { get; set; } = true;
    public bool GuideGolden { get; set; } = false;
    public bool GuideCenter { get; set; } = false;
    public bool GuideDiagonals { get; set; } = false;
    public bool GuideTriangle { get; set; } = false;
    public bool GuideSpiral { get; set; } = false;
    public bool GuideMargin { get; set; } = false;
    public int GuideTurn { get; set; } = 0;
    public bool GuideHorizon { get; set; } = false;
    public float GuideHorizonY { get; set; } = 0.5f;
    public float GuideOpacity { get; set; } = 1f;
    public int ExportAspect { get; set; } = 0;
    public int ExportScale { get; set; } = 1;
    public int ExportFormat { get; set; } = 0;
    public bool EmbedLookInPng { get; set; } = true;

    public bool ExportTransparent { get; set; } = false;
    public int ExportCutoutMasks { get; set; } = 0;
    public bool ExportCutoutSubject { get; set; } = true;
    public int ExportExcludeMasks { get; set; } = 0;
    public float CutoutFeather { get; set; } = 0.3f;
    public float CutoutShrink { get; set; } = 0.3f;
    public bool DebugShowMatte { get; set; } = false;
    public int ExportJpegQuality { get; set; } = 92;
    public bool ShowExportFrame { get; set; } = true;

    public bool EnTechnicolor { get; set; } = false;
    public float TechniAmount { get; set; } = 0.40f;
    public float TechniPower { get; set; } = 4.0f;
    public float TechniNegR { get; set; } = 0.88f;
    public float TechniNegG { get; set; } = 0.88f;
    public float TechniNegB { get; set; } = 0.88f;
    public float Techni2Amount { get; set; } = 0f;
    public float Techni2Color { get; set; } = 0.20f;
    public float Techni2Bright { get; set; } = 1.0f;
    public float Techni2Sat { get; set; } = 1.0f;
    public int ZoneTechnicolor { get; set; } = 7;

    public bool EnMist { get; set; } = false;
    public float MistAmount { get; set; } = 1f;
    public float MistThick { get; set; } = 0.55f;
    public float MistTop { get; set; } = -0.4f;
    public float MistFall { get; set; } = 0.8f;
    public float MistHorizon { get; set; } = 0.5f;
    public float MistWisps { get; set; } = 0.6f;
    public float MistScale { get; set; } = 1f;
    public float MistDrift { get; set; } = 0.3f;
    public float MistStretch { get; set; } = 2.5f;
    public float MistR { get; set; } = 0.78f;
    public float MistG { get; set; } = 0.82f;
    public float MistB { get; set; } = 0.86f;
    public float MistGlow { get; set; } = 0.5f;
    public float MistSoften { get; set; } = 0.35f;
    public float MistSun { get; set; } = 0f;
    public float MistSunX { get; set; } = 0.75f;
    public float MistSunY { get; set; } = 0.3f;
    public float MistStart { get; set; } = 0.5f;
    public int ZoneMist { get; set; } = 7;

    public bool EnLiq1 { get; set; } = false;
    public float Liq1Amount { get; set; } = 1f;
    public float Liq1R { get; set; } = 0.42f;
    public float Liq1G { get; set; } = 0.01f;
    public float Liq1B { get; set; } = 0.02f;
    public float Liq1Opacity { get; set; } = 0.75f;
    public float Liq1Gloss { get; set; } = 0.85f;
    public float Liq1Dry { get; set; } = 0f;
    public float Liq1Glow { get; set; } = 0f;
    public float Liq1Coat { get; set; } = 0f;
    public float Liq1Splatter { get; set; } = 0.45f;
    public float Liq1Drips { get; set; } = 0.5f;
    public float Liq1Spray { get; set; } = 0.3f;
    public float Liq1RunLength { get; set; } = 0.5f;
    public float Liq1Size { get; set; } = 0.45f;
    public float Liq1Seed { get; set; } = 0f;
    public float Liq1Spread { get; set; } = 1.5f;
    public float Liq1FocusX { get; set; } = 0.5f;
    public float Liq1FocusY { get; set; } = 0.4f;
    public bool Liq1OnLens { get; set; } = false;
    public float Liq1Depth { get; set; } = 0.12f;
    public int ZoneLiq1 { get; set; } = 2;
    public float[] Liq1Paint { get; set; } = Array.Empty<float>();
    public string[] Liq1Tips { get; set; } = Array.Empty<string>();
    public float Liq1Stick { get; set; } = 0f;
    public float Liq1Around { get; set; } = 0.35f;
    public bool Liq1Picked { get; set; } = false;
    public bool Liq1AtPoint { get; set; } = false;
    public float Liq1Thickness { get; set; } = 0.5f;
    public float Liq1PaintDrips { get; set; } = 0.45f;
    public float Liq1PaintRun { get; set; } = 0.5f;
    public bool Liq1ShowWhere { get; set; } = false;

    public bool EnLiq2 { get; set; } = false;
    public float Liq2Amount { get; set; } = 1f;
    public float Liq2R { get; set; } = 0.86f;
    public float Liq2G { get; set; } = 0.93f;
    public float Liq2B { get; set; } = 1.0f;
    public float Liq2Opacity { get; set; } = 0.05f;
    public float Liq2Gloss { get; set; } = 0.95f;
    public float Liq2Dry { get; set; } = 0f;
    public float Liq2Glow { get; set; } = 0f;
    public float Liq2Coat { get; set; } = 0f;
    public float Liq2Splatter { get; set; } = 0.2f;
    public float Liq2Drips { get; set; } = 0.6f;
    public float Liq2Spray { get; set; } = 0.5f;
    public float Liq2RunLength { get; set; } = 0.5f;
    public float Liq2Size { get; set; } = 0.45f;
    public float Liq2Seed { get; set; } = 1f;
    public float Liq2Spread { get; set; } = 1.5f;
    public float Liq2FocusX { get; set; } = 0.5f;
    public float Liq2FocusY { get; set; } = 0.4f;
    public bool Liq2OnLens { get; set; } = false;
    public float Liq2Depth { get; set; } = 0.12f;
    public int ZoneLiq2 { get; set; } = 2;
    public float[] Liq2Paint { get; set; } = Array.Empty<float>();
    public string[] Liq2Tips { get; set; } = Array.Empty<string>();
    public float Liq2Stick { get; set; } = 0f;
    public float Liq2Around { get; set; } = 0.35f;
    public bool Liq2Picked { get; set; } = false;
    public bool Liq2AtPoint { get; set; } = false;
    public float Liq2Thickness { get; set; } = 0.5f;
    public float Liq2PaintDrips { get; set; } = 0.45f;
    public float Liq2PaintRun { get; set; } = 0.5f;
    public bool Liq2ShowWhere { get; set; } = false;

    public bool EnSky { get; set; } = false;
    public string SkyName { get; set; } = "";
    public float SkyAmount { get; set; } = 1f;
    public float SkyReach { get; set; } = 0.995f;
    public float SkyEdge { get; set; } = 1.5f;
    public float SkyScale { get; set; } = 1f;
    public float SkyOffX { get; set; } = 0f;
    public float SkyOffY { get; set; } = 0f;
    public bool SkyFlip { get; set; } = false;
    public float SkyBright { get; set; } = 1f;
    public float SkyTemp { get; set; } = 0f;
    public float SkyBlur { get; set; } = 0f;
    public float SkyMatch { get; set; } = 0.35f;
    public float SkyWrap { get; set; } = 0.3f;
    public int ZoneSky { get; set; } = 7;

    public bool EnLut { get; set; } = false;
    public string LutName { get; set; } = "";
    public float LutAmount { get; set; } = 1f;
    public int ZoneLut { get; set; } = 7;

    public bool EnCurves { get; set; } = false;
    public float CurvesAmount { get; set; } = 1f;
    public float[] CurveRgb { get; set; } = { 0f, 0f, 1f, 1f };
    public float[] CurveR { get; set; } = { 0f, 0f, 1f, 1f };
    public float[] CurveG { get; set; } = { 0f, 0f, 1f, 1f };
    public float[] CurveB { get; set; } = { 0f, 0f, 1f, 1f };
    public int ZoneCurves { get; set; } = 7;

    public float[] GradMapStops { get; set; } = Array.Empty<float>();
    public string GradMapName { get; set; } = "";

    public bool EnLevels { get; set; } = false;
    public float LvAmount { get; set; } = 1f;
    public float LvInBlack { get; set; } = 0f;
    public float LvInWhite { get; set; } = 1f;
    public float LvGamma { get; set; } = 1f;
    public float LvOutBlack { get; set; } = 0f;
    public float LvOutWhite { get; set; } = 1f;
    public int ZoneLevels { get; set; } = 7;

    public bool EnCdl { get; set; } = false;
    public float CdlAmount { get; set; } = 1f;
    public float CdlSlopeR { get; set; } = 1f;
    public float CdlSlopeG { get; set; } = 1f;
    public float CdlSlopeB { get; set; } = 1f;
    public float CdlOffR { get; set; } = 0f;
    public float CdlOffG { get; set; } = 0f;
    public float CdlOffB { get; set; } = 0f;
    public float CdlPowR { get; set; } = 1f;
    public float CdlPowG { get; set; } = 1f;
    public float CdlPowB { get; set; } = 1f;
    public float CdlSat { get; set; } = 1f;
    public int ZoneCdl { get; set; } = 7;

    public bool EnPal { get; set; } = false;
    public float PalAmount { get; set; } = 1f;
    public float PalPixel { get; set; } = 4f;
    public float PalDither { get; set; } = 0.5f;
    public int PalCount { get; set; } = 0;
    public float[] PalColors { get; set; } = new float[96];
    public string PalName { get; set; } = "";
    public int ZonePal { get; set; } = 7;

    public bool EnFlare { get; set; } = false;
    public float FlareAmount { get; set; } = 0.8f;
    public float FlareX { get; set; } = 0.78f;
    public float FlareY { get; set; } = 0.2f;
    public float FlareSize { get; set; } = 0.35f;
    public float FlareR { get; set; } = 1f;
    public float FlareG { get; set; } = 0.86f;
    public float FlareB { get; set; } = 0.66f;
    public float FlareGhosts { get; set; } = 0.7f;
    public float FlareStar { get; set; } = 0.6f;
    public float FlareRays { get; set; } = 6f;
    public float FlareHalo { get; set; } = 0.5f;
    public int ZoneFlare { get; set; } = 7;

    public bool EnPattern { get; set; } = false;
    public string PatternName { get; set; } = "";
    public float PatternAmount { get; set; } = 0.5f;
    public float PatternScale { get; set; } = 0.35f;
    public int PatternBlend { get; set; } = 4;
    public bool PatternMono { get; set; } = true;
    public float PatternContrast { get; set; } = 1f;
    public int ZonePattern { get; set; } = 7;

    public bool EnGradOver { get; set; } = false;
    public float GradOverAmount { get; set; } = 1f;
    public float[] GradOverStops { get; set; } = { 0f, 0.05f, 0.07f, 0.12f, 1f, 0.05f, 0.07f, 0.12f };
    public float[] GradOverAlpha { get; set; } = { 0f, 0.85f, 1f, 0f };
    public string GradOverName { get; set; } = "Sky darkener";
    public int GradOverType { get; set; } = 0;
    public float GradOverAngle { get; set; } = 90f;
    public float GradOverPos { get; set; } = -0.1f;
    public float GradOverLength { get; set; } = 0.8f;
    public float GradOverCx { get; set; } = 0.5f;
    public float GradOverCy { get; set; } = 0.5f;
    public int GradOverBlend { get; set; } = 1;
    public bool GradOverReverse { get; set; } = false;
    public int ZoneGradOver { get; set; } = 7;

    public bool EnBw { get; set; } = false;
    public float BwAmount { get; set; } = 1f;
    public float BwReds { get; set; } = 0.4f;
    public float BwYellows { get; set; } = 0.6f;
    public float BwGreens { get; set; } = 0.4f;
    public float BwCyans { get; set; } = 0.6f;
    public float BwBlues { get; set; } = 0.2f;
    public float BwMagentas { get; set; } = 0.8f;
    public float BwTint { get; set; } = 0f;
    public float BwTintR { get; set; } = 0.88f;
    public float BwTintG { get; set; } = 0.76f;
    public float BwTintB { get; set; } = 0.58f;
    public int ZoneBw { get; set; } = 7;

    public bool EnPaint1 { get; set; } = false;
    public float[] Paint1Dabs { get; set; } = Array.Empty<float>();
    public string[] Paint1Tips { get; set; } = Array.Empty<string>();
    public float Paint1Opacity { get; set; } = 1f;
    public float Paint1Depth { get; set; } = 0f;
    public float Paint1DepthSoft { get; set; } = 0.01f;
    public int Paint1Blend { get; set; } = 0;
    public float Paint1Glow { get; set; } = 0f;
    public float Paint1GlowSize { get; set; } = 0.5f;
    public bool Paint1InScene { get; set; } = true;
    public float Paint1Soften { get; set; } = 0f;
    public bool EnPaint2 { get; set; } = false;
    public float[] Paint2Dabs { get; set; } = Array.Empty<float>();
    public string[] Paint2Tips { get; set; } = Array.Empty<string>();
    public float Paint2Opacity { get; set; } = 1f;
    public float Paint2Depth { get; set; } = 0f;
    public float Paint2DepthSoft { get; set; } = 0.01f;
    public int Paint2Blend { get; set; } = 0;
    public float Paint2Glow { get; set; } = 0f;
    public float Paint2GlowSize { get; set; } = 0.5f;
    public bool Paint2InScene { get; set; } = true;
    public float Paint2Soften { get; set; } = 0f;

    public int PaintingTarget { get; set; } = 0;
    public int PickingLiqPoint { get; set; } = 0;
    public float PaintBrush { get; set; } = 0.03f;
    public string PaintTipKey { get; set; } = "Round";
    public float PaintR { get; set; } = 0.95f;
    public float PaintG { get; set; } = 0.95f;
    public float PaintB { get; set; } = 1.0f;
    public float PaintFlow { get; set; } = 1f;
    public float PaintSpacing { get; set; } = 1f;

    public bool DepthAutoRange { get; set; } = false;

    public bool DebugShowDepth { get; set; } = false;
    public bool DebugShowGate { get; set; } = false;
    public bool DebugShowClipping { get; set; } = false;
    public bool DebugShowBlur { get; set; } = false;
    public bool DebugShowMask { get; set; } = false;
    public int MaskShowWhich { get; set; } = 1;
    public int PlacingMask { get; set; } = 0;
    public int PlacingText { get; set; } = 0;
    public bool LoadFromBase { get; set; } = false;

    public bool Bypass { get; set; } = false;

    public bool EnColorBalance { get; set; } = true;
    public bool EnTealOrange { get; set; } = true;
    public bool EnSplitTone { get; set; } = true;
    public bool EnBleach { get; set; } = true;
    public bool EnGradMap { get; set; } = true;
    public bool EnGlow { get; set; } = true;
    public bool EnLens { get; set; } = true;
    public bool EnWarp { get; set; } = true;
    public bool EnStylize { get; set; } = true;
    public bool EnFog { get; set; } = true;
    public bool EnSubjectIso { get; set; } = true;
    public bool EnRim { get; set; } = true;
    public bool EnBackdrop { get; set; } = true;
    public bool EnHalo { get; set; } = true;
    public bool EnFrost { get; set; } = true;
    public bool EnBgFill { get; set; } = true;
    public bool EnBgBlur { get; set; } = true;
    public bool EnTiltShift { get; set; } = true;
    public bool EnDof { get; set; } = true;
    public bool EnVhs { get; set; } = true;
    public bool EnUnderwater { get; set; } = true;
    public bool EnGround { get; set; } = true;
    public bool EnHud { get; set; } = true;
    public bool EnElements { get; set; } = true;
    public string[] ElemImages { get; set; } = new[] { "", "", "", "", "", "", "", "" };

    public bool EnText { get; set; } = true;
    public System.Collections.Generic.List<TextMarker> Texts { get; set; } = new();

    public void ApplyCosmicPreset()
    {
        ResetLook();
        EnBackdrop = true;
        BgStyle = 14;
        BgRecolor = 1f; BgRecolorStart = 0.06f;
        BgTopR = 0.02f; BgTopG = 0.03f; BgTopB = 0.12f;
        BgMidR = 0.28f; BgMidG = 0.16f; BgMidB = 0.48f;
        BgBotR = 0.12f; BgBotG = 0.22f; BgBotB = 0.60f;
        BgCol4R = 1.0f; BgCol4G = 0.9f; BgCol4B = 0.72f;
        BgScale = 5f; BgScaleY = 5f; BgFbm = 5f; BgHueVar = 0.55f;
        BgOffX = 0f; BgOffY = 0f; BgSharp = 0f;
        BgWarp = 0;
        BgStars = 0.85f; BgStarDensity = 55f; BgStarSize = 0.22f;
        BgGlow = 0.6f; BgVignette = 0.55f; BgVignetteSize = 0.75f; BgBright = 0.15f;
        BgNebWarp = 0f; BgNebContrast = 0f; BgVoidCore = 0f; BgVoidRing = 0f;
        BgTwist = 0f; BgHaze = 0f; BgSparkle = 0f; BgDisperse = 0f;
        BgRingWidth = 1f; BgRing2 = 0f; BgEmbers = 0f; BgFlow = 0f;
        BgCol5R = 0.25f; BgCol5G = 0.33f; BgCol5B = 0.515f;
        BgCol6R = 0.15f; BgCol6G = 0.19f; BgCol6B = 0.305f; BgEmberSize = 0.3f;
        VhsStatic = 0f; VhsScan = 0f; VhsScanCount = 300f; VhsDropout = 0f;
        VhsRoll = 0f; VhsRollPos = 0.3f; VhsDesat = 0f; VhsVignette = 0f;
        BgReflect = 0f; BgMatDisp = 0f; BgAniso = 0f; BgEnvSharp = 0.5f;
        BgEnvR = 0.6f; BgEnvG = 0.7f; BgEnvB = 1.0f; BgClearcoat = 0f;
        BgCausticAmt = 0f; BgShafts = 0f; BgBubbles = 0f;
        UwTint = 0f; UwTintR = 0.10f; UwTintG = 0.38f; UwTintB = 0.45f;
        UwCaustic = 0f; UwMotes = 0f; UwShafts = 0f; UwFog = 0f;
        GroundShadow = 0f;
        AnimSpeed = 0f;
        HudIntensity = 0f;
    }

    public void ApplyVoidPreset()
    {
        ResetLook();
        EnBackdrop = true;
        BgStyle = 16;
        BgRecolor = 1f; BgRecolorStart = 0.05f;
        BgTopR = 0.020f; BgTopG = 0.012f; BgTopB = 0.047f;
        BgCol5R = 0.102f; BgCol5G = 0.043f; BgCol5B = 0.227f;
        BgMidR = 0.227f; BgMidG = 0.078f; BgMidB = 0.400f;
        BgCol6R = 0.416f; BgCol6G = 0.165f; BgCol6B = 0.620f;
        BgBotR = 0.608f; BgBotG = 0.360f; BgBotB = 0.902f;
        BgCol4R = 0.541f; BgCol4G = 0.420f; BgCol4B = 1.0f;
        BgScale = 3f; BgScaleY = 3f; BgFbm = 6f; BgHueVar = 0.35f;
        BgNebWarp = 0.6f; BgNebContrast = 0.6f;
        BgFlow = 0.2f; BgTwist = 0.35f; BgAngle = 0f;
        BgOffX = 0f; BgOffY = 0f; BgSharp = 0f; BgWarp = 0;
        BgHaze = 0.1f;
        BgStars = 0.25f; BgStarDensity = 55f; BgStarSize = 0.1f; BgSparkle = 0.4f;
        BgEmbers = 0.28f; BgEmberSize = 0.3f;
        BgGlow = 0.4f; BgVignette = 0f;
        BgVoidCore = 0f; BgVoidRing = 0f; BgRing2 = 0f;
        BgRingWidth = 1f; BgDisperse = 0f; BgVignetteSize = 0.6f;
        BgBright = -0.18f;

        Exposure = -0.3f;
        BlackPoint = 0.05f; WhitePoint = 1.4f;
        Contrast = 0.12f; Saturation = -0.14f; Vibrance = 0.05f;
        Lift = 0f; Gamma = 0f; Gain = 0f;
        Vignette = 0.5f;
        EnColorBalance = true; ColorBalance = 0.6f;
        CbShadowR = 0.46f; CbShadowG = 0.48f; CbShadowB = 0.55f;
        CbMidR = 0.49f;  CbMidG = 0.49f;  CbMidB = 0.52f;
        CbHighR = 0.51f; CbHighG = 0.50f; CbHighB = 0.50f;

        EnGlow = true; BloomAmount = 0.05f; BloomThreshold = 0.92f; BloomRadius = 3f;
        Halation = 0f; GodrayAmount = 0f; Orton = 0f; Glamour = 0f; AnamAmount = 0f;
        EnRim = true; RimStrength = 0.4f; RimThreshold = 0.06f; RimWidth = 1f;
        RimR = 0.45f; RimG = 0.32f; RimB = 0.95f;
        SubjectPop = 0.1f;
    }

    public void ApplyHorrorPreset()
    {
        ResetLook();
        EnVhs = true;
        VhsStatic = 0.35f; VhsScan = 0.5f; VhsScanCount = 320f; VhsDropout = 0.4f;
        VhsRoll = 0.5f; VhsRollPos = 0.22f; VhsDesat = 0.7f; VhsVignette = 0.65f;

        EnLens = true; Chroma = 0.45f; Grain = 0.35f; Vignette = 0.4f;
        Prism = 0f; LeakAmt = 0f; WashAmount = 0f; Letterbox = 0f;

        Exposure = -0.05f; Contrast = 0.22f; Saturation = -0.35f; Vibrance = 0f;
        BlackPoint = 0.06f; WhitePoint = 1.05f; Lift = 0f; Gamma = 0f; Gain = 0f;
        EnColorBalance = true; ColorBalance = 0.5f;
        CbShadowR = 0.48f; CbShadowG = 0.53f; CbShadowB = 0.49f;
        CbMidR = 0.5f;   CbMidG = 0.51f;  CbMidB = 0.49f;
        CbHighR = 0.5f;  CbHighG = 0.5f;  CbHighB = 0.5f;

        EnBackdrop = false; BgRecolor = 0f;
        EnGlow = true; BloomAmount = 0f; Halation = 0f; GodrayAmount = 0f; Orton = 0f; Glamour = 0f; AnamAmount = 0f;
        EnRim = false; RimStrength = 0f;
    }

    public void ApplyHellfirePreset()
    {
        ResetLook();
        EnBackdrop = true;
        BgStyle = 14;
        BgRecolor = 1f; BgRecolorStart = 0.05f;
        BgTopR = 0.040f; BgTopG = 0.010f; BgTopB = 0.005f;
        BgCol5R = 0.230f; BgCol5G = 0.030f; BgCol5B = 0.010f;
        BgMidR = 0.550f; BgMidG = 0.100f; BgMidB = 0.010f;
        BgCol6R = 0.910f; BgCol6G = 0.350f; BgCol6B = 0.040f;
        BgBotR = 1.0f;   BgBotG = 0.820f; BgBotB = 0.280f;
        BgCol4R = 1.0f;  BgCol4G = 0.600f; BgCol4B = 0.180f;
        BgScale = 5f; BgScaleY = 5f; BgFbm = 6f; BgHueVar = 0.18f;
        BgNebWarp = 0.9f; BgNebContrast = 0.45f;
        BgFlow = 0.4f; BgTwist = 0.12f; BgAngle = 0f;
        BgOffX = 0f; BgOffY = 0f; BgSharp = 0f; BgWarp = 0;
        BgHaze = 0.35f;
        BgStars = 0f; BgSparkle = 0f;
        BgEmbers = 0.75f; BgEmberSize = 0.24f;
        BgGlow = 1.0f; BgVignette = 0f;
        AnimSpeed = 0.5f;
        BgVoidCore = 0f; BgVoidRing = 0f; BgRing2 = 0f;
        BgBright = 0.05f;
        BgGrain = 0.1f;
        BgNormal = 0f; BgSpecular = 0f; BgMetallic = 0f; BgReflect = 0f;
        BgFresnel = 0f; BgClearcoat = 0f; BgLightInt = 0f;
        BgCausticAmt = 0f; BgShafts = 0f; BgBubbles = 0f;
    }

    public void ApplyAquariumPreset()
    {
        ResetLook();
        EnBackdrop = true;
        BgStyle = 17;
        BgRecolor = 1f; BgRecolorStart = 0.05f;
        BgTopR = 0.02f;  BgTopG = 0.165f; BgTopB = 0.227f;
        BgCol5R = 0.04f; BgCol5G = 0.29f;  BgCol5B = 0.37f;
        BgMidR = 0.082f; BgMidG = 0.478f; BgMidB = 0.588f;
        BgCol6R = 0.231f; BgCol6G = 0.65f; BgCol6B = 0.769f;
        BgBotR = 0.65f;  BgBotG = 0.894f; BgBotB = 0.941f;
        BgCol4R = 0.874f; BgCol4G = 0.968f; BgCol4B = 1.0f;
        BgScale = 4f; BgScaleY = 4f; BgFbm = 5f; BgHueVar = 0f;
        BgNebWarp = 0.5f; BgNebContrast = 0f; BgFlow = 0f; BgTwist = 0f;
        BgOffX = 0f; BgOffY = 0f; BgSharp = 0f; BgWarp = 0; BgAngle = 0f;
        BgHaze = 0f; BgStars = 0f; BgSparkle = 0f; BgEmbers = 0f;
        BgVoidCore = 0f; BgVoidRing = 0f; BgRing2 = 0f; BgVignette = 0f;
        BgGlow = 0.3f; BgBright = 0.05f; BgGrain = 0f;
        BgNormal = 0f; BgSpecular = 0f; BgMetallic = 0f; BgReflect = 0f; BgFresnel = 0f; BgClearcoat = 0f; BgLightInt = 0f;
        BgCausticAmt = 0.6f; BgShafts = 0.5f; BgBubbles = 0.5f; BgEmberSize = 0.35f;
        EnUnderwater = true;
        UwTint = 0.4f; UwTintR = 0.10f; UwTintG = 0.38f; UwTintB = 0.45f;
        UwCaustic = 0.4f; UwMotes = 0.4f; UwShafts = 0.3f; UwFog = 0.4f;
    }

    public void ApplyAuroraPreset()
    {
        ResetLook();
        EnBackdrop = true;
        BgStyle = 18;
        BgRecolor = 1f; BgRecolorStart = 0.05f;
        BgTopR = 0.020f; BgTopG = 0.039f; BgTopB = 0.094f;
        BgCol5R = 0.23f; BgCol5G = 0.94f; BgCol5B = 0.54f;
        BgMidR = 0.208f; BgMidG = 0.878f; BgMidB = 0.816f;
        BgCol6R = 0.478f; BgCol6G = 0.36f; BgCol6B = 0.94f;
        BgBotR = 0.94f;  BgBotG = 0.376f; BgBotB = 0.753f;
        BgCol4R = 0.81f; BgCol4G = 0.91f; BgCol4B = 1.0f;
        BgScale = 6f; BgScaleY = 6f; BgFbm = 5f; BgHueVar = 0.2f;
        BgNebWarp = 0.6f; BgNebContrast = 0f; BgFlow = 0f;
        BgTwist = 0.2f; BgAngle = 0f;
        BgOffX = 0f; BgOffY = 0f; BgSharp = 0f; BgWarp = 0;
        BgHaze = 0f; BgEmbers = 0f;
        BgStars = 0.5f; BgStarDensity = 62f; BgStarSize = 0.11f; BgSparkle = 0.4f;
        BgGlow = 0.6f; BgVignette = 0f;
        BgVoidCore = 0f; BgVoidRing = 0f; BgRing2 = 0f;
        BgBright = 0f;
        BgNormal = 0f; BgSpecular = 0f; BgMetallic = 0f; BgReflect = 0f; BgFresnel = 0f; BgClearcoat = 0f; BgLightInt = 0f;
        BgCausticAmt = 0f; BgShafts = 0f; BgBubbles = 0f;
    }

    public void ApplySynthwavePreset()
    {
        ResetLook();
        EnBackdrop = true;
        BgStyle = 19;
        BgRecolor = 1f; BgRecolorStart = 0.05f;
        BgTopR = 0.10f;  BgTopG = 0.043f; BgTopB = 0.227f;
        BgCol5R = 0.294f; BgCol5G = 0.114f; BgCol5B = 0.549f;
        BgMidR = 0.69f;  BgMidG = 0.165f; BgMidB = 0.62f;
        BgCol6R = 0.94f; BgCol6G = 0.314f; BgCol6B = 0.604f;
        BgBotR = 1.0f;   BgBotG = 0.62f;  BgBotB = 0.353f;
        BgCol4R = 0.208f; BgCol4G = 0.94f; BgCol4B = 0.94f;
        BgScale = 9f; BgScaleY = 8f;
        BgOffX = 0f; BgOffY = 0f;
        BgGlow = 0.7f;
        BgStars = 0.35f; BgStarDensity = 55f; BgStarSize = 0.1f; BgSparkle = 0.3f;
        BgBright = 0f; BgHueVar = 0f; BgSharp = 0f; BgWarp = 0;
        BgNebWarp = 0f; BgNebContrast = 0f; BgFlow = 0f; BgTwist = 0f; BgHaze = 0f; BgEmbers = 0f;
        BgVoidCore = 0f; BgVoidRing = 0f; BgRing2 = 0f; BgVignette = 0f;
        BgNormal = 0f; BgSpecular = 0f; BgMetallic = 0f; BgReflect = 0f; BgFresnel = 0f; BgClearcoat = 0f; BgLightInt = 0f;
        BgCausticAmt = 0f; BgShafts = 0f; BgBubbles = 0f;
    }

    public void ApplyBloodMoonPreset()
    {
        ResetLook();
        EnBackdrop = true;
        BgStyle = 20;
        BgRecolor = 1f; BgRecolorStart = 0.05f;
        BgTopR = 0.04f;  BgTopG = 0.008f; BgTopB = 0.012f;
        BgCol5R = 0.11f; BgCol5G = 0.02f;  BgCol5B = 0.03f;
        BgMidR = 0.227f; BgMidG = 0.039f; BgMidB = 0.055f;
        BgCol6R = 0.369f; BgCol6G = 0.063f; BgCol6B = 0.078f;
        BgBotR = 0.557f; BgBotG = 0.14f;  BgBotB = 0.11f;
        BgCol4R = 0.78f; BgCol4G = 0.27f;  BgCol4B = 0.17f;
        BgScale = 5f; BgScaleY = 12f; BgFbm = 5f;
        BgNebWarp = 0.55f; BgNebContrast = 0.65f; BgTwist = 0.2f;
        BgOffX = 0f; BgOffY = 0f; BgHueVar = 0f; BgSharp = 0f; BgWarp = 0; BgFlow = 0f;
        BgGlow = 0.5f;
        BgStars = 0.25f; BgStarDensity = 42f; BgStarSize = 0.09f; BgSparkle = 0.2f;
        BgBright = -0.05f; BgHaze = 0f; BgEmbers = 0f;
        BgVoidCore = 0f; BgVoidRing = 0f; BgRing2 = 0f; BgVignette = 0f;
        BgNormal = 0f; BgSpecular = 0f; BgMetallic = 0f; BgReflect = 0f; BgFresnel = 0f; BgClearcoat = 0f; BgLightInt = 0f;
        BgCausticAmt = 0f; BgShafts = 0f; BgBubbles = 0f;
    }

    public void ApplyTempeMoonPreset()
    {
        ResetLook();
        EnBackdrop = true;
        BgStyle = 21;
        BgRecolor = 1f; BgRecolorStart = 0.05f;
        BgTopR = 0.02f;  BgTopG = 0.008f; BgTopB = 0.024f;
        BgCol5R = 0.07f; BgCol5G = 0.016f; BgCol5B = 0.047f;
        BgMidR = 0.165f; BgMidG = 0.031f; BgMidB = 0.055f;
        BgCol6R = 0.263f; BgCol6G = 0.039f; BgCol6B = 0.062f;
        BgBotR = 0.078f; BgBotG = 0.024f; BgBotB = 0.039f;
        BgCol4R = 0.77f; BgCol4G = 0.11f;  BgCol4B = 0.11f;
        BgScale = 4f; BgScaleY = 11f; BgFbm = 5f;
        BgNebWarp = 0.5f; BgNebContrast = 0.5f; BgTwist = 0.15f;
        BgOffX = 0f; BgOffY = 0f; BgHueVar = 0f; BgSharp = 0f; BgWarp = 0; BgFlow = 0f;
        BgGlow = 0.6f;
        BgStars = 0.3f; BgStarDensity = 46f; BgStarSize = 0.09f; BgSparkle = 0.25f;
        BgBright = -0.05f; BgHaze = 0.5f; BgEmbers = 0f;
        EnGround = true;
        GroundLevel = 0.82f;
        GroundShadow = 0.6f; GroundRipple = 0.4f;
        GroundTintR = 0.04f; GroundTintG = 0.05f; GroundTintB = 0.09f;
        BgVoidCore = 0f; BgVoidRing = 0f; BgRing2 = 0f; BgVignette = 0f;
        BgNormal = 0f; BgSpecular = 0f; BgMetallic = 0f; BgReflect = 0f; BgFresnel = 0f; BgClearcoat = 0f; BgLightInt = 0f;
        BgCausticAmt = 0f; BgShafts = 0f; BgBubbles = 0f;
    }

    public void ApplyForgePreset()
    {
        ResetLook();
        EnBackdrop = true;
        BgStyle = 22;
        BgRecolor = 1f; BgRecolorStart = 0.05f;
        BgTopR = 0.04f;  BgTopG = 0.027f; BgTopB = 0.02f;
        BgCol5R = 0.11f; BgCol5G = 0.055f; BgCol5B = 0.024f;
        BgMidR = 0.353f; BgMidG = 0.118f; BgMidB = 0.03f;
        BgCol6R = 0.541f; BgCol6G = 0.227f; BgCol6B = 0.055f;
        BgBotR = 0.816f; BgBotG = 0.4f;   BgBotB = 0.11f;
        BgCol4R = 1.0f;  BgCol4G = 0.70f;  BgCol4B = 0.28f;
        BgScale = 5f; BgScaleY = 8f; BgFbm = 5f;
        BgOffX = 0f; BgOffY = -0.05f;
        BgGlow = 0.55f; BgHaze = 0.35f;
        BgNebWarp = 0.5f; BgTwist = 0.2f; BgFlow = 0.3f;
        BgEmbers = 0.55f; BgEmberSize = 0.4f;
        BgStars = 0f; BgSparkle = 0f; BgHueVar = 0f; BgSharp = 0f; BgWarp = 0; BgBright = 0f;
        BgVoidCore = 0f; BgVoidRing = 0f; BgRing2 = 0f; BgVignette = 0f;
        BgNormal = 0f; BgSpecular = 0f; BgMetallic = 0f; BgReflect = 0f; BgFresnel = 0f; BgClearcoat = 0f; BgLightInt = 0f;
        BgCausticAmt = 0f; BgShafts = 0f; BgBubbles = 0f;
        EnGround = true;
        GroundLevel = 0.74f;
        GroundShadow = 0.4f;
        GroundTintR = 0.09f; GroundTintG = 0.05f; GroundTintB = 0.03f;
    }

    public void ApplyArtisanPreset()
    {
        ResetLook();
        EnBackdrop = true;
        BgStyle = 23;
        BgRecolor = 1f; BgRecolorStart = 0.05f;
        BgTopR = 0.078f; BgTopG = 0.094f; BgTopB = 0.227f;
        BgCol5R = 0.165f; BgCol5G = 0.20f;  BgCol5B = 0.345f;
        BgMidR = 0.29f;  BgMidG = 0.333f; BgMidB = 0.47f;
        BgCol6R = 0.60f;  BgCol6G = 0.52f;  BgCol6B = 0.52f;
        BgBotR = 0.847f; BgBotG = 0.706f; BgBotB = 0.541f;
        BgCol4R = 0.94f; BgCol4G = 0.85f;  BgCol4B = 0.70f;
        BgScale = 4f; BgFbm = 4f;
        BgOffX = 0f; BgOffY = 0f;
        BgGlow = 0.5f; BgTwist = 0.1f; BgFlow = 0.15f;
        BgStars = 0f; BgSparkle = 0f; BgEmbers = 0f; BgHaze = 0f; BgHueVar = 0f; BgSharp = 0f; BgWarp = 0; BgBright = 0f;
        BgNebWarp = 0f; BgNebContrast = 0f; BgVoidCore = 0f; BgVoidRing = 0f; BgRing2 = 0f; BgVignette = 0f;
        BgNormal = 0f; BgSpecular = 0f; BgMetallic = 0f; BgReflect = 0f; BgFresnel = 0f; BgClearcoat = 0f; BgLightInt = 0f;
        BgCausticAmt = 0f; BgShafts = 0f; BgBubbles = 0f;
        EnGround = true;
        GroundLevel = 0.82f; GroundShadow = 0.35f;
        GroundTintR = 0.06f; GroundTintG = 0.06f; GroundTintB = 0.07f;
    }

    public void ApplySunsetPreset()
    {
        ResetLook();
        EnBackdrop = true;
        BgStyle = 24;
        BgRecolor = 1f; BgRecolorStart = 0.05f;
        BgTopR = 0.14f;  BgTopG = 0.106f; BgTopB = 0.306f;
        BgCol5R = 0.29f; BgCol5G = 0.165f; BgCol5B = 0.43f;
        BgMidR = 0.60f;  BgMidG = 0.227f; BgMidB = 0.44f;
        BgCol6R = 0.878f; BgCol6G = 0.416f; BgCol6B = 0.282f;
        BgBotR = 0.969f; BgBotG = 0.784f; BgBotB = 0.353f;
        BgCol4R = 1.0f;  BgCol4G = 0.80f;  BgCol4B = 0.45f;
        BgScaleY = 8f; BgScale = 5f; BgFbm = 4f;
        BgOffX = 0f; BgOffY = 0f;
        BgGlow = 0.6f; BgTwist = 0.1f; BgFlow = 0.2f;
        BgNebWarp = 0.4f; BgNebContrast = 0.4f;
        BgStars = 0f; BgSparkle = 0f; BgEmbers = 0f; BgHaze = 0f; BgHueVar = 0f; BgSharp = 0f; BgWarp = 0; BgBright = 0f;
        BgVoidCore = 0f; BgVoidRing = 0f; BgRing2 = 0f; BgVignette = 0f;
        BgNormal = 0f; BgSpecular = 0f; BgMetallic = 0f; BgReflect = 0f; BgFresnel = 0f; BgClearcoat = 0f; BgLightInt = 0f;
        BgCausticAmt = 0f; BgShafts = 0f; BgBubbles = 0f;
        EnGround = true;
        GroundLevel = 0.85f; GroundShadow = 0.4f;
        GroundTintR = 0.08f; GroundTintG = 0.05f; GroundTintB = 0.04f;
    }

    public void ApplySinEaterPreset()
    {
        ResetLook();
        EnBackdrop = true;
        BgStyle = 25;
        BgRecolor = 1f; BgRecolorStart = 0.05f;
        BgTopR = 0.024f; BgTopG = 0.039f; BgTopB = 0.071f;
        BgCol5R = 0.047f; BgCol5G = 0.086f; BgCol5B = 0.133f;
        BgMidR = 0.078f; BgMidG = 0.141f; BgMidB = 0.188f;
        BgCol6R = 0.118f; BgCol6G = 0.188f; BgCol6B = 0.220f;
        BgBotR = 0.149f; BgBotG = 0.227f; BgBotB = 0.251f;
        BgCol4R = 0.776f; BgCol4G = 0.863f; BgCol4B = 0.910f;
        BgScale = 5f; BgScaleY = 6f; BgFbm = 5f;
        BgOffX = 0.28f; BgOffY = -0.18f;
        BgGlow = 0.3f;
        BgNebContrast = 0.3f; BgNebWarp = 0.5f;
        BgHaze = 0.5f;
        BgEmbers = 0.4f; BgEmberSize = 0.35f; BgFlow = 0.2f; BgTwist = 0.1f;
        BgGrain = 0.2f;
        BgDisperse = 0.4f; BgSparkle = 0.4f;
        BgStars = 0f; BgHueVar = 0f; BgSharp = 0f; BgWarp = 0; BgBright = 0f;
        BgVoidCore = 0f; BgVoidRing = 0f; BgRing2 = 0f; BgVignette = 0f;
        BgNormal = 0f; BgSpecular = 0f; BgMetallic = 0f; BgReflect = 0f; BgFresnel = 0f; BgClearcoat = 0f; BgLightInt = 0f;
        BgCausticAmt = 0f; BgShafts = 0f; BgBubbles = 0f;
        EnGround = true;
        GroundLevel = 0.85f; GroundShadow = 0.3f;
        GroundTintR = 0.05f; GroundTintG = 0.06f; GroundTintB = 0.08f;
    }

    public void ApplyMagitekHudPreset()
    {
        ResetLook();
        EnBackdrop = false; BgStyle = 0; BgRecolor = 0f;
        EnHud = true;
        HudIntensity = 1f;
        HudR = 0.95f; HudG = 0.24f; HudB = 0.16f;
        HudFrame = 0f; HudReticle = 0f; HudRadar = 0f;
        HudHex = 0.5f; HudScanline = 0.5f; HudFlicker = 0.3f; HudChroma = 0.6f; HudScale = 0.5f;
        EnElements = true;
        SetElem(0, 10, 0f, 0f, 0.05f, 0.0025f, 0.95f, 0.24f, 0.16f, 1.1f);
        SetElem(1, 7, 0f, 0f, 0.085f, 0.0025f, 0.95f, 0.30f, 0.18f, 0.9f, spin: 0.4f, sides: 9f);
        SetElem(2, 3, 0f, 0f, 0.12f, 0.002f, 0.80f, 0.25f, 0.18f, 0.55f, spin: -0.15f, sides: 6f);
        SetElem(3, 9, 0f, 0f, 0.45f, 0.0025f, 0.95f, 0.24f, 0.16f, 0.9f, h: 0.45f);
        SetElem(4, 12, 0f, -0.40f, 0.36f, 0.0022f, 0.95f, 0.24f, 0.16f, 0.85f, h: 0.05f);
        SetElem(5, 13, -0.42f, -0.34f, 0.07f, 0.0022f, 0.95f, 0.24f, 0.16f, 0.8f);
        SetElem(6, 11, -0.40f, 0.34f, 0.09f, 0.0022f, 0.95f, 0.30f, 0.18f, 0.85f);
        Saturation = 0.9f; Contrast = 1.08f; Vignette = 0.25f;
        AnimSpeed = 0f;
    }

    public void ApplyGposeViewfinderPreset()
    {
        ResetLook();
        EnBackdrop = false; BgStyle = 0; BgRecolor = 0f;
        EnHud = false;
        EnElements = true;
        float wr = 0.96f, wg = 0.96f, wb = 0.94f;
        SetElem(0, 9, 0f, 0f, 0.46f, 0.0018f, wr, wg, wb, 0.85f, h: 0.46f);
        SetElem(1, 8, 0f, -0.1667f, 0.95f, 0.0011f, wr, wg, wb, 0.35f);
        SetElem(2, 8, 0f, 0.1667f, 0.95f, 0.0011f, wr, wg, wb, 0.35f);
        SetElem(3, 8, -0.1667f, 0f, 0.55f, 0.0011f, wr, wg, wb, 0.35f, rot: 1.5708f);
        SetElem(4, 8, 0.1667f, 0f, 0.55f, 0.0011f, wr, wg, wb, 0.35f, rot: 1.5708f);
        SetElem(5, 2, -0.43f, -0.42f, 0.008f, 0f, 0.95f, 0.20f, 0.15f, 1f);
        SetElem(6, 13, -0.44f, 0.38f, 0.06f, 0.0022f, 1.0f, 0.72f, 0.28f, 0.7f);
        Vignette = 0.12f;
    }

    public void ApplyAoeTelegraphPreset()
    {
        ResetLook();
        EnBackdrop = false; BgStyle = 0; BgRecolor = 0f;
        EnHud = false;
        EnElements = true;
        SetElem(0, 14, 0f, 0.12f, 0.34f, 0.004f, 1.0f, 0.42f, 0.14f, 1.1f, front: false, h: 0.5f);
        Vignette = 0.1f;
    }

    public void ApplyAetherbloomPreset()
    {
        ResetLook();
        EnBackdrop = false; BgRecolor = 0f; BgStyle = 0; BgBStyle = 0;
        EnBgFill = false; BgFill = 0f;
        EnForegroundOn = false;
        EnEdge = false;
        EnShadow = false; EnGround = false; EnHalo = false;
        EnGobo = false; EnSpot = false; EnParticles = false;
        EnFrost = false; EnVhs = false; EnUnderwater = false; EnHud = false; EnWet = false;
        EnStylize = false; EnWarp = false; EnFog = false; FogStrength = 0f;

        EnSubjectIso = false; BgPushStrength = 0f;
        EnBgBlur = false; BgBlur = 0f;
        EnDof = false; EnTiltShift = false; TiltAmt = 0f;

        EnGlow = true;
        BloomAmount = 0.85f; BloomThreshold = 0.50f; BloomRadius = 5f;
        Halation = 0.28f; HalationR = 1.0f; HalationG = 0.86f; HalationB = 0.80f;
        Orton = 0.10f; SoftBlurRadius = 4f;
        AnamAmount = 0.26f; AnamThreshold = 0.60f; AnamLength = 14f;
        AnamR = 0.70f; AnamG = 0.85f; AnamB = 1.00f;
        GodrayAmount = 0f;

        EnLens = true;
        FilmRolloff = 0.65f; FilmSat = 0.08f; FilmToe = 0.16f;
        LensVig = 0.26f; LensCornerSoft = 0.14f;
        Vignette = 0.16f; Grain = 0.07f; Chroma = 0.07f; ChromaRadial = 0.90f;
        Sharpen = 0.12f; Clarity = 0.14f;
        Letterbox = 0f; Prism = 0f; LeakAmt = 0f; WashAmount = 0f;

        EnRim = true; RimStrength = 0.08f; RimWidth = 2f; SubjectPop = 0.12f; RimSplit = 0f;
        RimR = 1.0f; RimG = 0.95f; RimB = 0.90f;
        EnSkin = true; SkinWarmth = 0.34f; SkinFlush = 0.14f;
        EnBeauty = true; BeautyAmount = 0.16f; BeautyRadius = 0.90f; BeautyGlow = 0.30f;
        EnBacklight = false; BacklightAmount = 0f;

        EnTealOrange = false; TealOrange = 0f;
        EnColorBalance = false; ColorBalance = 0f;
        EnSplitTone = true; StAmount = 0.14f; StBalance = 0.5f;
        StShadowR = 0.42f; StShadowG = 0.46f; StShadowB = 0.56f;
        StHighR = 0.54f; StHighG = 0.52f; StHighB = 0.48f;
        EnBleach = false; EnGradMap = false;

        Exposure = 0f; Contrast = 0.13f; Saturation = 0.05f; Vibrance = 0.26f;
        Temperature = 0.01f; Tint = 0f;
        Lift = 0.020f; Gamma = 0.010f; Gain = -0.02f;
        BlackPoint = 0.010f; WhitePoint = 1.06f;

        AnimSpeed = 0f;
    }

    public void ApplyTempestPreset()
    {
        ResetLook();
        BgStyle = 27; BgFbm = 4f; BgScale = 5f; BgScaleY = 5f; BgSharp = 0f;
        UnivBase = 0; UnivNoise = 5; UnivBlend = 5; UnivNoiseAmt = 0.35f; UnivNoiseScale = 0.30f;
        UnivWarp = 0.55f; UnivDetail = 0.5f; UnivParticle = 0; UnivOrb = 0; UnivGround = 0; UnivHorizon = 0f;
        UnivPattern = 27; UnivPatBlend = 1; UnivPatStrength = 0.70f;
        BgFlow = 0.55f; BgAngle = 0.30f;
        BgTopR = 0.06f; BgTopG = 0.16f; BgTopB = 0.10f;
        BgCol5R = 0.16f; BgCol5G = 0.46f; BgCol5B = 0.26f;
        BgMidR = 0.34f; BgMidG = 0.78f; BgMidB = 0.44f;
        BgCol6R = 0.62f; BgCol6G = 0.95f; BgCol6B = 0.70f;
        BgBotR = 0.88f; BgBotG = 1.00f; BgBotB = 0.92f;
        BgCol4R = 0.55f; BgCol4G = 0.95f; BgCol4B = 0.65f;
        BgHaze = 0.10f; BgGlow = 0.12f; BgNebContrast = 0f;
        CopyFgFromScratch(this, 0);

        UnivPattern = 0; UnivPatStrength = 0f;
        UnivNoise = 4; UnivNoiseAmt = 0.55f; UnivNoiseScale = 0.60f;
        UnivBase = 0; UnivWarp = 0.35f; BgFlow = 0.85f; BgAngle = 0.34f;
        BgTopR = 0.44f; BgTopG = 0.48f; BgTopB = 0.56f;
        BgCol5R = 0.30f; BgCol5G = 0.33f; BgCol5B = 0.40f;
        BgMidR = 0.18f; BgMidG = 0.20f; BgMidB = 0.26f;
        BgCol6R = 0.09f; BgCol6G = 0.10f; BgCol6B = 0.14f;
        BgBotR = 0.04f; BgBotG = 0.05f; BgBotB = 0.07f;
        CopyFgFromScratch(this, 1);
        SetFgBActive(true);

        EnForegroundOn = true; FgPlaceMode = 0; FgPlaceSize = 0.34f; FgPlaceSoft = 0.40f;
        FgOpacity = 0.30f; FgBlendMode = 2; FgDepthGate = 2;
        FgSeamMix = 5; FgSeamMixLevel = 0.38f;
        FgSeamMode = 3; FgSeamFeather = 0.26f; FgSeamMatch = 0.25f;

        EnBackdrop = true; BgRecolor = 1f; BgRecolorStart = 0.06f; BgRecolorFeather = 0.02f;
        UnivBase = 1; UnivNoise = 5; UnivBlend = 5; UnivNoiseAmt = 0.55f; UnivNoiseScale = 0.20f;
        UnivWarp = 0.85f; UnivDetail = 0.55f;
        UnivPattern = 0; UnivPatStrength = 0f;
        UnivParticle = 0; UnivHorizon = 0f; UnivGround = 0;
        BgScale = 2f; BgScaleY = 2f; BgFbm = 6f; BgFlow = 0.40f; BgTwist = 0.18f; BgNebContrast = 0.30f;
        BgTopR = 0.26f; BgTopG = 0.29f; BgTopB = 0.36f;
        BgCol5R = 0.15f; BgCol5G = 0.17f; BgCol5B = 0.23f;
        BgMidR = 0.085f; BgMidG = 0.095f; BgMidB = 0.135f;
        BgCol6R = 0.045f; BgCol6G = 0.050f; BgCol6B = 0.078f;
        BgBotR = 0.020f; BgBotG = 0.023f; BgBotB = 0.036f;
        BgCol4R = 0.72f; BgCol4G = 0.80f; BgCol4B = 0.95f;
        BgHaze = 0.16f; BgGlow = 0.12f; BgHueVar = 0.08f;
        BgVignette = 0.32f; BgVignetteSize = 0.84f; BgBright = -0.02f;
        BgKeepVfx = 0.85f;
        BgStars = 0f; BgEmbers = 0f;

        BgBStyle = 27; BgBUnivBase = 0; BgBUnivNoise = 0; BgBUnivBlend = 5;
        BgBUnivNoiseAmt = 0f; BgBUnivNoiseScale = 0.3f;
        BgBUnivPattern = 28; BgBUnivPatBlend = 1; BgBUnivPatStrength = 1.0f;
        BgBScale = 3f; BgBScaleY = 12f; BgBFbm = 4f; BgBOffX = 0f; BgBOffY = 0f;
        BgBTopR = 0.05f; BgBTopG = 0.02f; BgBTopB = 0.10f;
        BgBCol5R = 0.26f; BgBCol5G = 0.10f; BgBCol5B = 0.52f;
        BgBMidR = 0.52f; BgBMidG = 0.28f; BgBMidB = 0.90f;
        BgBCol6R = 0.78f; BgBCol6G = 0.62f; BgBCol6B = 1.00f;
        BgBBotR = 1.00f; BgBBotG = 0.96f; BgBBotB = 1.00f;
        BgBHaze = 0f; BgBGlow = 0.30f;
        BlendMix = 3; BlendMixLevel = 0.5f;
        BlendMode = 3; BlendFeather = 0.14f; BlendMatch = 0f;
        BlendNoiseAmt = 0f;

        PatColOverride = true; PatColMode = 5; PatMat = 0;

        EnEdge = true; EdgeErode = 0.5f; EdgeDespill = 0.6f; EdgeWrap = 0.34f; EdgeWrapWidth = 0.30f;
        EnBgBlur = true; BgBlur = 0.32f; BgBlurStart = 0.13f; SoftBlurRadius = 3.2f;
        EnShadow = true; ShadowAmount = 0.46f; ShadowSpread = 0.34f; ShadowSoftness = 0.66f;
        ShadowContact = 0.34f; ShadowOffsetX = 0.10f; ShadowOffsetY = -0.10f;
        ShadowR = 0.10f; ShadowG = 0.11f; ShadowB = 0.16f; ShadowDepth = 0.10f;
        EnRim = true; RimStrength = 0.16f; SubjectPop = 0.10f; RimSplit = 0f;
        RimR = 0.78f; RimG = 0.86f; RimB = 1.00f;
        EnBacklight = false; BacklightAmount = 0f;
        EnSkin = true; SkinWarmth = 0.24f; SkinFlush = 0.10f;
        EnBeauty = true; BeautyAmount = 0.16f; BeautyRadius = 0.9f; BeautyGlow = 0.26f;
        EnGlow = true; BloomAmount = 0.55f; BloomThreshold = 0.60f; BloomRadius = 5f;
        Halation = 0.14f; HalationR = 0.74f; HalationG = 0.82f; HalationB = 1.0f; Orton = 0.08f;
        EnFog = true; FogStrength = 0.14f; FogStart = 0.34f;
        FogColorR = 0.30f; FogColorG = 0.34f; FogColorB = 0.44f;
        EnSplitTone = true; StAmount = 0.24f; StBalance = 0.5f;
        StShadowR = 0.36f; StShadowG = 0.42f; StShadowB = 0.56f;
        StHighR = 0.54f; StHighG = 0.54f; StHighB = 0.52f;
        Exposure = -0.02f; Contrast = 0.16f; Saturation = -0.06f; Vibrance = 0.16f;
        Temperature = -0.04f; Tint = 0f;
        Lift = 0.022f; Gamma = 0f; Gain = -0.02f;
        BlackPoint = 0.010f; WhitePoint = 1.04f;
        EnLens = true; FilmRolloff = 0.60f; FilmSat = 0.45f; FilmToe = 0.22f;
        LensVig = 0.30f; LensCornerSoft = 0.18f;
        Vignette = 0.16f; Grain = 0.12f; Chroma = 0.06f; ChromaRadial = 0.85f;
        AnimSpeed = 0f;
    }

    public void ApplyHoarfrostPreset()
    {
        ResetLook();
        BgStyle = 27; BgFbm = 4f; BgScale = 5f; BgScaleY = 5f; BgSharp = 0f;
        UnivBase = 1; UnivNoise = 1; UnivBlend = 5; UnivNoiseAmt = 0.30f; UnivNoiseScale = 0.5f;
        UnivWarp = 0.35f; UnivDetail = 0.5f; UnivParticle = 0; UnivOrb = 0; UnivGround = 0; UnivHorizon = 0f;
        UnivPattern = 25; UnivPatBlend = 1; UnivPatStrength = 0.85f;
        BgTopR = 0.88f; BgTopG = 0.95f; BgTopB = 1.00f;
        BgCol5R = 0.62f; BgCol5G = 0.78f; BgCol5B = 0.92f;
        BgMidR = 0.34f; BgMidG = 0.50f; BgMidB = 0.68f;
        BgCol6R = 0.16f; BgCol6G = 0.26f; BgCol6B = 0.42f;
        BgBotR = 0.06f; BgBotG = 0.11f; BgBotB = 0.20f;
        BgCol4R = 0.80f; BgCol4G = 0.92f; BgCol4B = 1.00f;
        BgHaze = 0.10f; BgGlow = 0.18f; BgHueVar = 0.06f; BgNebContrast = 0f;
        CopyFgFromScratch(this, 0);

        UnivPattern = 0; UnivPatStrength = 0f;
        UnivNoise = 6; UnivNoiseAmt = 0.55f; UnivNoiseScale = 0.22f;
        UnivBase = 1; UnivWarp = 0.5f;
        BgTopR = 0.72f; BgTopG = 0.84f; BgTopB = 0.95f;
        BgCol5R = 0.50f; BgCol5G = 0.65f; BgCol5B = 0.82f;
        BgMidR = 0.30f; BgMidG = 0.42f; BgMidB = 0.60f;
        BgCol6R = 0.16f; BgCol6G = 0.24f; BgCol6B = 0.38f;
        BgBotR = 0.08f; BgBotG = 0.12f; BgBotB = 0.22f;
        CopyFgFromScratch(this, 1);
        SetFgBActive(true);

        EnForegroundOn = true; FgPlaceMode = 0; FgPlaceSize = 0.40f; FgPlaceSoft = 0.34f;
        FgOpacity = 0.62f; FgBlendMode = 2; FgDepthGate = 0;
        FgSeamMix = 1; FgSeamMixLevel = 0.42f;
        FgSeamMode = 3; FgSeamFeather = 0.20f; FgSeamMatch = 0.30f;

        EnBackdrop = true; BgRecolor = 1f; BgRecolorStart = 0.06f; BgRecolorFeather = 0.02f;
        UnivBase = 0; UnivNoise = 1; UnivBlend = 5; UnivNoiseAmt = 0.34f; UnivNoiseScale = 0.30f;
        UnivWarp = 0.40f; UnivDetail = 0.45f;
        UnivPattern = 0; UnivPatStrength = 0f;
        UnivParticle = 2; UnivHorizon = 0.62f; UnivGround = 1;
        BgScale = 3f; BgScaleY = 3f; BgFbm = 5f;
        BgTopR = 0.80f; BgTopG = 0.88f; BgTopB = 0.97f;
        BgCol5R = 0.62f; BgCol5G = 0.74f; BgCol5B = 0.90f;
        BgMidR = 0.44f; BgMidG = 0.58f; BgMidB = 0.78f;
        BgCol6R = 0.28f; BgCol6G = 0.40f; BgCol6B = 0.60f;
        BgBotR = 0.66f; BgBotG = 0.74f; BgBotB = 0.84f;
        BgCol4R = 0.86f; BgCol4G = 0.94f; BgCol4B = 1.00f;
        BgHaze = 0.28f; BgGlow = 0.14f; BgHueVar = 0.10f;
        BgVignette = 0.22f; BgVignetteSize = 0.9f; BgBright = 0.04f;
        BgKeepVfx = 0.85f;
        BgStars = 0f; BgEmbers = 0f;

        BgBStyle = 27; BgBUnivBase = 1; BgBUnivNoise = 1; BgBUnivBlend = 5;
        BgBUnivNoiseAmt = 0.25f; BgBUnivNoiseScale = 0.45f;
        BgBUnivPattern = 25; BgBUnivPatBlend = 1; BgBUnivPatStrength = 0.80f;
        BgBScale = 6f; BgBFbm = 4f; BgBOffX = 0f; BgBOffY = 0.10f;
        BgBTopR = 0.92f; BgBTopG = 0.97f; BgBTopB = 1.00f;
        BgBCol5R = 0.66f; BgBCol5G = 0.80f; BgBCol5B = 0.94f;
        BgBMidR = 0.34f; BgBMidG = 0.48f; BgBMidB = 0.68f;
        BgBCol6R = 0.14f; BgBCol6G = 0.22f; BgBCol6B = 0.38f;
        BgBBotR = 0.05f; BgBBotG = 0.09f; BgBBotB = 0.18f;
        BgBHaze = 0.10f; BgBGlow = 0.16f;
        BlendMix = 1; BlendMixLevel = 0.40f;
        BlendMode = 3; BlendFeather = 0.18f; BlendMatch = 0.35f;
        BlendNoiseAmt = 0.10f; BlendNoiseScale = 2.0f;

        PatColOverride = true; PatColMode = 4;
        PatColR = 0.10f; PatColG = 0.18f; PatColB = 0.30f;
        PatCol2R = 0.30f; PatCol2G = 0.48f; PatCol2B = 0.68f;
        PatCol3R = 0.56f; PatCol3G = 0.76f; PatCol3B = 0.92f;
        PatCol4R = 0.80f; PatCol4G = 0.92f; PatCol4B = 1.00f;
        PatCol5R = 1.00f; PatCol5G = 1.00f; PatCol5B = 1.00f;
        PatMat = 0;

        EnEdge = true; EdgeErode = 0.5f; EdgeDespill = 0.55f; EdgeWrap = 0.30f; EdgeWrapWidth = 0.30f;
        EnBgBlur = true; BgBlur = 0.34f; BgBlurStart = 0.13f; SoftBlurRadius = 3.2f;
        EnShadow = true; ShadowAmount = 0.40f; ShadowSpread = 0.34f; ShadowSoftness = 0.68f;
        ShadowContact = 0.32f; ShadowOffsetX = 0.10f; ShadowOffsetY = -0.09f;
        ShadowR = 0.42f; ShadowG = 0.50f; ShadowB = 0.62f; ShadowDepth = 0.10f;
        EnRim = true; RimStrength = 0.10f; SubjectPop = 0.08f; RimSplit = 0f;
        RimR = 0.82f; RimG = 0.92f; RimB = 1.00f;
        EnBacklight = false; BacklightAmount = 0f;
        EnSkin = true; SkinWarmth = 0.26f; SkinFlush = 0.10f;
        EnBeauty = true; BeautyAmount = 0.18f; BeautyRadius = 0.9f; BeautyGlow = 0.28f;
        EnGlow = true; BloomAmount = 0.22f; BloomThreshold = 0.78f;
        Halation = 0.08f; HalationR = 0.86f; HalationG = 0.94f; HalationB = 1.0f; Orton = 0.08f;
        EnFog = true; FogStrength = 0.16f; FogStart = 0.34f;
        FogColorR = 0.72f; FogColorG = 0.82f; FogColorB = 0.92f;
        EnSplitTone = true; StAmount = 0.22f; StBalance = 0.5f;
        StShadowR = 0.40f; StShadowG = 0.48f; StShadowB = 0.60f;
        StHighR = 0.56f; StHighG = 0.55f; StHighB = 0.52f;
        Exposure = 0.05f; Contrast = 0.07f; Saturation = -0.04f; Vibrance = 0.14f;
        Temperature = -0.05f; Tint = 0.01f;
        Lift = 0.030f; Gamma = 0.020f; Gain = -0.015f;
        BlackPoint = 0.006f; WhitePoint = 1.06f;
        EnLens = true; FilmRolloff = 0.55f; FilmSat = 0.40f; FilmToe = 0.20f;
        LensVig = 0.22f; LensCornerSoft = 0.14f;
        Vignette = 0.10f; Grain = 0.08f; Chroma = 0.05f; ChromaRadial = 0.85f;
        AnimSpeed = 0f;
    }

    public void ApplyEmberfallPreset()
    {
        ResetLook();
        BgStyle = 27; BgFbm = 5f; BgScale = 4f; BgScaleY = 4f; BgSharp = 0f;
        UnivBase = 0; UnivNoise = 4; UnivBlend = 5; UnivNoiseAmt = 0.40f; UnivNoiseScale = 0.35f;
        UnivWarp = 0.45f; UnivDetail = 0.55f; UnivParticle = 0; UnivOrb = 0; UnivGround = 0; UnivHorizon = 0f;
        UnivPattern = 26; UnivPatBlend = 1; UnivPatStrength = 0.95f;
        BgTopR = 0.20f; BgTopG = 0.05f; BgTopB = 0.01f;
        BgCol5R = 0.45f; BgCol5G = 0.10f; BgCol5B = 0.02f;
        BgMidR = 0.16f; BgMidG = 0.04f; BgMidB = 0.02f;
        BgCol6R = 0.07f; BgCol6G = 0.02f; BgCol6B = 0.01f;
        BgBotR = 0.02f; BgBotG = 0.01f; BgBotB = 0.01f;
        BgCol4R = 1.00f; BgCol4G = 0.62f; BgCol4B = 0.20f;
        BgHaze = 0.08f; BgGlow = 0.30f; BgFlow = 0.35f; BgNebContrast = 0.20f;
        CopyFgFromScratch(this, 0);

        UnivPattern = 0; UnivPatStrength = 0f;
        UnivNoise = 5; UnivNoiseAmt = 0.60f; UnivNoiseScale = 0.18f;
        UnivBase = 0; UnivWarp = 0.75f; UnivDetail = 0.4f; BgFlow = 0.45f;
        BgTopR = 0.30f; BgTopG = 0.26f; BgTopB = 0.24f;
        BgCol5R = 0.20f; BgCol5G = 0.17f; BgCol5B = 0.16f;
        BgMidR = 0.12f; BgMidG = 0.10f; BgMidB = 0.09f;
        BgCol6R = 0.06f; BgCol6G = 0.05f; BgCol6B = 0.05f;
        BgBotR = 0.02f; BgBotG = 0.02f; BgBotB = 0.02f;
        CopyFgFromScratch(this, 1);
        SetFgBActive(true);

        EnForegroundOn = true; FgPlaceMode = 3; FgPlaceSize = 0.46f; FgPlaceSoft = 0.40f;
        FgOpacity = 0.80f; FgBlendMode = 1; FgDepthGate = 0;
        FgSeamMix = 5; FgSeamMixLevel = 0.55f;
        FgSeamMode = 3; FgSeamFeather = 0.24f; FgSeamMatch = 0.20f;

        EnBackdrop = true; BgRecolor = 1f; BgRecolorStart = 0.06f; BgRecolorFeather = 0.02f;
        UnivBase = 1; UnivNoise = 4; UnivBlend = 5; UnivNoiseAmt = 0.40f; UnivNoiseScale = 0.28f;
        UnivWarp = 0.55f; UnivDetail = 0.5f;
        UnivPattern = 0; UnivPatStrength = 0f;
        UnivParticle = 3; UnivHorizon = 0f; UnivGround = 0;
        BgScale = 3f; BgScaleY = 3f; BgFbm = 5f; BgFlow = 0.30f; BgNebContrast = 0.25f;
        BgTopR = 0.42f; BgTopG = 0.13f; BgTopB = 0.03f;
        BgCol5R = 0.26f; BgCol5G = 0.07f; BgCol5B = 0.02f;
        BgMidR = 0.14f; BgMidG = 0.04f; BgMidB = 0.02f;
        BgCol6R = 0.07f; BgCol6G = 0.02f; BgCol6B = 0.015f;
        BgBotR = 0.025f; BgBotG = 0.012f; BgBotB = 0.010f;
        BgCol4R = 1.00f; BgCol4G = 0.58f; BgCol4B = 0.18f;
        BgHaze = 0.20f; BgGlow = 0.26f; BgHueVar = 0.12f;
        BgVignette = 0.34f; BgVignetteSize = 0.82f; BgBright = 0f;
        BgKeepVfx = 0.85f;
        BgEmbers = 0.30f; BgEmberSize = 0.45f; BgStars = 0f;

        BgBStyle = 27; BgBUnivBase = 0; BgBUnivNoise = 4; BgBUnivBlend = 5;
        BgBUnivNoiseAmt = 0.42f; BgBUnivNoiseScale = 0.30f;
        BgBUnivPattern = 26; BgBUnivPatBlend = 1; BgBUnivPatStrength = 0.90f;
        BgBScale = 4f; BgBFbm = 5f; BgBOffX = 0f; BgBOffY = 0f; BgBNebContrast = 0.22f;
        BgBTopR = 0.55f; BgBTopG = 0.16f; BgBTopB = 0.03f;
        BgBCol5R = 0.34f; BgBCol5G = 0.09f; BgBCol5B = 0.02f;
        BgBMidR = 0.16f; BgBMidG = 0.04f; BgBMidB = 0.015f;
        BgBCol6R = 0.06f; BgBCol6G = 0.02f; BgBCol6B = 0.01f;
        BgBBotR = 0.015f; BgBBotG = 0.008f; BgBBotB = 0.006f;
        BgBHaze = 0.10f; BgBGlow = 0.28f;
        BlendMix = 1; BlendMixLevel = 0.34f;
        BlendMode = 3; BlendFeather = 0.20f; BlendMatch = 0.25f;
        BlendNoiseAmt = 0.12f; BlendNoiseScale = 2.4f;

        PatColOverride = true; PatColMode = 4;
        PatColR = 0.14f; PatColG = 0.02f; PatColB = 0.02f;
        PatCol2R = 0.74f; PatCol2G = 0.11f; PatCol2B = 0.02f;
        PatCol3R = 0.98f; PatCol3G = 0.42f; PatCol3B = 0.05f;
        PatCol4R = 1.00f; PatCol4G = 0.80f; PatCol4B = 0.24f;
        PatCol5R = 1.00f; PatCol5G = 0.97f; PatCol5B = 0.88f;
        PatMat = 0;

        EnEdge = true; EdgeErode = 0.5f; EdgeDespill = 0.6f; EdgeWrap = 0.38f; EdgeWrapWidth = 0.32f;
        EnBgBlur = true; BgBlur = 0.26f; BgBlurStart = 0.12f; SoftBlurRadius = 2.8f;
        EnShadow = true; ShadowAmount = 0.50f; ShadowSpread = 0.34f; ShadowSoftness = 0.62f;
        ShadowContact = 0.40f; ShadowOffsetX = 0.14f; ShadowOffsetY = -0.10f;
        ShadowR = 0.10f; ShadowG = 0.05f; ShadowB = 0.04f; ShadowDepth = 0.10f;
        EnRim = true; RimStrength = 0.14f; SubjectPop = 0.10f; RimSplit = 0f;
        RimR = 1.00f; RimG = 0.66f; RimB = 0.30f;
        EnBacklight = true; BacklightAmount = 0.30f; BacklightWidth = 0.30f;
        BacklightR = 1.00f; BacklightG = 0.58f; BacklightB = 0.22f;
        Backlight2R = 1.00f; Backlight2G = 0.58f; Backlight2B = 0.22f;
        EnSkin = true; SkinWarmth = 0.30f; SkinFlush = 0.14f;
        EnBeauty = true; BeautyAmount = 0.20f; BeautyRadius = 0.95f; BeautyGlow = 0.34f;
        EnGlow = true; BloomAmount = 0.34f; BloomThreshold = 0.70f; BloomRadius = 4f;
        Halation = 0.26f; HalationR = 1.0f; HalationG = 0.60f; HalationB = 0.28f; Orton = 0.10f;
        EnFog = false; FogStrength = 0f;
        EnSplitTone = true; StAmount = 0.26f; StBalance = 0.45f;
        StShadowR = 0.34f; StShadowG = 0.40f; StShadowB = 0.52f;
        StHighR = 0.62f; StHighG = 0.50f; StHighB = 0.36f;
        Exposure = -0.02f; Contrast = 0.12f; Saturation = 0f; Vibrance = 0.20f;
        Temperature = 0.08f; Tint = 0.02f;
        Lift = 0.018f; Gamma = 0f; Gain = -0.03f;
        BlackPoint = 0.010f; WhitePoint = 1.05f;
        EnLens = true; FilmRolloff = 0.62f; FilmSat = 0.48f; FilmToe = 0.22f;
        LensVig = 0.30f; LensCornerSoft = 0.18f;
        Vignette = 0.16f; Grain = 0.10f; Chroma = 0.07f; ChromaRadial = 0.85f;
        AnimSpeed = 0f;
    }

    private void SeedPortraitMask()
    {
        MaskAMode = 1;
        MaskACx = 0.5f; MaskACy = 0.34f;
        MaskASize = 0.17f; MaskAEllipse = 1.30f;
        MaskAAngle = 0f; MaskAFeather = 0.10f;
        MaskAInvert = false;
        MaskBMode = 0; MaskCMode = 0;
    }

    public void ApplyStudioGreyPreset()
    {
        ResetLook();
        ApplyStudioPortraitPreset();
        SeedPortraitMask();

        EnFinalGrade = true;
        FinalExposure = 0.015f; FinalContrast = 0.035f; FinalSat = 0.02f;
        FinalTemp = 0.012f; FinalLift = 0.006f; FinalGamma = 0.004f; FinalGain = -0.006f;

        EnGround = true; GroundMode = 1; GroundShadow = 0.26f;
        GroundLevel = 0.80f; GroundCastAngle = 1.9f; GroundCastLen = 0.28f;
    }

    public void ApplyWindowLightPreset()
    {
        ResetLook();
        ApplyOnLocationPreset();
        SeedPortraitMask();

        EnGobo = true; GoboPattern = 1; GoboAmount = 0.30f;
        GoboScale = 1.35f; GoboAngle = 0.22f; GoboSoft = 0.62f;
        ZoneGobo = 6;

        MaskBMode = 2;
        MaskBCx = 0.52f; MaskBCy = 0.5f;
        MaskBAngle = 0f;
        MaskBFeather = 0.26f;
        MaskBInvert = false;

        EnSkin = true; SkinWarmth = 0.26f; SkinFlush = 0.10f;
        EnGlow = true; BloomAmount = 0.14f; BloomThreshold = 0.78f; BloomRadius = 3.2f;
        Halation = 0.09f; HalationR = 1f; HalationG = 0.87f; HalationB = 0.72f;
        Orton = 0.05f;
        ZoneGlow = 7 | ZoneBits.MaskBit(1);

        EnSplitTone = true; StAmount = 0.18f; StBalance = 0.48f;
        StShadowR = 0.44f; StShadowG = 0.48f; StShadowB = 0.58f;
        StHighR = 0.56f; StHighG = 0.52f; StHighB = 0.45f;

        EnBeauty = true; BeautyAmount = 0.14f; BeautyRadius = 0.85f; BeautyGlow = 0.22f;
        EnShadow = true; ShadowAmount = 0.22f; ShadowSpread = 0.42f;
        ShadowOffsetX = -0.18f; ShadowOffsetY = -0.06f;
        ShadowSoftness = 0.80f; ShadowContact = 0.30f; ShadowDepth = 0.12f;
        ShadowR = 0.22f; ShadowG = 0.24f; ShadowB = 0.30f;

        EnFinalGrade = true;
        FinalExposure = 0.02f; FinalContrast = 0.04f; FinalSat = 0.03f;
        FinalTemp = 0.02f; FinalLift = 0.012f; FinalGamma = 0.008f; FinalGain = -0.008f;
    }

    public void ApplyLowKeyPreset()
    {
        ResetLook();
        SeedPortraitMask();

        EnBackdrop = false; BgRecolor = 0f; BgStyle = 0;
        EnBgFill = true; BgFill = 1f;
        BgFillR = 0.008f; BgFillG = 0.008f; BgFillB = 0.011f;
        BgFillStart = 0.05f; BgFillFeather = 0.014f;

        EnEdge = true; EdgeErode = 0.62f; EdgeDespill = 0.70f;
        EdgeWrap = 0.10f; EdgeWrapWidth = 0.22f;

        EnSpot = true; SpotAmount = 0.62f;
        SpotX = 0.38f; SpotY = 0.62f;
        SpotRadius = 0.42f; SpotEllipse = 1.15f; SpotSoft = 0.34f;
        SpotAngle = 0.18f; SpotWarm = 0.30f;
        ZoneSpot = 2;

        EnBacklight = true; BacklightAmount = 0.34f; BacklightWidth = 1.9f;
        BacklightR = 0.86f; BacklightG = 0.83f; BacklightB = 0.78f;
        ZoneBacklight = 2;
        EnRim = true; RimStrength = 0.06f; RimWidth = 2f; SubjectPop = 0.12f;
        RimSplit = 0f;

        EnSkin = true; SkinWarmth = 0.18f; SkinFlush = 0.07f;
        EnBeauty = true; BeautyAmount = 0.16f; BeautyRadius = 0.9f; BeautyGlow = 0.20f;

        EnGlow = true; BloomAmount = 0.16f; BloomThreshold = 0.88f; BloomRadius = 3.4f;
        Halation = 0.10f; HalationR = 1f; HalationG = 0.84f; HalationB = 0.68f;
        Orton = 0f; GodrayAmount = 0f; AnamAmount = 0f;

        Exposure = -0.04f; Contrast = 0.16f; Saturation = -0.04f; Vibrance = 0.10f;
        Temperature = 0.03f; Tint = 0.01f;
        Lift = -0.012f; Gamma = -0.020f; Gain = 0.010f;
        BlackPoint = 0.014f; WhitePoint = 1.04f;

        EnLens = true;
        FilmRolloff = 0.66f; FilmSat = 0.42f; FilmToe = 0.30f;
        LensVig = 0.30f; LensCornerSoft = 0.14f;
        Vignette = 0.14f; Grain = 0.09f; Chroma = 0.02f; ChromaRadial = 0.9f;
        Sharpen = 0.16f; Clarity = 0.16f;

        EnFinalGrade = true;
        FinalExposure = -0.02f; FinalContrast = 0.06f; FinalSat = 0f;
        FinalTemp = 0.015f; FinalLift = -0.004f; FinalGamma = -0.006f; FinalGain = 0.004f;
    }

    public void ApplyHighKeyPreset()
    {
        ResetLook();
        SeedPortraitMask();

        EnBackdrop = false; BgRecolor = 0f; BgStyle = 0;
        EnBgFill = true; BgFill = 1f;
        BgFillR = 0.955f; BgFillG = 0.958f; BgFillB = 0.965f;
        BgFillStart = 0.05f; BgFillFeather = 0.016f;

        EnEdge = true; EdgeErode = 0.72f; EdgeDespill = 0.55f;
        EnEdgeWrapSafe();

        EnShadow = true; ShadowAmount = 0.20f; ShadowSpread = 0.50f;
        ShadowOffsetX = 0.14f; ShadowOffsetY = -0.05f;
        ShadowSoftness = 0.88f; ShadowContact = 0.26f; ShadowDepth = 0.10f;
        ShadowR = 0.74f; ShadowG = 0.745f; ShadowB = 0.765f;
        EnGround = true; GroundMode = 1; GroundShadow = 0.16f;
        GroundLevel = 0.82f; GroundCastAngle = 1.9f; GroundCastLen = 0.22f;

        EnBacklight = false; BacklightAmount = 0f;
        EnRim = true; RimStrength = 0f; SubjectPop = 0.10f;
        EnSpot = false; EnGobo = false;

        EnSkin = true; SkinWarmth = 0.20f; SkinFlush = 0.11f;
        EnBeauty = true; BeautyAmount = 0.22f; BeautyRadius = 0.95f; BeautyGlow = 0.30f;

        EnGlow = true; BloomAmount = 0.10f; BloomThreshold = 0.92f; BloomRadius = 2.8f;
        Halation = 0.05f; HalationR = 1f; HalationG = 0.90f; HalationB = 0.82f;
        Orton = 0.06f;

        Exposure = 0.05f; Contrast = -0.05f; Saturation = 0f; Vibrance = 0.16f;
        Temperature = 0.02f; Tint = 0.01f;
        Lift = 0.040f; Gamma = 0.030f; Gain = -0.030f;
        BlackPoint = 0f; WhitePoint = 1.10f;

        EnLens = true;
        FilmRolloff = 0.62f; FilmSat = 0.30f; FilmToe = 0.08f;
        LensVig = 0.06f; LensCornerSoft = 0.16f;
        Vignette = 0.02f; Grain = 0.05f; Chroma = 0.02f; ChromaRadial = 0.85f;
        Sharpen = 0.14f; Clarity = 0.10f;

        EnFinalGrade = true;
        FinalExposure = 0.02f; FinalContrast = -0.02f; FinalSat = 0.02f;
        FinalTemp = 0.010f; FinalLift = 0.010f; FinalGamma = 0.008f; FinalGain = -0.012f;
    }

    private void EnEdgeWrapSafe() { EdgeWrap = 0.26f; EdgeWrapWidth = 0.24f; }

    private void SitTheSubjectInIt(float shadow, float ground, float wrap)
    {
        EnEdge = true;
        EdgeErode = 0.55f; EdgeDespill = 0.62f;
        EdgeWrap = wrap; EdgeWrapWidth = 0.28f;

        if (shadow > 0f)
        {
            EnShadow = true; ShadowAmount = shadow; ShadowSpread = 0.40f;
            ShadowOffsetX = 0.15f; ShadowOffsetY = -0.08f;
            ShadowSoftness = 0.76f; ShadowContact = 0.32f; ShadowDepth = 0.11f;
        }
        if (ground > 0f)
        {
            EnGround = true; GroundMode = 1;
            GroundShadow = ground; GroundLevel = 0.80f;
            GroundCastAngle = 1.9f; GroundCastLen = 0.26f;
        }
    }

    private void FinishAsOnePicture(float exp, float con, float sat, float temp)
    {
        EnFinalGrade = true;
        FinalExposure = exp; FinalContrast = con; FinalSat = sat; FinalTemp = temp;
        FinalLift = 0.006f; FinalGamma = 0.004f; FinalGain = -0.006f;
    }

    public void ApplyAnamorphicPreset()
    {
        ResetLook();
        ApplyOnLocationPreset();
        SeedPortraitMask();

        EnGlow = true;
        AnamAmount = 0.34f; AnamR = 0.42f; AnamG = 0.62f; AnamB = 1.0f;
        BloomAmount = 0.16f; BloomThreshold = 0.80f; BloomRadius = 3.4f;
        Halation = 0.12f; HalationR = 1f; HalationG = 0.82f; HalationB = 0.66f;
        Orton = 0.04f;

        EnLens = true;
        Letterbox = 0.115f;
        FilmRolloff = 0.72f; FilmSat = 0.46f; FilmToe = 0.26f;
        LensVig = 0.28f; LensCornerSoft = 0.20f;
        Vignette = 0.10f; Grain = 0.10f; Chroma = 0.05f; ChromaRadial = 0.92f;
        Sharpen = 0.12f; Clarity = 0.10f;

        EnTealOrange = true; TealOrange = 0.20f; TealOrangePunch = 0.30f;
        Contrast = 0.10f; Saturation = -0.02f; Vibrance = 0.12f;

        FinishAsOnePicture(0.01f, 0.05f, 0.01f, 0.008f);
    }

    public void ApplyNightNoirPreset()
    {
        ResetLook();
        ApplyOnLocationPreset();
        SeedPortraitMask();

        EnGobo = true; GoboPattern = 0; GoboAmount = 0.34f;
        GoboScale = 1.9f; GoboAngle = 0.34f; GoboSoft = 0.24f;
        ZoneGobo = 6;

        EnSpot = true; SpotAmount = 0.44f;
        SpotX = 0.40f; SpotY = 0.60f; SpotRadius = 0.52f;
        SpotEllipse = 1.25f; SpotSoft = 0.40f; SpotAngle = 0.14f; SpotWarm = 0.12f;

        EnRim = true; RimStrength = 0.14f; RimWidth = 2f; SubjectPop = 0.14f;
        RimR = 0.86f; RimG = 0.90f; RimB = 1.0f;

        Exposure = -0.10f; Contrast = 0.24f; Saturation = -0.18f; Vibrance = 0.10f;
        Temperature = -0.03f; Tint = 0.01f;
        Lift = -0.016f; Gamma = -0.026f; Gain = 0.012f;
        BlackPoint = 0.018f; WhitePoint = 1.02f;

        EnSplitTone = true; StAmount = 0.24f; StBalance = 0.44f;
        StShadowR = 0.40f; StShadowG = 0.46f; StShadowB = 0.60f;
        StHighR = 0.56f; StHighG = 0.53f; StHighB = 0.46f;

        EnLens = true;
        FilmRolloff = 0.70f; FilmSat = 0.44f; FilmToe = 0.34f;
        LensVig = 0.36f; LensCornerSoft = 0.16f;
        Vignette = 0.18f; Grain = 0.14f; Chroma = 0.03f; ChromaRadial = 0.9f;
        Sharpen = 0.20f; Clarity = 0.20f;

        EnGlow = true; BloomAmount = 0.20f; BloomThreshold = 0.86f; BloomRadius = 3.6f;
        Halation = 0.14f; HalationR = 1f; HalationG = 0.80f; HalationB = 0.62f;

        FinishAsOnePicture(-0.02f, 0.07f, -0.02f, -0.008f);
    }

    public void ApplyGoldenHourPreset()
    {
        ResetLook();
        ApplyOnLocationPreset();
        SeedPortraitMask();

        MaskBMode = 2;
        MaskBCx = 0.46f; MaskBCy = 0.5f; MaskBAngle = 3.1416f;
        MaskBFeather = 0.30f; MaskBInvert = false;

        EnGlow = true;
        BloomAmount = 0.22f; BloomThreshold = 0.74f; BloomRadius = 4.0f;
        Halation = 0.18f; HalationR = 1f; HalationG = 0.78f; HalationB = 0.54f;
        GodrayAmount = 0.18f; GodrayR = 1f; GodrayG = 0.82f; GodrayB = 0.58f;
        Orton = 0.10f; AnamAmount = 0f;

        WashAmount = 0.09f; WashX = 0.88f; WashY = 0.84f;
        WashR = 1f; WashG = 0.80f; WashB = 0.52f;

        EnFog = false; FogStrength = 0f;

        EnSkin = true; SkinWarmth = 0.24f; SkinFlush = 0.10f;
        EnBeauty = true; BeautyAmount = 0.12f; BeautyRadius = 0.85f; BeautyGlow = 0.26f;

        Exposure = 0.08f; Contrast = 0.04f; Saturation = 0.02f; Vibrance = 0.18f;
        Temperature = 0.10f; Tint = 0.02f;
        Lift = 0.030f; Gamma = 0.024f; Gain = -0.014f;
        BlackPoint = 0.002f; WhitePoint = 1.08f;

        EnLens = true;
        FilmRolloff = 0.62f; FilmSat = 0.40f; FilmToe = 0.16f;
        LensVig = 0.20f; LensCornerSoft = 0.14f;
        Vignette = 0.07f; Grain = 0.07f; Chroma = 0.04f; ChromaRadial = 0.88f;
        LeakAmt = 0.10f;
        Sharpen = 0.14f; Clarity = 0.10f;

        FinishAsOnePicture(0.02f, 0.03f, 0.02f, 0.020f);
    }

    public void ApplyDeepFieldPreset()
    {
        ResetLook();
        ApplyCosmicPreset();
        SeedPortraitMask();
        BgRecolorStart = 0.055f; BgRecolorFeather = 0.018f;
        SitTheSubjectInIt(shadow: 0.20f, ground: 0f, wrap: 0.30f);
        EnSkin = true; SkinWarmth = 0.14f; SkinFlush = 0.05f;
        EnBeauty = true; BeautyAmount = 0.12f; BeautyRadius = 0.85f; BeautyGlow = 0.22f;
        FinishAsOnePicture(0.01f, 0.05f, 0.02f, -0.006f);
    }

    public void ApplyTheVoidPreset()
    {
        ResetLook();
        ApplyVoidPreset();
        SeedPortraitMask();
        BgRecolorStart = 0.055f; BgRecolorFeather = 0.016f;
        SitTheSubjectInIt(shadow: 0.16f, ground: 0f, wrap: 0.20f);
        EnSkin = true; SkinWarmth = 0.10f; SkinFlush = 0.04f;
        EnBeauty = true; BeautyAmount = 0.14f; BeautyRadius = 0.9f; BeautyGlow = 0.24f;
        FinishAsOnePicture(-0.01f, 0.06f, -0.02f, -0.010f);
    }

    public void ApplySumiPreset()
    {
        ResetLook();
        ApplyChineseInkPreset();
        SeedPortraitMask();
        BgRecolorStart = 0.055f; BgRecolorFeather = 0.020f;
        SitTheSubjectInIt(shadow: 0.14f, ground: 0.20f, wrap: 0.06f);
        FinishAsOnePicture(0.01f, 0.04f, -0.04f, 0.004f);
    }

    public void ApplySnowfallPreset()
    {
        ResetLook();
        ApplyHoarfrostPreset();
        SeedPortraitMask();

        BgRecolor = 0.70f;
        FgOpacity = 0.34f;
        FgPlaceSize = 0.26f; FgPlaceSoft = 0.44f;

        SitTheSubjectInIt(shadow: 0.16f, ground: 0.14f, wrap: 0.24f);
        EnSkin = true; SkinWarmth = 0.20f; SkinFlush = 0.12f;
        FinishAsOnePicture(0.015f, 0.04f, 0f, -0.014f);
    }

    public void ApplyNeonDrivePreset()
    {
        ResetLook();
        ApplySynthwavePreset();
        SeedPortraitMask();
        BgRecolorStart = 0.055f; BgRecolorFeather = 0.018f;
        SitTheSubjectInIt(shadow: 0.14f, ground: 0.18f, wrap: 0.34f);
        FinishAsOnePicture(0.01f, 0.06f, 0.04f, 0f);
    }

    public void ApplyLostSignalPreset()
    {
        ResetLook();
        ApplyHorrorPreset();
        SeedPortraitMask();
        EnEdge = true; EdgeErode = 0.40f; EdgeDespill = 0.50f;
        EdgeWrap = 0f; EdgeWrapWidth = 0.2f;
        FinishAsOnePicture(-0.02f, 0.08f, -0.06f, -0.012f);
    }

    public void ApplyStudioPortraitPreset()
    {
        ResetLook();
        EnBackdrop = true; BgStyle = 26; BgRecolor = 1f;
        BgRecolorStart = 0.06f; BgRecolorFeather = 0.02f;
        BgGradType = 1; BgPatMode = 0;
        BgOffX = -0.06f; BgOffY = -0.06f; BgAngle = 0f; BgSharp = 0f;
        BgTopR = 0.475f; BgTopG = 0.485f; BgTopB = 0.505f;
        BgCol5R = 0.345f; BgCol5G = 0.355f; BgCol5B = 0.375f;
        BgMidR = 0.235f;  BgMidG = 0.245f;  BgMidB = 0.265f;
        BgCol6R = 0.145f; BgCol6G = 0.152f; BgCol6B = 0.170f;
        BgBotR = 0.082f;  BgBotG = 0.088f;  BgBotB = 0.102f;
        BgScale = 3f; BgFbm = 3f; BgNebContrast = 0.04f;
        BgCol4R = 0.34f; BgCol4G = 0.35f; BgCol4B = 0.37f;
        BgStars = 0f; BgEmbers = 0f; BgGrain = 0f;
        BgVignette = 0.14f; BgVignetteSize = 0.95f; BgBright = 0f;
        BackdropLightAmt = 0.42f; BackdropLightX = 0.38f;
        BackdropLightY = 0.34f; BackdropLightSize = 0.78f;

        EnEdge = true; EdgeErode = 0.5f; EdgeDespill = 0.6f; EdgeWrap = 0.22f; EdgeWrapWidth = 0.30f;

        EnBgBlur = true; BgBlur = 0.58f; BgBlurStart = 0.11f; SoftBlurRadius = 3.6f;
        EnShadow = true; ShadowAmount = 0.44f; ShadowSpread = 0.38f;
        ShadowOffsetX = 0.16f; ShadowOffsetY = -0.09f;
        ShadowSoftness = 0.72f; ShadowContact = 0.34f;
        ShadowR = 0.30f; ShadowG = 0.305f; ShadowB = 0.325f;
        ShadowDepth = 0.10f;

        EnBacklight = false; BacklightAmount = 0f;
        EnRim = true; RimStrength = 0f; SubjectPop = 0.07f; RimSplit = 0f;

        EnBeauty = true; BeautyAmount = 0.24f; BeautyRadius = 0.95f; BeautyGlow = 0.28f;
        EnSkin = true; SkinWarmth = 0.22f; SkinFlush = 0.09f;
        EnWet = false; EnGobo = false; EnSpot = false; EnParticles = false;

        EnGlow = true; BloomAmount = 0.14f; BloomThreshold = 0.82f; BloomRadius = 3f;
        Halation = 0.07f; HalationR = 1.0f; HalationG = 0.88f; HalationB = 0.76f;
        Orton = 0.05f; GodrayAmount = 0f; AnamAmount = 0f;

        EnSplitTone = true; StAmount = 0.14f; StBalance = 0.5f;
        StShadowR = 0.46f; StShadowG = 0.49f; StShadowB = 0.55f;
        StHighR = 0.54f;  StHighG = 0.51f;  StHighB = 0.46f;
        EnTealOrange = false; TealOrange = 0f;
        EnColorBalance = false; ColorBalance = 0f;

        Exposure = 0.02f; Contrast = 0.07f; Saturation = 0f; Vibrance = 0.14f;
        Temperature = 0.03f; Tint = 0.01f;
        Lift = 0.022f; Gamma = 0.015f; Gain = -0.015f;
        BlackPoint = 0.006f; WhitePoint = 1.06f;

        EnLens = true;
        FilmRolloff = 0.58f; FilmSat = 0.38f; FilmToe = 0.20f;
        LensVig = 0.16f; LensCornerSoft = 0.10f;
        Vignette = 0.07f; Grain = 0.07f; Chroma = 0.03f; ChromaRadial = 0.85f;
        Sharpen = 0.14f; Clarity = 0.14f;
        Letterbox = 0f; Prism = 0f; LeakAmt = 0f; WashAmount = 0f;
    }

    public void ApplyStarlitVowPreset()
    {
        ResetLook();
        EnBackdrop = true; BgStyle = 27; BgRecolor = 1f;
        BgRecolorStart = 0.06f; BgRecolorFeather = 0.02f;
        UnivBase = 1;
        UnivNoise = 1; UnivBlend = 5; UnivNoiseAmt = 0.34f; UnivNoiseScale = 0.22f;
        BgGradType = 1; BgPatMode = 0; BgOffX = 0f; BgOffY = -0.04f; BgSharp = 0f;
        BgTopR = 0.285f; BgTopG = 0.212f; BgTopB = 0.150f;
        BgCol5R = 0.150f; BgCol5G = 0.132f; BgCol5B = 0.168f;
        BgMidR = 0.082f; BgMidG = 0.096f; BgMidB = 0.172f;
        BgCol6R = 0.046f; BgCol6G = 0.059f; BgCol6B = 0.124f;
        BgBotR = 0.024f; BgBotG = 0.032f; BgBotB = 0.072f;
        BgScale = 2f; BgFbm = 5f; BgNebContrast = 0.16f; BgNebWarp = 0.45f; BgHueVar = 0.22f;
        BgStars = 0.55f; BgStarDensity = 32f; BgStarSize = 0.33f; BgSparkle = 0.26f;
        BgCol4R = 0.80f; BgCol4G = 0.86f; BgCol4B = 1.0f;
        BgHaze = 0.30f; BgGlow = 0.16f;
        BgVignette = 0.22f; BgVignetteSize = 0.88f; BgBright = 0f;
        BackdropLightAmt = 0.48f; BackdropLightX = 0.5f;
        BackdropLightY = 0.38f; BackdropLightSize = 0.66f;

        EnEdge = true; EdgeErode = 0.5f; EdgeDespill = 0.55f; EdgeWrap = 0.30f; EdgeWrapWidth = 0.34f;
        EnBgBlur = true; BgBlur = 0.45f; BgBlurStart = 0.12f; SoftBlurRadius = 3.5f;

        EnShadow = true; ShadowAmount = 0.42f; ShadowSpread = 0.34f;
        ShadowOffsetX = 0.12f; ShadowOffsetY = -0.10f;
        ShadowSoftness = 0.60f; ShadowContact = 0.45f;
        ShadowR = 0.045f; ShadowG = 0.050f; ShadowB = 0.085f; ShadowDepth = 0.10f;

        EnBacklight = true; BacklightAmount = 0.26f; BacklightWidth = 0.30f;
        BacklightR = 1.0f; BacklightG = 0.86f; BacklightB = 0.62f;
        EnSpot = true; SpotAmount = 0.20f; SpotX = 0.5f; SpotY = 0.45f;
        SpotRadius = 0.72f; SpotEllipse = 1.25f; SpotSoft = 0.62f; SpotAngle = 0f; SpotWarm = 0.30f;
        EnParticles = false; ParticleType = 0; ParticleAmount = 0f;
        ParticleSize = 0.30f; ParticleFall = 0.22f;
        ParticleR = 1.0f; ParticleG = 0.82f; ParticleB = 0.55f;
        BokehShape = 0; BokehAmount = 0f;

        EnSkin = true; SkinWarmth = 0.34f; SkinFlush = 0.12f;
        EnBeauty = true; BeautyAmount = 0.30f; BeautyRadius = 1.05f; BeautyGlow = 0.50f;
        EnRim = true; RimStrength = 0.05f; SubjectPop = 0.06f;
        EnGlow = true; BloomAmount = 0.20f; BloomThreshold = 0.76f;
        Halation = 0.14f; HalationR = 1.0f; HalationG = 0.80f; HalationB = 0.58f;
        Orton = 0.13f; GodrayAmount = 0f; AnamAmount = 0f;

        EnSplitTone = true; StAmount = 0.30f; StBalance = 0.45f;
        StShadowR = 0.30f; StShadowG = 0.38f; StShadowB = 0.58f;
        StHighR = 0.62f; StHighG = 0.52f; StHighB = 0.36f;

        EnLens = true;
        FilmRolloff = 0.55f; FilmSat = 0.40f; FilmToe = 0.26f;
        LensVig = 0.26f; LensCornerSoft = 0.22f;
        Vignette = 0.10f; Grain = 0.10f; Chroma = 0.06f; ChromaRadial = 0.85f;

        Exposure = 0.02f; Contrast = 0.07f; Saturation = -0.03f; Vibrance = 0.16f;
        Temperature = 0.05f; Tint = 0.01f;
        Lift = 0.030f; Gamma = 0f; Gain = -0.02f;
        BlackPoint = 0.008f; WhitePoint = 1.02f;
    }

    public void ApplyDualityPreset()
    {
        ResetLook();
        EnBackdrop = true; BgStyle = 27; BgRecolor = 1f;
        BgRecolorStart = 0.06f; BgRecolorFeather = 0.02f;
        BgKeepVfx = 0f;

        UnivBase = 1; UnivNoise = 1; UnivBlend = 5; UnivNoiseAmt = 0.28f; UnivNoiseScale = 0.25f;
        BgGradType = 1; BgPatMode = 0; BgOffX = -0.24f; BgOffY = -0.02f; BgSharp = 0f;
        BgScale = 2f; BgFbm = 4f; BgNebContrast = 0.10f; BgNebWarp = 0.35f;
        BgTopR = 0.36f; BgTopG = 0.56f; BgTopB = 0.24f;
        BgCol5R = 0.185f; BgCol5G = 0.335f; BgCol5B = 0.160f;
        BgMidR = 0.078f; BgMidG = 0.175f; BgMidB = 0.115f;
        BgCol6R = 0.034f; BgCol6G = 0.085f; BgCol6B = 0.070f;
        BgBotR = 0.014f; BgBotG = 0.036f; BgBotB = 0.034f;
        BgHaze = 0.20f; BgGlow = 0.16f; BgHueVar = 0.14f;
        BgCol4R = 0.55f; BgCol4G = 0.80f; BgCol4B = 0.45f;
        BgVignette = 0.26f; BgVignetteSize = 0.9f; BgBright = 0f;

        BgBStyle = 27; BgBUnivBase = 1; BgBUnivNoise = 1; BgBUnivBlend = 5;
        BgBUnivNoiseAmt = 0.26f; BgBUnivNoiseScale = 0.25f;
        BgBOffX = 0.24f; BgBOffY = -0.02f; BgBScale = 2f; BgBFbm = 4f;
        BgBNebContrast = 0.10f; BgBNebWarp = 0.35f;
        BgBTopR = 0.235f; BgBTopG = 0.212f; BgBTopB = 0.215f;
        BgBCol5R = 0.160f; BgBCol5G = 0.122f; BgBCol5B = 0.126f;
        BgBMidR = 0.105f; BgBMidG = 0.062f; BgBMidB = 0.066f;
        BgBCol6R = 0.056f; BgBCol6G = 0.033f; BgBCol6B = 0.038f;
        BgBBotR = 0.022f; BgBBotG = 0.016f; BgBBotB = 0.019f;
        BgBHaze = 0.16f; BgBGlow = 0.10f; BgBHueVar = 0.16f;

        BlendMix = 0;
        BlendMode = 0; BlendAngle = 0f; BlendOffset = 0f;
        BlendFeather = 0.07f;
        BlendNoiseAmt = 0.05f; BlendNoiseScale = 2.0f;
        BlendMatch = 0.30f;

        EnEdge = true; EdgeErode = 0.70f; EdgeDespill = 0.70f; EdgeWrap = 0.35f; EdgeWrapWidth = 0.32f;
        EnBacklight = true; BacklightAmount = 0.34f; BacklightWidth = 0.26f;
        BacklightR = 0.62f; BacklightG = 1.0f; BacklightB = 0.58f;
        Backlight2R = 0.95f; Backlight2G = 0.36f; Backlight2B = 0.34f;
        EnRim = true; RimStrength = 0.20f; SubjectPop = 0.08f; RimWidth = 2f;
        RimR = 0.60f; RimG = 1.0f; RimB = 0.56f;
        Rim2R = 0.95f; Rim2G = 0.34f; Rim2B = 0.32f;
        RimSplit = 1f; RimSplitAngle = 0f; RimSplitOffset = 0f; RimSplitSoft = 0.07f;

        EnBgBlur = true; BgBlur = 0.38f; BgBlurStart = 0.12f; SoftBlurRadius = 3.2f;
        EnShadow = true; ShadowAmount = 0.42f; ShadowSpread = 0.32f;
        ShadowOffsetX = 0f; ShadowOffsetY = -0.10f;
        ShadowSoftness = 0.62f; ShadowContact = 0.35f;
        ShadowR = 0.05f; ShadowG = 0.055f; ShadowB = 0.065f; ShadowDepth = 0.10f;

        EnSkin = true; SkinWarmth = 0.22f; SkinFlush = 0.08f;
        EnBeauty = true; BeautyAmount = 0.18f; BeautyRadius = 0.9f; BeautyGlow = 0.30f;
        EnGlow = true; BloomAmount = 0.18f; BloomThreshold = 0.76f;
        Halation = 0.10f; HalationR = 1.0f; HalationG = 0.86f; HalationB = 0.70f;
        Orton = 0.08f; GodrayAmount = 0f; AnamAmount = 0f;

        EnSplitTone = true; StAmount = 0.22f; StBalance = 0.5f;
        StShadowR = 0.36f; StShadowG = 0.44f; StShadowB = 0.52f;
        StHighR = 0.56f; StHighG = 0.53f; StHighB = 0.44f;

        EnLens = true;
        FilmRolloff = 0.55f; FilmSat = 0.40f; FilmToe = 0.24f;
        LensVig = 0.30f; LensCornerSoft = 0.22f;
        Vignette = 0.14f; Grain = 0.09f; Chroma = 0.06f; ChromaRadial = 0.85f;

        Exposure = 0f; Contrast = 0.10f; Saturation = -0.02f; Vibrance = 0.16f;
        Temperature = 0.01f; Tint = 0f;
        Lift = 0.020f; Gamma = 0f; Gain = -0.02f;
        BlackPoint = 0.010f; WhitePoint = 1.03f;
    }

    public void ApplyOnLocationPreset()
    {
        ResetLook();
        EnBackdrop = false; BgRecolor = 0f; BgStyle = 0; BgBStyle = 0;
        EnBgFill = false; BgFill = 0f;
        EnForegroundOn = false;
        EnEdge = false;
        EnShadow = false; EnGround = false; EnHalo = false;
        EnGobo = false; EnSpot = false;
        EnParticles = false; EnFrost = false; EnVhs = false;
        EnUnderwater = false; EnHud = false; EnWet = false;
        EnStylize = false; EnWarp = false;

        EnFog = false; FogStrength = 0f;
        EnSubjectIso = false; BgPushStrength = 0f;
        EnTealOrange = false; TealOrange = 0f;
        EnColorBalance = false; ColorBalance = 0f;
        EnSplitTone = false; StAmount = 0f;
        EnBleach = false; EnGradMap = false;

        EnBgBlur = true; BgBlur = 0.10f; BgBlurStart = 0.30f; SoftBlurRadius = 2.5f;
        EnDof = false;

        Exposure = 0.06f;
        Contrast = 0.05f;
        Saturation = 0f; Vibrance = 0.14f;
        Temperature = 0.02f; Tint = 0f;
        Lift = 0.030f; Gamma = 0.030f; Gain = -0.010f;
        BlackPoint = 0.004f; WhitePoint = 1.06f;

        EnLens = true;
        FilmRolloff = 0.50f; FilmSat = 0.30f; FilmToe = 0.14f;
        LensVig = 0.18f; LensCornerSoft = 0.12f;
        Vignette = 0.06f; Grain = 0.06f; Chroma = 0.03f; ChromaRadial = 0.85f;
        Sharpen = 0.18f; Clarity = 0.12f;
        Letterbox = 0f; Prism = 0f; LeakAmt = 0f; WashAmount = 0f;

        EnGlow = true; BloomAmount = 0.10f; BloomThreshold = 0.82f; BloomRadius = 3f;
        Halation = 0.06f; HalationR = 1.0f; HalationG = 0.86f; HalationB = 0.70f;
        Orton = 0.03f; GodrayAmount = 0f; AnamAmount = 0f;

        EnRim = true; RimStrength = 0.04f; RimWidth = 2f; SubjectPop = 0.06f;
        RimR = 1.0f; RimG = 0.95f; RimB = 0.88f; RimSplit = 0f;
        EnSkin = true; SkinWarmth = 0.12f; SkinFlush = 0.04f;
        EnBeauty = true; BeautyAmount = 0.08f; BeautyRadius = 0.8f; BeautyGlow = 0.18f;
        EnBacklight = false; BacklightAmount = 0f;
    }

    public void ApplyChineseInkPreset()
    {
        ResetLook();
        EnBackdrop = true; BgStyle = 29; BgRecolor = 1f; BgRecolorStart = 0.05f;
        BgTopR = 0.92f; BgTopG = 0.89f; BgTopB = 0.82f;
        BgBotR = 0.06f; BgBotG = 0.06f; BgBotB = 0.07f;
        BgCol4R = 0.10f; BgCol4G = 0.12f; BgCol4B = 0.20f;
        BgMidR = 0.45f; BgMidG = 0.45f; BgMidB = 0.46f;
        BgCol5R = 0.70f; BgCol5G = 0.68f; BgCol5B = 0.63f;
        BgCol6R = 0.28f; BgCol6G = 0.28f; BgCol6B = 0.30f;
        BgScale = 6f; BgScaleY = 7f; BgOffX = 0f; BgOffY = 0f; BgFbm = 5f;
        BgNebContrast = 0.45f;
        BgNebWarp = 0.7f;
        BgHaze = 0.35f;
        BgGlow = 0.3f;
        BgSparkle = 0.35f;
        BgFlow = 0f; BgTwist = 0f; BgStars = 0f; BgEmbers = 0f;
        BgVignette = 0.25f; BgVignetteSize = 0.85f; BgBright = 0.02f;
        BgVoidCore = 0f; BgVoidRing = 0f; BgRing2 = 0f;
        BgCausticAmt = 0f; BgShafts = 0f; BgBubbles = 0f;
        BgNormal = 0f; BgSpecular = 0f; BgMetallic = 0f; BgReflect = 0f;
        BgFresnel = 0f; BgClearcoat = 0f; BgLightInt = 0f;
        BgGrain = 0.12f;
        AnimSpeed = 0f;

        Exposure = 0.02f; Contrast = 0.14f; Saturation = -0.55f; Vibrance = 0f;
        Temperature = 0.04f; Tint = 0f;
        Lift = 0.01f; Gamma = 0f; Gain = 0f;
        BlackPoint = 0.02f; WhitePoint = 1.0f; Clarity = 0.3f;
        EnGlow = true; BloomAmount = 0.12f; BloomThreshold = 0.8f; Orton = 0.08f;
        EnRim = true; RimStrength = 0.5f; RimThreshold = 0.015f; RimWidth = 2f;
        RimR = 0.2f; RimG = 0.2f; RimB = 0.22f;
        SubjectPop = 0.2f;
        EnLens = true; Vignette = 0.3f; Grain = 0.1f; Sharpen = 0.4f; Chroma = 0f;
    }

    public void ApplyEvercoldPreset()
    {
        ResetLook();
        EnBackdrop = true; BgStyle = 28; BgRecolor = 1f; BgRecolorStart = 0.05f;
        BgTopR = 0.04f; BgTopG = 0.10f; BgTopB = 0.24f;
        BgCol5R = 0.07f; BgCol5G = 0.22f; BgCol5B = 0.44f;
        BgMidR = 0.14f; BgMidG = 0.42f; BgMidB = 0.63f;
        BgCol6R = 0.28f; BgCol6G = 0.58f; BgCol6B = 0.77f;
        BgBotR = 0.52f; BgBotG = 0.78f; BgBotB = 0.92f;
        BgCol4R = 0.78f; BgCol4G = 0.93f; BgCol4B = 1.0f;
        BgScale = 6f; BgScaleY = 7f; BgOffX = 0.1f; BgOffY = 0f; BgFbm = 5f;
        BgNebContrast = 0.35f; BgNebWarp = 0.55f; BgHaze = 0.35f; BgGlow = 0.55f;
        BgFlow = 0f; BgTwist = 0.05f; BgSparkle = 0.85f;
        BgVignette = 0.4f; BgVignetteSize = 0.72f; BgBright = 0f;
        AnimSpeed = 0.4f;

        Exposure = 0f; Contrast = 0.16f; Saturation = -0.10f; Vibrance = 0.08f;
        Temperature = -0.16f; Tint = -0.02f;
        Lift = 0f; Gamma = 0f; Gain = -0.02f;
        BlackPoint = 0.03f; WhitePoint = 1.02f;
        Clarity = 0.28f;
        EnColorBalance = true; ColorBalance = 0.55f;
        CbShadowR = 0.45f; CbShadowG = 0.49f; CbShadowB = 0.57f;
        CbMidR = 0.49f;  CbMidG = 0.50f;  CbMidB = 0.53f;
        CbHighR = 0.51f; CbHighG = 0.51f; CbHighB = 0.52f;

        EnSubjectIso = true; BgPushStart = 0.10f; BgPushStrength = 0.45f;
        EnDof = true; DofFocus = 0.03f; DofRange = 0.10f; DofStrength = 0.5f;

        EnGlow = true; BloomAmount = 0.35f; BloomThreshold = 0.70f; BloomRadius = 3f;
        Orton = 0.1f; Glamour = 0f; Halation = 0f; GodrayAmount = 0f; AnamAmount = 0f;
        EnRim = true; RimStrength = 0.9f; RimThreshold = 0.015f; RimWidth = 2f;
        RimR = 0.45f; RimG = 0.72f; RimB = 1.0f;
        SubjectPop = 0.32f;
        EnFog = true; FogStrength = 0.5f; FogStart = 0.25f;
        FogColorR = 0.74f; FogColorG = 0.84f; FogColorB = 0.95f;
        EnHalo = true; HaloAmount = 0.5f; HaloSplit = 0.12f; HaloR = 0.72f; HaloG = 0.86f; HaloB = 1.0f;
        EnFrost = true; FrostAmount = 0.6f; FrostCoverage = 0.5f; FrostFeather = 0.45f;
        EnLens = true; Vignette = 0.42f; Grain = 0.05f; Sharpen = 0.35f; Chroma = 0f;
    }

    public void ResetLook(bool keepPlaced = true)
    {
        var def = new PluginConfig();
        foreach (var prop in typeof(PluginConfig).GetProperties())
        {
            if (!prop.CanRead || !prop.CanWrite) continue;
            if (LookStore.Exclude.Contains(prop.Name)) continue;
            if (keepPlaced && prop.Name is "Elem" or "ElemImages" or "Texts") continue;
            prop.SetValue(this, prop.GetValue(def));
        }
        ReanchorElemFollowers();
    }

    internal Frame.Opts FrameOpts() => new(
        FrameMatInset, FrameSmooth, FrameCorner, FrameMat, FrameOuterCorner,
        FrameKeyline, FrameShadow, FrameBottom,
        FrameMatR, FrameMatG, FrameMatB,
        FrameKeyR, FrameKeyG, FrameKeyB, FrameAlpha);

    public void Save() => Services.PluginInterface.SavePluginConfig(this);

    public static PluginConfig Load()
    {
        var cfg = Services.PluginInterface.GetPluginConfig() as PluginConfig ?? new PluginConfig();
        cfg.Migrate();
        return cfg;
    }

    private void Migrate()
    {
        int found = Version;

        if (found > CurrentVersion)
        {
            Services.Log.Warning(
                $"GPoseStudio config is version {found}; this build understands {CurrentVersion}. " +
                "Loading it as far as is safe and leaving the stamp alone.");
        }

        try
        {
            MigrateElem();
            MigrateFg();
            MigrateTextSize();
        }
        catch (Exception ex)
        {
            Services.Log.Error($"GPoseStudio config migration failed: {ex}");
        }

        if (found < CurrentVersion)
        {
            Version = CurrentVersion;
            try { Save(); }
            catch (Exception ex) { Services.Log.Warning($"could not write the migrated config: {ex.Message}"); }
            Services.Log.Info($"GPoseStudio config migrated from version {found} to {CurrentVersion}.");
        }
    }

    private void MigrateFg()
    {
        int want = 2 * FgFieldCount + 2;
        if (FgField != null && FgField.Length == want) return;
        FgField = PackedArray.Widen(FgField?.Length == 180 ? FgField : null,
                                    length: want, blocks: 2,
                                    oldStride: 89, newStride: FgFieldCount, copyPerBlock: 89);
        CarryPatternIdentity();
    }

    internal void CarryPatternIdentity()
    {
        if (!BgBPatColOverride)
        {
            BgBPatColOverride = PatColOverride; BgBPatColMode = PatColMode;
            BgBPatColR = PatColR; BgBPatColG = PatColG; BgBPatColB = PatColB;
            BgBPatCol2R = PatCol2R; BgBPatCol2G = PatCol2G; BgBPatCol2B = PatCol2B;
            BgBPatCol3R = PatCol3R; BgBPatCol3G = PatCol3G; BgBPatCol3B = PatCol3B;
            BgBPatCol4R = PatCol4R; BgBPatCol4G = PatCol4G; BgBPatCol4B = PatCol4B;
            BgBPatCol5R = PatCol5R; BgBPatCol5G = PatCol5G; BgBPatCol5B = PatCol5B;
            BgBPatMat = PatMat; BgBPatMatR = PatMatR; BgBPatMatG = PatMatG;
            BgBPatMatB = PatMatB; BgBPatMatTint = PatMatTint;
        }
        for (int f = 0; f < 2; f++)
        {
            int o = f * FgFieldCount;
            if (FgField[o + 89] != 0f) continue;
            FgField[o + 89] = PatColOverride ? 1f : 0f;
            FgField[o + 90] = PatColMode;
            FgField[o + 91] = PatColR; FgField[o + 92] = PatColG; FgField[o + 93] = PatColB;
            FgField[o + 94] = PatCol2R; FgField[o + 95] = PatCol2G; FgField[o + 96] = PatCol2B;
            FgField[o + 97] = PatCol3R; FgField[o + 98] = PatCol3G; FgField[o + 99] = PatCol3B;
            FgField[o + 100] = PatCol4R; FgField[o + 101] = PatCol4G; FgField[o + 102] = PatCol4B;
            FgField[o + 103] = PatCol5R; FgField[o + 104] = PatCol5G; FgField[o + 105] = PatCol5B;
            FgField[o + 106] = PatMat;
            FgField[o + 107] = PatMatR; FgField[o + 108] = PatMatG; FgField[o + 109] = PatMatB;
            FgField[o + 110] = PatMatTint;
        }
    }

    internal const float LegacyTextReferenceHeight = 1080f;

    internal void MigrateTextSize()
    {
        if (Texts == null) return;
        foreach (var t in Texts)
            if (t != null && t.Size > 1f) t.Size = t.Size / LegacyTextReferenceHeight;
    }

    private void MigrateElem()
    {
        int want = 8 * ElemStride;
        if (Elem != null && Elem.Length == want) return;
        int have = Elem?.Length ?? 0;
        int old = have == 128 ? 16 : (have == 160 ? 20 : 0);
        Elem = PackedArray.Widen(old > 0 ? Elem : null,
                                 length: want, blocks: 8,
                                 oldStride: old > 0 ? old : ElemStride,
                                 newStride: ElemStride, copyPerBlock: old > 0 ? old : 0);
    }

    public int ElemFlagsOf(int slot) => (int)(Elem[slot * ElemStride + ElemFlags] + 0.5f);
    public void SetElemFlags(int slot, int v) => Elem[slot * ElemStride + ElemFlags] = v;

    public bool ElemFlag(int slot, int bit) => (ElemFlagsOf(slot) & bit) != 0;
    public void SetElemFlag(int slot, int bit, bool on)
        => SetElemFlags(slot, on ? (ElemFlagsOf(slot) | bit) : (ElemFlagsOf(slot) & ~bit));

    public int ElemFit(int slot) => (ElemFlagsOf(slot) >> ElemFitShift) & 3;
    public void SetElemFit(int slot, int fit)
        => SetElemFlags(slot, (ElemFlagsOf(slot) & ~(3 << ElemFitShift)) | ((fit & 3) << ElemFitShift));

    public int ElemMasks(int slot)
        => (((ElemFlagsOf(slot) >> ElemMaskShift) & 255) << 3)
         | (((ElemFlagsOf(slot) >> ElemMaskModeShift) & 3) << ZoneBits.MaskModeShift);
    public void SetElemMasks(int slot, int zoneBits)
        => SetElemFlags(slot, (ElemFlagsOf(slot) & ~(255 << ElemMaskShift) & ~(3 << ElemMaskModeShift))
                            | ((ZoneBits.MaskPart(zoneBits) >> 3) << ElemMaskShift)
                            | (ZoneBits.MaskMode(zoneBits) << ElemMaskModeShift));

    public void CopyElemSlot(int from, int to)
    {
        if (from == to || from < 0 || to < 0 || from >= 8 || to >= 8) return;
        Array.Copy(Elem, from * ElemStride, Elem, to * ElemStride, ElemStride);
        if (ElemImages != null && from < ElemImages.Length && to < ElemImages.Length)
            ElemImages[to] = ElemImages[from];
        _followPose[to * 4] = float.NaN;
    }

    public void ClearElemSlot(int slot)
    {
        if (slot < 0 || slot >= 8) return;
        Array.Clear(Elem, slot * ElemStride, ElemStride);
        if (ElemImages != null && slot < ElemImages.Length) ElemImages[slot] = "";
        _followPose[slot * 4] = float.NaN;
    }

    public const int ElemDepth = 19;
    public const int ElemFollow = 23;
    private readonly float[] _followPose = NewFollowPoses();
    private static float[] NewFollowPoses() { var a = new float[8 * 4]; Array.Fill(a, float.NaN); return a; }

    public int ElemFollowMask(int slot)
    {
        int v = (int)(Elem[slot * ElemStride + ElemFollow] + 0.5f) - 1;
        return v >= 0 && v < MaskCount ? v : -1;
    }

    public void SetElemFollowMask(int slot, int mask)
    {
        Elem[slot * ElemStride + ElemFollow] = mask >= 0 && mask < MaskCount ? mask + 1 : 0f;
        _followPose[slot * 4] = float.NaN;
    }

    public void ReanchorElemFollowers() => Array.Fill(_followPose, float.NaN);

    public bool SyncElemFollowers(float asp)
    {
        bool moved = false;
        float a = Math.Max(asp, 1e-4f);
        for (int slot = 0; slot < 8; slot++)
        {
            int m = ElemFollowMask(slot), b = slot * ElemStride, f = slot * 4;
            if (m < 0 || Elem[b] < 0.5f || !MaskPlaceable(MaskMode(m))) { _followPose[f] = float.NaN; continue; }
            float cx = MaskCx(m), cy = MaskCy(m), size = MaskSize(m), ang = MaskAngle(m);
            float pcx = _followPose[f], pcy = _followPose[f + 1], psz = _followPose[f + 2], pang = _followPose[f + 3];
            _followPose[f] = cx; _followPose[f + 1] = cy; _followPose[f + 2] = size; _followPose[f + 3] = ang;
            if (float.IsNaN(pcx) || (pcx == cx && pcy == cy && psz == size && pang == ang)) continue;

            float turn = ang - pang, s = psz > 1e-5f ? size / psz : 1f;
            float c = MathF.Cos(turn), sn = MathF.Sin(turn);
            float ox = (0.5f + Elem[b + 1] - pcx) * a, oy = (0.5f - Elem[b + 2]) - pcy;
            float rx = (ox * c - oy * sn) * s, ry = (ox * sn + oy * c) * s;
            Elem[b + 1] = cx + rx / a - 0.5f;
            Elem[b + 2] = 0.5f - (cy + ry);
            float rot = Elem[b + 5] + turn;
            rot -= MathF.Tau * MathF.Floor((rot + MathF.PI) / MathF.Tau);
            Elem[b + 5] = rot;
            Elem[b + 3] *= s;
            if (Elem[b + 15] > 0.001f) Elem[b + 15] *= s;
            moved = true;
        }
        return moved;
    }
}

public sealed class TextMarker
{
    public string Text { get; set; } = "Text";
    public float X { get; set; } = 0.5f;
    public float Y { get; set; } = 0.5f;
    public float Size { get; set; } = 0.06f;
    public float R { get; set; } = 1f;
    public float G { get; set; } = 1f;
    public float B { get; set; } = 1f;
    public float A { get; set; } = 1f;
    public int Align { get; set; } = 1;
    public bool Outline { get; set; } = true;
    public string Font { get; set; } = "";
    public bool Bold { get; set; }
    public bool Italic { get; set; }
    public float OutlineWidth { get; set; } = 0.10f;
    public float OutlineR { get; set; }
    public float OutlineG { get; set; }
    public float OutlineB { get; set; }

    public float LineHeight { get; set; } = 1.15f;
    public float Tracking { get; set; }
    public float Rotation { get; set; }

    public float ShadowAmount { get; set; }
    public float ShadowDist { get; set; } = 0.06f;
    public float ShadowAngle { get; set; } = 1.05f;
    public float ShadowSoft { get; set; } = 0.06f;
    public float ShadowR { get; set; }
    public float ShadowG { get; set; }
    public float ShadowB { get; set; }

    public float Plate { get; set; }
    public float PlateR { get; set; }
    public float PlateG { get; set; }
    public float PlateB { get; set; }
    public float PlatePad { get; set; } = 0.35f;
    public float PlateRound { get; set; } = 0.30f;
    public float PlateExtend { get; set; }
    public float PlateFade { get; set; }

    private static readonly System.Reflection.PropertyInfo[] KeyProps =
        System.Linq.Enumerable.ToArray(
            System.Linq.Enumerable.OrderBy(
                System.Linq.Enumerable.Where(typeof(TextMarker).GetProperties(), p => p.CanRead),
                p => p.Name, StringComparer.Ordinal));

    private static readonly System.Reflection.PropertyInfo[] CopyProps =
        System.Linq.Enumerable.ToArray(
            System.Linq.Enumerable.Where(typeof(TextMarker).GetProperties(), p => p.CanRead && p.CanWrite));

    public TextMarker Clone()
    {
        var copy = new TextMarker();
        foreach (var p in CopyProps) p.SetValue(copy, p.GetValue(this));
        return copy;
    }

    public string PixelKey(float pxSize)
    {
        var sb = new System.Text.StringBuilder(128);
        sb.Append(pxSize.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
        foreach (var p in KeyProps)
        {
            sb.Append('|');
            sb.Append(Convert.ToString(p.GetValue(this), System.Globalization.CultureInfo.InvariantCulture));
        }
        return sb.ToString();
    }

    public float Yaw { get; set; }

    public string Box { get; set; } = "";
    public int BoxSkin { get; set; }
    public string Speaker { get; set; } = "";
    public int BoxIcon { get; set; } = 1;

    public bool HasContent() => !string.IsNullOrEmpty(Text) || !string.IsNullOrEmpty(Box);

    public const float DialogueSize100 = 180f / 1080f;
}

