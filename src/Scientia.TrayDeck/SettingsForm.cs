using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Scientia.TrayDeck
{
    public sealed class SettingsForm : Form
    {
        private readonly AppConfig _config; // Copia de trabajo: solo se aplica al guardar.
        private readonly TreeView _tree = new TreeView();
        private readonly ImageList _icons = new ImageList { ColorDepth = ColorDepth.Depth32Bit, ImageSize = SystemInformation.SmallIconSize };
        private readonly Timer _iconDelay = new Timer { Interval = 400 };
        private readonly EntryEditor _editor;
        private readonly CheckBox _autostart = new CheckBox();
        private readonly ComboBox _language = new ComboBox();
        private readonly Button _duplicate, _delete, _up, _down, _test;
        private bool _dirty;
        private bool _capturing;

        public event Action<AppConfig, bool> Saved;
        public event Action<bool> HotkeyCapture;

        public SettingsForm(AppConfig config, bool autostart, Action<MenuEntry> run)
        {
            _config = config;

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = SystemFonts.MessageBoxFont;
            Text = AppPaths.AppName + " - " + L.T("settings.title");
            ClientSize = new Size(900, 620);
            MinimumSize = new Size(760, 560);
            StartPosition = FormStartPosition.CenterScreen;

            // Lista de opciones y sus botones.
            _tree.Dock = DockStyle.Fill;
            _tree.HideSelection = false;
            _tree.ImageList = _icons;
            _tree.AllowDrop = true;
            _tree.AfterSelect += (s, e) => ShowSelected();
            _tree.ItemDrag += (s, e) => _tree.DoDragDrop(e.Item, DragDropEffects.Move);
            _tree.DragOver += OnTreeDragOver;
            _tree.DragDrop += OnTreeDragDrop;
            _tree.KeyDown += (s, e) => { if (e.KeyCode == Keys.Delete) DeleteSelected(); };

            var addMenu = new ContextMenuStrip();
            foreach (EntryType type in Enum.GetValues(typeof(EntryType)))
            {
                var t = type;
                addMenu.Items.Add(L.T("type." + type), null, (s, e) => Add(MenuEntry.Create(t, L.T("type." + t))));
            }
            var add = MakeButton(L.T("settings.add") + " ▾", null);
            add.Click += (s, e) => addMenu.Show(add, 0, add.Height);
            _duplicate = MakeButton(L.T("settings.duplicate"), () => Add(ConfigStore.Clone(Selected), true));
            _delete = MakeButton(L.T("settings.delete"), DeleteSelected);
            _up = MakeButton(L.T("settings.up"), () => Shift(-1));
            _down = MakeButton(L.T("settings.down"), () => Shift(1));

            var listButtons = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(0, 6, 0, 0) };
            listButtons.Controls.AddRange(new Control[] { add, _duplicate, _delete, _up, _down });
            var left = new Panel { Dock = DockStyle.Left, Width = 300, Padding = new Padding(12, 12, 6, 6) };
            left.Controls.Add(_tree);
            left.Controls.Add(listButtons);

            // Editor de la opción seleccionada.
            _editor = new EntryEditor { Dock = DockStyle.Fill };
            _editor.Changed += () =>
            {
                _dirty = true;
                if (_tree.SelectedNode != null) _tree.SelectedNode.Text = Caption(Selected);
                // Los íconos esperan a que se deje de escribir, para no buscar en el disco cada ruta a medio tipear.
                _iconDelay.Stop();
                _iconDelay.Start();
            };
            _iconDelay.Tick += (s, e) =>
            {
                _iconDelay.Stop();
                RefreshIcons(_tree.Nodes);
            };
            _editor.HotkeyFocus += focused => SetCapturing(focused);

            // Opciones generales y botones de la ventana.
            _autostart.Text = L.T("settings.autostart");
            _autostart.AutoSize = true;
            _autostart.Checked = autostart;
            _autostart.Margin = new Padding(3, 8, 16, 3);
            _autostart.CheckedChanged += (s, e) => _dirty = true;

            _language.DropDownStyle = ComboBoxStyle.DropDownList;
            _language.Items.Add(L.T("settings.auto"));
            _language.Items.AddRange(L.LanguageNames);
            _language.SelectedIndex = Array.IndexOf(L.Languages, config.Language) + 1;
            _language.Margin = new Padding(3, 5, 3, 3);
            _language.SelectedIndexChanged += (s, e) =>
            {
                _config.Language = _language.SelectedIndex == 0 ? "auto" : L.Languages[_language.SelectedIndex - 1];
                _dirty = true;
            };

            _test = MakeButton(L.T("settings.test"), () => { if (Validate(Selected)) run(ConfigStore.Clone(Selected)); });
            var save = MakeButton(L.T("settings.save"), Save);
            var cancel = MakeButton(L.T("settings.cancel"), Close);
            CancelButton = cancel;

            var general = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            general.Controls.Add(_autostart);
            general.Controls.Add(new Label { Text = L.T("settings.language"), AutoSize = true, Margin = new Padding(3, 9, 3, 3) });
            general.Controls.Add(_language);
            var actions = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false };
            actions.Controls.AddRange(new Control[] { _test, save, cancel });
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 50, Padding = new Padding(9, 6, 9, 6) };
            bottom.Controls.Add(general);
            bottom.Controls.Add(actions);

            Controls.Add(_editor);
            Controls.Add(left);
            Controls.Add(bottom);
            ResumeLayout(true);

            Disposed += (s, e) =>
            {
                _iconDelay.Dispose();
                _icons.Dispose();
            };

            RebuildTree(_config.Items.FirstOrDefault());
        }

        private MenuEntry Selected
        {
            get { return _tree.SelectedNode == null ? null : (MenuEntry)_tree.SelectedNode.Tag; }
        }

        private static Button MakeButton(string text, Action onClick)
        {
            var button = new Button { Text = text, AutoSize = true, MinimumSize = new Size(82, 28) };
            if (onClick != null) button.Click += (s, e) => onClick();
            return button;
        }

        // --- Lista ---

        private void RebuildTree(MenuEntry select)
        {
            _tree.BeginUpdate();
            _tree.Nodes.Clear();
            Fill(_tree.Nodes, _config.Items);
            RefreshIcons(_tree.Nodes);
            _tree.ExpandAll();
            _tree.EndUpdate();
            _tree.SelectedNode = select == null ? null : FindNode(_tree.Nodes, select);
            ShowSelected();
        }

        private static void Fill(TreeNodeCollection nodes, List<MenuEntry> items)
        {
            foreach (var entry in items)
            {
                var node = nodes.Add(Caption(entry));
                node.Tag = entry;
                if (entry.Items != null) Fill(node.Nodes, entry.Items);
            }
        }

        /// <summary>Muestra en cada nodo el mismo ícono que tiene su opción en el menú.</summary>
        private void RefreshIcons(TreeNodeCollection nodes)
        {
            foreach (TreeNode node in nodes)
            {
                var entry = (MenuEntry)node.Tag;
                var key = IconLoader.Key(entry);
                if (node.ImageKey != key)
                {
                    // Sin una imagen vacía, las opciones sin ícono mostrarían el primero de la lista.
                    if (!_icons.Images.ContainsKey(key))
                        _icons.Images.Add(key, IconLoader.Load(entry) ?? new Bitmap(_icons.ImageSize.Width, _icons.ImageSize.Height));
                    node.ImageKey = node.SelectedImageKey = key;
                }
                RefreshIcons(node.Nodes);
            }
        }

        private static TreeNode FindNode(TreeNodeCollection nodes, MenuEntry entry)
        {
            foreach (TreeNode node in nodes)
            {
                if (node.Tag == entry) return node;
                var found = FindNode(node.Nodes, entry);
                if (found != null) return found;
            }
            return null;
        }

        private static string Caption(MenuEntry e)
        {
            if (e.Type == EntryType.Separator) return "────────";
            var name = string.IsNullOrWhiteSpace(e.Name) ? "?" : e.Name;
            return e.Type == EntryType.Submenu ? name + "  ▸" : name;
        }

        private void ShowSelected()
        {
            var entry = Selected;
            _editor.Edit(entry);
            _duplicate.Enabled = _delete.Enabled = entry != null;
            _test.Enabled = entry != null && entry.IsRunnable;
            var owner = entry == null ? null : EntryTree.FindOwner(_config.Items, entry);
            _up.Enabled = owner != null && owner.IndexOf(entry) > 0;
            _down.Enabled = owner != null && owner.IndexOf(entry) < owner.Count - 1;
        }

        /// <summary>Agrega dentro del submenú seleccionado o, si no es un submenú, a continuación.</summary>
        private void Add(MenuEntry entry, bool forceSibling = false)
        {
            var current = Selected;
            if (forceSibling)
                foreach (var copy in EntryTree.All(new[] { entry })) copy.Hotkey = null; // Un atajo no puede repetirse.

            if (current == null) _config.Items.Add(entry);
            else if (current.Type == EntryType.Submenu && !forceSibling) current.Items.Add(entry);
            else
            {
                var owner = EntryTree.FindOwner(_config.Items, current);
                owner.Insert(owner.IndexOf(current) + 1, entry);
            }
            _dirty = true;
            RebuildTree(entry);
            _editor.FocusFirst();
        }

        private void DeleteSelected()
        {
            var entry = Selected;
            if (entry == null) return;
            if (entry.Items != null && entry.Items.Count > 0 && !Confirm(L.T("settings.confirmdelete"))) return;
            var owner = EntryTree.FindOwner(_config.Items, entry);
            int index = owner.IndexOf(entry);
            owner.RemoveAt(index);
            _dirty = true;
            RebuildTree(owner.Count == 0 ? _config.Items.FirstOrDefault() : owner[Math.Min(index, owner.Count - 1)]);
        }

        private void Shift(int offset)
        {
            var entry = Selected;
            var owner = EntryTree.FindOwner(_config.Items, entry);
            int index = owner.IndexOf(entry);
            owner.RemoveAt(index);
            owner.Insert(index + offset, entry);
            _dirty = true;
            RebuildTree(entry);
        }

        private void OnTreeDragOver(object sender, DragEventArgs e)
        {
            e.Effect = e.Data.GetDataPresent(typeof(TreeNode)) ? DragDropEffects.Move : DragDropEffects.None;
        }

        private void OnTreeDragDrop(object sender, DragEventArgs e)
        {
            var source = e.Data.GetData(typeof(TreeNode)) as TreeNode;
            if (source == null || source.TreeView != _tree) return;
            var node = _tree.GetNodeAt(_tree.PointToClient(new Point(e.X, e.Y)));
            var entry = (MenuEntry)source.Tag;
            if (!EntryTree.Move(_config.Items, entry, node == null ? null : (MenuEntry)node.Tag)) return;
            _dirty = true;
            RebuildTree(entry);
        }

        // --- Guardar y cerrar ---

        private bool Confirm(string text)
        {
            return MessageBox.Show(this, text, AppPaths.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        private bool Validate(MenuEntry e)
        {
            string error = null;
            Uri uri;
            if (e.Type != EntryType.Separator && string.IsNullOrWhiteSpace(e.Name)) error = "error.name";
            else if ((e.Type == EntryType.Folder || e.Type == EntryType.App) && string.IsNullOrWhiteSpace(e.Path)) error = "error.path";
            else if (e.Type == EntryType.Link && !Launcher.TryParseLink(e.Path, out uri)) error = "error.url";
            else if (e.Type == EntryType.Commands && e.Commands.All(string.IsNullOrWhiteSpace)) error = "error.commands";
            if (error == null) return true;
            ShowError(e, L.T(error));
            return false;
        }

        private void ShowError(MenuEntry e, string message)
        {
            _tree.SelectedNode = FindNode(_tree.Nodes, e);
            MessageBox.Show(this, message, AppPaths.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void Save()
        {
            var hotkeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var e in EntryTree.All(_config.Items))
            {
                if (!Validate(e)) return;
                if (!string.IsNullOrEmpty(e.Hotkey) && !hotkeys.Add(e.Hotkey))
                {
                    ShowError(e, L.T("error.hotkey") + " " + e.Hotkey);
                    return;
                }
            }
            SetCapturing(false);
            try
            {
                Saved(_config, _autostart.Checked);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, L.T("error.save") + "\n\n" + ex.Message, AppPaths.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            _dirty = false;
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Al apagar Windows no se pregunta nada, para no frenar el cierre de sesión.
            if (_dirty && e.CloseReason == CloseReason.UserClosing && !Confirm(L.T("settings.discard"))) e.Cancel = true;
            else SetCapturing(false);
            base.OnFormClosing(e);
        }

        // --- Captura de atajos ---

        private void SetCapturing(bool capturing)
        {
            if (_capturing == capturing) return;
            _capturing = capturing;
            if (HotkeyCapture != null) HotkeyCapture(capturing);
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            SetCapturing(_editor.IsHotkeyFocused);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            SetCapturing(false);
        }
    }
}
