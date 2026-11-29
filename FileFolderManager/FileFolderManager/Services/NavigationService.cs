
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace FileFolderManager.Services
{
    internal class NavigationService
    {
        private string currentPath = "";
        private Stack<string> navigationHistory = new Stack<string>();

        public string CurrentPath
        {
            get { return currentPath; }
        }

        public bool CanGoBack
        {
            get { return navigationHistory.Count > 0; }
        }

        public void NavigateTo(string path)
        {
            if (string.Equals(
                currentPath,
                path,
                StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Directory.Exists(path))
            {
                if (!string.IsNullOrEmpty(currentPath))
                {
                    navigationHistory.Push(currentPath);
                }

                currentPath = path;
            }
            else
            {
                throw new DirectoryNotFoundException(
                    $"The directory '{path}' does not exist.");
            }
        }

        public void GoBack()
        {
            if (CanGoBack)
            {
                currentPath = navigationHistory.Pop();
            }
            else
            {
                throw new InvalidOperationException(
                    "No previous directory to navigate back to.");
            }
        }

        public List<FileSystemInfo> GetDirectoryContents()
        {
            if (string.IsNullOrEmpty(currentPath) ||
                !Directory.Exists(currentPath))
            {
                throw new InvalidOperationException(
                    "Current path is invalid or does not exist.");
            }

            DirectoryInfo directoryInfo = new DirectoryInfo(currentPath);

            List<FileSystemInfo> contents =
                directoryInfo.GetDirectories()
                .Cast<FileSystemInfo>()
                .Concat(directoryInfo.GetFiles())
                .ToList();

            return contents;
        }

        public List<DriveInfo> GetDrives()
        {
            List<DriveInfo> drives = new List<DriveInfo>();

            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                drives.Add(drive);
            }

            return drives;
        }
    }
}
