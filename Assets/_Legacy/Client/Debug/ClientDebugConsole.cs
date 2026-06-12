using System.Collections.Generic;
using Legacy.Shared.Console;

namespace Legacy.Client.Debugging
{
    /// <summary>
    /// Consola de debug en cliente. 
    /// No tiene UI, solo acumula mensajes; la UI los lee de aquí.
    /// </summary>
    public class ClientDebugConsole
    {
        private readonly List<ConsoleMessage> _messages = new();
        public IReadOnlyList<ConsoleMessage> Messages => _messages;

        public void Log(ConsoleChannel channel, string sender, string text)
        {
            var msg = new ConsoleMessage
            {
                Channel = channel,
                Sender = sender,
                Text = text,
                Timestamp = UnityEngine.Time.unscaledTime
            };

            _messages.Add(msg);
            UnityEngine.Debug.Log($"[{channel}] {sender}: {text}");
        }

        // Helpers
        public void LogDebug(string text) => Log(ConsoleChannel.Debug, "Client", text);
        public void LogSystem(string text) => Log(ConsoleChannel.System, "System", text);
        public void LogError(string text) => Log(ConsoleChannel.Error, "Client", text);
    }
}