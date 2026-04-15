using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace K8sDeviceFlowUI.Avalonia.Views;

public partial class MessageWindow : Window
{
    public MessageWindow()
    {
        AvaloniaXamlLoader.Load(this);
        var closeButton = this.FindControl<Button>("CloseButton")
            ?? throw new InvalidOperationException("CloseButton not found.");
        closeButton.Click += (_, __) => Close();
    }

    public MessageWindow(string title, string message) : this()
    {
        Title = title;
        var messageTextBlock = this.FindControl<TextBlock>("MessageTextBlock")
            ?? throw new InvalidOperationException("MessageTextBlock not found.");
        messageTextBlock.Text = message;
    }
}