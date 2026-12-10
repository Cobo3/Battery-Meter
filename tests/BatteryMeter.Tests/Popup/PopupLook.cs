using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BatteryMeter.Batteries;
using BatteryMeter.Popup;
using BatteryMeter.Shortcuts;
using BatteryMeter.Tests.Shortcuts;
using BatteryMeter.Updates;

namespace BatteryMeter.Tests.Popup;

/// <summary>
/// Renders the real popup, filled by <see cref="DemoBatterySource"/>, to PNGs a few moments apart, so its looks
/// (and the charging glint's motion) can be checked by eye without opening it on screen.
/// Run with <c>dotnet test tests/BatteryMeter.Tests --filter Category=Look</c>; the files go to the test's work folder.
/// </summary>
[Explicit, Category("Look"), Apartment(ApartmentState.STA)]
public class PopupLook
{
    [Test]
    public async Task Popup()
    {
        var monitor = new BatteryMonitor([new DemoBatterySource()], TimeProvider.System);
        await monitor.RefreshAsync();
        await monitor.RefreshAsync(); // The demo gamepad is gone by now: a disconnected row.
        using var shortcuts = new ShortcutService(() => { });
        var popup = new DevicesPopup(monitor, Updater.ForThisApp(new NoInstaller(), () => { }), shortcuts, () => { });

        // The window's content, in a window of its own off screen: animations only run in a shown window.
        var content = (FrameworkElement)popup.Content;
        popup.Content = null;
        var frame = new System.Windows.Controls.Border { Child = content, Width = popup.Width, Background = popup.Background, BorderBrush = popup.BorderBrush, BorderThickness = popup.BorderThickness };
        TextElement.SetFontFamily(frame, popup.FontFamily);
        TextElement.SetFontSize(frame, popup.FontSize);
        TextElement.SetForeground(frame, popup.Foreground);
        TextOptions.SetTextFormattingMode(frame, TextFormattingMode.Display);
        frame.UseLayoutRounding = true;
        var host = new Window
        {
            Content = frame, WindowStyle = WindowStyle.None, ShowInTaskbar = false, ShowActivated = false,
            SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.Manual, Left = -10000, Top = -10000,
        };
        host.Show();

        var folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "popup-look");
        Directory.CreateDirectory(folder);
        for (var shot = 0; shot < 4; shot++)
        {
            frame.Measure(new Size(popup.Width, double.PositiveInfinity));
            frame.Arrange(new Rect(frame.DesiredSize));
            frame.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)Math.Ceiling(frame.ActualWidth * 2), (int)Math.Ceiling(frame.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
            bitmap.Render(frame);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var file = File.Create(Path.Combine(folder, $"popup-{shot}.png")))
                encoder.Save(file);
            SimulatedKeyboard.PumpUntil(() => false, TimeSpan.FromMilliseconds(550)); // Lets the glint move on.
        }
        host.Close();
        TestContext.Out.WriteLine(folder);
    }

    sealed class NoInstaller : IUpdateInstaller
    {
        public string AssetName => "none";
        public bool CanInstall => false;
        public string DownloadPath => Path.Combine(Path.GetTempPath(), "battery-meter-look-none");
        public void Install(string downloadedFile) => throw new NotSupportedException();
        public void CleanUp() { }
    }
}
