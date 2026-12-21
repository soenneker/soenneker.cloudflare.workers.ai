using Soenneker.Utils.File.Abstract;
using Microsoft.Extensions.Logging;
using Soenneker.Cloudflare.OpenApiClient;
using Soenneker.Cloudflare.OpenApiClient.Models;
using Soenneker.Cloudflare.HttpClient.Abstract;
using Soenneker.Cloudflare.Utils.Client.Abstract;
using Soenneker.Cloudflare.Workers.Ai.Abstract;
using Soenneker.Extensions.Task;
using Soenneker.Extensions.ValueTask;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Cloudflare.Workers.Ai;

/// <inheritdoc cref="ICloudflareWorkersAiUtil"/>
public sealed partial class CloudflareWorkersAiUtil : ICloudflareWorkersAiUtil
{
    private static readonly Action<ILogger, string?, string?, Exception?> _logRun =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Running Workers AI model {ModelName} in account {AccountId}");
    private static readonly Action<ILogger, string?, Exception?> _logRan =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Successfully ran Workers AI model {ModelName}");
    private static readonly Action<ILogger, string?, string?, Exception?> _logRunFailed =
        LoggerMessage.Define<string?, string?>(LogLevel.Error, default, "Failed to run Workers AI model {ModelName} in account {AccountId}");
    private static readonly Action<ILogger, string?, Exception?> _logSearch =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Searching Workers AI models in account {AccountId}");
    private static readonly Action<ILogger, string?, Exception?> _logSearchFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Failed to search Workers AI models in account {AccountId}");
    private static readonly Action<ILogger, string?, string?, Exception?> _logGetSchema =
        LoggerMessage.Define<string?, string?>(LogLevel.Information, default, "Getting schema for Workers AI model {ModelName} in account {AccountId}");
    private static readonly Action<ILogger, string?, Exception?> _logGotSchema =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Successfully retrieved schema for Workers AI model {ModelName}");
    private static readonly Action<ILogger, string?, string?, Exception?> _logSchemaFailed =
        LoggerMessage.Define<string?, string?>(LogLevel.Error, default, "Failed to get schema for Workers AI model {ModelName} in account {AccountId}");
    private static readonly Action<ILogger, string?, Exception?> _logGetTasks =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Getting Workers AI tasks for account {AccountId}");
    private static readonly Action<ILogger, string?, Exception?> _logTasksFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Failed to get Workers AI tasks for account {AccountId}");
    private static readonly Action<ILogger, string?, Exception?> _logGetAuthors =
        LoggerMessage.Define<string?>(LogLevel.Information, default, "Getting Workers AI authors for account {AccountId}");
    private static readonly Action<ILogger, string?, Exception?> _logAuthorsFailed =
        LoggerMessage.Define<string?>(LogLevel.Error, default, "Failed to get Workers AI authors for account {AccountId}");

    private readonly ICloudflareClientUtil _clientUtil;
    private readonly ICloudflareHttpClient _httpClientUtil;
    private readonly ILogger<CloudflareWorkersAiUtil> _logger;

    private readonly IFileUtil _fileUtil;

    public CloudflareWorkersAiUtil(ICloudflareClientUtil clientUtil, ICloudflareHttpClient httpClientUtil, ILogger<CloudflareWorkersAiUtil> logger, IFileUtil fileUtil)
    {
        _fileUtil = fileUtil;
        _clientUtil = clientUtil;
        _httpClientUtil = httpClientUtil;
        _logger = logger;
    }

    public async ValueTask<WorkersAiPostRunModel200Response?> Run(string accountId, string modelName, WorkersAiPostRunModelRequest input,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountId);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelName);
        ArgumentNullException.ThrowIfNull(input);

        _logRun(_logger, modelName, accountId, null);

        try
        {
            CloudflareOpenApiClient client = await _clientUtil.Get(cancellationToken).NoSync();
            WorkersAiPostRunModel200Response? response = await client.Accounts[accountId].Ai.Run[modelName]
                .PostAsync(input, cancellationToken: cancellationToken)
                .NoSync();

            _logRan(_logger, modelName, null);
            return response;
        }
        catch (Exception exception)
        {
            _logRunFailed(_logger, modelName, accountId, exception);
            throw;
        }
    }

    public async ValueTask<WorkersAiSearchModel200Response?> SearchModels(string accountId, string? search = null, string? task = null,
        string? author = null, bool? hideExperimental = null, int? page = null, int? perPage = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountId);

        _logSearch(_logger, accountId, null);

        try
        {
            CloudflareOpenApiClient client = await _clientUtil.Get(cancellationToken).NoSync();
            var endpoint = client.Accounts[accountId].Ai.Models.Search;
            WorkersAiSearchModel200Response? response;
            if (search is null && task is null && author is null && hideExperimental is null && page is null && perPage is null)
            {
                response = await endpoint.GetAsync(cancellationToken: cancellationToken).NoSync();
            }
            else
            {
                response = await endpoint.GetAsync(config =>
                {
                    config.QueryParameters.Search = search;
                    config.QueryParameters.Task = task;
                    config.QueryParameters.Author = author;
                    config.QueryParameters.HideExperimental = hideExperimental;
                    config.QueryParameters.Page = page;
                    config.QueryParameters.PerPage = perPage;
                }, cancellationToken).NoSync();
            }

            _logger.LogInformation("Successfully searched Workers AI models");
            return response;
        }
        catch (Exception exception)
        {
            _logSearchFailed(_logger, accountId, exception);
            throw;
        }
    }

    public async ValueTask<WorkersAiGetModelSchema200Response?> GetModelSchema(string accountId, string modelName,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountId);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelName);

        _logGetSchema(_logger, modelName, accountId, null);

        try
        {
            CloudflareOpenApiClient client = await _clientUtil.Get(cancellationToken).NoSync();
            WorkersAiGetModelSchema200Response? response = await client.Accounts[accountId].Ai.Models.Schema.GetAsync(config =>
            {
                config.QueryParameters.Model = modelName;
            }, cancellationToken).NoSync();

            _logGotSchema(_logger, modelName, null);
            return response;
        }
        catch (Exception exception)
        {
            _logSchemaFailed(_logger, modelName, accountId, exception);
            throw;
        }
    }

    public async ValueTask<WorkersAiSearchTask200Response?> SearchTasks(string accountId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountId);

        _logGetTasks(_logger, accountId, null);

        try
        {
            CloudflareOpenApiClient client = await _clientUtil.Get(cancellationToken).NoSync();
            WorkersAiSearchTask200Response? response = await client.Accounts[accountId].Ai.Tasks.Search
                .GetAsync(cancellationToken: cancellationToken)
                .NoSync();

            _logger.LogInformation("Successfully retrieved Workers AI tasks");
            return response;
        }
        catch (Exception exception)
        {
            _logTasksFailed(_logger, accountId, exception);
            throw;
        }
    }

    public async ValueTask<WorkersAiSearchAuthor200Response?> SearchAuthors(string accountId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountId);

        _logGetAuthors(_logger, accountId, null);

        try
        {
            CloudflareOpenApiClient client = await _clientUtil.Get(cancellationToken).NoSync();
            WorkersAiSearchAuthor200Response? response = await client.Accounts[accountId].Ai.Authors.Search
                .GetAsync(cancellationToken: cancellationToken)
                .NoSync();

            _logger.LogInformation("Successfully retrieved Workers AI authors");
            return response;
        }
        catch (Exception exception)
        {
            _logAuthorsFailed(_logger, accountId, exception);
            throw;
        }
    }
}
