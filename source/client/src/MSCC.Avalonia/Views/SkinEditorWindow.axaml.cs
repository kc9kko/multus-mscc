using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using MSCC.Avalonia.Skins;
using MSCC.Avalonia.ViewModels;

namespace MSCC.Avalonia.Views;

public partial class SkinEditorWindow : Window
{
    private readonly SkinEditorViewModel _vm;

    /// <summary>So the compiled XAML loader can see this type. Open the editor with a main view-model.</summary>
    public SkinEditorWindow() : this(null)
    {
    }

    public SkinEditorWindow(MainViewModel? main)
    {
        InitializeComponent();
        _vm = new SkinEditorViewModel(main);
        DataContext = _vm;
        _vm.PreviewChanged += ApplyPreview;
        _vm.PropertyChanged += OnVmPropertyChanged;
        Opened += (_, _) =>
        {
            ScreenFit.CapToWorkingArea(this);
            SyncBoxes(force: true);
            StatusLine.Text = _vm.StatusText;
            ApplyPreview();
        };
        Closed += (_, _) => _vm.RevertMainWindow();

        HueBox.LostFocus += (_, _) => Commit(HueBox, _vm.CommitHueText);
        SatBox.LostFocus += (_, _) => Commit(SatBox, _vm.CommitSatText);
        BriBox.LostFocus += (_, _) => Commit(BriBox, _vm.CommitBriText);
        HexBox.LostFocus += (_, _) => Commit(HexBox, _vm.CommitHex);
        HueBox.KeyDown += Box_OnKeyDown;
        SatBox.KeyDown += Box_OnKeyDown;
        BriBox.KeyDown += Box_OnKeyDown;
        HexBox.KeyDown += Box_OnKeyDown;
    }

    private void OnVmPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SkinEditorViewModel.StatusText))
            StatusLine.Text = _vm.StatusText;
        if (e.PropertyName is nameof(SkinEditorViewModel.HueText)
            or nameof(SkinEditorViewModel.SatText)
            or nameof(SkinEditorViewModel.BriText)
            or nameof(SkinEditorViewModel.HexText))
            SyncBoxes(force: false);
    }

    private void SyncBoxes(bool force)
    {
        SetBox(HueBox, _vm.HueText, force);
        SetBox(SatBox, _vm.SatText, force);
        SetBox(BriBox, _vm.BriText, force);
        SetBox(HexBox, _vm.HexText, force);
    }

    private static void SetBox(TextBox box, string text, bool force)
    {
        if (!force && box.IsFocused)
            return;
        if (box.Text != text)
            box.Text = text;
    }

    private void Box_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter && e.Key != Key.Return)
            return;
        if (sender is not TextBox box)
            return;
        CommitBox(box);
        e.Handled = true;
    }

    private void Commit(TextBox box, Action<string> commit)
    {
        commit(box.Text ?? "");
        SyncBoxes(force: true);
    }

    private void CommitBox(TextBox box)
    {
        if (box == HueBox) Commit(box, _vm.CommitHueText);
        else if (box == SatBox) Commit(box, _vm.CommitSatText);
        else if (box == BriBox) Commit(box, _vm.CommitBriText);
        else if (box == HexBox) Commit(box, _vm.CommitHex);
    }

    private void ApplyPreview()
    {
        var map = SkinManager.BuildResources(_vm.DraftSkin());
        var res = PreviewHost.Resources;
        foreach (var pair in map)
        {
            if (pair.Value is null)
            {
                res[pair.Key] = new DropShadowEffect
                {
                    OffsetX = 0,
                    OffsetY = 1,
                    BlurRadius = 0,
                    Opacity = 0,
                    Color = Colors.Black,
                };
            }
            else
            {
                res[pair.Key] = pair.Value;
            }
        }
    }

    private void Close_OnClick(object? sender, RoutedEventArgs e) => Close();
}
