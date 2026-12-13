using NAudio.Wave;
using System;
using System.Threading.Tasks; // <-- Добавьте этот using

namespace JarvisApp.Audio;

public class AudioRecorderService : IDisposable
{
    private WaveInEvent? _waveIn;
    private WaveFileWriter? _waveWriter;
    private readonly string _outputFilePath;
    private TaskCompletionSource<bool>? _stopTcs; // <-- Добавляем для ожидания

    public event EventHandler<WaveInEventArgs>? DataAvailable;

    public AudioRecorderService(string outputFilePath)
    {
        _outputFilePath = outputFilePath;
    }

    public void StartRecording()
    {
        _waveIn = new WaveInEvent
        {
            WaveFormat = new WaveFormat(16000, 16, 1)
        };

        _waveWriter = new WaveFileWriter(_outputFilePath, _waveIn.WaveFormat);
        _stopTcs = new TaskCompletionSource<bool>(); // Инициализируем

        _waveIn.DataAvailable += OnDataAvailable;
        _waveIn.RecordingStopped += OnRecordingStopped;

        _waveIn.StartRecording();
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        _waveWriter?.Write(e.Buffer, 0, e.BytesRecorded);
        DataAvailable?.Invoke(this, e);
    }

    // Теперь это асинхронный метод, который ждет, пока файл полностью запишется
    public Task StopRecordingAsync()
    {
        if (_waveIn == null) return Task.CompletedTask;

        _waveIn.StopRecording();
        return _stopTcs?.Task ?? Task.CompletedTask;
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        // Здесь мы гарантируем, что писатель закрыт и данные сохранены на диск
        _waveWriter?.Dispose();
        _waveWriter = null;

        if (_waveIn != null)
        {
            _waveIn.DataAvailable -= OnDataAvailable;
            _waveIn.RecordingStopped -= OnRecordingStopped;
            _waveIn.Dispose();
            _waveIn = null;
        }

        // Сигнализируем, что запись полностью завершена и файл готов
        _stopTcs?.TrySetResult(true);
    }

    public void Dispose()
    {
        _waveWriter?.Dispose();
        _waveIn?.Dispose();
    }
}