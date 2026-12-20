using System;
using System.Collections.Generic;
using System.Linq;

namespace SmartTriage.Core
{
    public enum AppLanguage
    {
        ZhCN,
        EnUS
    }

    public enum BodyGender
    {
        Male,
        Female
    }

    /// <summary>
    /// Lightweight runtime bilingual localization (Chinese / English) and department name translator.
    /// </summary>
    public static class AppLocalization
    {
        public static AppLanguage Current { get; private set; } = AppLanguage.ZhCN;
        public static bool IsEnglish => Current == AppLanguage.EnUS;
        public static event Action<AppLanguage> OnLanguageChanged;

        public static void SetLanguage(AppLanguage lang)
        {
            if (Current == lang) return;
            Current = lang;
            OnLanguageChanged?.Invoke(Current);
        }

        public static string T(string zh, string en) => Current == AppLanguage.EnUS ? en : zh;

        private static readonly Dictionary<string, string> DeptEnMap = new Dictionary<string, string>
        {
            { "急诊科（胸痛中心）", "Emergency (Chest Pain Center)" },
            { "急诊科（卒中中心）", "Emergency (Stroke Center)" },
            { "急诊科（胸痛/卒中中心）", "Emergency (Chest Pain / Stroke)" },
            { "急诊科（妇产急诊）", "Emergency (OB/GYN)" },
            { "急诊内科", "Internal Medicine ER" },
            { "急诊外科", "Surgical ER" },
            { "急诊骨科", "Orthopedic ER" },
            { "眼科急诊", "Ophthalmology ER" },
            { "急诊科", "Emergency Dept." },
            { "心血管内科", "Cardiology" },
            { "高血压门诊", "Hypertension Clinic" },
            { "心脏外科", "Cardiac Surgery" },
            { "心外科", "Cardiac Surgery" },
            { "胸外科", "Thoracic Surgery" },
            { "呼吸与危重症医学科", "Pulmonology" },
            { "呼吸内科", "Pulmonology" },
            { "发热门诊", "Fever Clinic" },
            { "感染科（肝病门诊）", "Infectious Disease (Hepatology)" },
            { "感染科", "Infectious Disease" },
            { "消化内科", "Gastroenterology" },
            { "肠道门诊", "GI / Enteric Clinic" },
            { "肝胆外科", "Hepatobiliary Surgery" },
            { "普通外科（胃肠/疝外科）", "General Surgery (GI / Hernia)" },
            { "普通外科（疝外科）", "General Surgery (Hernia)" },
            { "普通外科", "General Surgery" },
            { "普外科", "General Surgery" },
            { "胃肠外科", "GI Surgery" },
            { "乳腺外科", "Breast Surgery" },
            { "肛肠科", "Proctology" },
            { "神经内科", "Neurology" },
            { "神经外科", "Neurosurgery" },
            { "肾内科", "Nephrology" },
            { "泌尿外科", "Urology" },
            { "内分泌科", "Endocrinology" },
            { "风湿免疫科", "Rheumatology" },
            { "骨科（脊柱外科）", "Orthopedics (Spine)" },
            { "脊柱外科（骨科）", "Spine Surgery (Ortho)" },
            { "脊柱外科", "Spine Surgery" },
            { "骨科（创伤骨科）", "Orthopedics (Trauma)" },
            { "创伤骨科", "Trauma Orthopedics" },
            { "关节外科（骨科）", "Joint Surgery (Ortho)" },
            { "关节外科", "Joint Surgery" },
            { "运动医学科", "Sports Medicine" },
            { "手外科", "Hand Surgery" },
            { "足踝外科", "Foot & Ankle Surgery" },
            { "骨科", "Orthopedics" },
            { "康复医学科", "Rehabilitation" },
            { "疼痛科", "Pain Clinic" },
            { "血管外科", "Vascular Surgery" },
            { "眼科", "Ophthalmology" },
            { "耳鼻咽喉头颈外科", "ENT / Head & Neck" },
            { "耳鼻咽喉科", "ENT" },
            { "头颈外科", "Head & Neck Surgery" },
            { "甲状腺外科", "Thyroid Surgery" },
            { "口腔颌面外科", "Oral & Maxillofacial" },
            { "口腔科", "Dentistry" },
            { "皮肤科", "Dermatology" },
            { "变态反应科", "Allergy & Immunology" },
            { "整形美容外科", "Plastic Surgery" },
            { "妇科", "Gynecology" },
            { "男科", "Urology / Andrology" },
            { "精神心理科", "Psychiatry" },
            { "血液内科", "Hematology" },
            { "全科医学科", "General Medicine" },
            { "导医台", "Triage Desk" },
            { "全科医学科 / 导医台", "General Medicine / Triage" }
        };

        public static string TranslateDepartment(string zhDept)
        {
            if (string.IsNullOrWhiteSpace(zhDept)) return zhDept;
            if (!IsEnglish) return zhDept;

            string trimmed = zhDept.Trim();
            if (DeptEnMap.TryGetValue(trimmed, out string exact))
                return exact;

            // Pattern: "急诊科（或XXX急诊）"
            if (trimmed.StartsWith("急诊科（或") && trimmed.EndsWith("急诊）"))
            {
                string inner = trimmed.Substring(5, trimmed.Length - 8);
                return $"ER (or {TranslateDepartment(inner)} ER)";
            }

            // Split compound "A / B"
            if (trimmed.Contains(" / "))
            {
                var parts = trimmed.Split(new[] { " / " }, StringSplitOptions.RemoveEmptyEntries);
                return string.Join(" / ", parts.Select(TranslateDepartment));
            }
            if (trimmed.Contains("/"))
            {
                var parts = trimmed.Split(new[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
                return string.Join(" / ", parts.Select(p => TranslateDepartment(p.Trim())));
            }

            return trimmed;
        }
    }
}
