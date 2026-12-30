using Sootline.Core;
using Xunit;
namespace Sootline.Core.Tests;

public class MetaBalanceTests
{
    static void Clean(List<string> bad) => Assert.True(bad.Count == 0, "\n" + string.Join("\n", bad));
    [Fact] public void PartsAreTradeOffs() => Clean(Balance.Parts());
    [Fact] public void RivalsAreEven() => Clean(Balance.Rivals());
    [Fact] public void ScrapLasts() => Clean(Balance.Economy());
    [Fact] public void SeasonTeachesEverythingOnce() => Clean(Balance.Season());
    [Fact] public void WritingFitsTheCard() => Clean(Balance.Writing());
}
