using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using System;
using System.Globalization;

namespace DiveColorApp.Controls;

public class ImageComparisonView : Control
{
    public static readonly StyledProperty<Bitmap?> BeforeImageProperty =
        AvaloniaProperty.Register<ImageComparisonView, Bitmap?>(nameof(BeforeImage));

    public static readonly StyledProperty<Bitmap?> AfterImageProperty =
        AvaloniaProperty.Register<ImageComparisonView, Bitmap?>(nameof(AfterImage));

    public Bitmap? BeforeImage
    {
        get => GetValue(BeforeImageProperty);
        set => SetValue(BeforeImageProperty, value);
    }

    public Bitmap? AfterImage
    {
        get => GetValue(AfterImageProperty);
        set => SetValue(AfterImageProperty, value);
    }

    private double _dividerPos = 0.5;
    private bool   _isDragging;
    private Rect   _imageRect;

    private static readonly IPen DividerPen =
        new Pen(new SolidColorBrush(Colors.White, 0.92), 2.5);
    private static readonly IBrush HandleFill =
        new SolidColorBrush(Colors.White, 0.95);
    private static readonly IPen HandleStroke =
        new Pen(new SolidColorBrush(Color.FromRgb(0, 150, 255), 1.0), 2);
    private static readonly IBrush LabelBg =
        new SolidColorBrush(Color.FromArgb(160, 15, 15, 30));

    static ImageComparisonView()
    {
        AffectsRender<ImageComparisonView>(BeforeImageProperty, AfterImageProperty);
    }

    public ImageComparisonView()
    {
        ClipToBounds = true;
        Cursor = new Cursor(StandardCursorType.SizeWestEast);
    }

    public override void Render(DrawingContext ctx)
    {
        var bounds = Bounds;
        var before = BeforeImage;
        var after  = AfterImage;

        ctx.FillRectangle(new SolidColorBrush(Color.FromRgb(12, 14, 26)), bounds);

        if (before == null && after == null)
        {
            DrawEmptyState(ctx, bounds);
            return;
        }

        var referenceImage = before ?? after!;
        _imageRect = ComputeImageRect(bounds, referenceImage.PixelSize.Width, referenceImage.PixelSize.Height);

        double divX = _imageRect.Left + _imageRect.Width * _dividerPos;

        if (before != null)
        {
            using (ctx.PushClip(new Rect(_imageRect.Left, _imageRect.Top,
                                         divX - _imageRect.Left, _imageRect.Height)))
                ctx.DrawImage(before, _imageRect);
        }

        if (after != null)
        {
            using (ctx.PushClip(new Rect(divX, _imageRect.Top,
                                         _imageRect.Right - divX, _imageRect.Height)))
                ctx.DrawImage(after, _imageRect);
        }

        ctx.DrawLine(DividerPen,
                     new Point(divX, _imageRect.Top),
                     new Point(divX, _imageRect.Bottom));

        double midY   = _imageRect.Top + _imageRect.Height * 0.5;
        double radius = 16;
        double arrowW = 5.5;
        double arrowH = 4.5;

        ctx.DrawEllipse(HandleFill, HandleStroke, new Point(divX, midY), radius, radius);

        var leftArrow = new PathGeometry();
        var leftFig   = new PathFigure { StartPoint = new Point(divX - arrowW, midY), IsClosed = true };
        leftFig.Segments!.Add(new LineSegment { Point = new Point(divX - arrowW + arrowH, midY - arrowH) });
        leftFig.Segments.Add(new LineSegment  { Point = new Point(divX - arrowW + arrowH, midY + arrowH) });
        leftArrow.Figures!.Add(leftFig);
        ctx.DrawGeometry(new SolidColorBrush(Color.FromRgb(0, 150, 255)), null, leftArrow);

        var rightArrow = new PathGeometry();
        var rightFig   = new PathFigure { StartPoint = new Point(divX + arrowW, midY), IsClosed = true };
        rightFig.Segments!.Add(new LineSegment { Point = new Point(divX + arrowW - arrowH, midY - arrowH) });
        rightFig.Segments.Add(new LineSegment  { Point = new Point(divX + arrowW - arrowH, midY + arrowH) });
        rightArrow.Figures!.Add(rightFig);
        ctx.DrawGeometry(new SolidColorBrush(Color.FromRgb(0, 150, 255)), null, rightArrow);

        DrawLabel(ctx, "ORIGINAL",  _imageRect.Left + 10, _imageRect.Top + 10);
        DrawLabel(ctx, "PROCESSED", divX + 10,             _imageRect.Top + 10);
    }

    private static void DrawLabel(DrawingContext ctx, string text, double x, double y)
    {
        var ft = new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold),
            11, Brushes.White);

        double pad = 5;
        ctx.FillRectangle(LabelBg, new Rect(x - pad, y - pad, ft.Width + pad * 2, ft.Height + pad * 2), 4);
        ctx.DrawText(ft, new Point(x, y));
    }

    private static void DrawEmptyState(DrawingContext ctx, Rect bounds)
    {
        var msg = new FormattedText(
            "Open an underwater photo to begin",
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Light),
            18,
            new SolidColorBrush(Color.FromRgb(80, 110, 150)));

        ctx.DrawText(msg, new Point(
            (bounds.Width  - msg.Width)  * 0.5,
            (bounds.Height - msg.Height) * 0.5));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var    pos  = e.GetPosition(this);
        double divX = _imageRect.Left + _imageRect.Width * _dividerPos;
        if (Math.Abs(pos.X - divX) <= 22)
        {
            _isDragging = true;
            e.Pointer.Capture(this);
            e.Handled = true;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_isDragging || _imageRect.Width < 1) return;
        var pos = e.GetPosition(this);
        _dividerPos = Math.Clamp((pos.X - _imageRect.Left) / _imageRect.Width, 0.02, 0.98);
        InvalidateVisual();
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_isDragging) { _isDragging = false; e.Pointer.Capture(null); }
    }

    private static Rect ComputeImageRect(Rect bounds, double imgW, double imgH)
    {
        if (imgW <= 0 || imgH <= 0) return bounds;
        double scale = Math.Min(bounds.Width / imgW, bounds.Height / imgH);
        double w     = imgW * scale;
        double h     = imgH * scale;
        return new Rect((bounds.Width - w) * 0.5 + bounds.Left,
                        (bounds.Height - h) * 0.5 + bounds.Top, w, h);
    }
}
