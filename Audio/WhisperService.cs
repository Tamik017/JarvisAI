using Whisper.net;
using System;
using System.IO;
using System.Threading.Tasks;

namespace JarvisApp.Audio;

public class WhisperService : IDisposable
{
    private readonly WhisperFactory _whisperFactory;
    private readonly WhisperProcessor _processor;

    public WhisperService(string modelPath)
    {
        if (!File.Exists(modelPath))
        {
            throw new FileNotFoundException("Whisper model not found. Please ensure ggml-medium.bin is in the resources folder and copied to output.", modelPath);
        }

        // Создаем фабрику и процессор для модели
        _whisperFactory = WhisperFactory.FromPath(modelPath);
        _processor = _whisperFactory.CreateBuilder()
            .WithLanguage("ru") // Устанавливаем русский язык
            .Build();
    }

    /// <summary>
    /// Асинхронно распознает речь в WAV-файле.
    /// </summary>
    public async Task<string> TranscribeAsync(string wavFilePath)
    {
        if (!File.Exists(wavFilePath))
        {
            return string.Empty;
        }

        var resultBuilder = new System.Text.StringBuilder();

        // Открываем файл как поток (Stream) и передаем его в ProcessAsync
        using var fileStream = File.OpenRead(wavFilePath);
        await foreach (var result in _processor.ProcessAsync(fileStream))
        {
            resultBuilder.Append(result.Text);
        }

        return resultBuilder.ToString().Trim();
    }

    public void Dispose()
    {
        _processor?.Dispose();
        _whisperFactory?.Dispose();
    }
}