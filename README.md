# Clinical OpenClaw (Unity)

OpenClaw and Unity demo for the **Clinical Game Jam Grand Final**. Unity 6 chat UI that talks to a locally running OpenClaw instance (e.g. in Docker) through its OpenAI-compatible gateway HTTP API.

Repository: [github.com/arunnadarasa/openclawunity](https://github.com/arunnadarasa/openclawunity)

---

## Quick start: point Unity at your local gateway

1. Open the project in **Unity 6000.0** (URP).
2. Select **`Assets/Settings/OpenClawConfig.asset`** in the Project window.
3. Set:
   - **`gatewayBaseUrl`** — e.g. `http://127.0.0.1:18889` (use your actual host port if different).
   - **`bearerToken`** — gateway token (same value as `OPENCLAW_GATEWAY_TOKEN` in your Docker `.env`). Do **not** commit real tokens; override locally or at runtime.

The client calls **`POST {gatewayBaseUrl}/v1/chat/completions`**. Confirmed port for this demo is **18889** unless you change your compose mapping.

---

## Docker + Unity: enable chat completions and connect

### 1. Turn on the gateway HTTP “chat completions” API

Unity uses **`POST /v1/chat/completions`**. That route is **off by default** until enabled in config.

Inside the running gateway container, set (updates mounted config such as **`openclaw.json`**):

- **`gateway.http.endpoints.chatCompletions.enabled`** → **`true`**

CLI equivalent:

```bash
openclaw config set gateway.http.endpoints.chatCompletions.enabled true
```

Or in **`gateway.yaml`**:

```yaml
gateway:
  http:
    endpoints:
      chatCompletions:
        enabled: true
```

### 2. Restart the Docker gateway

After changing config, restart the gateway so it reloads (e.g.):

```bash
docker compose restart openclaw-gateway
```

### 3. Match Unity to the published host port

Docker maps a **host** port to the gateway (e.g. **18889** → container **18789**). Unity runs on the host, so **`OpenClawConfig.gatewayBaseUrl`** must use the **host** URL, e.g. **`http://127.0.0.1:18889`**, not an internal container-only port unless you mapped it that way.

Set **`bearerToken`** to **`OPENCLAW_GATEWAY_TOKEN`** from the same **`.env`** as Docker when the gateway uses token auth. The client sends **`Authorization: Bearer <token>`** when **`bearerToken`** is non-empty.

**Net effect:** With chat completions enabled, gateway restarted, Unity using **`http://127.0.0.1:18889`** (or your mapped port) and the correct token, requests hit **`/v1/chat/completions`** on the Dockerized gateway.

### Verify the gateway

```bash
curl http://127.0.0.1:18889/v1/models
```

A list of agents means the HTTP surface is up. **404** often means chat completions is still disabled or the service did not restart.

### `gatewayBaseUrl` by scenario

| Scenario | Example `gatewayBaseUrl` |
|----------|---------------------------|
| Unity Editor on same machine as Docker | `http://127.0.0.1:18889` |
| Docker Desktop (Mac/Windows) | `http://host.docker.internal:18889` (if that matches your setup) |
| Docker on a remote host | `http://<host-ip>:18889` |

---

## Project layout

| Item | Path |
|------|------|
| Scripts | `Assets/Scripts/OpenClaw/` |
| Prefabs | `Assets/Prefabs/OpenClaw/` |
| Config asset | `Assets/Settings/OpenClawConfig.asset` |
| Sample scene | `Assets/Scenes/SampleScene.unity` |

**Namespace:** `OpenClaw`

---

## OpenClaw gateway API (summary)

| Property | Value |
|----------|--------|
| Endpoint | `POST /v1/chat/completions` |
| Content-Type | `application/json` |
| Auth | `Authorization: Bearer <token>` (optional if gateway allows open access) |
| Spec | OpenAI-compatible |

Minimal body:

```json
{
  "model": "openclaw/default",
  "messages": [{ "role": "user", "content": "hello" }],
  "stream": false
}
```

**`model` targets the agent:**

- `openclaw` — default agent  
- `openclaw/default` — same, explicit  
- `openclaw/<agent-id>` — named agent  

Non-streaming response shape:

```json
{
  "choices": [
    { "message": { "role": "assistant", "content": "..." } }
  ]
}
```

---

## `OpenClawConfig` (ScriptableObject)

- **Script:** `Assets/Scripts/OpenClaw/OpenClawConfig.cs`  
- **Create menu:** Assets → Create → OpenClaw → Config  

| Field | Type | Default | Purpose |
|-------|------|---------|---------|
| `gatewayBaseUrl` | string | `http://127.0.0.1:18889` | Gateway base URL |
| `bearerToken` | string | `""` | Token; omit header if empty |
| `agentModel` | string | `openclaw/default` | Model / agent id for requests |
| `maxContextMessages` | int | 20 | Rolling history window |
| `timeoutSeconds` | int | 120 | `UnityWebRequest` timeout |
| `ChatCompletionsEndpoint` | (computed) | — | `{gatewayBaseUrl}/v1/chat/completions` |

---

## Code overview

- **`ConversationHistory`** — holds `messages[]`, trims to max length; roles `user` / `assistant` (and `system` via `Add` if needed).
- **`OpenClawClient`** — `UnityWebRequest` POST, JSON via `JsonUtility`, optional Bearer header, parses `choices[0].message.content`.
- **`OpenClawChatUI`** — UGUI + TMP; wired in **SampleScene** on **OpenClawCanvas / ChatPanel** (scroll, input, send, clear, bubbles, status).

Scene uses **Input System** with **`InputSystemUIInputModule`** on **EventSystem** (not legacy standalone input module).

---

## Extension ideas

- System prompt: `_history.Add("system", "You are a clinical AI assistant...");` before first user message.
- Switch agent: change `agentModel` (or add a dropdown) before send.
- Streaming: set `stream: true` and replace the download handler with SSE-aware handling; update the last bubble text as chunks arrive.
- Multiple agents/tabs: separate `ConversationHistory` + `OpenClawClient` per tab/model.

---

## Known constraints

- **`JsonUtility`**: no dictionaries / polymorphic graphs; advanced JSON may need **Newtonsoft.Json** (`com.unity.nuget.newtonsoft-json`) or hand-built JSON.
- **Streaming:** not implemented in-repo (`stream: false`).
- **Retries:** none; user resends on failure.
- **Secrets:** do not commit real **`bearerToken`** values.

---

## Troubleshooting

| Symptom | Likely cause | Fix |
|--------|----------------|-----|
| Can’t type in input | Missing / wrong **EventSystem** | Add **EventSystem** with **InputSystemUIInputModule** |
| Many `InvalidOperationException` in Console | **StandaloneInputModule** with new Input System | Use **UnityEngine.InputSystem.UI.InputSystemUIInputModule** |
| `[404] Not Found` on chat | Chat completions disabled | Enable `gateway.http.endpoints.chatCompletions.enabled` and restart gateway |
| `[0]` / timeout | Slow model vs `timeoutSeconds` | Raise **`timeoutSeconds`** on the config asset; test with `curl` timing |
| Wrong URL in UI | **`gatewayBaseUrl`** | Use host URL and port **18889** (or your mapped port) |

---

## License

This demo is intended for the Clinical Game Jam Grand Final; align with your team’s chosen license for the published repo. The [openclawunity](https://github.com/arunnadarasa/openclawunity) repository may include a separate `LICENSE` file (for example MIT).
