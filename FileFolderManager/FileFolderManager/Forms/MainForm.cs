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
    public partial class MainForm : System.Windows.Forms.Form
    {
        private readonly SyncAndLogManager _syncAndLog = SyncAndLogManager.Instance;
        private readonly FileTextService _fileTextService = new FileTextService();
        private string _selectedFilePath = string.Empty;
 
        private FileOperations _ops;



        private NavigationService navigationService = new NavigationService();
        private bool isShowingDrives = false;

        public MainForm()
        {
            InitializeComponent();


            _ops = new FileOperations((type, msg) => LogTeamOperation(type, msg));

            btnCreateFile.Click += btnCreateFile_Click;
            btnCreateFolder.Click += btnCreateFolder_Click;
            btnDelete.Click += btnDelete_Click;
            btnOpen.Click += btnOpen_Click;
            btnSearch.Click += btnSearch_Click;


            btnBack.Click += bntBack_Click;
            btnResfresh.Click += btnRefresh_Click;

            lvFiles.DoubleClick += lvFiles_DoubleClick;

            btnHome.Click += btnHome_Click;
            btnDesktop.Click += btnDesktop_Click;
            btnDocuments.Click += btnDocuments_Click;
            btnDownloads.Click += btnDownloads_Click;
            btnPictures.Click += btnPictures_Click;

            btnThisPC.Click += btnThisPC_Click;
            btnDriveInfo.Click += btnDriveInformation_Click;

            string initialPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            navigationService.NavigateTo(initialPath);

            UpdateCurrentPath();

            LoadDirectoryContents();

            Shown += (sender, e) => LoadDirectoryContents();

        }

        private void LoadDirectoryContents()
        {
            lvFiles.Items.Clear();
            isShowingDrives = false;

            try
            {
                List<FileSystemInfo> contents =
                    navigationService.GetDirectoryContents();

                foreach (FileSystemInfo item in contents)
                {
                    ListViewItem row = new ListViewItem(item.Name);
                    row.Tag = item.FullName;

                    if (item is DirectoryInfo)
                    {
                        row.SubItems.Add("Folder");
                        row.SubItems.Add("");
                    }
                    else if (item is FileInfo file)
                    {
                        row.SubItems.Add("File");
                        row.SubItems.Add(file.Length.ToString("N0") + " bytes");
                    }

                    row.SubItems.Add(item.LastWriteTime.ToString("g"));
                    lvFiles.Items.Add(row);
                }
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("Access denied to this folder.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading directory: " + ex.Message);
            }
            string path = navigationService.CurrentPath;

            Task.Run(() => new DirectoryInfo(path).GetFileSystemInfos().ToList())
                .ContinueWith(task =>
                {
                    if (IsDisposed || !IsHandleCreated)
                        return;

                    BeginInvoke((Action)(() =>
                    {
                        if (IsDisposed || navigationService.CurrentPath != path)
                            return;

                        try
                        {
                            List<FileSystemInfo> contents = task.GetAwaiter().GetResult();

                            foreach (FileSystemInfo item in contents)
                            {
                                ListViewItem row = new ListViewItem(item.Name);
                                row.Tag = item.FullName;

                                if (item is DirectoryInfo)
                                {
                                    row.SubItems.Add("Folder");
                                    row.SubItems.Add("");
                                }
                                else if (item is FileInfo file)
                                {
                                    row.SubItems.Add("File");
                                    row.SubItems.Add(file.Length.ToString("N0") + " bytes");
                                }

                                row.SubItems.Add(item.LastWriteTime.ToString("g"));
                                lvFiles.Items.Add(row);
                            }
                        }
                        catch (UnauthorizedAccessException)
                        {
                            MessageBox.Show("Access denied to this folder.");
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show("Error loading directory: " + ex.Message);
                        }
                    }));
                });

        }

        private void UpdateCurrentPath()
        {
            txtCurrentPath.Text = navigationService.CurrentPath;
        }

        private void bntBack_Click(object sender, EventArgs e)
        {
            try
            {
                if (navigationService.CanGoBack)
                {
                    navigationService.GoBack();
                    UpdateCurrentPath();
                    LoadDirectoryContents();
                }
                else
                {
                    MessageBox.Show("No previous folder to go back to.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Navigation Error: " + ex.Message);
            }
        }

        private void lvFiles_DoubleClick(object sender, EventArgs e)
        {
            if (lvFiles.SelectedItems.Count == 0)
                return;

            string selectedPath = lvFiles.SelectedItems[0].Tag.ToString();

            if (Directory.Exists(selectedPath))
            {
                try
                {
                    navigationService.NavigateTo(selectedPath);
                    UpdateCurrentPath();
                    LoadDirectoryContents();
                }
                catch (UnauthorizedAccessException)
                {
                    MessageBox.Show("Access denied to this folder.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Navigation Error: " + ex.Message);
                }
            }
        }

        private void NavigateToPath(string path)
        {
            try
            {
                navigationService.NavigateTo(path);
                UpdateCurrentPath();
                LoadDirectoryContents();
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("Access denied to this folder.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Navigation Error: " + ex.Message);
            }
        }

        private void btnHome_Click(object sender, EventArgs e)
        {
            string path = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            NavigateToPath(path);
        }

        private void btnDesktop_Click(object sender, EventArgs e)
        {
            string path = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            NavigateToPath(path);
        }

        private void btnDocuments_Click(object sender, EventArgs e)
        {
            string path = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            NavigateToPath(path);
        }

        private void btnDownloads_Click(object sender, EventArgs e)
        {
            string path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads");
            NavigateToPath(path);
        }

        private void btnPictures_Click(object sender, EventArgs e)
        {
            string path = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            NavigateToPath(path);
        }

        private void DisplayDrives()
        {
            lvFiles.Items.Clear();
            isShowingDrives = true;

            try
            {
                List<DriveInfo> drives = navigationService.GetDrives();

                foreach (DriveInfo drive in drives)
                {
                    ListViewItem row = new ListViewItem(drive.Name);
                    row.Tag = drive.RootDirectory.FullName;
                    row.SubItems.Add(drive.DriveType.ToString());

                    if (drive.IsReady)
                    {
                        string totalSpace =
                            (drive.TotalSize / (1024.0 * 1024 * 1024))
                            .ToString("N2") + " GB";

                        string freeSpace =
                            (drive.TotalFreeSpace / (1024.0 * 1024 * 1024))
                            .ToString("N2") + " GB";

                        row.SubItems.Add($"{totalSpace} total / {freeSpace} free");
                    }
                    else
                    {
                        row.SubItems.Add("Not Ready");
                    }

                    row.SubItems.Add("");
                    lvFiles.Items.Add(row);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading drives: " + ex.Message);
            }
        }

        private void btnThisPC_Click(object sender, EventArgs e)
        {
            DisplayDrives();
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            LoadDirectoryContents();
        }

        private void DisplaySelectedItemDetails()
        {
            if (lvFiles.SelectedItems.Count == 0)
            {
                lblFileDetails.Text = "Select a file, folder, or drive to view its details.";
                return;
            }

            string selectedPath = lvFiles.SelectedItems[0].Tag.ToString();

            try
            {
                if (isShowingDrives)
                {
                    DriveInfo drive = new DriveInfo(selectedPath);

                    string details =
                        $"Name: {drive.Name}\n" +
                        $"Type: {drive.DriveType}\n";

                    if (drive.IsReady)
                    {
                        details +=
                            $"Format: {drive.DriveFormat}\n" +
                            $"Total Size: {FormatSize(drive.TotalSize)}\n" +
                            $"Free Space: {FormatSize(drive.TotalFreeSpace)}";
                    }
                    else
                    {
                        details += "Status: Not Ready";
                    }

                    lblFileDetails.Text = details;
                }
                else if (Directory.Exists(selectedPath))
                {
                    DirectoryInfo directory = new DirectoryInfo(selectedPath);

                    lblFileDetails.Text =
                        $"Name: {directory.Name}\n" +
                        $"Type: Folder\n" +
                        $"Full Path: {directory.FullName}\n" +
                        $"Created: {directory.CreationTime}\n" +
                        $"Last Modified: {directory.LastWriteTime}";
                }
                else if (File.Exists(selectedPath))
                {
                    FileInfo file = new FileInfo(selectedPath);

                    lblFileDetails.Text =
                        $"Name: {file.Name}\n" +
                        $"Type: File\n" +
                        $"Full Path: {file.FullName}\n" +
                        $"Size: {FormatSize(file.Length)}\n" +
                        $"Created: {file.CreationTime}\n" +
                        $"Last Modified: {file.LastWriteTime}";
                }
                else
                {
                    lblFileDetails.Text = "This item no longer exists.";
                }
            }
            catch (Exception ex)
            {
                lblFileDetails.Text = "Unable to retrieve item details.";
                MessageBox.Show("Details Error: " + ex.Message);
            }
        }

        private string FormatSize(long bytes)
        {
            string[] sizes = { "Bytes", "KB", "MB", "GB", "TB" };

            double size = bytes;
            int order = 0;

            while (size >= 1024 && order < sizes.Length - 1)
            {
                order++;
                size /= 1024;
            }

            return $"{size:N2} {sizes[order]}";
        }

        private void btnDriveInformation_Click(object sender, EventArgs e)
        {
            try
            {
                string path;

                if (lvFiles.SelectedItems.Count > 0)
                {
                    path = lvFiles.SelectedItems[0].Tag.ToString();
                }
                else
                {
                    path = navigationService.CurrentPath;
                }

                string rootPath = Path.GetPathRoot(path);

                if (string.IsNullOrEmpty(rootPath))
                {
                    MessageBox.Show("Unable to determine the drive.");
                    return;
                }

                DriveInfo drive = new DriveInfo(rootPath);

                if (!drive.IsReady)
                {
                    MessageBox.Show("This drive is not ready.");
                    return;
                }

                string information =
                    $"Drive Name: {drive.Name}\n" +
                    $"Drive Type: {drive.DriveType}\n" +
                    $"File System: {drive.DriveFormat}\n" +
                    $"Total Size: {FormatSize(drive.TotalSize)}\n" +
                    $"Free Space: {FormatSize(drive.TotalFreeSpace)}\n" +
                    $"Available Space: {FormatSize(drive.AvailableFreeSpace)}";

                MessageBox.Show(
                    information,
                    "Drive Information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show("Drive Information Error: " + ex.Message);
            }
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

            DisplaySelectedItemDetails();
        }

        private void lblOperationLog_Click(object sender, EventArgs e)
        {
        }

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

        private void txtCurrentPath_TextChanged(object sender, EventArgs e)
        {
        }

        private void lblOperations_Click(object sender, EventArgs e)
        {
        }

        private List<string> CollectMatchingEntries(string rootPath, string lowerQuery)
        {
            List<string> results = new List<string>();

            try
            {
                foreach (string entry in Directory.EnumerateFileSystemEntries(rootPath))
                {
                    string name = Path.GetFileName(entry);
                    if (!string.IsNullOrEmpty(name) && name.ToLowerInvariant().Contains(lowerQuery))
                    {
                        results.Add(entry);
                    }

                    if (Directory.Exists(entry))
                    {
                        results.AddRange(CollectMatchingEntries(entry, lowerQuery));
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (PathTooLongException)
            {
            }

            return results;
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            string currentPath = isShowingDrives ? string.Empty : navigationService.CurrentPath;

            if (string.IsNullOrWhiteSpace(currentPath) || !Directory.Exists(currentPath))
            {
                MessageBox.Show(this, "Please open a valid folder first before searching.", "Search Files",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string query = PromptForName("Search Files (enter name or extension)");
            if (string.IsNullOrWhiteSpace(query))
                return;

            string lowerQuery = query.Trim().ToLowerInvariant();
            lvFiles.Items.Clear();
            isShowingDrives = false;

            try
            {
                List<string> matches = CollectMatchingEntries(currentPath, lowerQuery);

                foreach (string entryPath in matches)
                {
                    if (Directory.Exists(entryPath))
                    {
                        DirectoryInfo dir = new DirectoryInfo(entryPath);
                        ListViewItem row = new ListViewItem(dir.Name);
                        row.Tag = dir.FullName;
                        row.SubItems.Add("Folder");
                        row.SubItems.Add("");
                        row.SubItems.Add(dir.LastWriteTime.ToString("g"));
                        lvFiles.Items.Add(row);
                    }
                    else if (File.Exists(entryPath))
                    {
                        FileInfo file = new FileInfo(entryPath);
                        ListViewItem row = new ListViewItem(file.Name);
                        row.Tag = file.FullName;
                        row.SubItems.Add("File");
                        row.SubItems.Add(FormatSize(file.Length));
                        row.SubItems.Add(file.LastWriteTime.ToString("g"));
                        lvFiles.Items.Add(row);
                    }
                }

                LogTeamOperation("Search", $"Found {matches.Count} result(s) for '{query}' in '{currentPath}'.");

                if (matches.Count == 0)
                {
                    MessageBox.Show(this, $"No files or folders matched '{query}'.", "Search Results",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show(this, "Access to one or more subfolders was denied during search.", "Search Warning",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Search Error: " + ex.Message, "Search Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void btnDriveInfo_Click(object sender, EventArgs e)
        {
        }

        private void pnlNavigation_Paint(object sender, PaintEventArgs e)
        {
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
        }

        private void pictureBox2_Click(object sender, EventArgs e)
        {
        }

        private void btnCopyMove_Click(object sender, EventArgs e)
        {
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


        // Create / Delete / Open 

        private string GetSelectedPath()
        {
            if (lvFiles.SelectedItems.Count == 0)
                return null;

            var item = lvFiles.SelectedItems[0];
            return item.Tag as string;
        }

        private string PromptForName(string title)
        {
            using (Form f = new Form())
            using (TextBox txt = new TextBox())
            using (Button ok = new Button())
            using (Button cancel = new Button())
            {
                f.Text = title;
                f.Width = 380;
                f.Height = 140;
                f.StartPosition = FormStartPosition.CenterParent;
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.MinimizeBox = false;
                f.MaximizeBox = false;

                txt.Left = 15; txt.Top = 15; txt.Width = 335;

                ok.Text = "OK"; ok.DialogResult = DialogResult.OK;
                ok.Left = 185; ok.Top = 50; ok.Width = 80;

                cancel.Text = "Cancel"; cancel.DialogResult = DialogResult.Cancel;
                cancel.Left = 270; cancel.Top = 50; cancel.Width = 80;

                f.Controls.Add(txt);
                f.Controls.Add(ok);
                f.Controls.Add(cancel);
                f.AcceptButton = ok;
                f.CancelButton = cancel;

                if (f.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(txt.Text))
                    return txt.Text.Trim();
                return null;
            }
        }

        private void btnCreateFile_Click(object sender, EventArgs e)
        {
            string name = PromptForName("Create File (e.g. notes.txt)");
            if (name == null) return;

            if (_ops.CreateFile(txtCurrentPath.Text, name))
                btnResfresh.PerformClick();
        }

        private void btnCreateFolder_Click(object sender, EventArgs e)
        {
            string name = PromptForName("Create Folder");
            if (name == null) return;

            if (_ops.CreateFolder(txtCurrentPath.Text, name))
                btnResfresh.PerformClick();
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            string path = GetSelectedPath();
            if (path == null)
            {
                MessageBox.Show(this, "Please select a file or folder first.", "Delete",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var confirm = MessageBox.Show(this,
                $"Delete '{Path.GetFileName(path)}'?\nThis cannot be undone.",
                "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            if (_ops.Delete(path))
                btnResfresh.PerformClick();
        }

        private void btnOpen_Click(object sender, EventArgs e)
        {
            string path = GetSelectedPath();
            if (path == null)
            {
                MessageBox.Show(this, "Please select a file or folder first.", "Open",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _ops.Open(path);
        }
            

        private void picOperationsLogIcon_Click(object sender, EventArgs e)
        {
            _syncAndLog.ResetCountsAndLogFile();
            if (rtbLog != null && !rtbLog.IsDisposed)
                rtbLog.Clear();

            AppendLogLine($"[{DateTime.Now:hh:mm:ss tt}] Log cleared and counters reset.");

        }

        public void LogTeamOperation(string operationType, string details)
        {
            _syncAndLog.RecordOperation(operationType, details, rtbLog, AppendLogLine);
        }
    }
}