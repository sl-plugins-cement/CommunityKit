using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerRoles.Spectating;

namespace CommunityKit;

internal static class Players
{
    /// <summary>A connected, authenticated human: not the host, a dummy or an NPC.</summary>
    public static bool IsReal(Player? player) =>
        player != null && player.IsPlayer && !player.IsHost && !player.IsDummy && !player.IsNpc
        && !string.IsNullOrWhiteSpace(player.UserId);

    /// <summary>Real players who have finished joining.</summary>
    public static IEnumerable<Player> Real => Player.ReadyList.Where(IsReal);

    /// <summary>
    /// Real spectators watching <paramref name="target"/> that the target may know about. OverwatchRole is a
    /// SpectatorRole, so Overwatch staff would otherwise be counted; spectators hidden with setspectatable stay
    /// hidden too.
    /// </summary>
    public static int CountVisibleSpectators(Player target)
    {
        int count = 0;
        foreach (Player spectator in Player.ReadyList)
        {
            if (spectator != target && IsReal(spectator) && spectator.Role != RoleTypeId.Overwatch && spectator.IsSpectatable
                && target.ReferenceHub.IsSpectatedBy(spectator.ReferenceHub))
            {
                count++;
            }
        }

        return count;
    }
}
