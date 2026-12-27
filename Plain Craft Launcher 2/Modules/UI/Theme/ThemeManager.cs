using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PCL.Core.App;
using PCL.Core.UI.Theme;

namespace PCL;

public static class ThemeManager
{
    private static bool _contextMenuHandlerRegistered;

    public static bool IsDarkMode => ThemeService.IsDarkMode;

    public static ResourceDictionary AppResources => System.Windows.Application.Current.Resources;

    public static ModBase.MyColor colorGray1 = new(AppResources["ColorObjectGray1"]);
    public static ModBase.MyColor colorGray4 = new(AppResources["ColorObjectGray4"]);
    public static ModBase.MyColor colorGray5 = new(AppResources["ColorObjectGray5"]);
    public static ModBase.MyColor colorSemiTransparent = new(AppResources["ColorBrushSemiTransparent"]);

    public static void ThemeRefresh(int newTheme = -1)
    {
        colorGray1 = new ModBase.MyColor(AppResources["ColorObjectGray1"]);
        colorGray4 = new ModBase.MyColor(AppResources["ColorObjectGray4"]);
        colorGray5 = new ModBase.MyColor(AppResources["ColorObjectGray5"]);
        colorSemiTransparent = new ModBase.MyColor(AppResources["ColorBrushSemiTransparent"]);
        ThemeRefreshMain();
    }

    public static void ThemeRefreshMain()
    {
        ModBase.RunInUi(() =>
        {
            if (!ModMain.frmMain.IsLoaded) return;
            RefreshBackground();
            RefreshAllContextMenuThemes();
        });
    }
    
    private static bool _acrylicApplied;

    // 主页面背景
    internal static void RefreshBackground()
    {
        var main = ModMain.frmMain;
        if (main is null) return;

        // 透明亚克力材质：窗口内容保持透明，让系统材质从下方透出
        if (main.ApplyAcrylicBackdrop(Config.Preference.Background.AcrylicEnabled))
        {
            main.ImgBack.Visibility = Visibility.Collapsed;
            // 主体保持通透；给文字集中的区域一层轻薄的衬底，避免浅色主题在深色桌面上看不清。
            if (AppResources["ColorBrushBackground"] is SolidColorBrush backgroundBrush)
            {
                var surface = backgroundBrush.Color;
                SetTintIfChanged(main.PanForm, surface, IsDarkMode ? (byte)0x36 : (byte)0x30);
                SetTintIfChanged(main.PanTitle, surface, IsDarkMode ? (byte)0x30 : (byte)0x67);
                var card = CreateTint(surface, IsDarkMode ? (byte)0x38 : (byte)0x70);
                if (AppResources["ColorBrushTransparentBackground"] is not SolidColorBrush current || current.Color != card.Color)
                    AppResources["ColorBrushTransparentBackground"] = card;
            }
            if (!_acrylicApplied)
                AppResources["CardShadowVisibility"] = Visibility.Hidden;
            _acrylicApplied = true;
            return;
        }

        if (_acrylicApplied)
        {
            _acrylicApplied = false;
            AppResources["CardShadowVisibility"] = Visibility.Visible;
            main.ImgBack.Visibility = Visibility.Visible;
            main.PanTitle.SetResourceReference(Panel.BackgroundProperty, "ColorBrush7");
            ThemeService.ApplyGrayResources();
        }

        if (Config.Preference.Background.BackgroundColorful)
        {
            var brush = new LinearGradientBrush
            {
                EndPoint = new Point(0.1, 1),
                StartPoint = new Point(0.9, 0)
            };

            var hue = ThemeService.GetCurrentThemeArgs().Hue;
            var hue1 = hue - 15;
            var hue2 = hue + 15;
            var tone = ThemeService.CurrentTone;
            var darkLight = IsDarkMode ? 0.2d : 1d;
            brush.GradientStops.Add(new GradientStop
                { Offset = -0.1d, Color = LabColor.FromLch(0.84d * darkLight, tone.C5, hue1) });
            brush.GradientStops.Add(new GradientStop
                { Offset = 0.4d, Color = LabColor.FromLch(0.96d * darkLight, tone.C7, hue) });
            brush.GradientStops.Add(new GradientStop
                { Offset = 1.1d, Color = LabColor.FromLch(0.84d * darkLight, tone.C5, hue2) });
            ModMain.frmMain.PanForm.Background = brush;
        }
        else
        {
            ModMain.frmMain.PanForm.Background = (Brush)System.Windows.Application.Current.Resources["ColorBrushBackground"];
        }

        ModMain.frmMain.PanForm.Background.Freeze();
    }

    private static void SetTintIfChanged(Panel panel, Color surface, byte alpha)
    {
        surface.A = alpha;
        if (panel.Background is not SolidColorBrush current || current.Color != surface)
            panel.Background = CreateTint(surface, alpha);
    }

    private static SolidColorBrush CreateTint(Color surface, byte alpha)
    {
        surface.A = alpha;
        var brush = new SolidColorBrush(surface);
        brush.Freeze();
        return brush;
    }

    // 通用ContextMenu主题刷新
    private static void RefreshAllContextMenuThemes()
    {
        try
        {
            if (!_contextMenuHandlerRegistered)
            {
                EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent,
                    new RoutedEventHandler(OnContextMenuOpened));
                _contextMenuHandlerRegistered = true;
            }

            foreach (Window window in System.Windows.Application.Current.Windows)
                RefreshContextMenusInElement(window);
        }
        catch (Exception ex)
        {
            ModBase.Log(ex, "刷新ContextMenu主题时出错");
        }
    }

    private static void OnContextMenuOpened(object sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is ContextMenu contextMenu)
            {
                contextMenu.ClearValue(FrameworkElement.StyleProperty);
                contextMenu.UpdateDefaultStyle();
            }
        }
        catch
        {
            // 忽略个别错误
        }
    }

    private static void RefreshContextMenusInElement(DependencyObject element)
    {
        if (element is null)
            return;

        try
        {
            if (element is FrameworkElement { ContextMenu: not null } fe)
            {
                fe.ContextMenu.ClearValue(FrameworkElement.StyleProperty);
                fe.ContextMenu.UpdateDefaultStyle();
            }

            var childrenCount = VisualTreeHelper.GetChildrenCount(element);
            for (int i = 0; i < childrenCount; i++)
                RefreshContextMenusInElement(VisualTreeHelper.GetChild(element, i));
        }
        catch
        {
            // 忽略个别元素的错误，继续处理其他元素
        }
    }
}