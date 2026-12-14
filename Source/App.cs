using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Win32;
using Bitmap = System.Drawing.Bitmap;

[assembly: System.Reflection.AssemblyTitle("cc Castle Defence Build Scanner")]
[assembly: System.Reflection.AssemblyProduct("cc Castle Defence Build Scanner")]
[assembly: System.Reflection.AssemblyVersion("1.5.9.0")]
partial class Castle : Window
{
    const string BossName = "Max Boss Damage (Original)";
    const string BossCode = "123 456 165 728 862 182 158";
    static Build Boss()
    {
        return new Build(BossName, BossCode);
    }

    const string ink = "#F6F5FF", muted = "#ABAAC0", purple = "#BCA6FF", panel = "#1B1B26", button = "#2B2B3A", green = "#74ECA4", red = "#FF919B";
    static Brush C(string v)
    {
        return (Brush)new BrushConverter().ConvertFromString(v);
    }

    static TextBlock T(string s, double size = 14, string color = ink, bool bold = false)
    {
        return new TextBlock
        {
            Text = s,
            FontSize = size,
            Foreground = C(color),
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 3, 0, 3)
        };
    }

    static StackPanel Stack(bool horizontal = false)
    {
        return new StackPanel
        {
            Orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical
        };
    }

    static Border Card(UIElement e, string bg = panel, double pad = 16, double radius = 18)
    {
        return new Border
        {
            Child = e,
            CornerRadius = new CornerRadius(radius),
            Background = C(bg),
            Padding = new Thickness(pad),
            Margin = new Thickness(0, 0, 0, 10)
        };
    }

    static Grid Row(params object[] parts)
    {
        var g = new Grid();
        for (int i = 0; i < parts.Length; i += 2)
        {
            double n = Convert.ToDouble(parts[i]);
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = n > 0 ? new GridLength(n) : new GridLength(1, n == 0 ? GridUnitType.Star : GridUnitType.Auto) });
            var e = (UIElement)parts[i + 1];
            Grid.SetColumn(e, i / 2);
            g.Children.Add(e);
        }

        return g;
    }

    static Button Btn(string title, Action click, string bg = button, string fg = ink)
    {
        var b = new Button
        {
            Content = title,
            Background = C(bg),
            Foreground = C(fg),
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Cursor = Cursors.Hand,
            Margin = new Thickness(3),
            Padding = new Thickness(13, 10, 13, 10)
        };
        var frame = new FrameworkElementFactory(typeof(Border));
        frame.SetValue(Border.CornerRadiusProperty, new CornerRadius(11));
        frame.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        frame.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        frame.AppendChild(cp);
        b.Template = new ControlTemplate(typeof(Button))
        {
            VisualTree = frame
        };
        b.MouseEnter += (s, e) => b.Opacity = .77;
        b.MouseLeave += (s, e) => b.Opacity = 1;
        b.Click += (s, e) => click();
        return b;
    }

    static Dictionary<string, BitmapImage> sheets = new Dictionary<string, BitmapImage>();
    static Border Badge(string file, int x, int y, int w, int h, double width, double height)
    {
        if (!sheets.ContainsKey(file))
        {
            var im = new BitmapImage();
            using (var stream = typeof(Castle).Assembly.GetManifestResourceStream(file))
            {
                im.BeginInit();
                im.CacheOption = BitmapCacheOption.OnLoad;
                im.StreamSource = stream;
                im.EndInit();
                im.Freeze();
            }

            sheets[file] = im;
        }

        var brush = new ImageBrush(sheets[file])
        {
            ViewboxUnits = BrushMappingMode.RelativeToBoundingBox,
            Viewbox = new Rect(x / (double)sheets[file].PixelWidth, y / (double)sheets[file].PixelHeight, w / (double)sheets[file].PixelWidth, h / (double)sheets[file].PixelHeight),
            Stretch = Stretch.Fill
        };
        var b = new Border
        {
            Width = width,
            Height = height,
            Background = brush,
            CornerRadius = new CornerRadius(width > 30 ? 7 : width / 2),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 6, 0)
        };
        RenderOptions.SetBitmapScalingMode(b, BitmapScalingMode.HighQuality);
        return b;
    }

    static Border TraitIcon(int id, double size)
    {
        int[] centres =
        {
            0,
            42,
            97,
            149,
            43,
            94,
            151,
            201,
            312,
            205,
            259,
            91,
            256,
            37,
            311
        };
        if (id == 11 || id == 13)
            return Badge("Drops.png", 7, centres[id] - 20, 40, 40, size, size);
        int left = (id == 1 || id == 3 || id == 5 || id == 7 || id == 12 || id == 14) ? 0 : 309;
        return Badge("Traits.png", left, centres[id] - 21, 42, 42, size, size);
    }

    static StackPanel Slot(int id)
    {
        var line = Stack(true);
        int[] x =
        {
            823,
            689,
            420,
            555,
            286,
            153,
            19
        };
        line.Children.Add(Badge("Attachments.png", x[id] + 3, 37, 123, 100, 40, 33));
        line.Children.Add(T(Vision.slots[id], 14, ink, true));
        return line;
    }

    static StackPanel Trait(int id, string name, string colour, string mark, double size)
    {
        var line = Stack(true);
        line.HorizontalAlignment = HorizontalAlignment.Center;
        if (mark != "")
            line.Children.Add(T(mark + " ", size, colour, true));
        if (id > 0 && id < Vision.Locked)
            line.Children.Add(TraitIcon(id, size + 4));
        if (id == Vision.Locked)
        {
            var l = T("\uE72E  ", 12, muted);
            l.FontFamily = new FontFamily("Segoe MDL2 Assets");
            line.Children.Add(l);
        }

        var label = T(name, size, colour, true);
        label.Margin = new Thickness(0, 1, 0, 1);
        line.Children.Add(label);
        return line;
    }

    static void Menu(Button b, string[] options, Action<int> pick)
    {
        var m = new ContextMenu();
        for (int i = 0; i < options.Length; i++)
        {
            int j = i;
            var item = new MenuItem
            {
                Header = options[i],
                Padding = new Thickness(9, 5, 9, 5)
            };
            if (options.Length >= 15 && i > 0 && i < Vision.Locked && options[i] == Vision.traits[i])
                item.Icon = TraitIcon(i, 16);
            item.Click += (s, e) => pick(j);
            m.Items.Add(item);
        }

        m.PlacementTarget = b;
        m.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        m.IsOpen = true;
    }

    static Button Choice(string caption, string[] opts, Action<int> select, string bg = button, string fg = ink)
    {
        Button b = null;
        b = Btn(caption, () => Menu(b, opts, select), bg, fg);
        return b;
    }

    const string FarmCode = "BD0 BD0 BD0 BD0 BD0 BD0 BD0";
    const string FarmTip = "One Gold Drop and one Drop Chance per attachment. Move Speed is optional.";
    static Build FarmingBuild()
    {
        return new Build("Gold & drops", FarmCode)
        {
            Farming = true
        };
    }

    class Build
    {
        public bool Farming;
        public int Symbol;
        public int Required
        {
            get
            {
                return Data.Sum(row => row.Count(v => v > 0 && v < Vision.Locked));
            }
        }

        public string Name;
        public int[][] Data;
        public Build(string n, string code)
        {
            Name = n;
            Data = Vision.Parse(code);
            Symbol = n == BossName ? 8 : n == "Gold & drops" ? 11 : 1;
        }

        public Build AsTarget()
        {
            return new Build(Name, Code().Replace('F', '0').Replace('G', '0'))
            {
                Farming = this.Farming,
                Symbol = this.Symbol
            };
        }

        public string Code()
        {
            return string.Join(" ", Data.Select(a => new string (a.Select(i => "0123456789ABCDEFG"[i]).ToArray())));
        }

        public override string ToString()
        {
            return Name + "|" + Code() + (Farming ? "|farm" : "") + "|i" + Symbol;
        }

        public static Build Read(string s)
        {
            var p = s.Trim().Split('|');
            int symbol = 0;
            if (p.Length >= 3 && p.Last().StartsWith("i"))
            {
                if (!int.TryParse(p.Last().Substring(1), out symbol) || symbol < 1 || symbol > 14)
                    throw new FormatException();
                p = p.Take(p.Length - 1).ToArray();
            }

            bool farm = p.Length == 3 && p[2] == "farm" && p[1] == FarmCode;
            if ((p.Length != 2 && !farm) || p[0].Length < 1 || p[0].Length > 45 || p[0].Any(char.IsControl) || !System.Text.RegularExpressions.Regex.IsMatch(p[1], @"^[0-9A-G]{3}( [0-9A-G]{3}){6}$"))
                throw new Exception("Choose a valid Castle build.");
            if (p[0] == "Coins & drops · Draft" && p[1] == "12B 45B 16B 72B 16B 98B 15B")
                return FarmingBuild();
            var result = new Build(p[0], p[1])
            {
                Farming = farm
            };
            if (symbol > 0)
                result.Symbol = symbol;
            return result;
        }
    }

    const string blank = "000 000 000 000 000 000 000";
    List<Build> builds = new List<Build>
    {
        new Build("All-round damage", Vision.Setup),
        FarmingBuild(),
        Boss()
    };
    void PrepareTargets()
    {
        // Collapse only the exact legacy preset when both stock layouts exist.
        var original = builds.Find(b => b.Name == BossName && b.Code() == BossCode);
        var raid = builds.Find(b => b.Name == "Max Boss Damage" && b.Code() == "128 456 165 728 862 123 158");
        if (original != null && raid != null)
        {
            var selected = target == original ? raid : target;
            builds.Remove(original);
            active = builds.IndexOf(selected);
        }
        EnsureTarget();
    }

    void EnsureTarget()
    {
        if (target.Required != 0) return;
        bool drops = target.Symbol == 13 || target.Symbol == 11 ||
            target.Name.IndexOf("drop", StringComparison.OrdinalIgnoreCase) >= 0;
        int next = builds.FindIndex(b => b.Required > 0 && (!drops || b.Farming));
        if (next < 0)
        {
            next = builds.Count;
            builds.Add(drops ? FarmingBuild() : new Build("All-round damage", Vision.Setup));
        }
        active = next;
        status = "Empty draft kept in Builds. Comparing with " + target.Name + ".";
    }

    Build[] AvailableTargets()
    {
        return builds.Where(b => b.Required > 0).ToArray();
    }
    void AddPresets()
    {
        foreach (var b in builds)
            if (b.Name == "Max boss damage" && b.Code() == BossCode)
                b.Name = BossName;
        foreach (var preset in new[] {
            new Build("Max Boss Damage", "128 456 165 728 862 123 158") { Symbol = 8 },
            new Build("Nightmare Endless", "123 456 165 728 162 182 156") { Symbol = 6 },
            new Build("Hard Endless", "123 456 125 729 162 126 156") { Symbol = 9 }
        })
        {
            if (builds.Any(x => x.Name == preset.Name && x.Code() == preset.Code())) continue;
            string root = preset.Name;
            int suffix = 2;
            while (builds.Any(x => string.Equals(x.Name, preset.Name, StringComparison.OrdinalIgnoreCase)))
                preset.Name = root + " (" + suffix++ + ")";
            builds.Add(preset);
        }
    }
    Build current = new Build("Current", blank);
    int active, tab;
    bool busy, hot;
    string shortcut = "F8";
    Window overlay;
    Build target
    {
        get
        {
            return builds[active];
        }
    }

    string status = "Ready for a full row or individual screenshots.";
    string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CastleCompanion");
    StackPanel main = Stack(), side = Stack();
    ScrollViewer scroll = new ScrollViewer();
    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr w, int id, uint mods, uint key);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr w, int id);
    public Castle()
    {
        Title = "cc Castle Defence Build Scanner";
        Width = 1160;
        Height = 840;
        MinWidth = 1000;
        MinHeight = 640;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = C("#101017");
        FontFamily = new FontFamily("Segoe UI");
        AllowDrop = true;
        try
        {
            string file = Path.Combine(folder, "profile-1.5.3.txt");
            bool migrate = !File.Exists(file);
            if (migrate) file = Path.Combine(folder, "profile-1.5.txt");
            if (!File.Exists(file))
                file = Path.Combine(folder, "profile-1.1.txt");
            if (!File.Exists(file))
                file = Path.Combine(folder, "profile.txt");
            if (File.Exists(file))
            {
                var lines = File.ReadAllLines(file);
                var saved = lines.Skip(2).Select(x => Build.Read(x).AsTarget()).ToList();
                if (saved.Count > 0)
                {
                    int old = saved.FindIndex(b => b.Name == "Max boss damage · Draft" && b.Code() == "128 456 165 728 162 682 158");
                    if (old >= 0)
                        saved[old] = Boss();
                    else if (saved.Any(b => b.Name == "Max boss damage · Draft") && !saved.Any(b => b.Name == BossName))
                        saved.Add(Boss());
                    if (!saved.Any(b => b.Farming) && saved.Any(b => b.Name == "Coins & drops · Draft"))
                        saved.Add(FarmingBuild());
                    current = Build.Read(lines[1]); foreach(var row in current.Data) CheckRow(row);
                    active = Math.Max(0, Math.Min(saved.Count - 1, int.Parse(lines[0])));
                    builds = saved;
                }
            }
            if (migrate) AddPresets();
        }
        catch
        {
            AddPresets();
            status = "Could not load your saved profile.";
        }

        PrepareTargets();
        side.Margin = new Thickness(16, 25, 16, 15);
        main.Margin = new Thickness(30, 23, 30, 20);
        scroll.Content = main;
        scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        Content = Row(209, new Border { Background = C("#16161F"), Child = side }, 0, scroll);
        ((Grid)Content).Background = Background;
        SourceInitialized += (s, e) =>
        {
            var src = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
            src.AddHook(Hook);
            hot = RegisterHotKey(src.Handle, 17, 0x4000, 0x77);
            if (!hot)
            {
                shortcut = "Ctrl + Shift + F8";
                hot = RegisterHotKey(src.Handle, 17, 0x4006, 0x77);
            }

            Render();
        };
        Closing += (s, e) =>
        {
            if (hot)
                UnregisterHotKey(new WindowInteropHelper(this).Handle, 17);
        };
        PreviewKeyDown += (s, e) =>
        {
            if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control && !(e.OriginalSource is TextBox))
            {
                e.Handled = true;
                Paste();
            }
        };
        DragOver += (s, e) =>
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        };
        Drop += (s, e) =>
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                Scan((string[])e.Data.GetData(DataFormats.FileDrop), null);
        };
    }

    IntPtr Hook(IntPtr h, int m, IntPtr a, IntPtr b, ref bool handled)
    {
        if (m == 786 && a.ToInt32() == 17)
        {
            Toggle();
            handled = true;
        }

        return IntPtr.Zero;
    }

    void Save()
    {
        if (testingShare)
            return;
        EnsureTarget();
        try
        {
            Directory.CreateDirectory(folder);
            string f = Path.Combine(folder, "profile-1.5.3.txt");
            File.WriteAllLines(f + ".tmp", new[] { active.ToString(), current.ToString() }.Concat(builds.Select(x => x.ToString())));
            if (File.Exists(f))
                File.Replace(f + ".tmp", f, null);
            else
                File.Move(f + ".tmp", f);
        }
        catch
        {
            status = "Could not save changes to this PC.";
        }
    }

    void Change()
    {
        Save();
        Render();
    }

    int editing = -1;
    Build draft
    {
        get
        {
            return builds[editing];
        }
    }

    void Go(int i)
    {
        editorNote = "";
        editing = -1;
        tab = i;
        scroll.ScrollToTop();
        Render();
    }

    static Border Hero(UIElement e)
    {
        var h = Card(e, panel, 21, 22);
        h.Background = new LinearGradientBrush(Color.FromRgb(63, 44, 112), Color.FromRgb(31, 29, 54), 15);
        return h;
    }

    void Render()
    {
        EnsureTarget();
        side.Children.Clear();
        main.Children.Clear();
        var mark = Badge("Lavender.png", 0, 0, 1254, 1254, 102, 102);
        mark.HorizontalAlignment = HorizontalAlignment.Center;
        mark.CornerRadius = new CornerRadius(0);
        mark.Margin = new Thickness(0);
        side.Children.Add(mark);
        var brand = T("Castle Defence", 19, ink, true);
        brand.TextAlignment = TextAlignment.Center;
        side.Children.Add(brand);
        var sub = T("Build Scanner", 15, purple, true);
        sub.TextAlignment = TextAlignment.Center;
        sub.Margin = new Thickness(0, 0, 0, 23);
        side.Children.Add(sub);
        string[] tabs =
        {
            "Scanner",
            "Builds",
            "How to Use"
        };
        string[] icons =
        {
            "\uE722",
            "\uE8F1",
            "\uE897"
        };
        for (int i = 0; i < 3; i++)
        {
            int j = i;
            var nav = Btn("", () => Go(j), tab == i ? "#383051" : "#16161F");
            var icon = T(icons[i], 17, tab == i ? purple : muted);
            icon.FontFamily = new FontFamily("Segoe MDL2 Assets");
            nav.Content = Row(32, icon, 106, T(tabs[i], 15, tab == i ? ink : muted, true));
            side.Children.Add(nav);
        }

        side.Children.Add(T("\nQUICK ACCESS", 11, muted, true));
        side.Children.Add(Btn((overlay == null ? "Show" : "Hide") + " overlay", Toggle));
        if (hot)
            side.Children.Add(T("   " + shortcut, 12, muted));
        side.Children.Add(T("\n●   Local only", 12, green, true));
        side.Children.Add(T("Screenshots stay on this PC.", 12, muted));
        if (tab == 1)
            main.Children.Add(T(editing < 0 ? "Builds" : draft.Farming ? "Build details" : "Edit build", 31, ink, true));
        else
            main.Children.Add(Row(0, T(tabs[tab], 31, ink, true), -1, TraitIcon(target.Symbol, 27), -1, Choice(target.Name + "    ▾", AvailableTargets().Select(x => x.Name).ToArray(), i =>
            {
                active = builds.IndexOf(AvailableTargets()[i]);
                Change();
            }, "#302745", purple)));
        main.Children.Add(T("", 6));
        if (tab == 0)
            Scanner();
        else if (tab == 1)
            Editor();
        else
            Help();
        RefreshOverlay();
    }

    // Match each copy once. The saved layout only breaks ties between surplus copies.
    int[][] Plan()
    {
        var data = current.Data;
        var need = target.Data.Select(row => row.Where(v => v > 0 && v < Vision.Locked).ToList()).ToArray();
        var result = data.Select(row => new int[row.Length]).ToArray();
        for (int pass = 0; pass < (target.Farming ? 1 : 2); pass++)
            for (int i = 0; i < data.Length; i++)
                for (int k = 0; k < data[i].Length; k++)
                {
                    int v = data[i][k];
                    if (result[i][k] == 0 && (pass == 0 ? need[i].Remove(v) : need.Any(row => row.Remove(v))))
                        result[i][k] = -1;
                }

        var missing = need.SelectMany(row => row).ToList();
        var spare = from i in Enumerable.Range(0, data.Length)
                    from k in Enumerable.Range(0, data[i].Length)
                    let v = data[i][k]
                    where result[i][k] == 0 && v > 0 && v < Vision.Locked
                    orderby target.Farming && v == 14
                    select new { i, k, v };
        foreach (var slot in spare)
        {
            int i = slot.i;
            var pool = target.Farming ? need[i] : missing;
            int j = pool.FindIndex(v => !data[i].Contains(v) && !result[i].Contains(v));
            if (j >= 0 && !data[i].Contains(0))
            {
                result[i][slot.k] = pool[j];
                pool.RemoveAt(j);
            }
            else if (target.Farming && slot.v == 14)
                result[i][slot.k] = -2;
        }
        return result;
    }

    int[] Advice(int id)
    {
        return Plan()[id];
    }

    int Matched()
    {
        return Plan().Sum(row => row.Count(x => x == -1));
    }

    string Progress()
    {
        if (target.Required == 0) return "Select a build with traits";
        if (scanFailed || busy || current.Data.Any(r=>Repeated(r)||(r.Contains(0)&&r.Any(Real)))) return "Check scan";
        return Matched() + " / " + target.Required + " required traits matched";
    }

    int focusTrait;
    bool scanFailed, partialScan;
    const string amber = "#FFD193";
    static bool Real(int v) { return v>0 && v<Vision.Locked; }
    static void CheckRow(int[] row)
    {
        var repeated=row.Where(Real).GroupBy(x=>x).Where(g=>g.Count()>1).Select(g=>g.Key).ToArray();
        for(int i=0;i<row.Length;i++)if(repeated.Contains(row[i]))row[i]=0;
    }
    static bool Repeated(int[] row) { return row.Where(Real).Distinct().Count()!=row.Count(Real); }
    class GuidePlan
    {
        public int[][] marks=Enumerable.Range(0,7).Select(i=>new int[3]).ToArray();
        public int[] missing=new int[15];
        public int selected, rows;
        public string note;
        public GuidePlan(string text) { note=text; }
    }
    GuidePlan Recommend()
    {
        var data=current.Data;
        if(busy)return new GuidePlan("Reading your scan…");
        if(scanFailed)return new GuidePlan("Scan failed. Check your gear before spending tokens.");
        int bad=Array.FindIndex(data,Repeated);
        if(bad>=0)return new GuidePlan("Check "+Vision.slots[bad]+". A trait appears twice.");
        int gap=Array.FindIndex(data,r=>r.Contains(0)&&r.Any(Real)); if(gap>=0)return new GuidePlan("Check "+Vision.slots[gap]+". Tap Unknown to fill in unreadable traits.");
        if(data.Any(r=>r.Contains(0)||r.Contains(Vision.Empty)))
            return new GuidePlan(current.Code()==blank?"Scan your gear or enter your traits below.":"Fill missing traits or mark locked slots to see options.");
        if(target.Data.Any(Repeated))return new GuidePlan("Check repeated traits in this build.");
        var g=new GuidePlan("Build matched. No changes needed.");
        var need=new int[15];
        var have=new int[15];
        foreach(int t in target.Data.SelectMany(r=>r).Where(Real)) need[t]++;
        foreach(int t in data.SelectMany(r=>r).Where(Real)) have[t]++;
        for(int t=1;t<=14;t++)g.missing[t]=Math.Max(0,need[t]-have[t]);
        g.selected=g.missing[focusTrait]>0?focusTrait:Array.FindIndex(g.missing,n=>n>0);
        var used=new HashSet<int>();
        for(int i=0;i<7;i++)
        {
            bool eligible=false;
            for(int k=0;k<3;k++)
            {
                int v=data[i][k];
                if(!Real(v))continue;
                if(have[v]<=need[v])g.marks[i][k]=-1;
                else if(g.selected>0&&!data[i].Contains(g.selected))
                {
                    g.marks[i][k]=g.selected;
                    eligible=true;
                    if(need[v]>0)used.Add(v);
                }
                else if(target.Farming&&v==14)g.marks[i][k]=-2;
            }
            if(eligible)g.rows++;
        }
        if(g.selected>0)
        {
            int n=Math.Min(g.rows,g.missing[g.selected]);
            g.note=n==0?"No direct swap for "+Vision.traits[g.selected]+". Keep your required traits.":
                "Pick any one amber slot for "+Vision.traits[g.selected]+". Update your scan after a swap.";
            if(used.Count>0)g.note+=" Max to replace: "+string.Join(", ",used.Select(v=>Vision.traits[v]+" ×"+(have[v]-need[v])))+".";
        }
        return g;
    }
    void ShowChanges(StackPanel panel, GuidePlan guide, bool compact)
    {
        if(guide.selected>0)
        {
            var chips=new WrapPanel();
            chips.Children.Add(T("Still needed  ",compact?12:14,ink,true));
            for(int t=1;t<=14;t++)if(guide.missing[t]>0)
            {
                int id=t;
                bool selected=id==guide.selected;
                var chip=Btn(Vision.traits[id]+" ×"+guide.missing[id],()=>{focusTrait=id;Render();},
                    selected?"#D2BEFF":button,selected?"#241C39":ink);
                chip.Padding=new Thickness(9,5,9,5);
                chips.Children.Add(chip);
            }
            panel.Children.Add(chips);
        }
        panel.Children.Add(T(guide.note,compact?12:14,guide.selected>0?amber:purple,true));
    }

    void Scanner()
    {
        var intro = Stack();
        intro.Children.Add(T("IMPORT LOADOUT", 11, purple, true));
        intro.Children.Add(T("Drop screenshots here", 24, ink, true));
        intro.Children.Add(T("All seven cards together, or one attachment at a time.", 14, "#D3CDE9"));
        var buttons = Stack(true);
        buttons.VerticalAlignment = VerticalAlignment.Center;
        buttons.Children.Add(Btn("Paste   Ctrl + V", Paste, "#514576"));
        buttons.Children.Add(Btn("Choose files", Browse, "#D3C1FF", "#25183D"));
        main.Children.Add(Hero(Row(0, intro, -1, buttons)));
        main.Children.Add(T(status, 13, busy ? purple : muted));
        ShowChanges(main, Recommend(), false);
        main.Children.Add(Row(0, T("Your loadout", 21, ink, true), -1, T(Progress() + "    ", 14, green, true), -1, Btn("Totals ↓", () => scroll.ScrollToBottom(), "#382E53", purple), -1, Btn("Clear", () =>
        {
            if (MessageBox.Show("Clear all seven scanned cards?", "Clear loadout", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                current = new Build("Current", blank);
                scanFailed=partialScan=false;
                status = "Loadout cleared.";
                Change();
            }
        })));
        main.Children.Add(T(target.Farming ? FarmTip : "Green means keep. Amber slots are alternatives. Tap a changed trait to update the totals.", 13, muted));
        Table(false);
        Totals();
    }

    int TraitCount(int id, bool matched)
    {
        int count = 0;
        for (int i = 0; i < 7; i++)
        {
            var actions = Advice(i);
            for (int k = 0; k < 3; k++)
                if (matched ? (actions[k] == -1 && current.Data[i][k] == id) : target.Data[i][k] == id)
                    count++;
        }

        return count;
    }

    void Totals()
    {
        var box = Stack();
        box.Children.Add(Row(0, T("Trait totals", 21, ink, true), -1, T(target.Name + "     ", 14, purple, true), -1, Btn("Back to top ↑", () => scroll.ScrollToTop())));
        box.Children.Add(T("Matched / required across all attachments", 13, muted));
        var grid = new System.Windows.Controls.Primitives.UniformGrid
        {
            Columns = 2,
            Margin = new Thickness(-4, 8, -4, 0)
        };
        foreach (int id in new[]
        {
            1,
            2,
            8,
            6,
            5,
            4,
            3,
            7,
            9,
            10,
            11,
            12,
            13,
            14
        }.OrderByDescending(x => TraitCount(x, false)))
        {
            int need = TraitCount(id, false);
            if (need == 0)
                continue;
            int got = TraitCount(id, true);
            bool done = got == need;
            var meter = new Grid
            {
                Width = 66,
                Height = 5,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            meter.Children.Add(new Border { Background = C("#424052"), CornerRadius = new CornerRadius(3) });
            meter.Children.Add(new Border { Width = 66.0 * got / need, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(3), Background = C(done ? green : purple) });
            var entry = Row(34, TraitIcon(id, 24), 0, T(Vision.traits[id], 14, ink, true), 76, meter, -1, T((done ? "✓  " : "") + got + " / " + need, 14, done ? green : ink, true));
            var item = Card(entry, done ? "#173329" : "#262634", 11, 12);
            item.Margin = new Thickness(4);
            grid.Children.Add(item);
        }

        box.Children.Add(grid);
        if (target.Required == 0)
            box.Children.Add(T("Set your targets in Builds to see totals.", 14, muted));
        if (target.Farming)
            box.Children.Add(T("Move Speed is optional and excluded from the total.", 13, purple));
        box.Children.Add(Row(0, T("Total matched", 15, ink, true), -1, T(Matched() + " / " + target.Required, 17, green, true)));
        main.Children.Add(Card(box));
    }

    void Table(bool edit)
    {
        var marks = edit ? new GuidePlan("").marks : Recommend().marks;
        var data = edit ? draft : current;
        var names = Vision.traits.Concat(new[] { "Locked", "Not equipped" }).ToArray();
        if (edit)
            names = names.Take(Vision.Locked).ToArray();
        names[0] = edit ? "No target" : "Unknown";
        bool farmEdit = edit && data.Farming;
        var box = Stack();
        box.Children.Add(Row(140, T("ATTACHMENT", 11, muted, true), 0, T(farmEdit ? "  REQUIRED" : "  TRAIT  1", 11, muted, true), 0, T(farmEdit ? "  REQUIRED" : "  TRAIT  2", 11, muted, true), 0, T(farmEdit ? "  OPTIONAL" : "  TRAIT  3", 11, muted, true)));
        for (int i = 0; i < 7; i++)
        {
            int id = i;
            if (!edit && data.Data[i].All(z => z == Vision.Empty))
            {
                box.Children.Add(Row(140, Slot(i), 0, Btn("Not equipped    ·    Add manually", () =>
                {
                    data.Data[id] = new int[3];
                    Change();
                }, "#22222E", muted)));
                continue;
            }

            var actions = marks[i];
            var cells = new Button[3];
            for (int j = 0; j < 3; j++)
            {
                int k = j;
                int v = data.Data[i][j], a = actions[j];
                string name = v == 0 ? (edit ? "+ Add trait" : "+ Add trait") : names[v];
                if (farmEdit)
                {
                    var label = Btn("", () =>
                    {
                    }, j == 2 ? "#302945" : "#163826");
                    label.Content = Trait(j == 2 ? 14 : v, j == 2 ? "Move Speed" : name, j == 2 ? purple : green, "", 14);
                    label.IsHitTestVisible = false;
                    label.Focusable = false;
                    cells[j] = label;
                    continue;
                }


                string bg = edit ? "#302945" : a == -2 ? "#302945" : a < 0 ? "#163826" : a > 0 ? "#413027" : button;
                string fg = edit || a == -2 ? purple : a < 0 ? green : a > 0 ? amber : muted;
                var cell = Choice("", names, z =>
                {
                    if(Real(z)&&data.Data[id].Where((x,col)=>col!=k).Contains(z)){MessageBox.Show("Already on this attachment.");return;} if(!edit)scanFailed=false;
                    if (z == Vision.Empty)
                        data.Data[id] = new[]
                        {
                            z,
                            z,
                            z
                        };
                    else
                        data.Data[id][k] = z;
                    if (edit)
                    {
                        undoOwner = null;
                        editorNote = "";
                    }

                    Change();
                }, v == Vision.Locked ? "#22222E" : bg, fg);
                cell.Padding = new Thickness(3, 3, 3, 3);
                var content = Stack();
                content.Children.Add(Trait(v, name, fg, edit ? "" : a == -2 ? "" : a < 0 ? "✓" : a > 0 ? "" : "", 14));

                if (!edit && a == -2)
                    content.Children.Add(T("Optional", 11, purple));
                if (!edit && a > 0)
                    content.Children.Add(T(target.Farming && v==14 ? "Optional swap" : "Option", 12, amber));
                cell.Content = content;
                cell.MinHeight = edit ? 41 : 46;
                cells[j] = cell;
            }

            box.Children.Add(Row(140, Slot(i), 0, cells[0], 0, cells[1], 0, cells[2]));
        }

        main.Children.Add(Card(box));
    }

    void Use(int i)
    {
        if (builds[i].Required == 0)
        {
            tab = 1;
            editing = i;
            editorNote = "Pick at least one trait or scan a screenshot to finish this draft.";
            Render();
            return;
        }
        active = i;
        Save();
        Go(0);
    }

    void Manage(int option)
    {
        if (option == 0)
            RenameBuild();
        if (option == 1)
            Export();
        if (option == 2)
        {
            if (builds.Count == 1)
            {
                MessageBox.Show("Keep at least one build.");
                return;
            }

            if (MessageBox.Show("Delete " + draft.Name + "?", "Delete build", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                return;
            builds.RemoveAt(editing);
            if (active > editing)
                active--;
            else if (active == editing)
                active = 0;
            editing = -1;
            Change();
        }
    }

    void Editor()
    {
        if (editing < 0)
        {
            main.Children.Add(Row(0, T("Select a build or create your own.", 15, muted), -1, Btn("Import code", () => CodeDialog(null), "#44356A"), -1, Btn("Import file", Import), -1, Btn("+ New build", CreateNew, "#7652CD")));
            main.Children.Add(T("", 6));
            for (int i = 0; i < builds.Count; i++)
            {
                int j = i;
                var b = builds[i];
                bool selected = i == active && b.Required > 0;
                var info = Stack();
                var controls = Stack(true);
                controls.VerticalAlignment = VerticalAlignment.Center;
                if (selected)
                    info.Children.Add(T("✓   IN USE", 11, green, true));
                info.Children.Add(T(b.Name, 20, ink, true));
                string description = b.Name == "All-round damage" ? "Everyday damage across waves and bosses" : b.Farming ? FarmTip : b.Name == BossName ? "Single boss fights  ·  " + b.Required + " required traits" : b.Data.Sum(a => a.Count(v => v > 0)) + " of 21 targets set";
                if (b.Required == 0) description = "Empty draft · Add traits to use this build";
                info.Children.Add(T(description, 14, muted));
                if (b.Required > 0) controls.Children.Add(Btn("Share", () => CodeDialog(b), "#302745", purple));
                controls.Children.Add(Btn(b.Farming ? "View" : "Edit", () =>
                {
                    editorNote = "";
                    editing = j;
                    scroll.ScrollToTop();
                    Render();
                }));
                if (b.Required > 0) controls.Children.Add(Btn(selected ? "Open scanner" : "Use build", () => Use(j), selected ? "#D0BEFF" : "#44356A", selected ? "#211637" : ink));
                var row = Row(62, IconButton(b, false), 0, info, -1, controls);
                main.Children.Add(selected ? Hero(row) : Card(row, panel, 21, 22));
            }

            return;
        }

        main.Children.Add(Row(-1, Btn("‹  All builds", () => Go(1)), -1, IconButton(draft, true), 0, T("   " + draft.Name, 19, ink, true), -1, Btn("Share", () => CodeDialog(draft), "#44356A"), -1, Choice("More  ▾", new[] { "Rename", "Export file", "Delete" }, Manage), -1, Btn("Use build", () => Use(editing), "#7652CD")));
        if (draft.Farming)
            main.Children.Add(T(FarmTip, 14, muted));
        else
            EditorBar();
        Table(true);
    }

    void RenameBuild()
    {
        var w = new Window
        {
            Title = "Rename build",
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = 400,
            Height = 190,
            ResizeMode = ResizeMode.NoResize,
            Background = C(panel)
        };
        var p = Stack();
        p.Margin = new Thickness(20);
        var t = new TextBox
        {
            Text = draft.Name,
            MaxLength = 45,
            Padding = new Thickness(8),
            FontSize = 16
        };
        p.Children.Add(T("Build name"));
        p.Children.Add(t);
        var b = Btn("Save", () =>
        {
            var n = t.Text.Trim();
            if (n.Length == 0 || n.Contains("|") || builds.Any(x => x.Name == n))
            {
                MessageBox.Show("Choose a unique name without |.");
                return;
            }

            draft.Name = n;
            w.Close();
            Change();
        }, "#7752C7");
        b.IsDefault = true;
        p.Children.Add(b);
        w.Content = p;
        w.ShowDialog();
    }

    void Export()
    {
        try
        {
            var d = new SaveFileDialog
            {
                Filter = "Castle build|*.castle",
                FileName = "Build.castle"
            };
            if (d.ShowDialog() == true)
                File.WriteAllText(d.FileName, draft.ToString());
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    void Import()
    {
        try
        {
            var d = new OpenFileDialog
            {
                Filter = "Castle build|*.castle"
            };
            if (d.ShowDialog() != true)
                return;
            if (new FileInfo(d.FileName).Length > 500)
                throw new Exception("Invalid build.");
            AddCopy(Build.Read(File.ReadAllText(d.FileName)).AsTarget());
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    void Help()
    {
        var steps = Stack();
        steps.Children.Add(Row(0, T("Your first scan", 21, ink, true), -1, Btn("Open scanner", () => Go(0), "#D3C1FF", "#25183D")));
        steps.Children.Add(Row(32, T("1", 17, purple, true), 0, T("In Scanner, choose a build at the top right.", 15)));
        steps.Children.Add(Row(32, T("2", 17, purple, true), 0, T("Press Win + Shift + S. Capture all seven cards or one full attachment panel.", 15)));
        steps.Children.Add(Row(32, T("3", 17, purple, true), 0, T("Return to Scanner and press Ctrl + V. Click any misread trait to fix it.", 15)));
        main.Children.Add(Hero(steps));
        var key = Stack();
        key.Children.Add(Row(0, T("✓  Keep", 15, green, true), 0, T("Option", 15, amber, true), 0, T("Optional", 15, purple, true), 0, T("Locked · Skip", 15, muted, true)));
        key.Children.Add(T("Follow the green arrow to see what to roll. Trait order on each card doesn’t matter.", 14, muted));
        key.Children.Add(T("Click Totals to see what’s missing. Use Clear before switching loadouts.", 14, muted));
        main.Children.Add(Card(key));
        main.Children.Add(Row(0, Guide("Make a build", "Choose Builds → New build. Pick a name and icon, then paste a screenshot or start blank.\nClick any slot to pick a trait. Changes save automatically."), 12, T(""), 0, Guide("Share or import", "In Builds, choose Share → Copy code and send it to a friend.\nTo use their code, choose Import code, paste it and click Save a copy.")));
        main.Children.Add(Guide("Use the overlay", "Click Show overlay and drag the title to move it. After a reroll, take a new screenshot and click Paste in the overlay to refresh it."));
    }

    static Border Guide(string heading, string tip)
    {
        var p = Stack();
        p.Children.Add(T(heading, 17, ink, true));
        foreach (string line in tip.Split('\n'))
            p.Children.Add(T(line, 14, muted));
        return Card(p);
    }

    void Browse()
    {
        var d = new OpenFileDialog
        {
            Filter = "Screenshots|*.png;*.jpg;*.jpeg;*.bmp;*.webp",
            Multiselect = true
        };
        if (d.ShowDialog() == true)
            Scan(d.FileNames, null);
    }

    void Paste()
    {
        ReadClipboard(false);
    }

    void ReadClipboard(bool overlayPaste)
    {
        try
        {
            if (!overlayPaste && tab == 1 && Clipboard.ContainsText() && Clipboard.GetText().TrimStart().StartsWith("CC1-"))
            {
                CodeDialog(null, Clipboard.GetText());
                return;
            }

            var im = Clipboard.GetImage();
            if (im == null)
            {
                MessageBox.Show("Copy a screenshot first with Win + Shift + S.");
                return;
            }

            im.Freeze();
            Scan(null, im, overlayPaste);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    static Dictionary<int, int[]> ReadImage(string path, BitmapSource image)
    {
        if (path != null)
        {
            using (var s = File.OpenRead(path))
            {
                image = BitmapFrame.Create(s, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad);
            }
        }

        if ((long)image.PixelWidth * image.PixelHeight > 36000000)
            throw new Exception("Image too large");
        var src = new FormatConvertedBitmap(image, PixelFormats.Bgr32, null, 0);
        using (var b = new Bitmap(src.PixelWidth, src.PixelHeight, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
        {
            var d = b.LockBits(new System.Drawing.Rectangle(0, 0, b.Width, b.Height), System.Drawing.Imaging.ImageLockMode.WriteOnly, b.PixelFormat);
            try
            {
                src.CopyPixels(Int32Rect.Empty, d.Scan0, d.Stride * b.Height, d.Stride);
            }
            finally
            {
                b.UnlockBits(d);
            }

            return new Vision(b).Scan();
        }
    }

    async void Scan(string[] paths, BitmapSource clip, bool overlayPaste = false)
    {
        if (!overlayPaste && tab == 1 && editing >= 0)
        {
            ScanEditor(paths, clip);
            return;
        }

        if (busy)
            return;
        busy = true;
        status = "Reading icons…";
        Go(0);
        int failed = 0;
        var beforeScan=current.Code(); var seen = new HashSet<int>();
        try
        {
            foreach (string path in paths ?? new string[]
            {
                null
            }

            )
            {
                Dictionary<int, int[]> hits;
                try
                {
                    hits = await Task.Run(() => ReadImage(path, clip));
                }
                catch
                {
                    failed++;
                    continue;
                }

                if (hits.Count == 0)
                {
                    failed++;
                    continue;
                }

                foreach (var pair in hits)
                {
                    int id = pair.Key;
                    if (id < 0)
                    {
                        id = ChooseSlot(path, pair.Value);
                        if (id < 0)
                        {
                            failed++;
                            continue;
                        }
                    }

                    CheckRow(pair.Value);
                    if (pair.Value.Contains(0) && current.Data[id].Any(x => x != 0) && MessageBox.Show("Some traits on " + Vision.slots[id] + " were unreadable. Replace the previous card and review the gaps?", "Partial scan", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                    {
                        failed++;
                        continue;
                    }

                    current.Data[id] = pair.Value;
                    seen.Add(id);
                }
            }

            scanFailed=failed>0||seen.Count==0;
            partialScan=seen.Count<7 && current.Data.All(r=>!r.Contains(0));
            int empty = seen.Count(i => current.Data[i][0] == Vision.Empty), locked = seen.Sum(i => current.Data[i].Count(t => t == Vision.Locked));
            int missing = seen.Sum(i => current.Data[i].Count(x => x == 0));
            status = (seen.Count == 0 ? "No cards read. Try a full PNG or see How to Use." : (seen.Count == 1 ? Vision.slots[seen.First()] + " updated" : (seen.Count - empty) + " equipped" + (empty > 0 ? "  ·  " + empty + " empty" : "")) + (locked > 0 ? "  ·  " + locked + " locked" : "") + (missing > 0 ? "  ·  " + missing + " to review" : "")) + (failed > 0 ? "   Skipped: " + failed : "");
            if(!scanFailed && missing==0 && beforeScan==current.Code())status=seen.Count+" of 7 read. No changes.";
        }
        finally
        {
            if(partialScan && !scanFailed)status+=" · Other rows unchanged";
            busy = false;
            Change();
        }
    }

    int ChooseSlot(string file, int[] traits)
    {
        int choice = -1;
        var w = new Window
        {
            Owner = this,
            Title = "Select attachment",
            Width = 380,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = C(panel)
        };
        var p = Stack();
        p.Margin = new Thickness(20);
        p.Children.Add(T("Which attachment is this?", 18, ink, true));
        p.Children.Add(T(file == null ? "Clipboard" : Path.GetFileName(file), 13, muted));
        p.Children.Add(T(string.Join(" · ", traits.Select(i => i == Vision.Locked ? "Locked" : i == Vision.Empty ? "Empty" : Vision.traits[i])), 13, purple));
        for (int i = 0; i < 7; i++)
        {
            int j = i;
            p.Children.Add(Btn(Vision.slots[i], () =>
            {
                choice = j;
                w.Close();
            }));
        }

        w.Content = p;
        w.ShowDialog();
        return choice;
    }

    void Toggle()
    {
        if (overlay != null)
        {
            overlay.Close();
            return;
        }

        overlay = new Window
        {
            Title = "cc Castle Defence Build Scanner · Overlay",
            Width = 410,
            SizeToContent = SizeToContent.Height,
            Topmost = true,
            ShowInTaskbar = false,
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            Left = SystemParameters.WorkArea.Right - 430,
            Top = 50,
            ResizeMode = ResizeMode.NoResize
        };
        overlay.Closed += (s, e) =>
        {
            overlay = null;
            Render();
        };
        Render();
        overlay.Show();
    }

    void RefreshOverlay()
    {
        if (overlay == null)
            return;
        var p = Stack();
        var title = T(target.Name, 16, purple, true);
        title.Cursor = Cursors.SizeAll;
        title.MouseLeftButtonDown += (s, e) => overlay.DragMove();
        p.Children.Add(Row(0, title, -1, Btn("Paste", () => ReadClipboard(true)), -1, Btn("×", Toggle)));
        p.Children.Add(T(busy ? "Reading…" : "Last scan  /  " + status, 12, muted));
        p.Children.Add(T(Progress(), 13, Matched() == target.Required ? green : purple, true));
        if (target.Farming)
            p.Children.Add(T("Gold Drop " + TraitCount(11,true) + "/7    ·    Drop Chance " + TraitCount(13,true) + "/7", 12, ink));
        var guide=Recommend();
        ShowChanges(p,guide,true);
        var plan=guide.marks;
        var body = Stack();
        for (int i = 0; i < 7; i++)
        {
            var a = plan[i];
            var row = current.Data[i];
            var summary = Stack();
            if (row[0] == Vision.Empty || row.All(x => x == 0))
                summary.Children.Add(T(row[0] == Vision.Empty ? "Not equipped" : "Not scanned", 13, muted));
            else
            {
                int locks = row.Count(x => x == Vision.Locked);
                for (int k = 0; k < 3; k++)
                {
                    int v = row[k];
                    if (v == Vision.Locked)
                        continue;

                    var line = Stack(true);
                    line.Children.Add(Trait(v, v == 0 ? "Review" : Vision.traits[v], a[k] == -2 ? purple : a[k] < 0 ? green : a[k] > 0 ? amber : muted, a[k] == -2 ? "" : a[k] < 0 ? "✓" : a[k] > 0 ? "" : "", 12));

                    if (a[k] == -2)
                        line.Children.Add(T("  ·  Optional", 11, purple));
                    if (a[k] > 0)
                        line.Children.Add(T("  ·  Option", 11, amber));
                    summary.Children.Add(line);
                }

                if (locks > 0)
                    summary.Children.Add(T(locks + " locked", 11, muted));
            }

            var entry = Row(87, T(Vision.slots[i], 13, ink, true), 0, summary);
            body.Children.Add(new Border { Child = entry, BorderBrush = C("#343443"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 4, 0, 4) });
        }

        p.Children.Add(new ScrollViewer { Content = body, MaxHeight = Math.Max(240, SystemParameters.WorkArea.Height - 215), VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        overlay.Content = Card(p, "#F5181821");
    }

    [STAThread]
    static void Main(string[] args)
    {
        Vision.Load(typeof(Castle).Assembly.GetManifestResourceStream("patterns.bin"));
        var app = new Application
        {
            ShutdownMode = ShutdownMode.OnMainWindowClose
        };
        var win = new Castle();
        if (args.Length > 0 && args[0] == "--test")
        {
            win.testingShare = true;
            foreach (var preset in win.builds.Where(x => x.Required > 0))
                if (Decode(ShareCode(preset)).Code() != preset.Code())
                    throw new Exception("Trait round trip");
            win.Show();
            win.builds = new List<Build> { Boss(), new Build("Max Boss Damage", "128 456 165 728 862 123 158"), FarmingBuild() };
            win.active = 0;
            win.PrepareTargets();
            if (win.builds.Count != 2 || win.target.Name != "Max Boss Damage")
                throw new Exception("Duplicate boss presets");
            var empty = new Build("Drop chance build", blank) { Symbol = 13 };
            win.builds.Add(empty);
            win.active = win.builds.Count - 1;
            win.current = new Build("Current","DEB EBD DBF DEB BED BEF EBD");
            win.PrepareTargets();
            if (!win.target.Farming || win.Matched()!=13 || win.target.Required!=14 ||
                win.Advice(5)[1]!=13 || win.TraitCount(11,true)!=7 || win.TraitCount(13,true)!=6 ||
                !win.builds.Contains(empty) || win.AvailableTargets().Contains(empty))
                throw new Exception("Empty farming draft recovery");
            if(win.Recommend().rows!=1||win.Recommend().marks[5][1]!=13) throw new Exception("Farm steps");
            win.Go(0);
            win.Toggle();
            win.overlay.UpdateLayout();
            win.Toggle();
            win.active=0;
            win.current=new Build("Sample",Vision.Setup);
            var route=win.Recommend();
            if(route.missing[8]!=2 || route.rows!=4 || route.marks[5][0]>0 || win.Matched()!=19)
                throw new Exception("Boss choices");
            win.current.Data[6][2]=8;
            if(win.Recommend().missing[8]!=1 || win.Recommend().rows!=0)throw new Exception("No direct option");
            win.current.Data[5][0]=1;
            if(win.Recommend().rows!=3) throw new Exception("Alternative Damage slots");
            win.current.Data[0][0]=0;
            if(win.Recommend().rows!=0)throw new Exception("Incomplete");
            win.active = 0;
            win.builds.Remove(empty);
            win.builds[0] = FarmingBuild();
            win.current = new Build("Test farm", "123 B12 D12 BDE EDB BDF BDE");
            if (!win.Advice(0).SequenceEqual(new[] {11,13,0}) ||
                !win.Advice(1).SequenceEqual(new[] {-1,13,0}) ||
                !win.Advice(2).SequenceEqual(new[] {-1,11,0}))
                throw new Exception("Duplicate farming suggestion");
            win.current = new Build("Duplicate drops", "BBE DDE BDE BDE BDE BDE BDE");
            if (win.Matched() != 12 || win.Advice(0)[1] != 13 || win.Advice(1)[1] != 11)
                throw new Exception("Duplicate farming match");
            win.current = new Build("Test", "321 456 165 728 162 982 156");
            win.active = 0;
            win.builds[0] = new Build("All-round damage", Vision.Setup);
            if (win.Advice(0).Any(x => x != -1))
                throw new Exception("Order");
            win.current = new Build("Moved", "456 321 165 728 162 982 156");
            if (win.Matched() != 21 || win.Plan().Any(row => row.Any(x => x != -1)))
                throw new Exception("Cross-attachment match");
            win.current = new Build("Duplicate", Vision.Setup);
            win.current.Data[0] = new[]
            {
                1,
                1,
                3
            };
            if (win.Advice(0)[1] != 2)
                throw new Exception("Duplicate");
            foreach (int i in new[]
            {
                1,
                2,
                0
            }

            )
            {
                win.Go(i);
                win.UpdateLayout();
            }

            win.Toggle();
            win.Toggle();
            if (args.Length > 1 && !args[1].StartsWith("--"))
            {
                var found = ReadImage(args[1], null);
                if (found.Count != 7 || found.Any(p => !p.Value.SequenceEqual(win.target.Data[p.Key])))
                    throw new Exception("Import failed");
            }

            if (args.Length > 2)
            {
                win.Go(args[2] == "help" ? 2 : 1);
                if (args[2] == "edit")
                {
                    win.editing = 0;
                    win.Render();
                }

                if (args[2] == "scan")
                {
                    win.current = new Build("Test", "A8E GGG E82 4FF 2FF 64F GGG");
                    win.Go(0);
                    if (win.Advice(3)[0] != -1 || win.Advice(3)[1] != 0 || win.Advice(1).Any(x => x != 0) || win.Advice(5)[0] != -1 || Build.Read(win.current.ToString()).Code() != win.current.Code())
                        throw new Exception("Locked advice");
                }
            }

            if (args.Length > 2 && args[2].StartsWith("farm"))
            {
                var farm = Build.Read("Coins & drops · Draft|12B 45B 16B 72B 16B 98B 15B");
                if (!Build.Read(farm.ToString()).AsTarget().Farming)
                    throw new Exception("Farm import");
                foreach (var order in new[]
                {
                    "012",
                    "021",
                    "102",
                    "120",
                    "201",
                    "210"
                }

                )
                {
                    foreach (var build in new[]
                    {
                        new Build("Example", "153 456 165 728 162 982 156"),
                        new Build("Boss", "128 456 165 728 162 682 158"),
                        farm
                    }

                    )
                    {
                        win.builds[0] = build;
                        win.active = 0;
                        for (int i = 0; i < 7; i++)
                            win.current.Data[i] = order.Select(c => build.Data[i][c - '0'] == 0 ? 14 : build.Data[i][c - '0']).ToArray();
                        if (win.Matched() != build.Required || Enumerable.Range(0, 7).Any(i => win.Advice(i).Any(v => v > 0)))
                            throw new Exception("Any order");
                    }
                }

                win.current.Data[0] = new[]
                {
                    14,
                    1,
                    11
                };
                if (!win.Advice(0).SequenceEqual(new[] { -2, 13, -1 }))
                    throw new Exception("Preserve speed");
                win.current.Data[0] = new[]
                {
                    11,
                    13,
                    2
                };
                if (win.Matched() != 14 || win.Advice(0)[2] != 0)
                    throw new Exception("Spare slot");
                win.current.Data[0] = new[]
                {
                    13,
                    11,
                    15
                };
                if (win.Matched() != 14)
                    throw new Exception("Locked third");
                var input = ReadImage(args[3], null);
                if (input.Count != 7)
                    throw new Exception("Farm scan");
                foreach (var pair in input)
                    win.current.Data[pair.Key] = pair.Value;
                if (win.Matched() != 13 || win.Advice(5)[1] != 13)
                    throw new Exception("Farm advice");
                win.status = "7 equipped  ·  2 locked";
                win.Go(0);
                if (args[2] == "farmedit")
                {
                    win.Go(1);
                    win.editing = 0;
                    win.Render();
                }
            }

            if (args.Length > 2 && args[2].StartsWith("boss"))
            {
                win.builds[0] = Boss();
                win.current = new Build("Sample", Vision.Setup);
                win.Go(0);
                if (win.target.Required != 21 || win.Matched() != 19 || win.TraitCount(1, false) != 4 || win.TraitCount(2, false) != 4 || win.TraitCount(8, false) != 4 || win.TraitCount(6, false) != 3 || win.TraitCount(5, false) != 3 || new[]
                {
                    4,
                    3,
                    7
                }.Any(i => win.TraitCount(i, false) != 1))
                    throw new Exception("Boss counts");
                win.UpdateLayout();
                if (args[2] == "boss")
                    win.scroll.ScrollToBottom();
            }

            if (args.Length > 2 && args[2] == "sharing")
                win.CheckSharing(args[1]);
            if (args.Length > 2 && args[2] == "overlay")
            {
                win.current = new Build("Sample", "DEB EBD DBF DEB BED BEF EBD");
                win.Go(0);
                win.Toggle();
                win.overlay.UpdateLayout();
            }

            if (args.Contains("--farm-preview") || args.Contains("--scan-preview")) {
            win.current = new Build("Current","DEB EBD DBF DEB BED BEF EBD");
            win.active = 1;
            win.status = "7 equipped  ·  2 locked";
            win.Go(0);
            if (args.Contains("--farm-preview")) win.Toggle();
            }
            if(args.Contains("--boss-preview")){
                win.current=new Build("Sample",Vision.Setup);
                win.builds[0]=new Build("Max Boss Damage","128 456 165 728 862 123 158"){Symbol=8};
                win.active=0;
                win.status="7 equipped";
                win.Go(0);
            }
            win.UpdateLayout();
            if(args.Length==3 && args[1]=="--accuracy"){
                var found=ReadImage(args[2], null);
                var expected=Vision.Parse("248 651 516 281 C25 316 729");
                if(found.Count!=7||found.Any(p=>!p.Value.SequenceEqual(expected[p.Key])))throw new Exception("Accuracy icon");
                var row=new[]{2,2,5}; CheckRow(row);
                if(!row.SequenceEqual(new[]{0,0,5}))throw new Exception("Duplicate icon");
                win.current=new Build("Scan",blank);
                foreach(var hit in found)win.current.Data[hit.Key]=hit.Value;
                win.active=0;win.builds[0]=new Build("All-round damage",Vision.Setup);
                win.status="7 equipped";win.Go(0);
            }
            win.ContentArea().UpdateLayout();
            var bmp = new RenderTargetBitmap((int)win.ContentArea().ActualWidth, (int)win.ContentArea().ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(win.ContentArea());
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bmp));
            using (var file = File.Create("preview.png"))
                encoder.Save(file);
            win.Close();
            return;
        }

        app.Run(win);
    }

    FrameworkElement ContentArea()
    {
        return (FrameworkElement)(overlay == null ? Content : overlay.Content);
    }
}




