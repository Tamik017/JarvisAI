using System;
using System.Threading.Tasks;
using Windows.Media.SpeechSynthesis;
using Windows.Media.Playback;
using Windows.Media.Core;

namespace JarvisApp.Services;

public class TtsService : IDisposable
{
    private readonly SpeechSynthesizer _synthesizer;
    private readonly MediaPlayer _mediaPlayer;

    public TtsService()
    {
        _synthesizer = new SpeechSynthesizer();
        _mediaPlayer = new MediaPlayer();

        // Попробуем выбрать русский голос, если он есть в системе
        try
        {
            // Ищем голос, который поддерживает русский язык
            foreach (var voice in SpeechSynthesizer.AllVoices)
            {
                if (voice.Language.StartsWith("ru"))
                {
                    _synthesizer.Voice = voice;
                    break;
                }
            }
        }
        catch
        {
            // Если не нашли, будет использован голос по умолчанию
        }
    }

    public async Task SpeakAsync(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        try
        {
            // 1. Генерируем аудиопоток из текста
            SpeechSynthesisStream stream = await _synthesizer.SynthesizeTextToStreamAsync(text);

            // 2. Воспроизводим его
            _mediaPlayer.Source = MediaSource.CreateFromStream(stream, stream.ContentType);
            _mediaPlayer.Play();

            // Ждем, пока воспроизведение не закончится (опционально, но полезно для последовательности)
            // В реальном приложении лучше использовать события, но для MVP достаточно так:
            while (_mediaPlayer.PlaybackSession.PlaybackState == MediaPlaybackState.Playing)
            {
                await Task.Delay(100);
            }
        }
        catch (Exception ex)
        {
            // В случае ошибки просто выводим в консоль, чтобы не ронять приложение
            System.Diagnostics.Debug.WriteLine($"TTS Error: {ex.Message}");
        }
    }

    public void Dispose()
    {
        _mediaPlayer?.Dispose();
    }
}