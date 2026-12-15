using System.Collections;
using DevTools.Testing;
using HarmonyLib;
using RimWorld;
using SearchAndDestroy.Storage;
using Verse;
using Verse.AI;

namespace SearchAndDestroy.Tests;

/// <summary>
/// Reproductions for bugs found in the code review. They fail on the current code and should pass once fixed.
/// Disabled so the suite stays green; remove [Disabled] when working on the fixes.
/// </summary>
[TestFixture(TestType.Playing)]
[TestCategory("KnownIssues")]
[Disabled]
public class KnownIssueTests
{
    private readonly SdTestWorld world = new();

    private static ThinkNode GoToNode => SdTestWorld.JobGiverNode("JobGiver_GoWithinRangeOfHostile");

    private static int StoreCount => ((IDictionary)AccessTools.Field(typeof(ExtendedDataStorage), "_store").GetValue(SdTestWorld.Store)!).Count;

    // Issue #22: a Goto onto the cell the pawn already stands on ends at once, and the think tree picks it again.
    [Test]
    public void GoToNodeDoesNotSendPawnToItsOwnCell()
    {
        var cell = world.Cell(0, 0);
        var pawn = world.Colonist(cell, "MeleeWeapon_Knife");
        world.Hostile(cell);
        SdTestWorld.Draft(pawn, searchAndDestroy: true);

        var job = SdTestWorld.Issue(GoToNode, pawn).Job;
        Expect.IsFalse(job?.def == JobDefOf.Goto && job.targetA.Cell == pawn.Position,
            "The go-to job giver should not give a Goto to the cell the pawn is standing on");
    }

    // Issue #15: the fallback walks ranged pawns onto the enemy's cell.
    [Test]
    public void GoToNodeKeepsRangedPawnAtRange()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        var hostile = world.Hostile(world.Cell(50, 0));
        SdTestWorld.Draft(pawn, searchAndDestroy: true);

        var job = SdTestWorld.Issue(GoToNode, pawn).Job;
        Expect.IsNotNull(job, "Test setup: the go-to job giver should give a job");
        Expect.AreNotEqual(hostile.Position, job!.targetA.Cell, "A ranged pawn should not be sent onto the hostile's cell");
    }

    [Test]
    public void ThinkingDoesNotStorePawnsWithoutSearchAndDestroy()
    {
        var hostile = world.Hostile(world.Cell(10, 0));
        var before = StoreCount;

        SdTestWorld.Issue(SdTestWorld.SearchAndDestroyNode(SdTestWorld.Humanlike), hostile);

        Expect.AreEqual(before, StoreCount, "Evaluating the S&D node for a non-player pawn should not add a store entry");
    }

    [Test]
    public void DraftingDoesNotStorePawnsWithoutSearchAndDestroy()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        var before = StoreCount;

        pawn.drafter.Drafted = true;
        pawn.drafter.Drafted = false;

        Expect.AreEqual(before, StoreCount, "Drafting and undrafting without S&D should not add a store entry");
    }

    // The S&D-off case is the vanilla baseline.
    [Test]
    [TestCase(true)]
    [TestCase(false)]
    public void DetermineNextJobRespectsIgnoreQueue(bool searchAndDestroy)
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        SdTestWorld.Draft(pawn, searchAndDestroy);
        var queued = JobMaker.MakeJob(JobDefOf.Goto, world.Cell(0, 10));
        var queuedId = queued.loadID;
        pawn.jobs.jobQueue.EnqueueLast(queued);

        var result = DetermineNextJob(pawn, ignoreQueue: true);

        Expect.AreNotEqual(queuedId, result.Job?.loadID ?? -1, "With ignoreQueue the queued job should not be taken");
        Expect.AreEqual(1, pawn.jobs.jobQueue.Count, "With ignoreQueue the queue should stay as it is");
    }

    [Test]
    public void QueuedOrdersRunInOrder()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        SdTestWorld.Draft(pawn, searchAndDestroy: true);
        var first = JobMaker.MakeJob(JobDefOf.Goto, world.Cell(0, 10));
        var firstId = first.loadID;
        pawn.jobs.jobQueue.EnqueueLast(first);
        pawn.jobs.jobQueue.EnqueueLast(JobMaker.MakeJob(JobDefOf.Goto, world.Cell(10, 10)));

        var result = DetermineNextJob(pawn, ignoreQueue: false);

        Expect.AreEqual(firstId, result.Job?.loadID ?? -1, "The first queued order should run first");
        Expect.AreEqual(1, pawn.jobs.jobQueue.Count, "The second queued order should stay queued");
    }

    private static ThinkResult DetermineNextJob(Pawn pawn, bool ignoreQueue) =>
        (ThinkResult)AccessTools.Method(typeof(Pawn_JobTracker), "DetermineNextJob").Invoke(pawn.jobs, [null, ignoreQueue])!;

    [TearDown]
    public void TearDown() => world.Cleanup();
}
