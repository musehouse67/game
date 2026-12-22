using UnityEngine;

// Single source of tuning numbers for the Zone 1 slice (ICE-RIVER-BUILD.md).
// Static class instead of a ScriptableObject asset: same one-file rule,
// no asset-authoring step needed in batchmode. Onkey owns these values.
public static class SliceConfig
{
    public const int Cols = 10;
    public const int Rows = 15;
    public const int CellCount = Cols * Rows; // 150
    public const float CellSize = 1.0f;
    public const int LayoutSeed = 20261222;

    // Exact deck (build-20)
    public const int NormalCount = 118;
    public const int ThickCount = 18;
    public const int CrystalCount = 8;
    public const int PressureCount = 6;
    public const int TutorialCells = 20;      // first 20 all Normal
    public const int ThickFromId = 21;
    public const int CrystalFromId = 41;
    public const int PressureFromId = 61;

    // Drag / propagation (build-02/04)
    public const float SampleSpacing = 0.18f;
    public const float SubStep = 0.1f;
    public static readonly float[] BreakRadius = { 0.9f, 1.05f, 1.2f, 1.3f };   // cells
    public static readonly int[] StrokeCellCap = { 24, 30, 36, 40 };
    public const float PropOrthDecay = 0.72f;
    public const float PropDiagDecay = 0.50f;
    public const float PropDamageThreshold = 0.55f;
    public const float PropContinueThreshold = 0.30f;
    public const int PropMaxRadius = 4;
    public const int PropMaxTouchedPerSegment = 28;
    public const int ChainMaxDepth = 3;
    public const int ChainBatchCap = 12;
    public const float CrackRingDelayPerCell = 0.04f;
    public const float CrackRingDelayCap = 0.16f;

    // Economy (build-19): shards only from breaking cells
    public static readonly int[] WidthCost = { 12, 35, 80 };
    public static readonly int[] LineCost = { 10, 30, 70 };
    public static readonly int[] BoatCost = { 25, 60, 120 };
    public static readonly float[] BoatRatePerMin = { 0f, 8f, 14f, 20f };
    public const int BoatUnlockManualBreaks = 50;
    public const int StrokeChainBonusEvery = 10;
    public const int StrokeChainBonusCap = 3;
    public const int CompleteBonusShards = 50;

    // Automation triple lock (build-16)
    public const float AutoShareCap = 0.75f;
    public const int BoatFrontierManhattan = 6;
    public const float BoatIdleStopSeconds = 5f;
    public const float BoatChargeSeconds = 0.8f;
    public const float BoatMoveSpeed = 2.5f; // cells/s

    // Chunks (build-05/23)
    public const int ChunkPoolSize = 96;
    public const float ChunkDriftSpeed = 0.55f;
    public const float ChunkCollectZ = Rows + 1.1f;
    public const float ChunkDespawnSeconds = 28f;

    // Camera (build-07)
    public const float CamPitch = 55f;
    public const float CamOrthoStart = 6.0f;
    public const float CamOrthoMid = 6.8f;
    public const float CamOrthoEnd = 7.5f;
    public const float CamFrontierLead = 1.8f;
    public const float CamMinZ = 4.5f;
    public const float CamMaxZ = 13.5f;
    public const float ShakeChainThreshold = 8f;
    public const float ShakeAmp = 0.04f;
    public const float ShakeAmpCap = 0.06f;

    // Combo (build-22)
    public const float ComboWindow = 2.0f;

    // Palette (build-12)
    public static readonly Color IceNormal = Hex(0xDFF3F7);
    public static readonly Color IceThick = Hex(0xA9D6E8);
    public static readonly Color IceCrystal = Hex(0x7FE7DC);
    public static readonly Color IcePressure = Hex(0xF2D8A7);
    public static readonly Color IceCracked = Hex(0xBFE6EF);
    public static readonly Color CrackLine = Hex(0x1D4E5F);
    public static readonly Color WaterDeep = Hex(0x0B3542);
    public static readonly Color WaterOpen = Hex(0x14707E);
    public static readonly Color PreviewAmber = Hex(0xFFC94D);
    public static readonly Color PreviewInvalid = Hex(0xFF6B5E);
    public static readonly Color ShardColor = Hex(0x7FE7DC);
    public static readonly Color BankColor = Hex(0x5E7A72);
    public static readonly Color SkyColor = Hex(0xCFE8EE);
    public static readonly Color HudText = Hex(0x102A33);
    public static readonly Color BoatColor = Hex(0xFFC94D);

    static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);
}
