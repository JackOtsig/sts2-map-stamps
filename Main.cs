using System.Reflection;
using HarmonyLib;
using StsLogger = MegaCrit.Sts2.Core.Logging.Logger;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace Sts2MapStamps;

/// <summary>
/// Save map drawings as stamps and paste them repeatedly.
///
/// Why this needs no network code: NMapDrawings' public API is all *Local methods
/// (BeginLineLocal / UpdateCurrentLinePositionLocal / StopLineLocal), i.e. the local-input entry
/// points, and each one queues a NetMapDrawingEvent internally. Replaying a stamp through them
/// therefore syncs to co-op peers exactly like hand-drawing does - no custom messages, no BaseLib.
/// </summary>
[ModInitializer(nameof(Initialize))]
public static class Main
{
    public const string ModId = "Sts2MapStamps";
    public const string Version = "0.10.0";
    public const string VerifiedAgainstGameVersion = "0.111.1";

    public static StsLogger Logger { get; } = new(ModId, LogType.Generic);

    public static void Initialize()
    {
        try
        {
            // Fail closed if a patch target moved, rather than binding something half-working.
            if (!Patches.DrawingRecorder.Resolve(out string? recorderError))
            {
                Logger.Error($"{ModId} {Version} disabled: {recorderError}. " +
                             $"Verified against game {VerifiedAgainstGameVersion}.");
                return;
            }
            if (!Patches.MapToolbarButtons.Resolve(out string? uiError))
            {
                Logger.Error($"{ModId} {Version} disabled: {uiError}. " +
                             $"Verified against game {VerifiedAgainstGameVersion}.");
                return;
            }

            // The compendium entry is optional: if that anchor moved we still want the map
            // toolbar half working, so this one only warns.
            if (!Patches.CompendiumButton.Resolve(out string? compendiumError))
                Logger.Warn($"No compendium Stamps button: {compendiumError}. " +
                            "The map toolbar buttons still work.");

            StampLibrary.Load();
            new Harmony(ModId).PatchAll(Assembly.GetExecutingAssembly());
            Logger.Info($"{ModId} {Version} initialised. Stamps: {StampLibrary.FilePath}");
        }
        catch (Exception ex)
        {
            Logger.Error($"{ModId} failed to initialise: {ex}");
        }
    }
}
