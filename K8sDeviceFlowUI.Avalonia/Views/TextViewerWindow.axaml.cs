using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace K8sDeviceFlowUI.Avalonia.Views;

public partial class TextViewerWindow : Window
{
    public TextViewerWindow()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public TextViewerWindow(string title, string content) : this()
    {
        Title = title;
        var titleTextBlock = this.FindControl<TextBlock>("TitleTextBlock")
            ?? throw new InvalidOperationException("TitleTextBlock not found.");
        var contentTextBox = this.FindControl<TextBox>("ContentTextBox")
            ?? throw new InvalidOperationException("ContentTextBox not found.");
        titleTextBlock.Text = title;
        contentTextBox.Text = content;
    }
}