using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using DiveColorApp.ViewModels;
using DiveColorApp.ViewModels.Base;
using DiveColorApp.Views;

namespace DiveColorApp;

public class ViewLocator : IDataTemplate
{
    private static readonly Dictionary<Type, Func<Control>> _views = new()
    {
        { typeof(EditorViewModel),   () => new EditorView() },
        { typeof(BatchViewModel),    () => new BatchView() },
        { typeof(SettingsViewModel), () => new SettingsView() },
    };

    public Control? Build(object? param)
    {
        if (param is null) return null;
        if (_views.TryGetValue(param.GetType(), out var factory))
            return factory();
        return new TextBlock { Text = "View not found: " + param.GetType().FullName };
    }

    public bool Match(object? data) => data is PageViewModelBase;
}
