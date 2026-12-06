using System.Windows;
using System.Windows.Media;
using Jarvis.Core.Conversation;
using Jarvis.Core.Pipeline;

namespace Jarvis.Hud.Controls;

public sealed class OrbView : FrameworkElement
{
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(
        nameof(State), typeof(AssistantState), typeof(OrbView), new PropertyMetadata(AssistantState.Idle));

    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(
        nameof(Tone), typeof(ConversationTone), typeof(OrbView), new PropertyMetadata(ConversationTone.Neutral));

    public static readonly DependencyProperty LevelProperty = DependencyProperty.Register(
        nameof(Level), typeof(double), typeof(OrbView), new PropertyMetadata(0d));

    private const int RingPoints = 180;
    private const double MaxFrameSeconds = 0.1;
    private const double SpikeWidth = 0.13;

    private static readonly double[] BarEnvelope = [0.22, 0.38, 0.3, 0.55, 0.8, 1, 0.8, 0.55, 0.3, 0.38, 0.22];
    private static readonly (double Thickness, double Opacity)[] NeonLayers = [(16, 0.05), (10, 0.1), (6, 0.22), (3.2, 0.9)];

    private TimeSpan? lastFrame;
    private double time;
    private double energy;
    private double positive;
    private double alert;
    private double busy;
    private double brightness;
    private double cometAngle;
    private Color color = ToneLook.ColorOf(ConversationTone.Neutral);

    public OrbView()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public AssistantState State
    {
        get => (AssistantState)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public ConversationTone Tone
    {
        get => (ConversationTone)GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }

    public double Level
    {
        get => (double)GetValue(LevelProperty);
        set => SetValue(LevelProperty, value);
    }

    public void Advance(TimeSpan elapsed)
    {
        var seconds = Math.Clamp(elapsed.TotalSeconds, 0, MaxFrameSeconds);
        var target = Math.Clamp(Level, 0, 1);

        time += seconds;
        energy = Approach(energy, target, target > energy ? 14 : 4, seconds);
        positive = Approach(positive, Tone == ConversationTone.Positive ? 1 : 0, 4, seconds);
        alert = Approach(alert, Tone == ConversationTone.Alert ? 1 : 0, 4, seconds);
        busy = Approach(busy, State is AssistantState.Thinking or AssistantState.Idle ? 1 : 0, 5, seconds);
        brightness = Approach(brightness, BrightnessOf(State), 3, seconds);
        color = Blend(color, ToneLook.ColorOf(Tone), 1 - Math.Exp(-5 * seconds));
        cometAngle = (cometAngle + 300 * seconds) % 360;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawing)
    {
        var size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0)
            return;

        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        var radius = size * 0.33 * (1 + energy * 0.04 + 0.008 * Math.Sin(time * 1.6));

        DrawBloom(drawing, center, radius);
        DrawRing(drawing, center, radius);
        DrawComet(drawing, center, radius * 1.13);
        DrawBars(drawing, center, radius);
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => CompositionTarget.Rendering += OnRendering;

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        CompositionTarget.Rendering -= OnRendering;
        lastFrame = null;
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        var now = ((RenderingEventArgs)e).RenderingTime;
        if (now == lastFrame)
            return;

        var elapsed = lastFrame is { } previous ? now - previous : TimeSpan.Zero;
        lastFrame = now;
        Advance(elapsed);
    }

    private void DrawBloom(DrawingContext drawing, Point center, double radius)
    {
        var bloomRadius = radius * 1.45;
        var ring = radius / bloomRadius;
        var strength = brightness * (0.22 + energy * 0.18);
        var bloom = Frozen(new RadialGradientBrush(
        [
            new GradientStop(WithAlpha(color, strength * 0.12), 0),
            new GradientStop(WithAlpha(color, strength * 0.12), ring - 0.16),
            new GradientStop(WithAlpha(color, strength), ring),
            new GradientStop(WithAlpha(color, strength * 0.25), ring + 0.12),
            new GradientStop(WithAlpha(color, 0), 1),
        ]));
        drawing.DrawEllipse(bloom, null, center, bloomRadius, bloomRadius);
    }

    private void DrawRing(DrawingContext drawing, Point center, double radius)
    {
        var ring = new StreamGeometry();
        using (var context = ring.Open())
        {
            for (var index = 0; index < RingPoints; index++)
            {
                var angle = index * 2 * Math.PI / RingPoints;
                var point = PointOn(center, radius * (1 + Deformation(angle)), angle);
                if (index == 0)
                    context.BeginFigure(point, isFilled: false, isClosed: true);
                else
                    context.LineTo(point, isStroked: true, isSmoothJoin: true);
            }
        }

        Frozen(ring);
        foreach (var (thickness, opacity) in NeonLayers)
            drawing.DrawGeometry(null, CreatePen(color, opacity * brightness, thickness), ring);

        drawing.DrawGeometry(null, CreatePen(Blend(color, Colors.White, 0.55), 0.85 * brightness, 1.2), ring);
    }

    private void DrawComet(DrawingContext drawing, Point center, double radius)
    {
        if (busy < 0.01)
            return;

        const int Segments = 12;
        const double Sweep = 70;
        for (var segment = 0; segment < Segments; segment++)
        {
            var fade = (segment + 1d) / Segments;
            var start = cometAngle - Sweep + segment * Sweep / Segments;
            DrawArc(drawing, CreatePen(color, busy * fade * 0.9, 1 + fade * 1.6), center, radius, start, Sweep / Segments + 0.5);
        }
    }

    private void DrawBars(DrawingContext drawing, Point center, double radius)
    {
        var spacing = radius * 0.085;
        var thickness = radius * 0.035;
        var left = center.X - spacing * (BarEnvelope.Length - 1) / 2;
        var barColor = Blend(color, Colors.White, 0.12);
        var glow = CreatePen(barColor, 0.16 * brightness, thickness * 2.6);
        var core = CreatePen(barColor, 0.95 * brightness, thickness);

        var bars = new StreamGeometry();
        using (var context = bars.Open())
        {
            for (var index = 0; index < BarEnvelope.Length; index++)
            {
                var halfHeight = radius * BarHeight(index) / 2;
                var x = left + index * spacing;
                context.BeginFigure(new Point(x, center.Y - halfHeight), isFilled: false, isClosed: false);
                context.LineTo(new Point(x, center.Y + halfHeight), isStroked: true, isSmoothJoin: false);
            }
        }

        Frozen(bars);
        drawing.DrawGeometry(null, glow, bars);
        drawing.DrawGeometry(null, core, bars);
    }

    private double BarHeight(int index)
    {
        var oscillation = 0.55 + 0.45 * Math.Abs(Math.Sin(time * (5 + index * 0.7) + index * 1.3));
        var voice = 0.62 * energy * BarEnvelope[index] * oscillation;
        var scan = 0.12 * busy * Math.Max(0, Math.Cos(index * 0.55 - time * 4.2));
        return 0.002 + voice + scan;
    }

    private double Deformation(double angle)
    {
        var calm = 0.004 * Math.Sin(2 * angle + time) + energy * 0.012 * Math.Sin(3 * angle + time * 2.1);
        var wave = 0.022 * (1 + energy * 0.5) * Math.Cos(8 * angle + time * 0.4);
        return calm + positive * wave + alert * Spikes(angle);
    }

    private double Spikes(double angle)
    {
        var total = 0d;
        for (var spike = 0; spike < 4; spike++)
        {
            var distance = Math.IEEERemainder(angle - spike * Math.PI / 2 - Math.PI / 2 - 0.05 * Math.Sin(time * 3 + spike), 2 * Math.PI);
            var bump = Math.Exp(-Math.Pow(distance / SpikeWidth, 2));
            total += bump * (0.1 * (1 + energy * 0.8) + 0.015 * Math.Sin(14 * angle + time * 7));
        }

        return total;
    }

    private static double BrightnessOf(AssistantState state) => state switch
    {
        AssistantState.Idle => 0.45,
        AssistantState.WaitingForWakeWord => 0.7,
        _ => 1,
    };

    private static void DrawArc(DrawingContext drawing, Pen pen, Point center, double radius, double startDegrees, double sweepDegrees)
    {
        var arc = new StreamGeometry();
        using (var context = arc.Open())
        {
            context.BeginFigure(PointOn(center, radius, DegreesToRadians(startDegrees)), isFilled: false, isClosed: false);
            context.ArcTo(
                PointOn(center, radius, DegreesToRadians(startDegrees + sweepDegrees)),
                new Size(radius, radius),
                rotationAngle: 0,
                isLargeArc: sweepDegrees > 180,
                SweepDirection.Clockwise,
                isStroked: true,
                isSmoothJoin: false);
        }

        drawing.DrawGeometry(null, pen, Frozen(arc));
    }

    private static Pen CreatePen(Color color, double opacity, double thickness) => Frozen(
        new Pen(new SolidColorBrush(WithAlpha(color, opacity)), thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round,
        });

    private static T Frozen<T>(T freezable)
        where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }

    private static Point PointOn(Point center, double radius, double angle) =>
        new(center.X + radius * Math.Cos(angle), center.Y + radius * Math.Sin(angle));

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180;

    private static double Approach(double current, double target, double rate, double seconds) =>
        current + (target - current) * (1 - Math.Exp(-rate * seconds));

    private static Color WithAlpha(Color color, double opacity) =>
        Color.FromArgb((byte)Math.Round(Math.Clamp(opacity, 0, 1) * 255), color.R, color.G, color.B);

    private static Color Blend(Color from, Color to, double amount) => Color.FromRgb(
        (byte)Math.Round(from.R + (to.R - from.R) * amount),
        (byte)Math.Round(from.G + (to.G - from.G) * amount),
        (byte)Math.Round(from.B + (to.B - from.B) * amount));
}
