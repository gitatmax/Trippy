using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine.InputSystem;

namespace Trippy;

// Press a key to force every nearby player into R.E.P.O.'s existing tumble
// (knocked-over/ragdoll) state, the same state a jump-roll body check puts
// them in. Anyone can trip anyone: only the player pressing the key needs this
// installed - PlayerTumble replicates the resulting fall to every client on
// its own (guests route the request through the host, see TripAction).
[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    // Kept off the letters vanilla R.E.P.O. already claims - T opens the chat
    // box - while staying reachable from WASD.
    private const string DefaultTripKey = "G";

    internal static ManualLogSource Log = null!;
    internal static ConfigEntry<string> TripKeyName = null!;
    internal static ConfigEntry<float> Range = null!;
    internal static ConfigEntry<float> Cooldown = null!;
    internal static ConfigEntry<bool> IncludeSelf = null!;
    internal static ConfigEntry<bool> IgnoreWhileTyping = null!;

    private KeyCombo _tripKey = null!;
    private float _cooldownTimer;

    private void Awake()
    {
        Log = Logger;

        TripKeyName = Config.Bind(
            "General",
            "TripKey",
            DefaultTripKey,
            "Key that trips nearby players. Any UnityEngine.InputSystem.Key name (e.g. G, " +
            "Semicolon, F9), optionally with modifiers (e.g. Ctrl+G, LeftAlt+Shift+T). " +
            "Applies as soon as it's changed - no restart needed.");

        Range = Config.Bind(
            "General",
            "Range",
            6f,
            new ConfigDescription(
                "How far from you (in meters) other players get tripped.",
                new AcceptableValueRange<float>(1f, 25f)));

        Cooldown = Config.Bind(
            "General",
            "Cooldown",
            1.5f,
            new ConfigDescription(
                "Minimum seconds between trips, so holding/mashing the key doesn't spam RPCs.",
                new AcceptableValueRange<float>(0f, 10f)));

        IncludeSelf = Config.Bind(
            "General",
            "IncludeSelf",
            false,
            "If true, you also trip yourself along with anyone nearby.");

        IgnoreWhileTyping = Config.Bind(
            "General",
            "IgnoreWhileTyping",
            true,
            "If true, the trip key does nothing while the in-game chat box is open, so " +
            "typing a message can't trip the lobby.");

        ApplyTripKey();
        // Re-read the binding whenever it changes, so editing the .cfg (or using
        // an in-game config manager) takes effect without relaunching the game.
        TripKeyName.SettingChanged += (_, _) => ApplyTripKey();

        if (IgnoreWhileTyping.Value && !InputGuard.Available)
            Log.LogWarning("Couldn't find the game's ChatManager, so IgnoreWhileTyping can't do anything - " +
                           "the trip key will also fire while typing in chat. Bind TripKey to a function key " +
                           "or a modifier combo if that's a problem.");

        if (!PlayerReflection.Ready)
            Log.LogWarning("PlayerAvatar's tumble/isTumbling/deadSet fields weren't found; a game update likely " +
                            "renamed them. Trippy will stay loaded but do nothing.");

        Log.LogInfo($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} loaded. Press {_tripKey} to trip nearby players.");
    }

    // Parses TripKey, keeping the previously working binding (or the default, at
    // startup) if the new value doesn't make sense.
    private void ApplyTripKey()
    {
        if (KeyCombo.TryParse(TripKeyName.Value, out KeyCombo parsed, out string error))
        {
            _tripKey = parsed;
            return;
        }

        if (_tripKey == null)
        {
            KeyCombo.TryParse(DefaultTripKey, out _tripKey, out _);
            Log.LogWarning($"Invalid TripKey '{TripKeyName.Value}' ({error}); using {_tripKey} instead.");
        }
        else
        {
            Log.LogWarning($"Invalid TripKey '{TripKeyName.Value}' ({error}); keeping {_tripKey}.");
        }
    }

    private void Update()
    {
        if (_cooldownTimer > 0f)
        {
            _cooldownTimer -= UnityEngine.Time.deltaTime;
            return;
        }

        Keyboard? keyboard = Keyboard.current;
        if (keyboard == null || _tripKey == null)
            return;

        if (!_tripKey.WasPressedThisFrame(keyboard))
            return;

        if (IgnoreWhileTyping.Value && InputGuard.IsTyping())
            return;

        int tripped = TripAction.TripNearby(Range.Value, IncludeSelf.Value);
        _cooldownTimer = Cooldown.Value;

        if (tripped > 0)
            Log.LogInfo($"Tripped {tripped} nearby player(s).");
    }
}
