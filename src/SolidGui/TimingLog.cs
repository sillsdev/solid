using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SolidGui
{
    /// <summary>
    /// Writes how long Solid's slow steps take to "Solid timing log.txt" in the folder of the dictionary file that the
    /// user opens, so that a user whose computer is slow can send us the file. Until a dictionary is opened, the lines
    /// are kept in memory; opening one writes them to its folder. Each line is flushed as it is written, so the file
    /// survives a crash or a forced close. A failure to write is ignored: the log must never stop Solid from working.
    /// </summary>
    public static class TimingLog
    {
        public const string LogFileName = "Solid timing log.txt";

        private static readonly object _lock = new object();
        private static string _logPath;
        private static readonly StringBuilder _linesBeforeAFolder = new StringBuilder();
        private static readonly Stopwatch _sinceStart = Stopwatch.StartNew();

        [ThreadStatic] private static int _depth;

        // The user action whose time until Solid is idle again has not been written yet.
        private static string _pendingAction;
        private static long _pendingActionStartTicks;
        private static bool _idleHandlerAdded;
        private static int _idlePauses;

        // Totals of the font work, which FontForMarker adds to and FormatRich writes once per record.
        public static int FontForMarkerCalls;
        public static long FontForMarkerTicks;
        public static int FontListChecks;
        public static long FontListTicks;
        public static long WritingSystemTicks;

        public static void Write(string format, params object[] args)
        {
            try
            {
                string text = args.Length == 0 ? format : string.Format(format, args);
                string line = string.Format("{0,9:F3}s t{1,-3} {2}{3}", _sinceStart.Elapsed.TotalSeconds,
                    Environment.CurrentManagedThreadId, new string(' ', 2 * Math.Max(0, _depth)), text);
                lock (_lock)
                {
                    if (_logPath == null)
                        _linesBeforeAFolder.AppendLine(line);
                    else
                        File.AppendAllText(_logPath, line + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch (Exception)
            {
                // The log must never stop Solid from working.
            }
        }

        /// <summary>
        /// Makes the log go to the folder of the dictionary file at dictionaryPath, starting with any lines written
        /// before Solid knew of a folder.
        /// </summary>
        public static void UseFolderOf(string dictionaryPath)
        {
            try
            {
                string folder = Path.GetDirectoryName(Path.GetFullPath(dictionaryPath));
                lock (_lock)
                {
                    _logPath = Path.Combine(folder, LogFileName);
                    if (_linesBeforeAFolder.Length > 0)
                    {
                        File.AppendAllText(_logPath, _linesBeforeAFolder.ToString(), Encoding.UTF8);
                        _linesBeforeAFolder.Clear();
                    }
                }
            }
            catch (Exception)
            {
                // The log must never stop Solid from working.
            }
        }

        /// <summary>
        /// Writes how long the work inside the using block took. Steps inside it are indented under it.
        /// </summary>
        public static IDisposable Measure(string what)
        {
            return new Measurement(what);
        }

        public static long Ms(long stopwatchTicks)
        {
            return stopwatchTicks * 1000 / Stopwatch.Frequency;
        }

        private sealed class Measurement : IDisposable
        {
            private readonly string _what;
            private readonly long _start = Stopwatch.GetTimestamp();

            public Measurement(string what)
            {
                _what = what;
                Write("{0} ...", what);
                _depth++;
            }

            public void Dispose()
            {
                _depth--;
                Write("{0}: {1} ms", _what, Ms(Stopwatch.GetTimestamp() - _start));
            }
        }

        /// <summary>
        /// Starts timing something the user did, such as a click. When Solid is next idle (it has drawn everything and
        /// is waiting for the user), the log gets the time from the action until then: the time the user waited.
        /// Call on the UI thread.
        /// </summary>
        public static void StartUserAction(string what)
        {
            if (!_idleHandlerAdded)
            {
                Application.Idle += OnIdle;
                _idleHandlerAdded = true;
            }
            if (_pendingAction != null) return; // part of an action that is already being timed
            _pendingAction = what;
            _pendingActionStartTicks = Stopwatch.GetTimestamp();
            Write("USER ACTION: {0}", what);
        }

        private static void OnIdle(object sender, EventArgs e)
        {
            if (_pendingAction == null || _idlePauses > 0) return;
            int depth = _depth;
            _depth = 0;
            Write("WAITED: {0} ms from \"{1}\" until Solid was idle", Ms(Stopwatch.GetTimestamp() - _pendingActionStartTicks),
                _pendingAction);
            _depth = depth;
            _pendingAction = null;
        }

        /// <summary>
        /// While the returned object is not disposed, Solid being idle does not end the user action being timed. Use this
        /// around a dialog, such as the progress dialog of opening a file, whose own message loop is idle while the
        /// action goes on.
        /// </summary>
        public static IDisposable PauseIdleTiming()
        {
            _idlePauses++;
            return new IdlePause();
        }

        private sealed class IdlePause : IDisposable
        {
            public void Dispose()
            {
                _idlePauses--;
            }
        }

        /// <summary>
        /// Raises an event one handler at a time, writing how long each handler took.
        /// </summary>
        public static void Raise<T>(string eventName, EventHandler<T> handlers, object sender, T args)
        {
            if (handlers == null) return;
            using (Measure("event " + eventName))
            {
                foreach (EventHandler<T> handler in handlers.GetInvocationList())
                {
                    string name = handler.Method.DeclaringType?.Name + "." + handler.Method.Name;
                    long start = Stopwatch.GetTimestamp();
                    handler(sender, args);
                    Write("handler {0}: {1} ms", name, Ms(Stopwatch.GetTimestamp() - start));
                }
            }
        }

        /// <summary>
        /// Writes the versions of Solid and of the computer's software, and facts about the computer that could make
        /// Solid slow, such as how many fonts are installed.
        /// </summary>
        public static void WriteStartupHeader()
        {
            Write("==================== Solid started {0:yyyy-MM-dd HH:mm:ss} ====================", DateTime.Now);
            try
            {
                Assembly solid = Assembly.GetExecutingAssembly();
                string informational = solid.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
                string fileVersion = solid.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version;
                Write("Solid version {0} (assembly {1}, file {2})", informational, solid.GetName().Version, fileVersion);
                string exe = Environment.ProcessPath;
                Write("Program: {0}, built {1:yyyy-MM-dd HH:mm}", exe, exe == null ? (DateTime?)null : File.GetLastWriteTime(exe));
                Write("Windows: {0} ({1}); .NET {2}; {3} process", RuntimeInformation.OSDescription, Environment.OSVersion.Version,
                    RuntimeInformation.FrameworkDescription, RuntimeInformation.ProcessArchitecture);
                Write("Processor: {0}; {1} logical processors; {2:F1} GB memory available to Solid", ProcessorName(),
                    Environment.ProcessorCount, GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1e9);
                foreach (Screen screen in Screen.AllScreens)
                {
                    Write("Screen {0}: {1}x{2}{3}", screen.DeviceName, screen.Bounds.Width, screen.Bounds.Height,
                        screen.Primary ? " (primary)" : "");
                }
                WriteFontFacts();
            }
            catch (Exception e)
            {
                Write("Could not read all the facts about this computer: {0}", e.Message);
            }
        }

        private static void WriteFontFacts()
        {
            // The first listing of the fonts can be slower than later ones, so time two of them.
            for (int i = 1; i <= 2; i++)
            {
                long start = Stopwatch.GetTimestamp();
                FontFamily[] families = FontFamily.Families;
                long ms = Ms(Stopwatch.GetTimestamp() - start);
                bool doulos = families.Any(f => f.Name == "Doulos SIL");
                Write("Font listing {0}: {1} font families in {2} ms; Doulos SIL is {3}installed", i, families.Length, ms,
                    doulos ? "" : "NOT ");
            }
            WriteFontFileCount(Environment.GetFolderPath(Environment.SpecialFolder.Fonts));
            WriteFontFileCount(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Microsoft\Windows\Fonts"));
        }

        private static void WriteFontFileCount(string folder)
        {
            try
            {
                int count = Directory.Exists(folder) ? Directory.EnumerateFiles(folder).Count() : 0;
                Write("Font folder {0}: {1} files", folder, count);
            }
            catch (Exception e)
            {
                Write("Font folder {0}: could not count files: {1}", folder, e.Message);
            }
        }

        private static string ProcessorName()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                {
                    return (key?.GetValue("ProcessorNameString") as string)?.Trim() ?? "unknown";
                }
            }
            catch (Exception)
            {
                return "unknown";
            }
        }
    }
}
