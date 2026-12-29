using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Scientia.TrayDeck
{
    /// <summary>Formulario de una opción. Muestra solo los campos que aplican a su tipo.</summary>
    public sealed class EntryEditor : Panel
    {
        private readonly TableLayoutPanel _table = new TableLayoutPanel();
        private readonly Label _message = new Label();
        private readonly TextBox _name = new TextBox(), _path = new TextBox(), _arguments = new TextBox(),
            _workdir = new TextBox(), _commands = new TextBox(), _icon = new TextBox();
        private readonly HotkeyBox _hotkey = new HotkeyBox();
        private readonly ComboBox _window = new ComboBox(), _shell = new ComboBox(), _console = new ComboBox();
        private readonly NumericUpDown _width = Number(100, 10000), _height = Number(50, 10000),
            _x = Number(-20000, 20000), _y = Number(-20000, 20000);
        private readonly CheckBox _setPosition = Check("field.position"), _keepOpen = Check("field.keepopen"),
            _stop = Check("field.stop"), _admin = Check("field.admin");
        private readonly Label _pathLabel;
        private readonly Control _pathButton;
        private readonly List<Row> _rows = new List<Row>();
        private MenuEntry _entry;
        private bool _loading;

        public event Action Changed;
        public event Action<bool> HotkeyFocus;

        private sealed class Row
        {
            public Control[] Controls;
            public Func<MenuEntry, bool> Visible;
        }

        public EntryEditor()
        {
            AutoScroll = true;
            Padding = new Padding(6, 12, 12, 6);

            _message.Dock = DockStyle.Fill;
            _message.TextAlign = ContentAlignment.MiddleCenter;
            _message.ForeColor = SystemColors.GrayText;

            _table.Dock = DockStyle.Top;
            _table.AutoSize = true;
            _table.ColumnCount = 2;
            _table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            FillCombo(_window, Enum.GetNames(typeof(WindowMode)).Select(n => L.T("window." + n)));
            FillCombo(_shell, new[] { "CMD", "PowerShell" });
            FillCombo(_console, new[] { L.T("console.visible"), L.T("console.hidden") });
            _commands.Multiline = true;
            _commands.AcceptsReturn = true;
            _commands.WordWrap = false;
            _commands.ScrollBars = ScrollBars.Both;
            _commands.Height = 130;
            _commands.Font = new Font("Consolas", 9.75F);

            Func<MenuEntry, bool> isApp = e => e.Type == EntryType.App;
            Func<MenuEntry, bool> isCommands = e => e.Type == EntryType.Commands;
            Func<MenuEntry, bool> isCustomSize = e => isApp(e) && e.Window == WindowMode.Custom;

            AddRow("field.name", _name, e => true);
            var pathField = WithButton(_path, BrowsePath);
            _pathButton = pathField.Controls[1];
            _pathLabel = AddRow("field.folder", pathField, HasPath);
            AddRow("field.arguments", _arguments, isApp);
            AddRow("field.shell", _shell, isCommands);
            AddRow("field.commands", _commands, isCommands);
            AddRow("field.workdir", WithButton(_workdir, () => BrowseFolder(_workdir)), e => isApp(e) || isCommands(e));
            AddRow("field.window", _window, isApp);
            AddRow("field.size", Line(_width, new Label { Text = "×", AutoSize = true, Margin = new Padding(0, 5, 0, 0) }, _height), isCustomSize);
            AddRow(null, Line(_setPosition, _x, _y), isCustomSize);
            AddRow("field.console", _console, isCommands);
            AddRow(null, _keepOpen, e => isCommands(e) && !e.Hidden);
            AddRow(null, _stop, isCommands);
            AddRow(null, _admin, e => isApp(e) || isCommands(e));
            AddRow("field.icon", WithButton(_icon, BrowseIcon), e => true);
            AddRow("field.hotkey", _hotkey, e => e.IsRunnable);

            Controls.Add(_table);
            Controls.Add(_message);

            foreach (var box in new[] { _name, _path, _arguments, _workdir, _commands, _icon, _hotkey })
                box.TextChanged += (s, e) => Store();
            foreach (var combo in new[] { _window, _shell, _console })
                combo.SelectedIndexChanged += (s, e) => Store();
            foreach (var number in new[] { _width, _height, _x, _y })
                number.ValueChanged += (s, e) => Store();
            foreach (var check in new[] { _setPosition, _keepOpen, _stop, _admin })
                check.CheckedChanged += (s, e) => Store();
            _hotkey.Enter += (s, e) => { if (HotkeyFocus != null) HotkeyFocus(true); };
            _hotkey.Leave += (s, e) => { if (HotkeyFocus != null) HotkeyFocus(false); };
        }

        public bool IsHotkeyFocused
        {
            get { return _hotkey.Focused; }
        }

        public void FocusFirst()
        {
            if (!_table.Visible) return;
            _name.Focus();
            _name.SelectAll();
        }

        public void Edit(MenuEntry entry)
        {
            _entry = entry;
            bool editable = entry != null && entry.Type != EntryType.Separator;
            _message.Text = L.T(entry == null ? "settings.none" : "settings.separator");
            _message.Visible = !editable;
            _table.Visible = editable;
            if (!editable) return;

            _loading = true;
            _pathLabel.Text = L.T(entry.Type == EntryType.App ? "field.app" : entry.Type == EntryType.Link ? "field.link" : "field.folder");
            _name.Text = entry.Name;
            _path.Text = entry.Path;
            _arguments.Text = entry.Arguments;
            _workdir.Text = entry.WorkingDirectory;
            _commands.Text = entry.Commands == null ? "" : string.Join("\r\n", entry.Commands);
            _icon.Text = entry.Icon;
            _hotkey.Text = entry.Hotkey;
            _window.SelectedIndex = (int)entry.Window;
            _shell.SelectedIndex = (int)entry.Shell;
            _console.SelectedIndex = entry.Hidden ? 1 : 0;
            SetNumber(_width, entry.Width);
            SetNumber(_height, entry.Height);
            SetNumber(_x, entry.X);
            SetNumber(_y, entry.Y);
            _setPosition.Checked = entry.SetPosition;
            _keepOpen.Checked = entry.KeepOpen;
            _stop.Checked = entry.StopOnError;
            _admin.Checked = entry.RunAsAdmin;
            _loading = false;
            UpdateRows();
        }

        private static bool HasPath(MenuEntry e)
        {
            return e.Type == EntryType.Folder || e.Type == EntryType.App || e.Type == EntryType.Link;
        }

        private void Store()
        {
            if (_loading) return;
            var e = _entry;
            e.Name = _name.Text;
            e.Icon = NullIfEmpty(_icon.Text);
            if (e.IsRunnable) e.Hotkey = NullIfEmpty(_hotkey.Text);
            if (HasPath(e)) e.Path = _path.Text;
            if (e.Type == EntryType.App || e.Type == EntryType.Commands)
            {
                e.WorkingDirectory = NullIfEmpty(_workdir.Text);
                e.RunAsAdmin = _admin.Checked;
            }
            if (e.Type == EntryType.App)
            {
                e.Arguments = NullIfEmpty(_arguments.Text);
                e.Window = (WindowMode)_window.SelectedIndex;
                e.Width = (int)_width.Value;
                e.Height = (int)_height.Value;
                e.SetPosition = _setPosition.Checked;
                e.X = (int)_x.Value;
                e.Y = (int)_y.Value;
            }
            if (e.Type == EntryType.Commands)
            {
                e.Shell = (ShellKind)_shell.SelectedIndex;
                e.Commands = _commands.Lines.ToList();
                e.Hidden = _console.SelectedIndex == 1;
                e.KeepOpen = _keepOpen.Checked;
                e.StopOnError = _stop.Checked;
            }
            UpdateRows();
            if (Changed != null) Changed();
        }

        private void UpdateRows()
        {
            _table.SuspendLayout();
            foreach (var row in _rows)
            {
                bool visible = row.Visible(_entry);
                foreach (var control in row.Controls) control.Visible = visible;
            }
            _pathButton.Visible = _entry.Type != EntryType.Link; // Un enlace no se busca en el disco.
            _x.Enabled = _y.Enabled = _setPosition.Checked;
            _table.ResumeLayout(true);
        }

        // --- Selección de archivos ---

        private void BrowsePath()
        {
            if (_entry.Type == EntryType.Folder) BrowseFolder(_path);
            else BrowseFile(_path, L.T("filter.apps") + "|*.exe;*.lnk;*.bat;*.cmd|" + L.T("filter.all") + "|*.*");
        }

        private void BrowseIcon()
        {
            BrowseFile(_icon, L.T("filter.icons") + "|*.ico;*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.exe|" + L.T("filter.all") + "|*.*");
        }

        private void BrowseFile(TextBox target, string filter)
        {
            using (var dialog = new OpenFileDialog { Filter = filter, DereferenceLinks = false })
                if (dialog.ShowDialog(FindForm()) == DialogResult.OK) target.Text = dialog.FileName;
        }

        private void BrowseFolder(TextBox target)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                var current = Launcher.CleanPath(target.Text);
                if (Directory.Exists(current)) dialog.SelectedPath = current;
                if (dialog.ShowDialog(FindForm()) == DialogResult.OK) target.Text = dialog.SelectedPath;
            }
        }

        // --- Armado de controles ---

        private Label AddRow(string labelKey, Control field, Func<MenuEntry, bool> visible)
        {
            var label = new Label
            {
                Text = labelKey == null ? "" : L.T(labelKey),
                AutoSize = true,
                MaximumSize = new Size(170, 0),
                Margin = new Padding(3, 7, 6, 3)
            };
            field.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            int row = _rows.Count;
            _table.RowCount = row + 1;
            _table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _table.Controls.Add(label, 0, row);
            _table.Controls.Add(field, 1, row);
            _rows.Add(new Row { Controls = new[] { label, field }, Visible = visible });
            return label;
        }

        private static Control WithButton(TextBox box, Action onClick)
        {
            var panel = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, AutoSize = true, Margin = Padding.Empty };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            box.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            var button = new Button { Text = "…", Size = new Size(32, 25) };
            button.Click += (s, e) => onClick();
            panel.Controls.Add(box, 0, 0);
            panel.Controls.Add(button, 1, 0);
            return panel;
        }

        private static Control Line(params Control[] controls)
        {
            var panel = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            panel.Controls.AddRange(controls);
            return panel;
        }

        private static CheckBox Check(string key)
        {
            return new CheckBox { Text = L.T(key), AutoSize = true };
        }

        private static NumericUpDown Number(int min, int max)
        {
            return new NumericUpDown { Minimum = min, Maximum = max, Width = 75 };
        }

        private static void SetNumber(NumericUpDown control, int value)
        {
            control.Value = Math.Max(control.Minimum, Math.Min(control.Maximum, value));
        }

        private static void FillCombo(ComboBox combo, IEnumerable<string> values)
        {
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.Items.AddRange(values.ToArray<object>());
        }

        private static string NullIfEmpty(string text)
        {
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }
    }
}
