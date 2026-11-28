using System.Text;
using KPod.Core.Tracks;

namespace KPod.Tests.Tracks;

public class CpxRaceRulesTests
{
    /// <summary>
    /// A drag strip as Traxx lays one out (RULE, CPBX, WALL, WPNT, COUR): two checkpoint
    /// boxes, one wall of two points and one lead-in course. JPod's test builds the same
    /// bytes and expects the same text.
    /// </summary>
    private static byte[] SampleDrag()
    {
        using MemoryStream stream = new(new byte[328]);
        using BinaryWriter w = new(stream);
        w.Write(Encoding.ASCII.GetBytes("MCPX"));
        w.Write((short)1);
        w.Write((short)0);
        w.Write(32);
        w.Write(5);
        int[][] dir = [[112, 32], [144, 56], [200, 56], [256, 56], [312, 16]];
        string[] ids = ["RULE", "CPBX", "WALL", "WPNT", "COUR"];
        for (int i = 0; i < ids.Length; i++)
        {
            stream.Position = 32 + (i * 16);
            w.Write(Encoding.ASCII.GetBytes(ids[i]));
            w.Write(1);
            w.Write(dir[i][0]);
            w.Write(dir[i][1]);
        }

        stream.Position = 112;
        w.Write((short)1); w.Write((short)1); w.Write(0); w.Write(5000); w.Write(1000);
        stream.Position = 144;
        w.Write(2); w.Write((short)24); w.Write((short)0);
        w.Write((short)0); w.Write((byte)1); w.Write((byte)0); w.Write((byte)0); w.Write((byte)1);
        w.Write((ushort)16384); w.Write(2624); w.Write(-128); w.Write(0); w.Write(0);
        w.Write((short)1); w.Write((byte)4); w.Write((byte)2); w.Write((byte)2); w.Write((byte)0);
        w.Write((ushort)0); w.Write(-2560); w.Write(0); w.Write(512); w.Write(0);
        stream.Position = 200;
        w.Write(1); w.Write((short)48); w.Write((short)0);
        w.Write(Encoding.ASCII.GetBytes("LANE1"));
        stream.Position = 208 + 32;
        w.Write(0); w.Write((short)2); w.Write((byte)1); w.Write((byte)1); w.Write(256); w.Write(768);
        stream.Position = 256;
        w.Write(2); w.Write((short)24); w.Write((short)0);
        stream.Position = 312;
        w.Write(1); w.Write((short)8); w.Write((short)0);
        w.Write((byte)2); w.Write((byte)1); w.Write((byte)0);
        w.Flush();
        return stream.ToArray();
    }

    private static readonly string SampleText = string.Join("\n",
        "MCPX race rules 1.0",
        "",
        "Chunks: 5",
        "  RULE  version 1  offset 112  size 32",
        "  CPBX  version 1  offset 144  size 56",
        "  WALL  version 1  offset 200  size 56",
        "  WPNT  version 1  offset 256  size 56",
        "  COUR  version 1  offset 312  size 16",
        "",
        "Rules",
        "  Mode          1 (new-style drag)",
        "  Laps          1 (one run)",
        "  Time-out      0 ms (laps x 90 s)",
        "  Wall penalty  5000 ms",
        "  Wall re-arm   1000 ms",
        "",
        "Checkpoint boxes: 2",
        "  Box  Slot  Role       Split     Lane  Line  Heading      X ft      Y ft      Z ft",
        "    1     0  pre-stage  none         0  yes      90.0     10.25     -0.50      0.00",
        "    2     1  finish     per lane     2  no        0.0    -10.00      0.00      2.00",
        "",
        "Walls: 1 (2 points)",
        "  Wall  Name                             Points            Side     Closed  Line  Thickness ft  Height ft",
        "     1  LANE1                            0-1 (2)           inside   yes     yes           1.00       3.00",
        "",
        "Lead-in courses: 1",
        "  Course 2, first pass only, then course 0",
        "");

    [Fact]
    public void ADragStripReadsOutItsRulesBoxesWallsAndCourses()
    {
        byte[] data = SampleDrag();
        Assert.Equal(328, data.Length);
        Assert.True(CpxRaceRules.IsCpx(data));
        Assert.Equal(SampleText, CpxRaceRules.Describe(data));
    }

    [Fact]
    public void ANewerMajorVersionIsNotRead()
    {
        byte[] data = SampleDrag();
        data[4] = 2;
        Assert.Equal("MCPX race rules 2.0\n\nProblems\n  CPX: major version 2 needs a newer reader\n",
            CpxRaceRules.Describe(data));
    }

    [Fact]
    public void AChunkOfAnUnknownVersionIsListedAndTheOthersStillRead()
    {
        byte[] data = SampleDrag();
        data[32 + (2 * 16) + 4] = 2; // WALL version 2
        string text = CpxRaceRules.Describe(data);
        Assert.Contains("\nWalls: none\n", text);
        Assert.Contains("Checkpoint boxes: 2", text);
        Assert.EndsWith("\nProblems\n  CPX: WALL chunk version 2 is not readable\n", text);
    }

    [Fact]
    public void ATruncatedFileSaysTheDirectoryDoesNotFit()
    {
        byte[] data = SampleDrag().Take(40).ToArray();
        Assert.Equal("MCPX race rules 1.0\n\nProblems\n  CPX: the chunk directory does not fit the file\n",
            CpxRaceRules.Describe(data));
    }

    [Fact]
    public void SomethingElseIsNotAnMcpxFile()
    {
        Assert.False(CpxRaceRules.IsCpx(Encoding.ASCII.GetBytes("MVEG")));
        Assert.Equal("Not an MCPX race rules file\n\nProblems\n  CPX: not an MCPX file\n",
            CpxRaceRules.Describe(new byte[8]));
    }

    [Fact]
    public void FeetAndDegreesRoundTheSameWayOnEitherSideOfZero()
    {
        Assert.Equal("0.00", CpxRaceRules.Feet(-1));
        Assert.Equal("-0.01", CpxRaceRules.Feet(-2));
        Assert.Equal("1.00", CpxRaceRules.Feet(256));
        Assert.Equal("357.1", CpxRaceRules.Degrees(65000));
        Assert.Equal("0.0", CpxRaceRules.Degrees(65535));
    }
}
