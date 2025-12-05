using Microsoft.VisualStudio.Shell;
using NovelReader.Services;
using System;
using System.ComponentModel.Design;
using Task = System.Threading.Tasks.Task;

namespace NovelReader.Commands
{
    /// <summary>
    /// 老板键命令 - 紧急清空显示假编译日志
    /// </summary>
    internal sealed class BossKeyCommand
    {
        public const int CommandId = 0x0102;
        public static readonly Guid CommandSet = new Guid("b9793cf3-4e21-4f8a-8c5d-1a2b3c4d5e6f");
        
        private readonly AsyncPackage _package;

        private BossKeyCommand(AsyncPackage package, IMenuCommandService commandService)
        {
            _package = package ?? throw new ArgumentNullException(nameof(package));
            
            if (commandService == null)
                throw new ArgumentNullException(nameof(commandService));

            var menuCommandID = new CommandID(CommandSet, CommandId);
            var menuItem = new MenuCommand(Execute, menuCommandID);
            commandService.AddCommand(menuItem);
        }

        public static BossKeyCommand Instance { get; private set; }

        public static async Task InitializeAsync(AsyncPackage package)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);

            var commandService = await package.GetServiceAsync(typeof(IMenuCommandService)) as IMenuCommandService;
            Instance = new BossKeyCommand(package, commandService);
        }

        private void Execute(object sender, EventArgs e)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            // 立即显示假的编译成功日志
            OutputWindowService.Instance.PrintFakeBuildLog();
        }
    }
}
