using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using K8sDeviceFlowUI.Services;

namespace K8sDeviceFlowUI.Avalonia.Views;

public partial class TextViewerWindow : Window
{
    private readonly LogCopyService? _logCopyService;
    private string _content = string.Empty;

    public TextViewerWindow()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public TextViewerWindow(string title, string content, LogCopyService logCopyService) : this()
    {
        _logCopyService = logCopyService;
        _content = content;
        Title = title;
        var titleTextBlock = this.FindControl<TextBlock>("TitleTextBlock")
            ?? throw new InvalidOperationException("TitleTextBlock not found.");
        var contentTextBox = this.FindControl<TextBox>("ContentTextBox")
            ?? throw new InvalidOperationException("ContentTextBox not found.");
        titleTextBlock.Text = title;
        contentTextBox.Text = content;
    }

    private void OnCopyClick(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        _logCopyService?.Copy(_content);
    }
}