using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.InputSystem;

namespace Trippy;

// Parses the TripKey config string into something we can test each frame.
//
// Accepts a bare key name ("G", "Semicolon", "F9") or a key with any number of
// modifiers ("Ctrl+G", "LeftAlt+Shift+T"). Key names are UnityEngine.InputSystem
// .Key enum values, matched case-insensitively.
//
// A bare "Ctrl"/"Shift"/"Alt" modifier accepts either side of the keyboard;
// naming a side explicitly ("LeftShift+G") requires that exact key.
internal sealed class KeyCombo
{
    private readonly Key _key;
    private readonly Key[][] _modifiers;

    private KeyCombo(Key key, Key[][] modifiers)
    {
        _key = key;
        _modifiers = modifiers;
    }

    // Modifier aliases -> the key(s) that satisfy them. Multiple keys means
    // "either side counts".
    private static readonly Dictionary<string, Key[]> ModifierAliases =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["ctrl"] = new[] { Key.LeftCtrl, Key.RightCtrl },
            ["control"] = new[] { Key.LeftCtrl, Key.RightCtrl },
            ["shift"] = new[] { Key.LeftShift, Key.RightShift },
            ["alt"] = new[] { Key.LeftAlt, Key.RightAlt },
        };

    public static bool TryParse(string? value, out KeyCombo combo, out string error)
    {
        combo = null!;
        error = "";

        string[] parts = (value ?? "")
            .Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Trim())
            .Where(p => p.Length > 0)
            .ToArray();

        if (parts.Length == 0)
        {
            error = "no key name given";
            return false;
        }

        // Everything before the last segment is a modifier; the last segment is
        // the key that actually triggers the trip.
        var modifiers = new List<Key[]>();
        for (int i = 0; i < parts.Length - 1; i++)
        {
            if (ModifierAliases.TryGetValue(parts[i], out Key[]? alias))
            {
                modifiers.Add(alias);
            }
            else if (Enum.TryParse(parts[i], true, out Key modifierKey) && modifierKey != Key.None)
            {
                modifiers.Add(new[] { modifierKey });
            }
            else
            {
                error = $"'{parts[i]}' is not a modifier (Ctrl/Shift/Alt) or a UnityEngine.InputSystem.Key name";
                return false;
            }
        }

        string keyName = parts[parts.Length - 1];
        if (!Enum.TryParse(keyName, true, out Key key) || key == Key.None)
        {
            error = $"'{keyName}' is not a UnityEngine.InputSystem.Key name";
            return false;
        }

        combo = new KeyCombo(key, modifiers.ToArray());
        return true;
    }

    // True on the frame the key goes down with every modifier already held.
    public bool WasPressedThisFrame(Keyboard keyboard)
    {
        if (!keyboard[_key].wasPressedThisFrame)
            return false;

        foreach (Key[] alternatives in _modifiers)
        {
            if (!alternatives.Any(k => keyboard[k].isPressed))
                return false;
        }

        return true;
    }

    public override string ToString() =>
        string.Join("+", _modifiers.Select(m => m[0].ToString()).Append(_key.ToString()));
}
