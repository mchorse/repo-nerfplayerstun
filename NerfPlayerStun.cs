using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace NerfPlayerStun;

[BepInPlugin("McHorse.NerfPlayerStun", "NerfPlayerStun", "1.0")]
public class NerfPlayerStun : BaseUnityPlugin
{
    internal static ConfigEntry<float> StunLimit { get; private set; } = null!;
    internal static NerfPlayerStun Instance { get; private set; } = null!;
    internal new static ManualLogSource Logger => Instance._logger;
    private ManualLogSource _logger => base.Logger;
    internal Harmony? Harmony { get; set; }

    private void Awake()
    {
        Instance = this;

        StunLimit = Config.Bind(
            "General",
            "Stun Limit",
            10f,
            new ConfigDescription("Maximum allowed tumble override duration in seconds.", new AcceptableValueRange<float>(0f, 10f))
        );
        
        // Prevent the plugin from being deleted
        this.gameObject.transform.parent = null;
        this.gameObject.hideFlags = HideFlags.HideAndDontSave;

        Patch();

        Logger.LogInfo($"{Info.Metadata.GUID} v{Info.Metadata.Version} has loaded!");
    }

    internal void Patch()
    {
        Harmony ??= new Harmony(Info.Metadata.GUID);
        Harmony.PatchAll();
    }

    internal void Unpatch()
    {
        Harmony?.UnpatchSelf();
    }
}

[HarmonyPatch(typeof(PlayerTumble), nameof(PlayerTumble.TumbleOverrideTime))]
internal static class PlayerTumble_TumbleOverrideTime_Patch
{
    private static void Prefix(ref float _time)
    {
        _time = Mathf.Clamp(_time, 0f, NerfPlayerStun.StunLimit.Value);
    }
}

[HarmonyPatch(typeof(PlayerTumble), nameof(PlayerTumble.TumbleSetRPC))]
internal static class PlayerTumble_TumbleSetRPC_Patch
{
    private static void Postfix(bool _isTumbling)
    {
        if (!_isTumbling || PlayerController.instance == null)
        {
            return;
        }

        float maxDelay = NerfPlayerStun.StunLimit.Value;

        if (PlayerController.instance.tumbleInputDisableTimer > maxDelay)
        {
            PlayerController.instance.tumbleInputDisableTimer = maxDelay;
        }
    }
}