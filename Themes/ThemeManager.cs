using System;
using System.Collections.Generic;
using System.Drawing;

namespace RichTextEditor.Themes
{
    /// <summary>
    /// 单个主题的配色方案。
    /// </summary>
    public class Theme
    {
        public string Name { get; set; }              // 显示名称
        public Color WindowBack { get; set; }         // 主窗口 / MDI 背景
        public Color EditorBack { get; set; }         // 编辑区背景
        public Color EditorFore { get; set; }         // 编辑区文字
        public Color ChromeBack { get; set; }         // 菜单 / 工具栏 / 状态栏背景
        public Color ChromeFore { get; set; }         // 菜单 / 工具栏文字
        public Color Accent { get; set; }             // 强调色（选中、进度等）
        public bool IsDark { get; set; }              // 是否深色（用于同步选择高亮色等）
    }

    /// <summary>
    /// 主题管理器：内置多套主题，负责主题切换与全局广播。
    /// </summary>
    public static class ThemeManager
    {
        private static readonly List<Theme> _themes = new()
        {
            new Theme
            {
                Name = "浅色 (Light)",
                WindowBack = Color.FromArgb(240, 240, 240),
                EditorBack = Color.White,
                EditorFore = Color.Black,
                ChromeBack = Color.FromArgb(245, 245, 245),
                ChromeFore = Color.FromArgb(30, 30, 30),
                Accent     = Color.FromArgb(0, 120, 215),
                IsDark = false
            },
            new Theme
            {
                Name = "深色 (Dark)",
                WindowBack = Color.FromArgb(37, 37, 38),
                EditorBack = Color.FromArgb(30, 30, 30),
                EditorFore = Color.FromArgb(220, 220, 220),
                ChromeBack = Color.FromArgb(45, 45, 48),
                ChromeFore = Color.FromArgb(220, 220, 220),
                Accent     = Color.FromArgb(0, 122, 204),
                IsDark = true
            },
            new Theme
            {
                Name = "护眼 (Sepia)",
                WindowBack = Color.FromArgb(230, 220, 200),
                EditorBack = Color.FromArgb(247, 240, 224),
                EditorFore = Color.FromArgb(70, 55, 40),
                ChromeBack = Color.FromArgb(226, 214, 190),
                ChromeFore = Color.FromArgb(70, 55, 40),
                Accent     = Color.FromArgb(150, 110, 60),
                IsDark = false
            },
            new Theme
            {
                Name = "暗夜蓝 (Nord)",
                WindowBack = Color.FromArgb(46, 52, 64),
                EditorBack = Color.FromArgb(59, 66, 82),
                EditorFore = Color.FromArgb(216, 222, 233),
                ChromeBack = Color.FromArgb(46, 52, 64),
                ChromeFore = Color.FromArgb(216, 222, 233),
                Accent     = Color.FromArgb(136, 192, 208),
                IsDark = true
            }
        };

        /// <summary>当前生效的主题。</summary>
        public static Theme Current { get; private set; } = _themes[0];

        /// <summary>所有可用主题（供菜单构建）。</summary>
        public static IReadOnlyList<Theme> All => _themes;

        /// <summary>主题变化事件，各窗口订阅后自行刷新外观。</summary>
        public static event Action ThemeChanged;

        public static void Apply(string name)
        {
            var theme = _themes.Find(t => t.Name == name);
            if (theme == null) return;
            Current = theme;
            ThemeChanged?.Invoke();
        }

        public static void Apply(Theme theme)
        {
            if (theme == null) return;
            Current = theme;
            ThemeChanged?.Invoke();
        }
    }
}
