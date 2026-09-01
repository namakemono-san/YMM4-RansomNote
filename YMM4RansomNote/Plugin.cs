using YMM4RansomNote.Shapes;
using YukkuriMovieMaker.Plugin;
using YukkuriMovieMaker.Plugin.Shape;
using YukkuriMovieMaker.Project;

namespace YMM4RansomNote;

[PluginDetails(AuthorName = "namakemono-san", ContentId = "")]
public class Plugin : IShapePlugin
{
    public string Name => "切り抜き文字";

    public bool IsExoShapeSupported => false;

    public bool IsExoMaskSupported => false;

    public string DefaultGroupName => "テキスト";

    public int DefaultOrder => 10000;

    public IShapeParameter CreateShapeParameter(SharedDataStore? sharedData)
        => new RansomNoteParameter(sharedData);
}
