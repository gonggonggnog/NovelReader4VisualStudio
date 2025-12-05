using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using System;
using System.Runtime.InteropServices;
using System.Threading;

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
            
            // 滚动到顶部 - 使用 keybd_event 模拟 Ctrl+Home
            ScrollToTop();
        }

        /// <summary>
        /// 滚动到顶部 - 模拟 Ctrl+Home
        /// </summary>
        private void ScrollToTop()
        {
            try
            {
                // 短暂延迟确保内容已渲染
                Thread.Sleep(200);
                
                // 按下 Ctrl
                keybd_event(VK_LCONTROL, 0, 0, 0);
                // 按下 Home
                keybd_event(VK_HOME, 0, 0, 0);
                //i 释放 Home
                keybd_event(VK_HOME, 0, KEYEVENTF_KEYUP, 0);
                // 释放 Ctrl
                keybd_event(VK_LCONTROL, 0, KEYEVENTF_KEYUP, 0);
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
