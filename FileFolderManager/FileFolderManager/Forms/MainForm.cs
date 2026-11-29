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
        private NavigationService navigationService = new NavigationService();

        private bool isShowingDrives = false;

        public MainForm()
        {
            InitializeComponent();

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

            string selectedPath =
                lvFiles.SelectedItems[0].Tag.ToString();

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
            string path = Environment.GetFolderPath(
                Environment.SpecialFolder.UserProfile);

            NavigateToPath(path);
        }

        private void btnDesktop_Click(object sender, EventArgs e)
        {
            string path = Environment.GetFolderPath(
                Environment.SpecialFolder.Desktop);

            NavigateToPath(path);
        }

        private void btnDocuments_Click(object sender, EventArgs e)
        {
            string path = Environment.GetFolderPath(
                Environment.SpecialFolder.MyDocuments);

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
            string path = Environment.GetFolderPath(
                Environment.SpecialFolder.MyPictures);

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

                        row.SubItems.Add(
                            $"{totalSpace} total / {freeSpace} free");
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

            string selectedPath =
                lvFiles.SelectedItems[0].Tag.ToString();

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
            DisplaySelectedItemDetails();
        }

        private void lblOperationLog_Click(object sender, EventArgs e)
        {

        }

        private void txtCurrentPath_TextChanged(object sender, EventArgs e)
        {

        }

        private void lblOperations_Click(object sender, EventArgs e)
        {

        }

        private void btnOpen_Click(object sender, EventArgs e)
        {

        }

        private void btnSearch_Click(object sender, EventArgs e)
        {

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

        private void btnCreateFile_Click(object sender, EventArgs e)
        {

        }

        private void btnWriteFile_Click(object sender, EventArgs e)
        {

        }

        private void btnCreateFolder_Click(object sender, EventArgs e)
        {

        }

        private void btnCopyMove_Click(object sender, EventArgs e)
        {

        }

        private void btnReadFIle_Click(object sender, EventArgs e)
        {

        }

        private void btnDelete_Click(object sender, EventArgs e)
        {

        }

        private void picOperationsLogIcon_Click(object sender, EventArgs e)
        {

        }
    }
}
