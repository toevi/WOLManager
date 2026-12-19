using System;
using System.Drawing;
using System.Windows.Forms;

namespace WOLManager
{
    public partial class ComputerNameInputForm : Form
    {
        public string ComputerName { get; private set; }

        public ComputerNameInputForm()
        {
            InitializeComponent();
        }

        private void btnOK_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtComputerName.Text))
            {
                MessageBox.Show("Enter a computer name.", "Name required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtComputerName.Focus();
                return;
            }

            ComputerName = txtComputerName.Text.Trim();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void txtComputerName_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                btnOK_Click(sender, e);
            }
        }

        private void btnCheckClipboard_Click(object sender, EventArgs e)
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    var clipboardContent = Clipboard.GetText().Trim();
                    
                    if (string.IsNullOrEmpty(clipboardContent))
                    {
                        MessageBox.Show("The clipboard is empty.", "Clipboard", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    // UNC path?
                    if (clipboardContent.StartsWith("\\\\"))
                    {
                        var uncPath = clipboardContent.TrimStart('\\');
                        var firstSlash = uncPath.IndexOf('\\');
                        var computerName = firstSlash > 0 ? uncPath.Substring(0, firstSlash) : uncPath;
                        
                        if (!string.IsNullOrEmpty(computerName))
                        {
                            txtComputerName.Text = computerName.ToUpper();
                            MessageBox.Show(
                                $"Found UNC path: {clipboardContent}\n" +
                                $"Extracted name: {computerName.ToUpper()}",
                                "Clipboard",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
                            return;
                        }
                    }

                    // A bare computer name?
                    if (!clipboardContent.Contains("\\") && !clipboardContent.Contains("/") && 
                        !clipboardContent.Contains(" ") && clipboardContent.Length > 3)
                    {
                        txtComputerName.Text = clipboardContent.ToUpper();
                        MessageBox.Show(
                            $"Using clipboard content as the computer name:\n{clipboardContent.ToUpper()}",
                            "Clipboard",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                        return;
                    }

                    // Nothing matched - show what the clipboard holds
                    MessageBox.Show(
                        $"Clipboard content:\n{clipboardContent}\n\n" +
                        "This does not look like a computer name or a UNC path.\n" +
                        "Expected formats:\n" +
                        "• \\\\COMPUTER-NAME\n" +
                        "• COMPUTER-NAME",
                        "Unrecognized format",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
                else
                {
                    MessageBox.Show("The clipboard holds no text.", "Clipboard", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Cannot read the clipboard: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}