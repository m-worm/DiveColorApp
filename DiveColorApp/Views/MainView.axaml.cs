using Avalonia.Controls;
using DiveColorApp.ViewModels;
using FluentAvalonia.UI.Controls;

namespace DiveColorApp.Views;

public partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        NavEditor.IconSource   = new FASymbolIconSource { Symbol = FASymbol.ImageEdit };
        NavBatch.IconSource    = new FASymbolIconSource { Symbol = FASymbol.BulletList };
        NavSettings.IconSource = new FASymbolIconSource { Symbol = FASymbol.Settings };

        NavView.SelectionChanged += OnNavSelectionChanged;
        NavView.SelectedItem = NavEditor;
        Unloaded += OnUnloaded;
    }

    private void OnUnloaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        NavView.SelectionChanged -= OnNavSelectionChanged;
        Unloaded -= OnUnloaded;
    }

    private void OnNavSelectionChanged(object? sender, FANavigationViewSelectionChangedEventArgs args)
    {
        if (DataContext is not MainViewModel vm) return;
        var tag = (args.SelectedItem as FANavigationViewItem)?.Tag?.ToString();
        vm.NavigateTo(tag);
    }
}
