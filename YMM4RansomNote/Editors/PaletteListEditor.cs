using System.Windows;
using System.Windows.Controls;
using YukkuriMovieMaker.Commons;

namespace YMM4RansomNote.Editors;

public abstract class PaletteListEditor : UserControl, IPropertyEditorControl
{
    private readonly StackPanel rows = new();

    public event EventHandler? BeginEdit;

    public event EventHandler? EndEdit;

    protected PaletteListEditor()
    {
        var addButton = new Button
        {
            Content = "＋ 追加",
            Padding = new Thickness(8, 2, 8, 2),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 4, 0, 0),
        };
        addButton.Click += (_, _) => Edit(AddItem);

        var root = new StackPanel();
        root.Children.Add(rows);
        root.Children.Add(addButton);
        Content = root;
    }

    protected abstract int Count { get; }

    protected abstract void AddItem();

    protected abstract void RemoveItem(int index);

    protected abstract FrameworkElement CreateItemEditor(int index);

    protected void Edit(Action action)
    {
        BeginEdit?.Invoke(this, EventArgs.Empty);
        action();
        EndEdit?.Invoke(this, EventArgs.Empty);
    }

    protected void RebuildRows()
    {
        rows.Children.Clear();

        for (var i = 0; i < Count; i++)
        {
            var index = i;

            var editor = CreateItemEditor(index);
            if (editor is IPropertyEditorControl child)
            {
                child.BeginEdit += (_, e) => BeginEdit?.Invoke(this, e);
                child.EndEdit += (_, e) => EndEdit?.Invoke(this, e);
            }

            Grid.SetColumn(editor, 0);

            var removeButton = new Button
            {
                Content = "×",
                Width = 24,
                Margin = new Thickness(4, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                IsEnabled = Count > 1,
                ToolTip = "この候補を削除",
            };
            removeButton.Click += (_, _) => Edit(() => RemoveItem(index));
            Grid.SetColumn(removeButton, 1);

            var row = new Grid { Margin = new Thickness(0, 0, 0, 2) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.Children.Add(editor);
            row.Children.Add(removeButton);

            rows.Children.Add(row);
        }
    }
}
