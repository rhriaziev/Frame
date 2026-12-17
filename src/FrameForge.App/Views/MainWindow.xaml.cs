using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using FrameForge.App.Services;
using FrameForge.App.ViewModels;

namespace FrameForge.App.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        SourceInitialized += OnSourceInitialized;
        StateChanged += OnWindowStateChanged;
        viewModel.ActiveViewChanged += PlayStageTransition;
    }

    private void OnSourceInitialized(object? sender, EventArgs e) =>
        WindowAppearance.ApplyDarkTitleBar(this);

    private void OnWindowStateChanged(object? sender, EventArgs e) =>
        RootFrame.Padding = WindowState == WindowState.Maximized
            ? new Thickness(7)
            : new Thickness(0);

    private void OnMinimizeClick(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void OnMaximizeRestoreClick(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;

    private void OnCloseClick(object sender, RoutedEventArgs e) =>
        Close();

    private void PlayStageTransition()
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var fade = new DoubleAnimation(0.86, 1.0, TimeSpan.FromMilliseconds(130)) { EasingFunction = ease };
        Timeline.SetDesiredFrameRate(fade, 120);
        ViewStage.BeginAnimation(OpacityProperty, fade);
    }

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
        {
            return;
        }

        if (e.Key == Key.Escape && vm.IsDiffPreviewOpen)
        {
            vm.ToggleDiffPreviewCommand.Execute(null);
            e.Handled = true;
            return;
        }

        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.D1:
                    vm.ShowGamesTabCommand.Execute(null);
                    e.Handled = true;
                    break;
                case Key.D2:
                    vm.ShowLiveTuneTabCommand.Execute(null);
                    e.Handled = true;
                    break;
                case Key.D3:
                    vm.ShowTelemetryTabCommand.Execute(null);
                    e.Handled = true;
                    break;
                case Key.D4:
                    vm.ShowRigTabCommand.Execute(null);
                    e.Handled = true;
                    break;
            }
        }
        else if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.H)
        {
            vm.Telemetry.ToggleHudCommand.Execute(null);
            e.Handled = true;
        }
    }
}
