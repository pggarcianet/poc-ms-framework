using Microsoft.Extensions.AI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Tremp.Poc.MSAgentFramework
{
    public static class ConversationStore
    {
        private static readonly string BaseDirectory = Path.Combine(
       AppContext.BaseDirectory,
       "conversations");

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true
        };

        static ConversationStore()
        {
            if (!Directory.Exists(BaseDirectory))
            {
                Directory.CreateDirectory(BaseDirectory);
            }
        }

        private static string GetFilePath(string sessionId)
            => Path.Combine(BaseDirectory, $"{sessionId}.json");

        public static async Task<List<ChatMessage>> LoadAsync(string sessionId)
        {
            var path = GetFilePath(sessionId);

            if (!File.Exists(path)) return [];

            var json = await File.ReadAllTextAsync(path);
            var dtoList = JsonSerializer.Deserialize<List<PersistedMessage>>(json, JsonOptions)
                          ?? [];

            return dtoList
                .ConvertAll(dto => new ChatMessage(
                    dto.Role.Equals("assistant", StringComparison.OrdinalIgnoreCase)
                        ? ChatRole.Assistant
                        : dto.Role.Equals("user", StringComparison.OrdinalIgnoreCase)
                            ? ChatRole.User
                            : ChatRole.System,
                    dto.Text));
        }

        public static async Task SaveAsync(string sessionId, List<ChatMessage> messages)
        {
            var path = GetFilePath(sessionId);

            var filtered = messages
                .Where(m =>
                    (m.Role == ChatRole.User || m.Role == ChatRole.Assistant) &&
                    !string.IsNullOrWhiteSpace(m.Text))
                .Select(m => new PersistedMessage
                {
                    Role = m.Role.ToString().ToLowerInvariant(),
                    Text = m.Text
                }).ToList();

            var json = JsonSerializer.Serialize(filtered, JsonOptions);
            await File.WriteAllTextAsync(path, json);
        }

        private class PersistedMessage
        {
            public string Role { get; set; } = default!;
            public string Text { get; set; } = default!;
        }
    }
}
