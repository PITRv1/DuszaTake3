using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DuszaTake3.ViewModels;

public partial class HomePageViewModel : ViewModelBase
{
    [RelayCommand]
    private async Task SelectFile()
    {
        var storage = Global.Window!.StorageProvider;
        FilePickerOpenOptions options = new(){ Title = "Choose input file" };
        var files = await storage.OpenFilePickerAsync(options);

        if (files.Count == 0) return;
        
        Global.LoadStartData(files[0].Path.LocalPath, "output_001.txt"); // TODO: Not my proudest moment
        await Dispatcher.UIThread.InvokeAsync(() => MainViewModel.ChangeToEditor());
    }
}
