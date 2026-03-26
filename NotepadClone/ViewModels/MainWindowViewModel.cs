using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace NotepadClone.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private string _savedText = string.Empty;

    [ObservableProperty]
    private string _documentText = string.Empty;

    [ObservableProperty]
    private string _title = "Untitled - Notepad Clone";

    [ObservableProperty]
    private string? _currentFilePath;

    [ObservableProperty]
    private bool _isModified;

    [ObservableProperty]
    private bool _wordWrap;

    [ObservableProperty]
    private bool _showStatusBar = true;

    [ObservableProperty]
    private int _zoomLevel = 100;

    [ObservableProperty]
    private string _statusText = "Ln 1, Col 1";

    [ObservableProperty]
    private bool _showFindPanel;

    [ObservableProperty]
    private bool _showReplaceRow;

    [ObservableProperty]
    private string _findText = string.Empty;

    [ObservableProperty]
    private string _replaceText = string.Empty;

    [ObservableProperty]
    private bool _matchCase;

    public TextWrapping TextWrappingMode =>
        WordWrap ? TextWrapping.Wrap : TextWrapping.NoWrap;

    public double EditorFontSize => 14.0 * ZoomLevel / 100.0;

    partial void OnDocumentTextChanged(string value)
    {
        IsModified = value != _savedText;
        UpdateTitle();
    }

    partial void OnWordWrapChanged(bool value)
    {
        OnPropertyChanged(nameof(TextWrappingMode));
    }

    partial void OnZoomLevelChanged(int value)
    {
        OnPropertyChanged(nameof(EditorFontSize));
    }

    public void NewDocument()
    {
        DocumentText = string.Empty;
        CurrentFilePath = null;
        _savedText = string.Empty;
        IsModified = false;
        UpdateTitle();
    }

    public void MarkAsSaved(string? filePath = null)
    {
        if (filePath != null)
            CurrentFilePath = filePath;
        _savedText = DocumentText;
        IsModified = false;
        UpdateTitle();
    }

    public void LoadDocument(string text, string filePath)
    {
        _savedText = text;
        DocumentText = text;
        CurrentFilePath = filePath;
        IsModified = false;
        UpdateTitle();
    }

    public void UpdateCursorPosition(int line, int column)
    {
        StatusText = $"Ln {line}, Col {column}";
    }

    private void UpdateTitle()
    {
        var fileName = CurrentFilePath != null
            ? System.IO.Path.GetFileName(CurrentFilePath)
            : "Untitled";
        Title = $"{(IsModified ? "*" : "")}{fileName} - Notepad Clone";
    }

    [RelayCommand]
    private void ZoomIn()
    {
        if (ZoomLevel < 500)
            ZoomLevel += 10;
    }

    [RelayCommand]
    private void ZoomOut()
    {
        if (ZoomLevel > 10)
            ZoomLevel -= 10;
    }

    [RelayCommand]
    private void ResetZoom()
    {
        ZoomLevel = 100;
    }
}
