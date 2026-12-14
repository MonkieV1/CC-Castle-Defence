using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Threading.Tasks;

partial class Castle
{
    // Each code is a self-contained snapshot. 21 nibbles + icon, mode, UTF-8 name, 4 checksum bytes.
    static string ShareCode(Build b)
    {
        var bytes = new List<byte>();
        var values = b.Data.SelectMany(row => row).Concat(new[] { b.Symbol }).ToArray();
        for (int i = 0; i < 22; i += 2)
            bytes.Add((byte)(values[i] * 16 + values[i + 1]));
        bytes.Add((byte)(b.Farming ? 1 : 0));
        bytes.AddRange(Encoding.UTF8.GetBytes(b.Name));
        using (var sha = SHA256.Create())
            bytes.AddRange(sha.ComputeHash(bytes.ToArray()).Take(4));
        return "CC1-" + Convert.ToBase64String(bytes.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    static Build Decode(string input)
    {
        string code = input.Trim();
        if (code.Length > 220 || !code.StartsWith("CC1-", StringComparison.Ordinal))
            throw new FormatException();
        string base64 = code.Substring(4).Replace('-', '+').Replace('_', '/');
        byte[] raw = Convert.FromBase64String(base64.PadRight((base64.Length + 3) / 4 * 4, '='));
        if (raw.Length < 17 || raw[11] > 1)
            throw new FormatException();
        using (var sha = SHA256.Create())
            if (!sha.ComputeHash(raw, 0, raw.Length - 4).Take(4).SequenceEqual(raw.Skip(raw.Length - 4)))
                throw new FormatException();
        string name = new UTF8Encoding(false, true).GetString(raw, 12, raw.Length - 16);
        int icon = raw[10] & 15;
        if (string.IsNullOrWhiteSpace(name) || name.Length > 45 || name.Contains("|") || name.Any(char.IsControl) || icon < 1 || icon > 14)
            throw new FormatException();
        var b = new Build(name, blank)
        {
            Symbol = icon,
            Farming = raw[11] == 1
        };
        for (int i = 0; i < 21; i++)
        {
            int v = (raw[i / 2] >> (i % 2 == 0 ? 4 : 0)) & 15;
            if (v > 14)
                throw new FormatException();
            b.Data[i / 3][i % 3] = v;
        }

        if ((b.Farming && b.Code() != FarmCode) || ShareCode(b) != code)
            throw new FormatException();
        return b;
    }

    void AddCopy(Build b)
    {
        string root = b.Name.Substring(0, Math.Min(36, b.Name.Length)).TrimEnd();
        if (char.IsHighSurrogate(root[root.Length - 1]))
            root = root.Substring(0, root.Length - 1);
        int suffix = 2;
        while (builds.Any(x => string.Equals(x.Name, b.Name, StringComparison.OrdinalIgnoreCase)))
            b.Name = root + " (" + (suffix++) + ")";
        builds.Add(b);
        editing = builds.Count - 1;
        tab = 1;
        scroll.ScrollToTop();
        Change();
    }

    Window Dialog(string title, double width)
    {
        return new Window
        {
            Owner = this,
            Title = title,
            Width = width,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = C(panel),
            FontFamily = FontFamily
        };
    }

    void CodeDialog(Build source, string initial = "")
    {
        if (source != null && source.Required == 0)
        {
            MessageBox.Show("Add at least one trait before sharing this draft.");
            return;
        }
        bool share = source != null;
        var w = Dialog(share ? "Share build" : "Import build code", 510);
        var box = Stack();
        box.Margin = new Thickness(23);
        box.Children.Add(share ? (UIElement)Row(45, TraitIcon(source.Symbol, 34), 0, T(source.Name, 21, ink, true)) : T("Paste a build code", 22, ink, true));
        box.Children.Add(T(share ? "This code includes the name, icon and traits. Copy a new code after editing." : "Paste the full CC1- code. Your existing builds will stay as they are.", 14, muted));
        var field = new TextBox
        {
            Text = share ? ShareCode(source) : initial,
            IsReadOnly = share,
            MaxLength = 250,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("Consolas"),
            Background = C("#101017"),
            Foreground = C(ink),
            CaretBrush = C(ink),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 14, 0, 8),
            MinHeight = 63,
            FontSize = 15
        };
        box.Children.Add(field);
        var hint = T("", 13, muted);
        box.Children.Add(hint);
        var preview = Stack();
        box.Children.Add(preview);
        Build candidate = null;
        var action = Btn(share ? "Copy code" : "Save a copy", () =>
        {
            if (share)
            {
                try
                {
                    Clipboard.SetText(field.Text);
                    hint.Foreground = C(green);
                    hint.Text = "Copied. Send this code to a friend.";
                }
                catch
                {
                    field.SelectAll();
                    field.Focus();
                    hint.Text = "Press Ctrl + C to copy the code.";
                }
            }
            else if (candidate != null)
            {
                w.Close();
                int prior = builds.FindIndex(x => x.ToString() == candidate.ToString());
                if (prior >= 0) { Use(prior); return; }
                AddCopy(candidate);
                Use(editing);
            }
        }, "#7652CD");
        Action validate = () =>
        {
            if (share)
                return;
            preview.Children.Clear();
            candidate = null;
            try
            {
                candidate = Decode(field.Text);
                if (candidate.Required == 0) { candidate = null; hint.Text = "This code contains no traits. Ask for a new code."; action.IsEnabled = false; return; }
                hint.Text = "Ready to import";
                hint.Foreground = C(green);
                preview.Children.Add(Row(40, TraitIcon(candidate.Symbol, 29), 0, T(candidate.Name, 16, ink, true), -1, T(candidate.Required + " targets", 13, muted)));
            }
            catch
            {
                hint.Text = field.Text.Trim().Length == 0 ? "Waiting for a code" : "Check the code and paste it again.";
                hint.Foreground = C(field.Text.Trim().Length == 0 ? muted : red);
            }

            action.IsEnabled = candidate != null;
            action.Opacity = action.IsEnabled ? 1 : .45;
        };
        field.TextChanged += (s, e) => validate();
        validate();
        action.IsDefault = true;
        box.Children.Add(Row(0, Btn(share ? "Done" : "Cancel", () => w.Close()), 0, action));
        w.Content = box;
        w.Loaded += (s, e) =>
        {
            field.Focus();
            field.SelectAll();
        };
        w.ShowDialog();
    }

    Button IconButton(Build b, bool label)
    {
        Button btn = null;
        btn = Btn("", () =>
        {
            var w = Dialog("Choose a build icon", 458);
            var p = Stack();
            p.Margin = new Thickness(18);
            p.Children.Add(T("Choose an icon", 20, ink, true));
            var grid = new System.Windows.Controls.Primitives.UniformGrid
            {
                Columns = 2
            };
            for (int i = 1; i <= 14; i++)
            {
                int id = i;
                var item = Btn("", () =>
                {
                    b.Symbol = id;
                    w.Close();
                    if (builds.Contains(b))
                        Change();
                    else
                        btn.Content = IconContent(b, label);
                }, id == b.Symbol ? "#523B86" : button);
                item.Content = Row(35, TraitIcon(id, 27), 114, T(Vision.traits[id], 14, ink, true));
                grid.Children.Add(item);
            }

            p.Children.Add(grid);
            w.Content = p;
            w.ShowDialog();
        }, label ? button : "#302945");
        btn.Content = IconContent(b, label);
        btn.ToolTip = "Change build icon";
        btn.Padding = new Thickness(7, 6, 3, 6);
        return btn;
    }

    UIElement IconContent(Build b, bool label)
    {
        return label ? (UIElement)Row(34, TraitIcon(b.Symbol, 25), 44, T("Icon ▾", 12, purple, true)) : TraitIcon(b.Symbol, 32);
    }

    string editorNote = "";
    Build undoOwner;
    string undoData;
    void UndoScan()
    {
        if (draft == undoOwner && undoData != null)
        {
            draft.Data = Vision.Parse(undoData);
            undoOwner = null;
            editorNote = "Screenshot changes undone.";
            Change();
        }
    }

    void EditorBar()
    {
        main.Children.Add(Row(0, T("Click a trait to change it, or scan your own.", 14, muted), -1, Btn("Paste screenshot", Paste, "#463665"), -1, Btn("Choose files", Browse)));
        main.Children.Add(Row(0, T(editorNote == "" ? "Changes save automatically. You can also drop screenshots here." : editorNote, 13, muted), -1, undoOwner == draft ? (UIElement)Btn("Undo scan", UndoScan) : T("", 1)));
    }

    static int[] Targets(int[] row)
    {
        return row.Select(v => v > 0 && v < Vision.Locked ? v : 0).ToArray();
    }

    async void ScanEditor(string[] paths, BitmapSource clip)
    {
        if (busy)
            return;
        Build dest = draft;
        if (dest.Farming)
        {
            MessageBox.Show("Choose New build to scan your own traits.");
            return;
        }

        busy = true;
        editorNote = "Reading screenshots…";
        Render();
        try
        {
            var updates = new Dictionary<int, int[]>();
            int skipped = 0;
            foreach (string file in paths ?? new string[]
            {
                null
            }

            )
            {
                Dictionary<int, int[]> cards;
                try
                {
                    cards = await Task.Run(() => ReadImage(file, clip));
                }
                catch
                {
                    skipped++;
                    continue;
                }

                if (cards.Count == 0)
                    skipped++;
                foreach (var card in cards)
                {
                    int id = card.Key;
                    if (id < 0)
                        id = ChooseSlot(file, card.Value);
                    var values = Targets(card.Value);
                    if (id < 0 || values.All(v => v == 0))
                    {
                        skipped++;
                        continue;
                    }

                    updates[id] = values;
                }
            }

            if (editing < 0 || tab != 1 || draft != dest)
                return;
            if (updates.Count == 0)
            {
                editorNote = "No usable traits found. Include all card borders or try a full detail panel.";
                return;
            }

            int changed = updates.Count(p => dest.Data[p.Key].Any(v => v != 0) && !dest.Data[p.Key].SequenceEqual(p.Value));
            if (changed > 0 && MessageBox.Show(this, "Replace targets on " + changed + " existing attachment(s)? Locked or unreadable traits on those cards will be blank.", "Apply screenshot", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            {
                editorNote = "Existing traits kept.";
                return;
            }

            undoData = dest.Code();
            undoOwner = dest;
            foreach (var p in updates)
                dest.Data[p.Key] = p.Value;
            editorNote = updates.Count + " updated. Check the traits before sharing." + (skipped > 0 ? " Skipped " + skipped + "." : "");
            Save();
        }
        finally
        {
            busy = false;
            Render();
        }
    }

    void CreateNew()
    {
        var w = Dialog("New build", 490);
        var box = Stack();
        box.Margin = new Thickness(22);
        var tmp = new Build("New build", blank);
        box.Children.Add(T("Name your build", 20, ink, true));
        var name = new TextBox
        {
            FontSize = 16,
            MaxLength = 45,
            Padding = new Thickness(10),
            VerticalContentAlignment = VerticalAlignment.Center,
            Margin = new Thickness(4)
        };
        box.Children.Add(Row(-1, IconButton(tmp, true), 0, name));
        box.Children.Add(T("Choose an icon, then pick how to start.", 14, muted));
        Action<int> start = method =>
        {
            string n = name.Text.Trim();
            if (n.Length == 0 || n.Contains("|") || n.Any(char.IsControl) || builds.Any(x => string.Equals(x.Name, n, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show(w, "Enter a unique build name without |.");
                return;
            }

            BitmapSource image = null;
            if (method == 1)
            {
                try
                {
                    image = Clipboard.GetImage();
                    if (image != null)
                        image.Freeze();
                }
                catch
                {
                }

                if (image == null)
                {
                    MessageBox.Show(w, "Copy a screenshot first, or start blank and choose an image file.");
                    return;
                }
            }

            tmp.Name = n;
            if (method == 2)
                tmp.Data = current.AsTarget().Data;
            w.Close();
            editorNote = "";
            AddCopy(tmp);
            if (image != null)
                ScanEditor(null, image);
        };
        var manual = Btn("Start blank", () => start(0));
        manual.IsDefault = true;
        box.Children.Add(Row(0, manual, 0, Btn("Paste screenshot", () => start(1), "#7652CD")));
        if (current.AsTarget().Required > 0)
            box.Children.Add(Btn("Copy current loadout", () => start(2)));
        box.Children.Add(T("You can edit every trait after creating the build.", 13, muted));
        w.PreviewKeyDown += (sender, e) =>
        {
            if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control && Clipboard.ContainsImage())
            {
                e.Handled = true;
                start(1);
            }
        };
        w.Content = box;
        w.Loaded += (sender, e) => name.Focus();
        w.ShowDialog();
    }

    bool testingShare;
    void CheckSharing(string file)
    {
        testingShare = true;
        foreach (var build in new[]
        {
            Boss(),
            FarmingBuild(),
            new Build("Monkie · 🎮", blank),
            new Build("Mixed", "123 456 789 ABC DE0 1D4 067")
        }

        )
        {
            for (int i = 1; i <= 14; i++)
            {
                build.Symbol = i;
                var code = ShareCode(build);
                var copy = Decode(code);
                if (copy.ToString() != build.ToString() || Build.Read(copy.ToString()).AsTarget().ToString() != copy.ToString())
                    throw new Exception("Round trip");
                bool rejected = false;
                try
                {
                    Decode(code.Substring(0, 6) + (code[6] == 'A' ? "B" : "A") + code.Substring(7));
                }
                catch (FormatException)
                {
                    rejected = true;
                }

                if (!rejected)
                    throw new Exception("Bad code accepted");
            }
        }

        if (Build.Read("Old|" + Vision.Setup).Symbol != 1 || !Build.Read("Gold & drops|" + FarmCode + "|farm").Farming)
            throw new Exception("Legacy profile");
        string original = current.Code();
        var b = new Build("Test share", blank)
        {
            Symbol = 12
        };
        AddCopy(b);
        AddCopy(Decode(ShareCode(b)));
        if (draft.Name == b.Name || draft.Symbol != 12)
            throw new Exception("Overwrote copy");
        var image = BitmapFrame.Create(new Uri(file), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        image.Freeze();
        ScanEditor(null, image);
        var frame = new System.Windows.Threading.DispatcherFrame();
        var timer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(30)
        };
        timer.Tick += (s, e) =>
        {
            if (!busy)
                frame.Continue = false;
        };
        timer.Start();
        System.Windows.Threading.Dispatcher.PushFrame(frame);
        timer.Stop();
        if (draft.Code() != Vision.Setup || current.Code() != original || b.Code() != blank)
            throw new Exception("Screenshot isolation");
        UndoScan();
        if (draft.Code() != blank || current.Code() != original)
            throw new Exception("Undo");
        if (!Targets(new[] { 3, 15, 16 }).SequenceEqual(new[] { 3, 0, 0 }))
            throw new Exception("Locked slots");
        Go(1);
    }
}
