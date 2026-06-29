using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Collections.Generic;
using System.Text;

namespace GasterWriter
{
    static class Program
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;
        private const uint KEYEVENTF_UNICODE = 0x0004;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint MY_MAGIC_EXTRA_INFO = 0xDEADC0DE;

        private static readonly HashSet<uint> AllowedKeys = new HashSet<uint>(new uint[] {
            0x08, 0x0D, 0x20, 0x10, 0xA0, 0xA1, 0x14, 0x12, 0xA4, 0xA5, 0x11, 0xA2, 0xA3, 0x25, 0x26, 0x27, 0x28, 0x2E, 0x24, 0x23, 0x5B, 0x5C
        });

        private static readonly string[] LowerWingdings = new string[] {
            "♋︎", "♌︎", "♍︎", "♎︎", "♏︎", "♐︎", "♑︎", "♒︎", "♓︎", "🙰",
            "🙵", "●︎", "❍︎", "■︎", "□︎", "◻︎", "❑︎", "❒︎", "⬧︎", "⧫︎",
            "◆︎", "❖︎", "⬥︎", "⌧︎", "⍓︎", "⌘︎"
        };

        private static readonly string[] UpperWingdings = new string[] {
            "✌︎", "👌︎", "👍︎", "👎︎", "☜︎", "☞︎", "☝︎", "☟︎", "✋︎", "☺︎",
            "😐︎", "☹︎", "💣︎", "☠︎", "⚐︎", "🏱︎", "✈︎", "☼︎", "💧︎", "❄︎",
            "🕆︎", "✞︎", "🕈︎", "✠︎", "✡︎", "☪︎"
        };

        private static IntPtr _hookID = IntPtr.Zero;
        private static LowLevelKeyboardProc _proc = HookCallback;
        private static bool _active = false;
        private static NotifyIcon _trayIcon;
        private static ContextMenuStrip _contextMenu;
        private static ToolStripMenuItem _toggleMenuItem;
        private static System.Windows.Media.MediaPlayer _soundPlayerG1;
        private static System.Windows.Media.MediaPlayer _soundPlayerG2;
        private static System.Windows.Media.MediaPlayer _soundPlayerType;
        private static System.Windows.Forms.Timer _timerG1;
        private static System.Windows.Forms.Timer _timerG2;
        private static System.Windows.Forms.Timer _timerType;
        private static string _tempPath;
        private static Mutex _singleInstanceMutex;
        private static Icon _appIcon;
        private static readonly Random _random = new Random();
        private static readonly int[] TypeStarts = new int[] { 15, 105, 244, 394, 564, 708, 863 };
        private static readonly int[] TypeDurations = new int[] { 85, 65, 75, 85, 60, 55, 65 };

        private static KeyValuePair<string, string>[] _wdToLatinSorted;
        private static TranslationForm _activeTranslationWindow;
        private static System.Windows.Forms.Timer _t1;
        private static System.Windows.Forms.Timer _t2;

        [STAThread]
        static void Main()
        {
            bool isNewInstance;
            _singleInstanceMutex = new Mutex(true, "Global\\GasterWriterMutexCSharp", out isNewInstance);
            if (!isNewInstance)
            {
                MessageBox.Show("GasterWriter is already running!", "GasterWriter", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            InitializeTranslator();
            LoadEmbeddedSounds();
            InitializeTray();
            InitializeTimers();

            _hookID = SetHook(_proc);
            Application.Run();

            UnhookWindowsHookEx(_hookID);
            if (_trayIcon != null) _trayIcon.Visible = false;
            if (_timerG1 != null) _timerG1.Dispose();
            if (_timerG2 != null) _timerG2.Dispose();
            if (_timerType != null) _timerType.Dispose();
            if (_soundPlayerG1 != null) _soundPlayerG1.Close();
            if (_soundPlayerG2 != null) _soundPlayerG2.Close();
            if (_soundPlayerType != null) _soundPlayerType.Close();
            try { if (!string.IsNullOrEmpty(_tempPath) && File.Exists(_tempPath)) File.Delete(_tempPath); } catch { }
        }

        private static void InitializeTranslator()
        {
            var latinToWd = new Dictionary<string, string>
            {
                {"1", "📂︎︎"}, {"2", "📄︎︎"}, {"3", "🗏︎︎"}, {"4", "🗐︎︎"}, {"5", "🗄︎︎"},
                {"6", "⌛︎︎"}, {"7", "🖮︎︎"}, {"8", "🖰︎︎"}, {"9", "🖲︎︎"}, {"0", "📁︎︎"},
                {"!", "✏︎"}, {"#", "✁︎︎"}, {"$", "👓︎︎"}, {"%", "🕭︎︎"}, {"^", "♈︎︎"},
                {"&", "🕮︎︎"}, {"*", "🖂︎︎"}, {"(", "🕿︎"}, {")", "✆︎"}, {"~", "❞︎︎"},
                {"`", "♊︎︎"}, {"|", "✿︎"}, {"\\", "ॐ︎"}, {"_", "♉︎"}, {"-", "📫︎"},
                {"+", "🖃︎"}, {"=", "🖬︎"}, {"\"", "✂︎"}, {"'", "🕯︎"}, {"{", "❀︎"},
                {"[", "☯︎"}, {"}", "❝︎"}, {"]", "☸︎"}, {":", "🖳︎"}, {";", "🖴︎"},
                {"<", "🖫︎"}, {",", "📪︎"}, {">", "✇︎"}, {".", "📬︎"}, {"/", "📭︎"},
                {"?", "✍︎"}
            };
            for (int i = 0; i < LowerWingdings.Length; i++)
                latinToWd[((char)('a' + i)).ToString()] = LowerWingdings[i];
            for (int i = 0; i < UpperWingdings.Length; i++)
                latinToWd[((char)('A' + i)).ToString()] = UpperWingdings[i];

            var reversed = new Dictionary<string, string>();
            foreach (var kvp in latinToWd)
            {
                string stripped = kvp.Value.Replace("\uFE0E", "").Replace("\uFE0F", "");
                if (!reversed.ContainsKey(stripped))
                    reversed[stripped] = kvp.Key;
            }
            var list = new List<KeyValuePair<string, string>>(reversed);
            list.Sort((a, b) => b.Key.Length.CompareTo(a.Key.Length));
            _wdToLatinSorted = list.ToArray();
        }

        private static string TranslateToLatin(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string cleaned = text.Replace("\uFE0E", "").Replace("\uFE0F", "");
            var sb = new StringBuilder();
            int i = 0;
            while (i < cleaned.Length)
            {
                bool found = false;
                foreach (var kvp in _wdToLatinSorted)
                {
                    if (i + kvp.Key.Length <= cleaned.Length && cleaned.Substring(i, kvp.Key.Length) == kvp.Key)
                    {
                        sb.Append(kvp.Value);
                        i += kvp.Key.Length;
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    sb.Append(cleaned[i]);
                    i++;
                }
            }
            return sb.ToString();
        }

        private static void PerformTranslation()
        {
            if (_activeTranslationWindow != null)
            {
                try
                {
                    _activeTranslationWindow.Close();
                    _activeTranslationWindow.Dispose();
                }
                catch { }
                _activeTranslationWindow = null;
            }
            if (_t1 != null) { try { _t1.Stop(); _t1.Dispose(); } catch { } _t1 = null; }
            if (_t2 != null) { try { _t2.Stop(); _t2.Dispose(); } catch { } _t2 = null; }

            try { Clipboard.Clear(); } catch { }
            _t1 = new System.Windows.Forms.Timer { Interval = 30 };
            _t1.Tick += (s, e) =>
            {
                if (_t1 != null) { _t1.Stop(); _t1.Dispose(); _t1 = null; }

                INPUT[] inputs = new INPUT[4];
                inputs[0] = new INPUT { type = 1 };
                inputs[0].ki.wVk = 0x11;
                inputs[0].ki.dwExtraInfo = (IntPtr)unchecked((int)MY_MAGIC_EXTRA_INFO);
                inputs[1] = new INPUT { type = 1 };
                inputs[1].ki.wVk = 0x43;
                inputs[1].ki.dwExtraInfo = (IntPtr)unchecked((int)MY_MAGIC_EXTRA_INFO);
                inputs[2] = new INPUT { type = 1 };
                inputs[2].ki.wVk = 0x43;
                inputs[2].ki.dwFlags = KEYEVENTF_KEYUP;
                inputs[2].ki.dwExtraInfo = (IntPtr)unchecked((int)MY_MAGIC_EXTRA_INFO);
                inputs[3] = new INPUT { type = 1 };
                inputs[3].ki.wVk = 0x11;
                inputs[3].ki.dwFlags = KEYEVENTF_KEYUP;
                inputs[3].ki.dwExtraInfo = (IntPtr)unchecked((int)MY_MAGIC_EXTRA_INFO);
                SendInput(4, inputs, Marshal.SizeOf(typeof(INPUT)));

                _t2 = new System.Windows.Forms.Timer { Interval = 120 };
                _t2.Tick += (s2, e2) =>
                {
                    if (_t2 != null) { _t2.Stop(); _t2.Dispose(); _t2 = null; }
                    string text = null;
                    try { if (Clipboard.ContainsText()) text = Clipboard.GetText(); } catch { }
                    if (string.IsNullOrEmpty(text)) return;
                    string translated = TranslateToLatin(text);
                    ShowTranslationWindow(text, translated);
                    try { Clipboard.Clear(); } catch { }
                };
                _t2.Start();
            };
            _t1.Start();
        }

        private static void ShowTranslationWindow(string original, string translated)
        {
            if (_activeTranslationWindow != null)
            {
                try
                {
                    _activeTranslationWindow.Close();
                    _activeTranslationWindow.Dispose();
                }
                catch { }
                _activeTranslationWindow = null;
            }
            _activeTranslationWindow = new TranslationForm(original, translated);
            _activeTranslationWindow.Show();
            try { _activeTranslationWindow.Activate(); } catch { }
        }

        private static void ExtractEmbeddedSound()
        {
            try
            {
                _tempPath = Path.Combine(Path.GetTempPath(), "withhands.mp3");
                var assembly = Assembly.GetExecutingAssembly();
                string fullResourceName = "GasterWriter.withhands.mp3";
                using (var stream = assembly.GetManifestResourceStream(fullResourceName) ?? assembly.GetManifestResourceStream("withhands.mp3"))
                {
                    if (stream == null) return;
                    try
                    {
                        using (var fileStream = File.Create(_tempPath))
                        {
                            stream.CopyTo(fileStream);
                        }
                    }
                    catch (IOException) { }
                }
            }
            catch { }
        }

        private static void LoadEmbeddedSounds()
        {
            ExtractEmbeddedSound();
            if (string.IsNullOrEmpty(_tempPath) || !File.Exists(_tempPath)) return;

            try
            {
                string uriStr = "file:///" + _tempPath.Replace('\\', '/');
                Uri mediaUri = new Uri(uriStr);

                _soundPlayerG1 = new System.Windows.Media.MediaPlayer();
                _soundPlayerG1.Open(mediaUri);
                _soundPlayerG1.Volume = 0.08;

                _soundPlayerG2 = new System.Windows.Media.MediaPlayer();
                _soundPlayerG2.Open(mediaUri);
                _soundPlayerG2.Volume = 0.08;

                _soundPlayerType = new System.Windows.Media.MediaPlayer();
                _soundPlayerType.Open(mediaUri);
                _soundPlayerType.Volume = 0.05;
            }
            catch { }
        }

        private static void InitializeTray()
        {
            _toggleMenuItem = new ToolStripMenuItem("Active (Alt+W)", null, OnToggleClicked) { Checked = false };
            _contextMenu = new ContextMenuStrip();
            _contextMenu.Items.Add(_toggleMenuItem);
            _contextMenu.Items.Add(new ToolStripSeparator());
            _contextMenu.Items.Add(new ToolStripMenuItem("Exit", null, OnExitClicked));

            try
            {
                _appIcon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location) ?? SystemIcons.Application;
            }
            catch
            {
                _appIcon = SystemIcons.Application;
            }

            _trayIcon = new NotifyIcon
            {
                Icon = _appIcon,
                ContextMenuStrip = _contextMenu,
                Text = "GasterWriter (Inactive)",
                Visible = true
            };

            _trayIcon.DoubleClick += (s, e) => ToggleActiveState();
        }

        private static void InitializeTimers()
        {
            _timerG1 = new System.Windows.Forms.Timer();
            _timerG1.Interval = 310;
            _timerG1.Tick += (s, e) => {
                if (_soundPlayerG1 != null) _soundPlayerG1.Stop();
                _timerG1.Stop();
            };

            _timerG2 = new System.Windows.Forms.Timer();
            _timerG2.Interval = 362;
            _timerG2.Tick += (s, e) => {
                if (_soundPlayerG2 != null) _soundPlayerG2.Stop();
                _timerG2.Stop();
            };

            _timerType = new System.Windows.Forms.Timer();
            _timerType.Interval = 100;
            _timerType.Tick += (s, e) => {
                if (_soundPlayerType != null) _soundPlayerType.Stop();
                _timerType.Stop();
            };
        }

        private static void ToggleActiveState()
        {
            _active = !_active;
            _toggleMenuItem.Checked = _active;

            if (_timerG1 != null) _timerG1.Stop();
            if (_timerG2 != null) _timerG2.Stop();
            if (_timerType != null) _timerType.Stop();
            
            if (_soundPlayerG1 != null) _soundPlayerG1.Stop();
            if (_soundPlayerG2 != null) _soundPlayerG2.Stop();
            if (_soundPlayerType != null) _soundPlayerType.Stop();

            if (_active)
            {
                _trayIcon.Text = "GasterWriter (Active)";
                if (_soundPlayerG1 != null)
                {
                    _soundPlayerG1.Position = TimeSpan.FromMilliseconds(352);
                    _soundPlayerG1.Play();
                    if (_timerG1 != null) _timerG1.Start();
                }
            }
            else
            {
                _trayIcon.Text = "GasterWriter (Inactive)";
                if (_soundPlayerG2 != null)
                {
                    _soundPlayerG2.Position = TimeSpan.FromMilliseconds(0);
                    _soundPlayerG2.Play();
                    if (_timerG2 != null) _timerG2.Start();
                }
            }
        }

        private static void PlayTypeSound()
        {
            if (_soundPlayerType != null && _timerType != null)
            {
                _timerType.Stop();
                _soundPlayerType.Stop();
                int index = _random.Next(TypeStarts.Length);
                _soundPlayerType.Position = TimeSpan.FromMilliseconds(TypeStarts[index]);
                _soundPlayerType.Play();
                _timerType.Interval = TypeDurations[index];
                _timerType.Start();
            }
        }

        private static void OnToggleClicked(object sender, EventArgs e)
        {
            ToggleActiveState();
        }

        private static void OnExitClicked(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private static IntPtr SetHook(LowLevelKeyboardProc proc)
        {
            using (var curProcess = System.Diagnostics.Process.GetCurrentProcess())
            using (var curModule = curProcess.MainModule)
            {
                return SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                var pKey = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                bool isInjected = (pKey.dwExtraInfo == (IntPtr)unchecked((int)MY_MAGIC_EXTRA_INFO)) || 
                                  ((pKey.flags & 0x00000010) != 0);

                if (!isInjected)
                {
                    bool ctrlPressed = (GetAsyncKeyState(0x11) & 0x8000) != 0;
                    bool altPressed = (GetAsyncKeyState(0x12) & 0x8000) != 0;
                    bool winPressed = (GetAsyncKeyState(0x5B) & 0x8000) != 0 || (GetAsyncKeyState(0x5C) & 0x8000) != 0;

                    if (pKey.vkCode == 0x57 && altPressed && !ctrlPressed && !winPressed)
                    {
                        if (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN)
                        {
                            INPUT dummyInput = new INPUT { type = 1 };
                            dummyInput.ki.wVk = 0x11;
                            dummyInput.ki.dwFlags = KEYEVENTF_KEYUP;
                            SendInput(1, new INPUT[] { dummyInput }, Marshal.SizeOf(typeof(INPUT)));

                            var context = SynchronizationContext.Current;
                            if (context != null)
                                context.Post(_ => ToggleActiveState(), null);
                            else
                                ToggleActiveState();
                        }
                        return (IntPtr)1;
                    }

                    if (pKey.vkCode == 0x57 && ctrlPressed && !altPressed && !winPressed)
                    {
                        if (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN)
                            PerformTranslation();
                        return (IntPtr)1;
                    }

                    if (_active)
                    {
                        if (ctrlPressed || altPressed)
                            return CallNextHookEx(_hookID, nCode, wParam, lParam);

                        bool isAllowedControl = AllowedKeys.Contains(pKey.vkCode);

                        if (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN)
                        {
                            IntPtr hwnd = GetForegroundWindow();
                            uint processId;
                            uint threadId = GetWindowThreadProcessId(hwnd, out processId);
                            IntPtr hkl = GetKeyboardLayout(threadId);
                            ushort langId = (ushort)((long)hkl & 0xFFFF);
                            bool isRussianLayout = (langId == 0x0419);

                            bool shiftPressed = (GetAsyncKeyState(0x10) & 0x8000) != 0;

                            bool isMapped;
                            string wingdingsStr = MapPhysicalKeyToWingdings(pKey.vkCode, shiftPressed, isRussianLayout, out isMapped);

                            if (isMapped)
                            {
                                SendUnicodeString(wingdingsStr);
                                PlayTypeSound();
                                return (IntPtr)1;
                            }
                            else
                            {
                                return isAllowedControl ? CallNextHookEx(_hookID, nCode, wParam, lParam) : (IntPtr)1;
                            }
                        }
                        else if (wParam == (IntPtr)WM_KEYUP || wParam == (IntPtr)WM_SYSKEYUP)
                        {
                            return isAllowedControl ? CallNextHookEx(_hookID, nCode, wParam, lParam) : (IntPtr)1;
                        }
                    }
                }
            }
            return CallNextHookEx(_hookID, nCode, wParam, lParam);
        }

        private static void SendUnicodeString(string str)
        {
            var inputs = new INPUT[str.Length * 2];
            int idx = 0;
            foreach (char ch in str)
            {
                inputs[idx] = new INPUT { type = 1 };
                inputs[idx].ki.wScan = ch;
                inputs[idx].ki.dwFlags = KEYEVENTF_UNICODE;
                inputs[idx].ki.dwExtraInfo = (IntPtr)unchecked((int)MY_MAGIC_EXTRA_INFO);
                idx++;

                inputs[idx] = new INPUT { type = 1 };
                inputs[idx].ki.wScan = ch;
                inputs[idx].ki.dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP;
                inputs[idx].ki.dwExtraInfo = (IntPtr)unchecked((int)MY_MAGIC_EXTRA_INFO);
                idx++;
            }
            if (inputs.Length > 0)
                SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        private static string MapPhysicalKeyToWingdings(uint vkCode, bool shiftPressed, bool isRussianLayout, out bool isMapped)
        {
            isMapped = true;

            if (vkCode >= 0x41 && vkCode <= 0x5A)
            {
                bool capsLockToggled = (GetKeyState(0x14) & 0x01) != 0;
                bool isUppercase = shiftPressed ^ capsLockToggled;
                int index = (int)(vkCode - 0x41);
                return isUppercase ? UpperWingdings[index] : LowerWingdings[index];
            }

            if (vkCode >= 0x30 && vkCode <= 0x39)
            {
                if (shiftPressed)
                {
                    switch (vkCode)
                    {
                        case 0x31: return "✏︎";
                        case 0x32: return "@";
                        case 0x33: return "✁︎︎";
                        case 0x34: return isRussianLayout ? "🖴︎" : "👓︎︎";
                        case 0x35: return "🕭︎︎";
                        case 0x36: return isRussianLayout ? "🖳︎" : "♈︎︎";
                        case 0x37: return isRussianLayout ? "✍︎" : "🕮︎︎";
                        case 0x38: return "🖂︎︎";
                        case 0x39: return "🕿︎";
                        case 0x30: return "✆︎";
                    }
                }
                else
                {
                    switch (vkCode)
                    {
                        case 0x31: return "📂︎︎";
                        case 0x32: return "📄︎︎";
                        case 0x33: return "🗏︎︎";
                        case 0x34: return "🗐︎︎";
                        case 0x35: return "🗄︎︎";
                        case 0x36: return "⌛︎︎";
                        case 0x37: return "🖮︎︎";
                        case 0x38: return "🖰︎︎";
                        case 0x39: return "🖲︎︎";
                        case 0x30: return "📁︎︎";
                    }
                }
            }

            switch (vkCode)
            {
                case 0xC0: return shiftPressed ? "❞︎︎" : "♊︎︎";
                case 0xDC: return shiftPressed ? "✿︎" : "ॐ︎";
                case 0xBD: return shiftPressed ? "♉︎" : "📫︎";
                case 0xBB: return shiftPressed ? "🖃︎" : "🖬︎";
                case 0xDE: return shiftPressed ? "✂︎" : "🕯︎";
                case 0xDB: return shiftPressed ? "❀︎" : "☯︎";
                case 0xDD: return shiftPressed ? "❝︎" : "☸︎";
                case 0xBA: return shiftPressed ? "🖳︎" : "🖴︎";
                case 0xBC: return shiftPressed ? "🖫︎" : "📪︎";
                case 0xBE: return shiftPressed ? "✇︎" : "📬︎";
                case 0xBF:
                    if (isRussianLayout)
                        return shiftPressed ? "📪︎" : "📬︎";
                    else
                        return shiftPressed ? "✍︎" : "📭︎";
            }

            isMapped = false;
            return "";
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern short GetKeyState(int nVirtKey);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern IntPtr GetKeyboardLayout(uint idThread);

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Explicit, Size = 40)]
        struct INPUT
        {
            [FieldOffset(0)]
            public uint type;
            [FieldOffset(8)]
            public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }
    }

    public class TranslationForm : Form
    {
        public TranslationForm(string original, string translated)
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.Black;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.Manual;
            this.TopMost = true;
            this.KeyPreview = true;

            int w = 380;
            int h = 140;
            this.Size = new Size(w, h);

            try
            {
                Screen scr = Screen.FromPoint(Cursor.Position);
                Rectangle wa = scr.WorkingArea;
                this.Location = new Point(wa.Right - w - 20, wa.Top + 20);
            }
            catch
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                this.Location = new Point(wa.Right - w - 20, wa.Top + 20);
            }

            this.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) this.Close(); };

            var closeLabel = new Label
            {
                Text = "X",
                ForeColor = Color.White,
                BackColor = Color.Black,
                Font = new Font("Lucida Console", 11F, FontStyle.Bold),
                Size = new Size(24, 24),
                Location = new Point(w - 32, 10),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
            closeLabel.MouseEnter += (s, e) => closeLabel.ForeColor = Color.Yellow;
            closeLabel.MouseLeave += (s, e) => closeLabel.ForeColor = Color.White;
            closeLabel.Click += (s, e) => this.Close();
            this.Controls.Add(closeLabel);

            var rtb = new RichTextBox
            {
                Multiline = true,
                ReadOnly = true,
                BackColor = Color.Black,
                ForeColor = Color.White,
                BorderStyle = BorderStyle.None,
                Location = new Point(16, 16),
                Size = new Size(w - 52, h - 32),
                Font = new Font("Lucida Console", 9.5F, FontStyle.Regular),
                ScrollBars = RichTextBoxScrollBars.Vertical
            };

            string cleanOrig = original.Replace("\uFE0E", "").Replace("\uFE0F", "");
            bool same = (cleanOrig == translated.Replace("\uFE0E", "").Replace("\uFE0F", ""));
            rtb.SelectionColor = Color.Yellow;
            rtb.AppendText(same ? "* (No Wingdings detected)\n\n" : "* Translation:\n\n");
            rtb.SelectionColor = Color.White;
            rtb.AppendText(translated);

            this.Controls.Add(rtb);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(Color.White, 3))
                e.Graphics.DrawRectangle(pen, 4, 4, this.Width - 8, this.Height - 8);
        }
    }
}
