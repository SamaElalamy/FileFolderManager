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
        private FileOperations _ops;



        public MainForm()
        {
            InitializeComponent();
            _ops = new FileOperations((type, msg) => LogTeamOperation(type, msg));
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
                ofd.Title = "Select a text file to read";
                ofd.Filter = "Text & Code Files (*.txt;*.log;*.cs;*.json;*.xml;*.csv;*.md)|*.txt;*.log;*.cs;*.json;*.xml;*.csv;*.md|All Files (*.*)|*.*";
                ofd.FilterIndex = 1;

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
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = "Choose a file to write to (or type a new file name)";
                sfd.Filter = "All Files (*.*)|*.*|Text Files (*.txt)|*.txt";
                sfd.FilterIndex = 1;
                sfd.OverwritePrompt = false; 

                if (!string.IsNullOrWhiteSpace(_selectedFilePath))
                {
                    sfd.InitialDirectory = Path.GetDirectoryName(_selectedFilePath);
                    sfd.FileName = Path.GetFileName(_selectedFilePath);
                }

                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    _selectedFilePath = sfd.FileName;
                    return _selectedFilePath;
                }
            }

            return string.Empty;
        }

        private void ShowFileContentWindow(string filePath, string content)
        {
            using (Form viewForm = new Form())
            using (TextBox txtViewer = new TextBox())
            using (Button btnClose = new Button())
            {
                viewForm.Text = $"File Content - {Path.GetFileName(filePath)}";
                viewForm.Width = 550;
                viewForm.Height = 380;
                viewForm.StartPosition = FormStartPosition.CenterParent;
                viewForm.FormBorderStyle = FormBorderStyle.Sizable;

                txtViewer.Multiline = true;
                txtViewer.ReadOnly = true;
                txtViewer.ScrollBars = ScrollBars.Both;
                txtViewer.WordWrap = false;
                txtViewer.Font = new System.Drawing.Font("Consolas", 10F);
                txtViewer.Dock = DockStyle.Fill;
                txtViewer.Text = string.IsNullOrEmpty(content) ? "(This file is empty.)" : content;

                Panel bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 45 };
                btnClose.Text = "Close";
                btnClose.DialogResult = DialogResult.OK;
                btnClose.Width = 90;
                btnClose.Height = 30;
                btnClose.Left = viewForm.ClientSize.Width - 110;
                btnClose.Top = 8;
                btnClose.Anchor = AnchorStyles.Right | AnchorStyles.Top;

                bottomPanel.Controls.Add(btnClose);
                viewForm.Controls.Add(txtViewer);
                viewForm.Controls.Add(bottomPanel);
                viewForm.AcceptButton = btnClose;

                viewForm.ShowDialog(this);
            }
        }
        //

        private void ShowRichFileWindow(string filePath)
        {
            using (Form previewForm = new Form())
            using (WebBrowser browser = new WebBrowser())
            {
                previewForm.Text = $"Preview - {Path.GetFileName(filePath)}";
                previewForm.Width = 800;
                previewForm.Height = 600;
                previewForm.StartPosition = FormStartPosition.CenterParent;

                browser.Dock = DockStyle.Fill;
                browser.Navigate(filePath);

                previewForm.Controls.Add(browser);
                previewForm.ShowDialog(this);
            }
        }

        //
        private void btnReadFIle_Click(object sender, EventArgs e)
        {
            string targetPath = GetTargetFilePathForRead();
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                _syncAndLog.RecordOperation("Read", "Cancelled or no file selected.", rtbLog, AppendLogLine);
                return;
            }

            string ext = Path.GetExtension(targetPath).ToLowerInvariant();

            if (ext == ".pdf" || ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".html" || ext == ".htm")
            {
                _syncAndLog.RecordOperation("Read", $"Opened '{Path.GetFileName(targetPath)}' in viewer.", rtbLog, AppendLogLine);
                ShowRichFileWindow(targetPath);
                return;
            }

            _fileTextService.ReadTextFileOnThread(
                targetPath,
                this,
                onSuccess: content =>
                {
                    ShowFileContentWindow(targetPath, content);
                },
                onError: error =>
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
                },
                appendToLogUi: AppendLogLine
            );
        }
        //
        private string PromptForTextToWrite(string filePath)
        {
            using (Form inputForm = new Form())
            using (TextBox txtInput = new TextBox())
            using (Button btnOk = new Button())
            using (Button btnCancel = new Button())
            {
                inputForm.Text = $"Editing: {Path.GetFileName(filePath)}";
                inputForm.Width = 450;
                inputForm.Height = 260;
                inputForm.StartPosition = FormStartPosition.CenterParent;
                inputForm.FormBorderStyle = FormBorderStyle.FixedDialog;
                inputForm.MinimizeBox = false;
                inputForm.MaximizeBox = false;

                txtInput.Multiline = true;
                txtInput.ScrollBars = ScrollBars.Vertical;
                txtInput.Left = 15;
                txtInput.Top = 15;
                txtInput.Width = 405;
                txtInput.Height = 150;

                if (File.Exists(filePath))
                {
                    txtInput.Text = File.ReadAllText(filePath, Encoding.UTF8);
                    txtInput.SelectionStart = txtInput.Text.Length;
                }

                btnOk.Text = "Save";
                btnOk.DialogResult = DialogResult.OK;
                btnOk.Left = 245;
                btnOk.Top = 178;
                btnOk.Width = 80;

                btnCancel.Text = "Cancel";
                btnCancel.DialogResult = DialogResult.Cancel;
                btnCancel.Left = 335;
                btnCancel.Top = 178;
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

            string targetPath = GetTargetFilePathForWrite();
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                _syncAndLog.RecordOperation("Write", "Cancelled or no file chosen.", rtbLog, AppendLogLine);
                return;
            }

            string userText = PromptForTextToWrite(targetPath);
            if (userText == null)
            {
                _syncAndLog.RecordOperation("Write", "Cancelled by user.", rtbLog, AppendLogLine);
                return;
            }

            _fileTextService.WriteTextFileOnThread(
                targetPath,
                userText,
                append: false,
                this,
                onSuccess: () =>
                {
                    MessageBox.Show(
                        this,
                        $"Successfully saved to '{Path.GetFileName(targetPath)}'.",
                        "Write Complete",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                },
                onError: error =>
                {
                    _syncAndLog.RecordOperation(
                        "WriteError",
                        $"Failed writing '{Path.GetFileName(targetPath)}': {error}",
                        rtbLog,
                        AppendLogLine);

                    MessageBox.Show(
                        this,
                        $"Could not write to '{Path.GetFileName(targetPath)}':\n{error}",
                        "Write Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                },
                appendToLogUi: AppendLogLine
            );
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
