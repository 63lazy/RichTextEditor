# 多文档富文本编辑器（Rich Text Editor）

短学期课程设计 —— 选题1：文字编辑软件设计。一款具有类似"写字板"功能的多文档（MDI）富文本编辑与处理软件。

## 技术栈

- C# 12 / .NET 9（`net9.0-windows`）
- Windows Forms（MDI 多文档界面）
- 核心控件：RichTextBox

## 主要功能

- **多文档界面（MDI）**：同时打开、编辑、管理多个文档，支持层叠 / 平铺 / 窗口列表
- **完整界面元素**：菜单栏、工具栏、状态栏（行列号、字数、路径、缩放、主题）
- **富文本编辑**：字体、字号、颜色、加粗 / 倾斜 / 下划线 / 删除线、对齐、项目符号
- **图片插入与拖放**：菜单插入图片，支持文件 / 图片拖入编辑区
- **多格式读写**：RTF（富文本）、TXT（自动识别编码）、HTML（网页导出），与其他软件交换信息
- **查找 / 替换**：区分大小写、全字匹配、正则表达式、循环查找、逐个 / 全部替换
- **语法高亮**：支持 C/C++/C#/Java/Python/JS 等语言的关键字 / 字符串 / 注释 / 数字着色（防抖优化）
- **多主题**：浅色、深色、护眼、暗夜蓝，一键全局切换
- **富文本打印**：基于 Win32 `EM_FORMATRANGE` 的分页打印（含字体 / 颜色 / 图片）
- **人性化交互**：Ctrl+滚轮缩放、命令行 / "打开方式"传参、未保存关闭提示

## 运行方式

```bash
cd RichTextEditor
dotnet run
```

或用 Visual Studio 2022 打开 `RichTextEditor.csproj`，按 F5 运行。

## 项目结构

```
RichTextEditor/
├── Program.cs                 程序入口，启动 MDI 主窗口
├── MainForm.cs                MDI 主窗口：菜单/工具栏/状态栏/命令调度
├── DocumentForm.cs            文档子窗口：编辑、读写、拖放、脏标记
├── NativeMethods.cs           Win32 互操作（冻结重绘，防闪烁）
├── Dialogs/
│   └── FindReplaceForm.cs     查找 / 替换对话框
├── Highlighting/
│   └── SyntaxHighlighter.cs   语法高亮引擎
├── Themes/
│   └── ThemeManager.cs        主题管理与广播
└── Printing/
    └── RtfPrinter.cs          富文本打印
```
