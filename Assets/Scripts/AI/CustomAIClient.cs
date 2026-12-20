using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using SmartTriage.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace SmartTriage.AI
{
    [Serializable]
    public class AIConfig
    {
        public string endpointUrl = "https://api.deepseek.com/chat/completions";
        public string apiKey = "";
        public string modelName = "deepseek-chat";
        public string systemPrompt = CustomAIClient.DefaultSystemPromptZh;
        public float temperature = 0.4f;
    }

    [Serializable]
    public class ChatRequestMessageDto
    {
        public string role;
        public string content;
    }

    [Serializable]
    public class ChatResponseMessageDto
    {
        public string role;
        public string content;
        public string reasoning_content;
    }

    [Serializable]
    public class ChatCompletionRequest
    {
        public string model;
        public List<ChatRequestMessageDto> messages = new List<ChatRequestMessageDto>();
        public float temperature = 0.4f;
        public int max_tokens = 2048;
        public bool stream = false;
    }

    [Serializable]
    public class ReasoningCompletionRequest
    {
        public string model;
        public List<ChatRequestMessageDto> messages = new List<ChatRequestMessageDto>();
        public int max_tokens = 2048;
        public bool stream = false;
    }

    [Serializable]
    public class ChatChoiceDto
    {
        public int index;
        public ChatResponseMessageDto message;
    }

    [Serializable]
    public class ChatErrorDto
    {
        public string message;
        public string type;
        public string code;
    }

    [Serializable]
    public class ChatCompletionResponse
    {
        public List<ChatChoiceDto> choices;
        public ChatErrorDto error;
    }

    /// <summary>
    /// OpenAI / DeepSeek Chat Completions API client with concise bilingual triage templates and offline fallback.
    /// </summary>
    public class CustomAIClient : MonoBehaviour
    {
        private const string PrefsKey = "SmartTriage_AIConfig_v1";

        public const string DefaultSystemPromptZh =
            "你是《交互式人体科普和智能导诊系统》的AI助手。请简洁直观回复（不超过180字）：\n" +
            "• 若用户询问【医学科普】：按【核心功能】【日常养护】【常见误区】3项回复；\n" +
            "• 若用户询问【症状导诊】：按【推荐科室】【急诊预警】【就诊准备】【温馨提示】4项回复。\n" +
            "提示：仅供参考，不替代医生面诊。";

        public const string DefaultSystemPromptEn =
            "You are the AI assistant for 'Interactive Anatomy & Smart Triage'. Keep replies concise (<130 words):\n" +
            "• For [Medical Science]: reply in 3 blocks: [Function] [Daily Care] [Myth vs Fact]\n" +
            "• For [Symptom Triage]: reply in 4 blocks: [Recommended Dept] [Red Flags] [Before Visit] [Note]\n" +
            "Guidance only; not a medical diagnosis.";

        public AIConfig Config { get; private set; } = new AIConfig();
        public bool IsRequestInFlight { get; private set; }

        private readonly List<ChatRequestMessageDto> _history = new List<ChatRequestMessageDto>();

        private void Awake()
        {
            LoadConfig();
        }

        public static bool IsDefaultPrompt(string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt)) return true;
            string t = prompt.Trim();
            return t == DefaultSystemPromptZh.Trim()
                   || t == DefaultSystemPromptEn.Trim()
                   || t.StartsWith("你是 SmartTriage 导诊助手")
                   || t.StartsWith("你是 SmartTriage 智能医疗导诊助手");
        }

        public string GetEffectiveSystemPrompt()
        {
            if (IsDefaultPrompt(Config.systemPrompt))
                return AppLocalization.IsEnglish ? DefaultSystemPromptEn : DefaultSystemPromptZh;
            return Config.systemPrompt.Trim();
        }

        public void LoadConfig()
        {
            string json = PlayerPrefs.GetString(PrefsKey, "");
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    var loaded = JsonUtility.FromJson<AIConfig>(json);
                    if (loaded != null) Config = loaded;
                }
                catch
                {
                    Config = new AIConfig();
                }
            }

            // Auto-upgrade legacy verbose default prompt
            if (Config.systemPrompt != null && IsDefaultPrompt(Config.systemPrompt))
            {
                Config.systemPrompt = DefaultSystemPromptZh;
            }
        }

        public void SaveConfig(AIConfig newConfig)
        {
            Config = newConfig ?? new AIConfig();
            Config.endpointUrl = NormalizeEndpoint(Config.endpointUrl);
            Config.apiKey = Config.apiKey != null ? Config.apiKey.Trim() : "";
            Config.modelName = Config.modelName != null ? Config.modelName.Trim() : "deepseek-chat";
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(Config));
            PlayerPrefs.Save();
        }

        public void ClearHistory() => _history.Clear();

        public static string NormalizeEndpoint(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return "https://api.deepseek.com/chat/completions";

            url = url.Trim().TrimEnd('/');
            if (url.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
                return url;
            if (url.EndsWith("/v1", StringComparison.OrdinalIgnoreCase))
                return url + "/chat/completions";
            if (url.Contains("api.deepseek.com", StringComparison.OrdinalIgnoreCase))
                return url + "/chat/completions";
            return url + "/v1/chat/completions";
        }

        public bool HasValidApiKey() => !string.IsNullOrWhiteSpace(Config.apiKey);

        public void SendUserMessage(
            string userMessage,
            string clinicalContextSummary,
            Action<bool, string> onCompleted)
        {
            if (IsRequestInFlight)
            {
                onCompleted?.Invoke(false, AppLocalization.T("上一条请求仍在处理中，请稍候...", "Previous request is still running..."));
                return;
            }

            if (!HasValidApiKey() && !IsLocalEndpoint(Config.endpointUrl))
            {
                string offlineReply = BuildOfflineTriageFallback(userMessage, clinicalContextSummary);
                _history.Add(new ChatRequestMessageDto { role = "user", content = userMessage });
                _history.Add(new ChatRequestMessageDto { role = "assistant", content = offlineReply });
                onCompleted?.Invoke(true, offlineReply);
                return;
            }

            StartCoroutine(SendRequestCoroutine(userMessage, clinicalContextSummary, onCompleted));
        }

        public void TestConnection(Action<bool, string> onCompleted)
        {
            if (IsRequestInFlight)
            {
                onCompleted?.Invoke(false, AppLocalization.T("当前有请求正在进行中。", "A request is currently in progress."));
                return;
            }
            if (!HasValidApiKey() && !IsLocalEndpoint(Config.endpointUrl))
            {
                onCompleted?.Invoke(false, AppLocalization.T("请先填写 API Key（本地 Ollama 可留空）。", "Enter your API Key first (optional for local Ollama)."));
                return;
            }
            StartCoroutine(TestConnectionCoroutine(onCompleted));
        }

        private IEnumerator TestConnectionCoroutine(Action<bool, string> onCompleted)
        {
            IsRequestInFlight = true;
            string model = string.IsNullOrWhiteSpace(Config.modelName) ? "deepseek-chat" : Config.modelName.Trim();
            var messages = new List<ChatRequestMessageDto>
            {
                new ChatRequestMessageDto { role = "user", content = AppLocalization.T("请回复：连接成功", "Reply: Connected") }
            };

            string bodyJson = SerializeRequestJson(model, messages, 0.2f, 512);
            yield return ExecuteHttp(bodyJson, (ok, reply, elapsedMs) =>
            {
                IsRequestInFlight = false;
                if (ok)
                    onCompleted?.Invoke(true, AppLocalization.T($"连接成功（{elapsedMs} ms）：{reply}", $"Connected ({elapsedMs} ms): {reply}"));
                else
                    onCompleted?.Invoke(false, AppLocalization.T($"连接失败：{reply}", $"Connection failed: {reply}"));
            });
        }

        private IEnumerator SendRequestCoroutine(
            string userMessage,
            string clinicalContextSummary,
            Action<bool, string> onCompleted)
        {
            IsRequestInFlight = true;

            var messages = new List<ChatRequestMessageDto>();
            var sysSb = new StringBuilder();
            sysSb.Append(GetEffectiveSystemPrompt());

            if (!string.IsNullOrWhiteSpace(clinicalContextSummary))
            {
                sysSb.Append(AppLocalization.IsEnglish
                    ? "\n\n[Selected 3D Anatomy & Symptoms]\n"
                    : "\n\n【当前选中的3D部位与症状】\n");
                sysSb.Append(clinicalContextSummary);
            }

            messages.Add(new ChatRequestMessageDto { role = "system", content = sysSb.ToString() });

            int startIdx = Mathf.Max(0, _history.Count - 16);
            for (int i = startIdx; i < _history.Count; i++)
                messages.Add(_history[i]);
            messages.Add(new ChatRequestMessageDto { role = "user", content = userMessage });

            string model = string.IsNullOrWhiteSpace(Config.modelName) ? "deepseek-chat" : Config.modelName.Trim();
            string bodyJson = SerializeRequestJson(model, messages, Mathf.Clamp(Config.temperature, 0f, 1.5f), 2048);

            yield return ExecuteHttp(bodyJson, (ok, reply, _) =>
            {
                IsRequestInFlight = false;
                if (ok)
                {
                    _history.Add(new ChatRequestMessageDto { role = "user", content = userMessage });
                    _history.Add(new ChatRequestMessageDto { role = "assistant", content = reply });
                }
                onCompleted?.Invoke(ok, reply);
            });
        }

        private static string SerializeRequestJson(
            string model,
            List<ChatRequestMessageDto> messages,
            float temperature,
            int maxTokens)
        {
            bool isReasoningModel = model.Contains("reasoner", StringComparison.OrdinalIgnoreCase);
            if (isReasoningModel)
            {
                var rPayload = new ReasoningCompletionRequest
                {
                    model = model,
                    messages = messages,
                    max_tokens = maxTokens,
                    stream = false
                };
                return JsonUtility.ToJson(rPayload);
            }

            var payload = new ChatCompletionRequest
            {
                model = model,
                messages = messages,
                temperature = temperature,
                max_tokens = maxTokens,
                stream = false
            };
            return JsonUtility.ToJson(payload);
        }

        private IEnumerator ExecuteHttp(string bodyJson, Action<bool, string, long> callback)
        {
            string url = NormalizeEndpoint(Config.endpointUrl);
            byte[] bodyRaw = Encoding.UTF8.GetBytes(bodyJson);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            using var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.timeout = 60;
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Accept", "application/json");
            if (!string.IsNullOrWhiteSpace(Config.apiKey))
                req.SetRequestHeader("Authorization", "Bearer " + Config.apiKey.Trim());

            yield return req.SendWebRequest();
            sw.Stop();

            string rawResp = req.downloadHandler != null ? req.downloadHandler.text : "";

            if (req.result != UnityWebRequest.Result.Success)
            {
                string errDetail = $"{req.responseCode} {req.error}";
                if (!string.IsNullOrEmpty(rawResp))
                {
                    try
                    {
                        var errObj = JsonUtility.FromJson<ChatCompletionResponse>(rawResp);
                        if (errObj?.error != null && !string.IsNullOrEmpty(errObj.error.message))
                            errDetail = $"{req.responseCode}: {errObj.error.message}";
                        else
                            errDetail = $"{req.responseCode}: {rawResp}";
                    }
                    catch { /* ignore parse error */ }
                }
                callback?.Invoke(false, AppLocalization.T($"接口异常 ({errDetail})", $"API error ({errDetail})"), sw.ElapsedMilliseconds);
                yield break;
            }

            try
            {
                var parsed = JsonUtility.FromJson<ChatCompletionResponse>(rawResp);
                if (parsed?.error != null && !string.IsNullOrEmpty(parsed.error.message))
                {
                    callback?.Invoke(false, parsed.error.message, sw.ElapsedMilliseconds);
                    yield break;
                }

                if (parsed?.choices != null && parsed.choices.Count > 0 && parsed.choices[0].message != null)
                {
                    string content = parsed.choices[0].message.content;
                    if (string.IsNullOrWhiteSpace(content))
                        content = parsed.choices[0].message.reasoning_content;
                    callback?.Invoke(true, string.IsNullOrWhiteSpace(content) ? AppLocalization.T("（空回复）", "(Empty response)") : content.Trim(), sw.ElapsedMilliseconds);
                    yield break;
                }

                callback?.Invoke(false, AppLocalization.T("无法解析响应：" + rawResp, "Unparseable response: " + rawResp), sw.ElapsedMilliseconds);
            }
            catch (Exception ex)
            {
                callback?.Invoke(false, AppLocalization.T("解析失败：" + ex.Message, "Parse error: " + ex.Message), sw.ElapsedMilliseconds);
            }
        }

        private static bool IsLocalEndpoint(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            return url.Contains("localhost", StringComparison.OrdinalIgnoreCase)
                || url.Contains("127.0.0.1", StringComparison.OrdinalIgnoreCase);
        }

        private static string BuildOfflineTriageFallback(string userMsg, string contextSummary)
        {
            string combined = userMsg + " " + contextSummary;
            var localEval = TriageEngine.Evaluate(null, null, combined, 1, 0);
            bool en = AppLocalization.IsEnglish;
            var sb = new StringBuilder();

            if (en)
            {
                sb.AppendLine("[Offline Preview] Add an API key in API Settings for full AI advice.");
                sb.AppendLine($"[Recommended Dept] {localEval.LocalizedPrimaryDepartment}");
                if (localEval.secondaryDepartments.Count > 0)
                    sb.AppendLine($"  Backup: {string.Join(" / ", localEval.GetLocalizedSecondaryDepartments())}");
                sb.AppendLine($"[Urgency] {localEval.urgencyLabel}");
                sb.AppendLine("[Red Flags] Seek ER immediately for severe pain, chest pressure, breathing trouble, or confusion.");
                sb.Append("[Note] Guidance only; consult a physician in person.");
            }
            else
            {
                sb.AppendLine("（离线预问诊 · 点右上角【API设置】可接入 DeepSeek）");
                sb.AppendLine($"【推荐科室】{localEval.primaryDepartment}");
                if (localEval.secondaryDepartments.Count > 0)
                    sb.AppendLine($"  备选：{string.Join(" / ", localEval.secondaryDepartments)}");
                sb.AppendLine($"【紧迫度】{localEval.urgencyLabel}");
                sb.AppendLine("【急诊预警】若剧痛、胸闷大汗、呼吸困难或意识异常，立即急诊或拨打 120。");
                sb.Append("【温馨提示】仅作分诊参考，以面诊为准。");
            }
            return sb.ToString();
        }
    }
}
