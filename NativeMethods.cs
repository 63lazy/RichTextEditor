using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RichTextEditor
{
    /// <summary>
    /// Win32 互操作辅助方法。主要用于在批量修改 RichTextBox 时冻结重绘，避免闪烁。
    /// </summary>
    internal static class NativeMethods
    {
        private const int WM_SETREDRAW = 0x000B;
        private const int WM_USER = 0x400;
        private const int EM_GETEVENTMASK = WM_USER + 59;
        private const int EM_SETEVENTMASK = WM_USER + 69;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        /// <summary>停止控件重绘并挂起事件，返回原事件掩码。</summary>
        public static IntPtr BeginUpdate(Control c)
        {
            SendMessage(c.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
            IntPtr mask = SendMessage(c.Handle, EM_GETEVENTMASK, IntPtr.Zero, IntPtr.Zero);
            return mask;
        }

        /// <summary>恢复控件重绘与事件掩码，并强制刷新。</summary>
        public static void EndUpdate(Control c, IntPtr eventMask)
        {
            SendMessage(c.Handle, EM_SETEVENTMASK, IntPtr.Zero, eventMask);
            SendMessage(c.Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero);
            c.Invalidate();
        }
    }
}
