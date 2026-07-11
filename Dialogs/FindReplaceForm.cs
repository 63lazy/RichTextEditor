using System;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using RichTextEditor.Themes;

namespace RichTextEditor.Dialogs
{
    /// <summary>
    /// 查找 / 替换对话框。支持区分大小写、全字匹配、正则表达式、
    /// 循环查找、逐个替换与全部替换，并高亮命中项。
    /// </summary>
    public class FindReplaceForm : Form
    {
        private readonly MainForm _owner;

        private TextBox _txtFind;
        private TextBox _txtReplace;
        private CheckBox _chkCase;
        private CheckBox _chkWhole;
        private CheckBox _chkRegex;
        private Label _lblInfo;

        public FindReplaceForm(MainForm owner)
        {
            _owner = owner;
            BuildUi();
            ThemeManager.ThemeChanged += ApplyTheme;
            FormClosed += (s, e) => ThemeManager.ThemeChanged -= ApplyTheme;
            ApplyTheme();
        }

        private void BuildUi()
        {
            Text = "查找 / 替换";
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            StartPosition = FormStartPosition.CenterParent;
            Width = 420;
            Height = 230;
            ShowInTaskbar = false;
            MaximizeBox = false;
            MinimizeBox = false;

            var lblFind = new Label { Text = "查找：", Left = 12, Top = 18, Width = 50, AutoSize = false };
            _txtFind = new TextBox { Left = 66, Top = 15, Width = 240 };

            var lblRep = new Label { Text = "替换为：", Left = 12, Top = 52, Width = 55, AutoSize = false };
            _txtReplace = new TextBox { Left = 66, Top = 49, Width = 240 };

            _chkCase = new CheckBox { Text = "区分大小写", Left = 66, Top = 82, Width = 100 };
            _chkWhole = new CheckBox { Text = "全字匹配", Left = 176, Top = 82, Width = 90 };
            _chkRegex = new CheckBox { Text = "正则表达式", Left = 276, Top = 82, Width = 110 };

            var btnFind = new Button { Text = "查找下一个", Left = 312, Top = 13, Width = 90 };
            var btnReplace = new Button { Text = "替换", Left = 312, Top = 47, Width = 90 };
            var btnReplaceAll = new Button { Text = "全部替换", Left = 312, Top = 79, Width = 90 };

            btnFind.Click += (s, e) => FindNext();
            btnReplace.Click += (s, e) => ReplaceOne();
            btnReplaceAll.Click += (s, e) => ReplaceAll();

            _lblInfo = new Label { Left = 12, Top = 120, Width = 390, Height = 40, AutoSize = false };

            AcceptButton = btnFind;

            Controls.AddRange(new Control[]
            {
                lblFind, _txtFind, lblRep, _txtReplace,
                _chkCase, _chkWhole, _chkRegex,
                btnFind, btnReplace, btnReplaceAll, _lblInfo
            });
        }

        private RichTextBox Editor => _owner.GetActiveEditor();

        /// <summary>在正文中查找下一个匹配，找到则选中并滚动到该处。</summary>
        private bool FindNext()
        {
            var rtb = Editor;
            if (rtb == null) { Info("没有活动文档"); return false; }
            string pattern = _txtFind.Text;
            if (pattern.Length == 0) { Info("请输入查找内容"); return false; }

            int start = rtb.SelectionStart + rtb.SelectionLength;
            var match = FindFrom(rtb.Text, pattern, start);
            if (match == null && start > 0)   // 循环回到开头
                match = FindFrom(rtb.Text, pattern, 0);

            if (match != null)
            {
                rtb.Select(match.Value.index, match.Value.length);
                rtb.ScrollToCaret();
                rtb.Focus();
                Info($"已定位到第 {match.Value.index + 1} 个字符处");
                return true;
            }
            Info("未找到匹配项");
            return false;
        }

        private (int index, int length)? FindFrom(string text, string pattern, int from)
        {
            if (from > text.Length) from = 0;
            if (_chkRegex.Checked)
            {
                try
                {
                    var opt = _chkCase.Checked ? RegexOptions.None : RegexOptions.IgnoreCase;
                    var m = Regex.Match(text.Substring(from), pattern, opt);
                    if (m.Success) return (from + m.Index, m.Length);
                }
                catch (ArgumentException ex) { Info("正则错误：" + ex.Message); }
                return null;
            }
            else
            {
                var cmp = _chkCase.Checked ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
                int idx = from;
                while (idx <= text.Length - pattern.Length)
                {
                    int found = text.IndexOf(pattern, idx, cmp);
                    if (found < 0) return null;
                    if (!_chkWhole.Checked || IsWholeWord(text, found, pattern.Length))
                        return (found, pattern.Length);
                    idx = found + 1;
                }
                return null;
            }
        }

        private static bool IsWholeWord(string text, int index, int length)
        {
            bool leftOk = index == 0 || !char.IsLetterOrDigit(text[index - 1]);
            int right = index + length;
            bool rightOk = right >= text.Length || !char.IsLetterOrDigit(text[right]);
            return leftOk && rightOk;
        }

        private void ReplaceOne()
        {
            var rtb = Editor;
            if (rtb == null) return;
            // 若当前选中的正是匹配项，则替换之
            if (rtb.SelectionLength > 0 && SelectionMatches(rtb))
            {
                rtb.SelectedText = BuildReplacement(rtb.SelectedText);
            }
            FindNext();
        }

        private bool SelectionMatches(RichTextBox rtb)
        {
            string sel = rtb.SelectedText;
            string pat = _txtFind.Text;
            if (_chkRegex.Checked)
            {
                try
                {
                    var opt = _chkCase.Checked ? RegexOptions.None : RegexOptions.IgnoreCase;
                    return Regex.IsMatch(sel, "^(?:" + pat + ")$", opt);
                }
                catch { return false; }
            }
            var cmp = _chkCase.Checked ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            return string.Equals(sel, pat, cmp);
        }

        private string BuildReplacement(string matched)
        {
            if (_chkRegex.Checked)
            {
                try
                {
                    var opt = _chkCase.Checked ? RegexOptions.None : RegexOptions.IgnoreCase;
                    return Regex.Replace(matched, _txtFind.Text, _txtReplace.Text, opt);
                }
                catch { return _txtReplace.Text; }
            }
            return _txtReplace.Text;
        }

        private void ReplaceAll()
        {
            var rtb = Editor;
            if (rtb == null) { Info("没有活动文档"); return; }
            string pattern = _txtFind.Text;
            if (pattern.Length == 0) { Info("请输入查找内容"); return; }

            int count = 0;
            if (_chkRegex.Checked)
            {
                try
                {
                    var opt = _chkCase.Checked ? RegexOptions.None : RegexOptions.IgnoreCase;
                    var regex = new Regex(pattern, opt);
                    count = regex.Matches(rtb.Text).Count;
                    if (count > 0) rtb.Text = regex.Replace(rtb.Text, _txtReplace.Text);
                }
                catch (ArgumentException ex) { Info("正则错误：" + ex.Message); return; }
            }
            else
            {
                // 逐个查找以支持“全字匹配”
                int idx = 0;
                var cmp = _chkCase.Checked ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
                string text = rtb.Text;
                var sb = new System.Text.StringBuilder();
                int last = 0;
                while (idx <= text.Length - pattern.Length)
                {
                    int found = text.IndexOf(pattern, idx, cmp);
                    if (found < 0) break;
                    if (!_chkWhole.Checked || IsWholeWord(text, found, pattern.Length))
                    {
                        sb.Append(text, last, found - last);
                        sb.Append(_txtReplace.Text);
                        last = found + pattern.Length;
                        idx = last;
                        count++;
                    }
                    else idx = found + 1;
                }
                if (count > 0)
                {
                    sb.Append(text, last, text.Length - last);
                    rtb.Text = sb.ToString();
                }
            }
            Info($"共替换 {count} 处");
        }

        private void Info(string msg) => _lblInfo.Text = msg;

        private void ApplyTheme()
        {
            var t = ThemeManager.Current;
            BackColor = t.ChromeBack;
            ForeColor = t.ChromeFore;
            foreach (Control c in Controls)
            {
                if (c is TextBox tb) { tb.BackColor = t.EditorBack; tb.ForeColor = t.EditorFore; }
                else { c.BackColor = t.ChromeBack; c.ForeColor = t.ChromeFore; }
            }
        }
    }
}
