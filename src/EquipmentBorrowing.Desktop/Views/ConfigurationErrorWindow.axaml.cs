using Avalonia.Controls;
using Avalonia.Interactivity;

namespace EquipmentBorrowing.Desktop.Views;

public partial class ConfigurationErrorWindow : Window
{
    public ConfigurationErrorWindow()
    {
        InitializeComponent();
    }

    private void OnExitClick(object? sender, RoutedEventArgs e) => Close();
}