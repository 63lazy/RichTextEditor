using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using RichTextEditor.Dialogs;
using RichTextEditor.Themes;

namespace RichTextEditor
{
    /// <summary>
    /// MDI 主窗口。承载菜单栏、工具栏、状态栏，并统一调度所有文档命令。
    /// </summary>
    public class MainForm : Form
    {
        private MenuStrip _menu;
        private ToolStrip _toolbar;
        private StatusStrip _statusBar;

        private ToolStripStatusLabel _lblPosition;   // 行:列
        private ToolStripStatusLabel _lblCount;      // 字符 / 行数
        private ToolStripStatusLabel _lblZoom;       // 缩放
        private ToolStripStatusLabel _lblTheme;      // 当前主题
        private ToolStripStatusLabel _lblSpring;     // 弹性填充

        private ToolStripComboBox _cboFont;
        private ToolStripComboBox _cboSize;

        private FindReplaceForm _findForm;

        /// <summary>命令行传入、待启动后打开的文件。</summary>
        [System.ComponentModel.DesignerSerializationVisibility(
            System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        [System.ComponentModel.Browsable(false)]
        public string[] PendingFilesToOpen { get; set; }

        public MainForm()
        {
            Text = "多文档富文本编辑器 — 短学期课程设计";
            Width = 1100;
            Height = 720;
            StartPosition = FormStartPosition.CenterScreen;
            IsMdiContainer = true;
            AllowDrop = true;

            BuildMenu();
            BuildToolbar();
            BuildStatusBar();

            // 菜单/工具栏/状态栏加入顺序影响停靠，MenuStrip 需最后 Dock 以置顶
            Controls.Add(_toolbar);
            Controls.Add(_statusBar);
            Controls.Add(_menu);
            MainMenuStrip = _menu;

            DragEnter += MainForm_DragEnter;
            DragDrop += MainForm_DragDrop;
            MdiChildActivate += (s, e) => { UpdateStatus(); SyncToolbarState(); };
            Load += MainForm_Load;

            ThemeManager.ThemeChanged += ApplyTheme;
            ApplyTheme();
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            if (PendingFilesToOpen != null && PendingFilesToOpen.Length > 0)
            {
                foreach (var f in PendingFilesToOpen)
                    if (File.Exists(f)) OpenFile(f);
            }
            else
            {
                NewDocument(); // 启动即新建一个空文档
            }
        }

        #region 活动文档
        private DocumentForm ActiveDoc => ActiveMdiChild as DocumentForm;
        private RichTextBox ActiveEditor => ActiveDoc?.Editor;
        #endregion

        #region 构建菜单
        private void BuildMenu()
        {
            _menu = new MenuStrip { Dock = DockStyle.Top };

            // ---- 文件 ----
            var mFile = new ToolStripMenuItem("文件(&F)");
            mFile.DropDownItems.Add(MI("新建(&N)", Keys.Control | Keys.N, (s, e) => NewDocument()));
            mFile.DropDownItems.Add(MI("打开(&O)...", Keys.Control | Keys.O, (s, e) => OpenFileDialog()));
            mFile.DropDownItems.Add(new ToolStripSeparator());
            mFile.DropDownItems.Add(MI("保存(&S)", Keys.Control | Keys.S, (s, e) => { if (ActiveDoc != null) SaveDocument(ActiveDoc); }));
            mFile.DropDownItems.Add(MI("另存为(&A)...", Keys.Control | Keys.Shift | Keys.S, (s, e) => { if (ActiveDoc != null) SaveDocumentAs(ActiveDoc); }));
            mFile.DropDownItems.Add(new ToolStripSeparator());
            mFile.DropDownItems.Add(MI("打印(&P)...", Keys.Control | Keys.P, (s, e) => PrintDocument()));
            mFile.DropDownItems.Add(new ToolStripSeparator());
            mFile.DropDownItems.Add(MI("退出(&X)", Keys.Alt | Keys.F4, (s, e) => Close()));

            // ---- 编辑 ----
            var mEdit = new ToolStripMenuItem("编辑(&E)");
            mEdit.DropDownItems.Add(MI("撤销(&U)", Keys.Control | Keys.Z, (s, e) => ActiveEditor?.Undo()));
            mEdit.DropDownItems.Add(MI("重做(&R)", Keys.Control | Keys.Y, (s, e) => ActiveEditor?.Redo()));
            mEdit.DropDownItems.Add(new ToolStripSeparator());
            mEdit.DropDownItems.Add(MI("剪切(&T)", Keys.Control | Keys.X, (s, e) => ActiveEditor?.Cut()));
            mEdit.DropDownItems.Add(MI("复制(&C)", Keys.Control | Keys.C, (s, e) => ActiveEditor?.Copy()));
            mEdit.DropDownItems.Add(MI("粘贴(&P)", Keys.Control | Keys.V, (s, e) => ActiveEditor?.Paste()));
            mEdit.DropDownItems.Add(new ToolStripSeparator());
            mEdit.DropDownItems.Add(MI("全选(&A)", Keys.Control | Keys.A, (s, e) => ActiveEditor?.SelectAll()));
            mEdit.DropDownItems.Add(new ToolStripSeparator());
            mEdit.DropDownItems.Add(MI("查找 / 替换(&F)...", Keys.Control | Keys.F, (s, e) => ShowFindReplace()));

            // ---- 格式 ----
            var mFormat = new ToolStripMenuItem("格式(&O)");
            mFormat.DropDownItems.Add(MI("字体(&F)...", Keys.None, (s, e) => ChooseFont()));
            mFormat.DropDownItems.Add(MI("字体颜色(&C)...", Keys.None, (s, e) => ChooseColor()));
            mFormat.DropDownItems.Add(new ToolStripSeparator());
            mFormat.DropDownItems.Add(MI("加粗(&B)", Keys.Control | Keys.B, (s, e) => ToggleStyle(FontStyle.Bold)));
            mFormat.DropDownItems.Add(MI("倾斜(&I)", Keys.Control | Keys.I, (s, e) => ToggleStyle(FontStyle.Italic)));
            mFormat.DropDownItems.Add(MI("下划线(&U)", Keys.Control | Keys.U, (s, e) => ToggleStyle(FontStyle.Underline)));
            mFormat.DropDownItems.Add(MI("删除线(&K)", Keys.None, (s, e) => ToggleStyle(FontStyle.Strikeout)));
            mFormat.DropDownItems.Add(new ToolStripSeparator());
            mFormat.DropDownItems.Add(MI("左对齐(&L)", Keys.Control | Keys.L, (s, e) => SetAlign(HorizontalAlignment.Left)));
            mFormat.DropDownItems.Add(MI("居中(&E)", Keys.Control | Keys.E, (s, e) => SetAlign(HorizontalAlignment.Center)));
            mFormat.DropDownItems.Add(MI("右对齐(&R)", Keys.Control | Keys.R, (s, e) => SetAlign(HorizontalAlignment.Right)));
            mFormat.DropDownItems.Add(new ToolStripSeparator());
            mFormat.DropDownItems.Add(MI("项目符号(&B)", Keys.None, (s, e) => ToggleBullet()));

            // ---- 插入 ----
            var mInsert = new ToolStripMenuItem("插入(&I)");
            mInsert.DropDownItems.Add(MI("图片(&P)...", Keys.None, (s, e) => InsertImageDialog()));
            mInsert.DropDownItems.Add(MI("日期和时间(&D)", Keys.F5, (s, e) => InsertDateTime()));

            // ---- 视图 ----
            var mView = new ToolStripMenuItem("视图(&V)");
            var miToolbar = new ToolStripMenuItem("工具栏", null, (s, e) =>
            {
                _toolbar.Visible = !_toolbar.Visible;
                ((ToolStripMenuItem)s).Checked = _toolbar.Visible;
            }) { Checked = true, CheckOnClick = true };
            var miStatus = new ToolStripMenuItem("状态栏", null, (s, e) =>
            {
                _statusBar.Visible = !_statusBar.Visible;
                ((ToolStripMenuItem)s).Checked = _statusBar.Visible;
            }) { Checked = true, CheckOnClick = true };
            var miHighlight = new ToolStripMenuItem("语法高亮", null, (s, e) =>
            {
                var mi = (ToolStripMenuItem)s;
                mi.Checked = !mi.Checked;
                ActiveDoc?.ToggleSyntaxHighlight(mi.Checked);
            }) { CheckOnClick = false };
            _miHighlight = miHighlight;

            var miTheme = new ToolStripMenuItem("主题");
            foreach (var t in ThemeManager.All)
            {
                var item = new ToolStripMenuItem(t.Name) { Tag = t, Checked = t == ThemeManager.Current };
                item.Click += (s, e) =>
                {
                    ThemeManager.Apply((Theme)((ToolStripMenuItem)s).Tag);
                    foreach (ToolStripMenuItem mi in miTheme.DropDownItems)
                        mi.Checked = mi == s;
                };
                miTheme.DropDownItems.Add(item);
            }
            mView.DropDownItems.Add(miToolbar);
            mView.DropDownItems.Add(miStatus);
            mView.DropDownItems.Add(new ToolStripSeparator());
            mView.DropDownItems.Add(miHighlight);
            mView.DropDownItems.Add(miTheme);
            mView.DropDownItems.Add(new ToolStripSeparator());
            mView.DropDownItems.Add(MI("放大", Keys.Control | Keys.Oemplus, (s, e) => Zoom(0.1f)));
            mView.DropDownItems.Add(MI("缩小", Keys.Control | Keys.OemMinus, (s, e) => Zoom(-0.1f)));
            mView.DropDownItems.Add(MI("重置缩放", Keys.Control | Keys.D0, (s, e) => { if (ActiveEditor != null) { ActiveEditor.ZoomFactor = 1f; UpdateStatus(); } }));

            // ---- 窗口 ----
            var mWindow = new ToolStripMenuItem("窗口(&W)");
            mWindow.DropDownItems.Add(MI("层叠", Keys.None, (s, e) => LayoutMdi(MdiLayout.Cascade)));
            mWindow.DropDownItems.Add(MI("水平平铺", Keys.None, (s, e) => LayoutMdi(MdiLayout.TileHorizontal)));
            mWindow.DropDownItems.Add(MI("垂直平铺", Keys.None, (s, e) => LayoutMdi(MdiLayout.TileVertical)));
            mWindow.DropDownItems.Add(MI("排列图标", Keys.None, (s, e) => LayoutMdi(MdiLayout.ArrangeIcons)));
            mWindow.DropDownItems.Add(new ToolStripSeparator());
            mWindow.DropDownItems.Add(MI("全部关闭", Keys.None, (s, e) => CloseAllDocuments()));
            _menu.MdiWindowListItem = mWindow;  // 自动列出所有子窗口

            // ---- 帮助 ----
            var mHelp = new ToolStripMenuItem("帮助(&H)");
            mHelp.DropDownItems.Add(MI("关于(&A)...", Keys.None, (s, e) => ShowAbout()));

            _menu.Items.AddRange(new ToolStripItem[]
            {
                mFile, mEdit, mFormat, mInsert, mView, mWindow, mHelp
            });
        }

        private ToolStripMenuItem _miHighlight;

        /// <summary>快速构建带快捷键的菜单项。</summary>
        private ToolStripMenuItem MI(string text, Keys shortcut, EventHandler handler)
        {
            var item = new ToolStripMenuItem(text, null, handler);
            if (shortcut != Keys.None) item.ShortcutKeys = shortcut;
            return item;
        }
        #endregion

        #region 构建工具栏
        private void BuildToolbar()
        {
            _toolbar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };

            _toolbar.Items.Add(TB("新建", "新建文档 (Ctrl+N)", (s, e) => NewDocument()));
            _toolbar.Items.Add(TB("打开", "打开文件 (Ctrl+O)", (s, e) => OpenFileDialog()));
            _toolbar.Items.Add(TB("保存", "保存 (Ctrl+S)", (s, e) => { if (ActiveDoc != null) SaveDocument(ActiveDoc); }));
            _toolbar.Items.Add(new ToolStripSeparator());
            _toolbar.Items.Add(TB("剪切", "剪切 (Ctrl+X)", (s, e) => ActiveEditor?.Cut()));
            _toolbar.Items.Add(TB("复制", "复制 (Ctrl+C)", (s, e) => ActiveEditor?.Copy()));
            _toolbar.Items.Add(TB("粘贴", "粘贴 (Ctrl+V)", (s, e) => ActiveEditor?.Paste()));
            _toolbar.Items.Add(new ToolStripSeparator());
            _toolbar.Items.Add(TB("撤销", "撤销 (Ctrl+Z)", (s, e) => ActiveEditor?.Undo()));
            _toolbar.Items.Add(TB("重做", "重做 (Ctrl+Y)", (s, e) => ActiveEditor?.Redo()));
            _toolbar.Items.Add(new ToolStripSeparator());

            // 字体名 / 字号
            _cboFont = new ToolStripComboBox { Width = 130, ToolTipText = "字体" };
            foreach (var ff in FontFamily.Families.Select(f => f.Name)) _cboFont.Items.Add(ff);
            _cboFont.SelectedIndexChanged += (s, e) => ApplyFontName(_cboFont.Text);
            _cboFont.KeyPress += (s, e) => { if (e.KeyChar == (char)Keys.Enter) { ApplyFontName(_cboFont.Text); e.Handled = true; } };
            _toolbar.Items.Add(_cboFont);

            _cboSize = new ToolStripComboBox { Width = 55, ToolTipText = "字号" };
            foreach (var sz in new[] { 8, 9, 10, 11, 12, 14, 16, 18, 20, 24, 28, 36, 48, 72 })
                _cboSize.Items.Add(sz);
            _cboSize.SelectedIndexChanged += (s, e) => ApplyFontSize(_cboSize.Text);
            _cboSize.KeyPress += (s, e) => { if (e.KeyChar == (char)Keys.Enter) { ApplyFontSize(_cboSize.Text); e.Handled = true; } };
            _toolbar.Items.Add(_cboSize);
            _toolbar.Items.Add(new ToolStripSeparator());

            _btnBold = TBCheck("B", "加粗 (Ctrl+B)", (s, e) => ToggleStyle(FontStyle.Bold));
            _btnBold.Font = new Font(_toolbar.Font, FontStyle.Bold);
            _btnItalic = TBCheck("I", "倾斜 (Ctrl+I)", (s, e) => ToggleStyle(FontStyle.Italic));
            _btnItalic.Font = new Font(_toolbar.Font, FontStyle.Italic);
            _btnUnderline = TBCheck("U", "下划线 (Ctrl+U)", (s, e) => ToggleStyle(FontStyle.Underline));
            _btnUnderline.Font = new Font(_toolbar.Font, FontStyle.Underline);
            _toolbar.Items.Add(_btnBold);
            _toolbar.Items.Add(_btnItalic);
            _toolbar.Items.Add(_btnUnderline);
            _toolbar.Items.Add(TB("颜色", "字体颜色", (s, e) => ChooseColor()));
            _toolbar.Items.Add(new ToolStripSeparator());

            _toolbar.Items.Add(TB("左", "左对齐 (Ctrl+L)", (s, e) => SetAlign(HorizontalAlignment.Left)));
            _toolbar.Items.Add(TB("中", "居中 (Ctrl+E)", (s, e) => SetAlign(HorizontalAlignment.Center)));
            _toolbar.Items.Add(TB("右", "右对齐 (Ctrl+R)", (s, e) => SetAlign(HorizontalAlignment.Right)));
            _toolbar.Items.Add(TB("•", "项目符号", (s, e) => ToggleBullet()));
            _toolbar.Items.Add(new ToolStripSeparator());
            _toolbar.Items.Add(TB("图片", "插入图片", (s, e) => InsertImageDialog()));
            _toolbar.Items.Add(TB("查找", "查找/替换 (Ctrl+F)", (s, e) => ShowFindReplace()));
        }

        private ToolStripButton _btnBold, _btnItalic, _btnUnderline;

        private ToolStripButton TB(string text, string tip, EventHandler handler)
        {
            return new ToolStripButton(text)
            {
                ToolTipText = tip,
                DisplayStyle = ToolStripItemDisplayStyle.Text,
                AutoSize = true
            }.Also(b => b.Click += handler);
        }

        private ToolStripButton TBCheck(string text, string tip, EventHandler handler)
        {
            var b = new ToolStripButton(text)
            {
                ToolTipText = tip,
                DisplayStyle = ToolStripItemDisplayStyle.Text,
                CheckOnClick = false,
                AutoSize = true
            };
            b.Click += handler;
            return b;
        }
        #endregion

        #region 构建状态栏
        private void BuildStatusBar()
        {
            _statusBar = new StatusStrip { Dock = DockStyle.Bottom };
            _lblPosition = new ToolStripStatusLabel("行 1, 列 1");
            _lblCount = new ToolStripStatusLabel("字符: 0");
            _lblSpring = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
            _lblZoom = new ToolStripStatusLabel("缩放: 100%");
            _lblTheme = new ToolStripStatusLabel("主题: " + ThemeManager.Current.Name);

            _statusBar.Items.AddRange(new ToolStripItem[]
            {
                _lblPosition,
                new ToolStripStatusLabel("|"),
                _lblCount,
                _lblSpring,
                _lblZoom,
                new ToolStripStatusLabel("|"),
                _lblTheme
            });
        }

        private void UpdateStatus()
        {
            var doc = ActiveDoc;
            if (doc == null)
            {
                _lblPosition.Text = "行 -, 列 -";
                _lblCount.Text = "字符: 0";
                _lblZoom.Text = "缩放: 100%";
                _lblSpring.Text = "";
                return;
            }
            var rtb = doc.Editor;
            int idx = rtb.SelectionStart;
            int line = rtb.GetLineFromCharIndex(idx);
            int col = idx - rtb.GetFirstCharIndexFromLine(line);
            _lblPosition.Text = $"行 {line + 1}, 列 {col + 1}";

            int chars = rtb.TextLength;
            int selLen = rtb.SelectionLength;
            int lines = rtb.Lines.Length == 0 ? 1 : rtb.Lines.Length;
            _lblCount.Text = selLen > 0
                ? $"字符: {chars}（已选 {selLen}）  行: {lines}"
                : $"字符: {chars}  行: {lines}";

            _lblZoom.Text = $"缩放: {(int)(rtb.ZoomFactor * 100)}%";
            _lblSpring.Text = doc.FilePath ?? "未保存";
            _lblTheme.Text = "主题: " + ThemeManager.Current.Name;
        }

        /// <summary>根据当前选区同步工具栏 B/I/U 与字体框的选中态。</summary>
        private void SyncToolbarState()
        {
            var rtb = ActiveEditor;
            bool has = rtb != null;
            _btnBold.Enabled = _btnItalic.Enabled = _btnUnderline.Enabled = has;
            if (!has) return;

            var f = rtb.SelectionFont;
            if (f != null)
            {
                _btnBold.Checked = f.Bold;
                _btnItalic.Checked = f.Italic;
                _btnUnderline.Checked = f.Underline;
                _cboFont.Text = f.FontFamily.Name;
                _cboSize.Text = ((int)f.Size).ToString();
            }
            // 同步语法高亮菜单勾选
            if (_miHighlight != null && ActiveDoc != null)
                _miHighlight.Checked = ActiveDoc.SyntaxHighlightEnabled;
        }
        #endregion

        #region 文档命令
        public DocumentForm NewDocument()
        {
            var doc = new DocumentForm { MdiParent = this };
            doc.StatusChanged += _ => { UpdateStatus(); SyncToolbarState(); };
            doc.Show();
            doc.WindowState = FormWindowState.Maximized;
            return doc;
        }

        private void OpenFileDialog()
        {
            using var ofd = new OpenFileDialog
            {
                Filter = "所有支持的文件|*.rtf;*.txt;*.cs;*.java;*.py;*.js;*.cpp;*.c;*.h;*.html|" +
                         "富文本 (*.rtf)|*.rtf|文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*",
                Multiselect = true
            };
            if (ofd.ShowDialog() == DialogResult.OK)
                foreach (var f in ofd.FileNames) OpenFile(f);
        }

        /// <summary>打开一个文件；若已打开则激活对应窗口。</summary>
        public void OpenFile(string path)
        {
            if (!File.Exists(path)) return;

            // 已打开则直接激活
            foreach (var f in MdiChildren.OfType<DocumentForm>())
            {
                if (string.Equals(f.FilePath, path, StringComparison.OrdinalIgnoreCase))
                {
                    f.Activate();
                    return;
                }
            }

            var doc = NewDocument();
            try
            {
                doc.LoadFile(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show("打开失败：" + ex.Message, "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                doc.Close();
            }
        }

        public bool SaveDocument(DocumentForm doc)
        {
            if (doc == null) return false;
            if (doc.FilePath == null) return SaveDocumentAs(doc);
            return doc.SaveFile();
        }

        public bool SaveDocumentAs(DocumentForm doc)
        {
            if (doc == null) return false;
            using var sfd = new SaveFileDialog
            {
                Filter = "富文本 (*.rtf)|*.rtf|文本文件 (*.txt)|*.txt|网页 (*.html)|*.html",
                FileName = doc.DisplayName
            };
            if (sfd.ShowDialog() == DialogResult.OK)
                return doc.SaveFile(sfd.FileName);
            return false;
        }

        private void CloseAllDocuments()
        {
            foreach (var f in MdiChildren.ToList()) f.Close();
        }
        #endregion

        #region 格式命令
        private void ToggleStyle(FontStyle style)
        {
            var rtb = ActiveEditor;
            if (rtb == null) return;
            var f = rtb.SelectionFont;
            if (f == null)
            {
                // 选区跨多种字体时，以编辑器默认字体为基准套用
                f = rtb.Font;
            }
            var newStyle = f.Style ^ style;
            rtb.SelectionFont = new Font(f, newStyle);
            SyncToolbarState();
        }

        private void SetAlign(HorizontalAlignment align)
        {
            if (ActiveEditor != null) ActiveEditor.SelectionAlignment = align;
        }

        private void ToggleBullet()
        {
            if (ActiveEditor != null) ActiveEditor.SelectionBullet = !ActiveEditor.SelectionBullet;
        }

        private void ChooseFont()
        {
            var rtb = ActiveEditor;
            if (rtb == null) return;
            using var dlg = new FontDialog { Font = rtb.SelectionFont ?? rtb.Font, ShowColor = true };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                rtb.SelectionFont = dlg.Font;
                rtb.SelectionColor = dlg.Color;
                SyncToolbarState();
            }
        }

        private void ChooseColor()
        {
            var rtb = ActiveEditor;
            if (rtb == null) return;
            using var dlg = new ColorDialog { Color = rtb.SelectionColor };
            if (dlg.ShowDialog() == DialogResult.OK)
                rtb.SelectionColor = dlg.Color;
        }

        private void ApplyFontName(string name)
        {
            var rtb = ActiveEditor;
            if (rtb == null || string.IsNullOrWhiteSpace(name)) return;
            var baseFont = rtb.SelectionFont ?? rtb.Font;
            try { rtb.SelectionFont = new Font(name, baseFont.Size, baseFont.Style); }
            catch { }
            rtb.Focus();
        }

        private void ApplyFontSize(string sizeText)
        {
            var rtb = ActiveEditor;
            if (rtb == null) return;
            if (!float.TryParse(sizeText, out float size) || size <= 0) return;
            var baseFont = rtb.SelectionFont ?? rtb.Font;
            try { rtb.SelectionFont = new Font(baseFont.FontFamily, size, baseFont.Style); }
            catch { }
            rtb.Focus();
        }

        private void Zoom(float delta)
        {
            var rtb = ActiveEditor;
            if (rtb == null) return;
            rtb.ZoomFactor = Math.Max(0.2f, Math.Min(5.0f, rtb.ZoomFactor + delta));
            UpdateStatus();
        }
        #endregion

        #region 插入命令
        private void InsertImageDialog()
        {
            if (ActiveDoc == null) return;
            using var ofd = new OpenFileDialog
            {
                Filter = "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有文件|*.*"
            };
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    using var img = Image.FromFile(ofd.FileName);
                    ActiveDoc.InsertImage(new Bitmap(img));
                }
                catch (Exception ex)
                {
                    MessageBox.Show("插入图片失败：" + ex.Message, "错误",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void InsertDateTime()
        {
            if (ActiveEditor == null) return;
            ActiveEditor.SelectedText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }
        #endregion

        #region 查找 / 替换
        private void ShowFindReplace()
        {
            if (ActiveEditor == null) return;
            if (_findForm == null || _findForm.IsDisposed)
            {
                _findForm = new FindReplaceForm(this);
                _findForm.Owner = this;
            }
            _findForm.Show();
            _findForm.BringToFront();
        }

        /// <summary>供查找窗口调用：返回当前活动编辑器。</summary>
        public RichTextBox GetActiveEditor() => ActiveEditor;
        #endregion

        #region 打印
        private void PrintDocument()
        {
            var rtb = ActiveEditor;
            if (rtb == null) return;
            using var pd = new PrintDialog();
            var printer = new RtfPrinter(rtb);
            pd.Document = printer.Document;
            if (pd.ShowDialog() == DialogResult.OK)
            {
                try { printer.Document.Print(); }
                catch (Exception ex)
                {
                    MessageBox.Show("打印失败：" + ex.Message, "错误",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        #endregion

        #region 主题
        private void ApplyTheme()
        {
            var t = ThemeManager.Current;
            BackColor = t.WindowBack;

            _menu.BackColor = t.ChromeBack;
            _menu.ForeColor = t.ChromeFore;
            foreach (ToolStripItem it in _menu.Items) ColorMenu(it, t);

            _toolbar.BackColor = t.ChromeBack;
            _toolbar.ForeColor = t.ChromeFore;
            foreach (ToolStripItem it in _toolbar.Items)
            {
                it.BackColor = t.ChromeBack;
                it.ForeColor = t.ChromeFore;
            }

            _statusBar.BackColor = t.ChromeBack;
            _statusBar.ForeColor = t.ChromeFore;

            // MDI 客户区背景
            foreach (Control c in Controls)
                if (c is MdiClient mdi) mdi.BackColor = t.WindowBack;

            UpdateStatus();
        }

        private void ColorMenu(ToolStripItem item, Theme t)
        {
            item.BackColor = t.ChromeBack;
            item.ForeColor = t.ChromeFore;
            if (item is ToolStripMenuItem mi)
                foreach (ToolStripItem sub in mi.DropDownItems)
                    ColorMenu(sub, t);
        }
        #endregion

        #region 关于
        private void ShowAbout()
        {
            MessageBox.Show(
                "多文档富文本编辑器\n\n" +
                "短学期课程设计 —— 题目1：文字编辑软件设计\n" +
                "技术栈：C# / .NET 9 / WinForms (MDI)\n\n" +
                "功能：多文档界面、菜单/工具栏/状态栏、富文本编辑、\n" +
                "图片插入与拖放、RTF/TXT/HTML 读写、查找替换、\n" +
                "语法高亮、深色模式与多主题、打印。\n",
                "关于", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        #endregion

        #region 主窗口拖放
        private void MainForm_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
        }

        private void MainForm_DragDrop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            foreach (var f in files) OpenFile(f);
        }
        #endregion
    }

    /// <summary>小工具：链式初始化扩展。</summary>
    internal static class ObjectExtensions
    {
        public static T Also<T>(this T obj, Action<T> action)
        {
            action(obj);
            return obj;
        }
    }
}
