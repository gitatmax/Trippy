using System.Collections.Generic;
using UnityEngine;

namespace Trippy;

internal static class TripAction
{
    // Finds every player within range of the local player and forces them into
    // the tumble (ragdoll-fall) state - the same state the game already puts a
    // player in when knocked over (e.g. a jump-roll body check). PlayerTumble
    // handles replicating that over the network itself. We go through
    // TumbleRequest rather than TumbleSet: on the host it applies the tumble
    // directly, and on a guest it sends TumbleRequestRPC to the host, whose
    // vanilla game then fires TumbleSetRPC to every client. Either way nobody
    // else needs the mod installed - not the host, not the tripped player.
    public static int TripNearby(float range, bool includeSelf)
    {
        if (!PlayerReflection.Ready)
            return 0;

        PlayerAvatar? local = SemiFunc.PlayerAvatarLocal();
        if (local == null)
            return 0;

        List<PlayerAvatar> nearby = SemiFunc.PlayerGetAllPlayerAvatarWithinRange(range, local.transform.position);

        int tripped = 0;
        foreach (PlayerAvatar avatar in nearby)
        {
            if (avatar == null)
                continue;
            if (avatar == local && !includeSelf)
                continue;
            if (PlayerReflection.IsDead(avatar))
                continue;
            if (PlayerReflection.IsTumbling(avatar))
                continue;

            PlayerTumble? tumble = PlayerReflection.GetTumble(avatar);
            if (tumble == null)
                continue;

            tumble.TumbleRequest(true, false);
            tripped++;
        }

        return tripped;
    }
}
