using KPod.Core.Pods;

namespace KPod.Tests.Pods;

public class PodEntryDisablingTests
{
    [Theory]
    [InlineData(@"TRUCKS\BIGFOOT.TRK", @"TRUCKS\BIGFOOT.TRX")]
    [InlineData(@"TRUCK\TDESTR21.TR2", @"TRUCK\TDESTR21.TRY")]
    [InlineData(@"LAGUNA.SIT", "LAGUNA.SIX")]
    [InlineData(@"LAGUNA.SI2", "LAGUNA.SIY")]
    [InlineData(@"DATA\TALL.SI3", @"DATA\TALL.SIZ")]
    public void DisablingSwapsTheExtensionAndEnablingPutsItBack(string enabled, string disabled)
    {
        Assert.Equal(disabled, PodEntryDisabling.Disable(enabled));
        Assert.Equal(enabled, PodEntryDisabling.Enable(disabled));
        Assert.True(PodEntryDisabling.CanDisable(enabled));
        Assert.True(PodEntryDisabling.CanEnable(disabled));
    }

    [Fact]
    public void AnEntryIsOnlyEverInOneOfTheTwoStates()
    {
        Assert.False(PodEntryDisabling.CanEnable(@"TRUCKS\BIGFOOT.TRK"));
        Assert.False(PodEntryDisabling.CanDisable(@"TRUCKS\BIGFOOT.TRX"));
    }

    [Theory]
    [InlineData(@"ART\WALL.RAW")]
    [InlineData(@"DATA\LAGUNA.TXV")]
    [InlineData("BIGFOOT")]
    [InlineData("")]
    public void EverythingElseIsLeftAlone(string name)
    {
        Assert.Null(PodEntryDisabling.Disable(name));
        Assert.Null(PodEntryDisabling.Enable(name));
    }

    [Fact]
    public void TheArchivesOwnCasingSurvivesTheRename()
    {
        Assert.Equal(@"trucks\bigfoot.trx", PodEntryDisabling.Disable(@"trucks\bigfoot.trk"));
        Assert.Equal(@"trucks\bigfoot.trk", PodEntryDisabling.Enable(@"trucks\bigfoot.trx"));
        Assert.Equal(@"truck\big.try", PodEntryDisabling.Disable(@"truck\big.tr2"));
        Assert.Equal(@"truck\big.tr2", PodEntryDisabling.Enable(@"truck\big.try"));
        Assert.Equal(@"data\tall.siz", PodEntryDisabling.Disable(@"data\tall.si3"));
        Assert.Equal(@"data\laguna.siy", PodEntryDisabling.Disable(@"data\laguna.si2"));
        Assert.Equal(@"data\laguna.si2", PodEntryDisabling.Enable(@"data\laguna.siy"));
    }
}
