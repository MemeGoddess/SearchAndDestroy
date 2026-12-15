using System.Linq;
using System.Reflection;
using DevTools.Testing;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace SearchAndDestroy.Tests;

/// <summary>
/// The Harmony patches and think tree patches are in place.
/// </summary>
[TestFixture(TestType.Playing)]
public class SetupTests
{
    private const string HarmonyId = "MemeGoddess.SearchAndDestroy";

    [Test]
    [TestCase(typeof(Pawn_DraftController), "set_Drafted")]
    [TestCase(typeof(Pawn_DraftController), "GetGizmos")]
    [TestCase(typeof(Pawn_JobTracker), "DetermineNextJob")]
    [TestCase(typeof(JobGiver_Orders), "TryGiveJob")]
    [TestCase(typeof(Game), "FinalizeInit")]
    public void HarmonyPostfixApplied(System.Type type, string method)
    {
        MethodBase target = AccessTools.Method(type, method);
        Expect.IsNotNull(target, $"{type.Name}.{method} should exist");
        var info = HarmonyLib.Harmony.GetPatchInfo(target);
        Expect.IsTrue(info != null && info.Postfixes.Any(p => p.owner == HarmonyId),
            $"{type.Name}.{method} should have a postfix from {HarmonyId}");
    }

    [Test]
    public void HumanlikeTreeChecksSearchAndDestroyBeforeColonistNode()
    {
        var root = SdTestWorld.Humanlike.thinkRoot.subNodes;
        var sd = root.FindIndex(n => n.GetType().FullName == "SearchAndDestroy.ThinkNode_ConditionalSearchAndDestroy");
        var colonist = root.FindIndex(n => n is ThinkNode_ConditionalColonist);
        Expect.GreaterThanOrEqualTo(sd, 0, "The Humanlike think tree root should contain the S&D node");
        Expect.LessThan(sd, colonist, "The S&D node should come before ThinkNode_ConditionalColonist");
    }

    [Test]
    public void AnimalTreeHasSearchAndDestroyNode() =>
        Expect.DoesNotThrow(() => SdTestWorld.SearchAndDestroyNode(DefDatabase<ThinkTreeDef>.GetNamed("Animal")),
            "The Animal think tree should contain the S&D node");

    [Test]
    [LoadIfBiotechActive]
    public void MechanoidTreeHasSearchAndDestroyNode() =>
        Expect.DoesNotThrow(() => SdTestWorld.SearchAndDestroyNode(DefDatabase<ThinkTreeDef>.GetNamed("Mechanoid")),
            "The Mechanoid think tree should contain the S&D node");

    [Test]
    [LoadIfAnomalyActive]
    public void GhoulTreeHasSearchAndDestroyNode() =>
        Expect.DoesNotThrow(() => SdTestWorld.SearchAndDestroyNode(DefDatabase<ThinkTreeDef>.GetNamed("Ghoul")),
            "The Ghoul think tree should contain the S&D node");

    [Test]
    public void SearchAndDestroyNodeHoldsBothJobGivers()
    {
        var types = SdTestWorld.Nodes<ThinkNode>(SdTestWorld.SearchAndDestroyNode(SdTestWorld.Humanlike))
            .Select(n => n.GetType().FullName).ToList();
        Expect.IsTrue(types.Contains("SearchAndDestroy.JobGiver_AIFightEnemiesShortExp"), "The S&D node should contain JobGiver_AIFightEnemiesShortExp");
        Expect.IsTrue(types.Contains("SearchAndDestroy.JobGiver_GoWithinRangeOfHostile"), "The S&D node should contain JobGiver_GoWithinRangeOfHostile");
    }

    [Test]
    public void WorldHasDataStorage() =>
        Expect.IsNotNull(SdTestWorld.Store, "The world should have the ExtendedDataStorage component");
}
