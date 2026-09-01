using System.Windows.Media;
using YukkuriMovieMaker.Commons;

namespace YMM4RansomNote.Shapes;

public class FontEntry : Animatable
{
    public string Font
    {
        get;
        set => Set(ref field, value);
    } = "游ゴシック";

    public FontEntry()
    {
    }

    public FontEntry(string font)
    {
        Font = font;
    }

    protected override IEnumerable<IAnimatable> GetAnimatables() => [];
}

public class ColorEntry : Animatable
{
    public Color Color
    {
        get;
        set => Set(ref field, value);
    } = Colors.White;

    public ColorEntry()
    {
    }

    public ColorEntry(Color color)
    {
        Color = color;
    }

    protected override IEnumerable<IAnimatable> GetAnimatables() => [];
}
