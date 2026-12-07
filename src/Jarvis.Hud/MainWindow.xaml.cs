using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using Jarvis.Hud.ViewModels;

namespace Jarvis.Hud;

public partial class MainWindow
{
    public static readonly DependencyProperty IsCompactProperty = DependencyProperty.Register(
        nameof(IsCompact), typeof(bool), typeof(MainWindow), new PropertyMetadata(false));

    private const double ScreenMargin = 16;

    private static readonly Size CompactSize = new(150, 150);
    private static readonly Size ExpandedSize = new(420, 640);

    private readonly MainViewModel viewModel;
    private Point? compactPosition;
    private Point? expandedPosition;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        DataContext = viewModel;
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        Closed += (_, _) => viewModel.PropertyChanged -= OnViewModelPropertyChanged;

        ShowCompact();
    }

    public bool IsCompact
    {
        get => (bool)GetValue(IsCompactProperty);
        private set => SetValue(IsCompactProperty, value);
    }

    private void ShowCompact()
    {
        if (!IsCompact && IsLoaded)
            expandedPosition = new Point(Left, Top);

        IsCompact = true;
        Place(CompactSize, compactPosition ?? BottomRightOfWorkArea(CompactSize));
    }

    private void ShowExpanded()
    {
        if (IsCompact && IsLoaded)
            compactPosition = new Point(Left, Top);

        IsCompact = false;
        Place(ExpandedSize, expandedPosition ?? CenterOfWorkArea(ExpandedSize));
    }

    private void ToggleSize()
    {
        if (IsCompact)
            ShowExpanded();
        else
            ShowCompact();
    }

    private void Place(Size size, Point position)
    {
        Width = size.Width;
        Height = size.Height;
        Left = position.X;
        Top = position.Y;
    }

    private static Point BottomRightOfWorkArea(Size size)
    {
        var area = SystemParameters.WorkArea;
        return new Point(area.Right - size.Width - ScreenMargin, area.Bottom - size.Height - ScreenMargin);
    }

    private static Point CenterOfWorkArea(Size size)
    {
        var area = SystemParameters.WorkArea;
        return new Point(area.Left + (area.Width - size.Width) / 2, area.Top + (area.Height - size.Height) / 2);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.HasError) && viewModel.HasError)
            ShowExpanded();
    }

    private void OnPanelMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
            ToggleSize();
        else
            DragMove();
    }

    private void OnToggleSizeClick(object sender, RoutedEventArgs e) => ToggleSize();

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
