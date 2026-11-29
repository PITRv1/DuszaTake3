using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DuszaTake3.Views;

namespace DuszaTake3.ViewModels;

public partial class HomePageViewModel : ViewModelBase
{
    private const string LoadErrorMessageText =
        "Incorrect or corrupted file contents detected. Please select a different file!";

    // A broken file is shown in a warning popup, so the user can pick another one.
    public bool LoadFailed { get; } = Global.LoadFailed;

    public static Task ShowLoadError() => ErrorPopup.Show(Global.Window, LoadErrorMessageText);

    [RelayCommand]
    private void CreateInputFile() => MainViewModel.ChangeToCreator();

    [RelayCommand]
    private async Task SelectFile() {
        var storage = Global.Window!.StorageProvider;
        FilePickerOpenOptions options = new() {
            Title = "Choose input file",
            // Only the two supported input formats can be picked: plain text scripts and saved projects.
            FileTypeFilter = [
                new FilePickerFileType("Minescript files") {
                    Patterns = ["*.txt", "*.upm2"],
                    MimeTypes = ["text/plain"]
                }
            ]
        };
        var files = await storage.OpenFilePickerAsync(options);

        if (files.Count == 0) return;

        // Keep the log file name that was given at startup, if there was one.
        string outputPath = string.IsNullOrEmpty(Global.globalOutputPath) ? "output.txt" : Global.globalOutputPath;

        Global.LoadStartData(files[0].Path.LocalPath, outputPath);

        // A broken file keeps the user on this page, with the warning popup.
        if (!Global.HasInput) {
            await ShowLoadError();
            return;
        }

        await Dispatcher.UIThread.InvokeAsync(() => MainViewModel.ChangeToEditor());
    }
}