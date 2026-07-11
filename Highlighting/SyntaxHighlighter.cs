using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace RichTextEditor.Highlighting
{
    /// <summary>
    /// 简单的语法高亮引擎，基于正则对关键字 / 字符串 / 注释 / 数字着色。
    /// 支持 C / C++ / C# / Java / Python / JavaScript 等常见语言的通用关键字集。
    /// </summary>
    public static class SyntaxHighlighter
    {
        // 通用关键字集合（覆盖多种类 C 语言 + Python）
        private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
        {
            // C / C++ / C# / Java 常见
            "int","long","short","char","float","double","bool","boolean","void","string","String",
            "var","let","const","static","public","private","protected","internal","class","struct",
            "interface","enum","namespace","using","import","package","return","if","else","for","while",
            "do","switch","case","default","break","continue","new","delete","try","catch","finally",
            "throw","throws","this","base","super","null","true","false","virtual","override","abstract",
            "sealed","readonly","async","await","foreach","in","out","ref","params","typeof","sizeof",
            "unsigned","signed","struct","union","typedef","extern","register","volatile","goto",
            // Python 常见
            "def","elif","except","from","global","lambda","nonlocal","pass","raise","with","yield",
            "None","True","False","and","or","not","is","print","self","del","assert","finally"
        };

        // 颜色（同时兼容深浅色，取中间偏鲜艳的色值）
        private static readonly Color ColorKeyword = Color.FromArgb(86, 156, 214);   // 蓝
        private static readonly Color ColorString  = Color.FromArgb(206, 145, 120);  // 橙棕
        private static readonly Color ColorComment = Color.FromArgb(87, 166, 74);    // 绿
        private static readonly Color ColorNumber  = Color.FromArgb(181, 206, 168);  // 浅绿

        // 综合正则：一次扫描区分注释、字符串、数字、标识符
        private static readonly Regex TokenRegex = new(
            @"(?<comment>//[^\n]*|/\*.*?\*/|\#[^\n]*)" +
            @"|(?<string>""(\\.|[^""\\])*""|'(\\.|[^'\\])*'|@""(?:[^""]|"""")*"")" +
            @"|(?<number>\b\d+(\.\d+)?([eE][+-]?\d+)?\b)" +
            @"|(?<word>[A-Za-z_]\w*)",
            RegexOptions.Singleline | RegexOptions.Compiled);

        /// <summary>
        /// 对整个 RichTextBox 内容做一次高亮。会临时冻结重绘以提升性能并防止闪烁。
        /// </summary>
        public static void Highlight(RichTextBox rtb, Color defaultFore)
        {
            if (rtb == null) return;

            // 记录当前选择与滚动位置
            int savedStart = rtb.SelectionStart;
            int savedLen = rtb.SelectionLength;
            IntPtr eventMask = NativeMethods.BeginUpdate(rtb);

            try
            {
                string text = rtb.Text;

                // 先整体重置为默认前景色
                rtb.SelectAll();
                rtb.SelectionColor = defaultFore;

                foreach (Match m in TokenRegex.Matches(text))
                {
                    Color? color = null;
                    if (m.Groups["comment"].Success) color = ColorComment;
                    else if (m.Groups["string"].Success) color = ColorString;
                    else if (m.Groups["number"].Success) color = ColorNumber;
                    else if (m.Groups["word"].Success && Keywords.Contains(m.Value)) color = ColorKeyword;

                    if (color.HasValue)
                    {
                        rtb.SelectionStart = m.Index;
                        rtb.SelectionLength = m.Length;
                        rtb.SelectionColor = color.Value;
                    }
                }
            }
            finally
            {
                rtb.SelectionStart = savedStart;
                rtb.SelectionLength = savedLen;
                rtb.SelectionColor = defaultFore;
                NativeMethods.EndUpdate(rtb, eventMask);
            }
        }

        /// <summary>清除高亮，把整段文本恢复为默认前景色。</summary>
        public static void Clear(RichTextBox rtb, Color defaultFore)
        {
            if (rtb == null) return;
            int savedStart = rtb.SelectionStart;
            int savedLen = rtb.SelectionLength;
            IntPtr eventMask = NativeMethods.BeginUpdate(rtb);
            try
            {
                rtb.SelectAll();
                rtb.SelectionColor = defaultFore;
            }
            finally
            {
                rtb.SelectionStart = savedStart;
                rtb.SelectionLength = savedLen;
                NativeMethods.EndUpdate(rtb, eventMask);
            }
        }
    }
}
