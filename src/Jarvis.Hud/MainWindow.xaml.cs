using System.Windows;
using System.Windows.Input;
using Jarvis.Hud.ViewModels;

namespace Jarvis.Hud;

public partial class MainWindow
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void OnPanelMouseLeftButtonDown(object sender, MouseButtonEventArgs e) => DragMove();

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
