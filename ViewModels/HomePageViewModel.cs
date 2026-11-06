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
        FilePickerOpenOptions options = new(){ Title = "Bemeneti fájl kiválasztása" };
        var files = await storage.OpenFilePickerAsync(options);

        if (files.Count == 0) return;
        
        Global.LoadInputMapData(files[0].Path.LocalPath);
        await Dispatcher.UIThread.InvokeAsync(() => MainViewModel.ChangeToEditor());
    }
}
