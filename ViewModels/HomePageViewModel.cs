using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;

namespace DuszaTake3.ViewModels;

public partial class HomePageViewModel : ViewModelBase
{
    [RelayCommand]
    private async Task SelectFile() {
        var storage = Global.Window!.StorageProvider;
        FilePickerOpenOptions options = new() { Title = "Choose input file" };
        var files = await storage.OpenFilePickerAsync(options);

        if (files.Count == 0) return;

        // Keep the log file name that was given at startup, if there was one.
        string outputPath = string.IsNullOrEmpty(Global.globalOutputPath) ? "output.txt" : Global.globalOutputPath;

        Global.LoadStartData(files[0].Path.LocalPath, outputPath);
        if (!Global.HasInput) return;

        await Dispatcher.UIThread.InvokeAsync(() => MainViewModel.ChangeToEditor());
    }
}