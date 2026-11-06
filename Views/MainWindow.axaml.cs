using System;
using Avalonia.Controls;

namespace DuszaTake3.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Global.Window = this;
    }
}