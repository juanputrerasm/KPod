using KPod.Core.Pods;

namespace KPod.Tests.Pods;

public class PodEntryDescriberTests
{
    [Theory]
    [InlineData("VGA.ACT", "VGA palette")]
    [InlineData(@"ART\WALL.BMP", "Bitmap image")]
    [InlineData("SONG.MOD", "Module audio (MOD)")]
    [InlineData("SKY.TGA", "Targa image")]
    [InlineData("CAR.200", "320x200 cockpit data")]
    [InlineData("SCRIPT.JSIN", "JSON instrument data")]
    [InlineData("NOTES", "Binary data")]
    [InlineData("THING.QQQ", "QQQ file")]
    [InlineData(@"DATA\LAGUNA.SI2", "Track situation file (CommPatch 3+ engine)")]
    [InlineData(@"DATA\LAGUNA.SIX", "Track situation file (disabled)")]
    [InlineData(@"DATA\LAGUNA.SIY", "Track situation file (CommPatch 3+ engine, disabled)")]
    [InlineData(@"DATA\LAGUNA.TXV", "Track version manifest (format, race rules, UI bitmaps)")]
    [InlineData(@"DATA\TALL.SI3", "Track situation file (track format version 6)")]
    [InlineData(@"DATA\TALL.SIZ", "Track situation file (track format version 6, disabled)")]
    [InlineData(@"WORLD\DRAG1.CPX", "Race rules (CP4 drag, Parallel or split checkpoint race)")]
    [InlineData(@"Ghosts\LAGUNA.gst", "Time Attack ghost (CP4)")]
    [InlineData(@"Tournaments\autosave.trs", "Tournament season (CP4)")]
    [InlineData(@"WORLD\LAGUNA.WTR", "Lake definitions (CP4)")]
    [InlineData(@"WORLD\LAGUNA.WFL", "Waterfall definitions (CP4)")]
    [InlineData(@"MODELS\BRIDGE.SRF", "Surface mesh materials (CP4)")]
    [InlineData(@"DATA\LAGUNA.CL0", "Ground box face textures layer 0")]
    [InlineData(@"DATA\LAGUNA.RA0", "Ground box height layer 0")]
    [InlineData(@"DATA\LAGUNA.RA1", "Ground box height layer 1")]
    [InlineData(@"DATA\LAGUNA.LTE", "Terrain lighting grid/Fog grid")]
    [InlineData(@"MODELS\PALMFAN.SMF", "3D model file (4x4 Evo C3DModel)")]
    [InlineData(@"ART\PALMFAN.TIF", "TIFF image")]
    [InlineData(@"DATA\PEAK.VEG", "Vegetation placement (4x4 Evo text, or CP4 binary)")]
    [InlineData(@"DATA\PEAK.WAT", "4x4 Evo water material")]
    [InlineData(@"DATA\PEAK.SDW", "4x4 Evo shadow overlay grid")]
    [InlineData(@"DATA\PEAK.RTD", "4x4 Evo terrain auxiliary grid")]
    public void DescribesByExtension(string name, string expected) =>
        Assert.Equal(expected, PodEntryDescriber.Describe(name, 0));

    [Fact]
    public void TrkIsATruckOutsideDataAndATrackInsideIt()
    {
        Assert.Equal("Truck definition file", PodEntryDescriber.Describe(@"TRUCKS\BIGFOOT.TRK", 0));
        Assert.Equal("CPR track definition file", PodEntryDescriber.Describe(@"DATA\LAGUNA.TRK", 0));
        Assert.Equal("Destructible truck definition file (MTM2.2)", PodEntryDescriber.Describe(@"TRUCK\TDESTR21.TR2", 0));
        Assert.Equal("Destructible truck definition file (MTM2.2, disabled)", PodEntryDescriber.Describe(@"TRUCK\TDESTR21.TRY", 0));
    }

    [Fact]
    public void TrxIsATruckOutsideDataAndATrackInsideIt()
    {
        Assert.Equal("Truck definition file (disabled)",
            PodEntryDescriber.Describe(@"TRUCKS\BIGFOOT.TRX", 0));
        Assert.Equal("CPR track definition file (disabled)",
            PodEntryDescriber.Describe(@"DATA\LAGUNA.TRX", 0));
    }

    [Theory]
    [InlineData(@"Tournaments\SUMMER.trn", "Tournament series preset (CP4)")]
    [InlineData(@"TOURNEY\TRI.TRN", "Tournament definition file")]
    [InlineData("SUMMER.TRN", "Tournament definition file")]
    public void TrnIsACp4SeriesPresetOnlyInsideTournaments(string name, string expected) =>
        Assert.Equal(expected, PodEntryDescriber.Describe(name, 0));

    [Theory]
    [InlineData(@"ART\ROCK_N.TGA", "Targa image (normal map)")]
    [InlineData(@"ART\ROCK_AO.PNG", "PNG image (ambient occlusion)")]
    [InlineData(@"ART\ROCK_DTL.PNG", "PNG image (terrain detail normal)")]
    [InlineData(@"ART\ROCK_MASK.PNG", "PNG image (terrain detail mask)")]
    [InlineData(@"ART\ROCK.PNG", "PNG image")]
    [InlineData(@"ART\_N.PNG", "PNG image")]
    public void ArtNamesCarryTheirMapRole(string name, string expected) =>
        Assert.Equal(expected, PodEntryDescriber.Describe(name, 0));

    [Fact]
    public void ARawMapRoleJoinsTheDimensionsInsideOneBracket() =>
        Assert.Equal("RAW image data (256x256, normal map)",
            PodEntryDescriber.Describe(@"ART\ROCK_N.RAW", 65536));

    [Theory]
    [InlineData(4096, "RAW image data (64x64)")]
    [InlineData(65536, "RAW image data (256x256)")]
    [InlineData(1024, "RAW image data (non-standard 32x32)")]
    [InlineData(64000, "RAW image data (320x200)")]
    [InlineData(256000, "RAW image data (640x400)")]
    [InlineData(307200, "RAW image data (640x480)")]
    public void RawSizeDrivesTheRawDescription(int byteCount, string expected) =>
        Assert.Equal(expected, PodEntryDescriber.Describe("TEX.RAW", byteCount));

    /// <summary>
    /// An .OPA is an unheadered byte per pixel like a .RAW, so its side length is worth
    /// stating; the byte count alone says nothing about the image behind it.
    /// </summary>
    [Theory]
    [InlineData(65536, "Opacity plane (256x256)")]
    [InlineData(16384, "Opacity plane (128x128)")]
    [InlineData(1234, "Opacity plane (non-standard size)")]
    public void DescribesAnOpacityPlaneBySize(int byteCount, string expected) =>
        Assert.Equal(expected, PodEntryDescriber.Describe(@"ART\AS3PINE1.OPA", byteCount));
}
