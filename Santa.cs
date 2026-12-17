using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

public sealed partial class Fireworks
{
    // Original illustration in a 300 x 250 coordinate space. Cache the outlines
    // so each frame only moves the joints, hat, rider and trail.
    static readonly Dictionary<string, Geometry> shapes = new Dictionary<string, Geometry>();
    static readonly Dictionary<string, Brush> colors = new Dictionary<string, Brush>();
    const string Ink = "#402338", Red = "#EF3048", Wine = "#AC183C",
        White = "#FFFAEC", Cream = "#FFDFB3", Fur = "#CB6C30", Brown = "#883F2A",
        Gold = "#FFBE23", Teal = "#038D83";
    static readonly Pen outline = Stroke(Paint(Ink), 3.2);

    static Brush Paint(string hex)
    {
        Brush brush;
        if (!colors.TryGetValue(hex, out brush))
        {
            brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            colors.Add(hex, brush);
        }
        return brush;
    }

    static void Shape(DrawingContext dc, string hex, string path, bool border = true)
    {
        Geometry geometry;
        if (!shapes.TryGetValue(path, out geometry))
        {
            geometry = Geometry.Parse(path);
            geometry.Freeze();
            shapes.Add(path, geometry);
        }
        dc.DrawGeometry(Paint(hex), border ? outline : null, geometry);
    }

    static void Oval(DrawingContext dc, string hex, double x, double y,
        double rx, double ry, bool border = false)
    {
        dc.DrawEllipse(Paint(hex), border ? outline : null, new Point(x, y), rx, ry);
    }

    static void Leg(DrawingContext dc, double x, double cycle, bool front, bool far)
    {
        double swing = Math.Sin(cycle);
        double lift = Math.Max(0, Math.Cos(cycle));
        dc.PushTransform(new TranslateTransform(x, 171));
        dc.PushTransform(new RotateTransform((front ? -12 : 14) + 47 * swing));
        Shape(dc, far ? Brown : Fur, "M-12,0 Q-15,13 -6,34 Q0,40 8,33 L12,0 Z");
        dc.PushTransform(new RotateTransform((front ? 1 : -1) * (12 + 65 * lift), 0, 31));
        Shape(dc, far ? Brown : Fur, "M-6,29 Q-9,37 -6,57 L6,57 L8,32 Q1,25 -6,29Z");
        Shape(dc, Ink, "M-7,52 L7,52 Q16,57 12,63 L-7,63Z");
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    static void Reindeer(DrawingContext dc, double cycle)
    {
        Leg(dc, 94, cycle + Math.PI, false, true);
        Leg(dc, 175, cycle, true, true);
        dc.PushTransform(new RotateTransform(13 * Math.Cos(cycle), 64, 158));
        Shape(dc, White, "M72,160 Q39,169 29,137 Q40,142 53,139 Q66,138 72,160Z");
        dc.Pop();
        Leg(dc, 80, cycle, false, false);
        Leg(dc, 187, cycle + Math.PI, true, false);
        Shape(dc, Fur, "M57,171 C55,131 94,127 138,136 Q184,146 201,102 L229,119 Q222,158 202,178 C184,202 134,186 108,188 Q60,197 57,171Z");
        Shape(dc, Cream, "M110,183 Q163,185 191,154 L213,135 Q204,172 183,182 Q165,191 110,183Z", false);
        for (int i = 0; i < 4; i++)
            Oval(dc, Cream, 71 + i * 7, 157 - (i % 2) * 7, 2.8, 2.3);
        Shape(dc, Teal, "M98,136 L165,137 L166,163 Q138,185 95,163Z");
        Shape(dc, Gold, "M98,154 Q126,174 164,155 L164,162 Q135,182 97,162Z", false);
        Shape(dc, Red, "M188,126 Q197,143 222,144 L216,157 Q191,155 179,134Z");
        Oval(dc, Gold, 206, 158, 8, 9, true);
        Oval(dc, Ink, 206, 161, 2.5, 2.5);

        dc.PushTransform(new RotateTransform(3 * Math.Sin(cycle), 207, 121));
        Shape(dc, "#83412A", "M222,95 C222,72 211,68 211,46 Q218,38 220,51 L223,60 Q230,55 230,42 Q236,34 239,45 Q239,64 225,71 L233,94Z");
        Shape(dc, "#AA582B", "M208,96 Q204,76 188,67 Q172,58 174,42 Q180,34 184,47 Q186,54 193,57 L190,34 Q195,25 200,35 L203,61 Q215,70 218,88Z");
        Shape(dc, Fur, "M210,95 Q184,101 178,78 Q203,74 210,95Z");
        Shape(dc, "#FFAD94", "M202,91 Q189,92 185,82 Q198,82 202,91Z", false);
        Shape(dc, Fur, "M200,108 Q199,76 233,78 Q258,78 262,101 Q288,103 279,123 C271,142 197,150 200,108Z");
        Shape(dc, Cream, "M236,124 Q245,96 275,106 Q286,124 257,132 Q228,139 236,124Z", false);
        Oval(dc, White, 230, 101, 9, 11);
        Oval(dc, Ink, 232, 101, 6, 9);
        Oval(dc, White, 234, 98, 2.4, 2.4);
        Oval(dc, "#FF9676", 219, 116, 8, 4);
        Shape(dc, Ink, "M243,119 Q249,125 259,118 Q251,131 243,119Z", false);
        dc.DrawEllipse(GlowRed, null, new Point(277, 106), 24, 24);
        Oval(dc, Red, 277, 106, 12, 10, true);
        Oval(dc, White, 280, 102, 4, 2.5);
        dc.Pop();
    }

    static readonly Brush GlowRed = Glow(Colors.OrangeRed);

    static void Rider(DrawingContext dc, double cycle)
    {
        dc.PushTransform(new TranslateTransform(0, 2.5 * Math.Sin(cycle)));
        // Sack and ribbons
        Shape(dc, Teal, "M64,77 L42,59 L53,52 L67,57 L77,48 L86,60 L74,78 C125,109 94,158 47,142 C9,135 16,85 64,77Z");
        Shape(dc, Gold, "M52,72 Q72,66 81,73 L80,80 L52,81Z");
        Shape(dc, "#50D5AD", "M36,121 Q28,98 56,90 Q40,100 36,121Z", false);
        Shape(dc, Red, "M87,91 Q135,78 152,110 Q168,125 153,144 Q103,154 76,137 Q68,112 87,91Z");
        Shape(dc, Wine, "M85,103 Q87,136 151,137 L151,143 Q100,152 78,136Z", false);
        Shape(dc, Ink, "M76,118 Q109,135 157,118 L158,130 Q108,146 76,129Z");
        Shape(dc, Gold, "M132,124 L149,121 L151,133 L134,136Z", false);
        Shape(dc, Red, "M112,138 C132,125 151,142 143,163 L121,165Z");
        Shape(dc, White, "M118,153 L145,149 L148,160 L121,165Z");
        Shape(dc, Ink, "M124,165 L145,160 Q165,154 162,168 L136,178 Q124,178 124,165Z");
        Shape(dc, Red, "M129,103 Q147,98 165,116 L160,129 Q135,128 129,103Z");
        Shape(dc, White, "M157,110 L167,114 L160,131 L150,126Z");
        Shape(dc, Teal, "M165,115 C175,103 185,117 175,126 L160,127Z");

        // Face, beard, curled moustache and pompom
        Oval(dc, White, 113, 71, 40, 36, true);
        Oval(dc, "#FFBD8A", 124, 68, 32, 25, true);
        Shape(dc, White, "M84,72 Q92,86 112,77 Q136,88 157,73 C170,94 150,108 139,105 Q125,126 109,108 Q88,113 88,97 Q71,92 84,72Z");
        Oval(dc, Ink, 119, 66, 3.5, 5);
        Oval(dc, Ink, 145, 65, 3.4, 5);
        Oval(dc, "#F98176", 108, 75, 7, 4);
        Oval(dc, Ink, 134, 88, 9, 7);
        Oval(dc, "#FA6972", 134, 91, 5, 2);
        Shape(dc, White, "M132,74 C117,69 116,85 103,80 Q114,99 133,83 Q153,95 163,76 C151,83 149,69 132,74Z");
        Oval(dc, "#FF9376", 134, 74, 9, 6, true);
        Shape(dc, Red, "M82,48 Q72,32 54,44 Q67,3 120,10 Q145,13 151,45Z");
        Shape(dc, Wine, "M82,46 Q77,34 65,37 Q76,21 94,24 L90,44Z", false);
        Shape(dc, White, "M78,46 Q115,30 152,40 Q164,44 155,56 Q117,49 84,62 Q71,60 78,46Z");
        Oval(dc, White, 53, 44 + 4 * Math.Sin(cycle), 12, 12, true);
        dc.Pop();
    }

    void DrawSanta(DrawingContext dc, double time)
    {
        double scale = Math.Min(1.22, Math.Min(ActualWidth / 900, ActualHeight / 680));
        double cycle = time * Math.PI * 3.6;
        double x = -305 * scale + (ActualWidth + 610 * scale) * time / duration;
        double y = ActualHeight * (.47 + .085 * Math.Cos(time * 1.6)) - 122 * scale;
        dc.PushTransform(new TranslateTransform(x, y));
        dc.PushTransform(new ScaleTransform(scale, scale));
        for (int i = 0; i < 35; i++)
        {
            double age = (i / 35.0 + time * .9) % 1;
            double height = 153 + Math.Sin(i * 47) * (15 + 55 * age);
            int level = (int)Math.Round((1 - age) * Opaque);
            Star(dc, new Point(52 - age * 300, height), 2 + i % 5, goldGlow, level);
        }
        dc.PushTransform(new TranslateTransform(0, Math.Cos(2 * cycle) * 5));
        Reindeer(dc, cycle);
        Rider(dc, cycle);
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }
}
