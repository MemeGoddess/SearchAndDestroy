using System.Collections.Generic;
using System.Linq;
using DevTools.Testing.Utils;
using HarmonyLib;
using RimWorld;
using SearchAndDestroy.Storage;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace SearchAndDestroy.Tests;

/// <summary>
/// Spawns the pawns a test needs on the shared test map and removes them again in <see cref="Cleanup"/>.
/// </summary>
public class SdTestWorld
{
    private readonly List<Pawn> pawns = [];

    public Map Map => Find.CurrentMap;

    public static ThinkTreeDef Humanlike => DefDatabase<ThinkTreeDef>.GetNamed("Humanlike");

    public static ExtendedDataStorage Store => Find.World.GetComponent<ExtendedDataStorage>();

    public IntVec3 Cell(int dx, int dz) => Map.Center + new IntVec3(dx, 0, dz);

    public Pawn Colonist(IntVec3 cell, string? weapon)
    {
        var builder = TestPawns.Blank
            .WithName("SD")
            .WithMap(Map)
            .WithLocation(cell)
            .WithValidator(p => !p.WorkTagIsDisabled(WorkTags.Violent))
            .WithModifer(p => p.equipment.DestroyAllEquipment());
        if (!string.IsNullOrEmpty(weapon))
            builder = builder.WithGear(ThingDef.Named(weapon!));
        return Track(builder.Spawn());
    }

    public Pawn Hostile(IntVec3 cell, string? weapon = "MeleeWeapon_Knife")
    {
        var builder = PawnKindDefOf.Colonist.AsBuilder()
            .WithName("Hostile")
            .WithFaction(Faction.OfAncientsHostile)
            .WithMap(Map)
            .WithLocation(cell)
            .WithModifer(p => p.equipment.DestroyAllEquipment());
        if (!string.IsNullOrEmpty(weapon))
            builder = builder.WithGear(ThingDef.Named(weapon!));
        return Track(builder.Spawn());
    }

    /// <summary>A hostile that stays near its cell instead of wandering off to the map edge (no lord).</summary>
    public Pawn StationaryHostile(IntVec3 cell, string? weapon = null)
    {
        var hostile = Hostile(cell, weapon);
        LordMaker.MakeNewLord(hostile.Faction, new LordJob_DefendPoint(cell, wanderRadius: 0f, defendRadius: 0f, addFleeToil: false), Map, [hostile]);
        return hostile;
    }

    public Pawn HostileAnimal(IntVec3 cell)
    {
        var animal = PawnGenerator.GeneratePawn(PawnKindDefOf.Muffalo, Faction.OfAncientsHostile);
        GenSpawn.Spawn(animal, cell, Map);
        return Track(animal);
    }

    public static void Draft(Pawn pawn, bool searchAndDestroy)
    {
        pawn.drafter.Drafted = true;
        Store.GetExtendedDataFor(pawn).SD_enabled = searchAndDestroy;
    }

    public static bool Enabled(Pawn pawn) => Store.GetExtendedDataFor(pawn).SD_enabled;

    public static IEnumerable<Gizmo> DraftGizmos(Pawn pawn) =>
        (IEnumerable<Gizmo>)AccessTools.Method(typeof(Pawn_DraftController), "GetGizmos").Invoke(pawn.drafter, null)!;

    public static Command_Toggle? SearchAndDestroyGizmo(Pawn pawn) =>
        DraftGizmos(pawn).OfType<Command_Toggle>().FirstOrDefault(g =>
            g.defaultLabel == "SD_Gizmo_Melee_Label".Translate() ||
            g.defaultLabel == "SD_Gizmo_Ranged_Label".Translate());

    public static T Node<T>(ThinkTreeDef tree) where T : ThinkNode => Nodes<T>(tree.thinkRoot).First();

    public static IEnumerable<T> Nodes<T>(ThinkNode root) where T : ThinkNode
    {
        if (root is T match)
            yield return match;
        foreach (var child in root.subNodes)
            foreach (var found in Nodes<T>(child))
                yield return found;
    }

    public static ThinkNode SearchAndDestroyNode(ThinkTreeDef tree) =>
        Nodes<ThinkNode>(tree.thinkRoot).First(n => n.GetType().FullName == "SearchAndDestroy.ThinkNode_ConditionalSearchAndDestroy");

    public static ThinkNode JobGiverNode(string typeName) =>
        Nodes<ThinkNode>(SearchAndDestroyNode(Humanlike)).First(n => n.GetType().FullName == "SearchAndDestroy." + typeName);

    public static ThinkResult Issue(ThinkNode node, Pawn pawn) => node.TryIssueJobPackage(pawn, default);

    private Pawn Track(Pawn pawn)
    {
        pawns.Add(pawn);
        return pawn;
    }

    public void Cleanup()
    {
        foreach (var pawn in pawns)
        {
            if (!pawn.Dead && pawn.drafter != null)
            {
                Store.GetExtendedDataFor(pawn).SD_enabled = false;
                pawn.drafter.Drafted = false;
            }
            if (pawn.Corpse is { Destroyed: false } corpse)
                corpse.Destroy();
            if (!pawn.Destroyed)
                pawn.Destroy();
        }
        pawns.Clear();
    }
}
