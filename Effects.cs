using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

public sealed partial class Fireworks
{
    static readonly Color[] palette = {
        Color.FromRgb(255, 66, 133), Color.FromRgb(255, 192, 48),
        Color.FromRgb(36, 218, 255), Color.FromRgb(173, 111, 255),
        Color.FromRgb(55, 255, 179), Color.FromRgb(255, 112, 46)
    };

    static Brush Glow(Color color)
    {
        var glow = new RadialGradientBrush(color, Color.FromArgb(0, color.R, color.G, color.B));
        glow.Freeze();
        return glow;
    }

    static Pen Stroke(Brush brush, double width)
    {
        var pen = new Pen(brush, width);
        pen.StartLineCap = pen.EndLineCap = PenLineCap.Round;
        pen.Freeze();
        return pen;
    }

    static readonly Brush goldGlow = Glow(Colors.Gold);
    static readonly Pen comet = Stroke(Brushes.LightGoldenrodYellow, 2);
    static readonly Pen glint = Stroke(Brushes.White, 1.4);

    // Per-spark PushOpacity would composite hundreds of intermediate layers.
    // Reuse a small set of frozen brushes and pens for the whole animation.
    const int Opaque = 20;
    static readonly Dictionary<Brush, Brush[]> fades = new Dictionary<Brush, Brush[]>();
    static readonly Dictionary<Pen, Pen[]> strokes = new Dictionary<Pen, Pen[]>();

    static Brush Fade(Brush source, int level)
    {
        if (level == Opaque) return source;
        Brush[] shades;
        if (!fades.TryGetValue(source, out shades))
        {
            shades = new Brush[Opaque];
            fades.Add(source, shades);
        }
        if (shades[level] == null)
        {
            var brush = source.Clone();
            brush.Opacity = (double)level / Opaque;
            brush.Freeze();
            shades[level] = brush;
        }
        return shades[level];
    }

    static Pen Fade(Pen source, int level)
    {
        if (level == Opaque) return source;
        Pen[] shades;
        if (!strokes.TryGetValue(source, out shades))
        {
            shades = new Pen[Opaque];
            strokes.Add(source, shades);
        }
        if (shades[level] == null)
            shades[level] = Stroke(Fade(source.Brush, level), source.Thickness);
        return shades[level];
    }

    static void Star(DrawingContext dc, Point p, double radius, Brush halo, int level = Opaque)
    {
        dc.DrawEllipse(Fade(halo, level), null, p, radius * 1.3, radius * 1.3);
        dc.DrawLine(Fade(glint, level), new Point(p.X - radius, p.Y), new Point(p.X + radius, p.Y));
        dc.DrawLine(Fade(glint, level), new Point(p.X, p.Y - radius), new Point(p.X, p.Y + radius));
        dc.DrawEllipse(Fade(Brushes.White, level), null, p, radius * .3, radius * .3);
    }

    struct Spark
    {
        public Vector Velocity;
        public double Life;
        public Pen Line, Trail;
    }

    sealed class Burst
    {
        public Point Center;
        public double Start, Scale;
        public bool Willow;
        public Brush Halo;
        public Spark[] Sparks;
    }

    void PrepareBursts()
    {
        bool gentle = effect == "gentle";
        int count = gentle ? 5 : effect == "festival" ? 19 : 16;
        int firstColor = random.Next(palette.Length);
        for (int i = 0; i < count; i++)
        {
            // Interleave left, centre and right launches, with a larger finale.
            double x = .11 + ((i * 3) % 7) * .13 + random.NextDouble() * .04;
            double y = .2 + ((i * 5) % 8) * .067;
            bool finale = !gentle && i >= count - 4;
            var color = palette[(firstColor + i) % palette.Length];
            var burst = new Burst {
                Center = new Point(x, y),
                Start = i * (duration - (gentle ? 1.45 : 1.96)) / (count - 1),
                Scale = gentle ? .64 : finale ? 1.14 : .57 + random.NextDouble() * .43,
                Willow = !gentle && i % 3 == 2,
                Halo = Glow(color),
                Sparks = new Spark[gentle ? 42 : finale ? 112 : 84]
            };
            var outer = Stroke(new SolidColorBrush(color), 2.3);
            var inner = Stroke(new SolidColorBrush(palette[(firstColor + i + 2) % palette.Length]), 2);
            var gold = Stroke(Brushes.Gold, 1.6);
            var amberTrail = Stroke(new SolidColorBrush(Color.FromArgb(132, 255, 173, 44)), 1.2);
            var colorTrail = Stroke(new SolidColorBrush(Color.FromArgb(112, color.R, color.G, color.B)), 1.25);
            for (int j = 0; j < burst.Sparks.Length; j++)
            {
                double angle = 2 * Math.PI * (j + random.NextDouble() * .55) / burst.Sparks.Length;
                bool ring = i % 3 == 1;
                double speed = j % 3 == 0 ? .46 : .92;
                if (!ring && !gentle) speed *= .54 + random.NextDouble() * .64;
                speed += random.NextDouble() * (ring ? .05 : .32);
                burst.Sparks[j] = new Spark {
                    Velocity = new Vector(Math.Cos(angle), Math.Sin(angle)) * speed,
                    Life = .9 + random.NextDouble() * .56,
                    Line = j % 5 == 0 ? gold : j % 3 == 0 ? inner : outer,
                    Trail = burst.Willow || j % 5 == 0 ? amberTrail : colorTrail
                };
            }
            bursts.Add(burst);
        }
    }

    void DrawBursts(DrawingContext dc, double time)
    {
        bool gentle = effect == "gentle";
        double radius = Math.Min(ActualWidth * .16, ActualHeight * .24);
        foreach (Burst burst in bursts)
        {
            double age = time - burst.Start;
            double t = gentle ? age : age - .46;
            if (age < 0 || t > 1.46) continue;
            var center = new Point(ActualWidth * burst.Center.X, ActualHeight * burst.Center.Y);
            if (t < 0)
            {
                double fraction = -t / .46;
                Point tip = new Point(center.X + (ActualWidth / 2 - center.X) * .18 * fraction,
                    center.Y + (ActualHeight - center.Y) * fraction * fraction);
                dc.DrawLine(comet, tip, new Point(tip.X, tip.Y + 48 * fraction));
                Star(dc, tip, 7, goldGlow);
                continue;
            }
            double size = radius * burst.Scale;
            double phase = gentle ? .25 + .32 * t : t;
            // Exponential drag and a downward acceleration bend the spark trails.
            double tailTime = Math.Max(0, phase - .11);
            double emberTime = Math.Max(0, phase - (burst.Willow ? .42 : .24));
            double fall = size * (burst.Willow ? .53 : .29);
            double travel = size * (1 - Math.Exp(-3.45 * phase));
            double trail = size * (1 - Math.Exp(-3.45 * tailTime));
            double ember = size * (1 - Math.Exp(-3.45 * emberTime));
            Point head = center + new Vector(0, fall * phase * phase);
            Point tail = center + new Vector(0, fall * tailTime * tailTime);
            Point end = center + new Vector(0, fall * emberTime * emberTime);
            if (t < .33 && !gentle)
            {
                int flash = (int)Math.Round(.72 * (1 - t / .33) * Opaque);
                dc.DrawEllipse(Fade(burst.Halo, flash), null, center, size * .57, size * .57);
                Star(dc, center, 16, goldGlow, flash);
            }
            for (int i = 0; i < burst.Sparks.Length; i++)
            {
                Spark spark = burst.Sparks[i];
                if (t >= spark.Life) continue;
                double alpha = Math.Min(1, (spark.Life - t) * 2.2);
                if (gentle) alpha *= Math.Min(.85, t * 5);
                int level = (int)Math.Round(alpha * Opaque);
                if (level == 0) continue;
                Point tip = head + spark.Velocity * travel;
                Point mid = tail + spark.Velocity * trail;
                if (!gentle) dc.DrawLine(Fade(spark.Trail, level), end + spark.Velocity * ember, mid);
                dc.DrawLine(Fade(spark.Line, level), mid, tip);
                if (i % 7 == 0 && !gentle)
                    Star(dc, tip, 3.8 + Math.Sin(i + t * 14) * 1.7, burst.Halo, level);
                else
                {
                    dc.DrawEllipse(Fade(burst.Halo, level), null, tip, 5, 5);
                    dc.DrawEllipse(Fade(Brushes.LightYellow, level), null, tip, 1.15, 1.15);
                }
            }
        }
    }

    struct Particle
    {
        public double X, Start, Speed, Angle;
        public Brush Fill;
    }

    readonly List<Particle> particles = new List<Particle>();

    void PrepareParticles()
    {
        bool meteor = effect == "meteors";
        for (int i = 0; i < (meteor ? 52 : 225); i++)
        {
            Color color = palette[i % palette.Length];
            Brush fill = meteor
                ? (Brush)new LinearGradientBrush(color, Color.FromArgb(0, color.R, color.G, color.B), 0)
                : new SolidColorBrush(color);
            fill.Freeze();
            particles.Add(new Particle {
                X = random.NextDouble() * (meteor ? 1.38 : 1),
                Start = random.NextDouble() * (meteor ? 3.65 : 1.25),
                Speed = .91 + random.NextDouble() * .49,
                Angle = 6.28 * random.NextDouble(), Fill = fill
            });
        }
    }

    void DrawParticles(DrawingContext dc, double time)
    {
        dc.PushOpacity(Math.Max(0, Math.Min(1, (duration - time) * 2.5)));
        foreach (Particle particle in particles)
        {
            double t = (time - particle.Start) * particle.Speed;
            if (t < 0) continue;
            double x = ActualWidth * particle.X;
            if (effect == "meteors")
            {
                if (t > 1.24) continue;
                double y = ActualHeight * t;
                dc.PushTransform(new TranslateTransform(x - y * 1.22, y));
                dc.PushTransform(new RotateTransform(-39.34));
                dc.DrawRectangle(particle.Fill, null, new Rect(0, -1.4, 170 * particle.Speed, 2.8));
                Star(dc, new Point(), 5 * particle.Speed, goldGlow);
                dc.Pop();
                dc.Pop();
            }
            else
            {
                double y = (t / 3.1) * (ActualHeight + 60) - 30;
                if (y > ActualHeight + 20) continue;
                double spin = t * 6 + particle.Angle;
                dc.PushTransform(new TranslateTransform(x + 52 * Math.Sin(spin * .55), y));
                dc.PushTransform(new RotateTransform(spin * 18));
                double width = 1 + 7 * Math.Abs(Math.Cos(spin));
                dc.DrawRoundedRectangle(particle.Fill, null, new Rect(-width / 2, -7, width, 14), 1, 1);
                dc.Pop();
                dc.Pop();
            }
        }
        dc.Pop();
    }
}
