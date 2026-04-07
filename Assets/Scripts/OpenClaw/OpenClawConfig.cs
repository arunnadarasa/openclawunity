using UnityEngine;

namespace OpenClaw
{
    /// <summary>
    /// Holds connection settings for the local OpenClaw Docker instance.
    /// Create via Assets > Create > OpenClaw > Config.
    /// </summary>
    [CreateAssetMenu(fileName = "OpenClawConfig", menuName = "OpenClaw/Config")]
    public class OpenClawConfig : ScriptableObject
    {
        [Header("Gateway Connection")]
        [Tooltip("Base URL of your OpenClaw Docker gateway, e.g. http://localhost:18789")]
        public string gatewayBaseUrl = "http://localhost:18789";

        [Tooltip("Bearer token from gateway.auth.token. Leave empty if auth is disabled.")]
        public string bearerToken = "";

        [Header("Agent")]
        [Tooltip("'openclaw', 'openclaw/default', or 'openclaw/<agent-id>'")]
        public string agentModel = "openclaw/default";

        [Header("Behaviour")]
        [Tooltip("Max conversation messages kept in context.")]
        public int maxContextMessages = 20;

        [Tooltip("Request timeout in seconds.")]
        public int timeoutSeconds = 30;

        public string ChatCompletionsEndpoint =>
            $"{gatewayBaseUrl.TrimEnd('/')}/v1/chat/completions";
    }
}
