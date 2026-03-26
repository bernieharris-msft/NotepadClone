using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using NotepadClone.ViewModels;

namespace NotepadClone.Views;

public partial class MainWindow : Window
{
    private MainWindowViewModel ViewModel => (MainWindowViewModel)DataContext!;
    private int _findIndex;
    private bool _isClosingConfirmed;

    public MainWindow()
    {
        InitializeComponent();
        Editor.PropertyChanged += (_, e) =>
        {
            if (e.Property.Name == nameof(TextBox.CaretIndex))
                UpdateCursorPosition();
        };
        Editor.GotFocus += (_, _) => UpdateCursorPosition();

        PointerWheelChanged += OnPointerWheelChanged;
        Closing += OnWindowClosing;
    }

    private void UpdateCursorPosition()
    {
        var text = Editor.Text ?? string.Empty;
        var caret = Math.Min(Editor.CaretIndex, text.Length);
        var textUpToCaret = text[..caret];
        var line = textUpToCaret.Count(c => c == '\n') + 1;
        var lastNewLine = textUpToCaret.LastIndexOf('\n');
        var column = caret - (lastNewLine >= 0 ? lastNewLine : 0);
        ViewModel.UpdateCursorPosition(line, column);
    }

    // ── File operations ──

    private async void OnNew(object? sender, RoutedEventArgs e)
    {
        if (!await PromptSaveIfModified()) return;
        ViewModel.NewDocument();
        _findIndex = 0;
        Editor.Focus();
    }

    private async void OnOpen(object? sender, RoutedEventArgs e)
    {
        if (!await PromptSaveIfModified()) return;

        var storage = GetTopLevel(this)?.StorageProvider;
        if (storage == null) return;

        var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Text Files") { Patterns = new[] { "*.txt" } },
                new FilePickerFileType("All Files") { Patterns = new[] { "*" } }
            }
        });

        if (files.Count == 0) return;

        var file = files[0];
        var path = file.TryGetLocalPath();
        if (path == null) return;

        var text = await File.ReadAllTextAsync(path);
        ViewModel.LoadDocument(text, path);
        _findIndex = 0;
        Editor.Focus();
    }

    private async void OnSave(object? sender, RoutedEventArgs e)
    {
        await SaveDocument();
    }

    private async void OnSaveAs(object? sender, RoutedEventArgs e)
    {
        await SaveDocumentAs();
    }

    private async void OnExit(object? sender, RoutedEventArgs e)
    {
        if (!await PromptSaveIfModified()) return;
        Close();
    }

    private async Task<bool> SaveDocument()
    {
        if (ViewModel.CurrentFilePath != null)
        {
            await File.WriteAllTextAsync(ViewModel.CurrentFilePath, ViewModel.DocumentText);
            ViewModel.MarkAsSaved();
            return true;
        }
        return await SaveDocumentAs();
    }

    private async Task<bool> SaveDocumentAs()
    {
        var storage = GetTopLevel(this)?.StorageProvider;
        if (storage == null) return false;

        var file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save As",
            DefaultExtension = "txt",
            SuggestedFileName = ViewModel.CurrentFilePath != null
                ? Path.GetFileName(ViewModel.CurrentFilePath)
                : "Untitled.txt",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("Text Files") { Patterns = new[] { "*.txt" } },
                new FilePickerFileType("All Files") { Patterns = new[] { "*" } }
            }
        });

        if (file == null) return false;

        var path = file.TryGetLocalPath();
        if (path == null) return false;

        await File.WriteAllTextAsync(path, ViewModel.DocumentText);
        ViewModel.MarkAsSaved(path);
        return true;
    }

    private async Task<bool> PromptSaveIfModified()
    {
        if (!ViewModel.IsModified) return true;

        var fileName = ViewModel.CurrentFilePath != null
            ? Path.GetFileName(ViewModel.CurrentFilePath)
            : "Untitled";

        var dialog = new Window
        {
            Title = "Notepad Clone",
            Width = 400,
            Height = 160,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            Content = new StackPanel
            {
                Margin = new Avalonia.Thickness(20),
                Spacing = 16,
                Children =
                {
                    new TextBlock
                    {
                        Text = $"Do you want to save changes to {fileName}?",
                        TextWrapping = Avalonia.Media.TextWrapping.Wrap
                    },
                    new StackPanel
                    {
                        Orientation = Avalonia.Layout.Orientation.Horizontal,
                        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
                        Spacing = 8,
                        Children =
                        {
                            CreateDialogButton("Save", "save"),
                            CreateDialogButton("Don't Save", "discard"),
                            CreateDialogButton("Cancel", "cancel")
                        }
                    }
                }
            }
        };

        var result = await dialog.ShowDialog<string?>(this);

        if (result == "save")
            return await SaveDocument();
        if (result == "discard")
            return true;
        return false; // cancel
    }

    private Button CreateDialogButton(string text, string result)
    {
        var button = new Button { Content = text, MinWidth = 80 };
        button.Click += (_, _) =>
        {
            if (button.GetVisualRoot() is Window w)
                w.Close(result);
        };
        return button;
    }

    // ── Edit operations ──

    private void OnUndo(object? sender, RoutedEventArgs e)
    {
        Editor.Undo();
        Editor.Focus();
    }

    private void OnCut(object? sender, RoutedEventArgs e)
    {
        Editor.Cut();
        Editor.Focus();
    }

    private void OnCopy(object? sender, RoutedEventArgs e)
    {
        Editor.Copy();
        Editor.Focus();
    }

    private void OnPaste(object? sender, RoutedEventArgs e)
    {
        Editor.Paste();
        Editor.Focus();
    }

    private void OnDelete(object? sender, RoutedEventArgs e)
    {
        if (Editor.SelectionStart != Editor.SelectionEnd)
        {
            var start = Math.Min(Editor.SelectionStart, Editor.SelectionEnd);
            var end = Math.Max(Editor.SelectionStart, Editor.SelectionEnd);
            var text = ViewModel.DocumentText;
            ViewModel.DocumentText = text[..start] + text[end..];
            Editor.CaretIndex = start;
        }
        Editor.Focus();
    }

    private void OnSelectAll(object? sender, RoutedEventArgs e)
    {
        Editor.SelectAll();
        Editor.Focus();
    }

    private void OnDateTime(object? sender, RoutedEventArgs e)
    {
        var dateTime = DateTime.Now.ToString("h:mm tt M/d/yyyy");
        var caret = Editor.CaretIndex;
        var text = ViewModel.DocumentText;
        ViewModel.DocumentText = text[..caret] + dateTime + text[caret..];
        Editor.CaretIndex = caret + dateTime.Length;
        Editor.Focus();
    }

    // ── Find/Replace ──

    private void OnFind(object? sender, RoutedEventArgs e)
    {
        ViewModel.ShowFindPanel = true;
        ViewModel.ShowReplaceRow = false;
        FindTextBox.Focus();
        FindTextBox.SelectAll();
    }

    private void OnReplace(object? sender, RoutedEventArgs e)
    {
        ViewModel.ShowFindPanel = true;
        ViewModel.ShowReplaceRow = true;
        FindTextBox.Focus();
        FindTextBox.SelectAll();
    }

    private void OnCloseFindPanel(object? sender, RoutedEventArgs e)
    {
        ViewModel.ShowFindPanel = false;
        Editor.Focus();
    }

    private void OnFindNext(object? sender, RoutedEventArgs e)
    {
        var searchText = ViewModel.FindText;
        if (string.IsNullOrEmpty(searchText)) return;

        var text = ViewModel.DocumentText;
        var comparison = ViewModel.MatchCase
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;

        var startIndex = Math.Min(_findIndex, text.Length);
        var index = text.IndexOf(searchText, startIndex, comparison);

        if (index < 0 && startIndex > 0)
            index = text.IndexOf(searchText, 0, comparison); // wrap around

        if (index >= 0)
        {
            Editor.SelectionStart = index;
            Editor.SelectionEnd = index + searchText.Length;
            Editor.CaretIndex = index + searchText.Length;
            _findIndex = index + searchText.Length;
            Editor.Focus();
        }
    }

    private void OnReplaceOne(object? sender, RoutedEventArgs e)
    {
        var searchText = ViewModel.FindText;
        var replaceText = ViewModel.ReplaceText;
        if (string.IsNullOrEmpty(searchText)) return;

        var comparison = ViewModel.MatchCase
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;

        var selectedText = ViewModel.DocumentText.Substring(
            Editor.SelectionStart,
            Editor.SelectionEnd - Editor.SelectionStart);

        if (selectedText.Equals(searchText, comparison))
        {
            var start = Editor.SelectionStart;
            ViewModel.DocumentText = ViewModel.DocumentText[..start]
                + replaceText
                + ViewModel.DocumentText[Editor.SelectionEnd..];
            Editor.CaretIndex = start + replaceText.Length;
            _findIndex = start + replaceText.Length;
        }

        OnFindNext(sender, e);
    }

    private void OnReplaceAll(object? sender, RoutedEventArgs e)
    {
        var searchText = ViewModel.FindText;
        var replaceText = ViewModel.ReplaceText;
        if (string.IsNullOrEmpty(searchText)) return;

        var comparison = ViewModel.MatchCase
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;

        var text = ViewModel.DocumentText;
        var result = new System.Text.StringBuilder();
        var i = 0;

        while (i < text.Length)
        {
            var index = text.IndexOf(searchText, i, comparison);
            if (index < 0)
            {
                result.Append(text[i..]);
                break;
            }
            result.Append(text[i..index]);
            result.Append(replaceText);
            i = index + searchText.Length;
        }

        ViewModel.DocumentText = result.ToString();
        Editor.Focus();
    }

    // ── Go To Line ──

    private async void OnGoTo(object? sender, RoutedEventArgs e)
    {
        var lineCount = ViewModel.DocumentText.Count(c => c == '\n') + 1;

        var inputBox = new TextBox
        {
            Watermark = $"Line number (1-{lineCount})",
            Margin = new Avalonia.Thickness(0, 0, 0, 8)
        };

        var okButton = new Button { Content = "Go To", MinWidth = 80, IsDefault = true };
        var cancelButton = new Button { Content = "Cancel", MinWidth = 80 };

        var dialog = new Window
        {
            Title = "Go To Line",
            Width = 300,
            Height = 160,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            Content = new StackPanel
            {
                Margin = new Avalonia.Thickness(20),
                Spacing = 8,
                Children =
                {
                    new TextBlock { Text = "Line number:" },
                    inputBox,
                    new StackPanel
                    {
                        Orientation = Avalonia.Layout.Orientation.Horizontal,
                        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
                        Spacing = 8,
                        Children = { okButton, cancelButton }
                    }
                }
            }
        };

        okButton.Click += (_, _) => dialog.Close(inputBox.Text);
        cancelButton.Click += (_, _) => dialog.Close(null);

        var result = await dialog.ShowDialog<string?>(this);

        if (int.TryParse(result, out var targetLine) && targetLine >= 1 && targetLine <= lineCount)
        {
            var text = ViewModel.DocumentText;
            var currentLine = 1;
            var position = 0;
            while (currentLine < targetLine && position < text.Length)
            {
                if (text[position] == '\n') currentLine++;
                position++;
            }
            Editor.CaretIndex = position;
            Editor.Focus();
        }
    }

    // ── Format ──

    private void OnWordWrap(object? sender, RoutedEventArgs e)
    {
        ViewModel.WordWrap = !ViewModel.WordWrap;
    }

    // ── View ──

    private void OnToggleStatusBar(object? sender, RoutedEventArgs e)
    {
        ViewModel.ShowStatusBar = !ViewModel.ShowStatusBar;
    }

    // ── Zoom via Ctrl+Scroll ──

    private void OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            if (e.Delta.Y > 0)
                ViewModel.ZoomInCommand.Execute(null);
            else if (e.Delta.Y < 0)
                ViewModel.ZoomOutCommand.Execute(null);
            e.Handled = true;
        }
    }

    // ── Window closing ──

    private async void OnWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_isClosingConfirmed) return;

        if (ViewModel.IsModified)
        {
            e.Cancel = true;
            if (await PromptSaveIfModified())
            {
                _isClosingConfirmed = true;
                Close();
            }
        }
    }
}