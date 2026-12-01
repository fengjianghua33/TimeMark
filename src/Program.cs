using System;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;

namespace PhDDeskWidget
{
    public static class Program
    {
        private static Mutex _mutex;
        private static EventWaitHandle _wakeEvent;

        [STAThread]
        public static void Main()
        {
            bool createdNew = false;
            _mutex = new Mutex(true, "PhDDeskWidget_SingleInstance_Mutex_v2", out createdNew);
            if (!createdNew)
            {
                try
                {
                    using (EventWaitHandle evt = new EventWaitHandle(false, EventResetMode.AutoReset, "PhDDeskWidget_WakeUp_Event_v2"))
                    {
                        evt.Set();
                    }
                    return;
                }
                catch
                {
                    MessageBox.Show("「Time Mark 时笺」已在运行中！\n请查看任务栏或电脑右下角系统托盘图标。", "Time Mark 时笺", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
            }

            Application app = new Application();
            ApplyGlobalUnifiedTypography(app);
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            MainWindow win = new MainWindow();
            app.MainWindow = win;

            try
            {
                _wakeEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "PhDDeskWidget_WakeUp_Event_v2");
                ThreadPool.RegisterWaitForSingleObject(
                    _wakeEvent,
                    delegate(object state, bool timedOut)
                    {
                        if (!timedOut && win != null)
                        {
                            win.Dispatcher.BeginInvoke(new Action(delegate { win.WakeUpFromExternalLaunch(); }));
                        }
                    },
                    null,
                    -1,
                    false);
            }
            catch { }

            app.Run(win);
        }

        private static void ApplyGlobalUnifiedTypography(Application app)
        {
            // Enforce one unified Western + Chinese font family across every control and popup in the app
            FontFamily f = UiHelpers.AppFont;

            Style ctrlStyle = new Style(typeof(Control));
            ctrlStyle.Setters.Add(new Setter(Control.FontFamilyProperty, f));
            ctrlStyle.Setters.Add(new Setter(TextOptions.TextFormattingModeProperty, TextFormattingMode.Display));
            app.Resources[typeof(Control)] = ctrlStyle;

            Style tbStyle = new Style(typeof(TextBlock));
            tbStyle.Setters.Add(new Setter(TextBlock.FontFamilyProperty, f));
            tbStyle.Setters.Add(new Setter(TextOptions.TextFormattingModeProperty, TextFormattingMode.Display));
            app.Resources[typeof(TextBlock)] = tbStyle;

            Style boxStyle = new Style(typeof(TextBox));
            boxStyle.Setters.Add(new Setter(Control.FontFamilyProperty, f));
            boxStyle.Setters.Add(new Setter(TextOptions.TextFormattingModeProperty, TextFormattingMode.Display));
            app.Resources[typeof(TextBox)] = boxStyle;

            Style cbStyle = new Style(typeof(ComboBox));
            cbStyle.Setters.Add(new Setter(Control.FontFamilyProperty, f));
            cbStyle.Setters.Add(new Setter(TextOptions.TextFormattingModeProperty, TextFormattingMode.Display));
            app.Resources[typeof(ComboBox)] = cbStyle;

            Style cbiStyle = new Style(typeof(ComboBoxItem));
            cbiStyle.Setters.Add(new Setter(Control.FontFamilyProperty, f));
            cbiStyle.Setters.Add(new Setter(TextOptions.TextFormattingModeProperty, TextFormattingMode.Display));
            app.Resources[typeof(ComboBoxItem)] = cbiStyle;

            Style chkStyle = new Style(typeof(CheckBox));
            chkStyle.Setters.Add(new Setter(Control.FontFamilyProperty, f));
            chkStyle.Setters.Add(new Setter(TextOptions.TextFormattingModeProperty, TextFormattingMode.Display));
            app.Resources[typeof(CheckBox)] = chkStyle;

            Style tipStyle = new Style(typeof(ToolTip));
            tipStyle.Setters.Add(new Setter(Control.FontFamilyProperty, f));
            tipStyle.Setters.Add(new Setter(TextOptions.TextFormattingModeProperty, TextFormattingMode.Display));
            app.Resources[typeof(ToolTip)] = tipStyle;

            ApplySlimCapsuleScrollBarStyle(app);
        }

        private static void ApplySlimCapsuleScrollBarStyle(Application app)
        {
            // Default initial brushes (immediately synced to active theme when MainWindow loads settings)
            app.Resources["AppScrollTrackBrush"] = UiHelpers.BrushFromHex("#2DD4BF", 24);
            app.Resources["AppScrollThumbBrush"] = UiHelpers.BrushFromHex("#2DD4BF", 150);
            app.Resources["AppScrollThumbHoverBrush"] = UiHelpers.BrushFromHex("#5EEAD4", 235);
            app.Resources[SystemColors.ControlBrushKey] = Brushes.Transparent;

            string xaml = @"
<ResourceDictionary xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
                    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
    <Style x:Key=""AppScrollPageButtonStyle"" TargetType=""{x:Type RepeatButton}"">
        <Setter Property=""SnapsToDevicePixels"" Value=""True""/>
        <Setter Property=""OverridesDefaultStyle"" Value=""True""/>
        <Setter Property=""IsTabStop"" Value=""False""/>
        <Setter Property=""Focusable"" Value=""False""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type RepeatButton}"">
                    <Border Background=""Transparent""/>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""AppScrollThumbVerticalStyle"" TargetType=""{x:Type Thumb}"">
        <Setter Property=""SnapsToDevicePixels"" Value=""True""/>
        <Setter Property=""OverridesDefaultStyle"" Value=""True""/>
        <Setter Property=""IsTabStop"" Value=""False""/>
        <Setter Property=""Focusable"" Value=""False""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type Thumb}"">
                    <Border x:Name=""Pill""
                            Width=""4.5""
                            CornerRadius=""2.25""
                            Background=""{DynamicResource AppScrollThumbBrush}""
                            HorizontalAlignment=""Center""/>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""Pill"" Property=""Width"" Value=""6""/>
                            <Setter TargetName=""Pill"" Property=""CornerRadius"" Value=""3""/>
                            <Setter TargetName=""Pill"" Property=""Background"" Value=""{DynamicResource AppScrollThumbHoverBrush}""/>
                        </Trigger>
                        <Trigger Property=""IsDragging"" Value=""True"">
                            <Setter TargetName=""Pill"" Property=""Width"" Value=""6""/>
                            <Setter TargetName=""Pill"" Property=""CornerRadius"" Value=""3""/>
                            <Setter TargetName=""Pill"" Property=""Background"" Value=""{DynamicResource AppScrollThumbHoverBrush}""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key=""AppScrollThumbHorizontalStyle"" TargetType=""{x:Type Thumb}"">
        <Setter Property=""SnapsToDevicePixels"" Value=""True""/>
        <Setter Property=""OverridesDefaultStyle"" Value=""True""/>
        <Setter Property=""IsTabStop"" Value=""False""/>
        <Setter Property=""Focusable"" Value=""False""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type Thumb}"">
                    <Border x:Name=""Pill""
                            Height=""4.5""
                            CornerRadius=""2.25""
                            Background=""{DynamicResource AppScrollThumbBrush}""
                            VerticalAlignment=""Center""/>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""Pill"" Property=""Height"" Value=""6""/>
                            <Setter TargetName=""Pill"" Property=""CornerRadius"" Value=""3""/>
                            <Setter TargetName=""Pill"" Property=""Background"" Value=""{DynamicResource AppScrollThumbHoverBrush}""/>
                        </Trigger>
                        <Trigger Property=""IsDragging"" Value=""True"">
                            <Setter TargetName=""Pill"" Property=""Height"" Value=""6""/>
                            <Setter TargetName=""Pill"" Property=""CornerRadius"" Value=""3""/>
                            <Setter TargetName=""Pill"" Property=""Background"" Value=""{DynamicResource AppScrollThumbHoverBrush}""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <ControlTemplate x:Key=""AppVerticalScrollBar"" TargetType=""{x:Type ScrollBar}"">
        <Grid Width=""7"" Background=""Transparent"" Margin=""1,2,1,2"">
            <Border Width=""4.5"" CornerRadius=""2.25"" Background=""{DynamicResource AppScrollTrackBrush}"" HorizontalAlignment=""Center""/>
            <Track x:Name=""PART_Track"" IsDirectionReversed=""True"" Focusable=""False"">
                <Track.DecreaseRepeatButton>
                    <RepeatButton Style=""{StaticResource AppScrollPageButtonStyle}"" Command=""ScrollBar.PageUpCommand""/>
                </Track.DecreaseRepeatButton>
                <Track.Thumb>
                    <Thumb Style=""{StaticResource AppScrollThumbVerticalStyle}"" MinHeight=""22""/>
                </Track.Thumb>
                <Track.IncreaseRepeatButton>
                    <RepeatButton Style=""{StaticResource AppScrollPageButtonStyle}"" Command=""ScrollBar.PageDownCommand""/>
                </Track.IncreaseRepeatButton>
            </Track>
        </Grid>
    </ControlTemplate>

    <ControlTemplate x:Key=""AppHorizontalScrollBar"" TargetType=""{x:Type ScrollBar}"">
        <Grid Height=""7"" Background=""Transparent"" Margin=""2,1,2,1"">
            <Border Height=""4.5"" CornerRadius=""2.25"" Background=""{DynamicResource AppScrollTrackBrush}"" VerticalAlignment=""Center""/>
            <Track x:Name=""PART_Track"" IsDirectionReversed=""False"" Focusable=""False"">
                <Track.DecreaseRepeatButton>
                    <RepeatButton Style=""{StaticResource AppScrollPageButtonStyle}"" Command=""ScrollBar.PageLeftCommand""/>
                </Track.DecreaseRepeatButton>
                <Track.Thumb>
                    <Thumb Style=""{StaticResource AppScrollThumbHorizontalStyle}"" MinWidth=""22""/>
                </Track.Thumb>
                <Track.IncreaseRepeatButton>
                    <RepeatButton Style=""{StaticResource AppScrollPageButtonStyle}"" Command=""ScrollBar.PageRightCommand""/>
                </Track.IncreaseRepeatButton>
            </Track>
        </Grid>
    </ControlTemplate>

    <Style TargetType=""{x:Type ScrollBar}"">
        <Setter Property=""SnapsToDevicePixels"" Value=""True""/>
        <Setter Property=""OverridesDefaultStyle"" Value=""True""/>
        <Setter Property=""Focusable"" Value=""False""/>
        <Style.Triggers>
            <Trigger Property=""Orientation"" Value=""Vertical"">
                <Setter Property=""Width"" Value=""7""/>
                <Setter Property=""MinWidth"" Value=""7""/>
                <Setter Property=""Height"" Value=""Auto""/>
                <Setter Property=""Template"" Value=""{StaticResource AppVerticalScrollBar}""/>
            </Trigger>
            <Trigger Property=""Orientation"" Value=""Horizontal"">
                <Setter Property=""Height"" Value=""7""/>
                <Setter Property=""MinHeight"" Value=""7""/>
                <Setter Property=""Width"" Value=""Auto""/>
                <Setter Property=""Template"" Value=""{StaticResource AppHorizontalScrollBar}""/>
            </Trigger>
        </Style.Triggers>
    </Style>
</ResourceDictionary>";

            ResourceDictionary dict = (ResourceDictionary)XamlReader.Parse(xaml);
            app.Resources.MergedDictionaries.Add(dict);
        }
    }
}
