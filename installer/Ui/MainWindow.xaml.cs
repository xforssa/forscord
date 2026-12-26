// SPDX-License-Identifier: GPL-3.0-only
// forscord Kurulum Sihirbazı
// Copyright (c) 2026 forscord contributors
// Vencord Installer'ın (Copyright (c) 2023 Vendicated and Vencord contributors, GPL-3.0) çalışma yönteminden
// esinlenilmiştir; kod C# ile yeniden yazılmıştır. Ayrıntılar için NOTICE.txt dosyasına bakın.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using forscord.Setup.Core;

namespace forscord.Setup.Ui
{
    public static class UiHost
    {
        public static int Run(CliArgs c)
        {
            var app = new App();
            app.InitializeComponent();
            Operations.PaceMs = c.Automation != null ? 450 : 260;
            var w = new MainWindow(c);
            return app.Run(w);
        }
    }

    public sealed class VersionItem : INotifyPropertyChanged
    {
        public DiscordInstall Install;
        bool selected;
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string StatusText { get; set; }
        public Brush StatusBrush { get; set; }
        public bool Enabled { get; set; }

        public bool IsSelected
        {
            get { return selected; }
            set
            {
                if (selected == value) return;
                selected = value;
                var h = PropertyChanged;
                if (h != null) h(this, new PropertyChangedEventArgs("IsSelected"));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    sealed class Win32Owner : System.Windows.Forms.IWin32Window
    {
        readonly IntPtr handle;
        public Win32Owner(IntPtr h) { handle = h; }
        public IntPtr Handle { get { return handle; } }
    }

    public partial class MainWindow : Window
    {
        enum Pg { Welcome, Location, Version, Manage, Uninstall, Progress, Done, Error }

        public static readonly DependencyProperty ProgressValueProperty = DependencyProperty.Register(
            "ProgressValue", typeof(double), typeof(MainWindow), new PropertyMetadata(0.0, OnProgressChanged));

        readonly CliArgs cli;
        readonly ObservableList items = new ObservableList();
        InstallState existing;
        string action = "kur";
        bool maintenance;            // sihirbaz mevcut bir kurulum bulunarak açıldı
        bool busy;
        bool allowClose;
        Pg current = Pg.Welcome;
        FrameworkElement currentEl;
        SetupOptions lastOptions;
        SetupResult lastResult;
        SetupException lastError;
        List<DiscordInstall> lastTargets = new List<DiscordInstall>();
        string payloadVersion = "";
        TaskCompletionSource<bool> dialogTcs;

        sealed class ObservableList : List<VersionItem> { }

        public MainWindow(CliArgs args)
        {
            cli = args;
            InitializeComponent();

            foreach (var p in AllPages()) p.RenderTransform = new TranslateTransform();

            try { payloadVersion = Payload.Version(); } catch { payloadVersion = ""; }
            SideVersion.Text = string.IsNullOrEmpty(payloadVersion) ? "forscord" : "forscord v" + payloadVersion;
            try { LicenseText.Text = Payload.NoticeForDisplay(); } catch { LicenseText.Text = "forscord, Vencord tabanlıdır ve GPL-3.0-or-later lisansıyla dağıtılır."; }

            string dir = cli.ResolveInstallDir();
            PathBox.Text = dir;
            existing = InstallState.Load(dir);

            WireEvents();

            Pg start = Pg.Welcome;
            if (existing != null || cli.OpenUninstall)
            {
                maintenance = true;
                start = cli.OpenUninstall ? Pg.Uninstall : Pg.Manage;
                if (cli.OpenUninstall) action = "kaldir";
                FillManage();
            }
            ShowPage(start, true, false);

            Loaded += (s, e) =>
            {
                StartAmbientAnimations();
                if (cli.Automation != null) { var _ = RunAutomation(); }
            };
        }

        IEnumerable<FrameworkElement> AllPages()
        {
            return new FrameworkElement[] { PageWelcome, PageLocation, PageVersion, PageManage, PageUninstall, PageProgress, PageDone, PageError };
        }

        FrameworkElement PageOf(Pg p)
        {
            switch (p)
            {
                case Pg.Welcome: return PageWelcome;
                case Pg.Location: return PageLocation;
                case Pg.Version: return PageVersion;
                case Pg.Manage: return PageManage;
                case Pg.Uninstall: return PageUninstall;
                case Pg.Progress: return PageProgress;
                case Pg.Done: return PageDone;
                default: return PageError;
            }
        }

        void WireEvents()
        {
            TitleBar.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) { try { DragMove(); } catch { } } };
            BtnMin.Click += (s, e) => WindowState = WindowState.Minimized;
            BtnClose.Click += (s, e) => RequestClose();
            BtnCancel.Click += (s, e) => RequestClose();
            BtnBrowse.Click += (s, e) => Browse();
            BtnNext.Click += (s, e) => OnNext();
            BtnBack.Click += (s, e) => OnBack();
            BtnAlt.Click += (s, e) => RestartAsAdmin();
            CardUpdate.Click += (s, e) => { action = "guncelle"; ShowVersionPage(); };
            CardRepair.Click += (s, e) => { action = "onar"; ShowVersionPage(); };
            CardRemove.Click += (s, e) => { action = "kaldir"; ShowPage(Pg.Uninstall, true); };
            LicenseToggle.Checked += (s, e) => { LicenseBox.Visibility = Visibility.Visible; FadeIn(LicenseBox); };
            LicenseToggle.Unchecked += (s, e) => LicenseBox.Visibility = Visibility.Collapsed;
            DialogYes.Click += (s, e) => CloseDialog(true);
            DialogNo.Click += (s, e) => CloseDialog(false);
            PathBox.TextChanged += (s, e) => PathError.Visibility = Visibility.Collapsed;
            Closing += (s, e) =>
            {
                if (allowClose) return;
                e.Cancel = true;
                RequestClose();
            };
            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape && Overlay.Visibility == Visibility.Visible) CloseDialog(false);
            };
        }

        // ---------------------------------------------------------------- sayfa geçişleri

        void ShowPage(Pg p, bool forward, bool animate = true)
        {
            var next = PageOf(p);
            var old = currentEl;
            current = p;
            currentEl = next;
            UpdateChrome(p);

            if (old != null && old != next)
            {
                var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(110));
                fade.Completed += (s, e) =>
                {
                    if (old != currentEl) old.Visibility = Visibility.Collapsed;
                    old.BeginAnimation(OpacityProperty, null);
                    old.Opacity = 1;
                };
                old.BeginAnimation(OpacityProperty, fade);
            }

            foreach (var other in AllPages())
                if (other != next && other != old) other.Visibility = Visibility.Collapsed;

            next.Visibility = Visibility.Visible;
            if (!animate) { next.Opacity = 1; return; }

            var tt = (TranslateTransform)next.RenderTransform;
            next.Opacity = 0;
            var delay = TimeSpan.FromMilliseconds(90);
            next.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)) { BeginTime = delay });
            tt.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(forward ? 34 : -34, 0, TimeSpan.FromMilliseconds(380))
            {
                BeginTime = delay,
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
        }

        static void FadeIn(UIElement el)
        {
            el.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
        }

        string[] StepLabels()
        {
            if (!maintenance && action == "kur")
                return new[] { "Hoş Geldiniz", "Kurulum Konumu", "Discord Sürümü", "Kurulum", "Tamamlandı" };
            return new[] { "İşlem Seçimi", action == "kaldir" ? "Onay" : "Discord Sürümü", "İşlem", "Tamamlandı" };
        }

        int StepIndex(Pg p)
        {
            bool fresh = !maintenance && action == "kur";
            switch (p)
            {
                case Pg.Welcome: return 0;
                case Pg.Location: return 1;
                case Pg.Version: return fresh ? 2 : 1;
                case Pg.Manage: return 0;
                case Pg.Uninstall: return 1;
                case Pg.Progress: return fresh ? 3 : 2;
                case Pg.Done: return fresh ? 4 : 3;
                default: return fresh ? 3 : 2;
            }
        }

        void UpdateChrome(Pg p)
        {
            BuildSteps(StepLabels(), StepIndex(p), p == Pg.Done);

            BtnCancel.Visibility = (p == Pg.Done || p == Pg.Error) ? Visibility.Collapsed : Visibility.Visible;
            BtnCancel.IsEnabled = p != Pg.Progress;
            BtnBack.Visibility = Visibility.Collapsed;
            BtnAlt.Visibility = Visibility.Collapsed;
            BtnNext.Visibility = Visibility.Visible;
            BtnNext.IsEnabled = true;
            BtnBack.Content = "Geri";

            switch (p)
            {
                case Pg.Welcome:
                    BtnNext.Content = "İleri";
                    break;
                case Pg.Location:
                    BtnBack.Visibility = Visibility.Visible;
                    BtnNext.Content = "İleri";
                    break;
                case Pg.Version:
                    BtnBack.Visibility = Visibility.Visible;
                    BtnNext.Content = action == "guncelle" ? "Güncellemeyi Başlat" : action == "onar" ? "Onarımı Başlat" : "Kurulumu Başlat";
                    break;
                case Pg.Manage:
                    BtnNext.Visibility = Visibility.Collapsed;
                    break;
                case Pg.Uninstall:
                    if (!cli.OpenUninstall || existing != null) BtnBack.Visibility = maintenance && !cli.OpenUninstall ? Visibility.Visible : Visibility.Collapsed;
                    BtnNext.Content = "Kaldır";
                    break;
                case Pg.Progress:
                    BtnNext.Visibility = Visibility.Collapsed;
                    break;
                case Pg.Done:
                    BtnNext.Content = "Bitir";
                    break;
                case Pg.Error:
                    BtnBack.Visibility = Visibility.Visible;
                    BtnBack.Content = "Yeniden Dene";
                    BtnAlt.Visibility = (lastError != null && lastError.NeedsAdmin) ? Visibility.Visible : Visibility.Collapsed;
                    BtnNext.Content = "Kapat";
                    break;
            }
        }

        void BuildSteps(string[] labels, int active, bool allDone)
        {
            StepsPanel.Children.Clear();
            for (int i = 0; i < labels.Length; i++)
            {
                bool done = allDone || i < active;
                bool cur = !allDone && i == active;

                var dot = new Border
                {
                    Width = 26, Height = 26, CornerRadius = new CornerRadius(13), VerticalAlignment = VerticalAlignment.Center,
                    BorderThickness = new Thickness(cur ? 2 : 1.5),
                    BorderBrush = done ? (Brush)FindResource("Accent") : cur ? (Brush)FindResource("Accent") : (Brush)FindResource("Border"),
                    Background = done ? (Brush)FindResource("AccentGradient") : Brushes.Transparent
                };
                if (done)
                {
                    dot.Child = new System.Windows.Shapes.Path
                    {
                        Data = Geometry.Parse("M7,13 L11.5,17.5 L19,9"), Stroke = new SolidColorBrush(Color.FromRgb(0x1A, 0x0F, 0x20)),
                        StrokeThickness = 2.2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
                        Stretch = Stretch.None, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(-3, -3, 0, 0)
                    };
                }
                else
                {
                    dot.Child = new TextBlock
                    {
                        Text = (i + 1).ToString(), FontSize = 12, FontWeight = FontWeights.SemiBold,
                        Foreground = cur ? (Brush)FindResource("Accent") : (Brush)FindResource("TextMute"),
                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                    };
                }

                var label = new TextBlock
                {
                    Text = labels[i], FontSize = 14, Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
                    FontWeight = cur ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = cur ? (Brush)FindResource("TextMain") : done ? (Brush)FindResource("TextDim") : (Brush)FindResource("TextMute")
                };

                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 20) };
                row.Children.Add(dot);
                row.Children.Add(label);
                StepsPanel.Children.Add(row);
            }
        }

        // ---------------------------------------------------------------- gezinme

        void OnNext()
        {
            switch (current)
            {
                case Pg.Welcome:
                    ShowLocationPage(true);
                    break;
                case Pg.Location:
                    try
                    {
                        string full = Operations.ValidateDir(PathBox.Text, false);
                        PathBox.Text = full;
                    }
                    catch (SetupException ex)
                    {
                        PathError.Text = ex.Message;
                        PathError.Visibility = Visibility.Visible;
                        return;
                    }
                    ShowVersionPage();
                    break;
                case Pg.Version:
                    if (!items.Any(i => i.IsSelected))
                    {
                        VersionError.Text = "Lütfen en az bir Discord sürümü seçin.";
                        VersionError.Visibility = Visibility.Visible;
                        return;
                    }
                    StartOperation();
                    break;
                case Pg.Uninstall:
                    StartOperation();
                    break;
                case Pg.Done:
                    FinishAndClose();
                    break;
                case Pg.Error:
                    allowClose = true;
                    Close();
                    break;
            }
        }

        void OnBack()
        {
            switch (current)
            {
                case Pg.Location:
                    ShowPage(Pg.Welcome, false);
                    break;
                case Pg.Version:
                    if (maintenance) ShowPage(Pg.Manage, false);
                    else ShowLocationPage(false);
                    break;
                case Pg.Uninstall:
                    ShowPage(Pg.Manage, false);
                    break;
                case Pg.Error:
                    StartOperation();
                    break;
            }
        }

        void ShowLocationPage(bool forward)
        {
            long bytes = 0;
            try { bytes = Payload.EstimatedBytes(); } catch { }
            try { bytes += new FileInfo(Paths.CurrentExe()).Length; } catch { }
            double mb = Math.Max(1, Math.Ceiling(bytes / 1048576.0));
            SpaceText.Text = "Gerekli disk alanı: yaklaşık " + mb + " MB";
            ShowPage(Pg.Location, forward);
        }

        void FillManage()
        {
            if (existing != null)
            {
                string v = string.IsNullOrEmpty(existing.Version) ? "bilinmiyor" : "v" + existing.Version;
                string n = string.IsNullOrEmpty(payloadVersion) ? "" : "\nBu sihirbazdaki sürüm: v" + payloadVersion;
                ManageLead.Text = "Kurulu sürüm: " + v + n + "\nKonum: " + existing.InstallDir;
            }
            else
            {
                ManageLead.Text = "Ne yapmak istersiniz?";
            }
        }

        void ShowVersionPage()
        {
            LoadVersionItems();
            VersionTitle.Text = "Discord Sürümünü Seçin";
            VersionLead.Text = action == "guncelle"
                ? "Güncellemek istediğiniz Discord sürümlerini işaretleyin."
                : action == "onar"
                    ? "Onarmak istediğiniz Discord sürümlerini işaretleyin."
                    : "forscord'u kurmak istediğiniz Discord sürümlerini işaretleyin.";
            ShowPage(Pg.Version, true);
        }

        void LoadVersionItems()
        {
            items.Clear();
            var scan = DiscordScanner.Scan(cli.DiscordBase);
            bool anyPhoenix = false, anyRunning = false, anyOther = false;
            foreach (var d in scan)
            {
                var it = new VersionItem { Install = d, Title = d.DisplayName, Enabled = d.Found };
                if (!d.Found)
                {
                    it.Subtitle = "Bu bilgisayarda bulunamadı";
                    it.StatusText = "Bulunamadı";
                    it.StatusBrush = (Brush)FindResource("TextMute");
                }
                else
                {
                    var parts = new List<string> { "Sürüm " + d.AppVersion };
                    if (d.HasPhoenix) { parts.Add("Phoenix algılandı"); anyPhoenix = true; }
                    if (d.Running) { parts.Add("çalışıyor"); anyRunning = true; }
                    it.Subtitle = string.Join(" · ", parts);
                    it.StatusText = d.StatusText;
                    switch (d.State)
                    {
                        case PatchState.forscord: it.StatusBrush = (Brush)FindResource("Success"); break;
                        case PatchState.Other: it.StatusBrush = (Brush)FindResource("Warn"); anyOther = true; break;
                        case PatchState.Broken: it.StatusBrush = (Brush)FindResource("Danger"); break;
                        default: it.StatusBrush = (Brush)FindResource("TextDim"); break;
                    }
                    if (action == "kur") it.IsSelected = d.State != PatchState.Other;
                    else it.IsSelected = d.State == PatchState.forscord || d.State == PatchState.Broken ||
                                         (existing != null && existing.Entries.Any(e => e.Key == d.Key));
                }
                items.Add(it);
            }
            if (action != "kur" && !items.Any(i => i.IsSelected))
                foreach (var i in items.Where(i => i.Enabled)) i.IsSelected = true;

            VersionList.ItemsSource = null;
            VersionList.ItemsSource = items;
            VersionError.Visibility = Visibility.Collapsed;

            var notes = new List<string>();
            if (anyRunning) notes.Add("Çalışan Discord, işlem sırasında kapatılır.");
            if (anyPhoenix) notes.Add("Discord Phoenix algılandı; forscord klasik istemciyle çalışır, bu yüzden klasik istemci seçilir.");
            if (anyOther) notes.Add("Başka bir mod kurulu olan sürümde mevcut yama forscord ile değiştirilir; kaldırınca özgün Discord dosyaları geri yüklenir.");
            VersionNote.Text = string.Join(" ", notes);

            if (!items.Any(i => i.Enabled))
            {
                VersionError.Text = "Bu bilgisayarda Discord bulunamadı. Önce Discord'u kurup bir kez açın, sonra sihirbazı yeniden çalıştırın.";
                VersionError.Visibility = Visibility.Visible;
            }
        }

        void Browse()
        {
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
            {
                dlg.Description = "forscord'un kurulacağı klasörü seçin";
                dlg.ShowNewFolderButton = true;
                try { if (Directory.Exists(PathBox.Text)) dlg.SelectedPath = PathBox.Text; } catch { }
                if (dlg.ShowDialog(new Win32Owner(new WindowInteropHelper(this).Handle)) == System.Windows.Forms.DialogResult.OK)
                    PathBox.Text = dlg.SelectedPath;
            }
        }

        // ---------------------------------------------------------------- işlem

        SetupOptions BuildOptions()
        {
            var o = new SetupOptions
            {
                Action = action,
                DiscordBase = cli.DiscordBase,
                NoRegistry = cli.NoRegistry,
                SettingsRoot = cli.SettingsRoot,
                Version = payloadVersion,
                DeleteSettings = action == "kaldir" && ChkDeleteSettings.IsChecked == true
            };
            if (action == "kaldir")
            {
                o.InstallDir = existing != null && !string.IsNullOrEmpty(existing.InstallDir) ? existing.InstallDir : cli.ResolveInstallDir();
            }
            else
            {
                o.InstallDir = maintenance && existing != null ? existing.InstallDir : PathBox.Text;
                o.Keys = items.Where(i => i.IsSelected && i.Enabled).Select(i => i.Install.Key).ToList();
                lastTargets = items.Where(i => i.IsSelected && i.Enabled).Select(i => i.Install).ToList();
            }
            return o;
        }

        void StartOperation()
        {
            busy = true;
            lastOptions = BuildOptions();
            var opt = lastOptions;

            ProgressValue = 0;
            ProgressTitle.Text = "Dosyalar Hazırlanıyor...";
            ProgressDetail.Text = "";
            ShowPage(Pg.Progress, true);
            StartProgressAnimations();

            Task.Run(() =>
            {
                try
                {
                    var res = Operations.Run(opt, p => Dispatcher.BeginInvoke(new Action(() => OnProgress(p))));
                    Dispatcher.BeginInvoke(new Action(() => OnFinished(res, null)));
                }
                catch (SetupException ex)
                {
                    Dispatcher.BeginInvoke(new Action(() => OnFinished(null, ex)));
                }
                catch (Exception ex)
                {
                    var se = new SetupException("Beklenmeyen bir hata oluştu.", ex.Message);
                    Dispatcher.BeginInvoke(new Action(() => OnFinished(null, se)));
                }
            });
        }

        void OnProgress(Prog p)
        {
            ProgressTitle.Text = p.Title;
            ProgressDetail.Text = p.Detail ?? "";
            SetProgress(p.Percent);
        }

        async void OnFinished(SetupResult res, SetupException err)
        {
            if (err == null) SetProgress(100);
            await Task.Delay(err == null ? 900 : 250);
            busy = false;
            StopProgressAnimations();
            if (err != null)
            {
                lastError = err;
                ErrorMessage.Text = err.Message;
                ErrorDetail.Text = err.Detail ?? "";
                ErrorDetailBox.Visibility = string.IsNullOrEmpty(err.Detail) ? Visibility.Collapsed : Visibility.Visible;
                ShowPage(Pg.Error, true);
                return;
            }
            lastResult = res;
            FillDone(res);
            ShowPage(Pg.Done, true);
            PlayDoneBadge();
        }

        void FillDone(SetupResult res)
        {
            switch (action)
            {
                case "guncelle":
                    DoneTitle.Text = "Güncelleme Başarıyla Tamamlandı";
                    DoneLead.Text = "forscord güncel sürüme getirildi.";
                    break;
                case "onar":
                    DoneTitle.Text = "Onarım Başarıyla Tamamlandı";
                    DoneLead.Text = "forscord kurulumu onarıldı.";
                    break;
                case "kaldir":
                    DoneTitle.Text = "Kaldırma Başarıyla Tamamlandı";
                    DoneLead.Text = "forscord kaldırıldı ve özgün Discord dosyalarınız geri yüklendi.";
                    break;
                default:
                    DoneTitle.Text = "Kurulum Başarıyla Tamamlandı";
                    DoneLead.Text = "forscord, Discord'unuza kuruldu. Discord'u başlattığınızda forscord ayarlarını Kullanıcı Ayarları'nda bulabilirsiniz.";
                    break;
            }

            var panel = new StackPanel();
            foreach (var l in res.Lines) panel.Children.Add(Bullet(l, (Brush)FindResource("TextDim")));
            foreach (var w in res.Warnings) panel.Children.Add(Bullet("Uyarı: " + w, (Brush)FindResource("Warn")));
            DoneLines.ItemsSource = null;
            DoneLines.Items.Clear();
            foreach (UIElement c in panel.Children.Cast<UIElement>().ToList())
            {
                panel.Children.Remove(c);
                DoneLines.Items.Add(c);
            }
            ChkLaunch.IsChecked = cli.DiscordBase == null;
            ChkLaunch.IsEnabled = cli.DiscordBase == null;
        }

        static UIElement Bullet(string text, Brush brush)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            sp.Children.Add(new Ellipse { Width = 5, Height = 5, Fill = brush, Margin = new Thickness(2, 7, 11, 0), VerticalAlignment = VerticalAlignment.Top });
            sp.Children.Add(new TextBlock { Text = text, Foreground = brush, FontSize = 13.5, TextWrapping = TextWrapping.Wrap, MaxWidth = 520 });
            return sp;
        }

        void FinishAndClose()
        {
            if (ChkLaunch.IsChecked == true && cli.DiscordBase == null)
            {
                try
                {
                    DiscordInstall target = null;
                    if (action == "kaldir") target = DiscordScanner.Scan(null).FirstOrDefault(d => d.Found);
                    else target = lastTargets.FirstOrDefault();
                    if (target != null) DiscordScanner.Launch(target);
                }
                catch
                {
                    // Başlatılamazsa sessizce geçilir; kullanıcı Discord'u kendisi açabilir.
                }
            }
            allowClose = true;
            Close();
        }

        void RestartAsAdmin()
        {
            try
            {
                var psi = new ProcessStartInfo(Paths.CurrentExe(), "--yonetici" + (cli.DiscordBase != null ? " --discord-kok \"" + cli.DiscordBase + "\"" : ""))
                {
                    UseShellExecute = true,
                    Verb = "runas"
                };
                Process.Start(psi);
                allowClose = true;
                Close();
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // Kullanıcı izin penceresini reddetti
                ErrorMessage.Text = "Yönetici izni verilmedi. Kurulumu yönetici izniyle sürdürmek için izin penceresinde \"Evet\" seçeneğini seçin.";
            }
        }

        // ---------------------------------------------------------------- iletişim kutusu

        Task<bool> ShowDialogAsync(string title, string text, string yes, string no)
        {
            DialogTitle.Text = title;
            DialogText.Text = text;
            DialogYes.Content = yes;
            DialogNo.Content = no;
            dialogTcs = new TaskCompletionSource<bool>();
            Overlay.Visibility = Visibility.Visible;
            FadeIn(Overlay);
            DialogYes.Focus();
            return dialogTcs.Task;
        }

        void CloseDialog(bool result)
        {
            Overlay.Visibility = Visibility.Collapsed;
            var t = dialogTcs;
            dialogTcs = null;
            if (t != null) t.TrySetResult(result);
        }

        async void RequestClose()
        {
            if (dialogTcs != null) return;
            if (current == Pg.Done || current == Pg.Error)
            {
                allowClose = true;
                Close();
                return;
            }
            bool ok;
            if (busy)
                ok = await ShowDialogAsync("İşlem sürüyor",
                    "Şu anda dosyalar güncelleniyor. Şimdi çıkmak Discord kurulumunuzun yarım kalmasına neden olabilir. Yine de çıkmak istiyor musunuz?",
                    "Evet, Çık", "Hayır, Devam Et");
            else
                ok = await ShowDialogAsync("Kurulumdan çıkılsın mı?",
                    "İşlem henüz başlamadı; çıkarsanız Discord'unuzda hiçbir değişiklik yapılmaz.",
                    "Evet, Çık", "Hayır");
            if (ok)
            {
                allowClose = true;
                Close();
            }
        }

        // ---------------------------------------------------------------- animasyonlar

        public double ProgressValue
        {
            get { return (double)GetValue(ProgressValueProperty); }
            set { SetValue(ProgressValueProperty, value); }
        }

        static void OnProgressChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((MainWindow)d).ApplyProgress((double)e.NewValue);
        }

        void ApplyProgress(double v)
        {
            PercentText.Text = "%" + (int)Math.Round(v);
            double w = BarTrack.ActualWidth;
            if (w <= 0) w = 420;
            BarFill.Width = Math.Max(0, Math.Min(w, w * v / 100.0));
        }

        void SetProgress(double target)
        {
            if (target < ProgressValue) target = ProgressValue;
            BeginAnimation(ProgressValueProperty, new DoubleAnimation(target, TimeSpan.FromMilliseconds(480))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
        }

        void StartAmbientAnimations()
        {
            LogoGlow.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.OpacityProperty,
                new DoubleAnimation(0.22, 0.6, TimeSpan.FromSeconds(2.4)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() });
        }

        void StartProgressAnimations()
        {
            double w = BarTrack.ActualWidth > 0 ? BarTrack.ActualWidth : 420;
            ShimmerShift.BeginAnimation(TranslateTransform.XProperty,
                new DoubleAnimation(-110, w, TimeSpan.FromSeconds(1.5)) { RepeatBehavior = RepeatBehavior.Forever });
            var pulse = new DoubleAnimation(1.0, 1.08, TimeSpan.FromSeconds(0.9)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() };
            LogoPulse.BeginAnimation(ScaleTransform.ScaleXProperty, pulse);
            LogoPulse.BeginAnimation(ScaleTransform.ScaleYProperty, pulse);
        }

        void StopProgressAnimations()
        {
            ShimmerShift.BeginAnimation(TranslateTransform.XProperty, null);
            LogoPulse.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            LogoPulse.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        }

        void PlayDoneBadge()
        {
            var a = new DoubleAnimation(0.55, 1, TimeSpan.FromMilliseconds(520)) { EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.6 }, BeginTime = TimeSpan.FromMilliseconds(120) };
            DoneBadgeScale.BeginAnimation(ScaleTransform.ScaleXProperty, a);
            DoneBadgeScale.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }

        // ---------------------------------------------------------------- otomasyon (test ve ekran görüntüsü)

        Task Wait(int ms) { return Task.Delay(ms); }

        void Shot(string name)
        {
            string dir = cli.Automation;
            Directory.CreateDirectory(dir);
            UpdateLayout();
            int w = (int)Math.Ceiling(ActualWidth), h = (int)Math.Ceiling(ActualHeight);
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x3E)), null, new Rect(0, 0, w, h));
                dc.DrawRectangle(new VisualBrush(this)
                {
                    Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top,
                    ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, w, h)
                }, null, new Rect(0, 0, w, h));
            }
            var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var f = File.Create(System.IO.Path.Combine(dir, name + ".png"))) enc.Save(f);
        }

        async Task RunAutomation()
        {
            int code = 0;
            var log = new System.Text.StringBuilder();
            try
            {
                await Wait(900);
                if (!maintenance)
                {
                    Shot("01-hos-geldiniz");
                    LicenseToggle.IsChecked = true; await Wait(400); Shot("02-lisans"); LicenseToggle.IsChecked = false;
                    OnNext(); await Wait(900); Shot("03-konum");
                    OnNext(); await Wait(900); Shot("04-discord-surumu");
                    OnNext();
                    await Wait(1500); Shot("05-ilerleme-1");
                    await Wait(1500); Shot("06-ilerleme-2");
                    int guard = 0;
                    while (current == Pg.Progress && guard++ < 200) await Wait(100);
                    await Wait(900); Shot("07-tamamlandi");
                    log.AppendLine("kurulum sayfası sonucu: " + current + " | " + string.Join(" / ", lastResult != null ? lastResult.Lines : new List<string>()));
                    if (current != Pg.Done) code = 1;

                    // Aynı süreçte, mevcut kurulum bulunmuş gibi yönetim ekranını göster
                    maintenance = true; action = "kur";
                    existing = InstallState.Load(PathBox.Text);
                    FillManage();
                    ShowPage(Pg.Manage, true); await Wait(900); Shot("08-yonetim");
                    action = "guncelle"; ShowVersionPage(); await Wait(900); Shot("09-guncelle-surum");
                    action = "kaldir"; ShowPage(Pg.Uninstall, true); await Wait(900); Shot("10-kaldir-onay");
                    ChkDeleteSettings.IsChecked = false;
                    var t = ShowDialogAsync("Kurulumdan çıkılsın mı?", "İşlem henüz başlamadı; çıkarsanız Discord'unuzda hiçbir değişiklik yapılmaz.", "Evet, Çık", "Hayır");
                    await Wait(500); Shot("11-onay-penceresi"); CloseDialog(false);
                    OnNext();
                    await Wait(1500); Shot("12-kaldirma-ilerleme");
                    guard = 0;
                    while (current == Pg.Progress && guard++ < 200) await Wait(100);
                    await Wait(900); Shot("13-kaldirma-tamam");
                    log.AppendLine("kaldırma sonucu: " + current + " | " + string.Join(" / ", lastResult != null ? lastResult.Lines : new List<string>()));
                    if (current != Pg.Done) code = 1;
                }
                else
                {
                    Shot("01-mevcut");
                }

                lastError = new SetupException("Bu işlem için yönetici izni gerekiyor.", "Erişim engellendi: C:\\Ornek\\klasor", true);
                ErrorMessage.Text = lastError.Message; ErrorDetail.Text = lastError.Detail; ErrorDetailBox.Visibility = Visibility.Visible;
                ShowPage(Pg.Error, true); await Wait(900); Shot("14-hata");
            }
            catch (Exception ex)
            {
                log.AppendLine("OTOMASYON HATASI: " + ex);
                code = 2;
            }
            try { File.WriteAllText(System.IO.Path.Combine(cli.Automation, "otomasyon.txt"), log.ToString() + "kod=" + code); } catch { }
            allowClose = true;
            Application.Current.Shutdown(code);
        }
    }
}
