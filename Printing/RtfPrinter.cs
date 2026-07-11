using System;
using System.Drawing;
using System.Drawing.Printing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RichTextEditor
{
    /// <summary>
    /// 通过 Win32 EM_FORMATRANGE 消息把 RichTextBox 的富文本渲染到打印机 DC，
    /// 可正确打印字体、颜色、图片等富文本内容（跨页）。
    /// </summary>
    public class RtfPrinter
    {
        private readonly RichTextBox _rtb;
        private int _charFrom;
        public PrintDocument Document { get; }

        public RtfPrinter(RichTextBox rtb)
        {
            _rtb = rtb;
            Document = new PrintDocument();
            Document.BeginPrint += (s, e) => _charFrom = 0;
            Document.PrintPage += OnPrintPage;
        }

        private void OnPrintPage(object sender, PrintPageEventArgs e)
        {
            _charFrom = FormatRange(false, e, _charFrom, _rtb.TextLength);
            FormatRangeDone();
            e.HasMorePages = _charFrom < _rtb.TextLength;
        }

        // ---- Win32 互操作 ----
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct CHARRANGE { public int cpMin, cpMax; }

        [StructLayout(LayoutKind.Sequential)]
        private struct FORMATRANGE
        {
            public IntPtr hdc;
            public IntPtr hdcTarget;
            public RECT rc;
            public RECT rcPage;
            public CHARRANGE chrg;
        }

        private const int WM_USER = 0x0400;
        private const int EM_FORMATRANGE = WM_USER + 57;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        /// <summary>把指定字符范围格式化到打印页；返回下一页起始字符索引。</summary>
        private int FormatRange(bool measureOnly, PrintPageEventArgs e, int charFrom, int charTo)
        {
            // 单位换算：1/100 英寸 -> twips (1 inch = 1440 twips)
            RECT rectToPrint;
            rectToPrint.Left = (int)(e.MarginBounds.Left * 14.4);
            rectToPrint.Top = (int)(e.MarginBounds.Top * 14.4);
            rectToPrint.Right = (int)(e.MarginBounds.Right * 14.4);
            rectToPrint.Bottom = (int)(e.MarginBounds.Bottom * 14.4);

            RECT rectPage;
            rectPage.Left = (int)(e.PageBounds.Left * 14.4);
            rectPage.Top = (int)(e.PageBounds.Top * 14.4);
            rectPage.Right = (int)(e.PageBounds.Right * 14.4);
            rectPage.Bottom = (int)(e.PageBounds.Bottom * 14.4);

            IntPtr hdc = e.Graphics.GetHdc();

            FORMATRANGE fmt;
            fmt.hdc = hdc;
            fmt.hdcTarget = hdc;
            fmt.rc = rectToPrint;
            fmt.rcPage = rectPage;
            fmt.chrg.cpMin = charFrom;
            fmt.chrg.cpMax = charTo;

            IntPtr wparam = (IntPtr)(measureOnly ? 0 : 1);
            IntPtr lparam = Marshal.AllocCoTaskMem(Marshal.SizeOf(fmt));
            Marshal.StructureToPtr(fmt, lparam, false);

            IntPtr res = SendMessage(_rtb.Handle, EM_FORMATRANGE, wparam, lparam);

            Marshal.FreeCoTaskMem(lparam);
            e.Graphics.ReleaseHdc(hdc);

            return res.ToInt32();
        }

        /// <summary>释放 EM_FORMATRANGE 缓存。</summary>
        private void FormatRangeDone()
        {
            SendMessage(_rtb.Handle, EM_FORMATRANGE, IntPtr.Zero, IntPtr.Zero);
        }
    }
}
