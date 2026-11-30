
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace FileFolderManager.Services
{
    public class FileTextService
    {
        public void ReadTextFileOnThread(
            string filePath,
            Control uiControl,
            Action<string> onSuccess,
            Action<string> onError)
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

                    Thread.Sleep(150);

                    string content = File.ReadAllText(filePath, Encoding.UTF8);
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
            Action<string> onError)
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

                    string folderPath = Path.GetDirectoryName(filePath);
                    if (!string.IsNullOrWhiteSpace(folderPath) && !Directory.Exists(folderPath))
                    {
                        Directory.CreateDirectory(folderPath);
                    }

                    Thread.Sleep(150);

                    if (append)
                        File.AppendAllText(filePath, textToWrite, Encoding.UTF8);
                    else
                        File.WriteAllText(filePath, textToWrite, Encoding.UTF8);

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
                uiControl.Invoke(action);
            else
                action();
        }
    }
}