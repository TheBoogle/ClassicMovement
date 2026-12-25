using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using EFT;
using OldTarkovMovement.Patches;
using SPTushonka.Common.Http;
using SPTushonka.Reflection.Patching;
using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OldTarkovMovement;

/// <summary>
/// The settings the server sends to the client. Kept in sync with
/// the <c>OldTarkovMovementConfig</c> on the server mod.
/// </summary>
public class OldTarkovMovementConfig
{
    // The defaults match the settings.jsonc the server ships with, so a mod that
    // cannot reach the server still behaves like the stock configuration.
    public bool NostalgiaMode { get; set; }
    public bool DoesAimingSlowYouDown { get; set; } = true;
    public bool QuickTilting { get; set; } = true;
    public bool NoInertia { get; set; } = true;
    public bool BotsUseOldMovement { get; set; } = true;
    public bool DoBushesSlowYouDown { get; set; }
    public bool RemoveJitteryRotation { get; set; }
}

[BepInPlugin("com.boogle.classicmovement", "Classic Movement", "2.0.0")]
[BepInDependency("com.sptushonka.core")]
public class Plugin : BasePlugin
{
    public static ManualLogSource LogSource;

    public static OldTarkovMovementConfig ModConfig = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    public override void Load()
    {
        LogSource = Log;

        ModConfig = FetchConfig();

        if (ModConfig.NostalgiaMode)
        {
            LogSource.LogWarning("NostalgiaMode (old animations) is no longer supported on SPT 5.0, ignoring it.");
        }

        // No inertia is the heart of the mod: replace the modern movement states with the old ones.
        if (ModConfig.NoInertia)
        {
            Enable(new StateReplacer());
        }

        Enable(new SmoothSpeedFix());

        if (!ModConfig.DoBushesSlowYouDown)
        {
            Enable(new BushSpeedStateRemover());
        }

        if (ModConfig.QuickTilting)
        {
            Enable(new OldTiltingFix());
        }

        if (ModConfig.RemoveJitteryRotation)
        {
            EFTHardSettings.Instance.TRANSFORM_ROTATION_LERP_SPEED = 1000f;

            Enable(new RemoveJitteryRotationPatch());
            Enable(new RemoveStupidMotionSicknessBSGMade());
        }

        if (IL2CPPChainloader.Instance.Plugins.ContainsKey("com.fika.core"))
        {
            Enable(new FikaStateEnterPatch());
            Enable(new FikaStateExitPatch());
        }

        Enable(new AimingSlowdownPatch());

        ModulePatch.Summarise("Classic Movement");

        LogSource.LogInfo("Completed: Classic Movement");
    }

    private static void Enable(ModulePatch patch)
    {
        try
        {
            patch.Enable();
        }
        catch (Exception ex)
        {
            LogSource.LogError($"Failed to enable patch {patch.GetType().Name}: {ex}");
        }
    }

    private static OldTarkovMovementConfig FetchConfig()
    {
        try
        {
            var json = RequestHandler.GetJson("/ClassicMovement/GetConfig");

            var config = Deserialize(json);

            if (config is null)
            {
                LogSource.LogError("The server returned an empty Classic Movement config, using defaults.");
                return new OldTarkovMovementConfig();
            }

            return config;
        }
        catch (Exception ex)
        {
            LogSource.LogError($"Could not read the Classic Movement config from the server, using defaults: {ex.Message}");
            return new OldTarkovMovementConfig();
        }
    }

    private static OldTarkovMovementConfig Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        // SPT routers hand strings back as JSON, which can leave the payload double encoded.
        var trimmed = json.Trim();

        if (trimmed.StartsWith("\"", StringComparison.Ordinal))
        {
            var inner = JsonSerializer.Deserialize<string>(trimmed);

            if (!string.IsNullOrWhiteSpace(inner))
            {
                return JsonSerializer.Deserialize<OldTarkovMovementConfig>(inner, JsonOptions);
            }
        }

        return JsonSerializer.Deserialize<OldTarkovMovementConfig>(trimmed, JsonOptions);
    }
}
