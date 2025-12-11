using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using System;
using System.Runtime.InteropServices;

namespace NovelReader.Services
{
    /// <summary>
    /// 输出窗口服务
    /// </summary>
    public class OutputWindowService
    {
        private static OutputWindowService _instance;
        private static readonly object _lock = new object();
        
        private AsyncPackage _package;
        private IVsOutputWindowPane _pane;
        private Guid _paneGuid = new Guid("A9B8C7D6-E5F4-1234-5678-9ABCDEF01234");
        private DTE2 _dte;

        // Win32 API
        [DllImport("user32.dll", EntryPoint = "keybd_event")]
        public static extern void keybd_event(
            byte bVk,
            byte bScan,
            int dwFlags,
            int dwExtraInfo
            );

        private const byte VK_LCONTROL = 0xA2; // 162
        private const byte VK_HOME = 0x24;     // 36
        private const byte VK_DOWN = 0x28;     // 40 - Down Arrow
        private const int KEYEVENTF_KEYUP = 0x0002;

        public static OutputWindowService Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new OutputWindowService();
                        }
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// 初始化服务
        /// </summary>
        public void Initialize(AsyncPackage package)
        {
            _package = package;
            ThreadHelper.ThrowIfNotOnUIThread();
            _dte = Package.GetGlobalService(typeof(DTE)) as DTE2;
        }

        /// <summary>
        /// 获取或创建输出窗口面板
        /// </summary>
        private IVsOutputWindowPane GetPane()
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            if (_pane == null)
            {
                var outputWindow = Package.GetGlobalService(typeof(SVsOutputWindow)) as IVsOutputWindow;
                if (outputWindow == null) return null;

                // 尝试获取已存在的面板
                if (outputWindow.GetPane(ref _paneGuid, out _pane) != VSConstants.S_OK || _pane == null)
                {
                    // 创建新面板
                    outputWindow.CreatePane(ref _paneGuid, "Build", 1, 1);
                    outputWindow.GetPane(ref _paneGuid, out _pane);
                }
            }

            return _pane;
        }

        /// <summary>
        /// 获取输出窗口字体大小（像素）
        /// </summary>
        /// <returns>字体行高（像素），获取失败时返回默认值16</returns>
        public int GetOutputWindowFontSize()
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            const int defaultFontSize = 16;
            
            try
            {
                // 从 VS 字体和颜色设置中获取输出窗口字体大小
                var fontColorStorage = Package.GetGlobalService(typeof(SVsFontAndColorStorage)) as IVsFontAndColorStorage;
                if (fontColorStorage == null) return defaultFontSize;
                
                // 输出窗口的字体类别 GUID
                // {9973EFDF-317D-431C-8BC1-5E88CBFD4F7F} = Output Window
                Guid outputWindowCategory = new Guid("{9973EFDF-317D-431C-8BC1-5E88CBFD4F7F}");
                
                int hr = fontColorStorage.OpenCategory(ref outputWindowCategory, (uint)(__FCSTORAGEFLAGS.FCSF_READONLY | __FCSTORAGEFLAGS.FCSF_LOADDEFAULTS));
                if (hr != VSConstants.S_OK)
                {
                    // 尝试使用 "All Text Tool Windows" 类别
                    outputWindowCategory = new Guid("{A7EE6BEE-D440-4C39-956B-A508D74ADFB6}");
                    hr = fontColorStorage.OpenCategory(ref outputWindowCategory, (uint)(__FCSTORAGEFLAGS.FCSF_READONLY | __FCSTORAGEFLAGS.FCSF_LOADDEFAULTS));
                    if (hr != VSConstants.S_OK) return defaultFontSize;
                }
                
                try
                {
                    var fontInfo = new FontInfo[1];
                    hr = fontColorStorage.GetFont(null, fontInfo);
                    if (hr == VSConstants.S_OK && fontInfo[0].wPointSize > 0)
                    {
                        // 将点数转换为像素 (近似: points * 1.33)
                        // 加上行间距，大约是点数的 1.5-2 倍
                        int lineHeight = (int)(fontInfo[0].wPointSize * 1.2);
                        return Math.Max(10, lineHeight);
                    }
                }
                finally
                {
                    fontColorStorage.CloseCategory();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GetOutputWindowFontSize failed: {ex.Message}");
            }
            
            return defaultFontSize;
        }

        /// <summary>
        /// 获取输出窗口可见行数
        /// </summary>
        /// <returns>可见行数，获取失败时返回默认值30</returns>
        public int GetVisibleLineCount()
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            const int defaultLines = 30;
            
            try
            {
                if (_dte == null) return defaultLines;
                
                // 获取输出窗口
                var outputWindow = _dte.ToolWindows.OutputWindow;
                if (outputWindow == null) return defaultLines;
                
                // 获取输出窗口的 Window 对象
                var window = outputWindow.Parent;
                if (window == null) return defaultLines;
                
                // 获取窗口高度（像素）
                int windowHeight = window.Height;
                
                // 动态获取字体行高
                int lineHeight = GetOutputWindowFontSize();
                
                // 考虑到窗口边框、标题栏、工具栏等，实际可用高度约为总高度的 80%
                // 并且需要减去标题行（约5行）
                const int headerFooterLines = 6; // 章节标题和底部提示占用的行数
                
                int visibleLines = (int)(windowHeight * 0.80 / lineHeight) - headerFooterLines;
                
                // 确保返回合理的值 (最少6行，最多100行)
                return Math.Max(6, Math.Min(100, visibleLines));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GetVisibleLineCount failed: {ex.Message}");
                return defaultLines;
            }
        }

        /// <summary>
        /// 清空并写入文本
        /// </summary>
        public void ClearAndPrint(string text)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            var pane = GetPane();
            if (pane == null) return;

            pane.Clear();
            pane.Activate();
            pane.OutputStringThreadSafe(text);
            
            // 从设置中获取滚动偏移行数
            int scrollOffset = 9; // 默认值
            try
            {
                var package = NovelReaderPackage.Instance;
                if (package?.Options != null)
                {
                    scrollOffset = package.Options.ScrollOffsetLines;
                }
            }
            catch { }
            
            // 滚动到顶部，然后向下滚动指定行数
            ScrollToTopThenDown(scrollOffset);
        }

        /// <summary>
        /// 滚动到顶部，然后向下滚动指定行数
        /// </summary>
        /// <param name="linesToScrollDown">向下滚动的行数</param>
        private void ScrollToTopThenDown(int linesToScrollDown)
        {
            try
            {
                // 短暂延迟确保内容已渲染
                System.Threading.Thread.Sleep(200);
                
                // 按下 Ctrl+Home 滚动到顶部
                keybd_event(VK_LCONTROL, 0, 0, 0);
                keybd_event(VK_HOME, 0, 0, 0);
                keybd_event(VK_HOME, 0, KEYEVENTF_KEYUP, 0);
                keybd_event(VK_LCONTROL, 0, KEYEVENTF_KEYUP, 0);
                
                // 短暂延迟
                System.Threading.Thread.Sleep(50);
                
                // 向下滚动指定行数
                for (int i = 0; i < linesToScrollDown; i++)
                {
                    keybd_event(VK_DOWN, 0, 0, 0);
                    keybd_event(VK_DOWN, 0, KEYEVENTF_KEYUP, 0);
                    System.Threading.Thread.Sleep(10);
                }
            }
            catch
            {
                // 忽略
            }
        }

        /// <summary>
        /// 追加文本
        /// </summary>
        public void Print(string text)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            var pane = GetPane();
            pane?.OutputStringThreadSafe(text);
        }

        /// <summary>
        /// 激活并显示输出窗口
        /// </summary>
        public void Activate()
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            var pane = GetPane();
            pane?.Activate();
        }

        /// <summary>
        /// 清空输出窗口
        /// </summary>
        public void Clear()
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            var pane = GetPane();
            pane?.Clear();
        }

        /// <summary>
        /// 隐藏输出窗口
        /// </summary>
        public void Hide()
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            var pane = GetPane();
            pane?.Hide();
        }

        /// <summary>
        /// 打印伪装的编译成功日志 (老板键功能)
        /// </summary>
        public void PrintFakeBuildLog()
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            var pane = GetPane();
            if (pane == null) return;

            pane.Clear();
            
            var now = DateTime.Now;
            var output = $@"Build started at {now:HH:mm}...
1>------ Build started: Project: MyApplication, Configuration: Debug Any CPU ------
1>  MyApplication -> D:\Projects\MyApplication\bin\Debug\MyApplication.dll
========== Build: 1 succeeded, 0 failed, 0 up-to-date, 0 skipped ==========
========== Build completed at {now:HH:mm} and took {new Random().Next(2, 8)}.{new Random().Next(100, 999)} seconds ==========
";
            pane.OutputStringThreadSafe(output);
            pane.Activate();
        }
    }
}
