using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;
using FileFolderManager.Services;

namespace FileFolderManager
{
    public partial class MainForm : Form
    {

        private readonly SyncAndLogManager _syncAndLog = new SyncAndLogManager();
        private readonly FileTextService _fileTextService = new FileTextService();
        private string _selectedFilePath = string.Empty;



        public MainForm()
        {
            InitializeComponent();
        }

        private void lblTitle_Click(object sender, EventArgs e)
        {

        }

        private void lvFiles_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lvFiles != null && lvFiles.SelectedItems.Count > 0)
            {
                var item = lvFiles.SelectedItems[0];
                if (item.Tag is string tagPath)
                    _selectedFilePath = tagPath;
                else
                    _selectedFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, item.Text);
            }
        }

        private void lblOperationLog_Click(object sender, EventArgs e)
        {

        }

        //
        private void AppendLogLine(string line)
        {
            if (rtbLog == null || rtbLog.IsDisposed)
                return;

            rtbLog.AppendText(line + Environment.NewLine);
            rtbLog.ScrollToCaret();
        }

        private string GetTargetFilePathForRead()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Select a file to read";
                ofd.Filter = "Text & Log Files (*.txt;*.log;*.csv;*.json;*.xml;*.md)|*.txt;*.log;*.csv;*.json;*.xml;*.md|All Files (*.*)|*.*";

                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    _selectedFilePath = ofd.FileName;
                    return _selectedFilePath;
                }
            }

            return string.Empty;
        }

        private string GetTargetFilePathForWrite()
        {
            if (!string.IsNullOrWhiteSpace(_selectedFilePath))
                return _selectedFilePath;

            if (lvFiles != null && lvFiles.SelectedItems.Count > 0)
            {
                var item = lvFiles.SelectedItems[0];
                if (item.Tag is string tagPath && !string.IsNullOrWhiteSpace(tagPath))
                    return tagPath;

                if (!string.IsNullOrWhiteSpace(item.Text))
                    return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, item.Text);
            }

            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "sample_output.txt");
        }

        private void btnReadFIle_Click(object sender, EventArgs e)
        {
            string targetPath = GetTargetFilePathForRead();
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                _syncAndLog.RecordOperation("Read", "Cancelled or no file selected.", rtbLog, AppendLogLine);
                return;
            }

            _fileTextService.ReadTextFileOnThread(
                targetPath,
                this,
                content =>
                {
                    string preview = content.Length > 120 ? content.Substring(0, 120) + "..." : content;
                    preview = preview.Replace("\r", " ").Replace("\n", " ");

                    _syncAndLog.RecordOperation(
                        "Read",
                        $"Read '{Path.GetFileName(targetPath)}' ({content.Length} chars) | Preview: {preview}",
                        rtbLog,
                        AppendLogLine);

                    string displayText = string.IsNullOrEmpty(content)
                        ? "(The file is empty.)"
                        : (content.Length > 2000 ? content.Substring(0, 2000) + "\n\n... [Truncated]" : content);

                    MessageBox.Show(
                        this,
                        displayText,
                        $"Content of {Path.GetFileName(targetPath)}",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                },
                error =>
                {
                    _syncAndLog.RecordOperation(
                        "ReadError",
                        $"Failed reading '{Path.GetFileName(targetPath)}': {error}",
                        rtbLog,
                        AppendLogLine);

                    MessageBox.Show(
                        this,
                        $"Could not read '{Path.GetFileName(targetPath)}':\n{error}",
                        "Read Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                });
        }
        //
        private string PromptForTextToWrite()
        {
            using (Form inputForm = new Form())
            using (TextBox txtInput = new TextBox())
            using (Button btnOk = new Button())
            using (Button btnCancel = new Button())
            {
                inputForm.Text = "Write to File";
                inputForm.Width = 420;
                inputForm.Height = 220;
                inputForm.StartPosition = FormStartPosition.CenterParent;
                inputForm.FormBorderStyle = FormBorderStyle.FixedDialog;
                inputForm.MinimizeBox = false;
                inputForm.MaximizeBox = false;

                txtInput.Multiline = true;
                txtInput.ScrollBars = ScrollBars.Vertical;
                txtInput.Left = 15;
                txtInput.Top = 15;
                txtInput.Width = 375;
                txtInput.Height = 110;

                btnOk.Text = "Save";
                btnOk.DialogResult = DialogResult.OK;
                btnOk.Left = 215;
                btnOk.Top = 138;
                btnOk.Width = 80;

                btnCancel.Text = "Cancel";
                btnCancel.DialogResult = DialogResult.Cancel;
                btnCancel.Left = 305;
                btnCancel.Top = 138;
                btnCancel.Width = 85;

                inputForm.Controls.Add(txtInput);
                inputForm.Controls.Add(btnOk);
                inputForm.Controls.Add(btnCancel);
                inputForm.AcceptButton = btnOk;
                inputForm.CancelButton = btnCancel;

                return inputForm.ShowDialog(this) == DialogResult.OK ? txtInput.Text : null;
            }
        }


        //
        private void btnWriteFile_Click(object sender, EventArgs e)
        {
            string userText = PromptForTextToWrite();
            if (userText == null)
            {
                _syncAndLog.RecordOperation("Write", "Cancelled by user.", rtbLog, AppendLogLine);
                return;
            }

            string targetPath = GetTargetFilePathForWrite();
            string lineToWrite = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {userText}{Environment.NewLine}";

            _fileTextService.WriteTextFileOnThread(
                targetPath,
                lineToWrite,
                append: true,
                this,
                () =>
                {
                    _syncAndLog.RecordOperation(
                        "Write",
                        $"Saved user text to '{Path.GetFileName(targetPath)}'.",
                        rtbLog,
                        AppendLogLine);
                },
                error =>
                {
                    _syncAndLog.RecordOperation(
                        "WriteError",
                        $"Failed writing '{Path.GetFileName(targetPath)}': {error}",
                        rtbLog,
                        AppendLogLine);
                });
        }

        private void btnClearLog_Click(object sender, EventArgs e)
        {
            _syncAndLog.ResetCountsAndLogFile();
            if (rtbLog != null && !rtbLog.IsDisposed)
                rtbLog.Clear();

            AppendLogLine($"[{DateTime.Now:hh:mm:ss tt}] Log cleared and counters reset.");
        }

        // A ready method for all 
        public void LogTeamOperation(string operationType, string details)
        {
            _syncAndLog.RecordOperation(operationType, details, rtbLog, AppendLogLine);
        }





    }
}
