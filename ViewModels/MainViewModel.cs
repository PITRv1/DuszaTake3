using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DuszaTake3.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial UserControl CurrentPage { get; set; } = new();
}
