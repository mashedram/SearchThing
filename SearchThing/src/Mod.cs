using BoneLib;
using LabFusion.Utilities;
using SearchThing;
using MelonLoader;
using SearchThing.Patches;
using SearchThing.Patches.Compatibility;
using SearchThing.Presets;
using SearchThing.Presets.Data;
using SearchThing.Search.Database;
using SearchThing.Search.Search;
using SearchThing.Util;
using UnityEngine;

[assembly: MelonInfo(typeof(Mod), "SearchThing", "0.5.0", "Mash")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]

namespace SearchThing;

public class Mod : MelonMod
{
    public static bool IsFusionLoaded;
    public static ModPlatform Platform;

    public override void OnInitializeMelon()
    {
        IsFusionLoaded = FindMelon("LabFusion", "Lakatrazz") != null;
        Platform = Application.platform switch
        {
            RuntimePlatform.WindowsPlayer => ModPlatform.Windows,
            RuntimePlatform.Android => ModPlatform.Android,
            _ => throw new NotSupportedException($"Platform {Application.platform} is not supported by SearchThing.")
        };

        CrateDatabaseManager.Initialize(UserData.DatabasePath);
        Hooking.OnWarehouseReady += OnWarehouseReady;
    }

    /// <summary>
    /// Separate method to prevent loading errors if Fusion is not present.
    /// </summary>
    private static void HookFusion()
    {
        FusionNetworkSpawnPatch.TryInitialize();
        MultiplayerHooking.OnTargetLevelLoaded += () =>
        {
            SpawnGunPatches.ClearSelectedCrate();
            BodylogAccessor.ClearCordDeviceCache();
        };
    }
    
    private static void OnWarehouseReady()
    {
        SearchManager.InitializeSearchThread();
        PresetManager.LoadPresets();
        
        // Migrate old presets to the new folder
        OldPresetDataLoader.Migrate();

        if (IsFusionLoaded)
        {
            HookFusion();
        }
    }

    public override void OnUpdate()
    {
        CrateDatabaseManager.Update();
    }

    public override void OnDeinitializeMelon()
    {
        PresetManager.SavePresets();
        SearchManager.ShutdownSearchThread();
        CrateDatabaseManager.Dispose();
    }
}