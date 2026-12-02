using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Lab5.Characters;
using Lab5.Characters.Core;
using Lab5.Characters.Data;
using Lab5.Characters.Interfaces;
using Lab5.Characters.Persistence;
using Microsoft.Win32;

namespace Lab5.GUI;

public class CharacterCardViewModel
{
    public string Name { get; set; } = string.Empty;
    public int CurrentHp { get; set; }
    public int MaxHp { get; set; }
    public string StatsSummary { get; set; } = string.Empty;
    public string EquipmentSummary { get; set; } = string.Empty;
    public string CacheStatus { get; set; } = string.Empty;
    public ImageSource? Portrait { get; set; }
}

public partial class MainWindow : Window, IDisplayer
{
    private readonly Game _game;
    private readonly TurnBasedBattleEngine _engine;
    private readonly LastSaveStorage _saveStorage;
    private readonly CharacterPortraitCache _portraitCache;
    private readonly ObservableCollection<CharacterCardViewModel> _cards = new();

    public MainWindow()
    {
        InitializeComponent();
        CardsList.ItemsSource = _cards;

        _game = new Game(this);
        _engine = new TurnBasedBattleEngine(_game);
        _saveStorage = new LastSaveStorage();
        _portraitCache = new CharacterPortraitCache();

        if (_saveStorage.HasLastSave())
        {
            GameStateData? last = _saveStorage.LoadLastSave();
            if (last != null)
            {
                _game.ImportState(last);
                Display("[SYSTEM] Автоматично завантажено останній сейв.");
            }
        }
        else
        {
            SeedInitialHeroes();
        }

        _ = RefreshCardsAsync();
    }

    public void Display(string message)
    {
        GameConsoleBox.AppendText(message + Environment.NewLine);
        GameConsoleBox.ScrollToEnd();
    }

    public void Display(IDisplayable item)
    {
        Display(item.ToString() ?? string.Empty);
    }


    private void SeedInitialHeroes()
    {
        Character diluc = _engine.RegisterFromProfile(
            new CharacterProfile("Diluc", 140, 10, 28, Speed: 120, Resist: 0.15));
        var sword = _game.CreateItem("Wolf's Gravestone", 20, 4, 15, null);
        _game.AssignItem(diluc, sword);

        _engine.RegisterFromProfile(
            new CharacterProfile("Zhongli", 180, 18, 22, Speed: 100, Resist: 0.25));
    }

    private async Task RefreshCardsAsync()
    {
        _cards.Clear();
        foreach (Character c in _game.Characters)
        {
            string slug = c.Name.Trim().ToLowerInvariant().Replace(' ', '-');
            string url = $"https://jmp.blue{slug}/icon-big";

            (ImageSource img, string cacheInfo) = await LoadPortraitAsync(slug, url);

            string eq = c.EquippedItems.Count > 0
                ? "Екіпірування: " + string.Join(", ", c.EquippedItems.Select(i => i.Name))
                : "Без екіпірування";

            _cards.Add(new CharacterCardViewModel
            {
                Name = c.Name,
                CurrentHp = c.CurrentHealth,
                MaxHp = c.TotalStats.Health,
                StatsSummary = $"HP: {c.CurrentHealth}/{c.TotalStats.Health} | ARM: {c.TotalStats.Armor} | ATK: {c.TotalStats.AttackPower}",
                EquipmentSummary = eq,
                CacheStatus = cacheInfo,
                Portrait = img
            });
        }
    }

    private async Task<(ImageSource Image, string Status)> LoadPortraitAsync(string slug, string url)
    {
        try
        {
            (string filePath, bool fromCache) = await _portraitCache.GetOrDownloadAsync(slug, url);
            BitmapImage bmp = new();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(filePath, UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();
            return (bmp, fromCache ? "Кеш (локально)" : "Завантажено з API");
        }
        catch
        {
            DrawingVisual visual = new();
            using (DrawingContext dc = visual.RenderOpen())
            {
                dc.DrawRectangle(Brushes.SteelBlue, null, new Rect(0, 0, 84, 84));
            }
            RenderTargetBitmap fallback = new(84, 84, 96, 96, PixelFormats.Pbgra32);
            fallback.Render(visual);
            fallback.Freeze();
            return (fallback, "Стандартний аватар");
        }
    }

    private async void OnAddHeroClick(object sender, RoutedEventArgs e)
    {
        string name = NameInput.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            name = "Kaeya";
        }

        _engine.RegisterFromProfile(new CharacterProfile(name, 120, 8, 24, Speed: 150, Resist: 0.1));
        NameInput.Clear();
        await RefreshCardsAsync();
    }

    private async void OnNextTurnClick(object sender, RoutedEventArgs e)
    {
        List<TurnActionRecord> logs = _engine.ExecuteNextTurn();
        if (logs.Count == 0)
        {
            Display("[BATTLE] Недостатньо активних бійців для раунду.");
            return;
        }

        Display($"--- Раунд #{_engine.CurrentTurn} ---");
        foreach (TurnActionRecord rec in logs)
        {
            Display($"{rec.ActorName} -> {rec.TargetName} ({rec.ActionType}): -{rec.DamageOrHeal} HP (залишилось {rec.TargetRemainingHp})");
        }

        await RefreshCardsAsync();
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        string path = _saveStorage.SaveSnapshot(_game.ExportState());
        Display($"[SAVE] Стан гри збережено: {Path.GetFileName(path)}");
    }

    private async void OnLoadLastClick(object sender, RoutedEventArgs e)
    {
        GameStateData? data = _saveStorage.LoadLastSave();
        if (data == null)
        {
            Display("[LOAD] Останній сейв не знайдено.");
            return;
        }

        _game.ImportState(data);
        Display("[LOAD] Відновлено з останнього сейву.");
        await RefreshCardsAsync();
    }

    private async void OnChooseSaveClick(object sender, RoutedEventArgs e)
    {
        OpenFileDialog dlg = new()
        {
            Filter = "JSON Save Files (*.json)|*.json|All Files (*.*)|*.*"
        };

        if (dlg.ShowDialog() == true)
        {
            JsonGameRepository repo = new();
            GameStateData? data = repo.Load(dlg.FileName);
            if (data != null)
            {
                _game.ImportState(data);
                Display($"[LOAD] Завантажено файл: {Path.GetFileName(dlg.FileName)}");
                await RefreshCardsAsync();
            }
        }
    }

    private void OnClearLogClick(object sender, RoutedEventArgs e)
    {
        GameConsoleBox.Clear();
    }
}
