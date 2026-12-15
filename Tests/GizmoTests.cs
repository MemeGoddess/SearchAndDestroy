using System.Collections.Generic;
using DevTools.Testing;
using RimWorld;
using Verse;

namespace SearchAndDestroy.Tests;

/// <summary>
/// The S&amp;D toggle on drafted pawns: when it shows, which variant, and what toggling does.
/// </summary>
[TestFixture(TestType.Playing)]
public class GizmoTests
{
    private readonly SdTestWorld world = new();

    [Test]
    public void UndraftedPawnHasNoGizmo()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        Expect.IsNull(SdTestWorld.SearchAndDestroyGizmo(pawn), "An undrafted pawn should not get the S&D gizmo");
    }

    [Test]
    public void DraftedRangedPawnGetsRangedGizmo()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        pawn.drafter.Drafted = true;
        var gizmo = SdTestWorld.SearchAndDestroyGizmo(pawn);
        Expect.IsNotNull(gizmo, "A drafted pawn with a gun should get the S&D gizmo");
        Expect.AreEqual("SD_Gizmo_Ranged_Label".Translate().ToString(), gizmo!.defaultLabel.ToString(), "A pawn with a gun should get the ranged variant");
        Expect.IsFalse(gizmo.Disabled, "The gizmo should be enabled for a healthy pawn");
    }

    [Test]
    [TestCase("MeleeWeapon_Knife")]
    [TestCase("")]
    public void DraftedMeleeOrUnarmedPawnGetsMeleeGizmo(string? weapon)
    {
        var pawn = world.Colonist(world.Cell(0, 0), weapon);
        pawn.drafter.Drafted = true;
        var gizmo = SdTestWorld.SearchAndDestroyGizmo(pawn);
        Expect.IsNotNull(gizmo, "A drafted melee or unarmed pawn should get the S&D gizmo");
        Expect.AreEqual("SD_Gizmo_Melee_Label".Translate().ToString(), gizmo!.defaultLabel.ToString(), "A melee or unarmed pawn should get the melee variant");
    }

    [Test]
    public void PawnIncapableOfViolenceHasNoGizmo()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        pawn.story.traits.GainTrait(new Trait(new TraitDef
        {
            defName = "SD_Test_NoViolence",
            generated = true,
            disabledWorkTags = WorkTags.Violent,
            degreeDatas = [new TraitDegreeData()],
        }));
        pawn.drafter.Drafted = true;
        Expect.IsTrue(pawn.WorkTagIsDisabled(WorkTags.Violent), "Test setup: the pawn should be incapable of violence");
        Expect.IsNull(SdTestWorld.SearchAndDestroyGizmo(pawn), "A pawn incapable of violence should not get the S&D gizmo");
    }

    [Test]
    public void GizmoStateFollowsStoredFlag()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        SdTestWorld.Draft(pawn, searchAndDestroy: false);
        Expect.IsFalse(SdTestWorld.SearchAndDestroyGizmo(pawn)!.isActive(), "The gizmo should show off while S&D is off");
        SdTestWorld.Store.GetExtendedDataFor(pawn).SD_enabled = true;
        Expect.IsTrue(SdTestWorld.SearchAndDestroyGizmo(pawn)!.isActive(), "The gizmo should show on while S&D is on");
    }

    [Test]
    public void ToggleSwitchesSearchAndDestroyAndPicksANewJob()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        world.Hostile(world.Cell(12, 0));
        SdTestWorld.Draft(pawn, searchAndDestroy: false);

        SdTestWorld.SearchAndDestroyGizmo(pawn)!.toggleAction();
        Expect.IsTrue(SdTestWorld.Enabled(pawn), "Toggling should switch S&D on");
        Expect.IsNotNull(pawn.CurJob, "Toggling should end the current job and start a new one");
        Expect.AreEqual("JobGiver_AIFightEnemiesShortExp", pawn.CurJob?.jobGiver?.GetType().Name,
            "With a hostile on the map the new job should come from the S&D fight job giver");

        SdTestWorld.SearchAndDestroyGizmo(pawn)!.toggleAction();
        Expect.IsFalse(SdTestWorld.Enabled(pawn), "Toggling again should switch S&D off");
    }

    [Test]
    public void UndraftingSwitchesSearchAndDestroyOff()
    {
        var pawn = world.Colonist(world.Cell(0, 0), "Gun_AssaultRifle");
        SdTestWorld.Draft(pawn, searchAndDestroy: true);
        pawn.drafter.Drafted = false;
        Expect.IsFalse(SdTestWorld.Enabled(pawn), "Undrafting should switch S&D off");
    }

    [TearDown]
    public void TearDown() => world.Cleanup();
}
