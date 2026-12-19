using System;
using System.Windows.Forms;

namespace WOLManager
{
    public class NetworkCredentialForm : Form
    {
        private readonly string _host;
        private TextBox txtUser = null!;
        private TextBox txtPassword = null!;
        private CheckBox chkUseLocalAccount = null!;
        private Button btnOk = null!;
        private Button btnCancel = null!;

        public string Username => GetFormattedUsername();
        public string Password => txtPassword.Text;

        private string GetFormattedUsername()
        {
            var user = txtUser.Text.Trim();
            if (string.IsNullOrWhiteSpace(user)) return string.Empty;

            // Local account on the target: prefix with the host name unless already qualified
            if (chkUseLocalAccount.Checked && !user.Contains("\\") && !user.Contains("@"))
            {
                return _host + "\\" + user;
            }

            return user;
        }

        public NetworkCredentialForm(string host)
        {
            _host = host;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Sign in to " + _host;
            this.Width = 420;
            this.Height = 220;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            var lblUser = new Label { Left = 12, Top = 15, Width = 90, Text = "Username:" };
            txtUser = new TextBox { Left = 110, Top = 12, Width = 280, PlaceholderText = "Administrator or user name" };

            var lblPass = new Label { Left = 12, Top = 50, Width = 90, Text = "Password:" };
            txtPassword = new TextBox { Left = 110, Top = 47, Width = 280, UseSystemPasswordChar = true };

            chkUseLocalAccount = new CheckBox
            {
                Left = 110,
                Top = 80,
                Width = 280,
                Text = "Local account on the target (adds host name)",
                Checked = true
            };

            var lblInfo = new Label
            {
                Left = 12,
                Top = 110,
                Width = 380,
                Height = 40,
                Text = "Local account: enter just the user name (e.g. Administrator).\nDomain account: untick the box above and enter DOMAIN\\user.",
                ForeColor = System.Drawing.Color.DarkBlue
            };

            btnOk = new Button { Left = 230, Top = 160, Width = 75, Text = "OK" };
            btnCancel = new Button { Left = 315, Top = 160, Width = 75, Text = "Cancel" };

            btnOk.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtUser.Text.Trim()))
                {
                    MessageBox.Show("Enter a user name.", "Sign in", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (string.IsNullOrWhiteSpace(txtPassword.Text))
                {
                    MessageBox.Show("Enter a password.", "Sign in", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            btnCancel.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };

            this.AcceptButton = btnOk;
            this.CancelButton = btnCancel;

            this.Controls.Add(lblUser);
            this.Controls.Add(txtUser);
            this.Controls.Add(lblPass);
            this.Controls.Add(txtPassword);
            this.Controls.Add(chkUseLocalAccount);
            this.Controls.Add(lblInfo);
            this.Controls.Add(btnOk);
            this.Controls.Add(btnCancel);
        }
    }
}
