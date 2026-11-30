
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace FileFolderManager.Services
{
    public class SyncAndLogManager : IDisposable
    {
        
        private static readonly Lazy<SyncAndLogManager> _instance =
            new Lazy<SyncAndLogManager>(() => new SyncAndLogManager());
        public static SyncAndLogManager Instance => _instance.Value;

        private readonly object _counterLock = new object();
        private readonly Mutex _logMutex = new Mutex(false, "Global_FileFolderManager_Log_Mutex");

        private readonly Dictionary<string, int> _operationCounts =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private readonly string _logFilePath;

        public SyncAndLogManager()
        {
            _logFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "operations_log.txt");
        }

        public void RecordOperation(
            string operationType,
            string details,
            Control uiControl,
            Action<string> appendToLogUi)
        {
            int threadId = Thread.CurrentThread.ManagedThreadId;
            string threadLabel = string.IsNullOrWhiteSpace(Thread.CurrentThread.Name)
                ? $"Thread-{threadId}"
                : $"{Thread.CurrentThread.Name} (#{threadId})";

            int countForType;

            lock (_counterLock)
            {
                if (!_operationCounts.ContainsKey(operationType))
                    _operationCounts[operationType] = 0;

                _operationCounts[operationType]++;
                countForType = _operationCounts[operationType];
            }

            string logLine = $"[{DateTime.Now:hh:mm:ss tt}] [{threadLabel}] [{operationType} #{countForType}] {details}";

            _logMutex.WaitOne();
            try
            {
                File.AppendAllText(_logFilePath, logLine + Environment.NewLine, Encoding.UTF8);
            }
            finally
            {
                _logMutex.ReleaseMutex();
            }

            if (uiControl != null && !uiControl.IsDisposed && appendToLogUi != null)
            {
                if (uiControl.InvokeRequired)
                    uiControl.BeginInvoke(new Action(() => appendToLogUi(logLine)));
                else
                    appendToLogUi(logLine);
            }
        }

        public string GetCountsSummary()
        {
            lock (_counterLock)
            {
                if (_operationCounts.Count == 0)
                    return "Operations Count: 0";

                int total = 0;
                StringBuilder sb = new StringBuilder();
                foreach (var kvp in _operationCounts)
                {
                    total += kvp.Value;
                    sb.Append($"{kvp.Key}: {kvp.Value}  ");
                }

                return $"Total: {total} | {sb.ToString().Trim()}";
            }
        }

        public void ResetCountsAndLogFile()
        {
            lock (_counterLock)
            {
                _operationCounts.Clear();
            }

            _logMutex.WaitOne();
            try
            {
                if (File.Exists(_logFilePath))
                    File.WriteAllText(_logFilePath, string.Empty, Encoding.UTF8);
            }
            finally
            {
                _logMutex.ReleaseMutex();
            }
        }

        public void Dispose()
        {
            _logMutex?.Dispose();
        }
    }
}
