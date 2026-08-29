using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace EDU_tool;

public partial class MainWindow : Window
{
    private readonly EduFileService _eduService = new();
    private readonly AppSettings _savedSettings;
    private readonly List<string> _eduFiles = [];
    private string? _resultDirectory;
    private int _selectedCavalryCount;
    private int _selectedRomanCostUnitCount;

    public MainWindow()
    {
        InitializeComponent();
        _savedSettings = AppSettingsStore.Load();
        RecruitmentMultiplier.Value = _savedSettings.RecruitmentMultiplier;
        MinimumRecruitmentCost.Value = _savedSettings.MinimumRecruitmentCost;
        UpkeepMultiplier.Value = _savedSettings.UpkeepMultiplier;
        MinimumUpkeep.Value = _savedSettings.MinimumUpkeep;
        RomanRecruitmentMultiplier.Value = _savedSettings.RomanRecruitmentMultiplier;
        RomanUpkeepMultiplier.Value = _savedSettings.RomanUpkeepMultiplier;
        IncludeRomanCostUnitsCheckBox.IsChecked = _savedSettings.IncludeRomanCostUnits;
        UpdateRomanFieldsState();
        Opened += MainWindow_OnOpened;
        Closing += (_, _) => SaveSettings();
    }

    private async void MainWindow_OnOpened(object? sender, EventArgs e)
    {
        Opened -= MainWindow_OnOpened;
        if (string.IsNullOrWhiteSpace(_savedSettings.GameFolder) || !Directory.Exists(_savedSettings.GameFolder))
            return;

        GameFolderTextBox.Text = _savedSettings.GameFolder;
        await FindEduFilesAsync(_savedSettings.GameFolder);
        if (!string.IsNullOrWhiteSpace(_savedSettings.EduFile))
        {
            var index = _eduFiles.FindIndex(path => string.Equals(path, _savedSettings.EduFile, StringComparison.OrdinalIgnoreCase));
            if (index >= 0) EduFileComboBox.SelectedIndex = index;
        }
    }

    private async void BrowseButton_OnClick(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "Выберите папку Rome Remastered", AllowMultiple = false });
        if (folders.Count == 0) return;
        var path = folders[0].TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(path)) { ShowError("Не удалось получить локальный путь к папке."); return; }
        GameFolderTextBox.Text = path;
        await FindEduFilesAsync(path);
    }

    private async Task FindEduFilesAsync(string root)
    {
        SetBusy(true, "Ищу export_descr_unit.txt…"); ResultPanel.IsVisible = false;
        try
        {
            var files = await Task.Run(() => _eduService.FindEduFiles(root));
            _eduFiles.Clear(); _eduFiles.AddRange(files);
            EduFileComboBox.ItemsSource = _eduFiles.Select(p => Path.GetRelativePath(root, p)).ToList();
            EduFileComboBox.SelectedIndex = _eduFiles.Count > 0 ? 0 : -1;
            if (_eduFiles.Count == 0) ShowError("Файл export_descr_unit.txt в выбранной папке не найден.");
        }
        catch (Exception ex) { ShowError($"Ошибка поиска: {ex.Message}"); }
        finally { SetBusy(false); }
    }

    private async void EduFileComboBox_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        CreateCopyButton.IsEnabled = false;
        _selectedCavalryCount = 0;
        _selectedRomanCostUnitCount = 0;
        var path = SelectedEduPath; if (path is null) return;
        try
        {
            var counts = await Task.Run(() => (
                Cavalry: _eduService.CountCavalryUnits(path),
                Roman: _eduService.CountRomanCostUnits(path)));
            _selectedCavalryCount = counts.Cavalry;
            _selectedRomanCostUnitCount = counts.Roman;
            StatusTextBlock.Foreground = Avalonia.Media.Brushes.LightGray;
            UpdateSelectionStatus();
            UpdateCreateButtonState();
        }
        catch (Exception ex) { ShowError($"Не удалось прочитать EDU-файл: {ex.Message}"); }
    }

    private async void CreateCopyButton_OnClick(object? sender, RoutedEventArgs e)
    {
        var source = SelectedEduPath; if (source is null) return;
        // Avalonia controls belong to the UI thread. Read their values before
        // starting file processing on a worker thread.
        var recruitmentMultiplier = RecruitmentMultiplier.Value ?? 1m;
        var minimumRecruitmentCost = decimal.ToInt32(MinimumRecruitmentCost.Value ?? 0m);
        var upkeepMultiplier = UpkeepMultiplier.Value ?? 1m;
        var minimumUpkeep = decimal.ToInt32(MinimumUpkeep.Value ?? 0m);
        var includeRomanCostUnits = IncludeRomanCostUnitsCheckBox.IsChecked == true;
        var romanRecruitmentMultiplier = RomanRecruitmentMultiplier.Value ?? 1m;
        var romanUpkeepMultiplier = RomanUpkeepMultiplier.Value ?? 1m;
        SetBusy(true, "Создаю локальную копию…"); ResultPanel.IsVisible = false;
        try
        {
            var result = await Task.Run(() => _eduService.CreateModifiedCopy(
                source, recruitmentMultiplier, minimumRecruitmentCost, upkeepMultiplier, minimumUpkeep,
                includeRomanCostUnits, romanRecruitmentMultiplier, romanUpkeepMultiplier));
            _resultDirectory = Path.GetDirectoryName(result.OutputPath);
            ResultTextBlock.Text = $"Изменено юнитов: {result.ModifiedUnits}\nКопия: {result.OutputPath}";
            ResultPanel.IsVisible = true; StatusTextBlock.Text = "Исходный файл не изменён.";
            SaveSettings();
        }
        catch (Exception ex) { ShowError($"Не удалось создать копию: {ex.Message}"); }
        finally { SetBusy(false); }
    }

    private void OpenResultFolderButton_OnClick(object? sender, RoutedEventArgs e)
    { if (_resultDirectory is not null) Process.Start(new ProcessStartInfo { FileName = _resultDirectory, UseShellExecute = true }); }

    private void IncludeRomanCostUnitsCheckBox_OnIsCheckedChanged(object? sender, RoutedEventArgs e)
    {
        UpdateRomanFieldsState();
        UpdateSelectionStatus();
        UpdateCreateButtonState();
    }

    private void UpdateRomanFieldsState()
    {
        var enabled = IncludeRomanCostUnitsCheckBox.IsChecked == true;
        RomanRecruitmentMultiplier.IsEnabled = enabled;
        RomanUpkeepMultiplier.IsEnabled = enabled;
    }

    private string? SelectedEduPath => EduFileComboBox.SelectedIndex is var i && i >= 0 && i < _eduFiles.Count ? _eduFiles[i] : null;
    private void SaveSettings() => AppSettingsStore.Save(new AppSettings
    {
        GameFolder = GameFolderTextBox.Text,
        EduFile = SelectedEduPath,
        RecruitmentMultiplier = RecruitmentMultiplier.Value ?? 1m,
        MinimumRecruitmentCost = decimal.ToInt32(MinimumRecruitmentCost.Value ?? 0m),
        UpkeepMultiplier = UpkeepMultiplier.Value ?? 1m,
        MinimumUpkeep = decimal.ToInt32(MinimumUpkeep.Value ?? 0m),
        IncludeRomanCostUnits = IncludeRomanCostUnitsCheckBox.IsChecked == true,
        RomanRecruitmentMultiplier = RomanRecruitmentMultiplier.Value ?? 1m,
        RomanUpkeepMultiplier = RomanUpkeepMultiplier.Value ?? 1m
    });
    private bool HasSelectedUnits => _selectedCavalryCount > 0 ||
                                     IncludeRomanCostUnitsCheckBox.IsChecked == true && _selectedRomanCostUnitCount > 0;
    private void UpdateCreateButtonState() =>
        CreateCopyButton.IsEnabled = SelectedEduPath is not null && HasSelectedUnits;
    private void UpdateSelectionStatus()
    {
        if (SelectedEduPath is null) return;
        var romanStatus = IncludeRomanCostUnitsCheckBox.IsChecked == true
            ? $" Выбрано римских юнитов: {_selectedRomanCostUnitCount}."
            : string.Empty;
        StatusTextBlock.Text = $"Найдено изменяемых кавалерийских юнитов: {_selectedCavalryCount}." +
                               romanStatus + " Генеральские юниты исключены.";
    }
    private void SetBusy(bool busy, string? message = null) { BrowseButton.IsEnabled = !busy; CreateCopyButton.IsEnabled = !busy && SelectedEduPath is not null && HasSelectedUnits; if (message is not null) StatusTextBlock.Text = message; }
    private void ShowError(string message) { StatusTextBlock.Text = message; StatusTextBlock.Foreground = Avalonia.Media.Brushes.OrangeRed; }
}
