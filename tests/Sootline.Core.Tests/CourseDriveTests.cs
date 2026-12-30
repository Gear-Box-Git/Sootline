using Sootline.Core;
using Xunit;
namespace Sootline.Core.Tests;

// The slow course drives. xUnit runs classes side by side but the cases in one class in turn, so each speed class gets its own.
public abstract class RescueTests(SpeedClass cls)
{
    public static TheoryData<string> Ids => CourseTests.Ids;
    [Theory, MemberData(nameof(Ids))] public void EightCraftFinishWithoutARescue(string id)
    {
        // Second seed runs with weapons and storm live.
        foreach (bool live in new[] { false, true })
        {
            var d = CourseCheck.Drive(CourseLibrary.Get(id), cls, live ? 7ul : 1ul, live);
            Assert.True(d.AllFinished); Assert.Equal(0, d.Resets);
        }
    }
}
public class RescueRatedTests() : RescueTests(SpeedClass.Rated);
public class RescueOverdueTests() : RescueTests(SpeedClass.Overdue);
public class RescueUnsafeTests() : RescueTests(SpeedClass.Unsafe);
public class RescueUnlicensedTests() : RescueTests(SpeedClass.Unlicensed);

public abstract class BranchDriveTests(SpeedClass cls)
{
    public static TheoryData<string, int> Branches => CourseTests.Branches;
    [Theory, MemberData(nameof(Branches))] public void BranchCanBeDrivenAnyWay(string id, int branch)
    {
        var c = CourseLibrary.Get(id); if (cls < c.Routes[branch].MinClass) return;
        foreach (var (approach, lane) in new[] { (-7f, 0f), (0f, 0f), (7f, 0f), (0f, -1f), (0f, 1f) })
        {
            var t = CourseCheck.DriveBranch(c, branch, true, cls, approach, lane);
            Assert.True(t.Entered && t.Returned, $"{cls} approach {approach} lane {lane}: entered {t.Entered}, returned {t.Returned}"); Assert.Equal(0, t.Resets);
        }
        var back = CourseCheck.DriveBranch(c, branch, true, cls, turnBack: true);
        Assert.True(back.Returned); Assert.Equal(0, back.Resets);
    }
}
public class BranchRatedTests() : BranchDriveTests(SpeedClass.Rated);
public class BranchOverdueTests() : BranchDriveTests(SpeedClass.Overdue);
public class BranchUnsafeTests() : BranchDriveTests(SpeedClass.Unsafe);
public class BranchUnlicensedTests() : BranchDriveTests(SpeedClass.Unlicensed);
