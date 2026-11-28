using System.Text;

namespace KPod.Core.Tracks;

/// <summary>
/// Reads a Community Patch 4 race rules file, <c>WORLD\&lt;level&gt;.CPX</c> ("MCPX" version
/// 1), into the text the preview shows: the mode, laps, time-out and wall timings, the
/// checkpoint box table, the walls and the lead-in courses.
///
/// <para>The byte layout is OpenPhotex's (<c>src/mtm/cpx.ts</c>) and this reader follows
/// its <c>readCpx</c>: little-endian, a 32-byte header, a 16-byte directory entry a
/// chunk, the first entry of an id wins, record sizes come from the file, and a defect in
/// one chunk leaves the others readable. Whether the map is valid for its mode is the
/// game's business and is not checked here. CP4's developer documented the format in
/// notes for OpenMTM2 and provided no source code. The text matches JPod's exactly.</para>
/// </summary>
public static class CpxRaceRules
{
    private const int Header = 32;
    private const int DirectoryEntry = 16;
    private const int RuleSize = 32;
    private const int ChunkHead = 8;
    private const int BoxStride = 24;
    private const int WallStride = 48;
    private const int PointStride = 24;
    private const int CourseStride = 8;
    private const int MaxBoxes = 800;
    private const int MaxWalls = 64;
    private const int MaxPoints = 8192;
    private const int MaxCourses = 5;
    private const int WallNameLength = 32;

    /// <summary>True when the payload starts with the <c>MCPX</c> magic.</summary>
    public static bool IsCpx(byte[]? data) =>
        data is not null && data.Length >= 4
        && data[0] == 'M' && data[1] == 'C' && data[2] == 'P' && data[3] == 'X';

    /// <summary>The preview text for a .CPX payload. Never throws; what cannot be read is listed.</summary>
    public static string Describe(byte[]? data)
    {
        byte[] b = data ?? [];
        List<string> problems = [];
        StringBuilder output = new(4096);
        int len = b.Length;
        if (len < Header || !IsCpx(b))
        {
            problems.Add("CPX: not an MCPX file");
            output.Append("Not an MCPX race rules file\n");
            return Finish(output, problems);
        }

        int major = U16(b, 4);
        int minor = U16(b, 6);
        output.Append("MCPX race rules ").Append(major).Append('.').Append(minor).Append('\n');
        if (major > 1)
        {
            problems.Add("CPX: major version " + major + " needs a newer reader");
            return Finish(output, problems);
        }

        long headerSize = U32(b, 8);
        long count = U32(b, 12);
        if (headerSize < Header || headerSize > len || count > (len - headerSize) / DirectoryEntry)
        {
            problems.Add("CPX: the chunk directory does not fit the file");
            return Finish(output, problems);
        }

        output.Append("\nChunks: ").Append(count).Append('\n');
        List<long[]> firsts = [];
        List<string> firstIds = [];
        for (int i = 0; i < count; i++)
        {
            int e = (int)headerSize + (i * DirectoryEntry);
            string id = IdAt(b, e);
            long version = U32(b, e + 4);
            long offset = U32(b, e + 8);
            long size = U32(b, e + 12);
            output.Append("  ").Append(id.PadRight(6)).Append("version ").Append(version)
                .Append("  offset ").Append(offset).Append("  size ").Append(size).Append('\n');
            if (!firstIds.Contains(id))
            {
                firstIds.Add(id);
                firsts.Add([version, offset, size]);
            }
        }

        if (!firstIds.Contains("RULE")) problems.Add("CPX: no RULE chunk");
        if (!firstIds.Contains("CPBX")) problems.Add("CPX: no CPBX chunk");

        long[]? rule = Usable(b, firstIds, firsts, "RULE", RuleSize, problems);
        output.Append("\nRules\n");
        if (rule is null)
        {
            output.Append("  (none)\n");
        }
        else
        {
            int o = (int)rule[1];
            int mode = U16(b, o);
            int laps = U16(b, o + 2);
            long timeout = U32(b, o + 4);
            long penalty = U32(b, o + 8);
            long rearm = U32(b, o + 12);
            output.Append("  Mode          ").Append(mode).Append(" (").Append(ModeName(mode)).Append(")\n");
            output.Append("  Laps          ").Append(laps);
            if (mode == 1 && laps == 0) output.Append(" (looped, laps from the menu)");
            else if (mode == 1 && laps == 1) output.Append(" (one run)");
            output.Append('\n');
            output.Append("  Time-out      ").Append(timeout).Append(" ms");
            if (timeout == 0) output.Append(" (laps x 90 s)");
            output.Append('\n');
            output.Append("  Wall penalty  ").Append(penalty).Append(" ms\n");
            output.Append("  Wall re-arm   ").Append(rearm).Append(" ms\n");
        }

        long[]? cpbx = Usable(b, firstIds, firsts, "CPBX", ChunkHead, problems);
        long[]? boxes = cpbx is null
            ? null
            : List(b, cpbx, "CPBX", MaxBoxes, BoxStride, "checkpoint boxes", problems);
        if (boxes is null)
        {
            output.Append("\nCheckpoint boxes: none\n");
        }
        else
        {
            output.Append("\nCheckpoint boxes: ").Append(boxes[0]).Append('\n');
            output.Append("  Box  Slot  Role       Split     Lane  Line  Heading      X ft      Y ft      Z ft\n");
            for (int i = 0; i < boxes[0]; i++)
            {
                int r = (int)(boxes[2] + (i * boxes[1]));
                output.Append("  ").Append((i + 1).ToString().PadLeft(3))
                    .Append("  ").Append(U16(b, r).ToString().PadLeft(4))
                    .Append("  ").Append(RoleName(b[r + 2]).PadRight(9))
                    .Append("  ").Append(SplitName(b[r + 3]).PadRight(8))
                    .Append("  ").Append(b[r + 4].ToString().PadLeft(4))
                    .Append("  ").Append(((b[r + 5] & 1) != 0 ? "yes" : "no").PadRight(4))
                    .Append("  ").Append(Degrees(U16(b, r + 6)).PadLeft(7))
                    .Append("  ").Append(Feet(I32(b, r + 8)).PadLeft(8))
                    .Append("  ").Append(Feet(I32(b, r + 12)).PadLeft(8))
                    .Append("  ").Append(Feet(I32(b, r + 16)).PadLeft(8))
                    .Append('\n');
            }
        }

        if (firstIds.Contains("WALL") && !firstIds.Contains("WPNT"))
        {
            problems.Add("CPX: a WALL chunk without a WPNT chunk");
        }

        long[]? wall = Usable(b, firstIds, firsts, "WALL", ChunkHead, problems);
        long[]? wpnt = Usable(b, firstIds, firsts, "WPNT", ChunkHead, problems);
        long[]? walls = wall is null
            ? null
            : List(b, wall, "WALL", MaxWalls, WallStride, "walls", problems);
        long[]? points = wpnt is null
            ? null
            : List(b, wpnt, "WPNT", MaxPoints, PointStride, "wall points", problems);
        if (walls is null)
        {
            output.Append("\nWalls: none\n");
        }
        else
        {
            output.Append("\nWalls: ").Append(walls[0]);
            if (points is not null) output.Append(" (").Append(points[0]).Append(" points)");
            output.Append('\n');
            if (walls[0] > 0)
            {
                output.Append("  Wall  Name                             Points            Side     Closed  Line  Thickness ft  Height ft\n");
            }

            for (int i = 0; i < walls[0]; i++)
            {
                int r = (int)(walls[2] + (i * walls[1]));
                StringBuilder name = new();
                for (int k = 0; k < WallNameLength - 1 && b[r + k] != 0; k++)
                {
                    name.Append((char)b[r + k]);
                }

                long first = U32(b, r + 32);
                int pointCount = U16(b, r + 36);
                int flags = b[r + 39];
                string range = pointCount == 0
                    ? "none"
                    : first + "-" + (first + pointCount - 1) + " (" + pointCount + ")";
                output.Append("  ").Append((i + 1).ToString().PadLeft(4))
                    .Append("  ").Append(name.ToString().PadRight(31))
                    .Append("  ").Append(range.PadRight(16))
                    .Append("  ").Append(SideName(b[r + 38]).PadRight(7))
                    .Append("  ").Append(((flags & 1) != 0 ? "yes" : "no").PadRight(6))
                    .Append("  ").Append(((flags & 2) != 0 ? "no" : "yes").PadRight(4))
                    .Append("  ").Append(Feet(I32(b, r + 40)).PadLeft(12))
                    .Append("  ").Append(Feet(I32(b, r + 44)).PadLeft(9))
                    .Append('\n');
            }
        }

        long[]? cour = Usable(b, firstIds, firsts, "COUR", ChunkHead, problems);
        long[]? courses = cour is null
            ? null
            : List(b, cour, "COUR", MaxCourses, CourseStride, "lead-in courses", problems);
        if (courses is null)
        {
            output.Append("\nLead-in courses: none\n");
        }
        else
        {
            output.Append("\nLead-in courses: ").Append(courses[0]).Append('\n');
            for (int i = 0; i < courses[0]; i++)
            {
                int r = (int)(courses[2] + (i * courses[1]));
                output.Append("  Course ").Append(b[r])
                    .Append((b[r + 1] & 1) != 0 ? ", first pass only" : string.Empty)
                    .Append(", then course ").Append(b[r + 2]).Append('\n');
            }
        }

        return Finish(output, problems);
    }

    private static string Finish(StringBuilder output, List<string> problems)
    {
        if (problems.Count > 0)
        {
            output.Append("\nProblems\n");
            foreach (string problem in problems)
            {
                output.Append("  ").Append(problem).Append('\n');
            }
        }

        return output.ToString();
    }

    /// <summary>{version, offset, size} of the first entry of <paramref name="id"/>, when it can be read.</summary>
    private static long[]? Usable(
        byte[] b, List<string> ids, List<long[]> entries, string id, int min, List<string> problems)
    {
        int index = ids.IndexOf(id);
        if (index < 0) return null;
        long[] e = entries[index];
        if (e[0] != 1)
        {
            problems.Add("CPX: " + id + " chunk version " + e[0] + " is not readable");
            return null;
        }

        if (e[1] > b.Length || e[2] > b.Length - e[1] || e[2] < min)
        {
            problems.Add("CPX: the " + id + " chunk runs past the end of the file or is too small");
            return null;
        }

        return e;
    }

    /// <summary>{count, record size, first record} of a chunk's records, or null with the defect.</summary>
    private static long[]? List(
        byte[] b, long[] e, string id, int cap, int stride, string what, List<string> problems)
    {
        int o = (int)e[1];
        long n = U32(b, o);
        int s = U16(b, o + 4);
        if (n > cap)
        {
            problems.Add("CPX: " + n + " " + what + ", more than the " + cap + " the format allows");
            return null;
        }

        if (s < stride || n > (e[2] - ChunkHead) / s)
        {
            problems.Add("CPX: the " + id + " records do not fit their chunk");
            return null;
        }

        return [n, s, o + ChunkHead];
    }

    private static string ModeName(int mode) => mode switch
    {
        1 => "new-style drag",
        2 => "Parallel race",
        3 => "race with split checkpoints",
        _ => "unknown",
    };

    private static string RoleName(int role) => role switch
    {
        1 => "pre-stage",
        2 => "stage",
        3 => "launch",
        4 => "finish",
        5 => "gate",
        _ => "role " + role,
    };

    private static string SplitName(int split) => split switch
    {
        0 => "none",
        1 => "any copy",
        2 => "per lane",
        _ => "split " + split,
    };

    private static string SideName(int side) => side switch
    {
        0 => "none",
        1 => "inside",
        2 => "outside",
        _ => "side " + side,
    };

    /// <summary>1/256 ft as feet with two decimals, rounded half away from zero.</summary>
    public static string Feet(long units)
    {
        long hundredths = ((Math.Abs(units) * 100) + 128) / 256;
        return (units < 0 && hundredths != 0 ? "-" : string.Empty) + (hundredths / 100) + "."
            + (hundredths % 100 < 10 ? "0" : string.Empty) + (hundredths % 100);
    }

    /// <summary>1/65536 turn as degrees with one decimal, rounded half up; a full turn reads 0.0.</summary>
    public static string Degrees(int psi)
    {
        long tenths = ((((long)psi * 3600) + 32768) / 65536) % 3600;
        return (tenths / 10) + "." + (tenths % 10);
    }

    private static string IdAt(byte[] b, int o) =>
        new([(char)b[o], (char)b[o + 1], (char)b[o + 2], (char)b[o + 3]]);

    private static int U16(byte[] b, int o) => b[o] | (b[o + 1] << 8);

    private static long U32(byte[] b, int o) => I32(b, o) & 0xFFFFFFFFL;

    private static int I32(byte[] b, int o) => b[o] | (b[o + 1] << 8) | (b[o + 2] << 16) | (b[o + 3] << 24);
}
