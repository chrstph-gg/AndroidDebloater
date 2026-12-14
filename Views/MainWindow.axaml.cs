using AndroidDebloater.ViewModels;
using Avalonia.Controls;
using Avalonia.Input;

namespace AndroidDebloater.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // Keep the newest log line in view.
        LogBox.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
                LogBox.CaretIndex = LogBox.Text?.Length ?? 0;
        };
    }

    private void OnScrimPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source == sender && DataContext is MainViewModel vm)
            vm.IsHelpOpen = false;
    }
}
