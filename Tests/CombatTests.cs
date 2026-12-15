using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DevTools.Testing;
using Verse;

namespace SearchAndDestroy.Tests;

/// <summary>
/// End to end: a drafted S&amp;D pawn left alone engages a hostile while the game runs.
/// </summary>
[TestFixture(TestType.Playing)]
public class CombatTests
{
    private const int Timeout = 3 * GenTicks.TicksPerRealSecond * 60;

    private const int TraceInterval = 60;

    private readonly SdTestWorld world = new();

    private static bool Hit(Pawn hostile) =>
        hostile.Dead || hostile.Downed || hostile.health.hediffSet.GetInjuredParts().Any();

    [Test]
    [TestCase("Gun_AssaultRifle", 20)]
    [TestCase("MeleeWeapon_Knife", 15)]
    public IEnumerator EngagesHostileOnItsOwn(string weapon, int distance)
    {
        var pawn = world.Colonist(world.Cell(0, 0), weapon);
        var hostile = world.StationaryHostile(world.Cell(distance, 0));
        SdTestWorld.Draft(pawn, searchAndDestroy: true);

        var trace = new List<string>();
        for (var waited = 0; waited < Timeout && !Hit(hostile); waited += TraceInterval)
        {
            trace.Add($"{pawn.CurJobDef?.defName}@{pawn.Position} target={pawn.mindState.enemyTarget?.LabelShort} hostile@{hostile.Position}:{hostile.CurJobDef?.defName}");
            yield return new WaitTicks(TraceInterval);
        }

        Expect.IsTrue(Hit(hostile), "The S&D pawn should have hurt the hostile. Trace:\n" + string.Join("\n", trace.Distinct()));
        Expect.IsTrue(SdTestWorld.Enabled(pawn), "S&D should stay on while fighting");
    }

    [Test]
    public IEnumerator DraftedPawnWithoutSearchAndDestroyHoldsPosition()
    {
        var start = world.Cell(0, 0);
        var pawn = world.Colonist(start, "MeleeWeapon_Knife");
        world.Hostile(world.Cell(15, 0), weapon: null);
        SdTestWorld.Draft(pawn, searchAndDestroy: false);

        yield return new WaitTicks(GenTicks.TicksPerRealSecond * 5);

        Expect.AreEqual(start, pawn.Position, "A drafted pawn without S&D should not chase the hostile");
    }

    [TearDown]
    public void TearDown() => world.Cleanup();
}
