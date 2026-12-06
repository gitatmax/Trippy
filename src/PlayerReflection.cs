using System.Reflection;
using HarmonyLib;

namespace Trippy;

// PlayerAvatar.tumble / isTumbling / deadSet are internal ("assembly") fields
// in the shipped game - the R.E.P.O.GameLibs.Steam reference assembly we
// build against is publicized so they *look* public at compile time, but
// touching them directly at runtime throws FieldAccessException (see the same
// note in SlowerMonsters/EnemyMovementPatches.cs). We read them through
// reflection instead, resolved once at startup so a missing field disables
// the mod cleanly instead of crashing every frame.
internal static class PlayerReflection
{
    private static readonly FieldInfo? TumbleField = AccessTools.Field(typeof(PlayerAvatar), "tumble");
    private static readonly FieldInfo? IsTumblingField = AccessTools.Field(typeof(PlayerAvatar), "isTumbling");
    private static readonly FieldInfo? DeadSetField = AccessTools.Field(typeof(PlayerAvatar), "deadSet");

    public static bool Ready => TumbleField != null && IsTumblingField != null && DeadSetField != null;

    public static PlayerTumble? GetTumble(PlayerAvatar avatar) =>
        TumbleField?.GetValue(avatar) as PlayerTumble;

    public static bool IsTumbling(PlayerAvatar avatar) =>
        IsTumblingField != null && (bool)IsTumblingField.GetValue(avatar)!;

    public static bool IsDead(PlayerAvatar avatar) =>
        DeadSetField != null && (bool)DeadSetField.GetValue(avatar)!;
}
