using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace FileFolderManager.Services
{
    public class FileTextService
    {
        
        private static readonly object _fileIoLock = new object();

        public void ReadTextFileOnThread(
            string filePath,
            Control uiControl,
            Action<string> onSuccess,
            Action<string> onError,
            Action<string> appendToLogUi = null)
        {
            Thread readThread = new Thread(() =>
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                    {
                        RunOnUi(uiControl, () => onError?.Invoke("File not found or path is empty."));
                        return;
                    }

                    string content;
                    lock (_fileIoLock)
                    {
                        content = File.ReadAllText(filePath, Encoding.UTF8);
                    }

                    if (appendToLogUi != null)
                    {
                        SyncAndLogManager.Instance.RecordOperation(
                            "Read",
                            $"Read '{Path.GetFileName(filePath)}' ({content.Length} chars)",
                            uiControl,
                            appendToLogUi);
                    }

                    RunOnUi(uiControl, () => onSuccess?.Invoke(content));
                }
                catch (Exception ex)
                {
                    RunOnUi(uiControl, () => onError?.Invoke(ex.Message));
                }
            });

            readThread.Name = "ReadFileThread";
            readThread.IsBackground = true;
            readThread.Start();
        }

        public void WriteTextFileOnThread(
            string filePath,
            string textToWrite,
            bool append,
            Control uiControl,
            Action onSuccess,
            Action<string> onError,
            Action<string> appendToLogUi = null)
        {
            Thread writeThread = new Thread(() =>
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(filePath))
                    {
                        RunOnUi(uiControl, () => onError?.Invoke("Target file path is empty."));
                        return;
                    }

                    lock (_fileIoLock)
                    {
                        string folderPath = Path.GetDirectoryName(filePath);
                        if (!string.IsNullOrWhiteSpace(folderPath) && !Directory.Exists(folderPath))
                        {
                            Directory.CreateDirectory(folderPath);
                        }

                        if (append)
                            File.AppendAllText(filePath, textToWrite ?? string.Empty, Encoding.UTF8);
                        else
                            File.WriteAllText(filePath, textToWrite ?? string.Empty, Encoding.UTF8);
                    }

                    if (appendToLogUi != null)
                    {
                        string mode = append ? "Appended to" : "Wrote";
                        SyncAndLogManager.Instance.RecordOperation(
                            "Write",
                            $"{mode} '{Path.GetFileName(filePath)}'",
                            uiControl,
                            appendToLogUi);
                    }

                    RunOnUi(uiControl, () => onSuccess?.Invoke());
                }
                catch (Exception ex)
                {
                    RunOnUi(uiControl, () => onError?.Invoke(ex.Message));
                }
            });

            writeThread.Name = "WriteFileThread";
            writeThread.IsBackground = true;
            writeThread.Start();
        }

        private void RunOnUi(Control uiControl, Action action)
        {
            if (action == null || uiControl == null || uiControl.IsDisposed)
                return;

            if (uiControl.InvokeRequired)
                uiControl.BeginInvoke(action);
            else
                action();
        }
    }
}
