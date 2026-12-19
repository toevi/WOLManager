using System.Diagnostics;

namespace WOLManager
{
    // About window, modelled on WinMD's About dialog so all tmfgroup apps present the same facts.
    public class AboutForm : Form
    {
        public const string Developer = "Tomek Masłowski / tmfgroup";
        public const string RepoUrl = "https://github.com/toevi/WOLManager";
        public const string PrivacyUrl = RepoUrl + "/blob/main/PRIVACY.md";
        public const string WebsiteUrl = "https://tmfgroup.dev";
        public const string NoticesFile = "THIRD-PARTY-NOTICES.txt";

        // Taken from <Version> in WOLManager.csproj, so About never lags behind a release.
        public static string AppVersion
        {
            get
            {
                var v = typeof(AboutForm).Assembly.GetName().Version;
                return v == null ? "?" : $"{v.Major}.{v.Minor}.{v.Build}";
            }
        }

        private static readonly Color Brand = Color.FromArgb(0x1F, 0x4E, 0x8C);

        public AboutForm(Icon? appIcon)
        {
            Text = "About WOL Manager";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ShowIcon = false;
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 9F);
            BackColor = Color.White;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(16, 12, 16, 12);

            var panel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill
            };

            const int width = 340;

            Control Centered(Control c, int top = 0, int bottom = 0)
            {
                c.Width = width;
                c.Margin = new Padding(0, top, 0, bottom);
                return c;
            }

            Label Text_(string text, float size, FontStyle style, Color color, int top = 0, int bottom = 0)
            {
                var l = new Label
                {
                    Text = text,
                    Font = new Font("Segoe UI", size, style),
                    ForeColor = color,
                    TextAlign = ContentAlignment.MiddleCenter,
                    AutoSize = false
                };
                using var g = CreateGraphics();
                var measured = TextRenderer.MeasureText(g, text, l.Font, new Size(width, 0), TextFormatFlags.WordBreak);
                l.Height = measured.Height + 2;
                return (Label)Centered(l, top, bottom);
            }

            if (appIcon != null)
            {
                Bitmap? bmp = null;
                try { bmp = new Icon(appIcon, 64, 64).ToBitmap(); } catch { /* no icon - skip */ }
                if (bmp != null)
                {
                    panel.Controls.Add(Centered(new PictureBox
                    {
                        Image = bmp,
                        SizeMode = PictureBoxSizeMode.CenterImage,
                        Height = 68
                    }, 4, 6));
                }
            }

            panel.Controls.Add(Text_("WOL Manager", 18F, FontStyle.Bold, Color.FromArgb(0x21, 0x21, 0x21)));
            panel.Controls.Add(Text_("Wake-on-LAN and remote management for Windows", 9.5F, FontStyle.Regular, Color.DimGray));
            panel.Controls.Add(Text_("Version " + AppVersion, 9F, FontStyle.Regular, Color.Gray, 2, 8));

            panel.Controls.Add(Centered(new Label { Height = 1, BackColor = Color.Gainsboro, AutoSize = false }, 0, 10));

            var dev = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Anchor = AnchorStyles.None, Margin = new Padding(0) };
            dev.Controls.Add(new Label { Text = "Developer", AutoSize = true, ForeColor = Brand, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Margin = new Padding(0, 0, 6, 0) });
            dev.Controls.Add(new Label { Text = Developer, AutoSize = true, Font = new Font("Segoe UI", 10F), Margin = new Padding(0) });
            var devRow = new Panel { Height = 24, Width = width, Margin = new Padding(0) };
            devRow.Controls.Add(dev);
            devRow.Layout += (s, e) => dev.Left = (devRow.Width - dev.PreferredSize.Width) / 2;
            panel.Controls.Add(devRow);

            panel.Controls.Add(Link("tmfgroup.dev · all our apps", WebsiteUrl));
            panel.Controls.Add(Text_("© 2025–2026  ·  Free and open source (MIT)", 9F, FontStyle.Regular, Color.Gray, 2));

            panel.Controls.Add(Text_(
                "WOL Manager is free: no paid version, no in-app purchases, no ads, no account, and no donations. " +
                "It does not collect or send any data to the author. It is a hobby project, so there is no guaranteed support.",
                9F, FontStyle.Regular, Color.FromArgb(0x55, 0x55, 0x55), 10, 6));

            var links = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            links.Controls.Add(Link("Source code", RepoUrl, autoWidth: true));
            links.Controls.Add(Link("Report a bug", RepoUrl + "/issues", autoWidth: true));
            links.Controls.Add(Link("Privacy", PrivacyUrl, autoWidth: true));
            links.Controls.Add(Link("Licenses", LicensesTarget(), autoWidth: true));
            var linksRow = new Panel { Height = 26, Width = width, Margin = new Padding(0) };
            linksRow.Controls.Add(links);
            linksRow.Layout += (s, e) => links.Left = (linksRow.Width - links.PreferredSize.Width) / 2;
            panel.Controls.Add(linksRow);

            var btnClose = new Button { Text = "Close", Width = 90, Height = 28, DialogResult = DialogResult.OK };
            var closeRow = new Panel { Height = 40, Width = width, Margin = new Padding(0, 8, 0, 0) };
            closeRow.Controls.Add(btnClose);
            closeRow.Layout += (s, e) => { btnClose.Left = (closeRow.Width - btnClose.Width) / 2; btnClose.Top = 6; };
            panel.Controls.Add(closeRow);

            AcceptButton = btnClose;
            CancelButton = btnClose;
            Controls.Add(panel);
        }

        // Installed copy next to the exe (the installer puts it there); the repo copy otherwise.
        private static string LicensesTarget()
        {
            var local = Path.Combine(AppContext.BaseDirectory, NoticesFile);
            return File.Exists(local) ? local : RepoUrl + "/blob/main/" + NoticesFile;
        }

        private static LinkLabel Link(string text, string url, bool autoWidth = false)
        {
            var link = new LinkLabel
            {
                Text = text,
                LinkColor = Brand,
                ActiveLinkColor = Brand,
                TextAlign = ContentAlignment.MiddleCenter,
                AutoSize = autoWidth,
                Width = autoWidth ? 0 : 340,
                Height = 22,
                Margin = autoWidth ? new Padding(6, 2, 6, 2) : new Padding(0)
            };
            link.LinkClicked += (s, e) => OpenUrl(url);
            return link;
        }

        public static void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Cannot open the browser:\n{ex.Message}\n\n{url}", "WOL Manager",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
