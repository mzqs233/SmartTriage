using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SmartTriage.Data;

namespace SmartTriage.Core
{
    public enum TriageUrgency
    {
        Routine,
        Prompt,
        Emergency
    }

    [Serializable]
    public class TriageResult
    {
        public string primaryDepartment;
        public List<string> secondaryDepartments = new List<string>();
        public TriageUrgency urgency;
        public string urgencyLabel;
        public string reasoning;
        public string prepAdvice;
        public bool isEmergency;

        // Retained inputs so switching ZH/EN dynamically reformats the concise report
        [NonSerialized] public AnatomicalPartInfo sourcePart;
        [NonSerialized] public List<SymptomOption> sourceSymptoms;
        [NonSerialized] public string sourceCustomNotes;
        [NonSerialized] public int sourceSeverityLevel;
        [NonSerialized] public int sourceDurationIndex;

        public string LocalizedPrimaryDepartment => AppLocalization.TranslateDepartment(primaryDepartment);

        public List<string> GetLocalizedSecondaryDepartments()
        {
            return secondaryDepartments.Select(AppLocalization.TranslateDepartment).ToList();
        }
    }

    /// <summary>
    /// Clinical rule + bilingual keyword scoring engine producing crisp, scannable triage guidance.
    /// </summary>
    public static class TriageEngine
    {
        private struct KeywordRule
        {
            public string keyword;
            public string department;
            public int weight;
            public bool isRedFlag;
        }

        private static readonly KeywordRule[] GlobalKeywordRules =
        {
            // Chinese clinical rules
            new() { keyword = "胸痛", department = "急诊科（胸痛中心）", weight = 26, isRedFlag = true },
            new() { keyword = "压榨", department = "急诊科（胸痛中心）", weight = 30, isRedFlag = true },
            new() { keyword = "呼吸困难", department = "急诊科", weight = 26, isRedFlag = true },
            new() { keyword = "咯血", department = "急诊科", weight = 25, isRedFlag = true },
            new() { keyword = "呕血", department = "急诊内科", weight = 28, isRedFlag = true },
            new() { keyword = "黑便", department = "消化内科", weight = 22, isRedFlag = true },
            new() { keyword = "晕厥", department = "急诊科", weight = 26, isRedFlag = true },
            new() { keyword = "昏迷", department = "急诊科", weight = 32, isRedFlag = true },
            new() { keyword = "偏瘫", department = "急诊科（卒中中心）", weight = 30, isRedFlag = true },
            new() { keyword = "言语不清", department = "急诊科（卒中中心）", weight = 28, isRedFlag = true },
            new() { keyword = "口角歪斜", department = "急诊科（卒中中心）", weight = 28, isRedFlag = true },
            new() { keyword = "心慌", department = "心血管内科", weight = 16, isRedFlag = false },
            new() { keyword = "心悸", department = "心血管内科", weight = 16, isRedFlag = false },
            new() { keyword = "胸闷", department = "心血管内科", weight = 15, isRedFlag = false },
            new() { keyword = "咳嗽", department = "呼吸与危重症医学科", weight = 15, isRedFlag = false },
            new() { keyword = "咳痰", department = "呼吸与危重症医学科", weight = 15, isRedFlag = false },
            new() { keyword = "哮喘", department = "呼吸与危重症医学科", weight = 17, isRedFlag = false },
            new() { keyword = "发烧", department = "发热门诊 / 感染科", weight = 14, isRedFlag = false },
            new() { keyword = "发热", department = "发热门诊 / 感染科", weight = 14, isRedFlag = false },
            new() { keyword = "头痛", department = "神经内科", weight = 15, isRedFlag = false },
            new() { keyword = "头晕", department = "神经内科", weight = 14, isRedFlag = false },
            new() { keyword = "胃痛", department = "消化内科", weight = 16, isRedFlag = false },
            new() { keyword = "反酸", department = "消化内科", weight = 15, isRedFlag = false },
            new() { keyword = "腹泻", department = "消化内科", weight = 16, isRedFlag = false },
            new() { keyword = "黄疸", department = "肝胆外科", weight = 19, isRedFlag = true },
            new() { keyword = "右下腹", department = "急诊外科", weight = 20, isRedFlag = true },
            new() { keyword = "血尿", department = "泌尿外科", weight = 18, isRedFlag = false },
            new() { keyword = "尿痛", department = "泌尿外科", weight = 16, isRedFlag = false },
            new() { keyword = "尿频", department = "泌尿外科", weight = 15, isRedFlag = false },
            new() { keyword = "前列腺", department = "泌尿外科", weight = 18, isRedFlag = false },
            new() { keyword = "水肿", department = "肾内科", weight = 16, isRedFlag = false },
            new() { keyword = "皮疹", department = "皮肤科", weight = 16, isRedFlag = false },
            new() { keyword = "瘙痒", department = "皮肤科", weight = 15, isRedFlag = false },
            new() { keyword = "骨折", department = "创伤骨科 / 急诊外科", weight = 24, isRedFlag = true },
            new() { keyword = "扭伤", department = "运动医学科 / 骨科", weight = 15, isRedFlag = false },
            new() { keyword = "腰痛", department = "脊柱外科", weight = 15, isRedFlag = false },
            new() { keyword = "痛风", department = "风湿免疫科", weight = 18, isRedFlag = false },
            new() { keyword = "牙痛", department = "口腔科", weight = 17, isRedFlag = false },
            new() { keyword = "耳鸣", department = "耳鼻咽喉科", weight = 16, isRedFlag = false },
            new() { keyword = "鼻塞", department = "耳鼻咽喉科", weight = 15, isRedFlag = false },
            new() { keyword = "视力", department = "眼科", weight = 16, isRedFlag = false },
            new() { keyword = "眼痛", department = "眼科", weight = 17, isRedFlag = false },
            new() { keyword = "月经", department = "妇科", weight = 17, isRedFlag = false },
            new() { keyword = "静脉曲张", department = "血管外科", weight = 18, isRedFlag = false },

            // English clinical rules
            new() { keyword = "chest pain", department = "急诊科（胸痛中心）", weight = 26, isRedFlag = true },
            new() { keyword = "shortness of breath", department = "急诊科", weight = 26, isRedFlag = true },
            new() { keyword = "stroke", department = "急诊科（卒中中心）", weight = 30, isRedFlag = true },
            new() { keyword = "faint", department = "急诊科", weight = 24, isRedFlag = true },
            new() { keyword = "palpitation", department = "心血管内科", weight = 16, isRedFlag = false },
            new() { keyword = "cough", department = "呼吸与危重症医学科", weight = 15, isRedFlag = false },
            new() { keyword = "fever", department = "发热门诊 / 感染科", weight = 14, isRedFlag = false },
            new() { keyword = "headache", department = "神经内科", weight = 15, isRedFlag = false },
            new() { keyword = "dizz", department = "神经内科", weight = 14, isRedFlag = false },
            new() { keyword = "nausea", department = "消化内科", weight = 14, isRedFlag = false },
            new() { keyword = "diarrhea", department = "消化内科", weight = 16, isRedFlag = false },
            new() { keyword = "stomach", department = "消化内科", weight = 16, isRedFlag = false },
            new() { keyword = "jaundice", department = "肝胆外科", weight = 19, isRedFlag = true },
            new() { keyword = "appendix", department = "急诊外科", weight = 20, isRedFlag = true },
            new() { keyword = "prostate", department = "泌尿外科", weight = 18, isRedFlag = false },
            new() { keyword = "rash", department = "皮肤科", weight = 16, isRedFlag = false },
            new() { keyword = "fracture", department = "创伤骨科 / 急诊外科", weight = 24, isRedFlag = true },
            new() { keyword = "sprain", department = "运动医学科 / 骨科", weight = 15, isRedFlag = false },
            new() { keyword = "back pain", department = "脊柱外科", weight = 15, isRedFlag = false },
            new() { keyword = "gout", department = "风湿免疫科", weight = 18, isRedFlag = false },
            new() { keyword = "toothache", department = "口腔科", weight = 17, isRedFlag = false },
            new() { keyword = "tinnitus", department = "耳鼻咽喉科", weight = 16, isRedFlag = false },
            new() { keyword = "blurry", department = "眼科", weight = 16, isRedFlag = false },
            new() { keyword = "menstrual", department = "妇科", weight = 17, isRedFlag = false }
        };

        public static readonly string[] SeverityLabelsZh = { "轻度", "中度", "剧烈" };
        public static readonly string[] SeverityLabelsEn = { "Mild", "Moderate", "Severe" };
        public static readonly string[] DurationLabelsZh = { "急性/刚出现", "1~3天", "1周以上", "长期反复" };
        public static readonly string[] DurationLabelsEn = { "Today", "1–3 Days", "> 1 Week", "Chronic" };

        public static TriageResult Evaluate(
            AnatomicalPartInfo part,
            IReadOnlyList<SymptomOption> selectedSymptoms,
            string customNotes,
            int severityLevel,
            int durationIndex)
        {
            var scores = new Dictionary<string, int>();
            bool hasRedFlag = false;

            void AddScore(string dept, int pts)
            {
                if (string.IsNullOrWhiteSpace(dept)) return;
                scores[dept] = scores.TryGetValue(dept, out int cur) ? cur + pts : pts;
            }

            if (part != null)
            {
                AddScore(part.defaultDepartment, 12);
                if (!string.IsNullOrEmpty(part.secondaryDepartment))
                    AddScore(part.secondaryDepartment, 6);
            }

            if (selectedSymptoms != null && selectedSymptoms.Count > 0)
            {
                foreach (var s in selectedSymptoms)
                {
                    AddScore(s.primaryDepartment, s.weight);
                    AddScore(s.secondaryDepartment, Math.Max(4, s.weight / 2));
                    if (s.isRedFlag) hasRedFlag = true;
                }
            }

            if (!string.IsNullOrWhiteSpace(customNotes))
            {
                string text = customNotes.Trim();
                if (part != null)
                {
                    foreach (var s in part.symptoms)
                    {
                        if (s.keywords == null) continue;
                        foreach (var kw in s.keywords)
                        {
                            if (!string.IsNullOrEmpty(kw) && text.Contains(kw, StringComparison.OrdinalIgnoreCase))
                            {
                                AddScore(s.primaryDepartment, s.weight + 4);
                                AddScore(s.secondaryDepartment, s.weight / 2);
                                if (s.isRedFlag) hasRedFlag = true;
                            }
                        }
                    }
                }

                foreach (var rule in GlobalKeywordRules)
                {
                    if (text.Contains(rule.keyword, StringComparison.OrdinalIgnoreCase))
                    {
                        AddScore(rule.department, rule.weight);
                        if (rule.isRedFlag) hasRedFlag = true;
                    }
                }
            }

            var ranked = scores
                .OrderByDescending(kv => kv.Value)
                .Select(kv => kv.Key)
                .ToList();

            if (ranked.Count == 0)
                ranked.Add(part != null ? part.defaultDepartment : "全科医学科 / 导医台");

            TriageUrgency urgency;
            if (hasRedFlag || (severityLevel >= 2 && durationIndex == 0))
            {
                urgency = TriageUrgency.Emergency;
                if (!ranked[0].Contains("急诊"))
                    ranked.Insert(0, $"急诊科（或{ranked[0]}急诊）");
            }
            else if (severityLevel >= 1)
            {
                urgency = TriageUrgency.Prompt;
            }
            else
            {
                urgency = TriageUrgency.Routine;
            }

            var res = new TriageResult
            {
                primaryDepartment = ranked[0],
                secondaryDepartments = ranked.Skip(1).Distinct().Take(2).ToList(),
                urgency = urgency,
                isEmergency = urgency == TriageUrgency.Emergency,
                sourcePart = part,
                sourceSymptoms = selectedSymptoms != null ? new List<SymptomOption>(selectedSymptoms) : new List<SymptomOption>(),
                sourceCustomNotes = customNotes?.Trim() ?? "",
                sourceSeverityLevel = Math.Clamp(severityLevel, 0, 2),
                sourceDurationIndex = Math.Clamp(durationIndex, 0, 3)
            };

            RefreshLocalizedText(res);
            return res;
        }

        public static void RefreshLocalizedText(TriageResult res)
        {
            if (res == null) return;
            bool en = AppLocalization.IsEnglish;

            res.urgencyLabel = res.urgency switch
            {
                TriageUrgency.Emergency => en ? "Urgent · Go to ER Now" : "急诊优先 · 立即就医",
                TriageUrgency.Prompt => en ? "Prompt · Clinic Visit Soon" : "建议尽快门诊（1~2天内）",
                _ => en ? "Routine · Book Outpatient" : "常规门诊 · 预约就诊"
            };

            var sb = new StringBuilder();
            if (res.sourcePart != null)
                sb.AppendLine(en ? $"• Area: {res.sourcePart.LocalizedName}" : $"• 定位：{res.sourcePart.LocalizedName}");

            if (res.sourceSymptoms != null && res.sourceSymptoms.Count > 0)
            {
                string sep = en ? ", " : "、";
                string symList = string.Join(sep, res.sourceSymptoms.Select(s => s.LocalizedLabel));
                sb.AppendLine(en ? $"• Symptoms: {symList}" : $"• 症状：{symList}");
            }

            if (!string.IsNullOrWhiteSpace(res.sourceCustomNotes))
                sb.AppendLine(en ? $"• Notes: {res.sourceCustomNotes}" : $"• 自述：{res.sourceCustomNotes}");

            string sev = en ? SeverityLabelsEn[res.sourceSeverityLevel] : SeverityLabelsZh[res.sourceSeverityLevel];
            string dur = en ? DurationLabelsEn[res.sourceDurationIndex] : DurationLabelsZh[res.sourceDurationIndex];
            sb.Append(en ? $"• Level: {sev} · {dur}" : $"• 程度：{sev} · {dur}");

            if (res.isEmergency)
            {
                sb.AppendLine();
                sb.Append(en
                    ? "• Alert: Red-flag detected — seek immediate ER care."
                    : "• 警示：存在急症信号，请立即急诊或拨打 120。");
            }

            res.reasoning = sb.ToString();
            res.prepAdvice = res.sourcePart != null && !string.IsNullOrEmpty(res.sourcePart.prepAdvice)
                ? res.sourcePart.LocalizedPrepAdvice
                : (en ? "Bring ID, insurance card, prior reports, and current meds." : "携带身份证/医保卡、既往报告及用药清单。");
        }
    }
}
