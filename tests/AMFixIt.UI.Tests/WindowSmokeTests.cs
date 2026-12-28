using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AMFixIt.Core.Configuration;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Sound;
using AMFixIt.ViewModels;
using AMFixIt.Views;

namespace AMFixIt.UI.Tests;

/// <summary>
/// Loads each window the way the app does. A missing style, broken binding source or bad
/// image path in the XAML throws here instead of on a customer's PC.
/// </summary>
public class WindowSmokeTests
{
    [Theory]
    [InlineData(1040, 780)]
    [InlineData(720, 480)]
    public async Task The_first_screen_lists_the_four_problems(int width, int height)
    {
        await WpfHost.RunAsync(() =>
        {
            var content = Show(new MainWindow { DataContext = Screens.Home(Screens.Sound(FakeSoundSystem.Muted()).Screen) }, width, height);

            var texts = FindAll<TextBlock>(content).Where(t => t.ActualHeight > 0).Select(t => t.Text).ToList();
            Assert.Contains("What's wrong?", texts);
            Assert.Contains(FixText.Problems.Sound, texts);
            Assert.Contains(FixText.Problems.Printer, texts);
            Assert.Contains(FindAll<Button>(content), b => b.IsEnabled && Equals(AutomationName(b), FixText.Problems.Sound));
            Assert.Contains(FindAll<Button>(content), b => !b.IsEnabled && Equals(AutomationName(b), FixText.Problems.Camera));
            SavePicture(content, $"picker-{width}", width, height);
            return Task.CompletedTask;
        });
    }

    [Theory]
    [InlineData(1040, 780)]
    [InlineData(720, 480)]
    public async Task The_sound_screen_shows_what_it_found_with_a_fix(int width, int height)
    {
        await WpfHost.RunAsync(async () =>
        {
            var (sound, _, _, _) = Screens.Sound(FakeSoundSystem.Muted());
            var main = Screens.Home(sound);
            var window = new MainWindow { DataContext = main };
            await main.Problems[0].Open.ExecuteAsync(null);
            var content = Show(window, width, height);

            var texts = FindAll<TextBlock>(content).Where(t => t.ActualHeight > 0).Select(t => t.Text).ToList();
            Assert.Contains("Sound to Speakers is muted.", texts);
            Assert.Contains("Needs fixing", texts);
            Assert.Contains("Looks fine", texts);
            Assert.Contains(FindAll<Button>(content), b => b.Content is "Turn it up" && b.ActualHeight > 0);
            Assert.All(FindAll<Border>(content).Where(b => b.ActualHeight > 0), b => Assert.True(b.ActualWidth <= width));
            SavePicture(content, $"sound-{width}", width, height);
        });
    }

    [Fact]
    public async Task The_sound_screen_shows_a_fix_that_needs_permission_and_the_undo_bar()
    {
        await WpfHost.RunAsync(async () =>
        {
            var (sound, _, last, _) = Screens.Sound(FakeSoundSystem.Muted() with { Service = ServiceState.Stopped });
            last.Save(new UndoStep(FixKind.ChooseOutput, "spk", "Sound was moved from TV to Speakers.", DateTimeOffset.Now) { PreviousOutput = "tv" });
            var main = Screens.Home(sound);
            var window = new MainWindow { DataContext = main };
            await main.Problems[0].Open.ExecuteAsync(null);
            var content = Show(window, 1040, 780);

            var texts = FindAll<TextBlock>(content).Where(t => t.ActualHeight > 0).Select(t => t.Text).ToList();
            Assert.Contains("Windows will ask for permission", texts);
            Assert.Contains("Sound was moved from TV to Speakers.", texts);
            Assert.Contains(FindAll<Button>(content), b => b.Content is "Undo" && b.ActualHeight > 0);
            SavePicture(content, "sound-permission", 1040, 780);
        });
    }

    [Fact]
    public async Task Test_mode_says_so_at_the_top()
    {
        await WpfHost.RunAsync(() =>
        {
            var content = Show(new MainWindow { DataContext = Screens.Home(Screens.Sound(FakeSoundSystem.Muted()).Screen, new AppOptions(true, [])) }, 1040, 780);

            Assert.Contains(FindAll<TextBlock>(content), t => t.Text.StartsWith("Test mode is on", StringComparison.Ordinal) && t.ActualHeight > 0);
            return Task.CompletedTask;
        });
    }

    [Fact]
    public void The_question_and_message_windows_load()
    {
        WpfHost.Run(() =>
        {
            var choice = new ChoiceWindow(new Choice("Fix this?", "AM Fix It will send all sound to Speakers.", "Not now", "Use Speakers"));
            var message = new MessageWindow("Saved", "Saved the file.");
            Assert.NotNull(choice.Content);
            Assert.NotNull(message.Content);
            choice.Close();
            message.Close();
        });
    }

    [Fact]
    public void The_wifi_watch_window_loads()
    {
        WpfHost.Run(() =>
        {
            var watch = new WifiWatchViewModel(new FakeNetSystem(new AMFixIt.Core.Internet.NetState([])), new FakeDialogs(), new MemoryLog(), () => "Windows 11");
            var window = new WifiWatchWindow { DataContext = watch };
            var content = Show(window, 620, 540);
            Assert.NotNull(content);
            window.Close();
        });
    }

    private static object? AutomationName(DependencyObject element) => element.GetValue(System.Windows.Automation.AutomationProperties.NameProperty);

    private static FrameworkElement Show(Window window, int width, int height)
    {
        var content = (FrameworkElement)window.Content;
        content.Measure(new Size(width, height));
        content.Arrange(new Rect(0, 0, width, height));
        content.UpdateLayout();
        return content;
    }

    /// <summary>Set AMFIXIT_PICTURES to a folder to keep a picture of each screen, for checking how it looks.</summary>
    private static void SavePicture(FrameworkElement content, string name, int width, int height)
    {
        if (Environment.GetEnvironmentVariable("AMFIXIT_PICTURES") is not { Length: > 0 } folder)
        {
            return;
        }

        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            var area = new Rect(0, 0, width, height);
            drawing.DrawRectangle((Brush)Application.Current.FindResource("LightBrush"), null, area);
            drawing.DrawRectangle(new VisualBrush(content) { Stretch = Stretch.None }, null, area);
        }

        var picture = new RenderTargetBitmap(width * 2, height * 2, 192, 192, PixelFormats.Pbgra32);
        picture.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(picture));
        Directory.CreateDirectory(folder);
        using var file = File.Create(Path.Combine(folder, name + ".png"));
        encoder.Save(file);
    }

    private static IEnumerable<T> FindAll<T>(DependencyObject parent)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match)
            {
                yield return match;
            }

            foreach (var nested in FindAll<T>(child))
            {
                yield return nested;
            }
        }
    }
}
