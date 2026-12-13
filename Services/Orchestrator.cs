using JarvisApp.Audio;
using System.Threading.Tasks;

namespace JarvisApp.Services;

public class Orchestrator
{
    private readonly SpeechRecognitionService _ears;
    private readonly OllamaService _brain;

    public Orchestrator(SpeechRecognitionService ears, OllamaService brain)
    {
        _ears = ears;
        _brain = brain;
    }

    public async Task<string?> ListenAndExecuteAsync()
    {
        // 1. Слушаем и распознаем
        string? recognizedText = await _ears.ListenAndRecognizeAsync();

        if (string.IsNullOrWhiteSpace(recognizedText))
        {
            return null; // Ничего не услышали
        }

        // 2. Отправляем в мозг
        string response = await _brain.ProcessCommandAsync(recognizedText);

        // 3. Возвращаем ответ (позже мы передадим его в TTS и UI)
        return response;
    }
}