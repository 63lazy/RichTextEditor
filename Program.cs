using System;
using System.Windows.Forms;

namespace RichTextEditor
{
    internal static class Program
    {
        /// <summary>
        /// 应用程序主入口。启动 MDI 主窗口。
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            ApplicationConfiguration.Initialize();

            var mainForm = new MainForm();

            // 支持从命令行 / “打开方式” 传入文件
            if (args != null && args.Length > 0)
            {
                mainForm.PendingFilesToOpen = args;
            }

            Application.Run(mainForm);
        }
    }
}
