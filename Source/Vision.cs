using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

class Vision
{
    public static string[] slots =
    {
        "Stock",
        "Rear Grip",
        "Magazine",
        "Foregrip",
        "Laser",
        "Silencer",
        "Sight"
    };
    public static string[] traits =
    {
        "Review",
        "Damage",
        "Crit Damage",
        "Magazine Size",
        "Crit Chance",
        "Fire Rate",
        "Double Shot",
        "Reload Speed",
        "Giant Slayer",
        "Bounce",
        "Piercing",
        "Gold Drop",
        "Accuracy",
        "Drop Chance",
        "Move Speed"
    };
    public const int Locked = 15, Empty = 16;
    public const string Setup = "123 456 165 728 162 982 156";
    public static int[][] Parse(string s)
    {
        return s.Split(' ').Select(t => t.Select(c => "0123456789ABCDEFG".IndexOf(c)).ToArray()).ToArray();
    }

    static Dictionary<string, List<byte[]>> db = new Dictionary<string, List<byte[]>>();
    public static void Load(Stream st)
    {
        using (var r = new BinaryReader(st))
        {
            int count = r.ReadInt32();
            while (count-- > 0)
            {
                string k = r.ReadString();
                db[k] = new List<byte[]>();
                int n = r.ReadInt32();
                while (n-- > 0)
                    db[k].Add(r.ReadBytes(r.ReadInt32()));
            }
        }
    }

    public static void Save()
    {
        using (var r = new BinaryWriter(File.Create("patterns.bin")))
        {
            r.Write(db.Count);
            foreach (var p in db)
            {
                r.Write(p.Key);
                r.Write(p.Value.Count);
                foreach (var v in p.Value)
                {
                    r.Write(v.Length);
                    r.Write(v);
                }
            }
        }
    }

    int w, h;
    int[] px;
    public Vision(Bitmap im)
    {
        w = im.Width;
        h = im.Height;
        if (w * h > 36000000 || w < 60 || h < 60)
            throw new Exception("Check the screenshot dimensions.");
        px = new int[w * h];
        var d = im.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        Marshal.Copy(d.Scan0, px, 0, px.Length);
        im.UnlockBits(d);
    }

    static int R(int p)
    {
        return p >> 16 & 255;
    }

    static int G(int p)
    {
        return p >> 8 & 255;
    }

    static int B(int p)
    {
        return p & 255;
    }

    // Trim the silhouette, then compare scaled colour samples or letter shapes.
    byte[] Sample(double x, double y, double width, double height, bool label)
    {
        int l = w, t = h, r = 0, b = 0;
        for (int j = Math.Max(0, (int)y); j < Math.Min(y + height, h); j++)
            for (int i = Math.Max(0, (int)x); i < Math.Min(x + width, w); i++)
            {
                int p = px[j * w + i];
                if (label ? R(p) > 155 && G(p) > 130 && B(p) > 95 : Math.Max(R(p), Math.Max(G(p), B(p))) > 87)
                {
                    l = Math.Min(l, i);
                    r = Math.Max(r, i);
                    t = Math.Min(t, j);
                    b = Math.Max(b, j);
                }
            }

        if (r - l < 3 || b - t < 4)
            return null;
        int nx = label ? 48 : 14, ny = label ? 12 : 14;
        var v = new List<byte>();
        v.Add((byte)Math.Min(255, (r - l + 1) * 40 / (b - t + 1)));
        for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
            {
                int red = 0, green = 0, blue = 0;
                for (int a = 0; a < 3; a++)
                    for (int c = 0; c < 3; c++)
                    {
                        int p = px[(t + (j * 6 + 2 * a + 1) * (b - t + 1) / (ny * 6)) * w + l + (i * 6 + 2 * c + 1) * (r - l + 1) / (nx * 6)];
                        red += R(p);
                        green += G(p);
                        blue += B(p);
                    }

                if (label)
                    v.Add((byte)(red / 9));
                else
                {
                    v.Add((byte)(red / 9));
                    v.Add((byte)(green / 9));
                    v.Add((byte)(blue / 9));
                }
            }

        return v.ToArray();
    }

    int Match(string type, byte[] v, int train)
    {
        if (v == null)
            return -1;
        if (train >= 0)
        {
            string k = type + train;
            if (!db.ContainsKey(k))
                db[k] = new List<byte[]>();
            db[k].Add(v);
            return train;
        }

        if (type == "i")
        {
            int emerald = 0;
            for (int i = 1; i < v.Length; i += 3)
                if (v[i + 1] > 85 && v[i + 1] > v[i] * 1.45 && v[i + 1] > v[i + 2] * 1.30)
                    emerald++;
            if (emerald >= 14)
                return 13;
        }

        double best = type == "i" ? 47 : 56;
        int pick = -1;
        foreach (var p in db)
            if (p.Key.StartsWith(type))
                foreach (var other in p.Value)
                {
                    double d = Math.Abs(v[0] - other[0]) * (type == "i" ? .45 : 1.5);
                    int s = 0;
                    for (int i = 1; i < v.Length; i++)
                        s += Math.Abs(v[i] - other[i]);
                    d += s / (double)v.Length;
                    if (d < best)
                    {
                        best = d;
                        pick = int.Parse(p.Key.Substring(1));
                    }
                }

        return pick;
    }

    struct Run
    {
        public int x, y, n;
        public Run(int a, int b, int c)
        {
            x = a;
            y = b;
            n = c;
        }
    }

    List<Run> Lines(bool teal)
    {
        var res = new List<Run>();
        for (int y = 0; y < h; y++)
        {
            int start = -1;
            for (int x = 0; x <= w; x++)
            {
                int p = x < w ? px[y * w + x] : 0;
                bool ok = teal ? R(p) < 102 && G(p) > 98 && B(p) > 100 && G(p) - R(p) > 45 && Math.Abs(G(p) - B(p)) < 49 : Math.Max(R(p), Math.Max(G(p), B(p))) > 115;
                if (ok)
                {
                    if (start < 0)
                        start = x;
                }
                else if (start >= 0)
                {
                    int n = x - start;
                    if (n >= Math.Max(48, w / 19) && n <= w)
                        res.Add(new Run(start, y, n));
                    start = -1;
                }
            }
        }

        return res;
    }

    // Grey plus signs distinguish locked slots from unreadable trait icons.
    bool Plus(double x, double y, double size)
    {
        int grey = 0, total = 0;
        for (int j = (int)(y - size * .6); j <= y + size * .6; j++)
            for (int i = (int)(x - size * .6); i <= x + size * .6; i++)
            {
                if (i < 0 || i >= w || j < 0 || j >= h)
                    return false;
                int p = px[j * w + i];
                total++;
                if (R(p) > 60 && R(p) < 155 && B(p) >= R(p) && B(p) - R(p) < 50 && Math.Abs(G(p) - R(p)) < 25)
                    grey++;
            }

        return total > 0 && grey > .09 * total && grey < .62 * total;
    }

    bool EmptyCard(double left, double bottom, double s)
    {
        // The empty panel has a centred muted label and an otherwise plain lower half.
        int text = 0, plain = 0, count = 0;
        for (int j = 0; j < 30; j++)
            for (int i = 0; i < 90; i++)
            {
                int x = (int)(left + (124 + i) * s), y = (int)(bottom + (-346 + j) * s);
                if (x < 0 || x >= w || y < 0 || y >= h)
                    return false;
                int p = px[y * w + x];
                if (R(p) > 66 && R(p) < 160 && B(p) >= R(p))
                    text++;
            }

        for (int j = 20; j < 290; j += 6)
            for (int i = 12; i < 329; i += 6)
            {
                int x = (int)(left + i * s), y = (int)(bottom - j * s);
                if (x < 0 || x >= w || y < 0 || y >= h)
                    return false;
                int p = px[y * w + x];
                count++;
                if (Math.Abs(R(p) - 17) < 6 && Math.Abs(G(p) - 19) < 6 && Math.Abs(B(p) - 26) < 7)
                    plain++;
            }

        return text > 220 && plain > .98 * count;
    }

    int[] OverviewRow(double x, double y, double s, int[] train)
    {
        var row = new int[3];
        for (int i = 0; i < 3; i++)
        {
            var icon = Sample(x + (39 + 102 * i) * s, y - 165 * s, 56 * s, 60 * s, false);
            row[i] = icon == null && Plus(x + (67 + 102 * i) * s, y - 61 * s, 11 * s) ? Locked : Math.Max(0, Match("i", icon, train == null ? -1 : train[i]));
        }

        return row;
    }

    public Dictionary<int, int[]> Scan(int slot = -1, int[] train = null, bool overview = false)
    {
        var result = new Dictionary<int, int[]>();
        var runs = Lines(true);
        // Unlock Stat spans both action columns. Anchor from its top edge
        // even when an overlay covers the right edge of the Change button.
        foreach (var u in runs.Where(z => z.n > w * .20 && z.n < w * .52))
        {
            double s = u.n / 621.0;
            if (!Plus(u.x - 456 * s, u.y + 100 * s, 38 * s))
                continue;
            for (int index = 2; index >= 0; index--)
            {
                double top = u.y - index * 388.5 * s;
                if (top < 0 || top + 955 * s >= h)
                    continue;
                int id = Match("d", Sample(u.x - 1262 * s, top + 758 * s, 580 * s, 115 * s, true), -1);
                if (id < 0)
                    continue;
                var row = new int[3];
                for (int k = 0; k < 3; k++)
                {
                    double y = top + k * 388.5 * s;
                    row[k] = Plus(u.x - 456 * s, y + 100 * s, 38 * s) ? Locked : Math.Max(0, Match("i", Sample(u.x - 337 * s, y + 103 * s, 63 * s, 65 * s, false), -1));
                }

                if (row.Count(v => v == 0) > 0 && runs.Any(z => z.y > u.y && z.y - u.y < 6 && Math.Abs(z.x - u.x) < 6 && z.n > u.n))
                    continue;
                result[id] = row;
                return result;
            }
        }

        foreach (var a in runs)
        {
            if (a.n < .075 * w || a.n > .35 * w)
                continue;
            var group = runs.Where(z => Math.Abs(z.x - a.x) < a.n * .035 && Math.Abs(z.n - a.n) < a.n * .05 && z.y >= a.y).ToList();
            double scale = a.n / 252.0;
            var second = group.FirstOrDefault(z => Math.Abs(z.y - a.y - 389 * scale) < 12 * scale);
            var third = group.FirstOrDefault(z => Math.Abs(z.y - a.y - 778 * scale) < 16 * scale);
            if (second.n == 0 || third.n == 0)
                continue;
            scale = (third.y - a.y) / 777.0;
            int id = Match("d", Sample(a.x - 1630 * scale, a.y + 758 * scale, 580 * scale, 115 * scale, true), slot);
            int j = 0;
            var row = new int[3];
            foreach (var line in new[]
            {
                a,
                second,
                third
            }

            )
            {
                row[j] = Math.Max(0, Match("i", Sample(line.x - 705 * scale, line.y + 103 * scale, 63 * scale, 65 * scale, false), train == null ? -1 : train[j]));
                j++;
            }

            if (row.All(v => v == 0))
                continue;
            result[id] = row;
            return result;
        }

        var edges = Lines(false);
        var anchors = new List<Run>();
        foreach (var a in edges.OrderByDescending(z => z.y))
        {
            double s = a.n / 339.0;
            if (a.y < 290 * s || a.n > w * .22 && a.n < w * .53)
                continue;
            if (a.n < .08 * w)
                continue;
            int id = Match("o", Sample(a.x + 13 * s, a.y - 279 * s, 313 * s, 43 * s, true), overview ? (int)((a.x + a.n * .5) * 7 / w) : -1);
            if (id < 0 || result.ContainsKey(id))
                continue;
            var row = OverviewRow(a.x, a.y, s, overview ? Parse(Setup)[id] : null);
            if (row.All(v => v == 0))
                continue;
            result[id] = row;
            anchors.Add(a);
            if (result.Count == 7)
                break;
        }

        if (anchors.Count > 0 && result.Count < 7)
        {
            var a = anchors.First();
            double s = a.n / 339.0;
            int first = result.First().Key;
            for (int i = 0; i < 7; i++)
                if (!result.ContainsKey(i))
                {
                    double x = a.x + (i - first) * 358.4 * s;
                    if (EmptyCard(x, a.y, s))
                        result[i] = new[]
                        {
                            Empty,
                            Empty,
                            Empty
                        };
                    else if (anchors.Count >= 3 && x >= -3 && x + 336 * s <= w)
                    {
                        var row = OverviewRow(x, a.y, s, null);
                        if (row.Any(v => v > 0 && v < Locked))
                            result[i] = row;
                    }
                }
        }

        return result;
    }
}
