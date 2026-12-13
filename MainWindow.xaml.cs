using Hardcodet.Wpf.TaskbarNotification;
using Jarvis;
using Jarvis.Models;
using JarvisApp.Audio;
using JarvisApp.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using static JarvisApp.Tools.SystemTools;

namespace Jarvis
{
    public partial class MainWindow : Window
    {
        private readonly SpeechRecognitionService _ears;
        private readonly OllamaService _brain;
        private readonly TtsService _voice;
        private readonly WakeWordService _wakeWord;

        private bool _isRecording = false;

        public MainWindow()
        {
            InitializeComponent();

            // 1. Инициализация всех сервисов
            _ears = new SpeechRecognitionService("resources/silero_vad.onnx", "resources/ggml-medium.bin");
            _brain = new OllamaService("http://localhost:11434", "qwen3:8b");
            _voice = new TtsService();

            _wakeWord = new WakeWordService("resources/silero_vad.onnx", "resources/ggml-medium.bin");
            _wakeWord.WakeWordDetected += OnWakeWordDetected;
            _wakeWord.Start(); // Запускаем фоновое прослушивание "Джарвис"

            // 2. Загрузка истории из БД
            LoadHistory();

            // 3. Принудительная инициализация иконки в трее
            var trayIcon = (TaskbarIcon)FindResource("TrayIcon");
            if (trayIcon != null) trayIcon.Visibility = Visibility.Visible;

            // 4. Таймер обновления статуса системы (RAM)
            // Инициализация счетчика CPU

            var timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(2);
            timer.Tick += UpdateSystemStatus;
            timer.Start();
        }

        // ==========================================
        // ЛОГИКА WAKE-WORD (Активация по слову)
        // ==========================================
        private async void OnWakeWordDetected(object? sender, EventArgs e)
        {
            // 1. Останавливаем прослушивание сразу (это безопасно)
            _wakeWord.Stop();

            // 2. Показываем окно (обязательно через Dispatcher)
            this.Dispatcher.Invoke(() =>
            {
                this.Show();
                this.WindowState = WindowState.Normal;
                this.Activate();
                TxtStatus.Text = "Да, сэр?";
                TxtSubStatus.Text = "Слушаю...";
            });

            // 3. Говорим "Да, сэр?" (TTS работает асинхронно)
            await _voice.SpeakAsync("Да, сэр?");

            // 4. ВАЖНО: Запускаем запись ТОЛЬКО через Dispatcher!
            // Это заставит метод StartListeningForCommand выполняться в UI-потоке, 
            // где он имеет полное право менять кнопки и текст.
            this.Dispatcher.Invoke(() =>
            {
                StartListeningForCommand();
            });
        }

        // ==========================================
        // ЛОГИКА ЗАПИСИ И ОБРАБОТКИ КОМАНД
        // ==========================================
        private async void BtnRecord_Click(object sender, RoutedEventArgs e)
        {
            if (!_isRecording)
            {
                StartListeningForCommand();
            }
            else
            {
                await StopRecordingAndProcessAsync();
            }
        }

        private async void StartListeningForCommand()
        {
            if (_isRecording) return;

            _isRecording = true;
            BtnRecord.Content = "🛑 Остановить запись";
            BtnRecord.Background = System.Windows.Media.Brushes.Red;
            TxtStatus.Text = "Слушаю...";
            TxtSubStatus.Text = "";

            _ears.StartRecording();

            // Автоматическая остановка через 5 секунд
            await Task.Delay(5000);

            if (_isRecording)
            {
                await StopRecordingAndProcessAsync();
            }
        }

        private async Task StopRecordingAndProcessAsync()
        {
            if (!_isRecording) return;
            _isRecording = false;

            BtnRecord.IsEnabled = false;
            BtnRecord.Content = "Обработка...";
            BtnRecord.Background = System.Windows.Media.Brushes.Gray;
            TxtStatus.Text = "Анализирую...";

            try
            {
                await _ears.StopRecordingAsync();
                TxtSubStatus.Text = "Распознаю речь...";
                string? recognizedText = await _ears.ListenAndRecognizeAsync();

                if (string.IsNullOrWhiteSpace(recognizedText) || recognizedText.StartsWith("VAD:") || recognizedText.StartsWith("ОШИБКА:"))
                {
                    TxtStatus.Text = "Не расслышал вас, сэр.";
                    TxtSubStatus.Text = recognizedText;
                    await _voice.SpeakAsync("Не расслышал вас, сэр.");
                }
                else
                {
                    TxtStatus.Text = $"Вы: \"{recognizedText}\"";
                    TxtSubStatus.Text = "Думаю...";
                    string response = await _brain.ProcessCommandAsync(recognizedText);

                    TxtStatus.Text = $"Джарвис: \"{response}\"";
                    TxtSubStatus.Text = "Готово";
                    await _voice.SpeakAsync(response);

                    // Сохраняем в БД
                    App.Commands.Insert(new CommandRecord
                    {
                        Timestamp = DateTime.Now,
                        AudioText = recognizedText,
                        ToolName = "AI_Chat",
                        Result = response,
                        Status = "success"
                    });
                    LoadHistory();
                }
            }
            catch (Exception ex)
            {
                TxtStatus.Text = "Произошла ошибка.";
                TxtSubStatus.Text = ex.Message;

                App.Commands.Insert(new CommandRecord
                {
                    Timestamp = DateTime.Now,
                    AudioText = "Ошибка системы",
                    ToolName = "System",
                    Status = "error",
                    ErrorMessage = ex.Message
                });
                LoadHistory();
            }
            finally
            {
                // Возвращаем кнопку в исходное состояние
                BtnRecord.IsEnabled = true;
                BtnRecord.Content = "🎤 Нажмите и говорите";
                BtnRecord.Background = System.Windows.Media.Brushes.Cyan;

                // ВАЖНО: Возобновляем прослушивание "Джарвис"
                _wakeWord.Start();
            }
        }

        // ==========================================
        // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ (История, Статус, Окно)
        // ==========================================
        public class HistoryItem
        {
            public string UserText { get; set; } = string.Empty;
            public string Response { get; set; } = string.Empty;
        }

        private void LoadHistory()
        {
            var history = App.Commands.GetHistory(50);
            var displayList = new List<HistoryItem>();

            foreach (var cmd in history)
            {
                displayList.Add(new HistoryItem
                {
                    UserText = cmd.AudioText,
                    Response = cmd.Result ?? cmd.ErrorMessage ?? "Нет ответа"
                });
            }
            LstHistory.ItemsSource = displayList;
        }

        // --- Управление окном и треем ---
        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }

        // Крестик на UI просто скрывает окно
        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Hide();
        }

        // Пункт "Выход" в трее закрывает приложение полностью
        private void TrayExit_Click(object sender, RoutedEventArgs e)
        {
            System.Windows.Application.Current.Shutdown();
        }

        private void TrayIcon_TrayMouseDoubleClick(object sender, RoutedEventArgs e)
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            e.Cancel = true;
            this.Hide();
        }

        // --- Структуры и вызовы для получения CPU напрямую из Windows ---
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        public struct FILETIME
        {
            public uint dwLowDateTime;
            public uint dwHighDateTime;

            // Этот конструктор нужен для исправления ошибки CS8983 в C# 12
            public FILETIME()
            {
                dwLowDateTime = 0;
                dwHighDateTime = 0;
            }
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GetSystemTimes(out FILETIME lpIdleTime, out FILETIME lpKernelTime, out FILETIME lpUserTime);

        private ulong _prevIdleTime = 0;
        private ulong _prevKernelTime = 0;
        private ulong _prevUserTime = 0;

        private double GetCpuUsage()
        {
            if (!GetSystemTimes(out FILETIME idleTime, out FILETIME kernelTime, out FILETIME userTime))
                return 0;

            ulong idle = ((ulong)idleTime.dwHighDateTime << 32) | idleTime.dwLowDateTime;
            ulong kernel = ((ulong)kernelTime.dwHighDateTime << 32) | kernelTime.dwLowDateTime;
            ulong user = ((ulong)userTime.dwHighDateTime << 32) | userTime.dwLowDateTime;

            if (_prevIdleTime == 0)
            {
                _prevIdleTime = idle;
                _prevKernelTime = kernel;
                _prevUserTime = user;
                return 0;
            }

            ulong idleDiff = idle - _prevIdleTime;
            ulong kernelDiff = kernel - _prevKernelTime;
            ulong userDiff = user - _prevUserTime;

            _prevIdleTime = idle;
            _prevKernelTime = kernel;
            _prevUserTime = user;

            ulong totalSystemTime = kernelDiff + userDiff;
            if (totalSystemTime == 0) return 0;

            return (1.0 - ((double)idleDiff / totalSystemTime)) * 100.0;
        }

        private async void UpdateSystemStatus(object? sender, EventArgs e)
        {
            try
            {
                var statusText = await Task.Run(() =>
                {
                    // 1. CPU
                    double cpuUsage = GetCpuUsage();

                    // 2. RAM (используем классы из SystemTools)
                    double usedGb = 0, totalGb = 0;
                    try
                    {
                        var memStatus = new JarvisApp.Tools.MEMORYSTATUSEX();
                        if (JarvisApp.Tools.NativeMethods.GlobalMemoryStatusEx(memStatus))
                        {
                            totalGb = memStatus.ullTotalPhys / 1024.0 / 1024.0 / 1024.0;
                            double freeGb = memStatus.ullAvailPhys / 1024.0 / 1024.0 / 1024.0;
                            usedGb = totalGb - freeGb;
                        }
                    }
                    catch { }

                    // 3. Диск
                    string disk = "N/A";
                    try
                    {
                        var drive = new System.IO.DriveInfo("C");
                        disk = (drive.AvailableFreeSpace / 1024.0 / 1024.0 / 1024.0).ToString("F0") + " ГБ";
                    }
                    catch { }

                    return $"CPU: {cpuUsage:F0}% | RAM: {usedGb:F1}/{totalGb:F1} ГБ | Диск C: {disk}";
                });

                TxtSystemStatus.Text = statusText;
            }
            catch { }
        }
    }
}
