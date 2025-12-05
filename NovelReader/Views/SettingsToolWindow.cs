using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using System;
using System.Runtime.InteropServices;

namespace NovelReader.Views
{
    /// <summary>
    /// 小说阅读器设置工具窗口
    /// </summary>
    [Guid("e8c7b5f2-9d3a-4b1c-8e6f-2a4d8c9b1e3f")]
    public class SettingsToolWindow : ToolWindowPane
    {
        public SettingsToolWindow() : base(null)
        {
            this.Caption = "小说阅读器 - 设置";
            this.Content = new SettingsControl();
        }

        public override void OnToolWindowCreated()
        {
            base.OnToolWindowCreated();
            
            // 设置窗口初始大小
            SetWindowSize(620, 480);
        }

        private void SetWindowSize(int width, int height)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            if (this.Frame is IVsWindowFrame frame)
            {
                // 获取当前位置
                VSSETFRAMEPOS[] pos = new VSSETFRAMEPOS[1];
                Guid guid = Guid.Empty;
                int x, y, cx, cy;
                frame.GetFramePos(pos, out guid, out x, out y, out cx, out cy);
                
                // 设置新大小
                frame.SetFramePos(VSSETFRAMEPOS.SFP_fSize, Guid.Empty, x, y, width, height);
            }
        }
    }
}
