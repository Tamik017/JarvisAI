using System;
using System.Threading.Tasks;
using JarvisApp.Tools;
using OllamaSharp;
using OllamaSharp.Models.Chat;
using System.Collections.Generic;
using static OllamaSharp.Models.Chat.Message;
using ChatRole = OllamaSharp.Models.Chat.ChatRole;
using Message = OllamaSharp.Models.Chat.Message;
using System.Net.Http;

namespace JarvisApp.Services;

public class OllamaService
{
    private readonly OllamaApiClient _client;
    private readonly List<Message> _chatHistory;

    public OllamaService(string ollamaUrl, string modelName)
    {
        // Создаем HttpClient с таймаутом 5 минут и адресом Ollama
        var httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(5),
            BaseAddress = new Uri(ollamaUrl)
        };

        // Передаем именно httpClient
        _client = new OllamaApiClient(httpClient);
        _client.SelectedModel = modelName;

        // Инициализируем историю
        _chatHistory = new List<Message>
        {
            new Message
            {
                Role = ChatRole.System,
                Content = "Ты — Джарвис, голосовой ассистент. " +
                          "КРИТИЧЕСКОЕ ПРАВИЛО: Отвечай ТОЛЬКО на последнее сообщение пользователя. " +
                          "Не приплетай факты из предыдущих ответов (например, не говори про оперативную память, если тебя спросили только про время). " +
                          "Если пользователь просит выключить или перезагрузить компьютер, " +
                          "ты ОБЯЗАН немедленно вызвать инструмент ShutdownPC или RestartPC. " +
                          "Не задавай текстовых вопросов вроде 'Вы уверены?', программа сама покажет окно подтверждения. " +
                          "Для остальных запросов (RAM, время, открыть/закрыть программу) тоже сразу вызывай инструменты." 
            }
        };
    }

    public async Task<string> ProcessCommandAsync(string userText)
    {
        _chatHistory.Add(new Message { Role = ChatRole.User, Content = userText });

        // Создаем запрос с нашими инструментами
        var chatRequest = new ChatRequest
        {
            Messages = _chatHistory.ToArray(),
            Tools = new Tool[]
            {
                new GetFreeRamTool(),
                new GetTimeTool(),
                new OpenAppTool(),
                new CloseAppTool(),
                new ShutdownPCTool(),
                new RestartPCTool()
            }
        };

        // Цикл нужен для того, чтобы: 
        // 1. Модель попросила вызвать инструмент.
        // 2. Мы его вызвали и отправили результат.
        // 3. Модель прочитала результат и выдала финальный текст.
        while (true)
        {
            var responseBuilder = new System.Text.StringBuilder();
            var toolCalls = new List<ToolCall>();

            await foreach (var stream in _client.ChatAsync(chatRequest))
            {
                if (stream?.Message?.Content != null)
                {
                    responseBuilder.Append(stream.Message.Content);
                }
                if (stream?.Message?.ToolCalls != null)
                {
                    toolCalls.AddRange(stream.Message.ToolCalls);
                }
            }

            string content = responseBuilder.ToString();

            // ВАЖНО: Сохраняем ответ ассистента ВМЕСТЕ с ToolCalls в историю
            // Если этого не сделать, модель не будет помнить, что уже вызвала инструмент!
            _chatHistory.Add(new Message
            {
                Role = ChatRole.Assistant,
                Content = content,
                ToolCalls = toolCalls.Count > 0 ? toolCalls.ToArray() : null
            });

            if (toolCalls.Count == 0)
            {
                if (_chatHistory.Count > 11)
                {
                    _chatHistory.RemoveAt(1);
                }
                return content;
            }

            foreach (var call in toolCalls)
            {
                string result = "";
                try
                {
                    switch (call.Function.Name)
                    {
                        case "GetTime":
                            result = SystemTools.GetTime();
                            break;
                        case "GetFreeRam":
                            result = SystemTools.GetFreeRam();
                            break;
                        case "OpenApp":
                            var appName = call.Function.Arguments?["appName"]?.ToString();
                            if (string.IsNullOrWhiteSpace(appName)) result = "Ошибка: не указано имя приложения.";
                            else result = SystemTools.OpenApp(appName);
                            break;
                        case "CloseApp":
                            var closeAppName = call.Function.Arguments?["appName"]?.ToString();
                            if (string.IsNullOrWhiteSpace(closeAppName)) result = "Ошибка: не указано имя приложения.";
                            else result = SystemTools.CloseApp(closeAppName);
                            break;
                        case "ShutdownPC":
                            result = SystemTools.ShutdownPC();
                            break; 
                        case "RestartPC":
                            result = SystemTools.RestartPC();
                            break;
                        default:
                            result = "Неизвестный инструмент.";
                            break;
                    }
                }
                catch (Exception ex)
                {
                    result = $"Ошибка выполнения: {ex.Message}";
                }

                _chatHistory.Add(new Message
                {
                    Role = ChatRole.Tool,
                    Content = result
                });
            }

            chatRequest = new ChatRequest
            {
                Messages = _chatHistory.ToArray(),
                Tools = chatRequest.Tools
            };
        }
    }
}