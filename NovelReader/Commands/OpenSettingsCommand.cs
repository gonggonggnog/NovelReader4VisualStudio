using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using NovelReader.Views;
using System;
using System.ComponentModel.Design;
using Task = System.Threading.Tasks.Task;

namespace NovelReader.Commands
{
    /// <summary>
    /// 打开设置窗口命令
    /// </summary>
    internal sealed class OpenSettingsCommand
    {
        public const int CommandId = 0x0106;
        public static readonly Guid CommandSet = new Guid("b9793cf3-4e21-4f8a-8c5d-1a2b3c4d5e6f");
        
        private readonly AsyncPackage _package;

        private OpenSettingsCommand(AsyncPackage package, IMenuCommandService commandService)
        {
            _package = package ?? throw new ArgumentNullException(nameof(package));
            
            var menuCommandID = new CommandID(CommandSet, CommandId);
            var menuItem = new MenuCommand(Execute, menuCommandID);
            commandService.AddCommand(menuItem);
        }

        public static OpenSettingsCommand Instance { get; private set; }

        public static async Task InitializeAsync(AsyncPackage package)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);

            var commandService = await package.GetServiceAsync(typeof(IMenuCommandService)) as IMenuCommandService;
            Instance = new OpenSettingsCommand(package, commandService);
        }

        private void Execute(object sender, EventArgs e)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            // 打开工具窗口
            var window = _package.FindToolWindow(typeof(SettingsToolWindow), 0, true);
            if (window?.Frame == null)
            {
                throw new NotSupportedException("无法创建设置窗口");
            }

            var windowFrame = (IVsWindowFrame)window.Frame;
            Microsoft.VisualStudio.ErrorHandler.ThrowOnFailure(windowFrame.Show());
        }
    }
}
