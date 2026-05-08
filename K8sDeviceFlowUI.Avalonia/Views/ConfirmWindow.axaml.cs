using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace K8sDeviceFlowUI.Avalonia.Views;

public partial class ConfirmWindow : Window
{
    public ConfirmWindow()
    {
        AvaloniaXamlLoader.Load(this);
        var yesButton = this.FindControl<Button>("YesButton")
            ?? throw new InvalidOperationException("YesButton not found.");
        var noButton = this.FindControl<Button>("NoButton")
            ?? throw new InvalidOperationException("NoButton not found.");

        yesButton.Click += (_, _) => Close(true);
        noButton.Click += (_, _) => Close(false);
    }

    public ConfirmWindow(string title, string message) : this()
    {
        Title = title;
        var messageTextBlock = this.FindControl<TextBlock>("MessageTextBlock")
            ?? throw new InvalidOperationException("MessageTextBlock not found.");
        messageTextBlock.Text = message;
    }
}
