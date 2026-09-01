using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Windows.Media;
using YMM4RansomNote.Editors;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Exo;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin.Shape;
using YukkuriMovieMaker.Project;

namespace YMM4RansomNote.Shapes;

public class RansomNoteParameter(SharedDataStore? sharedData) : ShapeParameterBase(sharedData)
{
    #region テキスト

    [Display(GroupName = "テキスト", Name = "文字", Description = "貼り付ける文字列。改行可。", Order = 100)]
    [TextEditor(AcceptsReturn = true)]
    public string Text
    {
        get;
        set => Set(ref field, value);
    } = "きりぬきもじ";

    [Display(GroupName = "テキスト", Name = "サイズ", Description = "文字の基準サイズ", Order = 101)]
    [AnimationSlider("F1", "px", 1, 200)]
    public Animation FontSize { get; } = new Animation(48, 1, 100000);

    [Display(GroupName = "テキスト", Name = "行間", Description = "行の高さに対する行送りの比率。100%で紙片の上下がぴったり接する", Order = 102)]
    [AnimationSlider("F0", "%", 50, 300)]
    public Animation LineHeight { get; } = new Animation(132, 0, 100000);

    [Display(GroupName = "テキスト", Name = "字間", Description = "紙片と紙片の隙間。0で隣の紙とぴったり接する", Order = 103)]
    [AnimationSlider("F1", "px", -20, 40)]
    public Animation LetterSpacing { get; } = new Animation(10, -100000, 100000);

    [Display(GroupName = "テキスト", Name = "行揃え", Description = "各行の水平方向の揃え方", Order = 104)]
    [EnumComboBox]
    public TextAlignmentType Alignment
    {
        get;
        set => Set(ref field, value);
    } = TextAlignmentType.Center;

    #endregion

    #region フォント

    [Display(GroupName = "フォント", Name = "候補", Description = "1文字ごとに抽選するフォント候補。同じフォントを複数入れると出現率が上がる。", Order = 200)]
    [FontListEditor]
    public ImmutableList<FontEntry> Fonts
    {
        get;
        set => Set(ref field, value);
    } =
    [
        new FontEntry("游明朝"),
        new FontEntry("游ゴシック"),
        new FontEntry("MS 明朝"),
        new FontEntry("MS ゴシック"),
        new FontEntry("メイリオ"),
        new FontEntry("BIZ UDPゴシック"),
    ];

    [Display(GroupName = "フォント", Name = "太字の割合", Description = "太字で組まれる文字の割合", Order = 206)]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation BoldRatio { get; } = new Animation(35, 0, 100);

    #endregion

    #region ばらつき

    [Display(GroupName = "ばらつき", Name = "シード", Description = "乱数の種。同じ値なら常に同じ貼り方になる", Order = 300)]
    [TextBoxSlider("F0", "", 0, 9999)]
    public double Seed
    {
        get;
        set => Set(ref field, value);
    }

    [Display(GroupName = "ばらつき", Name = "サイズ", Description = "基準サイズからの変動幅", Order = 301)]
    [AnimationSlider("F0", "%", 0, 50)]
    public Animation SizeJitter { get; } = new Animation(15, 0, 100);

    [Display(GroupName = "ばらつき", Name = "回転", Description = "紙片ごとの最大傾き", Order = 302)]
    [AnimationSlider("F1", "°", 0, 30)]
    public Animation RotationJitter { get; } = new Animation(8, 0, 180);

    [Display(GroupName = "ばらつき", Name = "縦ずれ", Description = "ベースラインの上下のばらつき", Order = 303)]
    [AnimationSlider("F1", "px", 0, 30)]
    public Animation BaselineJitter { get; } = new Animation(5, 0, 100000);

    [Display(GroupName = "ばらつき", Name = "横ずれ", Description = "字送りのばらつき", Order = 304)]
    [AnimationSlider("F1", "px", 0, 30)]
    public Animation SpacingJitter { get; } = new Animation(3, 0, 100000);

    #endregion

    #region 文字色

    [Display(GroupName = "文字色", Name = "インク", Description = "文字色の候補。1文字ごとにここから抽選する", Order = 400)]
    [ColorListEditor]
    public ImmutableList<ColorEntry> InkColors
    {
        get;
        set => Set(ref field, value);
    } =
    [
        new ColorEntry(Color.FromRgb(0x1A, 0x1A, 0x1A)),
        new ColorEntry(Color.FromRgb(0x33, 0x33, 0x33)),
    ];

    [Display(GroupName = "文字色", Name = "差し色", Description = "低確率で混ざる色（タブロイド見出しの赤など）", Order = 402)]
    [ColorPicker]
    public Color AccentColor
    {
        get;
        set => Set(ref field, value);
    } = Color.FromRgb(0xC0, 0x39, 0x2B);

    [Display(GroupName = "文字色", Name = "差し色の割合", Description = "差し色になる文字の割合", Order = 403)]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation AccentRatio { get; } = new Animation(8, 0, 100);

    #endregion

    #region 白抜き

    [Display(GroupName = "白抜き", Name = "割合", Description = "濃い紙に白い文字で刷られた活字が混ざる割合", Order = 450)]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation InvertRatio { get; } = new Animation(25, 0, 100);

    [Display(GroupName = "白抜き", Name = "紙色", Description = "白抜きのときの台紙の色", Order = 451)]
    [ColorPicker]
    public Color InvertPaperColor
    {
        get;
        set => Set(ref field, value);
    } = Color.FromRgb(0x8C, 0x8C, 0x8C);

    [Display(GroupName = "白抜き", Name = "文字色", Description = "白抜きのときの文字の色", Order = 452)]
    [ColorPicker]
    public Color InvertInkColor
    {
        get;
        set => Set(ref field, value);
    } = Color.FromRgb(0xF7, 0xF7, 0xF7);

    #endregion

    #region 台紙

    [Display(GroupName = "台紙", Name = "台紙を描く", Description = "文字の背後に紙片を描画する", Order = 500)]
    [ToggleSlider]
    public bool IsPaperEnabled
    {
        get;
        set => Set(ref field, value);
    } = true;

    [Display(GroupName = "台紙", Name = "紙色", Description = "台紙の色の候補。紙片ごとにここから抽選する", Order = 501)]
    [ColorListEditor]
    public ImmutableList<ColorEntry> PaperColors
    {
        get;
        set => Set(ref field, value);
    } =
    [
        new ColorEntry(Color.FromRgb(0xFF, 0xFF, 0xFF)),
        new ColorEntry(Color.FromRgb(0xF5, 0xF1, 0xE6)),
        new ColorEntry(Color.FromRgb(0xE3, 0xDD, 0xCB)),
    ];

    [Display(GroupName = "台紙", Name = "余白(横)", Description = "文字の左右に付く紙の幅", Order = 504)]
    [AnimationSlider("F1", "px", 0, 40)]
    public Animation PaperPaddingX { get; } = new Animation(6, 0, 100000);

    [Display(GroupName = "台紙", Name = "余白(縦)", Description = "文字の上下に付く紙の幅", Order = 505)]
    [AnimationSlider("F1", "px", 0, 40)]
    public Animation PaperPaddingY { get; } = new Animation(3, 0, 100000);

    [Display(GroupName = "台紙", Name = "形の乱れ", Description = "紙片ごとに四隅と余白をばらして、まっすぐ切れていない四角形にする量", Order = 506)]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation ShapeJitter { get; } = new Animation(45, 0, 100);

    [Display(GroupName = "台紙", Name = "ちぎれ", Description = "紙の縁を手でちぎったようにギザギザにする量", Order = 507)]
    [AnimationSlider("F1", "px", 0, 10)]
    public Animation TornAmount { get; } = new Animation(0, 0, 100000);

    #endregion

    #region 影

    [Display(GroupName = "影", Name = "影を描く", Description = "台紙の下に影を落として貼り付け感を出す", Order = 600)]
    [ToggleSlider]
    public bool IsShadowEnabled
    {
        get;
        set => Set(ref field, value);
    } = true;

    [Display(GroupName = "影", Name = "色", Description = "影の色", Order = 601)]
    [ColorPicker]
    public Color ShadowColor
    {
        get;
        set => Set(ref field, value);
    } = Color.FromRgb(0x00, 0x00, 0x00);

    [Display(GroupName = "影", Name = "ぼかし", Description = "影のぼかし量", Order = 602)]
    [AnimationSlider("F1", "px", 0, 20)]
    public Animation ShadowBlur { get; } = new Animation(3, 0, 100000);

    [Display(GroupName = "影", Name = "濃さ", Description = "影の不透明度", Order = 603)]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation ShadowOpacity { get; } = new Animation(45, 0, 100);

    [Display(GroupName = "影", Name = "X", Description = "影の横方向のずれ", Order = 604)]
    [AnimationSlider("F1", "px", -20, 20)]
    public Animation ShadowOffsetX { get; } = new Animation(2, -100000, 100000);

    [Display(GroupName = "影", Name = "Y", Description = "影の縦方向のずれ", Order = 605)]
    [AnimationSlider("F1", "px", -20, 20)]
    public Animation ShadowOffsetY { get; } = new Animation(3, -100000, 100000);

    #endregion

    #region 質感

    [Display(GroupName = "質感", Name = "粒状ノイズ", Description = "台紙に印刷・コピーのざらつきを重ねる", Order = 700)]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation GrainStrength { get; } = new Animation(20, 0, 100);

    [Display(GroupName = "質感", Name = "ノイズの細かさ", Description = "値が大きいほど粒が細かくなる", Order = 701)]
    [AnimationSlider("F2", "", 0.05, 1)]
    public Animation GrainScale { get; } = new Animation(0.5, 0.01, 10);

    #endregion

    public RansomNoteParameter()
        : this(null)
    {
    }

    public override IShapeSource CreateShapeSource(IGraphicsDevicesAndContext devices)
        => new RansomNoteShapeSource(devices, this);

    public override IEnumerable<string> CreateShapeItemExoFilter(int keyFrameIndex, ExoOutputDescription desc)
        => [];

    public override IEnumerable<string> CreateMaskExoFilter(int keyFrameIndex, ExoOutputDescription desc, ShapeMaskExoOutputDescription shapeMaskParameters)
        => [];

    protected override IEnumerable<IAnimatable> GetAnimatables() =>
    [
        .. Fonts,
        .. InkColors,
        .. PaperColors,
        FontSize,
        LineHeight,
        LetterSpacing,
        BoldRatio,
        SizeJitter,
        RotationJitter,
        BaselineJitter,
        SpacingJitter,
        AccentRatio,
        InvertRatio,
        PaperPaddingX,
        PaperPaddingY,
        ShapeJitter,
        TornAmount,
        ShadowBlur,
        ShadowOpacity,
        ShadowOffsetX,
        ShadowOffsetY,
        GrainStrength,
        GrainScale,
    ];

    protected override void LoadSharedData(SharedDataStore store)
        => store.Load<SharedData>()?.ApplyTo(this);

    protected override void SaveSharedData(SharedDataStore store)
        => store.Save(new SharedData(this));

    private class SharedData
    {
        public Animation FontSize { get; } = new Animation(48, 1, 100000);
        public Animation LineHeight { get; } = new Animation(132, 0, 100000);
        public Animation LetterSpacing { get; } = new Animation(10, -100000, 100000);
        public TextAlignmentType Alignment { get; set; }
        public ImmutableList<FontEntry> Fonts { get; set; } = [];
        public Animation BoldRatio { get; } = new Animation(35, 0, 100);
        public double Seed { get; set; }
        public Animation SizeJitter { get; } = new Animation(15, 0, 100);
        public Animation RotationJitter { get; } = new Animation(8, 0, 180);
        public Animation BaselineJitter { get; } = new Animation(5, 0, 100000);
        public Animation SpacingJitter { get; } = new Animation(3, 0, 100000);
        public ImmutableList<ColorEntry> InkColors { get; set; } = [];
        public Color AccentColor { get; set; }
        public Animation AccentRatio { get; } = new Animation(8, 0, 100);
        public Animation InvertRatio { get; } = new Animation(25, 0, 100);
        public Color InvertPaperColor { get; set; }
        public Color InvertInkColor { get; set; }
        public bool IsPaperEnabled { get; set; }
        public ImmutableList<ColorEntry> PaperColors { get; set; } = [];
        public Animation PaperPaddingX { get; } = new Animation(6, 0, 100000);
        public Animation PaperPaddingY { get; } = new Animation(3, 0, 100000);
        public Animation ShapeJitter { get; } = new Animation(45, 0, 100);
        public Animation TornAmount { get; } = new Animation(0, 0, 100000);
        public bool IsShadowEnabled { get; set; }
        public Color ShadowColor { get; set; }
        public Animation ShadowBlur { get; } = new Animation(3, 0, 100000);
        public Animation ShadowOpacity { get; } = new Animation(45, 0, 100);
        public Animation ShadowOffsetX { get; } = new Animation(2, -100000, 100000);
        public Animation ShadowOffsetY { get; } = new Animation(3, -100000, 100000);
        public Animation GrainStrength { get; } = new Animation(20, 0, 100);
        public Animation GrainScale { get; } = new Animation(0.5, 0.01, 10);

        public SharedData()
        {
        }

        public SharedData(RansomNoteParameter parameter)
        {
            FontSize.CopyFrom(parameter.FontSize);
            LineHeight.CopyFrom(parameter.LineHeight);
            LetterSpacing.CopyFrom(parameter.LetterSpacing);
            Alignment = parameter.Alignment;
            Fonts = [.. parameter.Fonts.Select(x => new FontEntry(x.Font))];
            BoldRatio.CopyFrom(parameter.BoldRatio);
            Seed = parameter.Seed;
            SizeJitter.CopyFrom(parameter.SizeJitter);
            RotationJitter.CopyFrom(parameter.RotationJitter);
            BaselineJitter.CopyFrom(parameter.BaselineJitter);
            SpacingJitter.CopyFrom(parameter.SpacingJitter);
            InkColors = [.. parameter.InkColors.Select(x => new ColorEntry(x.Color))];
            AccentColor = parameter.AccentColor;
            AccentRatio.CopyFrom(parameter.AccentRatio);
            InvertRatio.CopyFrom(parameter.InvertRatio);
            InvertPaperColor = parameter.InvertPaperColor;
            InvertInkColor = parameter.InvertInkColor;
            IsPaperEnabled = parameter.IsPaperEnabled;
            PaperColors = [.. parameter.PaperColors.Select(x => new ColorEntry(x.Color))];
            PaperPaddingX.CopyFrom(parameter.PaperPaddingX);
            PaperPaddingY.CopyFrom(parameter.PaperPaddingY);
            ShapeJitter.CopyFrom(parameter.ShapeJitter);
            TornAmount.CopyFrom(parameter.TornAmount);
            IsShadowEnabled = parameter.IsShadowEnabled;
            ShadowColor = parameter.ShadowColor;
            ShadowBlur.CopyFrom(parameter.ShadowBlur);
            ShadowOpacity.CopyFrom(parameter.ShadowOpacity);
            ShadowOffsetX.CopyFrom(parameter.ShadowOffsetX);
            ShadowOffsetY.CopyFrom(parameter.ShadowOffsetY);
            GrainStrength.CopyFrom(parameter.GrainStrength);
            GrainScale.CopyFrom(parameter.GrainScale);
        }

        public void ApplyTo(RansomNoteParameter parameter)
        {
            parameter.FontSize.CopyFrom(FontSize);
            parameter.LineHeight.CopyFrom(LineHeight);
            parameter.LetterSpacing.CopyFrom(LetterSpacing);
            parameter.Alignment = Alignment;
            if (!Fonts.IsEmpty)
                parameter.Fonts = [.. Fonts.Select(x => new FontEntry(x.Font))];
            parameter.BoldRatio.CopyFrom(BoldRatio);
            parameter.Seed = Seed;
            parameter.SizeJitter.CopyFrom(SizeJitter);
            parameter.RotationJitter.CopyFrom(RotationJitter);
            parameter.BaselineJitter.CopyFrom(BaselineJitter);
            parameter.SpacingJitter.CopyFrom(SpacingJitter);
            if (!InkColors.IsEmpty)
                parameter.InkColors = [.. InkColors.Select(x => new ColorEntry(x.Color))];
            parameter.AccentColor = AccentColor;
            parameter.AccentRatio.CopyFrom(AccentRatio);
            parameter.InvertRatio.CopyFrom(InvertRatio);
            parameter.InvertPaperColor = InvertPaperColor;
            parameter.InvertInkColor = InvertInkColor;
            parameter.IsPaperEnabled = IsPaperEnabled;
            if (!PaperColors.IsEmpty)
                parameter.PaperColors = [.. PaperColors.Select(x => new ColorEntry(x.Color))];
            parameter.PaperPaddingX.CopyFrom(PaperPaddingX);
            parameter.PaperPaddingY.CopyFrom(PaperPaddingY);
            parameter.ShapeJitter.CopyFrom(ShapeJitter);
            parameter.TornAmount.CopyFrom(TornAmount);
            parameter.IsShadowEnabled = IsShadowEnabled;
            parameter.ShadowColor = ShadowColor;
            parameter.ShadowBlur.CopyFrom(ShadowBlur);
            parameter.ShadowOpacity.CopyFrom(ShadowOpacity);
            parameter.ShadowOffsetX.CopyFrom(ShadowOffsetX);
            parameter.ShadowOffsetY.CopyFrom(ShadowOffsetY);
            parameter.GrainStrength.CopyFrom(GrainStrength);
            parameter.GrainScale.CopyFrom(GrainScale);
        }
    }
}
