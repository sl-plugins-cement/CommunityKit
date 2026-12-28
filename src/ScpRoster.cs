using System;
using System.Collections.Generic;
using LabApi.Features.Wrappers;
using MapGeneration;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp079;
using PlayerRoles.PlayableScps.Scp079.Cameras;

namespace CommunityKit;

/// <summary>One SCP's status for a team panel. SCP-079 has no body, so it has no vitals.</summary>
internal readonly struct ScpStatus
{
    public ScpStatus(Player player, RoleTypeId role, bool isComputer, int health, int maxHealth, int humeShield, FacilityZone zone,
        int aux = 0, int maxAux = 0)
    {
        Player = player;
        Role = role;
        IsComputer = isComputer;
        Health = health;
        MaxHealth = maxHealth;
        HumeShield = humeShield;
        Zone = zone;
        Aux = aux;
        MaxAux = maxAux;
    }

    public Player Player { get; }
    public RoleTypeId Role { get; }
    public bool IsComputer { get; }
    public int Health { get; }
    public int MaxHealth { get; }
    public int HumeShield { get; }
    /// <summary>Where the SCP is; for SCP-079, the zone of the camera it is using.</summary>
    public FacilityZone Zone { get; }
    /// <summary>SCP-079's auxiliary power and its current tier's maximum; zero for other SCPs.</summary>
    public int Aux { get; }
    public int MaxAux { get; }
}

/// <summary>One SCP-079 generator: where it stands and whether it is engaged or counting down.</summary>
internal readonly struct GeneratorStatus
{
    public GeneratorStatus(string place, bool engaged, bool activating, int secondsLeft)
    {
        Place = place;
        Engaged = engaged;
        Activating = activating;
        SecondsLeft = secondsLeft;
    }

    /// <summary>The room's Chinese name, or "&lt;nearest named room&gt;附近" for a generator in a corridor.</summary>
    public string Place { get; }
    public bool Engaged { get; }
    public bool Activating { get; }
    public int SecondsLeft { get; }
}

internal static class ScpRoster
{
    /// <summary>Every generator this round, in a stable order by place.</summary>
    public static List<GeneratorStatus> Generators()
    {
        var generators = new List<GeneratorStatus>();
        foreach (Generator generator in Generator.List)
        {
            generators.Add(new GeneratorStatus(Place(generator), generator.Engaged, generator.Activating,
                Math.Max(0, (int)generator.RemainingTime)));
        }

        generators.Sort(static (a, b) => string.CompareOrdinal(a.Place, b.Place));
        return generators;
    }

    /// <summary>Corridors are unnamed rooms, so a generator in one is placed by the nearest named room.</summary>
    private static string Place(Generator generator)
    {
        if (generator.Room is Room room && HczRoomName(room.Name) is string name) return name;
        string? nearest = null;
        float best = float.MaxValue;
        foreach (Room candidate in Room.List)
        {
            if (HczRoomName(candidate.Name) is not string label) continue;
            float distance = (candidate.Position - generator.Position).sqrMagnitude;
            if (distance < best)
            {
                best = distance;
                nearest = label;
            }
        }

        return nearest == null ? ZoneName(FacilityZone.HeavyContainment) : nearest + "附近";
    }

    /// <summary>Everyone on the SCP team, dummies included: real SCPs first, then SCP-049-2, in a stable order.</summary>
    public static List<ScpStatus> Collect()
    {
        var roster = new List<ScpStatus>();
        foreach (Player player in Player.ReadyList)
        {
            if (player.IsHost || player.Team != Team.SCPs) continue;
            if (player.RoleBase is Scp079Role computer)
            {
                // Scp079Role.CurrentCamera is gone in 15.0; the camera subroutine exists in both versions.
                Scp079Camera? camera = computer.SubroutineModule.TryGetSubroutine(out Scp079CurrentCameraSync cameraSync)
                    && cameraSync.TryGetCurrentCamera(out Scp079Camera current) ? current : null;
                FacilityZone zone = camera == null ? FacilityZone.None : Camera.Get(camera)?.Room?.Zone ?? FacilityZone.None;
                int aux = 0, maxAux = 0;
                if (computer.SubroutineModule.TryGetSubroutine(out Scp079AuxManager power))
                {
                    aux = power.CurrentAuxFloored;
                    maxAux = (int)power.MaxAux;
                }
                roster.Add(new ScpStatus(player, player.Role, true, 0, 0, 0, zone, aux, maxAux));
            }
            else
            {
                roster.Add(new ScpStatus(player, player.Role, false, (int)Math.Ceiling(player.Health),
                    (int)Math.Ceiling(player.MaxHealth), (int)Math.Ceiling(player.HumeShield), player.Zone));
            }
        }

        roster.Sort(static (a, b) =>
        {
            int order = (a.Role == RoleTypeId.Scp0492).CompareTo(b.Role == RoleTypeId.Scp0492);
            order = order != 0 ? order : ((int)a.Role).CompareTo((int)b.Role);
            return order != 0 ? order : a.Player.PlayerId.CompareTo(b.Player.PlayerId);
        });
        return roster;
    }

    public static string RoleName(RoleTypeId role) => role switch
    {
        RoleTypeId.Scp173 => "SCP-173",
        RoleTypeId.Scp106 => "SCP-106",
        RoleTypeId.Scp049 => "SCP-049",
        RoleTypeId.Scp079 => "SCP-079",
        RoleTypeId.Scp096 => "SCP-096",
        RoleTypeId.Scp0492 => "SCP-049-2",
        RoleTypeId.Scp939 => "SCP-939",
        RoleTypeId.Scp3114 => "SCP-3114",
        _ => role.ToString(),
    };

    /// <summary>
    /// Chinese names of Heavy Containment rooms. Null for rooms without a name of their own,
    /// such as corridors.
    /// </summary>
    public static string? HczRoomName(RoomName room) => room switch
    {
        MapGeneration.RoomName.Hcz049 => "049收容室",
        MapGeneration.RoomName.Hcz079 => "079收容室",
        MapGeneration.RoomName.Hcz096 => "096收容室",
        MapGeneration.RoomName.Hcz106 => "106收容室",
        MapGeneration.RoomName.Hcz127 => "127收容室",
        MapGeneration.RoomName.Hcz939 => "939收容室",
        MapGeneration.RoomName.HczTestroom => "测试室",
        MapGeneration.RoomName.HczServers => "机房",
        MapGeneration.RoomName.HczArmory => "三角武器库",
        MapGeneration.RoomName.HczMicroHID => "电磁炮室",
        MapGeneration.RoomName.HczWarhead => "核弹室",
        MapGeneration.RoomName.HczTesla => "电网门",
        MapGeneration.RoomName.HczAcroamaticAbatement => "瀑布室",
        MapGeneration.RoomName.HczWaysideIncinerator => "焚化室",
        MapGeneration.RoomName.HczRampTunnel => "斜坡隧道",
        _ => null,
    };

    public static string ZoneName(FacilityZone zone) => zone switch
    {
        FacilityZone.LightContainment => "轻收容区",
        FacilityZone.HeavyContainment => "重收容区",
        FacilityZone.Entrance => "入口区",
        FacilityZone.Surface => "地表",
        _ => "未知区域",
    };
}
