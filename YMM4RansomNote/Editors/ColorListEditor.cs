using System.Collections.Immutable;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using YMM4RansomNote.Shapes;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Views.Converters;

namespace YMM4RansomNote.Editors;

public class ColorListEditor : PaletteListEditor
{
    public static readonly DependencyProperty ColorsProperty = DependencyProperty.Register(
        nameof(Colors),
        typeof(ImmutableList<ColorEntry>),
        typeof(ColorListEditor),
        new FrameworkPropertyMetadata(
            ImmutableList<ColorEntry>.Empty,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            (sender, _) => ((ColorListEditor)sender).RebuildRows()));

    public ImmutableList<ColorEntry> Colors
    {
        get => (ImmutableList<ColorEntry>)GetValue(ColorsProperty);
        set => SetValue(ColorsProperty, value);
    }

    protected override int Count => Colors.Count;

    protected override void AddItem()
        => Colors = Colors.Add(new ColorEntry(Colors.Count > 0 ? Colors[^1].Color : System.Windows.Media.Colors.White));

    protected override void RemoveItem(int index)
        => Colors = Colors.RemoveAt(index);

    protected override FrameworkElement CreateItemEditor(int index)
    {
        var picker = new ColorPicker();
        BindingOperations.SetBinding(
            picker,
            ColorPicker.ValueProperty,
            new Binding(nameof(ColorEntry.Color))
            {
                Source = Colors[index],
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            });
        return picker;
    }
}

public sealed class ColorListEditorAttribute : PropertyEditorAttribute2
{
    public ColorListEditorAttribute()
    {
        PropertyEditorSize = PropertyEditorSize.FullWidth;
    }

    public override FrameworkElement Create() => new ColorListEditor();

    public override void SetBindings(FrameworkElement control, ItemProperty[] itemProperties)
    {
        var editor = control as ColorListEditor
            ?? throw new ArgumentException("control is not ColorListEditor", nameof(control));
        editor.SetBinding(ColorListEditor.ColorsProperty, ItemPropertiesBinding.Create2(itemProperties));
    }

    public override void ClearBindings(FrameworkElement control)
        => BindingOperations.ClearBinding(control, ColorListEditor.ColorsProperty);
}
