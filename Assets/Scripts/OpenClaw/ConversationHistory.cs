using System;
using System.Collections.Generic;

namespace OpenClaw
{
    /// <summary>
    /// Maintains the rolling message history sent to OpenClaw with each request.
    /// </summary>
    public class ConversationHistory
    {
        private readonly int _maxMessages;
        private readonly List<Message> _messages = new();

        public IReadOnlyList<Message> Messages => _messages;

        public ConversationHistory(int maxMessages)
        {
            _maxMessages = maxMessages;
        }

        /// <summary>Adds a message and trims the oldest entries when over the limit.</summary>
        public void Add(string role, string content)
        {
            _messages.Add(new Message { role = role, content = content });

            while (_messages.Count > _maxMessages)
                _messages.RemoveAt(0);
        }

        /// <summary>Clears all stored messages.</summary>
        public void Clear() => _messages.Clear();

        [Serializable]
        public class Message
        {
            public string role;
            public string content;
        }
    }
}
