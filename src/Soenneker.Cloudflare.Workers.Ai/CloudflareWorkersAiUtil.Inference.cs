using Microsoft.Extensions.Logging;
using Soenneker.Cloudflare.OpenApiClient;
using Soenneker.Cloudflare.OpenApiClient.Models;
using Soenneker.Cloudflare.Workers.Ai.Dtos;
using Soenneker.Extensions.Task;
using Soenneker.Extensions.ValueTask;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Cloudflare.Workers.Ai;

public sealed partial class CloudflareWorkersAiUtil
{



    private static readonly Action<ILogger, string?, string?, Exception?> _logRunGeneric =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Running Workers AI model {ModelName} through the generic endpoint in account {AccountId}");
    private static readonly Action<ILogger, string?, Exception?> _logRanGeneric =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Successfully ran Workers AI model {ModelName} through the generic endpoint");
    private static readonly Action<ILogger, string?, string?, Exception?> _logGenericFailed =
        LoggerMessage.Define<string?, string?>(LogLevel.Error, default, "Failed to run Workers AI model {ModelName} through the generic endpoint in account {AccountId}");

    public async ValueTask<WorkersAiPostRunGeneric200Response?> RunGeneric(string accountId, WorkersAiPostRunGenericRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountId);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Model);

        _logRunGeneric(_logger, request.Model, accountId, null);

        try
        {
            CloudflareOpenApiClient client = await _clientUtil.Get(cancellationToken).NoSync();
            WorkersAiPostRunGeneric200Response? response = await client.Accounts[accountId].Ai.Run
                .PostAsync(request, cancellationToken: cancellationToken)
                .NoSync();

            _logRanGeneric(_logger, request.Model, null);
            return response;
        }
        catch (Exception exception)
        {
            _logGenericFailed(_logger, request.Model, accountId, exception);
            throw;
        }
    }

    public ValueTask<WorkersAiPostRunGeneric200Response?> GenerateText(string accountId, string modelName, string prompt, int? maxTokens = null,
        double? temperature = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prompt);

        var input = new Dictionary<string, object> { ["prompt"] = prompt };
        AddOptional(input, "max_tokens", maxTokens);
        AddOptional(input, "temperature", temperature);
        return RunGeneric(accountId, CreateGenericRequest(modelName, input), cancellationToken);
    }

    public ValueTask<WorkersAiPostRunGeneric200Response?> Chat(string accountId, string modelName, IReadOnlyCollection<CloudflareWorkersAiMessage> messages,
        int? maxTokens = null, double? temperature = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(messages);
        if (messages.Count == 0)
            throw new ArgumentException("At least one message must be supplied.", nameof(messages));

        var payload = new List<Dictionary<string, object>>(messages.Count);
        foreach (CloudflareWorkersAiMessage message in messages)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(message.Role);
            ArgumentException.ThrowIfNullOrWhiteSpace(message.Content);
            payload.Add(new Dictionary<string, object> { ["role"] = message.Role, ["content"] = message.Content });
        }

        var input = new Dictionary<string, object> { ["messages"] = payload };
        AddOptional(input, "max_tokens", maxTokens);
        AddOptional(input, "temperature", temperature);
        return RunGeneric(accountId, CreateGenericRequest(modelName, input), cancellationToken);
    }

    public ValueTask<WorkersAiPostRunGeneric200Response?> GenerateEmbeddings(string accountId, string modelName, IReadOnlyCollection<string> text,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Count == 0)
            throw new ArgumentException("At least one string must be supplied.", nameof(text));

        return RunGeneric(accountId, CreateGenericRequest(modelName, new Dictionary<string, object> { ["text"] = text.ToArray() }), cancellationToken);
    }

    public ValueTask<WorkersAiPostRunGeneric200Response?> GenerateImage(string accountId, string modelName, string prompt, string? negativePrompt = null,
        int? width = null, int? height = null, int? steps = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prompt);

        var input = new Dictionary<string, object> { ["prompt"] = prompt };
        AddOptional(input, "negative_prompt", negativePrompt);
        AddOptional(input, "width", width);
        AddOptional(input, "height", height);
        AddOptional(input, "num_steps", steps);
        return RunGeneric(accountId, CreateGenericRequest(modelName, input), cancellationToken);
    }

    public ValueTask<WorkersAiPostRunGeneric200Response?> Transcribe(string accountId, string modelName, byte[] audio, string? language = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(audio);
        if (audio.Length == 0)
            throw new ArgumentException("Audio content cannot be empty.", nameof(audio));

        var input = new Dictionary<string, object> { ["audio"] = Convert.ToBase64String(audio) };
        AddOptional(input, "language", language);
        return RunGeneric(accountId, CreateGenericRequest(modelName, input), cancellationToken);
    }

    public ValueTask<WorkersAiPostRunGeneric200Response?> Translate(string accountId, string modelName, string text, string sourceLanguage,
        string targetLanguage, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceLanguage);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetLanguage);

        var input = new Dictionary<string, object>
        {
            ["text"] = text,
            ["source_lang"] = sourceLanguage,
            ["target_lang"] = targetLanguage
        };
        return RunGeneric(accountId, CreateGenericRequest(modelName, input), cancellationToken);
    }

    private static WorkersAiPostRunGenericRequest CreateGenericRequest(string modelName, Dictionary<string, object> input)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelName);
        return new WorkersAiPostRunGenericRequest
        {
            Model = modelName,
            Input = new WorkersAiPostRunGenericRequestInput { AdditionalData = input }
        };
    }

    private static void AddOptional<T>(Dictionary<string, object> input, string key, T? value)
    {
        if (value is not null)
            input[key] = value;
    }
}
