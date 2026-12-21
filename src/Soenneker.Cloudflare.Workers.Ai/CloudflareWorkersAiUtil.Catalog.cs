using Soenneker.Cloudflare.OpenApiClient.Models;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace Soenneker.Cloudflare.Workers.Ai;

public sealed partial class CloudflareWorkersAiUtil
{
    private static readonly string[] _modelNameKeys = ["name", "id", "model"];

    public ValueTask<WorkersAiSearchModel200Response?> ListModels(string accountId, string? task = null, string? author = null,
        bool? hideExperimental = null, int? page = null, int? perPage = null, CancellationToken cancellationToken = default) =>
        SearchModels(accountId, task: task, author: author, hideExperimental: hideExperimental, page: page, perPage: perPage,
            cancellationToken: cancellationToken);

    public async ValueTask<WorkersAiSearchModel200ResponseAnyOf1ResultItem?> GetModel(string accountId, string modelName,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelName);
        WorkersAiSearchModel200Response? response = await SearchModels(accountId, search: modelName, perPage: 100, cancellationToken: cancellationToken);
        if (response?.WorkersAiSearchModel200ResponseAnyOf1?.Result is { } models)
        {
            foreach (var model in models)
                if (HasModelName(model.AdditionalData, modelName))
                    return model;
        }
        else if (response?.WorkersAiSearchModel200ResponseAnyOf2?.Data is { } data)
        {
            foreach (var item in data)
                if (HasModelName(item.AdditionalData, modelName))
                    return CopyModel(item.AdditionalData);
        }

        return null;
    }

    public async IAsyncEnumerable<WorkersAiSearchModel200ResponseAnyOf1ResultItem> EnumerateModels(string accountId, string? search = null,
        string? task = null, string? author = null, bool? hideExperimental = null, int pageSize = 100,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        var page = 1;

        while (true)
        {
            WorkersAiSearchModel200Response? response = await SearchModels(accountId, search, task, author, hideExperimental, page, pageSize,
                cancellationToken);
            var models = response?.WorkersAiSearchModel200ResponseAnyOf1?.Result;
            var data = response?.WorkersAiSearchModel200ResponseAnyOf2?.Data;
            int count = models?.Count ?? data?.Count ?? 0;
            for (int i = 0; i < count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return models is not null ? models[i] : CopyModel(data![i].AdditionalData);
            }

            if (count < pageSize)
                yield break;

            page++;
        }
    }

    public ValueTask<WorkersAiSearchTask200Response?> ListTasks(string accountId, CancellationToken cancellationToken = default) =>
        SearchTasks(accountId, cancellationToken);

    public ValueTask<WorkersAiSearchAuthor200Response?> ListAuthors(string accountId, CancellationToken cancellationToken = default) =>
        SearchAuthors(accountId, cancellationToken);

    private static WorkersAiSearchModel200ResponseAnyOf1ResultItem CopyModel(IDictionary<string, object> data)
    {
        var model = new WorkersAiSearchModel200ResponseAnyOf1ResultItem();
        if (model.AdditionalData is Dictionary<string, object> fields)
            fields.EnsureCapacity(data.Count);
        if (data is Dictionary<string, object> source)
        {
            foreach (var pair in source)
                model.AdditionalData.Add(pair.Key, pair.Value);
        }
        else
        {
            foreach (var pair in data)
                model.AdditionalData.Add(pair.Key, pair.Value);
        }
        return model;
    }

    private static bool HasModelName(IDictionary<string, object> data, string modelName)
    {
        foreach (string key in _modelNameKeys)
        {
            if (data.TryGetValue(key, out object? value) && value is string text &&
                string.Equals(text, modelName, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
