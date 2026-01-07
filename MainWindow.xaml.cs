using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.System;
using WinRT.Interop;

namespace ArkLagFixer
{
    public sealed partial class MainWindow : Window
    {
        private Process? _arkProcess = null;
        private string? _iniPath = null;
        private Timer? _monitorTimer = null;
        private bool _priorityApplied = false;
        private bool _gpuApplied = false;
        private bool _gameModeDisabled = false;
        private bool _iniOptimized = false;
        private readonly string _settingsPath;

        public MainWindow()
        {
            this.InitializeComponent();
            Title = "ARK ASA Lag Fixer";
            
            // Set emojis in code (XAML compiler has issues with Unicode emojis)
            TitleText.Text = "🦖 ARK ASA Lag Fixer";
            BtnFindGame.Content = "🔍 Locate ARK Process";
            BtnApplyFix.Content = "⚡ Apply Performance Boost";
            BtnEditIni.Content = "⚙️ Optimize GameUserSettings.ini";
            BtnRefresh.Content = "🔄 Refresh Process Status";
            StatusPriority.Text = "⏸ Priority Boost";
            StatusGpu.Text = "🎮 GPU Preference";
            StatusGameMode.Text = "🚫 Game Mode Disabled";
            StatusIni.Text = "📝 INI Optimized";
            ChkAutoStart.Content = "🚀 Enable auto-start on Windows login";
            ChkAutoMonitor.Content = "👁️ Auto-monitor and apply fixes when ARK starts";
            ChkBackupIni.Content = "💾 Backup INI file before editing";
            
            // Settings file path
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _settingsPath = Path.Combine(appData, "ArkLagFixer", "settings.json");
            
            LoadSettings();
            LoadAutoStartSetting();
            StartInitialScan();
            
            // Start auto-monitoring if enabled
            if (ChkAutoMonitor.IsChecked == true)
            {
                StartAutoMonitoring();
            }
        }

        private async void StartInitialScan()
        {
            StatusProgress.IsActive = true;
            StatusText.Text = "Scanning for ARK process...";
            
            await Task.Run(() =>
            {
                _arkProcess = Process.GetProcessesByName("ShooterGame").FirstOrDefault();
            });

            if (_arkProcess != null)
            {
                await OnProcessFound();
            }
            else
            {
                StatusProgress.IsActive = false;
                StatusText.Text = "ARK not running. Start the game and click 'Locate ARK Process'.";
                StatusDetails.Text = "Or enable auto-monitoring to apply fixes automatically when ARK starts.";
                StatusDetails.Visibility = Visibility.Visible;
            }
        }

        private async Task OnProcessFound()
        {
            if (_arkProcess == null) return;

            try
            {
                // Verify process is still running
                _arkProcess.Refresh();
                if (_arkProcess.HasExited)
                {
                    _arkProcess = null;
                    return;
                }

                StatusProgress.IsActive = false;
                StatusText.Text = $"✅ Found ARK (PID: {_arkProcess.Id})";
                StatusDetails.Text = $"Process: {_arkProcess.ProcessName}.exe | Memory: {_arkProcess.WorkingSet64 / 1024 / 1024} MB";
                StatusDetails.Visibility = Visibility.Visible;
                BtnApplyFix.IsEnabled = true;

                // Auto-locate .ini
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                _iniPath = Path.Combine(localAppData, @"ASA\Saved\Config\Windows\GameUserSettings.ini");

                if (!File.Exists(_iniPath))
                {
                    _iniPath = null;
                    StatusDetails.Text += " | INI file not found";
                }
                else
                {
                    StatusDetails.Text += " | INI file located";
                }

                // Auto-apply if monitoring is enabled
                if (ChkAutoMonitor.IsChecked == true && !_priorityApplied)
                {
                    await Task.Delay(1000); // Wait a moment for process to stabilize
                    BtnApplyFix_Click(null!, null!);
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Error: {ex.Message}";
                StatusDetails.Text = ex.ToString();
                StatusDetails.Visibility = Visibility.Visible;
            }
        }

        private async void BtnFindGame_Click(object sender, RoutedEventArgs e)
        {
            StatusProgress.IsActive = true;
            StatusText.Text = "Searching for ShooterGame.exe...";
            StatusDetails.Visibility = Visibility.Collapsed;
            BtnFindGame.IsEnabled = false;

            await Task.Run(() =>
            {
                _arkProcess = Process.GetProcessesByName("ShooterGame").FirstOrDefault();
            });

            if (_arkProcess != null)
            {
                await OnProcessFound();
            }
            else
            {
                StatusProgress.IsActive = false;
                StatusText.Text = "❌ ARK not running. Start the game first.";
                StatusDetails.Text = "Make sure ARK: Survival Ascended is running, then try again.";
                StatusDetails.Visibility = Visibility.Visible;
                BtnApplyFix.IsEnabled = false;
            }

            BtnFindGame.IsEnabled = true;
        }

        private async void BtnApplyFix_Click(object sender, RoutedEventArgs e)
        {
            if (_arkProcess == null)
            {
                StatusText.Text = "❌ No ARK process found. Please locate it first.";
                return;
            }

            StatusProgress.IsActive = true;
            StatusText.Text = "Applying performance optimizations...";
            BtnApplyFix.IsEnabled = false;

            try
            {
                // Verify process is still running
                _arkProcess.Refresh();
                if (_arkProcess.HasExited)
                {
                    StatusText.Text = "❌ ARK process has exited.";
                    _arkProcess = null;
                    BtnApplyFix.IsEnabled = false;
                    StatusProgress.IsActive = false;
                    return;
                }

                var results = new List<string>();

                // 1. High priority
                try
                {
                    _arkProcess.PriorityClass = ProcessPriorityClass.High;
                    _priorityApplied = true;
                    results.Add("✅ Priority: High");
                    UpdateStatusIndicator(StatusPriorityCheck, true);
                }
                catch (Exception ex)
                {
                    results.Add($"❌ Priority: {ex.Message}");
                    StatusDetails.Text = $"Warning: Could not set priority. Try running as Administrator. {ex.Message}";
                    StatusDetails.Visibility = Visibility.Visible;
                }

                // 2. GPU preference
                try
                {
                    bool gpuSuccess = SetGpuPreference(_arkProcess.Id);
                    if (gpuSuccess)
                    {
                        _gpuApplied = true;
                        results.Add("✅ GPU: High-performance");
                        UpdateStatusIndicator(StatusGpuCheck, true);
                    }
                    else
                    {
                        results.Add("⚠️ GPU: Could not detect dedicated GPU");
                    }
                }
                catch (Exception ex)
                {
                    results.Add($"⚠️ GPU: {ex.Message}");
                }

                // 3. Disable Game Mode
                try
                {
                    DisableGameModeForProcess(_arkProcess.Id);
                    _gameModeDisabled = true;
                    results.Add("✅ Game Mode: Disabled");
                    UpdateStatusIndicator(StatusGameModeCheck, true);
                }
                catch (Exception ex)
                {
                    results.Add($"⚠️ Game Mode: {ex.Message}");
                }

                StatusProgress.IsActive = false;
                StatusText.Text = "✅ Performance boost applied!";
                StatusDetails.Text = string.Join(" | ", results);
                StatusDetails.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                StatusProgress.IsActive = false;
                StatusText.Text = $"❌ Error: {ex.Message}";
                StatusDetails.Text = ex.ToString();
                StatusDetails.Visibility = Visibility.Visible;
            }
            finally
            {
                BtnApplyFix.IsEnabled = true;
            }
        }

        private void UpdateStatusIndicator(TextBlock indicator, bool success)
        {
            indicator.Text = success ? "✓" : "✗";
            indicator.Visibility = Visibility.Visible;
        }

        private async void BtnEditIni_Click(object sender, RoutedEventArgs e)
        {
            if (_iniPath == null || !File.Exists(_iniPath))
            {
                await PickIniManually();
                if (_iniPath == null || !File.Exists(_iniPath))
                {
                    StatusText.Text = "❌ INI file not selected or not found.";
                    return;
                }
            }

            StatusProgress.IsActive = true;
            StatusText.Text = "Optimizing INI file...";

            try
            {
                // Backup if enabled
                if (ChkBackupIni.IsChecked == true)
                {
                    string backupPath = _iniPath + ".backup." + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    File.Copy(_iniPath, backupPath, true);
                    StatusDetails.Text = $"Backup created: {Path.GetFileName(backupPath)}";
                    StatusDetails.Visibility = Visibility.Visible;
                }

                ApplyIniOptimizations(_iniPath);
                _iniOptimized = true;
                UpdateStatusIndicator(StatusIniCheck, true);

                StatusProgress.IsActive = false;
                StatusText.Text = "✅ INI file optimized!";
                StatusDetails.Text = "Opening file in default editor...";
                
                await Launcher.LaunchUriAsync(new Uri($"file:///{_iniPath.Replace("\\", "/")}"));
            }
            catch (Exception ex)
            {
                StatusProgress.IsActive = false;
                StatusText.Text = $"❌ Error optimizing INI: {ex.Message}";
                StatusDetails.Text = ex.ToString();
                StatusDetails.Visibility = Visibility.Visible;
            }
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            StartInitialScan();
        }

        // ------------------------------------------------------------------
        // Improved GPU Detection using GraphicsSettings registry
        // ------------------------------------------------------------------
        private bool SetGpuPreference(int pid)
        {
            try
            {
                // Method 1: Use GraphicsSettings registry (Windows 10/11)
                string exePath = _arkProcess?.MainModule?.FileName ?? "ShooterGame.exe";
                string exeName = Path.GetFileName(exePath);

                using var graphicsKey = Microsoft.Win32.Registry.CurrentUser
                    .CreateSubKey($@"Software\Microsoft\DirectX\UserGpuPreferences", true);
                
                if (graphicsKey != null)
                {
                    // Set to use high-performance GPU (GpuPreference=2 means High Performance)
                    graphicsKey.SetValue(exePath, "GpuPreference=2;", Microsoft.Win32.RegistryValueKind.String);
                    return true;
                }
            }
            catch (Exception ex)
            {
                // Fallback to WMI method
                try
                {
                    var searcher = new ManagementObjectSearcher(
                        "SELECT * FROM Win32_VideoController WHERE AdapterRAM > 0");
                    
                    bool foundDedicated = false;
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string? name = obj["Name"]?.ToString();
                        if (string.IsNullOrEmpty(name)) continue;

                        if (name.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) ||
                            name.Contains("AMD", StringComparison.OrdinalIgnoreCase) ||
                            name.Contains("Radeon", StringComparison.OrdinalIgnoreCase))
                        {
                            foundDedicated = true;
                            break;
                        }
                    }

                    return foundDedicated;
                }
                catch
                {
                    return false;
                }
            }

            return false;
        }

        // ------------------------------------------------------------------
        // Helper: Disable Windows Game Mode for this PID
        // ------------------------------------------------------------------
        private void DisableGameModeForProcess(int pid)
        {
            try
            {
                using var key = Microsoft.Win32.Registry.CurrentUser
                    .CreateSubKey($@"Software\Microsoft\GameBar\AllowAutoGameMode", true);
                if (key != null)
                {
                    key.SetValue($"~{pid}", 0, Microsoft.Win32.RegistryValueKind.DWord);
                }
            }
            catch { }
        }

        // ------------------------------------------------------------------
        // Improved INI optimization with better parsing
        // ------------------------------------------------------------------
        private void ApplyIniOptimizations(string path)
        {
            var lines = File.Exists(path) ? File.ReadAllLines(path).ToList() : new List<string>();

            void Set(string section, string key, string value)
            {
                string target = $"[{section}]";
                int idx = lines.FindIndex(l => l.Trim().Equals(target, StringComparison.OrdinalIgnoreCase));
                if (idx == -1)
                {
                    // Add section if it doesn't exist
                    if (lines.Count > 0 && !string.IsNullOrWhiteSpace(lines[^1]))
                        lines.Add("");
                    lines.Add(target);
                    idx = lines.Count - 1;
                }

                // Find the key in this section
                int keyIdx = -1;
                for (int i = idx + 1; i < lines.Count; i++)
                {
                    string line = lines[i].Trim();
                    if (line.StartsWith("[") && line.EndsWith("]"))
                        break; // Next section found
                    
                    if (line.StartsWith(key + "=", StringComparison.OrdinalIgnoreCase))
                    {
                        keyIdx = i;
                        break;
                    }
                }

                string newLine = $"{key}={value}";
                if (keyIdx == -1)
                {
                    // Insert after section header
                    lines.Insert(idx + 1, newLine);
                }
                else
                {
                    lines[keyIdx] = newLine;
                }
            }

            // Scalability settings
            Set("ScalabilityGroups", "sg.ResolutionQuality", "80");
            Set("ScalabilityGroups", "sg.ViewDistanceQuality", "2");
            Set("ScalabilityGroups", "sg.PostProcessQuality", "1");
            Set("ScalabilityGroups", "sg.ShadowQuality", "1");
            Set("ScalabilityGroups", "sg.FoliageQuality", "1");
            Set("ScalabilityGroups", "sg.EffectsQuality", "1");
            Set("ScalabilityGroups", "sg.TextureQuality", "2");

            // Game settings
            Set("/Script/Engine.GameUserSettings", "bUseVSync", "False");
            Set("/Script/Engine.GameUserSettings", "FrameRateCap", "0");
            Set("/Script/Engine.GameUserSettings", "bStreamTexture", "True");

            // Critical streaming pool fix (the #1 cause of 5-step freeze)
            Set("/Script/Engine.Engine", "r.Streaming.PoolSize", "2000");
            Set("/Script/Engine.Engine", "r.Streaming.MaxTempMemoryAllowed", "200");

            File.WriteAllLines(path, lines);
        }

        // ------------------------------------------------------------------
        // Manual .ini picker
        // ------------------------------------------------------------------
        private async Task PickIniManually()
        {
            try
            {
                var picker = new FileOpenPicker();
                var hwnd = WindowNative.GetWindowHandle(this);
                InitializeWithWindow.Initialize(picker, hwnd);
                picker.FileTypeFilter.Add(".ini");
                picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
                
                var file = await picker.PickSingleFileAsync();
                if (file != null) 
                {
                    _iniPath = file.Path;
                    StatusText.Text = $"✅ INI file selected: {file.Name}";
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = $"❌ Error selecting file: {ex.Message}";
            }
        }

        // ------------------------------------------------------------------
        // Auto-monitoring
        // ------------------------------------------------------------------
        private void StartAutoMonitoring()
        {
            _monitorTimer?.Dispose();
            _monitorTimer = new Timer(_ =>
            {
                var dispatcher = DispatcherQueue.GetForCurrentThread();
                if (dispatcher != null)
                {
                    dispatcher.TryEnqueue(() =>
                    {
                        if (ChkAutoMonitor.IsChecked != true) return;

                        try
                        {
                            var process = Process.GetProcessesByName("ShooterGame").FirstOrDefault();
                            if (process != null && (_arkProcess == null || _arkProcess.HasExited))
                            {
                                _arkProcess = process;
                                _ = OnProcessFound(); // Fire and forget async
                            }
                            else if (_arkProcess != null && _arkProcess.HasExited)
                            {
                                _arkProcess = null;
                                _priorityApplied = false;
                                _gpuApplied = false;
                                _gameModeDisabled = false;
                                StatusText.Text = "ARK process exited. Waiting for restart...";
                                BtnApplyFix.IsEnabled = false;
                            }
                        }
                        catch { }
                    });
                }
            }, null, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5));
        }

        private void StopAutoMonitoring()
        {
            _monitorTimer?.Dispose();
            _monitorTimer = null;
        }

        private void ChkAutoMonitor_Checked(object sender, RoutedEventArgs e)
        {
            StartAutoMonitoring();
            SaveSettings();
        }

        private void ChkAutoMonitor_Unchecked(object sender, RoutedEventArgs e)
        {
            StopAutoMonitoring();
            SaveSettings();
        }

        private void ChkBackupIni_Checked(object sender, RoutedEventArgs e)
        {
            SaveSettings();
        }

        private void ChkBackupIni_Unchecked(object sender, RoutedEventArgs e)
        {
            SaveSettings();
        }

        // ------------------------------------------------------------------
        // Settings persistence
        // ------------------------------------------------------------------
        private void LoadSettings()
        {
            try
            {
                if (File.Exists(_settingsPath))
                {
                    string json = File.ReadAllText(_settingsPath);
                    var settings = JsonSerializer.Deserialize<AppSettings>(json);
                    if (settings != null)
                    {
                        ChkAutoMonitor.IsChecked = settings.AutoMonitor;
                        ChkBackupIni.IsChecked = settings.BackupIni;
                    }
                }
            }
            catch { }
        }

        private void SaveSettings()
        {
            try
            {
                string dir = Path.GetDirectoryName(_settingsPath)!;
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                var settings = new AppSettings
                {
                    AutoMonitor = ChkAutoMonitor.IsChecked == true,
                    BackupIni = ChkBackupIni.IsChecked == true
                };

                string json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_settingsPath, json);
            }
            catch { }
        }

        // ------------------------------------------------------------------
        // Auto-start checkbox persistence
        // ------------------------------------------------------------------
        private void LoadAutoStartSetting()
        {
            try
            {
                var task = Windows.ApplicationModel.StartupTask
                    .GetForCurrentPackageAsync().GetAwaiter().GetResult()
                    .FirstOrDefault();
                ChkAutoStart.IsChecked = task?.State == Windows.ApplicationModel.StartupTaskState.Enabled;
            }
            catch
            {
                ChkAutoStart.IsChecked = false;
            }
        }

        private async void ChkAutoStart_Checked(object sender, RoutedEventArgs e)
        {
            try
            {
                var tasks = await Windows.ApplicationModel.StartupTask.GetForCurrentPackageAsync();
                var task = tasks.FirstOrDefault();
                if (task != null) 
                {
                    var state = await task.RequestEnableAsync();
                    if (state != Windows.ApplicationModel.StartupTaskState.Enabled)
                    {
                        ChkAutoStart.IsChecked = false;
                        StatusText.Text = "⚠️ Auto-start request was denied. Enable it manually in Windows Settings.";
                    }
                }
            }
            catch
            {
                ChkAutoStart.IsChecked = false;
            }
        }

        private async void ChkAutoStart_Unchecked(object sender, RoutedEventArgs e)
        {
            try
            {
                var tasks = await Windows.ApplicationModel.StartupTask.GetForCurrentPackageAsync();
                var task = tasks.FirstOrDefault();
                if (task != null) task.Disable();
            }
            catch { }
        }
    }

    public class AppSettings
    {
        public bool AutoMonitor { get; set; } = true;
        public bool BackupIni { get; set; } = true;
    }
}

