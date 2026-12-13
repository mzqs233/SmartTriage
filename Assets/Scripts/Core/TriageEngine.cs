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
    }

    /// <summary>
    /// Clinical rule + keyword scoring engine mapping anatomy, symptoms, severity and duration to hospital departments.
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
            new() { keyword = "静脉曲张", department = "血管外科", weight = 18, isRedFlag = false }
        };

        public static TriageResult Evaluate(
            AnatomicalPartInfo part,
            IReadOnlyList<SymptomOption> selectedSymptoms,
            string customNotes,
            int severityLevel, // 0=轻度, 1=中度, 2=剧烈/重度
            string durationLabel)
        {
            var scores = new Dictionary<string, int>();
            bool hasRedFlag = false;
            var matchedReasons = new List<string>();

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
                matchedReasons.Add($"解剖定位：{part.displayName}");
            }

            if (selectedSymptoms != null && selectedSymptoms.Count > 0)
            {
                foreach (var s in selectedSymptoms)
                {
                    AddScore(s.primaryDepartment, s.weight);
                    AddScore(s.secondaryDepartment, MathfMax(4, s.weight / 2));
                    if (s.isRedFlag) hasRedFlag = true;
                }
                matchedReasons.Add($"已选症状：{string.Join("、", selectedSymptoms.Select(s => s.label))}");
            }

            if (!string.IsNullOrWhiteSpace(customNotes))
            {
                string text = customNotes.Trim();
                matchedReasons.Add($"主诉描述：“{text}”");

                // Match against selected part's symptom keywords first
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

                // Match against global clinical rules
                foreach (var rule in GlobalKeywordRules)
                {
                    if (text.Contains(rule.keyword, StringComparison.OrdinalIgnoreCase))
                    {
                        AddScore(rule.department, rule.weight);
                        if (rule.isRedFlag) hasRedFlag = true;
                    }
                }
            }

            if (severityLevel >= 2)
            {
                matchedReasons.Add("疼痛/不适程度：剧烈");
            }
            if (!string.IsNullOrEmpty(durationLabel))
            {
                matchedReasons.Add($"持续时间：{durationLabel}");
            }

            var ranked = scores
                .OrderByDescending(kv => kv.Value)
                .Select(kv => kv.Key)
                .ToList();

            if (ranked.Count == 0)
            {
                ranked.Add(part != null ? part.defaultDepartment : "全科医学科 / 导医台");
            }

            TriageUrgency urgency;
            string urgencyLabel;
            if (hasRedFlag || (severityLevel >= 2 && durationLabel == "刚出现/急性"))
            {
                urgency = TriageUrgency.Emergency;
                urgencyLabel = "高危预警 · 建议优先急诊评估";
                if (!ranked[0].Contains("急诊"))
                {
                    // Ensure emergency notice is visible alongside specialist
                    ranked.Insert(0, $"急诊科（或{ranked[0]}急诊）");
                }
            }
            else if (severityLevel >= 1)
            {
                urgency = TriageUrgency.Prompt;
                urgencyLabel = "中度不适 · 建议近期尽快门诊就诊";
            }
            else
            {
                urgency = TriageUrgency.Routine;
                urgencyLabel = "常规门诊 · 可按预约时段挂号";
            }

            var sb = new StringBuilder();
            sb.Append(string.Join("；", matchedReasons));
            sb.Append("。");
            if (urgency == TriageUrgency.Emergency)
            {
                sb.Append("\n检测到潜在急性或高危症状信号，若伴随胸痛出汗、呼吸窘迫、意识异常或持续剧痛，请立即前往医院急诊科或拨打 120。");
            }

            return new TriageResult
            {
                primaryDepartment = ranked[0],
                secondaryDepartments = ranked.Skip(1).Distinct().Take(2).ToList(),
                urgency = urgency,
                urgencyLabel = urgencyLabel,
                reasoning = sb.ToString(),
                prepAdvice = part != null && !string.IsNullOrEmpty(part.prepAdvice)
                    ? part.prepAdvice
                    : "就诊时请携带身份证/医保卡及既往检查报告、正在服用的药物清单。",
                isEmergency = urgency == TriageUrgency.Emergency
            };
        }

        private static int MathfMax(int a, int b) => a > b ? a : b;
    }
}
