using DevTools.Testing;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace SearchAndDestroy.Tests;

/// <summary>
/// Which jobs a drafted pawn gets from the S&amp;D think tree node and its job givers, called directly (no ticks).
/// </summary>
[TestFixture(TestType.Playing)]
public class AiTests
{
    private readonly SdTestWorld world = new();

    private static ThinkNode SdNode => SdTestWorld.SearchAndDestroyNode(SdTestWorld.Humanlike);
    private static ThinkNode FightNode => SdTestWorld.JobGiverNode("JobGiver_AIFightEnemiesShortExp");
    private static ThinkNode GoToNode => SdTestWorld.JobGiverNode("JobGiver_GoWithinRangeOfHostile");

    [Test]
    [TestCase(false, true)]
    [TestCase(true, false)]
    public void NodeInactiveUnlessDraftedWithSearchAndDestroyOn(bool drafted, bool enabled)
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        world.Hostile(world.Cell(12, 0));
        pawn.drafter.Drafted = drafted;
        SdTestWorld.Store.GetExtendedDataFor(pawn).SD_enabled = enabled;

        Expect.IsNull(SdTestWorld.Issue(SdNode, pawn).Job, $"drafted={drafted}, S&D={enabled}: the S&D node should give no job");
    }

    [Test]
    public void RangedPawnGetsShortFightJob()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        var hostile = world.Hostile(world.Cell(12, 0));
        SdTestWorld.Draft(pawn, searchAndDestroy: true);

        var result = SdTestWorld.Issue(SdNode, pawn);
        Expect.IsNotNull(result.Job, "A drafted S&D pawn with a hostile in sight should get a job");
        Expect.AreEqual("JobGiver_AIFightEnemiesShortExp", result.SourceNode?.GetType().Name, "The job should come from the fight job giver");
        Expect.AreEqual(30, result.Job!.expiryInterval, "S&D fight jobs should expire after 30 ticks");
        Expect.ReferencesAreEqual(hostile, pawn.mindState.enemyTarget as Pawn, "The pawn should target the hostile");
    }

    [Test]
    public void MeleePawnGetsMeleeAttackOnHostile()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "MeleeWeapon_Knife");
        var hostile = world.Hostile(world.Cell(6, 0));
        SdTestWorld.Draft(pawn, searchAndDestroy: true);

        var job = SdTestWorld.Issue(SdNode, pawn).Job;
        Expect.IsNotNull(job, "A drafted S&D melee pawn should get a job");
        Expect.AreEqual(JobDefOf.AttackMelee, job!.def, "A melee pawn should get a melee attack job");
        Expect.ReferencesAreEqual(hostile, job.targetA.Thing as Pawn, "The melee attack should target the hostile");
        Expect.AreEqual(30, job.expiryInterval, "S&D fight jobs should expire after 30 ticks");
    }

    [Test]
    [TestCase(HostilityResponseMode.Ignore)]
    [TestCase(HostilityResponseMode.Flee)]
    public void FightsRegardlessOfHostilityResponseAndRestoresIt(HostilityResponseMode mode)
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        world.Hostile(world.Cell(12, 0));
        SdTestWorld.Draft(pawn, searchAndDestroy: true);
        pawn.playerSettings.hostilityResponse = mode;

        Expect.IsNotNull(SdTestWorld.Issue(FightNode, pawn).Job, $"S&D should fight even with hostility response {mode}");
        Expect.AreEqual(mode, pawn.playerSettings.hostilityResponse, "The player's hostility response should be restored");
    }

    [Test]
    public void IgnoresHostileAnimalThatIsNotAttacking()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        world.HostileAnimal(world.Cell(8, 0));
        SdTestWorld.Draft(pawn, searchAndDestroy: true);

        Expect.IsNull(SdTestWorld.Issue(FightNode, pawn).Job, "A hostile animal that isn't attacking should not be fought");
    }

    [Test]
    public void NoJobWithoutHostiles()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        SdTestWorld.Draft(pawn, searchAndDestroy: true);

        Expect.IsNull(SdTestWorld.Issue(SdNode, pawn).Job, "Without hostiles the S&D node should give no job");
    }

    [Test]
    public void GoToNodeHeadsForNearestHostile()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "MeleeWeapon_Knife");
        world.Hostile(world.Cell(30, 0));
        var near = world.Hostile(world.Cell(-15, 0));
        SdTestWorld.Draft(pawn, searchAndDestroy: true);

        var job = SdTestWorld.Issue(GoToNode, pawn).Job;
        Expect.IsNotNull(job, "The go-to job giver should give a job when hostiles are reachable");
        Expect.AreEqual(JobDefOf.Goto, job!.def, "The go-to job giver should give a Goto job");
        Expect.ReferencesAreEqual(near, job.targetA.Thing as Pawn, "The Goto job should head for the nearest hostile");
        Expect.AreEqual(30, job.expiryInterval, "The Goto job should expire after 30 ticks");
        Expect.IsTrue(job.checkOverrideOnExpire, "The Goto job should re-check the think tree when it expires");
    }

    [Test]
    public void GoToNodeSkipsDownedHostiles()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "MeleeWeapon_Knife");
        var hostile = world.Hostile(world.Cell(15, 0));
        hostile.health.AddHediff(HediffDefOf.Anesthetic).Severity = 1f;
        SdTestWorld.Draft(pawn, searchAndDestroy: true);

        Expect.IsTrue(hostile.Downed, "Test setup: the hostile should be downed");
        Expect.IsNull(SdTestWorld.Issue(GoToNode, pawn).Job, "A downed hostile should not be a go-to target");
    }

    [Test]
    public void OrdersJobExpiresQuicklyWithSearchAndDestroyOn()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        SdTestWorld.Draft(pawn, searchAndDestroy: true);
        var job = new JobGiver_Orders().TryIssueJobPackage(pawn, default).Job;
        Expect.IsNotNull(job, "JobGiver_Orders should give a drafted pawn a job");
        Expect.AreEqual(60, job!.expiryInterval, "With S&D on the orders job should expire after 60 ticks");

        SdTestWorld.Store.GetExtendedDataFor(pawn).SD_enabled = false;
        job = new JobGiver_Orders().TryIssueJobPackage(pawn, default).Job;
        Expect.AreNotEqual(60, job!.expiryInterval, "With S&D off the orders job should keep vanilla's expiry");
    }

    [Test]
    public void QueuedOrderTakesOverWithSearchAndDestroyOn()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        world.Hostile(world.Cell(12, 0));
        SdTestWorld.Draft(pawn, searchAndDestroy: true);
        var queued = JobMaker.MakeJob(JobDefOf.Goto, world.Cell(0, 10));
        var queuedId = queued.loadID;
        pawn.jobs.jobQueue.EnqueueLast(queued);

        var result = (ThinkResult)AccessTools.Method(typeof(Pawn_JobTracker), "DetermineNextJob")
            .Invoke(pawn.jobs, [null, false])!;

        Expect.AreEqual(queuedId, result.Job?.loadID ?? -1, "The queued order should be the next job");
        Expect.AreEqual(0, pawn.jobs.jobQueue.Count, "The queue should be cleared");
    }

    [Test]
    public void FlagIsSaved()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        SdTestWorld.Draft(pawn, searchAndDestroy: true);

        var xml = Scribe.saver.DebugOutputFor(SdTestWorld.Store);
        Expect.IsTrue(xml.Contains($"<li>{pawn.thingIDNumber}</li>"), $"The saved store should contain the pawn's ID. Saved:\n{xml}");
        Expect.IsTrue(xml.Contains("<SD_enabled>True</SD_enabled>"), "The saved store should contain the enabled flag");
    }

    [TearDown]
    public void TearDown() => world.Cleanup();
}
