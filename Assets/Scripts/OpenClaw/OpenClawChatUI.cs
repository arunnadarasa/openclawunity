using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OpenClaw
{
    /// <summary>
    /// Drives the chat panel UI: renders message bubbles, handles user input,
    /// and coordinates requests through OpenClawClient.
    /// </summary>
    public class OpenClawChatUI : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private OpenClawConfig _config;

        [Header("UI References")]
        [SerializeField] private ScrollRect _scrollRect;
        [SerializeField] private Transform _messageContainer;
        [SerializeField] private TMP_InputField _inputField;
        [SerializeField] private Button _sendButton;
        [SerializeField] private Button _clearButton;

        [Header("Message Prefabs")]
        [SerializeField] private GameObject _userBubblePrefab;
        [SerializeField] private GameObject _assistantBubblePrefab;
        [SerializeField] private GameObject _statusLabelPrefab;

        private OpenClawClient _client;
        private ConversationHistory _history;
        private bool _isWaiting;

        private const string RoleUser = "user";
        private const string RoleAssistant = "assistant";

        private void Awake()
        {
            _client = new OpenClawClient(_config);
            _history = new ConversationHistory(_config.maxContextMessages);
        }

        private void Start()
        {
            _sendButton.onClick.AddListener(OnSendClicked);
            _clearButton.onClick.AddListener(OnClearClicked);
            _inputField.onSubmit.AddListener(_ => OnSendClicked());
            _inputField.ActivateInputField();

            AppendStatus($"Connected to {_config.gatewayBaseUrl}  |  Agent: {_config.agentModel}");
        }

        private void OnSendClicked()
        {
            if (_isWaiting) return;

            string userText = _inputField.text.Trim();
            if (string.IsNullOrEmpty(userText)) return;

            _inputField.text = string.Empty;
            _inputField.ActivateInputField();

            AppendBubble(RoleUser, userText);
            _history.Add(RoleUser, userText);

            StartCoroutine(RequestRoutine());
        }

        private IEnumerator RequestRoutine()
        {
            _isWaiting = true;
            _sendButton.interactable = false;

            GameObject thinkingLabel = AppendStatus("Thinking\u2026");

            string reply = null;
            string error = null;

            yield return _client.SendMessage(
                _history,
                onSuccess: r => reply = r,
                onError:   e => error = e);

            Destroy(thinkingLabel);

            if (error != null)
            {
                AppendStatus($"Error: {error}");
            }
            else
            {
                AppendBubble(RoleAssistant, reply);
                _history.Add(RoleAssistant, reply);
            }

            _isWaiting = false;
            _sendButton.interactable = true;
            _inputField.ActivateInputField();
        }

        private void OnClearClicked()
        {
            _history.Clear();

            foreach (Transform child in _messageContainer)
                Destroy(child.gameObject);

            AppendStatus("Conversation cleared.");
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private void AppendBubble(string role, string text)
        {
            GameObject prefab = role == RoleUser ? _userBubblePrefab : _assistantBubblePrefab;
            GameObject bubble = Instantiate(prefab, _messageContainer);
            bubble.GetComponentInChildren<TMP_Text>().text = text;
            StartCoroutine(ScrollNextFrame());
        }

        private GameObject AppendStatus(string text)
        {
            GameObject label = Instantiate(_statusLabelPrefab, _messageContainer);
            label.GetComponentInChildren<TMP_Text>().text = text;
            StartCoroutine(ScrollNextFrame());
            return label;
        }

        private IEnumerator ScrollNextFrame()
        {
            yield return null;
            _scrollRect.normalizedPosition = new Vector2(0f, 0f);
        }
    }
}
