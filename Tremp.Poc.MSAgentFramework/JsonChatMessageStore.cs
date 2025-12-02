using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace Tremp.Poc.MSAgentFramework
{
    public class JsonChatMessageStore : ChatMessageStore
    {
        private readonly string _filePath;
        private readonly JsonSerializerOptions _jsonOptions;

        public JsonChatMessageStore(string filePath = "chat_history_poc.json")
        {
            _filePath = filePath;
            ThreadDbKey = null;

            _jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true
            };
        }

        public JsonChatMessageStore(
            string filePath,
            JsonElement serializedStoreState,
            JsonSerializerOptions jsonSerializerOptions = null)
        {
            _filePath = filePath;
            _jsonOptions = jsonSerializerOptions ?? new JsonSerializerOptions
            {
                WriteIndented = true
            };

            if (serializedStoreState.ValueKind == JsonValueKind.String)
            {
                ThreadDbKey = serializedStoreState.Deserialize<string>(_jsonOptions);
            }
        }

        public string ThreadDbKey { get; set; }

        public override async Task AddMessagesAsync(
            IEnumerable<ChatMessage> messages,
            CancellationToken cancellationToken = default)
        {
            ThreadDbKey ??= Guid.NewGuid().ToString();

            var store = await LoadStoreAsync();

            if (!store.Conversations.TryGetValue(ThreadDbKey, out var list))
            {
                list = [];
                store.Conversations[ThreadDbKey] = list;
            }

            foreach (var message in messages)
            {
                list.Add(new StoredMessage
                {
                    MessageId = message.MessageId ?? Guid.NewGuid().ToString(),
                    Role = message.Role.ToString(),
                    Content = message.Text ?? string.Empty,
                    Timestamp = DateTime.UtcNow
                });
            }

            await SaveStoreAsync(store);
        }

        public override async Task<IEnumerable<ChatMessage>> GetMessagesAsync(
            CancellationToken cancellationToken = default)
        {
            if (ThreadDbKey is null)
                return [];

            if (!File.Exists(_filePath))
                return [];

            var store = await LoadStoreAsync();

            if (!store.Conversations.TryGetValue(ThreadDbKey, out var list))
                return [];

            return list
                .OrderBy(x => x.Timestamp)
                .Select(x =>
                {
                    var role = new ChatRole(x.Role);
                    var msg = new ChatMessage(role, x.Content)
                    {
                        MessageId = x.MessageId
                    };
                    return msg;
                })
                .ToList();
        }

        public override JsonElement Serialize(JsonSerializerOptions jsonSerializerOptions = null)
        {
            return JsonSerializer.SerializeToElement(ThreadDbKey, jsonSerializerOptions ?? _jsonOptions);
        }

        private class ChatStore
        {
            public Dictionary<string, List<StoredMessage>> Conversations { get; set; } = new();
        }

        private class StoredMessage
        {
            public string MessageId { get; set; } = string.Empty;
            public string Role { get; set; } = string.Empty;
            public string Content { get; set; } = string.Empty;
            public DateTime Timestamp { get; set; }
        }

        private async Task<ChatStore> LoadStoreAsync()
        {
            if (!File.Exists(_filePath))
                return new ChatStore();

            var json = await File.ReadAllTextAsync(_filePath);
            return JsonSerializer.Deserialize<ChatStore>(json, _jsonOptions) ?? new ChatStore();
        }

        private async Task SaveStoreAsync(ChatStore store)
        {
            var json = JsonSerializer.Serialize(store, _jsonOptions);
            await File.WriteAllTextAsync(_filePath, json);
        }
    }
}