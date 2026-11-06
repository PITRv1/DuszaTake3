using System;
using System.Buffers;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using System.Collections.Generic;


namespace DuszaTake3.Views;

public partial class EditorPage : UserControl
{

    public static List<List<string>> currentMap = [];

    public EditorPage()
    {
        InitializeComponent();
    }
}