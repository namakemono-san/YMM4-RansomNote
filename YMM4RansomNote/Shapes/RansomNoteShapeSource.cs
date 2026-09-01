using System.Globalization;
using System.Numerics;
using Vortice;
using Vortice.Direct2D1;
using Vortice.Direct2D1.Effects;
using Vortice.DirectWrite;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;
using Color4 = Vortice.Mathematics.Color4;
using FontStyle = Vortice.DirectWrite.FontStyle;
using TextAntialiasMode = Vortice.Direct2D1.TextAntialiasMode;

namespace YMM4RansomNote.Shapes;

internal sealed class RansomNoteShapeSource : IShapeSource
{
    private sealed class Placement
    {
        public required IDWriteTextLayout Layout { get; init; }
        public required float X { get; init; }
        public required float Y { get; init; }
        public required float Width { get; init; }
        public required float Height { get; init; }
        public required float Rotation { get; init; }
        public required Color4 Ink { get; init; }
        public required Color4 Paper { get; init; }
        public required long Key { get; init; }

        public required float PadLeft { get; init; }
        public required float PadTop { get; init; }
        public required float PadRight { get; init; }
        public required float PadBottom { get; init; }
    }

    private readonly IGraphicsDevicesAndContext devices;
    private readonly RansomNoteParameter item;
    private readonly IDWriteFactory dwriteFactory;
    private readonly DisposeCollector disposer = new();

    private readonly List<IDisposable> transient = [];

    private readonly ID2D1SolidColorBrush anchorBrush;

    private readonly ID2D1CommandList emptyList;

    private ID2D1CommandList? commandList;
    private int parameterHash;
    private bool hasParameterHash;
    private bool disposedValue;

    public ID2D1Image Output => commandList ?? emptyList;

    public RansomNoteShapeSource(IGraphicsDevicesAndContext devices, RansomNoteParameter item)
    {
        this.devices = devices;
        this.item = item;

        dwriteFactory = DWrite.DWriteCreateFactory<IDWriteFactory>();
        disposer.Collect(dwriteFactory);

        var ctx = devices.DeviceContext;
        anchorBrush = ctx.CreateSolidColorBrush(new Color4(0f, 0f, 0f, 0f));
        disposer.Collect(anchorBrush);

        emptyList = ctx.CreateCommandList();
        disposer.Collect(emptyList);
        ctx.Target = emptyList;
        ctx.BeginDraw();
        ctx.Clear(null);
        ctx.DrawRectangle(new RawRectF(-1f, -1f, 1f, 1f), anchorBrush);
        ctx.EndDraw();
        ctx.Target = null;
        emptyList.Close();
    }

    public void Update(TimelineItemSourceDescription timelineItemSourceDescription)
    {
        var frame = timelineItemSourceDescription.ItemPosition.Frame;
        var length = timelineItemSourceDescription.ItemDuration.Frame;
        var fps = timelineItemSourceDescription.FPS;

        var hash = ComputeParameterHash(frame, length, fps);
        if (hasParameterHash && hash == parameterHash && commandList is not null)
            return;

        hasParameterHash = true;
        parameterHash = hash;
        Rebuild(frame, length, fps);
    }

    #region パラメータ

    private readonly record struct Values(
        string Text,
        TextAlignmentType Alignment,
        string[] Fonts,
        long Seed,
        float FontSize,
        float LineHeight,
        float LetterSpacing,
        double BoldRatio,
        double SizeJitter,
        double RotationJitter,
        double BaselineJitter,
        double SpacingJitter,
        Color4[] Inks,
        Color4 Accent,
        double AccentRatio,
        double InvertRatio,
        Color4 InvertPaper,
        Color4 InvertInk,
        bool IsPaperEnabled,
        Color4[] Papers,
        float PaperPaddingX,
        float PaperPaddingY,
        double ShapeJitter,
        float TornAmount,
        bool IsShadowEnabled,
        Color4 ShadowColor,
        float ShadowBlur,
        float ShadowOpacity,
        float ShadowOffsetX,
        float ShadowOffsetY,
        float GrainStrength,
        float GrainScale);

    private Values GetValues(int frame, int length, int fps)
    {
        var fonts = item.Fonts
            .Select(x => x.Font)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToArray();
        if (fonts.Length == 0)
            fonts = ["游ゴシック"];

        var inks = item.InkColors.Select(x => ToColor4(x.Color)).ToArray();
        if (inks.Length == 0)
            inks = [ToColor4(System.Windows.Media.Color.FromRgb(0x1A, 0x1A, 0x1A))];

        var papers = item.PaperColors.Select(x => ToColor4(x.Color)).ToArray();
        if (papers.Length == 0)
            papers = [ToColor4(System.Windows.Media.Colors.White)];

        return new Values(
            Text: item.Text ?? "",
            Alignment: item.Alignment,
            Fonts: fonts,
            Seed: (long)item.Seed,
            FontSize: (float)Math.Max(1, item.FontSize.GetValue(frame, length, fps)),
            LineHeight: (float)(item.LineHeight.GetValue(frame, length, fps) / 100.0),
            LetterSpacing: (float)item.LetterSpacing.GetValue(frame, length, fps),
            BoldRatio: item.BoldRatio.GetValue(frame, length, fps) / 100.0,
            SizeJitter: item.SizeJitter.GetValue(frame, length, fps) / 100.0,
            RotationJitter: item.RotationJitter.GetValue(frame, length, fps),
            BaselineJitter: item.BaselineJitter.GetValue(frame, length, fps),
            SpacingJitter: item.SpacingJitter.GetValue(frame, length, fps),
            Inks: inks,
            Accent: ToColor4(item.AccentColor),
            AccentRatio: item.AccentRatio.GetValue(frame, length, fps) / 100.0,
            InvertRatio: item.InvertRatio.GetValue(frame, length, fps) / 100.0,
            InvertPaper: ToColor4(item.InvertPaperColor),
            InvertInk: ToColor4(item.InvertInkColor),
            IsPaperEnabled: item.IsPaperEnabled,
            Papers: papers,
            PaperPaddingX: (float)item.PaperPaddingX.GetValue(frame, length, fps),
            PaperPaddingY: (float)item.PaperPaddingY.GetValue(frame, length, fps),
            ShapeJitter: item.ShapeJitter.GetValue(frame, length, fps) / 100.0,
            TornAmount: (float)item.TornAmount.GetValue(frame, length, fps),
            IsShadowEnabled: item.IsShadowEnabled,
            ShadowColor: ToColor4(item.ShadowColor),
            ShadowBlur: (float)item.ShadowBlur.GetValue(frame, length, fps),
            ShadowOpacity: (float)(item.ShadowOpacity.GetValue(frame, length, fps) / 100.0),
            ShadowOffsetX: (float)item.ShadowOffsetX.GetValue(frame, length, fps),
            ShadowOffsetY: (float)item.ShadowOffsetY.GetValue(frame, length, fps),
            GrainStrength: (float)(item.GrainStrength.GetValue(frame, length, fps) / 100.0),
            GrainScale: (float)item.GrainScale.GetValue(frame, length, fps));
    }

    private int ComputeParameterHash(int frame, int length, int fps)
    {
        var v = GetValues(frame, length, fps);
        var hash = new HashCode();
        hash.Add(v.Text);
        hash.Add(v.Alignment);
        foreach (var font in v.Fonts)
            hash.Add(font);
        hash.Add(v.Seed);
        hash.Add(v.FontSize);
        hash.Add(v.LineHeight);
        hash.Add(v.LetterSpacing);
        hash.Add(v.BoldRatio);
        hash.Add(v.SizeJitter);
        hash.Add(v.RotationJitter);
        hash.Add(v.BaselineJitter);
        hash.Add(v.SpacingJitter);
        foreach (var ink in v.Inks)
            hash.Add(ink);
        hash.Add(v.Accent);
        hash.Add(v.AccentRatio);
        hash.Add(v.InvertRatio);
        hash.Add(v.InvertPaper);
        hash.Add(v.InvertInk);
        hash.Add(v.IsPaperEnabled);
        foreach (var paper in v.Papers)
            hash.Add(paper);
        hash.Add(v.PaperPaddingX);
        hash.Add(v.PaperPaddingY);
        hash.Add(v.ShapeJitter);
        hash.Add(v.TornAmount);
        hash.Add(v.IsShadowEnabled);
        hash.Add(v.ShadowColor);
        hash.Add(v.ShadowBlur);
        hash.Add(v.ShadowOpacity);
        hash.Add(v.ShadowOffsetX);
        hash.Add(v.ShadowOffsetY);
        hash.Add(v.GrainStrength);
        hash.Add(v.GrainScale);
        return hash.ToHashCode();
    }

    private static Color4 ToColor4(System.Windows.Media.Color color)
        => new(color.R / 255f, color.G / 255f, color.B / 255f, color.A / 255f);

    private static Color4 Shade(Color4 color, float factor)
        => new(
            Math.Clamp(color.R * factor, 0f, 1f),
            Math.Clamp(color.G * factor, 0f, 1f),
            Math.Clamp(color.B * factor, 0f, 1f),
            color.A);

    #endregion

    #region 構築

    private void Rebuild(int frame, int length, int fps)
    {
        var v = GetValues(frame, length, fps);
        var ctx = devices.DeviceContext;

        DisposeTransient();

        var placements = CreatePlacements(v);

        var paperList = v.IsPaperEnabled && placements.Count > 0 ? RecordPapers(v, placements) : null;
        var textList = RecordGlyphs(placements);

        var list = ctx.CreateCommandList();
        transient.Add(list);

        ctx.Target = list;
        ctx.BeginDraw();
        ctx.Clear(null);

        ctx.DrawRectangle(new RawRectF(-1f, -1f, 1f, 1f), anchorBrush);

        if (paperList is not null)
        {
            if (v is { IsShadowEnabled: true, ShadowOpacity: > 0f })
                DrawShadow(ctx, paperList, v);

            ctx.DrawImage(paperList);

            if (v.GrainStrength > 0f)
                DrawGrain(ctx, paperList, v, placements);
        }

        ctx.DrawImage(textList);

        ctx.EndDraw();
        ctx.Target = null;
        list.Close();

        commandList = list;
    }

    private List<Placement> CreatePlacements(Values v)
    {
        var result = new List<Placement>();
        var formats = new Dictionary<(string Font, float Size, bool Bold), IDWriteTextFormat>();

        var lines = v.Text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

        var perLine = new List<List<Placement>>();
        var lineWidths = new List<float>();

        var lineHeights = new List<float>();
        long key = 0;

        foreach (var line in lines)
        {
            var items = new List<Placement>();
            var x = 0f;
            var contentHeight = 0f;

            var enumerator = StringInfo.GetTextElementEnumerator(line);
            while (enumerator.MoveNext())
            {
                var element = (string)enumerator.Current;
                var charKey = key++;

                var size = (float)(v.FontSize * (1.0 + Signed(v.Seed, charKey, 1) * v.SizeJitter));
                size = Math.Max(1f, size);
                var font = v.Fonts[(int)(Unit(v.Seed, charKey, 0) * v.Fonts.Length) % v.Fonts.Length];
                var bold = Unit(v.Seed, charKey, 2) < v.BoldRatio;

                var format = GetFormat(formats, font, size, bold);
                var layout = dwriteFactory.CreateTextLayout(element, format, 10000f, 10000f);
                transient.Add(layout);

                var metrics = layout.Metrics;
                var advance = metrics.WidthIncludingTrailingWhitespace;
                var isBlank = string.IsNullOrWhiteSpace(element);

                var shapeJitter = (float)v.ShapeJitter;
                var padLeft = 0f;
                var padTop = 0f;
                var padRight = 0f;
                var padBottom = 0f;
                if (!isBlank && v.IsPaperEnabled)
                {
                    padLeft = JitterPadding(v, charKey, 200, v.PaperPaddingX, shapeJitter);
                    padTop = JitterPadding(v, charKey, 201, v.PaperPaddingY, shapeJitter);
                    padRight = JitterPadding(v, charKey, 202, v.PaperPaddingX, shapeJitter);
                    padBottom = JitterPadding(v, charKey, 203, v.PaperPaddingY, shapeJitter);
                    x += padLeft;
                }

                if (!isBlank)
                {
                    var isInverted = Unit(v.Seed, charKey, 9) < v.InvertRatio;

                    var ink = isInverted
                        ? v.InvertInk
                        : Unit(v.Seed, charKey, 7) < v.AccentRatio
                            ? v.Accent
                            : v.Inks[(int)(Unit(v.Seed, charKey, 8) * v.Inks.Length) % v.Inks.Length];
                    var paper = isInverted
                        ? Shade(v.InvertPaper, 0.78f + (float)Unit(v.Seed, charKey, 11) * 0.44f)
                        : v.Papers[(int)(Unit(v.Seed, charKey, 6) * v.Papers.Length) % v.Papers.Length];

                    items.Add(new Placement
                    {
                        Layout = layout,
                        X = x,
                        Y = (float)(Signed(v.Seed, charKey, 4) * v.BaselineJitter),
                        Width = metrics.Width > 0 ? metrics.Width : advance,
                        Height = metrics.Height,
                        Rotation = (float)(Signed(v.Seed, charKey, 3) * v.RotationJitter),
                        Ink = ink,
                        Paper = paper,
                        Key = charKey,
                        PadLeft = padLeft,
                        PadTop = padTop,
                        PadRight = padRight,
                        PadBottom = padBottom,
                    });

                    contentHeight = MathF.Max(contentHeight, metrics.Height + padTop + padBottom);
                }

                x += advance + padRight + v.LetterSpacing + (float)(Signed(v.Seed, charKey, 5) * v.SpacingJitter);
            }

            perLine.Add(items);
            lineWidths.Add(Math.Max(0f, x - v.LetterSpacing));
            lineHeights.Add(contentHeight > 0f ? contentHeight : v.FontSize * 1.35f);
        }

        var blockWidth = lineWidths.Count > 0 ? lineWidths.Max() : 0f;
        var pitches = lineHeights.Select(x => x * v.LineHeight).ToArray();
        var blockHeight = pitches.Sum();

        var top = -blockHeight / 2f;
        for (var i = 0; i < perLine.Count; i++)
        {
            var offsetX = v.Alignment switch
            {
                TextAlignmentType.Left => -blockWidth / 2f,
                TextAlignmentType.Right => blockWidth / 2f - lineWidths[i],
                _ => -lineWidths[i] / 2f,
            };
            var offsetY = top + (pitches[i] - lineHeights[i]) / 2f;
            top += pitches[i];

            foreach (var placement in perLine[i])
            {
                result.Add(new Placement
                {
                    Layout = placement.Layout,
                    X = placement.X + offsetX,
                    Y = placement.Y + offsetY + (lineHeights[i] - placement.Height) / 2f,
                    Width = placement.Width,
                    Height = placement.Height,
                    Rotation = placement.Rotation,
                    Ink = placement.Ink,
                    Paper = placement.Paper,
                    Key = placement.Key,
                    PadLeft = placement.PadLeft,
                    PadTop = placement.PadTop,
                    PadRight = placement.PadRight,
                    PadBottom = placement.PadBottom,
                });
            }
        }

        return result;
    }

    private static float JitterPadding(Values v, long key, int id, float basePadding, float jitter)
        => Math.Max(0f, basePadding * (1f + (float)Signed(v.Seed, key, id) * jitter * 1.2f));

    private IDWriteTextFormat GetFormat(
        Dictionary<(string Font, float Size, bool Bold), IDWriteTextFormat> cache,
        string font,
        float size,
        bool bold)
    {
        var cacheKey = (font, size, bold);
        if (cache.TryGetValue(cacheKey, out var cached))
            return cached;

        var format = dwriteFactory.CreateTextFormat(
            font,
            bold ? FontWeight.Bold : FontWeight.Normal,
            FontStyle.Normal,
            FontStretch.Normal,
            size);
        transient.Add(format);
        cache[cacheKey] = format;
        return format;
    }

    private ID2D1CommandList RecordPapers(Values v, List<Placement> placements)
    {
        var ctx = devices.DeviceContext;
        var brushes = new Dictionary<Color4, ID2D1SolidColorBrush>();

        var list = ctx.CreateCommandList();
        transient.Add(list);

        ctx.Target = list;
        ctx.BeginDraw();
        ctx.Clear(null);
        ctx.DrawRectangle(new RawRectF(-1f, -1f, 1f, 1f), anchorBrush);

        foreach (var placement in placements)
        {
            var rect = GetPaperRect(placement);
            var brush = GetBrush(brushes, placement.Paper);

            ctx.Transform = GetRotation(placement, rect);

            var geometry = CreatePaperGeometry(rect, v, placement.Key);
            transient.Add(geometry);
            ctx.FillGeometry(geometry, brush);
        }

        ctx.Transform = Matrix3x2.Identity;
        ctx.EndDraw();
        ctx.Target = null;
        list.Close();

        return list;
    }

    private ID2D1CommandList RecordGlyphs(List<Placement> placements)
    {
        var ctx = devices.DeviceContext;
        var brushes = new Dictionary<Color4, ID2D1SolidColorBrush>();

        var list = ctx.CreateCommandList();
        transient.Add(list);

        var oldAntialiasMode = ctx.TextAntialiasMode;
        ctx.TextAntialiasMode = TextAntialiasMode.Grayscale;

        ctx.Target = list;
        ctx.BeginDraw();
        ctx.Clear(null);
        ctx.DrawRectangle(new RawRectF(-1f, -1f, 1f, 1f), anchorBrush);

        foreach (var placement in placements)
        {
            ctx.Transform = GetRotation(placement, GetPaperRect(placement));
            ctx.DrawTextLayout(
                new Vector2(placement.X, placement.Y),
                placement.Layout,
                GetBrush(brushes, placement.Ink));
        }

        ctx.Transform = Matrix3x2.Identity;
        ctx.EndDraw();
        ctx.Target = null;
        ctx.TextAntialiasMode = oldAntialiasMode;
        list.Close();

        return list;
    }

    private void DrawShadow(ID2D1DeviceContext ctx, ID2D1CommandList paperList, Values v)
    {
        var shadow = new Shadow(ctx)
        {
            BlurStandardDeviation = Math.Max(0f, v.ShadowBlur),
            Color = new Vector4(
                v.ShadowColor.R,
                v.ShadowColor.G,
                v.ShadowColor.B,
                Math.Clamp(v.ShadowOpacity, 0f, 1f)),
        };
        transient.Add(shadow);
        shadow.SetInput(0, paperList, true);

        ctx.DrawImage(shadow, new Vector2(v.ShadowOffsetX, v.ShadowOffsetY));
    }

    private void DrawGrain(ID2D1DeviceContext ctx, ID2D1CommandList paperList, Values v, List<Placement> placements)
    {
        var bounds = GetBounds(placements, v);
        var boundsWidth = bounds.Right - bounds.Left;
        var boundsHeight = bounds.Bottom - bounds.Top;
        if (boundsWidth <= 0 || boundsHeight <= 0)
            return;

        var frequency = Math.Clamp(v.GrainScale, 0.01f, 1f);

        var turbulence = new Turbulence(ctx)
        {
            BaseFrequency = new Vector2(frequency, frequency),
            NumOctaves = 1,
            Seed = (int)(v.Seed & 0xFFFF),
            Noise = TurbulenceNoise.FractalSum,
            Offset = new Vector2(bounds.Left, bounds.Top),
            Size = new Vector2(boundsWidth, boundsHeight),
        };
        transient.Add(turbulence);

        var grayscale = new Grayscale(ctx);
        transient.Add(grayscale);
        grayscale.SetInputEffect(0, turbulence);

        var opacity = new Opacity(ctx) { Value = Math.Clamp(v.GrainStrength, 0f, 1f) };
        transient.Add(opacity);
        opacity.SetInputEffect(0, grayscale);

        var alphaMask = new AlphaMask(ctx);
        transient.Add(alphaMask);
        alphaMask.SetInputEffect(0, opacity);
        alphaMask.SetInput(1, paperList, true);

        ctx.DrawImage(alphaMask);
    }

    #endregion

    #region 図形

    private static RawRectF GetPaperRect(Placement placement)
        => new(
            placement.X - placement.PadLeft,
            placement.Y - placement.PadTop,
            placement.X + placement.Width + placement.PadRight,
            placement.Y + placement.Height + placement.PadBottom);

    private static Matrix3x2 GetRotation(Placement placement, RawRectF rect)
    {
        var center = new Vector2((rect.Left + rect.Right) / 2f, (rect.Top + rect.Bottom) / 2f);
        return Matrix3x2.CreateRotation(placement.Rotation * MathF.PI / 180f, center);
    }

    private ID2D1PathGeometry CreatePaperGeometry(RawRectF rect, Values v, long key)
    {
        var jitter = (float)v.ShapeJitter;
        var width = rect.Right - rect.Left;
        var height = rect.Bottom - rect.Top;

        var cornerAmount = MathF.Min(width, height) * 0.22f * jitter;

        var corners = new Vector2[]
        {
            new(rect.Left, rect.Top),
            new(rect.Right, rect.Top),
            new(rect.Right, rect.Bottom),
            new(rect.Left, rect.Bottom),
        };
        for (var i = 0; i < corners.Length; i++)
        {
            corners[i] += new Vector2(
                (float)(Signed(v.Seed, key, 210 + i * 2) * cornerAmount),
                (float)(Signed(v.Seed, key, 211 + i * 2) * cornerAmount));
        }

        var outline = new List<Vector2>(8);
        for (var i = 0; i < corners.Length; i++)
        {
            var current = corners[i];
            var previous = corners[(i + 3) % corners.Length];
            var next = corners[(i + 1) % corners.Length];

            if (Unit(v.Seed, key, 220 + i) < jitter * 0.5)
            {
                var back = 0.12f + (float)Unit(v.Seed, key, 230 + i) * 0.28f;
                var forward = 0.12f + (float)Unit(v.Seed, key, 240 + i) * 0.28f;
                outline.Add(Vector2.Lerp(current, previous, back));
                outline.Add(Vector2.Lerp(current, next, forward));
            }
            else
            {
                outline.Add(current);
            }
        }

        var points = new List<Vector2>(outline.Count * 8);
        for (var i = 0; i < outline.Count; i++)
            AddEdge(points, outline[i], outline[(i + 1) % outline.Count], i);

        var geometry = devices.D2D.Factory.CreatePathGeometry();
        using var sink = geometry.Open();
        sink.BeginFigure(points[0], FigureBegin.Filled);
        sink.AddLines([.. points.Skip(1)]);
        sink.EndFigure(FigureEnd.Closed);
        sink.Close();

        return geometry;

        void AddEdge(List<Vector2> target, Vector2 from, Vector2 to, int edge)
        {
            if (v.TornAmount <= 0f)
            {
                target.Add(from);
                return;
            }

            var delta = to - from;
            var edgeLength = delta.Length();
            var count = Math.Clamp((int)(edgeLength / 6f), 2, 12);
            var normal = edgeLength > 0
                ? new Vector2(-delta.Y / edgeLength, delta.X / edgeLength)
                : Vector2.Zero;

            for (var i = 0; i < count; i++)
            {
                var t = (float)i / count;
                var offset = (float)(Signed(v.Seed, key, 300 + edge * 16 + i) * v.TornAmount);
                target.Add(from + delta * t + normal * offset);
            }
        }
    }

    private static RawRectF GetBounds(List<Placement> placements, Values v)
    {
        if (placements.Count == 0)
            return new RawRectF(0, 0, 0, 0);

        var left = float.MaxValue;
        var top = float.MaxValue;
        var right = float.MinValue;
        var bottom = float.MinValue;

        foreach (var placement in placements)
        {
            var rect = GetPaperRect(placement);
            var margin = MathF.Max(rect.Right - rect.Left, rect.Bottom - rect.Top) * 0.5f + v.TornAmount;
            left = MathF.Min(left, rect.Left - margin);
            top = MathF.Min(top, rect.Top - margin);
            right = MathF.Max(right, rect.Right + margin);
            bottom = MathF.Max(bottom, rect.Bottom + margin);
        }

        return new RawRectF(left, top, right, bottom);
    }

    private ID2D1SolidColorBrush GetBrush(Dictionary<Color4, ID2D1SolidColorBrush> cache, Color4 color)
    {
        if (cache.TryGetValue(color, out var cached))
            return cached;

        var brush = devices.DeviceContext.CreateSolidColorBrush(color);
        transient.Add(brush);
        cache[color] = brush;
        return brush;
    }

    #endregion

    #region 乱数

    private static double Unit(long seed, long key, int id)
        => StatelessRandom.GetDouble(seed, key, id);

    private static double Signed(long seed, long key, int id)
        => StatelessRandom.GetDouble(seed, key, id) * 2.0 - 1.0;

    #endregion

    private void DisposeTransient()
    {
        commandList = null;
        for (var i = transient.Count - 1; i >= 0; i--)
        {
            try
            {
                transient[i].Dispose();
            }
            catch
            {
                // ignored
            }
        }

        transient.Clear();
    }

    // ReSharper disable once UnusedParameter.Local
    private void Dispose(bool disposing)
    {
        if (disposedValue)
            return;

        DisposeTransient();
        disposer.Dispose();
        disposedValue = true;
    }

    // ReSharper disable once GCSuppressFinalizeForTypeWithoutDestructor
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
