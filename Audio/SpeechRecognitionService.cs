using System;
using System.IO;
using System.Threading.Tasks;

namespace JarvisApp.Audio; // Убедитесь, что namespace правильный

public class SpeechRecognitionService
{
    private readonly AudioRecorderService _recorder;
    private readonly VadService _vad;
    private readonly WhisperService _whisper;
    private readonly string _tempWavPath;

    public SpeechRecognitionService(string vadModelPath, string whisperModelPath)
    {
        _tempWavPath = Path.Combine(Path.GetTempPath(), $"jarvis_{Guid.NewGuid()}.wav");
        _recorder = new AudioRecorderService(_tempWavPath);
        _vad = new VadService(vadModelPath);
        _whisper = new WhisperService(whisperModelPath);
    }

    public void StartRecording()
    {
        _recorder.StartRecording();
    }

    // Теперь это тоже асинхронный метод
    public async Task StopRecordingAsync()
    {
        await _recorder.StopRecordingAsync();
    }

    public async Task<string?> ListenAndRecognizeAsync()
    {
        try
        {
            var segments = _vad.GetSpeechSegments(_tempWavPath);
            if (segments.Count == 0)
            {
                return "VAD: Речи не обнаружено (слишком тихо или микрофон молчит).";
            }

            string recognizedText = await _whisper.TranscribeAsync(_tempWavPath);

            if (string.IsNullOrWhiteSpace(recognizedText))
            {
                return "Whisper: Речь найдена, но текст не распознан.";
            }

            return recognizedText;
        }
        catch (Exception ex)
        {
            return $"ОШИБКА: {ex.Message}";
        }
        finally
        {
            // Возвращаем удаление временного файла, чтобы не засорять диск
            if (File.Exists(_tempWavPath))
            {
                try { File.Delete(_tempWavPath); } catch { /* ignore */ }
            }
        }
    }

    public void Dispose()
    {
        _recorder?.Dispose();
        _whisper?.Dispose();
    }
}