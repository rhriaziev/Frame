using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using FrameForge.App.ViewModels;
using FrameForge.Core.Telemetry;

namespace FrameForge.App.Views;

public partial class HudOverlayWindow : Window
{
    private const double EdgeMargin = 14.0;

    private HudAnchor _currentAnchor = HudAnchor.TopLeft;
    private bool _isResizing;
    private Point _resizeStartScreenPoint;
    private double _resizeStartScale = 1.0;
    private double _resizeBaseWidth = 100.0;
    private double _resizeBaseHeight = 40.0;

    public HudOverlayWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => SnapToAnchor();
        SizeChanged += (_, _) =>
        {
            if (_currentAnchor != HudAnchor.Free)
            {
                SnapToAnchor();
            }
        };
    }

    public bool IsApplyingAnchor { get; private set; }

    public void ApplyAnchor(HudAnchor anchor)
    {
        _currentAnchor = anchor;
        if (IsLoaded && anchor != HudAnchor.Free)
        {
            SnapToAnchor();
        }
    }

    private void SnapToAnchor()
    {
        if (_currentAnchor == HudAnchor.Free)
        {
            return;
        }

        var workArea = SystemParameters.WorkArea;
        var width = ActualWidth > 0 ? ActualWidth : DesiredSize.Width;
        var height = ActualHeight > 0 ? ActualHeight : DesiredSize.Height;

        var (targetLeft, targetTop) = _currentAnchor switch
        {
            HudAnchor.TopLeft => (workArea.Left + EdgeMargin, workArea.Top + EdgeMargin),
            HudAnchor.TopCenter => (workArea.Left + (workArea.Width - width) / 2.0, workArea.Top + EdgeMargin),
            HudAnchor.TopRight => (workArea.Right - width - EdgeMargin, workArea.Top + EdgeMargin),
            HudAnchor.BottomLeft => (workArea.Left + EdgeMargin, workArea.Bottom - height - EdgeMargin),
            HudAnchor.BottomCenter => (workArea.Left + (workArea.Width - width) / 2.0, workArea.Bottom - height - EdgeMargin),
            HudAnchor.BottomRight => (workArea.Right - width - EdgeMargin, workArea.Bottom - height - EdgeMargin),
            _ => (Left, Top)
        };

        targetLeft = Math.Round(targetLeft);
        targetTop = Math.Round(targetTop);

        if (Math.Abs(Left - targetLeft) <= 0.5 && Math.Abs(Top - targetTop) <= 0.5)
        {
            return;
        }

        IsApplyingAnchor = true;
        try
        {
            Left = targetLeft;
            Top = targetTop;
        }
        finally
        {
            IsApplyingAnchor = false;
        }
    }

    private void OnDragWindow(object sender, MouseButtonEventArgs e)
    {
        if (_isResizing || DataContext is TelemetryViewModel { IsHudPinned: true })
        {
            return;
        }

        if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void OnHudMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (DataContext is TelemetryViewModel { IsHudClickThrough: false } vm)
        {
            vm.AdjustHudScale(e.Delta > 0 ? 0.05 : -0.05);
            e.Handled = true;
        }
    }

    private void OnResizeGripMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left || DataContext is not TelemetryViewModel { IsHudPinned: false, IsHudClickThrough: false } vm)
        {
            return;
        }

        e.Handled = true;
        _isResizing = true;
        _resizeStartScreenPoint = PointToScreen(e.GetPosition(this));
        _resizeStartScale = vm.HudScale;
        _resizeBaseWidth = Math.Max(60.0, ActualWidth / Math.Max(0.5, _resizeStartScale));
        _resizeBaseHeight = Math.Max(24.0, ActualHeight / Math.Max(0.5, _resizeStartScale));

        if (sender is UIElement element)
        {
            element.CaptureMouse();
        }
    }

    private void OnResizeGripMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isResizing || DataContext is not TelemetryViewModel vm)
        {
            return;
        }

        var currentScreenPoint = PointToScreen(e.GetPosition(this));
        var dpi = VisualTreeHelper.GetDpi(this);
        var deltaX = (currentScreenPoint.X - _resizeStartScreenPoint.X) / Math.Max(0.5, dpi.DpiScaleX);
        var deltaY = (currentScreenPoint.Y - _resizeStartScreenPoint.Y) / Math.Max(0.5, dpi.DpiScaleY);
        var denominator = Math.Max(1.0, _resizeBaseWidth * _resizeBaseWidth + _resizeBaseHeight * _resizeBaseHeight);
        var projectedDelta = (deltaX * _resizeBaseWidth + deltaY * _resizeBaseHeight) / denominator;

        vm.HudScale = Math.Round(Math.Clamp(_resizeStartScale + projectedDelta, 0.75, 2.0), 2);
    }

    private void OnResizeGripMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isResizing)
        {
            return;
        }

        _isResizing = false;
        e.Handled = true;
        if (sender is UIElement element && element.IsMouseCaptured)
        {
            element.ReleaseMouseCapture();
        }
    }

    private void OnResizeGripLostCapture(object sender, MouseEventArgs e) => _isResizing = false;
}