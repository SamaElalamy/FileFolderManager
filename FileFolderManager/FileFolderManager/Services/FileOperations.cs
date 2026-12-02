using System;
using System.Diagnostics;
using System.IO;


namespace FileFolderManager.Services
{
    public class FileOperations
    {
        private readonly Action<string, string> _log;

        public FileOperations(Action<string, string> logAction)
        {
            _log = logAction ?? ((type, msg) => { });
        }

        public bool CreateFile(string currentPath, string fileName)
        {
            try
            {
                string fullPath = Path.Combine(currentPath, fileName);
                if (File.Exists(fullPath))
                {
                    _log("Error", $"File already exists: {fileName}");
                    return false;
                }
                using (File.Create(fullPath)) { }
                _log("Created", $"Created file: {fileName}");
                return true;
            }
            catch (Exception ex)
            {
                _log("Error", $"Error creating file: {ex.Message}");
                return false;
            }
        }

        public bool CreateFolder(string currentPath, string folderName)
        {
            try
            {
                string fullPath = Path.Combine(currentPath, folderName);
                if (Directory.Exists(fullPath))
                {
                    _log("Error", $"Folder already exists: {folderName}");
                    return false;
                }
                Directory.CreateDirectory(fullPath);
                _log("Created", $"Created folder: {folderName}");
                return true;
            }
            catch (Exception ex)
            {
                _log("Error", $"Error creating folder: {ex.Message}");
                return false;
            }
        }

        public bool Delete(string fullPath)
        {
            try
            {
                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                    _log("Deleted", $"Deleted file: {Path.GetFileName(fullPath)}");
                    return true;
                }
                if (Directory.Exists(fullPath))
                {
                    Directory.Delete(fullPath, true);
                    _log("Deleted", $"Deleted folder: {Path.GetFileName(fullPath)}");
                    return true;
                }
                _log("Error","Item not found!");
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                _log("Error", "Error: Permission denied.");
                return false;
            }
            catch (IOException ex)
            {
                _log("Error", $"Error: {ex.Message}");
                return false;
            }
            catch (Exception ex)
            {
                _log("Error", $"Error deleting: {ex.Message}");
                return false;
            }
        }

        public bool Open(string fullPath)
        {
            try
            {
                if (!File.Exists(fullPath) && !Directory.Exists(fullPath))
                {
                    _log("Error", "Item not found.");
                    return false;
                }
                ProcessStartInfo processStartInfo = new ProcessStartInfo();
                processStartInfo.FileName = fullPath;
                processStartInfo.UseShellExecute = true;
                Process.Start(processStartInfo);
                _log("Opened", $"Opened: {Path.GetFileName(fullPath)}");
                return true;
            }
            catch (Exception ex)
            {
                _log("Error", $"Error opening: {ex.Message}");
                return false;
            }
        }
    }
}
