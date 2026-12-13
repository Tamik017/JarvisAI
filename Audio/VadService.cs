using VadSharp;
using System;
using System.Collections.Generic;
using System.IO;

namespace JarvisApp.Audio;

public class VadService
{
    private readonly string _modelPath;
    private readonly VadDetector _vadDetector;

    public VadService(string modelPath)
    {
        _modelPath = modelPath;
        if (!File.Exists(_modelPath))
        {
            throw new FileNotFoundException("VAD model not found. Please ensure silero_vad.onnx is in the resources folder and copied to output.", _modelPath);
        }

        // Параметры VAD (можно вынести в appsettings.json)
        const int sampleRate = 16000;
        const float threshold = 0.5f;
        const int minSpeechDurationMs = 250;
        const float maxSpeechDurationSeconds = float.PositiveInfinity;
        const int minSilenceDurationMs = 500; // 500 мс тишины для остановки (можно настроить)
        const int speechPadMs = 30;

        _vadDetector = new VadDetector(_modelPath, threshold, sampleRate,
                                       minSpeechDurationMs, maxSpeechDurationSeconds,
                                       minSilenceDurationMs, speechPadMs);
    }

    /// <summary>
    /// Анализирует WAV-файл и возвращает список сегментов, содержащих речь.
    /// </summary>
    public List<VadSpeechSegment> GetSpeechSegments(string wavFilePath)
    {
        return _vadDetector.GetSpeechSegmentList(wavFilePath);
    }
}