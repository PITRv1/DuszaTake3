using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DuszaTake3.ViewModels;

public partial class HomePageViewModel : ViewModelBase
{
    private const string LoadErrorMessageText =
        "Incorrect or corrupted file contents detected. Please select a different file!";

    // Shown under the select button when the chosen file could not be read.
    [ObservableProperty]
    public partial string LoadErrorMessage { get; set; } = "";

    public HomePageViewModel() {
        // A file given on the command line may already have failed before the window was built.
        if (Global.LoadFailed) LoadErrorMessage = LoadErrorMessageText;
    }

    [RelayCommand]
    private void CreateInputFile() => MainViewModel.ChangeToCreator();

    [RelayCommand]
    private async Task SelectFile() {
        LoadErrorMessage = "";                 // a new selection clears the previous message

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

        // A broken file keeps the user on this page, with the message under the select button.
        if (!Global.HasInput) {
            LoadErrorMessage = LoadErrorMessageText;
            return;
        }

        await Dispatcher.UIThread.InvokeAsync(() => MainViewModel.ChangeToEditor());
    }
}