using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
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
        public string systemPrompt =
            "你是 SmartTriage 智能医疗导诊助手。请根据患者提供的身体部位、精细解剖位置和症状描述，用温和、清晰、有条理的中文给出分诊建议：\n" +
            "1. 建议优先挂号的医院科室及原因；\n" +
            "2. 需重点警惕的危险信号（如出现则立即急诊或拨打120）；\n" +
            "3. 就诊前准备与挂号后可能需要配合的常规检查提示。\n" +
            "注意：你的建议仅作导诊分流参考，不能替代执业医师的面对面诊断。";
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

    /// <summary>
    /// Reasoning models (e.g. deepseek-reasoner) do not support sampling parameters like temperature.
    /// </summary>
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
    /// OpenAI / DeepSeek Chat Completions API client with local persistence & offline fallback.
    /// Matches https://api-docs.deepseek.com/zh-cn/api/create-chat-completion/
    /// </summary>
    public class CustomAIClient : MonoBehaviour
    {
        private const string PrefsKey = "SmartTriage_AIConfig_v1";

        public AIConfig Config { get; private set; } = new AIConfig();
        public bool IsRequestInFlight { get; private set; }

        private readonly List<ChatRequestMessageDto> _history = new List<ChatRequestMessageDto>();

        private void Awake()
        {
            LoadConfig();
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

        public void ApplyDeepSeekPreset()
        {
            Config.endpointUrl = "https://api.deepseek.com/chat/completions";
            if (string.IsNullOrWhiteSpace(Config.modelName) || Config.modelName.StartsWith("gpt"))
                Config.modelName = "deepseek-chat";
            SaveConfig(Config);
        }

        public void ClearHistory()
        {
            _history.Clear();
        }

        public static string NormalizeEndpoint(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return "https://api.deepseek.com/chat/completions";

            url = url.Trim().TrimEnd('/');
            if (url.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
                return url;

            if (url.EndsWith("/v1", StringComparison.OrdinalIgnoreCase))
                return url + "/chat/completions";

            // Official DeepSeek docs use https://api.deepseek.com/chat/completions (without mandatory /v1)
            if (url.Contains("api.deepseek.com", StringComparison.OrdinalIgnoreCase))
                return url + "/chat/completions";

            return url + "/v1/chat/completions";
        }

        public bool HasValidApiKey()
        {
            return !string.IsNullOrWhiteSpace(Config.apiKey);
        }

        public void SendUserMessage(
            string userMessage,
            string clinicalContextSummary,
            Action<bool, string> onCompleted)
        {
            if (IsRequestInFlight)
            {
                onCompleted?.Invoke(false, "上一条问诊请求仍在处理中，请稍候...");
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
                onCompleted?.Invoke(false, "当前有请求正在进行中。");
                return;
            }
            if (!HasValidApiKey() && !IsLocalEndpoint(Config.endpointUrl))
            {
                onCompleted?.Invoke(false, "请先填写 API Key（本地 Ollama 接口可留空）。");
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
                new ChatRequestMessageDto { role = "user", content = "请回复：连接成功" }
            };

            string bodyJson = SerializeRequestJson(model, messages, 0.2f, 512);
            yield return ExecuteHttp(bodyJson, (ok, reply, elapsedMs) =>
            {
                IsRequestInFlight = false;
                if (ok)
                    onCompleted?.Invoke(true, $"连接成功（{elapsedMs} ms）：{reply}");
                else
                    onCompleted?.Invoke(false, $"连接失败：{reply}");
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
            sysSb.Append(string.IsNullOrWhiteSpace(Config.systemPrompt)
                ? "你是专业的医疗导诊AI助手，请用简洁清晰中文给出科室推荐与就医注意。"
                : Config.systemPrompt.Trim());

            if (!string.IsNullOrWhiteSpace(clinicalContextSummary))
            {
                sysSb.Append("\n\n【当前患者在3D人体模型上选择的导诊上下文】\n");
                sysSb.Append(clinicalContextSummary);
            }

            messages.Add(new ChatRequestMessageDto { role = "system", content = sysSb.ToString() });

            int startIdx = Mathf.Max(0, _history.Count - 16);
            for (int i = startIdx; i < _history.Count; i++)
            {
                messages.Add(_history[i]);
            }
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
            // deepseek-reasoner does not support sampling params (temperature, top_p, etc.)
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
            {
                req.SetRequestHeader("Authorization", "Bearer " + Config.apiKey.Trim());
            }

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
                callback?.Invoke(false, $"网络或接口异常 ({errDetail})", sw.ElapsedMilliseconds);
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
                    callback?.Invoke(true, string.IsNullOrWhiteSpace(content) ? "（模型返回了空回复）" : content.Trim(), sw.ElapsedMilliseconds);
                    yield break;
                }

                callback?.Invoke(false, "未能解析模型返回数据：" + rawResp, sw.ElapsedMilliseconds);
            }
            catch (Exception ex)
            {
                callback?.Invoke(false, "解析响应失败：" + ex.Message, sw.ElapsedMilliseconds);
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
            var sb = new StringBuilder();
            sb.AppendLine("【离线预问诊提示】（当前尚未填写外部大模型 API Key，可随时点击右上角【API设置】接入 DeepSeek 等兼容接口）");
            if (!string.IsNullOrWhiteSpace(contextSummary))
            {
                sb.AppendLine();
                sb.AppendLine("当前关联位置与信息：");
                sb.AppendLine(contextSummary);
            }

            string combined = (userMsg + " " + contextSummary);
            var localEval = Core.TriageEngine.Evaluate(null, null, combined, 1, "待确认");
            sb.AppendLine();
            sb.AppendLine($"• 建议优先挂号科室：{localEval.primaryDepartment}");
            if (localEval.secondaryDepartments.Count > 0)
                sb.AppendLine($"• 备选关联科室：{string.Join("、", localEval.secondaryDepartments)}");
            sb.AppendLine($"• 紧迫度评估：{localEval.urgencyLabel}");
            sb.AppendLine("• 通用建议：如疼痛剧烈、突发呼吸困难、意识改变或高热不退，请直接前往医院急诊科就诊。");
            return sb.ToString();
        }
    }
}
