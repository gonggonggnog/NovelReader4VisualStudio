using Microsoft.VisualStudio.Shell;
using NovelReader.Services;
using System;
using System.ComponentModel.Design;
using Task = System.Threading.Tasks.Task;

namespace NovelReader.Commands
{
    /// <summary>
    /// 下一章命令
    /// </summary>
    internal sealed class NextChapterCommand
    {
        public const int CommandId = 0x0100;
        public static readonly Guid CommandSet = new Guid("b9793cf3-4e21-4f8a-8c5d-1a2b3c4d5e6f");
        
        private readonly AsyncPackage _package;

        private NextChapterCommand(AsyncPackage package, IMenuCommandService commandService)
        {
            _package = package ?? throw new ArgumentNullException(nameof(package));
            
            if (commandService == null)
                throw new ArgumentNullException(nameof(commandService));

            var menuCommandID = new CommandID(CommandSet, CommandId);
            var menuItem = new MenuCommand(Execute, menuCommandID);
            commandService.AddCommand(menuItem);
        }

        public static NextChapterCommand Instance { get; private set; }

        public static async Task InitializeAsync(AsyncPackage package)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);

            var commandService = await package.GetServiceAsync(typeof(IMenuCommandService)) as IMenuCommandService;
            Instance = new NextChapterCommand(package, commandService);
        }

        private void Execute(object sender, EventArgs e)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            
            _ = ExecuteAsync();
        }

        private async Task ExecuteAsync()
        {
            var sessionManager = ReadingSessionManager.Instance;
            
            if (!sessionManager.IsLoaded)
            {
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                OutputWindowService.Instance.ClearAndPrint("请先打开小说文件 (Tools -> NovelReader -> 打开小说...)");
                return;
            }

            await sessionManager.MoveToNextAsync();
            
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            var content = await sessionManager.GetDisplayContentAsync();
            OutputWindowService.Instance.ClearAndPrint(content);
        }
    }
}
