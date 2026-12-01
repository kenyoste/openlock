using System;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;

namespace OpenLock
{
    // Hooks run on a dedicated message-pump thread. They never hash a PIN, perform I/O,
    // synchronously call the UI, or record keystrokes outside a lock session.
    internal sealed class InputGuard : IDisposable
    {
        private Thread thread;
        private Dispatcher pump;
        private IntPtr keyboard, mouse;
        private Native.HookProc keyboardProc, mouseProc;
        private volatile bool active;
        private Exception startupError;
        private readonly ConcurrentQueue<int> keys = new ConcurrentQueue<int>();
        private int wake, queued, winHeld;
        private Native.Point lastPoint;
        private volatile HitArea hitArea;
        private const int VkLwin = 0x5B;
        private const int VkRwin = 0x5C;
        internal sealed class HitArea
        {
            internal Native.Rect Bounds;
            internal IntPtr Window;
        }
        internal void SetHitArea(HitArea area) { hitArea = area; }
        internal bool TakeWake() { return Interlocked.Exchange(ref wake, 0) != 0; }
        internal bool TakeKey(out int key)
        {
            if (!keys.TryDequeue(out key)) return false;
            Interlocked.Decrement(ref queued); return true;
        }
        internal void Start()
        {
            var ready = new ManualResetEventSlim(false);
            thread = new Thread(delegate()
            {
                pump = Dispatcher.CurrentDispatcher;
                try
                {
                    Native.GetCursorPos(out lastPoint);
                    keyboardProc = OnKeyboard; mouseProc = OnMouse;
                    IntPtr module = Native.GetModuleHandle(null);
                    keyboard = Native.SetWindowsHookEx(13, keyboardProc, module, 0);
                    mouse = Native.SetWindowsHookEx(14, mouseProc, module, 0);
                    if (keyboard == IntPtr.Zero || mouse == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
                    active = true;
                }
                catch (Exception ex) { startupError = ex; }
                finally { ready.Set(); }
                try { if (startupError == null) Dispatcher.Run(); }
                finally
                {
                    active = false;
                    if (keyboard != IntPtr.Zero) Native.UnhookWindowsHookEx(keyboard);
                    if (mouse != IntPtr.Zero) Native.UnhookWindowsHookEx(mouse);
                }
            });
            thread.IsBackground = true; thread.Name = "OpenLock input pump"; thread.SetApartmentState(ApartmentState.STA); thread.Start();
            ready.Wait(); ready.Dispose();
            if (startupError != null) throw new InvalidOperationException("Giriş koruması başlatılamadı.", startupError);
        }
        private IntPtr OnKeyboard(int code, IntPtr message, IntPtr data)
        {
            if (code < 0 || !active) return Native.CallNextHookEx(keyboard, code, message, data);
            int msg = message.ToInt32();
            int key = (int)((Native.KeyboardData)Marshal.PtrToStructure(data, typeof(Native.KeyboardData))).Key;
            bool keyDown = msg == 0x100 || msg == 0x104;
            bool keyUp = msg == 0x101 || msg == 0x105;

            if (keyDown && IsWinKey(key))
            {
                Interlocked.Increment(ref winHeld);
                return Native.CallNextHookEx(keyboard, code, message, data);
            }

            if (keyUp && IsWinKey(key))
            {
                Interlocked.Decrement(ref winHeld);
                if (Volatile.Read(ref winHeld) < 0) Interlocked.Exchange(ref winHeld, 0);
                return Native.CallNextHookEx(keyboard, code, message, data);
            }

            if (Volatile.Read(ref winHeld) > 0)
                return Native.CallNextHookEx(keyboard, code, message, data);

            if (keyDown)
            {
                Interlocked.Exchange(ref wake, 1);
                if (Interlocked.Increment(ref queued) <= 64) keys.Enqueue(key); else Interlocked.Decrement(ref queued);
            }
            return new IntPtr(1);
        }

        private static bool IsWinKey(int virtualKey)
        {
            return virtualKey == VkLwin || virtualKey == VkRwin;
        }
        private IntPtr OnMouse(int code, IntPtr message, IntPtr data)
        {
            if (code < 0 || !active) return Native.CallNextHookEx(mouse, code, message, data);
            var input = (Native.MouseData)Marshal.PtrToStructure(data, typeof(Native.MouseData));
            int msg = message.ToInt32();
            if (msg == 0x200)
            {
                if (Math.Abs(input.Point.X - lastPoint.X) + Math.Abs(input.Point.Y - lastPoint.Y) >= 4)
                {
                    lastPoint = input.Point; Interlocked.Exchange(ref wake, 1);
                }
                // The cursor must stay movable; full-monitor hit-testable shields receive motion.
                return Native.CallNextHookEx(mouse, code, message, data);
            }
            Interlocked.Exchange(ref wake, 1);
            HitArea area = hitArea;
            if (area != null && Native.GetForegroundWindow() == area.Window &&
                input.Point.X >= area.Bounds.Left && input.Point.X < area.Bounds.Right &&
                input.Point.Y >= area.Bounds.Top && input.Point.Y < area.Bounds.Bottom)
                return Native.CallNextHookEx(mouse, code, message, data);
            return new IntPtr(1);
        }
        public void Dispose()
        {
            active = false; hitArea = null;
            if (pump != null && !pump.HasShutdownStarted) pump.BeginInvokeShutdown(DispatcherPriority.Send);
            if (thread != null && thread != Thread.CurrentThread) thread.Join(1500);
            int ignored; while (keys.TryDequeue(out ignored)) { }
        }
    }
}
