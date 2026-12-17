using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Microsoft.Win32;

namespace FrameForge.Installer
{
    public static class Program
    {
        private const string AppName = "Frame";
        private const string AppVersion = "1.0.0";
        private const string PublisherName = "Frame";
        private const string PayloadResourceName = "FramePayload.zip";
        private const string UninstallRegistryKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Frame";

        [STAThread]
        public static int Main(string[] args)
        {
            bool uninstallMode = HasFlag(args, "--uninstall");
            bool silentMode = HasFlag(args, "--silent") || HasFlag(args, "--quiet");
            bool noShortcuts = HasFlag(args, "--no-shortcuts");
            bool noRegister = HasFlag(args, "--no-register");
            string customDir = GetArgValue(args, "--dir");

            bool hasPayload = Assembly.GetExecutingAssembly().GetManifestResourceInfo(PayloadResourceName) != null;
            if (!hasPayload)
            {
                uninstallMode = true;
            }

            string defaultDir = uninstallMode
                ? (string.IsNullOrWhiteSpace(customDir) ? AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\') : customDir)
                : (string.IsNullOrWhiteSpace(customDir) ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Frame") : customDir);

            if (silentMode)
            {
                try
                {
                    if (uninstallMode)
                    {
                        PerformUninstall(defaultDir, !noRegister, null);
                    }
                    else
                    {
                        PerformInstall(defaultDir, !noShortcuts, !noRegister, null);
                    }

                    return 0;
                }
                catch
                {
                    return 1;
                }
            }

            Application app = new Application();
            Window window = uninstallMode
                ? BuildUninstallWindow(app, defaultDir, !noRegister)
                : BuildInstallWindow(app, defaultDir);
            app.Run(window);
            return 0;
        }

        private static bool HasFlag(string[] args, string flag)
        {
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string GetArgValue(string[] args, string key)
        {
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }

            return null;
        }

        private static SolidColorBrush BrushFromHex(string hex)
        {
            SolidColorBrush brush = (SolidColorBrush)(new BrushConverter().ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }

        private static Window BuildBaseWindow(string title, double width, double height, out StackPanel bodyPanel, out Button closeButton)
        {
            SolidColorBrush bgWindow = BrushFromHex("#0A0A0C");
            SolidColorBrush borderBrush = BrushFromHex("#1E1E26");
            SolidColorBrush textPrimary = BrushFromHex("#EFEFF2");
            SolidColorBrush textMuted = BrushFromHex("#646472");

            Window finalWindow = new Window();
            finalWindow.Title = title;
            finalWindow.Width = width;
            finalWindow.Height = height;
            finalWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            finalWindow.WindowStyle = WindowStyle.None;
            finalWindow.AllowsTransparency = true;
            finalWindow.Background = Brushes.Transparent;
            finalWindow.ResizeMode = ResizeMode.NoResize;
            finalWindow.UseLayoutRounding = true;
            finalWindow.SnapsToDevicePixels = true;
            finalWindow.Foreground = textPrimary;
            finalWindow.FontFamily = new FontFamily("Segoe UI");

            Border outerShell = new Border();
            outerShell.Margin = new Thickness(12);
            outerShell.CornerRadius = new CornerRadius(10);
            outerShell.Background = bgWindow;
            outerShell.BorderBrush = borderBrush;
            outerShell.BorderThickness = new Thickness(1);
            DropShadowEffect shadow = new DropShadowEffect();
            shadow.Color = Colors.Black;
            shadow.BlurRadius = 20;
            shadow.ShadowDepth = 4;
            shadow.Opacity = 0.65;
            outerShell.Effect = shadow;

            Grid rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(44) });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Border header = new Border();
            header.Background = Brushes.Transparent;
            header.Padding = new Thickness(20, 0, 12, 0);
            header.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    finalWindow.DragMove();
                }
            };

            DockPanel headerDock = new DockPanel();
            StackPanel brandStack = new StackPanel();
            brandStack.Orientation = Orientation.Horizontal;
            brandStack.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(brandStack, Dock.Left);

            Canvas mark = CreateFrameMarkCanvas(textPrimary);
            mark.Margin = new Thickness(0, 0, 9, 0);

            TextBlock titleText = new TextBlock();
            titleText.Text = title;
            titleText.FontSize = 13.5;
            titleText.FontWeight = FontWeights.SemiBold;
            titleText.Foreground = textPrimary;
            titleText.VerticalAlignment = VerticalAlignment.Center;

            brandStack.Children.Add(mark);
            brandStack.Children.Add(titleText);

            closeButton = new Button();
            closeButton.Content = "\u00D7";
            closeButton.Width = 28;
            closeButton.Height = 28;
            closeButton.FontSize = 15;
            closeButton.Background = Brushes.Transparent;
            closeButton.BorderThickness = new Thickness(0);
            closeButton.Foreground = textMuted;
            closeButton.Cursor = Cursors.Hand;
            DockPanel.SetDock(closeButton, Dock.Right);
            closeButton.HorizontalAlignment = HorizontalAlignment.Right;
            closeButton.Click += delegate { finalWindow.Close(); };

            ControlTemplate closeTpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory closeBd = new FrameworkElementFactory(typeof(Border));
            closeBd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            FrameworkElementFactory closeCp = new FrameworkElementFactory(typeof(ContentPresenter));
            closeCp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            closeCp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            closeBd.AppendChild(closeCp);
            closeTpl.VisualTree = closeBd;
            closeButton.Template = closeTpl;

            headerDock.Children.Add(brandStack);
            headerDock.Children.Add(closeButton);
            header.Child = headerDock;
            Grid.SetRow(header, 0);
            rootGrid.Children.Add(header);

            bodyPanel = new StackPanel();
            bodyPanel.Margin = new Thickness(22, 6, 22, 20);
            Grid.SetRow(bodyPanel, 1);
            rootGrid.Children.Add(bodyPanel);

            outerShell.Child = rootGrid;
            finalWindow.Content = outerShell;
            return finalWindow;
        }

        private static Canvas CreateFrameMarkCanvas(Brush stroke)
        {
            Canvas canvas = new Canvas();
            canvas.Width = 14;
            canvas.Height = 14;
            canvas.VerticalAlignment = VerticalAlignment.Center;

            string[] paths = new string[]
            {
                "M 0,4.5 L 0,0 L 4.5,0",
                "M 9.5,0 L 14,0 L 14,4.5",
                "M 0,9.5 L 0,14 L 4.5,14",
                "M 9.5,14 L 14,14 L 14,9.5"
            };

            for (int i = 0; i < paths.Length; i++)
            {
                System.Windows.Shapes.Path p = new System.Windows.Shapes.Path();
                p.Data = Geometry.Parse(paths[i]);
                p.Stroke = stroke;
                p.StrokeThickness = 1.4;
                canvas.Children.Add(p);
            }

            return canvas;
        }

        private static Window BuildInstallWindow(Application app, string initialDir)
        {
            StackPanel body;
            Button closeBtn;
            Window window = BuildBaseWindow("Frame", 492, 280, out body, out closeBtn);

            SolidColorBrush surfaceBrush = BrushFromHex("#121216");
            SolidColorBrush borderBrush = BrushFromHex("#24242E");
            SolidColorBrush primaryBtnBg = BrushFromHex("#ECECEF");
            SolidColorBrush primaryBtnFg = BrushFromHex("#0A0A0C");
            SolidColorBrush barFill = BrushFromHex("#E8E8EE");
            SolidColorBrush barTrack = BrushFromHex("#18181F");
            SolidColorBrush textPrimary = BrushFromHex("#EFEFF2");
            SolidColorBrush textSecondary = BrushFromHex("#9494A0");
            SolidColorBrush textMuted = BrushFromHex("#646472");

            TextBlock folderLabel = new TextBlock();
            folderLabel.Text = "Папка установки";
            folderLabel.FontSize = 12;
            folderLabel.Foreground = textSecondary;
            folderLabel.Margin = new Thickness(0, 6, 0, 8);
            body.Children.Add(folderLabel);

            Grid pathRow = new Grid();
            pathRow.Margin = new Thickness(0, 0, 0, 14);
            pathRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pathRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            pathRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBox pathBox = new TextBox();
            pathBox.Text = initialDir;
            pathBox.Height = 34;
            pathBox.Padding = new Thickness(10, 7, 10, 0);
            pathBox.Background = surfaceBrush;
            pathBox.Foreground = textPrimary;
            pathBox.BorderBrush = borderBrush;
            pathBox.BorderThickness = new Thickness(1);
            pathBox.FontSize = 12.5;
            pathBox.CaretBrush = textPrimary;
            Grid.SetColumn(pathBox, 0);
            pathRow.Children.Add(pathBox);

            Button browseBtn = CreateSecondaryButton("Обзор...", surfaceBrush, borderBrush, textPrimary);
            browseBtn.Height = 34;
            browseBtn.Padding = new Thickness(14, 0, 14, 0);
            Grid.SetColumn(browseBtn, 2);
            browseBtn.Click += delegate
            {
                using (System.Windows.Forms.FolderBrowserDialog dlg = new System.Windows.Forms.FolderBrowserDialog())
                {
                    dlg.SelectedPath = Directory.Exists(pathBox.Text) ? pathBox.Text : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                    dlg.Description = "Выберите папку для установки Frame";
                    if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
                    {
                        string chosen = dlg.SelectedPath;
                        if (!chosen.EndsWith("\\Frame", StringComparison.OrdinalIgnoreCase))
                        {
                            chosen = Path.Combine(chosen, "Frame");
                        }
                        pathBox.Text = chosen;
                    }
                }
            };
            pathRow.Children.Add(browseBtn);
            body.Children.Add(pathRow);

            CheckBox desktopCheck = CreateDarkCheckBox("Ярлык на рабочем столе", true, surfaceBrush, borderBrush, textSecondary, textPrimary);
            desktopCheck.Margin = new Thickness(0, 0, 0, 16);
            body.Children.Add(desktopCheck);

            ProgressBar progress = new ProgressBar();
            progress.Height = 3;
            progress.Minimum = 0;
            progress.Maximum = 100;
            progress.Value = 0;
            progress.Margin = new Thickness(0, 0, 0, 14);
            progress.Background = barTrack;
            progress.Foreground = barFill;
            progress.BorderThickness = new Thickness(0);
            body.Children.Add(progress);

            Grid footer = new Grid();
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock statusText = new TextBlock();
            statusText.Text = "\u0413\u043E\u0442\u043E\u0432\u043E \u043A \u0443\u0441\u0442\u0430\u043D\u043E\u0432\u043A\u0435";
            statusText.FontSize = 12;
            statusText.Foreground = textMuted;
            statusText.VerticalAlignment = VerticalAlignment.Center;
            statusText.TextTrimming = TextTrimming.CharacterEllipsis;
            Grid.SetColumn(statusText, 0);

            StackPanel btnStack = new StackPanel();
            btnStack.Orientation = Orientation.Horizontal;
            btnStack.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(btnStack, 2);

            Button cancelBtn = CreateSecondaryButton("Отмена", surfaceBrush, borderBrush, textSecondary);
            cancelBtn.Height = 34;
            cancelBtn.Padding = new Thickness(14, 0, 14, 0);
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            cancelBtn.Click += delegate { window.Close(); };

            Button installBtn = CreatePrimaryButton("Установить", primaryBtnBg, primaryBtnFg);
            installBtn.Height = 34;
            installBtn.Padding = new Thickness(18, 0, 18, 0);

            bool completed = false;
            string installedExePath = string.Empty;
            installBtn.Click += delegate
            {
                if (completed)
                {
                    if (!string.IsNullOrWhiteSpace(installedExePath) && File.Exists(installedExePath))
                    {
                        ProcessStartInfo launchInfo = new ProcessStartInfo();
                        launchInfo.FileName = installedExePath;
                        launchInfo.WorkingDirectory = Path.GetDirectoryName(installedExePath);
                        launchInfo.UseShellExecute = true;
                        Process.Start(launchInfo);
                    }
                    window.Close();
                    return;
                }

                string targetDir = (pathBox.Text ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(targetDir))
                {
                    statusText.Text = "Укажите папку установки";
                    return;
                }

                bool desktop = desktopCheck.IsChecked == true;
                installedExePath = Path.Combine(targetDir, "Frame.exe");

                installBtn.IsEnabled = false;
                browseBtn.IsEnabled = false;
                pathBox.IsEnabled = false;
                desktopCheck.IsEnabled = false;
                cancelBtn.IsEnabled = false;
                closeBtn.IsEnabled = false;
                statusText.Text = "Установка...";

                Task.Run(delegate
                {
                    try
                    {
                        PerformInstall(targetDir, desktop, true, delegate(int pct, string msg)
                        {
                            app.Dispatcher.Invoke(delegate
                            {
                                progress.Value = pct;
                                statusText.Text = msg;
                            });
                        });

                        app.Dispatcher.Invoke(delegate
                        {
                            completed = true;
                            progress.Value = 100;
                            statusText.Text = "Установлено";
                            statusText.Foreground = BrushFromHex("#3ECF8E");
                            installBtn.Content = "Открыть";
                            installBtn.IsEnabled = true;
                            closeBtn.IsEnabled = true;
                        });
                    }
                    catch (Exception ex)
                    {
                        app.Dispatcher.Invoke(delegate
                        {
                            statusText.Text = "Ошибка: " + ex.Message;
                            statusText.Foreground = BrushFromHex("#E55353");
                            installBtn.IsEnabled = true;
                            browseBtn.IsEnabled = true;
                            pathBox.IsEnabled = true;
                            desktopCheck.IsEnabled = true;
                            cancelBtn.IsEnabled = true;
                            closeBtn.IsEnabled = true;
                        });
                    }
                });
            };

            btnStack.Children.Add(cancelBtn);
            btnStack.Children.Add(installBtn);
            footer.Children.Add(statusText);
            footer.Children.Add(btnStack);
            body.Children.Add(footer);

            return window;
        }

        private static Window BuildUninstallWindow(Application app, string installDir, bool registerUninstall)
        {
            StackPanel body;
            Button closeBtn;
            Window window = BuildBaseWindow("\u0423\u0434\u0430\u043B\u0435\u043D\u0438\u0435 Frame", 450, 220, out body, out closeBtn);

            SolidColorBrush surfaceBrush = BrushFromHex("#121216");
            SolidColorBrush borderBrush = BrushFromHex("#24242E");
            SolidColorBrush dangerBrush = BrushFromHex("#B91C1C");
            SolidColorBrush textPrimary = BrushFromHex("#EFEFF2");
            SolidColorBrush textSecondary = BrushFromHex("#9494A0");
            SolidColorBrush textMuted = BrushFromHex("#646472");

            TextBlock heading = new TextBlock();
            heading.Text = "Удалить Frame?";
            heading.FontSize = 17;
            heading.FontWeight = FontWeights.SemiBold;
            heading.Foreground = textPrimary;
            heading.Margin = new Thickness(0, 4, 0, 8);
            body.Children.Add(heading);

            TextBlock details = new TextBlock();
            details.Text = "Файлы программы и ярлык будут удалены из:\n" + installDir;
            details.FontSize = 12;
            details.Foreground = textSecondary;
            details.TextWrapping = TextWrapping.Wrap;
            details.Margin = new Thickness(0, 0, 0, 20);
            body.Children.Add(details);

            Grid footer = new Grid();
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock status = new TextBlock();
            status.Text = "\u041A\u043E\u043D\u0444\u0438\u0433\u0438 \u0438\u0433\u0440 \u0438 \u0431\u044D\u043A\u0430\u043F\u044B \u0441\u043E\u0445\u0440\u0430\u043D\u044F\u0442\u0441\u044F.";
            status.FontSize = 11.5;
            status.Foreground = textMuted;
            status.VerticalAlignment = VerticalAlignment.Center;
            status.TextTrimming = TextTrimming.CharacterEllipsis;
            Grid.SetColumn(status, 0);

            StackPanel buttons = new StackPanel();
            buttons.Orientation = Orientation.Horizontal;
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(buttons, 2);

            Button cancelBtn = CreateSecondaryButton("Отмена", surfaceBrush, borderBrush, textSecondary);
            cancelBtn.Height = 32;
            cancelBtn.Padding = new Thickness(14, 0, 14, 0);
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            cancelBtn.Click += delegate { window.Close(); };

            Button uninstallBtn = CreatePrimaryButton("Удалить", dangerBrush, Brushes.White);
            uninstallBtn.Height = 32;
            uninstallBtn.Padding = new Thickness(16, 0, 16, 0);
            uninstallBtn.Click += delegate
            {
                uninstallBtn.IsEnabled = false;
                cancelBtn.IsEnabled = false;
                closeBtn.IsEnabled = false;
                status.Text = "Удаление...";

                Task.Run(delegate
                {
                    PerformUninstall(installDir, registerUninstall, null);
                    app.Dispatcher.Invoke(delegate { window.Close(); });
                });
            };

            buttons.Children.Add(cancelBtn);
            buttons.Children.Add(uninstallBtn);
            footer.Children.Add(status);
            footer.Children.Add(buttons);
            body.Children.Add(footer);

            return window;
        }

        private static CheckBox CreateDarkCheckBox(
            string text,
            bool isChecked,
            Brush boxBackground,
            Brush boxBorder,
            Brush foreground,
            Brush checkBrush)
        {
            CheckBox cb = new CheckBox();
            cb.Content = text;
            cb.IsChecked = isChecked;
            cb.Foreground = foreground;
            cb.FontSize = 12.5;
            cb.Cursor = Cursors.Hand;

            ControlTemplate tpl = new ControlTemplate(typeof(CheckBox));
            FrameworkElementFactory row = new FrameworkElementFactory(typeof(StackPanel));
            row.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);

            FrameworkElementFactory box = new FrameworkElementFactory(typeof(Border));
            box.Name = "Box";
            box.SetValue(Border.WidthProperty, 16.0);
            box.SetValue(Border.HeightProperty, 16.0);
            box.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            box.SetValue(Border.BackgroundProperty, boxBackground);
            box.SetValue(Border.BorderBrushProperty, boxBorder);
            box.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            box.SetValue(Border.VerticalAlignmentProperty, VerticalAlignment.Center);
            box.SetValue(Border.MarginProperty, new Thickness(0, 0, 8, 0));

            FrameworkElementFactory mark = new FrameworkElementFactory(typeof(System.Windows.Shapes.Path));
            mark.Name = "Mark";
            mark.SetValue(System.Windows.Shapes.Path.DataProperty, Geometry.Parse("M 3,8 L 6.5,11.2 L 12.5,4.2"));
            mark.SetValue(System.Windows.Shapes.Path.StrokeProperty, checkBrush);
            mark.SetValue(System.Windows.Shapes.Path.StrokeThicknessProperty, 1.7);
            mark.SetValue(System.Windows.Shapes.Path.VisibilityProperty, Visibility.Collapsed);
            box.AppendChild(mark);

            FrameworkElementFactory label = new FrameworkElementFactory(typeof(ContentPresenter));
            label.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);

            row.AppendChild(box);
            row.AppendChild(label);
            tpl.VisualTree = row;

            Trigger checkedTrigger = new Trigger { Property = System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, Value = true };
            checkedTrigger.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "Mark"));
            checkedTrigger.Setters.Add(new Setter(Border.BackgroundProperty, BrushFromHex("#24242E"), "Box"));
            checkedTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, BrushFromHex("#3E3E4E"), "Box"));
            tpl.Triggers.Add(checkedTrigger);

            cb.Template = tpl;
            return cb;
        }

        private static Button CreatePrimaryButton(string text, Brush background, Brush foreground)
        {
            Button btn = new Button();
            btn.Content = text;
            btn.Background = background;
            btn.Foreground = foreground;
            btn.BorderThickness = new Thickness(0);
            btn.FontSize = 12.5;
            btn.FontWeight = FontWeights.SemiBold;
            btn.Cursor = Cursors.Hand;

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            btn.Template = tpl;
            return btn;
        }

        private static Button CreateSecondaryButton(string text, Brush background, Brush border, Brush foreground)
        {
            Button btn = new Button();
            btn.Content = text;
            btn.Background = background;
            btn.BorderBrush = border;
            btn.BorderThickness = new Thickness(1);
            btn.Foreground = foreground;
            btn.FontSize = 12.5;
            btn.Cursor = Cursors.Hand;

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            btn.Template = tpl;
            return btn;
        }

        private static void StopRunningApp()
        {
            string[] names = new string[] { "Frame", "FrameForge", "FrameForge.App" };
            for (int n = 0; n < names.Length; n++)
            {
                Process[] procs = Process.GetProcessesByName(names[n]);
                for (int i = 0; i < procs.Length; i++)
                {
                    try
                    {
                        if (!procs[i].HasExited)
                        {
                            procs[i].Kill();
                            procs[i].WaitForExit(3000);
                        }
                    }
                    catch
                    {
                    }
                }
            }
        }

        private static void PerformInstall(
            string targetDir,
            bool createDesktopShortcut,
            bool registerUninstall,
            Action<int, string> reportProgress)
        {
            Action<int, string> notify = reportProgress ?? delegate { };

            notify(5, "Подготовка...");
            StopRunningApp();
            Thread.Sleep(200);

            Directory.CreateDirectory(targetDir);
            string fullTargetDir = Path.GetFullPath(targetDir);
            if (!fullTargetDir.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
            {
                fullTargetDir += Path.DirectorySeparatorChar;
            }

            long totalBytes = 0;
            Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(PayloadResourceName);
            if (stream == null)
            {
                throw new InvalidOperationException("Embedded payload archive is missing.");
            }

            using (stream)
            using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                int count = Math.Max(1, archive.Entries.Count);
                for (int i = 0; i < archive.Entries.Count; i++)
                {
                    ZipArchiveEntry entry = archive.Entries[i];
                    if (string.IsNullOrEmpty(entry.Name))
                    {
                        continue;
                    }

                    string destinationPath = Path.GetFullPath(Path.Combine(targetDir, entry.FullName));
                    if (!destinationPath.StartsWith(fullTargetDir, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string entryDir = Path.GetDirectoryName(destinationPath);
                    if (!string.IsNullOrWhiteSpace(entryDir))
                    {
                        Directory.CreateDirectory(entryDir);
                    }

                    using (Stream entryStream = entry.Open())
                    using (FileStream fileStream = File.Create(destinationPath))
                    {
                        entryStream.CopyTo(fileStream);
                    }

                    totalBytes += entry.Length;
                    int pct = 10 + (int)Math.Round(((i + 1.0) / count) * 78.0);
                    notify(pct, "Копирование файлов...");
                }
            }

            string exePath = Path.Combine(targetDir, "Frame.exe");
            string uninstallPath = Path.Combine(targetDir, "Uninstall.exe");

            if (createDesktopShortcut)
            {
                notify(92, "Создание ярлыка...");
                string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                CreateShortcut(Path.Combine(desktopPath, "Frame.lnk"), exePath, targetDir, "Frame");
            }

            if (registerUninstall)
            {
                notify(96, "Регистрация...");
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(UninstallRegistryKey))
                {
                    if (key != null)
                    {
                        key.SetValue("DisplayName", AppName);
                        key.SetValue("DisplayVersion", AppVersion);
                        key.SetValue("Publisher", PublisherName);
                        key.SetValue("InstallLocation", targetDir);
                        key.SetValue("DisplayIcon", exePath);
                        key.SetValue("UninstallString", "\"" + uninstallPath + "\" --uninstall");
                        key.SetValue("QuietUninstallString", "\"" + uninstallPath + "\" --uninstall --quiet");
                        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                        key.SetValue("EstimatedSize", (int)Math.Max(1L, totalBytes / 1024L), RegistryValueKind.DWord);
                    }
                }
            }

            SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
        }

        private static void PerformUninstall(string installDir, bool registerUninstall, Action<int, string> reportProgress)
        {
            Action<int, string> notify = reportProgress ?? delegate { };
            notify(15, "Остановка Frame...");
            StopRunningApp();
            Thread.Sleep(250);

            string desktopShortcut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Frame.lnk");
            if (File.Exists(desktopShortcut))
            {
                try { File.Delete(desktopShortcut); } catch { }
            }

            string startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName);
            if (Directory.Exists(startMenuDir))
            {
                try { Directory.Delete(startMenuDir, true); } catch { }
            }

            if (registerUninstall)
            {
                try
                {
                    Registry.CurrentUser.DeleteSubKeyTree(UninstallRegistryKey, false);
                }
                catch
                {
                }
            }

            if (Directory.Exists(installDir))
            {
                string exePath = Path.Combine(installDir, "Frame.exe");
                if (File.Exists(exePath))
                {
                    try { File.Delete(exePath); } catch { }
                }

                string profilesDir = Path.Combine(installDir, "Profiles");
                if (Directory.Exists(profilesDir))
                {
                    try { Directory.Delete(profilesDir, true); } catch { }
                }

                ScheduleSelfDirectoryCleanup(installDir);
            }
        }

        private static void ScheduleSelfDirectoryCleanup(string installDir)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe");
                psi.Arguments = "/C ping 127.0.0.1 -n 3 > NUL & rmdir /S /Q \"" + installDir + "\"";
                psi.WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.System);
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                Process.Start(psi);
            }
            catch
            {
            }
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string workingDirectory, string description, string arguments = null)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
            {
                return;
            }

            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
            Type shortcutType = shortcut.GetType();
            shortcutType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
            shortcutType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDirectory });
            shortcutType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath + ",0" });
            shortcutType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
            if (!string.IsNullOrWhiteSpace(arguments))
            {
                shortcutType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { arguments });
            }
            shortcutType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);
    }
}
