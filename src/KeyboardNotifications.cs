using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace ScreenKey
{
    // Keyboard notifications avoid subscribing to high-rate mouse-movement packets.
    internal sealed class KeyboardNotifications : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Device
        {
            public ushort Page, Usage;
            public uint Flags;
            public IntPtr Target;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Packet
        {
            public uint Type, Size;
            public IntPtr Device, WParam;
            public ushort ScanCode, Flags, Reserved, VirtualKey;
            public uint Message, Extra;
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool RegisterRawInputDevices(ref Device device, uint count, uint size);
        [DllImport("user32.dll", SetLastError = true)]
        static extern uint GetRawInputData(IntPtr handle, uint command, ref Packet packet, ref uint size, uint headerSize);
        [DllImport("user32.dll")]
        static extern uint MapVirtualKey(uint code, uint mode);
        readonly HwndSource source;
        readonly Action<int, bool> changed;
        readonly Action reconcile;
        public bool Active { get; private set; }

        public KeyboardNotifications(HwndSource source, Action<int, bool> changed, Action reconcile)
        {
            this.source = source;
            this.changed = changed;
            this.reconcile = reconcile;
            source.AddHook(Message);
        }

        public void SetActive(bool enabled)
        {
            if (enabled == Active)
                return;
            var device = new Device
            {
                Page = 1,
                Usage = 6,
                Flags = enabled ? 0x2100u : 1u,
                Target = enabled ? source.Handle : IntPtr.Zero
            };
            if (RegisterRawInputDevices(ref device, 1, (uint)Marshal.SizeOf(typeof(Device))))
                Active = enabled;
        }

        internal static int ResolveKey(ushort key, ushort scan, ushort flags)
        {
            if (key == 255 || scan == 255)
                return 0;
            if (key == 16)
            {
                int resolved = (int)MapVirtualKey(scan, 3);
                return resolved == 0 ? key : resolved;
            } // Left/right Shift.

            if (key == 17)
                return (flags & 2) == 0 ? 162 : 163;
            if (key == 18)
                return (flags & 2) == 0 ? 164 : 165;
            return key;
        }

        IntPtr Message(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (!Active)
                return IntPtr.Zero;
            if (message == 0xfe)
                reconcile();
            if (message == 0xff)
            {
                var packet = new Packet();
                uint bytes = (uint)Marshal.SizeOf(typeof(Packet));
                uint received = GetRawInputData(lParam, 0x10000003, ref packet, ref bytes, (uint)(8 + 2 * IntPtr.Size));
                if (received != uint.MaxValue && received >= bytes && packet.Type == 1)
                {
                    int key = ResolveKey(packet.VirtualKey, packet.ScanCode, packet.Flags);
                    if (key >= 8 && key <= 254)
                        changed(key, (packet.Flags & 1) == 0);
                }
            }

            // Leave foreground WM_INPUT cleanup to WPF/DefWindowProc.
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            SetActive(false);
            source.RemoveHook(Message);
        }
    }
}
