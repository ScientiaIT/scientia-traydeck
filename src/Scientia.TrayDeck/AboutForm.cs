using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace Scientia.TrayDeck
{
    /// <summary>Ventana «Acerca de»: versión, enlace al sitio de Scientia y descargo de responsabilidad.</summary>
    public sealed class AboutForm : Form
    {
        private const string Website = "https://scientia.dev";
        private const int TextWidth = 400;

        /// <param name="icon">Ícono de la aplicación, con todos sus tamaños.</param>
        /// <param name="open">Abre una dirección en el navegador.</param>
        public AboutForm(Icon icon, Action<string> open)
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = SystemFonts.MessageBoxFont;
            Icon = icon;
            Text = L.T("about.title");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            var version = Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
            var logo = new PictureBox { Size = new Size(64, 64), SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 4, 16, 0) };
            using (var large = new Icon(icon, 64, 64)) logo.Image = large.ToBitmap();
            var name = MakeLabel(AppPaths.AppName, 0);
            name.Font = new Font(Font.FontFamily, Font.Size * 1.8F, FontStyle.Bold);
            var link = new LinkLabel { Text = Website, AutoSize = true, Margin = new Padding(0, 0, 0, 16) };
            link.LinkClicked += (s, e) => open(Website);
            var close = new Button { Text = L.T("about.close"), AutoSize = true, MinimumSize = new Size(82, 28), Anchor = AnchorStyles.Right, Margin = Padding.Empty };
            close.Click += (s, e) => Close();
            AcceptButton = close;
            CancelButton = close;

            var layout = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, Padding = new Padding(20, 16, 20, 16) };
            layout.Controls.Add(logo, 0, 0);
            layout.SetRowSpan(logo, 4);
            layout.Controls.Add(name, 1, 0);
            layout.Controls.Add(MakeLabel(L.T("about.version") + " " + version, 10), 1, 1);
            layout.Controls.Add(MakeLabel(L.T("about.description"), 10), 1, 2);
            layout.Controls.Add(link, 1, 3);
            layout.Controls.Add(MakeLabel(L.T("about.disclaimer"), 16), 1, 4);
            layout.Controls.Add(close, 1, 5);
            Controls.Add(layout);
            ActiveControl = close;
            ResumeLayout(true);

            Disposed += (s, e) =>
            {
                logo.Image.Dispose();
                name.Font.Dispose();
            };
        }

        private static Label MakeLabel(string text, int bottomMargin)
        {
            return new Label { Text = text, AutoSize = true, MaximumSize = new Size(TextWidth, 0), Margin = new Padding(0, 0, 0, bottomMargin), UseMnemonic = false };
        }
    }
}
