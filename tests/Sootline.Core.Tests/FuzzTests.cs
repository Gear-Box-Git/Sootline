using Xunit;
namespace Sootline.Core.Tests;

/// <summary>The fast part of the fuzz run. The full one is <c>sootsim fuzz</c>. A failure names its case: repeat it with --cases 1 --from that number.</summary>
public class FuzzTests
{
    static readonly string[] Ids = [.. CourseLibrary.Ids, .. TestCourses.Ids];
    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public void BadDrivingNeverBreaksARace(int part)
    {
        // Four courses in turn for each part: 56 cases cover every course in every class once.
        for (int i = part; i < 56; i += 4) Assert.Null(Fuzz.Run(FuzzCase.Make(i, 7, Ids), i % 8 < 4));
    }
    [Fact]
    public void TheCasesReachEveryModeClassAndCourse()
    {
        var all = Enumerable.Range(0, 280).Select(i => FuzzCase.Make(i, 1, Ids)).ToArray();
        Assert.Equal(Ids.Length * 4, all.Select(c => (c.Course, c.Class)).Distinct().Count()); Assert.Equal(6, all.Select(c => c.Mode).Distinct().Count());
        Assert.Contains(all, c => c.Craft == 1); Assert.Contains(all, c => c.Craft == 2);
    }
}
