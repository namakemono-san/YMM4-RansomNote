using System.Collections.Immutable;
using System.Windows;
using System.Windows.Data;
using YMM4RansomNote.Shapes;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Views.Converters;

namespace YMM4RansomNote.Editors;

public class FontListEditor : PaletteListEditor
{
    public static readonly DependencyProperty FontsProperty = DependencyProperty.Register(
        nameof(Fonts),
        typeof(ImmutableList<FontEntry>),
        typeof(FontListEditor),
        new FrameworkPropertyMetadata(
            ImmutableList<FontEntry>.Empty,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            (sender, _) => ((FontListEditor)sender).RebuildRows()));

    public ImmutableList<FontEntry> Fonts
    {
        get => (ImmutableList<FontEntry>)GetValue(FontsProperty);
        set => SetValue(FontsProperty, value);
    }

    protected override int Count => Fonts.Count;

    protected override void AddItem()
        => Fonts = Fonts.Add(new FontEntry(Fonts.Count > 0 ? Fonts[^1].Font : "游ゴシック"));

    protected override void RemoveItem(int index)
        => Fonts = Fonts.RemoveAt(index);

    protected override FrameworkElement CreateItemEditor(int index)
    {
        var comboBox = new FontComboBox();
        BindingOperations.SetBinding(
            comboBox,
            FontComboBox.FontProperty,
            new Binding(nameof(FontEntry.Font))
            {
                Source = Fonts[index],
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            });
        return comboBox;
    }
}

public class FontListEditorAttribute : PropertyEditorAttribute2
{
    public FontListEditorAttribute()
    {
        PropertyEditorSize = PropertyEditorSize.FullWidth;
    }

    public override FrameworkElement Create() => new FontListEditor();

    public override void SetBindings(FrameworkElement control, ItemProperty[] itemProperties)
    {
        var editor = control as FontListEditor
            ?? throw new ArgumentException("control is not FontListEditor", nameof(control));
        editor.SetBinding(FontListEditor.FontsProperty, ItemPropertiesBinding.Create2(itemProperties));
    }

    public override void ClearBindings(FrameworkElement control)
        => BindingOperations.ClearBinding(control, FontListEditor.FontsProperty);
}
