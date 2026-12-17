using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace FrameForge.App.Controls;

public partial class FrameTimeGraph : UserControl
{
    private static readonly Brush SmoothAreaFill = CreateAreaBrush(Color.FromRgb(52, 211, 153));
    private static readonly Brush SmoothDotBrush = CreateFrozenBrush(52, 211, 153);
    private static readonly Brush StutterDotBrush = CreateFrozenBrush(251, 191, 36);
    private static readonly Brush FreezeDotBrush = CreateFrozenBrush(248, 113, 113);

    private Point[] _lastPoints = [];
    private double[] _lastValues = [];
    private double _lastStutterThreshold = 28.0;

    public static readonly DependencyProperty FrameTimesProperty = DependencyProperty.Register(
        nameof(FrameTimes),
        typeof(IReadOnlyList<double>),
        typeof(FrameTimeGraph),
        new PropertyMetadata(null, OnDataChanged));

    public static readonly DependencyProperty ShowGuidesProperty = DependencyProperty.Register(
        nameof(ShowGuides),
        typeof(bool),
        typeof(FrameTimeGraph),
        new PropertyMetadata(true, OnDataChanged));

    public static readonly DependencyProperty ShowLabelsProperty = DependencyProperty.Register(
        nameof(ShowLabels),
        typeof(bool),
        typeof(FrameTimeGraph),
        new PropertyMetadata(true, OnDataChanged));

    public static readonly DependencyProperty CompactProperty = DependencyProperty.Register(
        nameof(Compact),
        typeof(bool),
        typeof(FrameTimeGraph),
        new PropertyMetadata(false, OnDataChanged));

    public FrameTimeGraph()
    {
        InitializeComponent();
        SizeChanged += (_, _) => Redraw();
        AreaPath.Fill = SmoothAreaFill;
    }

    public IReadOnlyList<double>? FrameTimes
    {
        get => (IReadOnlyList<double>?)GetValue(FrameTimesProperty);
        set => SetValue(FrameTimesProperty, value);
    }

    public bool ShowGuides
    {
        get => (bool)GetValue(ShowGuidesProperty);
        set => SetValue(ShowGuidesProperty, value);
    }

    public bool ShowLabels
    {
        get => (bool)GetValue(ShowLabelsProperty);
        set => SetValue(ShowLabelsProperty, value);
    }

    public bool Compact
    {
        get => (bool)GetValue(CompactProperty);
        set => SetValue(CompactProperty, value);
    }

    private static void OnDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((FrameTimeGraph)d).Redraw();

    private void Redraw()
    {
        var width = PlotRoot.ActualWidth;
        var height = PlotRoot.ActualHeight;
        if (width <= 6 || height <= 6)
        {
            return;
        }

        MarkerCanvas.Children.Clear();

        var values = FrameTimes;
        if (values is null || values.Count < 2)
        {
            var pad = Compact ? 2.0 : 4.0;
            var baselineY = Math.Max(pad, height - pad);
            var baseline = new PathFigure(new Point(0, baselineY), [new LineSegment(new Point(width, baselineY), true)], false);
            var baselineGeo = new PathGeometry([baseline]);
            baselineGeo.Freeze();
            SmoothPath.Data = baselineGeo;
            StutterPath.Data = Geometry.Empty;
            FreezePath.Data = Geometry.Empty;
            AreaPath.Data = Geometry.Empty;
            _lastPoints = [];
            _lastValues = [];
            HideHover();
            PositionGuides(width, height, 45.0);
            return;
        }

        var maxSample = values.Max();
        var maxScale = Math.Max(42.0, Math.Min(130.0, maxSample * 1.15));
        PositionGuides(width, height, maxScale);

        var avg = values.Average();
        var stutterThreshold = Math.Max(avg * 1.75, 28.0);
        const double freezeThreshold = 55.0;
        _lastStutterThreshold = stutterThreshold;

        var padY = Compact ? 2.0 : 4.0;
        var usableHeight = Math.Max(2.0, height - padY * 2.0);
        var stepX = width / Math.Max(1, values.Count - 1);

        var points = new Point[values.Count];
        for (var i = 0; i < values.Count; i++)
        {
            var x = i * stepX;
            var clamped = Math.Clamp(values[i], 0.0, maxScale);
            var y = padY + usableHeight * (1.0 - clamped / maxScale);
            points[i] = new Point(x, y);
        }

        var areaFigure = new PathFigure { StartPoint = new Point(points[0].X, height), IsClosed = true };
        for (var i = 0; i < points.Length; i++)
        {
            areaFigure.Segments.Add(new LineSegment(points[i], true));
        }

        areaFigure.Segments.Add(new LineSegment(new Point(points[^1].X, height), true));
        var areaGeo = new PathGeometry([areaFigure]);
        areaGeo.Freeze();
        AreaPath.Data = areaGeo;

        var smoothGeo = new PathGeometry();
        var stutterGeo = new PathGeometry();
        var freezeGeo = new PathGeometry();

        for (var i = 1; i < points.Length; i++)
        {
            var segmentMax = Math.Max(values[i - 1], values[i]);
            var target = segmentMax >= freezeThreshold
                ? freezeGeo
                : segmentMax >= stutterThreshold
                    ? stutterGeo
                    : smoothGeo;

            target.Figures.Add(new PathFigure(points[i - 1], [new LineSegment(points[i], true)], false));
        }

        if (!Compact)
        {
            for (var i = 0; i < values.Count; i++)
            {
                if (values[i] < stutterThreshold)
                {
                    continue;
                }

                var isPeak = (i == 0 || values[i] >= values[i - 1]) &&
                             (i == values.Count - 1 || values[i] >= values[i + 1]);
                if (!isPeak)
                {
                    continue;
                }

                var dotSize = values[i] >= freezeThreshold ? 6.0 : 5.0;
                var dot = new Ellipse
                {
                    Width = dotSize,
                    Height = dotSize,
                    Fill = values[i] >= freezeThreshold ? FreezeDotBrush : StutterDotBrush
                };
                Canvas.SetLeft(dot, Math.Clamp(points[i].X - dotSize / 2.0, 0, width - dotSize));
                Canvas.SetTop(dot, Math.Clamp(points[i].Y - dotSize / 2.0, 0, height - dotSize));
                MarkerCanvas.Children.Add(dot);
            }
        }

        smoothGeo.Freeze();
        stutterGeo.Freeze();
        freezeGeo.Freeze();

        SmoothPath.Data = smoothGeo;
        StutterPath.Data = stutterGeo;
        FreezePath.Data = freezeGeo;
        _lastPoints = points;
        _lastValues = [.. values];
    }

    private void OnPlotMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (Compact || _lastPoints.Length < 2 || _lastValues.Length != _lastPoints.Length)
        {
            HideHover();
            return;
        }

        var width = PlotRoot.ActualWidth;
        var height = PlotRoot.ActualHeight;
        if (width <= 6 || height <= 6)
        {
            return;
        }

        var pos = e.GetPosition(PlotRoot);
        var stepX = width / Math.Max(1, _lastPoints.Length - 1);
        var idx = Math.Clamp((int)Math.Round(pos.X / stepX), 0, _lastPoints.Length - 1);

        var pt = _lastPoints[idx];
        var ms = _lastValues[idx];
        var fps = ms > 0.2 ? 1000.0 / ms : 0.0;
        var state = ms >= 55.0 ? "Freeze" : ms >= _lastStutterThreshold ? "Stutter" : "Smooth";

        HoverDot.Fill = ms >= 55.0 ? FreezeDotBrush : ms >= _lastStutterThreshold ? StutterDotBrush : SmoothDotBrush;
        CrosshairLine.X1 = pt.X;
        CrosshairLine.X2 = pt.X;
        CrosshairLine.Y1 = 0;
        CrosshairLine.Y2 = height;
        CrosshairLine.Visibility = Visibility.Visible;

        Canvas.SetLeft(HoverDot, pt.X - HoverDot.Width * 0.5);
        Canvas.SetTop(HoverDot, pt.Y - HoverDot.Height * 0.5);
        HoverDot.Visibility = Visibility.Visible;

        HoverText.Text = $"{ms:0.1} ms · {fps:0} FPS · {state}";
        HoverBadge.Visibility = Visibility.Visible;
        HoverBadge.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var badgeW = HoverBadge.DesiredSize.Width;
        var badgeH = HoverBadge.DesiredSize.Height;

        var badgeX = Math.Clamp(pt.X - badgeW * 0.5, 4.0, Math.Max(4.0, width - badgeW - 4.0));
        var badgeY = pt.Y < 28.0 ? Math.Min(height - badgeH - 2.0, pt.Y + 10.0) : 2.0;
        Canvas.SetLeft(HoverBadge, badgeX);
        Canvas.SetTop(HoverBadge, badgeY);
    }

    private void OnPlotMouseLeave(object sender, System.Windows.Input.MouseEventArgs e) => HideHover();

    private void HideHover()
    {
        CrosshairLine.Visibility = Visibility.Collapsed;
        HoverDot.Visibility = Visibility.Collapsed;
        HoverBadge.Visibility = Visibility.Collapsed;
    }

    private void PositionGuides(double width, double height, double maxScale)
    {
        if (!ShowGuides)
        {
            Guide16Line.Visibility = Visibility.Collapsed;
            Guide33Line.Visibility = Visibility.Collapsed;
            Guide16Label.Visibility = Visibility.Collapsed;
            Guide33Label.Visibility = Visibility.Collapsed;
            return;
        }

        var padY = Compact ? 2.0 : 4.0;
        var usableHeight = Math.Max(2.0, height - padY * 2.0);

        var y16 = padY + usableHeight * (1.0 - Math.Clamp(16.6 / maxScale, 0.0, 1.0));
        Guide16Line.X1 = 0;
        Guide16Line.X2 = width;
        Guide16Line.Y1 = y16;
        Guide16Line.Y2 = y16;
        Guide16Line.Visibility = Visibility.Visible;

        var y33 = padY + usableHeight * (1.0 - Math.Clamp(33.3 / maxScale, 0.0, 1.0));
        Guide33Line.X1 = 0;
        Guide33Line.X2 = width;
        Guide33Line.Y1 = y33;
        Guide33Line.Y2 = y33;
        Guide33Line.Visibility = Visibility.Visible;

        if (ShowLabels && !Compact)
        {
            Guide16Label.Margin = new Thickness(0, Math.Max(0, y16 - 12), 4, 0);
            Guide33Label.Margin = new Thickness(0, Math.Max(0, y33 - 12), 4, 0);
            Guide16Label.Visibility = Visibility.Visible;
            Guide33Label.Visibility = Visibility.Visible;
        }
        else
        {
            Guide16Label.Visibility = Visibility.Collapsed;
            Guide33Label.Visibility = Visibility.Collapsed;
        }
    }

    private static Brush CreateAreaBrush(Color color)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
            GradientStops =
            [
                new GradientStop(Color.FromArgb(40, color.R, color.G, color.B), 0.0),
                new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1.0)
            ]
        };
        brush.Freeze();
        return brush;
    }

    private static Brush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}
