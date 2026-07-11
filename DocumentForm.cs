using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using RichTextEditor.Highlighting;
using RichTextEditor.Themes;

namespace RichTextEditor
{
    /// <summary>
    /// MDI 子窗口：一个独立的文档编辑窗口，核心为一个 RichTextBox。
    /// 负责文档的加载 / 保存、修改状态跟踪、拖放、语法高亮、主题应用等。
    /// </summary>
    public class DocumentForm : Form
    {
        public RichTextBox Editor { get; private set; }

        /// <summary>当前文件的完整路径；为 null 表示尚未保存的新建文档。</summary>
        public string FilePath { get; private set; }

        private bool _isModified;
        /// <summary>文档是否被修改（脏标记）。</summary>
        public bool IsModified
        {
            get => _isModified;
            private set
            {
                if (_isModified != value)
                {
                    _isModified = value;
                    UpdateTitle();
                }
            }
        }

        /// <summary>是否开启语法高亮。</summary>
        public bool SyntaxHighlightEnabled { get; private set; }

        /// <summary>光标位置 / 字数等状态发生变化时触发，供主窗口刷新状态栏。</summary>
        public event Action<DocumentForm> StatusChanged;

        private static int _untitledCounter = 0;
        private System.Windows.Forms.Timer _highlightTimer;   // 高亮防抖计时器
        private bool _suppressModified = false;               // 加载文件时抑制脏标记

        public DocumentForm()
        {
            InitializeEditor();
            _untitledCounter++;
            UpdateTitle();
        }

        private void InitializeEditor()
        {
            Width = 700;
            Height = 500;
            StartPosition = FormStartPosition.Manual;

            Editor = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                Font = new Font("微软雅黑", 12f),
                AcceptsTab = true,
                HideSelection = false,
                DetectUrls = true,
                EnableAutoDragDrop = true,   // 允许在编辑区内拖放文字 / 图片
                ZoomFactor = 1.0f
            };

            Controls.Add(Editor);

            // 事件绑定
            Editor.TextChanged += (s, e) =>
            {
                if (!_suppressModified) IsModified = true;
                ScheduleHighlight();
                RaiseStatusChanged();
            };
            Editor.SelectionChanged += (s, e) => RaiseStatusChanged();
            Editor.MouseUp += (s, e) => RaiseStatusChanged();

            // 支持拖放文件 / 图片进编辑区
            Editor.AllowDrop = true;
            Editor.DragEnter += Editor_DragEnter;
            Editor.DragDrop += Editor_DragDrop;

            // Ctrl+滚轮缩放
            Editor.MouseWheel += Editor_MouseWheel;

            // 高亮防抖：停止输入 400ms 后再重绘，避免卡顿
            _highlightTimer = new System.Windows.Forms.Timer { Interval = 400 };
            _highlightTimer.Tick += (s, e) =>
            {
                _highlightTimer.Stop();
                if (SyntaxHighlightEnabled)
                    SyntaxHighlighter.Highlight(Editor, ThemeManager.Current.EditorFore);
            };

            ApplyTheme();
            ThemeManager.ThemeChanged += ApplyTheme;
            FormClosed += (s, e) => ThemeManager.ThemeChanged -= ApplyTheme;
        }

        private void Editor_MouseWheel(object sender, MouseEventArgs e)
        {
            if (ModifierKeys == Keys.Control)
            {
                float delta = e.Delta > 0 ? 0.1f : -0.1f;
                float z = Math.Max(0.2f, Math.Min(5.0f, Editor.ZoomFactor + delta));
                Editor.ZoomFactor = z;
                RaiseStatusChanged();
                ((HandledMouseEventArgs)e).Handled = true;
            }
        }

        private void ScheduleHighlight()
        {
            if (!SyntaxHighlightEnabled) return;
            _highlightTimer.Stop();
            _highlightTimer.Start();
        }

        /// <summary>切换语法高亮开关。</summary>
        public void ToggleSyntaxHighlight(bool enabled)
        {
            SyntaxHighlightEnabled = enabled;
            if (enabled)
                SyntaxHighlighter.Highlight(Editor, ThemeManager.Current.EditorFore);
            else
                SyntaxHighlighter.Clear(Editor, ThemeManager.Current.EditorFore);
        }

        #region 主题
        private void ApplyTheme()
        {
            var t = ThemeManager.Current;
            BackColor = t.EditorBack;
            Editor.BackColor = t.EditorBack;
            // 只有在未开启高亮时，才把整体文字刷成主题前景色，
            // 否则会覆盖掉高亮的关键字颜色。
            if (!SyntaxHighlightEnabled)
            {
                int start = Editor.SelectionStart, len = Editor.SelectionLength;
                Editor.SelectAll();
                Editor.SelectionColor = t.EditorFore;
                Editor.SelectionStart = start;
                Editor.SelectionLength = len;
            }
            Editor.ForeColor = t.EditorFore;
        }
        #endregion

        #region 标题 / 状态
        private void UpdateTitle()
        {
            string name = FilePath != null ? Path.GetFileName(FilePath) : $"未命名 {_untitledCounter}";
            Text = (IsModified ? "*" : "") + name;
        }

        /// <summary>文档显示名（不含 * 号），用于窗口菜单等。</summary>
        public string DisplayName =>
            FilePath != null ? Path.GetFileName(FilePath) : Text.TrimStart('*');

        private void RaiseStatusChanged() => StatusChanged?.Invoke(this);
        #endregion

        #region 拖放
        private void Editor_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
        }

        private void Editor_DragDrop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            foreach (var file in files)
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext is ".png" or ".jpg" or ".jpeg" or ".bmp" or ".gif")
                {
                    // 图片：插入到光标处
                    try
                    {
                        using var img = Image.FromFile(file);
                        InsertImage(new Bitmap(img));
                    }
                    catch { /* 忽略无法读取的图片 */ }
                }
                else if (ext is ".rtf" or ".txt")
                {
                    // 文本文件：交给主窗口新开一个文档
                    (MdiParent as MainForm)?.OpenFile(file);
                }
            }
        }
        #endregion

        #region 图片插入
        /// <summary>将图片插入到当前光标处（通过剪贴板 + Paste，兼容 RTF）。</summary>
        public void InsertImage(Image img)
        {
            if (img == null) return;
            IDataObject backup = null;
            try { backup = Clipboard.GetDataObject(); } catch { }

            Clipboard.SetImage(img);
            Editor.Paste();

            // 尽量还原剪贴板原有内容
            try { if (backup != null) Clipboard.SetDataObject(backup, true); } catch { }
            IsModified = true;
        }
        #endregion

        #region 文件读写
        /// <summary>从磁盘加载文件，根据扩展名选择 RTF 或纯文本。</summary>
        public void LoadFile(string path)
        {
            _suppressModified = true;
            try
            {
                string ext = Path.GetExtension(path).ToLowerInvariant();
                if (ext == ".rtf")
                    Editor.LoadFile(path, RichTextBoxStreamType.RichText);
                else
                    Editor.Text = File.ReadAllText(path, DetectEncoding(path));

                FilePath = path;
                IsModified = false;
                UpdateTitle();
            }
            finally { _suppressModified = false; }

            if (SyntaxHighlightEnabled)
                SyntaxHighlighter.Highlight(Editor, ThemeManager.Current.EditorFore);
        }

        /// <summary>保存到指定路径；未指定则用当前 FilePath。</summary>
        public bool SaveFile(string path = null)
        {
            path ??= FilePath;
            if (path == null) return false;

            string ext = Path.GetExtension(path).ToLowerInvariant();
            try
            {
                if (ext == ".rtf")
                    Editor.SaveFile(path, RichTextBoxStreamType.RichText);
                else if (ext == ".html" || ext == ".htm")
                    File.WriteAllText(path, ExportHtml(), new UTF8Encoding(true));
                else
                    File.WriteAllText(path, Editor.Text, new UTF8Encoding(true));

                FilePath = path;
                IsModified = false;
                UpdateTitle();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存失败：" + ex.Message, "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        /// <summary>简易 HTML 导出：保留段落与基本换行（用于与网页 / 其它软件交换）。</summary>
        private string ExportHtml()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html><head><meta charset=\"utf-8\">");
            sb.AppendLine("<title>" + HtmlEncode(DisplayName) + "</title></head>");
            sb.AppendLine("<body style=\"font-family:'微软雅黑',sans-serif;font-size:14px;\"><pre>");
            sb.Append(HtmlEncode(Editor.Text));
            sb.AppendLine("</pre></body></html>");
            return sb.ToString();
        }

        /// <summary>最小化的 HTML 转义，避免引入 System.Web 依赖。</summary>
        private static string HtmlEncode(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Replace("&", "&amp;")
                    .Replace("<", "&lt;")
                    .Replace(">", "&gt;")
                    .Replace("\"", "&quot;");
        }

        private static Encoding DetectEncoding(string path)
        {
            // 读取 BOM 判断编码，缺省 UTF-8
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read);
            var bom = new byte[4];
            int read = fs.Read(bom, 0, 4);
            if (read >= 3 && bom[0] == 0xEF && bom[1] == 0xBB && bom[2] == 0xBF) return Encoding.UTF8;
            if (read >= 2 && bom[0] == 0xFF && bom[1] == 0xFE) return Encoding.Unicode;
            if (read >= 2 && bom[0] == 0xFE && bom[1] == 0xFF) return Encoding.BigEndianUnicode;
            return Encoding.UTF8;
        }
        #endregion

        /// <summary>关闭前若有未保存修改则提示。返回 true 表示可以关闭。</summary>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (IsModified)
            {
                var r = MessageBox.Show($"文档「{DisplayName}」尚未保存，是否保存？",
                    "提示", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
                if (r == DialogResult.Cancel) { e.Cancel = true; }
                else if (r == DialogResult.Yes)
                {
                    bool ok = (MdiParent as MainForm)?.SaveDocument(this) ?? false;
                    if (!ok) e.Cancel = true;
                }
            }
            base.OnFormClosing(e);
        }
    }
}
