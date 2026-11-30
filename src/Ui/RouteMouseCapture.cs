using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MacroKit.Ui
{
    sealed class RouteMouseCapture : NativeWindow, IDisposable
    {
        const int InputMessage = 0x00FF;
        const uint InputData = 0x10000003;
        const uint InputSink = 0x100;
        const uint Remove = 0x01;
        readonly Recorder _recorder;
        readonly string _gameProcess;
        readonly byte[] _packet = new byte[128];
        IntPtr _foreground;
        bool _game;

        [StructLayout(LayoutKind.Sequential)]
        struct Device
        {
            public ushort UsagePage;
            public ushort Usage;
            public uint Flags;
            public IntPtr Target;
        }

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool RegisterRawInputDevices(Device[] devices, uint count, uint size);

        [DllImport("user32.dll")]
        static extern uint GetRawInputData(IntPtr input, uint command, [Out] byte[] buffer, ref uint size, uint headerSize);

        static bool Register(uint flags, IntPtr target)
        {
            var mouse = new Device { UsagePage = 1, Usage = 2, Flags = flags, Target = target };
            return RegisterRawInputDevices(new[] { mouse }, 1, (uint)Marshal.SizeOf(typeof(Device)));
        }

        public RouteMouseCapture(Recorder recorder, string gameProcess)
        {
            _recorder = recorder;
            _gameProcess = gameProcess;
            CreateHandle(new CreateParams { Caption = "MacroKit route input", Parent = new IntPtr(-3) });
            if (Register(InputSink, Handle)) return;
            var error = new Win32Exception(Marshal.GetLastWin32Error());
            DestroyHandle();
            throw error;
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == InputMessage)
            {
                var window = Native.GetForegroundWindow();
                if (window != _foreground)
                {
                    _foreground = window;
                    _game = ForegroundApp.Matches(ForegroundApp.CurrentFile(), _gameProcess);
                    if (!_game) _recorder.AddCamera(0, 0, false, true);
                }

                if (_game)
                {
                    int header = 8 + 2 * IntPtr.Size;
                    uint size = (uint)_packet.Length;
                    uint bytes = GetRawInputData(message.LParam, InputData, _packet, ref size, (uint)header);
                    if (bytes != uint.MaxValue && bytes >= header + 24 && BitConverter.ToUInt32(_packet, 0) == 0)
                    {
                        ushort motionFlags = BitConverter.ToUInt16(_packet, header);
                        ushort buttons = BitConverter.ToUInt16(_packet, header + 4);
                        int dx = (motionFlags & 1) == 0 ? BitConverter.ToInt32(_packet, header + 12) : 0;
                        int dy = (motionFlags & 1) == 0 ? BitConverter.ToInt32(_packet, header + 16) : 0;
                        _recorder.AddCamera(dx, dy, (buttons & 0x0004) != 0, (buttons & 0x0008) != 0);
                    }
                }
            }
            base.WndProc(ref message);
        }

        public void Dispose()
        {
            if (Handle == IntPtr.Zero) return;
            Register(Remove, IntPtr.Zero);
            DestroyHandle();
        }
    }
}
