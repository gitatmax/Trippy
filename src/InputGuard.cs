using System;
using System.Reflection;
using HarmonyLib;

namespace Trippy;

// R.E.P.O. has an in-game text chat, and the game does not tell mods when it's
// open - a plugin reading Keyboard.current directly still sees every keystroke
// typed into it. Without this check, binding TripKey to any letter means typing
// that letter in chat trips everyone nearby.
//
// ChatManager isn't something we want to hard-depend on, so it's resolved
// entirely through reflection, accepting either a field or a property for each
// member. If the game renames any of it, the guard quietly turns itself off
// rather than breaking the mod.
internal static class InputGuard
{
    private static readonly Type? ChatManagerType = AccessTools.TypeByName("ChatManager");

    private static readonly Func<object?, object?>? GetInstance =
        MemberGetter(ChatManagerType, "instance");

    // Newer builds expose a bool; older ones a chatState enum. Support both.
    private static readonly Func<object?, object?>? GetChatActive =
        MemberGetter(ChatManagerType, "chatActive");
    private static readonly Func<object?, object?>? GetChatState =
        MemberGetter(ChatManagerType, "chatState");

    public static bool Available =>
        GetInstance != null && (GetChatActive != null || GetChatState != null);

    // True while the player is typing in the game's chat box.
    public static bool IsTyping()
    {
        if (!Available)
            return false;

        try
        {
            object? instance = GetInstance!(null);
            if (instance == null)
                return false;

            if (GetChatActive != null)
                return GetChatActive(instance) is bool active && active;

            // chatState is an enum whose first (0) value is the inactive one.
            object? state = GetChatState!(instance);
            return state != null && Convert.ToInt32(state) != 0;
        }
        catch (Exception)
        {
            // A member that exists but isn't shaped how we expect shouldn't take
            // the mod down; just stop guarding.
            return false;
        }
    }

    // Resolves `name` on `type` as either a field or a property, returning a
    // getter that takes the instance (null for static members).
    private static Func<object?, object?>? MemberGetter(Type? type, string name)
    {
        if (type == null)
            return null;

        FieldInfo? field = AccessTools.Field(type, name);
        if (field != null)
            return instance => field.GetValue(instance);

        PropertyInfo? property = AccessTools.Property(type, name);
        MethodInfo? getter = property?.GetGetMethod(nonPublic: true);
        if (getter != null)
            return instance => getter.Invoke(instance, null);

        return null;
    }
}
