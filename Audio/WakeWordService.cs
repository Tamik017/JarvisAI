using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace JarvisApp.Audio;

public class WakeWordService : IDisposable
{
    private readonly string _vadModelPath;
    private readonly string _whisperModelPath;
    private CancellationTokenSource? _cts;
    private Task? _listeningTask;

    // Событие, которое сработает, когда услышим "Джарвис"
    public event EventHandler? WakeWordDetected;

    public WakeWordService(string vadModelPath, string whisperModelPath)
    {
        _vadModelPath = vadModelPath;
        _whisperModelPath = whisperModelPath;
    }

    public void Start()
    {
        _cts = new CancellationTokenSource();
        _listeningTask = Task.Run(() => ListenLoop(_cts.Token));
    }

    public void Stop()
    {
        _cts?.Cancel();
    }

    private async Task ListenLoop(CancellationToken token)
    {
        // Инициализируем сервисы один раз для этого потока
        var vad = new VadService(_vadModelPath);
        var whisper = new WhisperService(_whisperModelPath);
        var tempWav = Path.Combine(Path.GetTempPath(), $"wake_{Guid.NewGuid()}.wav");

        while (!token.IsCancellationRequested)
        {
            try
            {
                var recorder = new AudioRecorderService(tempWav);

                // Записываем короткий кусок (например, 2.5 секунды)
                recorder.StartRecording();
                await Task.Delay(2500, token);
                await recorder.StopRecordingAsync();

                // Проверяем через VAD, есть ли там вообще речь (чтобы не гонять Whisper на тишину)
                var segments = vad.GetSpeechSegments(tempWav);
                if (segments.Count > 0)
                {
                    string text = await whisper.TranscribeAsync(tempWav);
                    text = text.ToLower().Trim();

                    // Если услышали "джарвис" или "jarvis"
                    if (text.Contains("джарвис") || text.Contains("jarvis") || text.Contains("жарвис"))
                    {
                        // Очищаем файл перед событием
                        if (File.Exists(tempWav)) File.Delete(tempWav);

                        // Вызываем событие
                        WakeWordDetected?.Invoke(this, EventArgs.Empty);

                        // Пауза, чтобы не зацикливаться на нашем же голосе
                        await Task.Delay(5000, token);
                    }
                }
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"WakeWord error: {ex.Message}");
                await Task.Delay(1000, token); // Пауза при ошибке
            }
        }

        if (File.Exists(tempWav)) try { File.Delete(tempWav); } catch { }
        whisper.Dispose();
    }

    public void Dispose()
    {
        Stop();
        _cts?.Dispose();
    }
}