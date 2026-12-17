using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FrameForge.App.Controls;

public partial class SparklineChart : UserControl
{
    public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(
        nameof(Values),
        typeof(IReadOnlyList<double>),
        typeof(SparklineChart),
        new PropertyMetadata(null, OnVisualDataChanged));

    public static readonly DependencyProperty MinValueProperty = DependencyProperty.Register(
        nameof(MinValue),
        typeof(double),
        typeof(SparklineChart),
        new PropertyMetadata(0.0, OnVisualDataChanged));

    public static readonly DependencyProperty MaxValueProperty = DependencyProperty.Register(
        nameof(MaxValue),
        typeof(double),
        typeof(SparklineChart),
        new PropertyMetadata(100.0, OnVisualDataChanged));

    public static readonly DependencyProperty AutoScaleProperty = DependencyProperty.Register(
        nameof(AutoScale),
        typeof(bool),
        typeof(SparklineChart),
        new PropertyMetadata(false, OnVisualDataChanged));

    public static readonly DependencyProperty StrokeBrushProperty = DependencyProperty.Register(
        nameof(StrokeBrush),
        typeof(Brush),
        typeof(SparklineChart),
        new PropertyMetadata(new SolidColorBrush(Color.FromRgb(250, 250, 250)), OnBrushChanged));

    public static readonly DependencyProperty AreaBrushProperty = DependencyProperty.Register(
        nameof(AreaBrush),
        typeof(Brush),
        typeof(SparklineChart),
        new PropertyMetadata(null, OnBrushChanged));

    public static readonly DependencyProperty UnitSuffixProperty = DependencyProperty.Register(
        nameof(UnitSuffix),
        typeof(string),
        typeof(SparklineChart),
        new PropertyMetadata(string.Empty));

    private Point[] _lastPoints = [];
    private double[] _lastValues = [];

    public SparklineChart()
    {
        InitializeComponent();
        SizeChanged += (_, _) => Redraw();
        ApplyBrushes();
    }

    public IReadOnlyList<double>? Values
    {
        get => (IReadOnlyList<double>?)GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    public double MinValue
    {
        get => (double)GetValue(MinValueProperty);
        set => SetValue(MinValueProperty, value);
    }

    public double MaxValue
    {
        get => (double)GetValue(MaxValueProperty);
        set => SetValue(MaxValueProperty, value);
    }

    public bool AutoScale
    {
        get => (bool)GetValue(AutoScaleProperty);
        set => SetValue(AutoScaleProperty, value);
    }

    public Brush StrokeBrush
    {
        get => (Brush)GetValue(StrokeBrushProperty);
        set => SetValue(StrokeBrushProperty, value);
    }

    public Brush? AreaBrush
    {
        get => (Brush?)GetValue(AreaBrushProperty);
        set => SetValue(AreaBrushProperty, value);
    }

    public string UnitSuffix
    {
        get => (string)GetValue(UnitSuffixProperty);
        set => SetValue(UnitSuffixProperty, value);
    }

    private static void OnVisualDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((SparklineChart)d).Redraw();

    private static void OnBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chart = (SparklineChart)d;
        chart.ApplyBrushes();
        chart.Redraw();
    }

    private void ApplyBrushes()
    {
        CurvePath.Stroke = StrokeBrush;
        EndDot.Fill = StrokeBrush;

        if (AreaBrush is not null)
        {
            AreaPath.Fill = AreaBrush;
            return;
        }

        var baseColor = StrokeBrush is SolidColorBrush scb
            ? scb.Color
            : Color.FromRgb(250, 250, 250);

        var fill = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
            GradientStops =
            [
                new GradientStop(Color.FromArgb(46, baseColor.R, baseColor.G, baseColor.B), 0.0),
                new GradientStop(Color.FromArgb(0, baseColor.R, baseColor.G, baseColor.B), 1.0)
            ]
        };
        fill.Freeze();
        AreaPath.Fill = fill;
    }

    private void Redraw()
    {
        var width = PlotRoot.ActualWidth;
        var height = PlotRoot.ActualHeight;
        if (width <= 4 || height <= 4)
        {
            return;
        }

        MidGuide.Y1 = height * 0.5;
        MidGuide.Y2 = height * 0.5;

        var values = Values;
        if (values is null || values.Count < 2)
        {
            CurvePath.Data = Geometry.Empty;
            AreaPath.Data = Geometry.Empty;
            EndDot.Visibility = Visibility.Collapsed;
            _lastPoints = [];
            _lastValues = [];
            HideHover();
            return;
        }

        var min = MinValue;
        var max = MaxValue;

        if (AutoScale)
        {
            var dataMin = values.Min();
            var dataMax = values.Max();
            var span = Math.Max(1.0, dataMax - dataMin);
            min = Math.Max(0.0, dataMin - span * 0.15);
            max = dataMax + span * 0.15;
        }

        if (max <= min)
        {
            max = min + 1.0;
        }

        const double padY = 4.0;
        var usableHeight = Math.Max(2.0, height - padY * 2.0);
        var count = values.Count;
        var stepX = width / Math.Max(1, count - 1);

        var curveFigure = new PathFigure();
        var areaFigure = new PathFigure();
        var points = new Point[count];
        Point lastPoint = default;

        for (var i = 0; i < count; i++)
        {
            var x = i * stepX;
            var normalized = Math.Clamp((values[i] - min) / (max - min), 0.0, 1.0);
            var y = padY + usableHeight * (1.0 - normalized);
            var point = new Point(x, y);
            points[i] = point;

            if (i == 0)
            {
                curveFigure.StartPoint = point;
                areaFigure.StartPoint = new Point(x, height);
                areaFigure.Segments.Add(new LineSegment(point, true));
            }
            else
            {
                curveFigure.Segments.Add(new LineSegment(point, true));
                areaFigure.Segments.Add(new LineSegment(point, true));
            }

            lastPoint = point;
        }

        areaFigure.Segments.Add(new LineSegment(new Point(lastPoint.X, height), true));
        areaFigure.IsClosed = true;

        var curveGeo = new PathGeometry([curveFigure]);
        curveGeo.Freeze();
        CurvePath.Data = curveGeo;

        var areaGeo = new PathGeometry([areaFigure]);
        areaGeo.Freeze();
        AreaPath.Data = areaGeo;

        EndDot.Margin = new Thickness(
            Math.Clamp(lastPoint.X - 2.5, 0, Math.Max(0, width - 5)),
            Math.Clamp(lastPoint.Y - 2.5, 0, Math.Max(0, height - 5)),
            0,
            0);
        EndDot.Visibility = Visibility.Visible;
        _lastPoints = points;
        _lastValues = [.. values];
    }

    private void OnPlotMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_lastPoints.Length < 2 || _lastValues.Length != _lastPoints.Length)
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
        var val = _lastValues[idx];

        HoverDot.Fill = StrokeBrush;
        CrosshairLine.X1 = pt.X;
        CrosshairLine.X2 = pt.X;
        CrosshairLine.Y1 = 0;
        CrosshairLine.Y2 = height;
        CrosshairLine.Visibility = Visibility.Visible;

        Canvas.SetLeft(HoverDot, pt.X - HoverDot.Width * 0.5);
        Canvas.SetTop(HoverDot, pt.Y - HoverDot.Height * 0.5);
        HoverDot.Visibility = Visibility.Visible;

        HoverText.Text = string.IsNullOrEmpty(UnitSuffix) ? $"{val:0.#}" : $"{val:0.#}{UnitSuffix}";
        HoverBadge.Visibility = Visibility.Visible;
        HoverBadge.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var badgeW = HoverBadge.DesiredSize.Width;
        var badgeH = HoverBadge.DesiredSize.Height;

        var badgeX = Math.Clamp(pt.X - badgeW * 0.5, 4.0, Math.Max(4.0, width - badgeW - 4.0));
        var badgeY = pt.Y < 24.0 ? Math.Min(height - badgeH - 2.0, pt.Y + 8.0) : 2.0;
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
}
