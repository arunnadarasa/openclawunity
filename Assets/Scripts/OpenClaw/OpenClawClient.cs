using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace OpenClaw
{
    /// <summary>
    /// Sends chat messages to the OpenClaw Gateway and returns the assistant reply.
    /// </summary>
    public class OpenClawClient
    {
        private readonly OpenClawConfig _config;

        public OpenClawClient(OpenClawConfig config)
        {
            _config = config;
        }

        /// <summary>
        /// Posts a chat completion request to the OpenClaw Gateway.
        /// Invokes onSuccess with the reply text, or onError with the failure reason.
        /// </summary>
        public IEnumerator SendMessage(
            ConversationHistory history,
            Action<string> onSuccess,
            Action<string> onError)
        {
            ChatRequest requestBody = new ChatRequest
            {
                model = _config.agentModel,
                messages = new List<ConversationHistory.Message>(history.Messages),
                stream = false
            };

            string json = JsonUtility.ToJson(requestBody);
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

            using UnityWebRequest request = new UnityWebRequest(_config.ChatCompletionsEndpoint, "POST");
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = _config.timeoutSeconds;

            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Accept", "application/json");

            if (!string.IsNullOrEmpty(_config.bearerToken))
                request.SetRequestHeader("Authorization", $"Bearer {_config.bearerToken}");

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke($"[{request.responseCode}] {request.error}");
                yield break;
            }

            ChatResponse response = JsonUtility.FromJson<ChatResponse>(request.downloadHandler.text);
            string reply = response?.choices != null && response.choices.Length > 0
                ? response.choices[0]?.message?.content ?? "(empty response)"
                : "(empty response)";

            onSuccess?.Invoke(reply.Trim());
        }

        // ── Serialisation models ─────────────────────────────────────────────

        [Serializable]
        private class ChatRequest
        {
            public string model;
            public List<ConversationHistory.Message> messages;
            public bool stream;
        }

        [Serializable]
        private class ChatResponse
        {
            public Choice[] choices;

            [Serializable]
            public class Choice
            {
                public ConversationHistory.Message message;
            }
        }
    }
}
