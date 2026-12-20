using System;
using System.Collections.Generic;
using SmartTriage.Core;
using UnityEngine;

namespace SmartTriage.Data
{
    public enum BodyRegionId
    {
        HeadNeck,
        Thorax,
        Abdomen,
        SpineBack,
        LeftArm,
        RightArm,
        LeftLeg,
        RightLeg
    }

    public enum AnatomyLayerType
    {
        SurfaceSkin = 0,
        Skeletal = 1,
        DeepOrgan = 2
    }

    public enum TissueVisualKind
    {
        SkinShell,
        Bone,
        Heart,
        Lung,
        Brain,
        Eye,
        ENT,
        Liver,
        Stomach,
        Intestine,
        Kidney,
        Pelvis,
        Joint
    }

    [Serializable]
    public class SymptomOption
    {
        public string label;
        public string labelEn;
        public int genderFilter; // 0 = All, 1 = Male only, 2 = Female only
        public string[] keywords;
        public string primaryDepartment;
        public string secondaryDepartment;
        public int weight = 10;
        public bool isRedFlag;

        public string LocalizedLabel => AppLocalization.IsEnglish && !string.IsNullOrEmpty(labelEn) ? labelEn : label;

        public SymptomOption(
            string label,
            string labelEn,
            string primaryDept,
            string secondaryDept = "",
            int weight = 10,
            bool isRedFlag = false,
            int genderFilter = 0,
            params string[] keywords)
        {
            this.label = label;
            this.labelEn = labelEn;
            this.primaryDepartment = primaryDept;
            this.secondaryDepartment = secondaryDept;
            this.weight = weight;
            this.isRedFlag = isRedFlag;
            this.genderFilter = genderFilter;
            this.keywords = keywords ?? Array.Empty<string>();
        }
    }

    [Serializable]
    public class AnatomicalPartInfo
    {
        public string partId;
        public string displayName;
        public string englishName;
        public BodyRegionId regionId;
        public AnatomyLayerType layer;
        public TissueVisualKind visualKind;
        public string objFileName;
        public Vector3 explodeOffset;
        public string description;
        public string descriptionEn;
        public string defaultDepartment;
        public string secondaryDepartment;
        public string prepAdvice;
        public string prepAdviceEn;
        public List<SymptomOption> symptoms = new List<SymptomOption>();

        public string LocalizedName => AppLocalization.IsEnglish && !string.IsNullOrEmpty(englishName) ? englishName : displayName;
        public string LocalizedDescription => AppLocalization.IsEnglish && !string.IsNullOrEmpty(descriptionEn) ? descriptionEn : description;
        public string LocalizedPrepAdvice => AppLocalization.IsEnglish && !string.IsNullOrEmpty(prepAdviceEn) ? prepAdviceEn : prepAdvice;
    }

    [Serializable]
    public class BodyRegionInfo
    {
        public BodyRegionId regionId;
        public string displayName;
        public string displayNameEn;
        public string subtitle;
        public string subtitleEn;
        public Vector3 focusPoint;
        public float focusDistance;
        public Vector3 focusAngles;

        public string LocalizedName => AppLocalization.IsEnglish && !string.IsNullOrEmpty(displayNameEn) ? displayNameEn : displayName;
        public string LocalizedSubtitle => AppLocalization.IsEnglish && !string.IsNullOrEmpty(subtitleEn) ? subtitleEn : subtitle;
    }

    /// <summary>
    /// Built-in bilingual clinical anatomy & triage mapping catalog with outward non-overlapping explode offsets.
    /// Coordinate convention inside Unity after OBJ import:
    ///   LeftArm / LeftLeg sit at negative X; RightArm / RightLeg sit at positive X.
    /// </summary>
    public static class AnatomyDatabase
    {
        public static readonly List<BodyRegionInfo> Regions = new List<BodyRegionInfo>
        {
            new BodyRegionInfo
            {
                regionId = BodyRegionId.HeadNeck,
                displayName = "头颈部",
                displayNameEn = "Head & Neck",
                subtitle = "颅脑 · 五官 · 咽喉 · 颈椎",
                subtitleEn = "Brain · Eyes · ENT · C-Spine",
                focusPoint = new Vector3(0f, 1.59f, 0f),
                focusDistance = 0.80f,
                focusAngles = new Vector3(12f, 16f, 0f)
            },
            new BodyRegionInfo
            {
                regionId = BodyRegionId.Thorax,
                displayName = "胸部",
                displayNameEn = "Thorax / Chest",
                subtitle = "胸廓 · 心脏 · 肺与支气管",
                subtitleEn = "Ribcage · Heart · Lungs",
                focusPoint = new Vector3(0f, 1.31f, 0f),
                focusDistance = 0.96f,
                focusAngles = new Vector3(12f, 12f, 0f)
            },
            new BodyRegionInfo
            {
                regionId = BodyRegionId.Abdomen,
                displayName = "腹部与盆腔",
                displayNameEn = "Abdomen & Pelvis",
                subtitle = "肝胆 · 胃 · 肠道 · 肾脏 · 盆腔",
                subtitleEn = "Liver · Stomach · Intestines · Kidneys · Pelvis",
                focusPoint = new Vector3(0f, 1.01f, 0f),
                focusDistance = 1.02f,
                focusAngles = new Vector3(14f, 16f, 0f)
            },
            new BodyRegionInfo
            {
                regionId = BodyRegionId.SpineBack,
                displayName = "脊柱与背部",
                displayNameEn = "Spine & Back",
                subtitle = "胸腰椎 · 椎间盘 · 背肌",
                subtitleEn = "Thoracic/Lumbar Spine · Discs",
                focusPoint = new Vector3(0f, 1.18f, -0.04f),
                focusDistance = 1.06f,
                focusAngles = new Vector3(12f, 158f, 0f)
            },
            new BodyRegionInfo
            {
                regionId = BodyRegionId.LeftArm,
                displayName = "左上肢",
                displayNameEn = "Left Arm",
                subtitle = "左肩 · 肱骨 · 左肘 · 左手腕",
                subtitleEn = "Shoulder · Humerus · Elbow · Wrist",
                focusPoint = new Vector3(-0.34f, 1.14f, 0.02f),
                focusDistance = 1.02f,
                focusAngles = new Vector3(10f, -22f, 0f)
            },
            new BodyRegionInfo
            {
                regionId = BodyRegionId.RightArm,
                displayName = "右上肢",
                displayNameEn = "Right Arm",
                subtitle = "右肩 · 肱骨 · 右肘 · 右手腕",
                subtitleEn = "Shoulder · Humerus · Elbow · Wrist",
                focusPoint = new Vector3(0.34f, 1.14f, 0.02f),
                focusDistance = 1.02f,
                focusAngles = new Vector3(10f, 22f, 0f)
            },
            new BodyRegionInfo
            {
                regionId = BodyRegionId.LeftLeg,
                displayName = "左下肢",
                displayNameEn = "Left Leg",
                subtitle = "左髋 · 股骨 · 左膝 · 左踝足",
                subtitleEn = "Hip · Femur · Knee · Ankle & Foot",
                focusPoint = new Vector3(-0.22f, 0.48f, 0.02f),
                focusDistance = 1.20f,
                focusAngles = new Vector3(10f, -18f, 0f)
            },
            new BodyRegionInfo
            {
                regionId = BodyRegionId.RightLeg,
                displayName = "右下肢",
                displayNameEn = "Right Leg",
                subtitle = "右髋 · 股骨 · 右膝 · 右踝足",
                subtitleEn = "Hip · Femur · Knee · Ankle & Foot",
                focusPoint = new Vector3(0.22f, 0.48f, 0.02f),
                focusDistance = 1.20f,
                focusAngles = new Vector3(10f, 18f, 0f)
            }
        };

        private static List<AnatomicalPartInfo> _parts;
        public static List<AnatomicalPartInfo> Parts => _parts ??= BuildParts();

        public static BodyRegionInfo GetRegion(BodyRegionId id) => Regions.Find(r => r.regionId == id) ?? Regions[0];
        public static List<AnatomicalPartInfo> GetPartsInRegion(BodyRegionId id) => Parts.FindAll(p => p.regionId == id);
        public static AnatomicalPartInfo GetPart(string partId) => Parts.Find(p => p.partId == partId);

        public static List<SymptomOption> GetVisibleSymptoms(AnatomicalPartInfo part, BodyGender gender)
        {
            if (part == null || part.symptoms == null) return new List<SymptomOption>();
            return part.symptoms.FindAll(s =>
                s.genderFilter == 0 ||
                (s.genderFilter == 1 && gender == BodyGender.Male) ||
                (s.genderFilter == 2 && gender == BodyGender.Female));
        }

        private static List<AnatomicalPartInfo> BuildParts()
        {
            return new List<AnatomicalPartInfo>
            {
                // ================= HEAD & NECK =================
                new AnatomicalPartInfo
                {
                    partId = "head_skin",
                    displayName = "头面部皮肤与浅表组织",
                    englishName = "Head & Face Surface",
                    regionId = BodyRegionId.HeadNeck,
                    layer = AnatomyLayerType.SurfaceSkin,
                    visualKind = TissueVisualKind.SkinShell,
                    objFileName = "Head_SkinShell",
                    explodeOffset = new Vector3(0f, 0.03f, 0.28f),
                    description = "覆盖头面部与颈部的表层皮肤及浅表软组织。",
                    descriptionEn = "Outer skin and superficial soft tissues of head, face, and neck.",
                    defaultDepartment = "皮肤科",
                    secondaryDepartment = "整形美容外科",
                    prepAdvice = "保持患处清洁干燥；就诊前勿涂有色药膏。",
                    prepAdviceEn = "Keep the area clean and dry; avoid tinted ointments before exam.",
                    symptoms = new List<SymptomOption>
                    {
                        new("面部皮疹/红斑/瘙痒", "Facial rash / redness / itching", "皮肤科", "变态反应科", 14, false, 0, "皮疹", "红斑", "痒", "痘", "过敏", "rash", "itch", "hives", "acne"),
                        new("头皮肿块/外伤出血", "Scalp lump / trauma bleeding", "急诊外科", "普外科", 16, true, 0, "外伤", "出血", "肿块", "裂伤", "bleeding", "laceration", "cut"),
                        new("面部肿胀/局部麻木", "Facial swelling / numbness", "神经内科", "口腔颌面外科", 12, false, 0, "肿胀", "麻木", "面瘫", "嘴歪", "swelling", "numb"),
                        new("颈部淋巴结肿大/包块", "Neck lump / swollen nodes", "头颈外科", "普外科", 13, false, 0, "淋巴结", "包块", "脖子肿", "lymph", "neck lump"),
                        new("脱发/头皮屑增多", "Hair loss / dandruff", "皮肤科", "", 11, false, 0, "脱发", "掉发", "头皮", "hair loss")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "head_skull",
                    displayName = "颅骨与颈椎支架",
                    englishName = "Skull & Cervical Spine",
                    regionId = BodyRegionId.HeadNeck,
                    layer = AnatomyLayerType.Skeletal,
                    visualKind = TissueVisualKind.Bone,
                    objFileName = "Head_Skull",
                    explodeOffset = new Vector3(0.24f, 0.02f, 0.0f),
                    description = "保护脑组织的颅骨、颞颌关节以及7节颈椎。",
                    descriptionEn = "Cranium, TMJ jaw joints, and 7 cervical vertebrae.",
                    defaultDepartment = "骨科（脊柱外科）",
                    secondaryDepartment = "神经外科",
                    prepAdvice = "颈部剧痛注意制动；携带既往 X光/CT 胶片。",
                    prepAdviceEn = "Immobilize neck if painful; bring prior X-ray / CT scans.",
                    symptoms = new List<SymptomOption>
                    {
                        new("颈部僵硬/酸痛伴手麻", "Neck stiffness / pain with arm numbness", "脊柱外科", "骨科", 15, false, 0, "颈椎", "脖子痛", "手麻", "僵硬", "neck pain", "stiff neck"),
                        new("头部撞击外伤/骨痛", "Head impact / bone trauma", "神经外科", "急诊外科", 18, true, 0, "撞击", "外伤", "骨折", "颅骨", "trauma", "head injury", "fracture"),
                        new("张口弹响/颞颌关节痛", "Jaw clicking / TMJ pain", "口腔颌面外科", "口腔科", 15, false, 0, "张口", "下巴", "颞颌", "咬合痛", "tmj", "jaw"),
                        new("牙痛/牙龈肿痛", "Toothache / swollen gums", "口腔科", "", 16, false, 0, "牙痛", "牙龈", "蛀牙", "智齿", "toothache", "dental", "gum")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "organ_brain",
                    displayName = "大脑与脑干神经中枢",
                    englishName = "Brain & Cerebellum",
                    regionId = BodyRegionId.HeadNeck,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Brain,
                    objFileName = "Organ_Brain",
                    explodeOffset = new Vector3(-0.22f, 0.10f, 0.0f),
                    description = "主管感觉、运动、语言与意识的大脑与小脑。",
                    descriptionEn = "Cerebral hemispheres, cerebellum, and brainstem.",
                    defaultDepartment = "神经内科",
                    secondaryDepartment = "神经外科",
                    prepAdvice = "记录发作时间与频率；突发剧烈头痛或偏瘫立即急诊。",
                    prepAdviceEn = "Log onset and frequency; seek ER immediately for sudden severe headache or weakness.",
                    symptoms = new List<SymptomOption>
                    {
                        new("反复头痛/偏头痛", "Recurring headache / migraine", "神经内科", "疼痛科", 14, false, 0, "头痛", "偏头痛", "太阳穴", "headache", "migraine"),
                        new("头晕/眩晕/视物旋转", "Dizziness / vertigo", "神经内科", "耳鼻咽喉科", 13, false, 0, "头晕", "眩晕", "天旋地转", "dizzy", "dizziness", "vertigo"),
                        new("突发炸裂样头痛伴呕吐", "Sudden thunderclap headache / vomiting", "急诊科", "神经外科", 25, true, 0, "剧烈头痛", "炸裂", "喷射性呕吐", "thunderclap", "severe headache"),
                        new("口角歪斜/单侧无力/言语不清", "Facial droop / weakness / slurred speech", "急诊科（卒中中心）", "神经内科", 30, true, 0, "言语不清", "无力", "偏瘫", "中风", "stroke", "slurred speech", "weakness"),
                        new("失眠/记忆力明显减退", "Insomnia / memory decline", "神经内科", "精神心理科", 11, false, 0, "失眠", "健忘", "记忆", "insomnia", "memory")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "organ_eyes",
                    displayName = "双眼球及视神经区",
                    englishName = "Eyes & Orbits",
                    regionId = BodyRegionId.HeadNeck,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Eye,
                    objFileName = "Organ_Eyes",
                    explodeOffset = new Vector3(0.0f, 0.08f, 0.14f),
                    description = "角膜、晶状体、视网膜及视神经结构。",
                    descriptionEn = "Cornea, lens, retina, and optic nerve.",
                    defaultDepartment = "眼科",
                    secondaryDepartment = "神经内科",
                    prepAdvice = "就诊前取下隐形眼镜；急性眼痛伴视力骤降请走眼科急诊。",
                    prepAdviceEn = "Remove contact lenses prior to visit; acute eye pain with vision loss requires ER.",
                    symptoms = new List<SymptomOption>
                    {
                        new("眼红/眼痒/分泌物增多", "Red / itchy eyes / discharge", "眼科", "", 15, false, 0, "眼红", "眼痒", "眼屎", "结膜", "red eye", "itchy eye"),
                        new("视物模糊/重影/飞蚊", "Blurry / double vision / floaters", "眼科", "神经内科", 14, false, 0, "模糊", "看不清", "重影", "飞蚊", "blurry", "vision"),
                        new("突发剧烈眼胀痛伴恶心", "Sudden severe eye pain / nausea", "眼科急诊", "急诊科", 22, true, 0, "眼痛", "眼胀", "青光眼", "eye pain", "glaucoma"),
                        new("眼干涩/视疲劳", "Dry eyes / eye strain", "眼科", "", 13, false, 0, "眼干", "酸胀", "流泪", "dry eye")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "organ_ent",
                    displayName = "耳鼻咽喉与上气道",
                    englishName = "ENT & Pharynx",
                    regionId = BodyRegionId.HeadNeck,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.ENT,
                    objFileName = "Organ_ENT",
                    explodeOffset = new Vector3(-0.02f, -0.12f, 0.10f),
                    description = "鼻腔、双耳、咽喉、甲状腺及上段气管。",
                    descriptionEn = "Sinuses, ears, pharynx, thyroid, and upper airway.",
                    defaultDepartment = "耳鼻咽喉头颈外科",
                    secondaryDepartment = "呼吸内科",
                    prepAdvice = "异物卡喉或憋气请勿强吞，立即前往耳鼻喉急诊。",
                    prepAdviceEn = "Do not swallow food to push down a foreign body; go to ENT ER if choking.",
                    symptoms = new List<SymptomOption>
                    {
                        new("鼻塞/流涕/喷嚏", "Nasal congestion / runny nose", "耳鼻咽喉科", "变态反应科", 15, false, 0, "鼻塞", "流鼻涕", "鼻炎", "喷嚏", "congestion", "runny nose"),
                        new("咽喉肿痛/声音嘶哑", "Sore throat / hoarseness", "耳鼻咽喉科", "呼吸内科", 14, false, 0, "喉咙痛", "咽痛", "沙哑", "扁桃体", "sore throat", "hoarse"),
                        new("耳鸣/耳痛/听力下降", "Tinnitus / earache / hearing loss", "耳鼻咽喉科", "", 16, false, 0, "耳鸣", "耳痛", "聋", "中耳", "tinnitus", "ear pain"),
                        new("反复鼻出血", "Frequent nosebleeds", "耳鼻咽喉科", "血液内科", 14, false, 0, "流鼻血", "鼻出血", "nosebleed"),
                        new("甲状腺肿大/心慌手抖", "Thyroid swelling / tremor", "内分泌科", "甲状腺外科", 15, false, 0, "甲状腺", "脖子粗", "甲亢", "thyroid")
                    }
                },

                // ================= THORAX =================
                new AnatomicalPartInfo
                {
                    partId = "thorax_skin",
                    displayName = "胸壁皮肤与浅表软组织",
                    englishName = "Thoracic Wall Surface",
                    regionId = BodyRegionId.Thorax,
                    layer = AnatomyLayerType.SurfaceSkin,
                    visualKind = TissueVisualKind.SkinShell,
                    objFileName = "Thorax_SkinShell",
                    explodeOffset = new Vector3(0f, 0.02f, 0.36f),
                    description = "胸部表面皮肤、浅表软组织及乳腺区。",
                    descriptionEn = "Chest skin, superficial soft tissue, and breast region.",
                    defaultDepartment = "皮肤科",
                    secondaryDepartment = "乳腺外科 / 普外科",
                    prepAdvice = "单侧簇状水疱刺痛需排查带状疱疹；无痛肿块建议超声检查。",
                    prepAdviceEn = "Check clustered painful blisters for shingles; ultrasound advised for painless lumps.",
                    symptoms = new List<SymptomOption>
                    {
                        new("胸壁成簇水疱/刺痛", "Blisters / burning pain on one side", "皮肤科", "疼痛科", 16, false, 0, "水疱", "带状疱疹", "刺痛", "shingles", "blister"),
                        new("乳房肿块/胀痛/溢液", "Breast lump / pain / discharge", "乳腺外科", "普外科", 18, false, 2, "乳房", "乳腺", "肿块", "溢液", "breast lump", "breast pain"),
                        new("胸壁肌肉牵拉痛/压痛", "Chest wall muscle tenderness", "胸外科", "康复医学科", 13, false, 0, "胸肌", "牵拉", "压痛", "chest muscle"),
                        new("胸壁皮肤红肿/皮疹", "Chest rash / redness", "皮肤科", "", 13, false, 0, "红肿", "皮疹", "瘙痒", "rash")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "thorax_ribcage",
                    displayName = "胸廓肋骨与胸骨支架",
                    englishName = "Ribcage & Sternum",
                    regionId = BodyRegionId.Thorax,
                    layer = AnatomyLayerType.Skeletal,
                    visualKind = TissueVisualKind.Bone,
                    objFileName = "Thorax_Ribcage",
                    explodeOffset = new Vector3(0.32f, 0.04f, 0.04f),
                    description = "胸骨、12对肋骨及锁骨组成的骨性胸廓。",
                    descriptionEn = "Sternum, rib pairs, clavicles, and scapulae.",
                    defaultDepartment = "胸外科",
                    secondaryDepartment = "骨科",
                    prepAdvice = "外伤后呼吸肋骨剧痛建议查胸部 CT 排除骨折或气胸。",
                    prepAdviceEn = "Chest CT recommended after trauma to rule out rib fracture or pneumothorax.",
                    symptoms = new List<SymptomOption>
                    {
                        new("撞击伤/深呼吸肋骨痛", "Rib pain on deep breath / trauma", "胸外科", "急诊外科", 17, false, 0, "肋骨痛", "撞伤", "骨折", "胸骨", "rib pain", "fracture"),
                        new("肋软骨压痛/牵扯痛", "Costochondral tenderness", "胸外科", "疼痛科", 14, false, 0, "肋软骨", "压痛", "岔气", "costochondritis"),
                        new("锁骨疼痛/畸形", "Collarbone pain / deformity", "骨科", "创伤骨科", 15, false, 0, "锁骨", "clavicle")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "organ_heart",
                    displayName = "心脏与主动脉大血管",
                    englishName = "Heart & Aorta",
                    regionId = BodyRegionId.Thorax,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Heart,
                    objFileName = "Organ_Heart",
                    explodeOffset = new Vector3(-0.02f, -0.02f, 0.16f),
                    description = "胸腔中纵隔偏左的血液循环核心与主动脉。",
                    descriptionEn = "Core cardiac chambers, aortic arch, and great vessels.",
                    defaultDepartment = "心血管内科",
                    secondaryDepartment = "心脏外科",
                    prepAdvice = "静坐休息勿剧烈活动；持续胸痛伴大汗立即急诊！",
                    prepAdviceEn = "Sit calmly; persistent chest pain with sweating requires immediate ER / emergency call.",
                    symptoms = new List<SymptomOption>
                    {
                        new("心悸/心慌/心跳不齐", "Palpitations / irregular heartbeat", "心血管内科", "", 16, false, 0, "心悸", "心慌", "心动过速", "早搏", "palpitation", "racing heart"),
                        new("胸闷/活动后气短", "Chest tightness / dyspnea on exertion", "心血管内科", "呼吸内科", 14, false, 0, "胸闷", "气短", "乏力", "chest tightness", "shortness of breath"),
                        new("胸骨后压榨痛/左肩放射/大汗", "Crushing chest pain / radiating / sweat", "急诊科（胸痛中心）", "心血管内科", 30, true, 0, "压榨", "心绞痛", "胸痛", "左肩放射", "大汗", "chest pain", "angina"),
                        new("血压升高伴头晕胸闷", "High blood pressure / dizziness", "心血管内科", "高血压门诊", 15, false, 0, "高血压", "血压高", "blood pressure", "hypertension"),
                        new("突发晕厥/黑矇", "Sudden fainting / blackout", "急诊科", "心血管内科", 24, true, 0, "晕厥", "晕倒", "黑矇", "faint", "syncope")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "organ_lungs",
                    displayName = "双侧肺叶与支气管",
                    englishName = "Lungs & Bronchi",
                    regionId = BodyRegionId.Thorax,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Lung,
                    objFileName = "Organ_Lungs",
                    explodeOffset = new Vector3(-0.24f, 0.06f, -0.06f),
                    description = "负责气体交换的左右肺叶及支气管。",
                    descriptionEn = "Left/right lung lobes and main bronchi.",
                    defaultDepartment = "呼吸与危重症医学科",
                    secondaryDepartment = "胸外科",
                    prepAdvice = "佩戴口罩；留意体温、痰色及血氧饱和度变化。",
                    prepAdviceEn = "Wear a mask; monitor temperature, sputum color, and SpO2.",
                    symptoms = new List<SymptomOption>
                    {
                        new("咳嗽/咳痰/咽痒", "Cough / phlegm", "呼吸与危重症医学科", "发热门诊", 15, false, 0, "咳嗽", "咳痰", "干咳", "肺炎", "cough", "phlegm", "pneumonia"),
                        new("喘息/哮鸣音/呼气费力", "Wheezing / asthma", "呼吸与危重症医学科", "", 16, false, 0, "喘息", "哮喘", "呼吸音", "wheeze", "asthma"),
                        new("发热伴吸气胸痛", "Fever with pleuritic chest pain", "呼吸与危重症医学科", "感染科", 15, false, 0, "发烧", "胸膜炎", "吸气痛", "fever"),
                        new("严重呼吸困难/口唇发紫/咯血", "Severe dyspnea / cyanosis / hemoptysis", "急诊科", "呼吸与危重症医学科", 28, true, 0, "呼吸困难", "憋气", "咯血", "发紫", "coughing blood", "dyspnea"),
                        new("体检发现肺结节", "Pulmonary nodule on checkup", "胸外科", "呼吸内科", 15, false, 0, "肺结节", "结节", "nodule")
                    }
                },

                // ================= ABDOMEN & PELVIS =================
                new AnatomicalPartInfo
                {
                    partId = "abdomen_skin",
                    displayName = "腹壁皮肤与浅表组织",
                    englishName = "Abdominal Wall Surface",
                    regionId = BodyRegionId.Abdomen,
                    layer = AnatomyLayerType.SurfaceSkin,
                    visualKind = TissueVisualKind.SkinShell,
                    objFileName = "Abdomen_SkinShell",
                    explodeOffset = new Vector3(0f, 0.0f, 0.40f),
                    description = "腹部前外侧皮肤、腹壁筋膜及腹股沟区。",
                    descriptionEn = "Abdominal wall skin, fascia, and groin region.",
                    defaultDepartment = "普通外科（胃肠/疝外科）",
                    secondaryDepartment = "皮肤科",
                    prepAdvice = "包块突然不能回纳伴剧痛须立即急诊（警惕嵌顿疝）。",
                    prepAdviceEn = "Irreducible painful bulge requires immediate ER (rule out strangulated hernia).",
                    symptoms = new List<SymptomOption>
                    {
                        new("腹股沟/腹壁站立鼓包", "Standing groin / abdominal bulge (Hernia)", "普通外科（疝外科）", "", 16, false, 0, "疝气", "腹股沟", "鼓包", "hernia", "bulge"),
                        new("腹部皮疹/瘙痒/湿疹", "Abdominal rash / itching", "皮肤科", "", 14, false, 0, "皮疹", "瘙痒", "湿疹", "rash", "eczema"),
                        new("切口红肿渗液/外伤", "Wound redness / drainage / trauma", "普通外科", "急诊外科", 15, false, 0, "切口", "红肿", "渗液", "wound")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "organ_liver",
                    displayName = "肝脏与胆囊区（右上腹）",
                    englishName = "Liver & Gallbladder",
                    regionId = BodyRegionId.Abdomen,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Liver,
                    objFileName = "Organ_Liver",
                    explodeOffset = new Vector3(0.24f, 0.10f, 0.06f),
                    description = "右上腹肋缘下的肝脏与胆囊。",
                    descriptionEn = "Liver lobes and gallbladder beneath right ribcage.",
                    defaultDepartment = "肝胆外科",
                    secondaryDepartment = "消化内科 / 感染科",
                    prepAdvice = "空腹 8 小时以上（便于肝功能抽血及肝胆 B 超）。",
                    prepAdviceEn = "Fast 8+ hours for liver blood panel and abdominal ultrasound.",
                    symptoms = new List<SymptomOption>
                    {
                        new("右上腹隐痛或绞痛", "Right upper quadrant dull/colicky pain", "肝胆外科", "消化内科", 17, false, 0, "右上腹", "胆囊", "绞痛", "肝区痛", "ruq", "gallbladder", "liver"),
                        new("油腻餐后腹胀/厌油恶心", "Bloating / nausea after greasy meal", "肝胆外科", "消化内科", 15, false, 0, "厌油", "油腻", "胆结石", "gallstone", "nausea"),
                        new("黄疸（皮肤眼白发黄）/尿深黄", "Jaundice / dark urine", "消化内科", "肝胆外科", 19, true, 0, "黄疸", "发黄", "巩膜黄", "jaundice"),
                        new("右上腹剧痛伴高热寒战", "Severe RUQ pain with high fever/chills", "急诊外科", "肝胆外科", 24, true, 0, "高热", "寒战", "胆管炎", "cholangitis"),
                        new("转氨酶高/脂肪肝/乙肝复查", "Elevated ALT/AST / fatty liver follow-up", "感染科（肝病门诊）", "消化内科", 15, false, 0, "转氨酶", "脂肪肝", "乙肝", "hepatitis")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "organ_stomach",
                    displayName = "胃与十二指肠区（中上腹）",
                    englishName = "Stomach & Duodenum",
                    regionId = BodyRegionId.Abdomen,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Stomach,
                    objFileName = "Organ_Stomach",
                    explodeOffset = new Vector3(-0.24f, 0.10f, 0.08f),
                    description = "中上腹偏左的胃与十二指肠消化器官。",
                    descriptionEn = "Upper abdominal stomach and duodenum.",
                    defaultDepartment = "消化内科",
                    secondaryDepartment = "胃肠外科",
                    prepAdvice = "胃镜/呼气试验需空腹；呕血或黑便立即急诊。",
                    prepAdviceEn = "Fast before gastroscopy/breath test; vomiting blood or black stool needs ER.",
                    symptoms = new List<SymptomOption>
                    {
                        new("中上腹烧灼痛/餐后痛", "Epigastric burning / post-meal pain", "消化内科", "", 16, false, 0, "胃痛", "上腹痛", "烧心", "胃炎", "stomach pain", "heartburn"),
                        new("反酸/嗳气/早饱恶心", "Acid reflux / belching / nausea", "消化内科", "", 15, false, 0, "反酸", "嗳气", "打嗝", "胃胀", "reflux", "nausea"),
                        new("呕血/柏油样黑便", "Vomiting blood / black tarry stool", "急诊内科", "消化内科", 28, true, 0, "呕血", "黑便", "消化道出血", "gi bleed"),
                        new("刀割样剧痛/腹部板状硬", "Severe tearing pain / rigid abdomen", "急诊外科", "胃肠外科", 28, true, 0, "刀割", "板状腹", "穿孔", "perforation")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "organ_intestines",
                    displayName = "肠道与阑尾区（脐周/下腹）",
                    englishName = "Intestines & Appendix",
                    regionId = BodyRegionId.Abdomen,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Intestine,
                    objFileName = "Organ_Intestines",
                    explodeOffset = new Vector3(0.0f, 0.0f, 0.20f),
                    description = "小肠、结直肠及右下腹盲肠与阑尾。",
                    descriptionEn = "Small bowel, colon, rectum, and right-lower appendix.",
                    defaultDepartment = "消化内科",
                    secondaryDepartment = "胃肠外科 / 肛肠科",
                    prepAdvice = "急性腹痛确诊前勿乱用强效止痛药以免掩盖病情。",
                    prepAdviceEn = "Avoid strong painkillers before diagnosis so symptoms aren't masked.",
                    symptoms = new List<SymptomOption>
                    {
                        new("腹泻/水样或脓血便", "Diarrhea / watery or bloody stool", "消化内科", "肠道门诊", 16, false, 0, "腹泻", "拉肚子", "稀便", "diarrhea"),
                        new("转移性右下腹痛（阑尾）", "Migrating RLQ pain (Appendicitis)", "急诊外科", "胃肠外科", 22, true, 0, "右下腹", "阑尾", "转移性", "appendix", "appendicitis"),
                        new("腹胀/停止排气排便伴剧痛", "No gas/stool with severe cramping", "急诊外科", "胃肠外科", 25, true, 0, "肠梗阻", "不排气", "剧烈腹痛", "obstruction"),
                        new("便秘/便血/习惯改变", "Constipation / rectal bleeding", "胃肠外科", "肛肠科", 16, false, 0, "便秘", "便血", "痔疮", "constipation")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "organ_kidneys",
                    displayName = "双侧肾脏与输尿管",
                    englishName = "Kidneys & Ureters",
                    regionId = BodyRegionId.Abdomen,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Kidney,
                    objFileName = "Organ_Kidneys",
                    explodeOffset = new Vector3(0.0f, 0.04f, -0.24f),
                    description = "腹膜后脊柱两侧的泌尿系统核心脏器。",
                    descriptionEn = "Retroperitoneal kidneys, adrenal glands, and ureters.",
                    defaultDepartment = "泌尿外科",
                    secondaryDepartment = "肾内科",
                    prepAdvice = "建议留取晨起清洁中段尿以备尿常规检查。",
                    prepAdviceEn = "Collect clean midstream morning urine if possible for urinalysis.",
                    symptoms = new List<SymptomOption>
                    {
                        new("腰部剧烈绞痛向会阴放射", "Severe flank colic radiating to groin", "泌尿外科", "急诊科", 20, true, 0, "肾绞痛", "结石", "放射痛", "kidney stone", "flank pain"),
                        new("肉眼血尿/泡沫尿", "Blood in urine / foamy urine", "肾内科", "泌尿外科", 17, false, 0, "血尿", "泡沫尿", "蛋白尿", "hematuria", "blood urine"),
                        new("晨起眼睑或下肢水肿", "Morning eyelid / leg swelling", "肾内科", "", 16, false, 0, "水肿", "浮肿", "肾炎", "edema", "swelling"),
                        new("腰酸胀伴尿频尿急发热", "Flank ache with frequency & fever", "泌尿外科", "肾内科", 15, false, 0, "尿频", "发烧", "肾盂", "uti")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "organ_pelvis",
                    displayName = "下腹盆腔与膀胱区",
                    englishName = "Pelvis & Bladder",
                    regionId = BodyRegionId.Abdomen,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Pelvis,
                    objFileName = "Organ_Pelvis",
                    explodeOffset = new Vector3(0.0f, -0.22f, -0.04f),
                    description = "骨盆、膀胱及男女特异性生殖系统所在盆腔。",
                    descriptionEn = "Pelvic ring, bladder, and sex-specific pelvic organs.",
                    defaultDepartment = "泌尿外科",
                    secondaryDepartment = "妇科 / 男科",
                    prepAdvice = "盆腔超声通常需适量憋尿，就诊前请适量饮水。",
                    prepAdviceEn = "Drink water beforehand if a pelvic ultrasound requires a full bladder.",
                    symptoms = new List<SymptomOption>
                    {
                        new("尿频/尿急/尿痛", "Frequency / urgency / painful urination", "泌尿外科", "", 17, false, 0, "尿痛", "尿急", "尿路感染", "uti", "dysuria"),
                        new("排尿费力/夜尿增多/会阴坠胀（前列腺）", "Weak stream / nocturia / pelvic pressure (Prostate)", "泌尿外科", "", 18, false, 1, "前列腺", "夜尿", "排尿费力", "prostate", "nocturia"),
                        new("下腹坠痛/月经异常/异常出血", "Pelvic pain / menstrual irregularity", "妇科", "", 18, false, 2, "月经", "痛经", "白带", "妇科", "period", "menstrual"),
                        new("停经后突发撕裂样剧痛", "Missed period with tearing lower abdominal pain", "急诊科（妇产急诊）", "妇科", 28, true, 2, "停经", "撕裂", "宫外孕", "ectopic"),
                        new("骨盆或髋骶部外伤痛", "Pelvic / sacral trauma pain", "骨科", "急诊外科", 15, false, 0, "骨盆", "屁股痛", "pelvis")
                    }
                },

                // ================= SPINE & BACK =================
                new AnatomicalPartInfo
                {
                    partId = "spine_vertebrae",
                    displayName = "胸腰椎脊柱与椎间盘",
                    englishName = "Thoracic & Lumbar Spine",
                    regionId = BodyRegionId.SpineBack,
                    layer = AnatomyLayerType.Skeletal,
                    visualKind = TissueVisualKind.Bone,
                    objFileName = "Spine_Vertebrae",
                    explodeOffset = new Vector3(0f, 0.0f, -0.24f),
                    description = "胸椎、腰椎、椎间盘及脊髓神经根支柱。",
                    descriptionEn = "Thoracic/lumbar vertebrae, intervertebral discs, and spinal cord.",
                    defaultDepartment = "脊柱外科（骨科）",
                    secondaryDepartment = "疼痛科 / 康复医学科",
                    prepAdvice = "平卧休息勿负重；伴大小便失禁或双腿无力立即急诊。",
                    prepAdviceEn = "Rest flat and avoid lifting; incontinence or leg weakness requires immediate ER.",
                    symptoms = new List<SymptomOption>
                    {
                        new("慢性腰痛/久坐加重", "Chronic lower back pain", "脊柱外科", "康复医学科", 15, false, 0, "腰痛", "腰肌劳损", "后背痛", "back pain"),
                        new("腰痛伴下肢放射麻痛", "Sciatica / radiating leg numbness", "脊柱外科", "疼痛科", 18, false, 0, "腰椎间盘", "坐骨神经", "腿麻", "sciatica"),
                        new("外伤脊柱剧痛/下肢无力", "Spinal trauma / leg paralysis", "急诊外科", "脊柱外科", 28, true, 0, "脊髓", "骨折", "不能动", "spine trauma"),
                        new("脊柱侧弯/姿势异常", "Scoliosis / posture issue", "脊柱外科", "康复医学科", 14, false, 0, "侧弯", "驼背", "scoliosis")
                    }
                },

                // ================= LEFT ARM (Unity X < 0, explode OUTWARD -X!) =================
                new AnatomicalPartInfo
                {
                    partId = "left_arm_skin",
                    displayName = "左上肢皮肤与软组织",
                    englishName = "Left Arm Soft Tissue",
                    regionId = BodyRegionId.LeftArm,
                    layer = AnatomyLayerType.SurfaceSkin,
                    visualKind = TissueVisualKind.SkinShell,
                    objFileName = "LeftArm_SkinShell",
                    explodeOffset = new Vector3(-0.22f, 0.0f, 0.18f),
                    description = "左侧上臂、前臂肌肉与体表皮肤。",
                    descriptionEn = "Left upper/forearm muscles and skin.",
                    defaultDepartment = "皮肤科",
                    secondaryDepartment = "运动医学科 / 普外科",
                    prepAdvice = "左臂麻痛若伴胸闷胸痛，需警惕心脏牵涉痛。",
                    prepAdviceEn = "Left arm numbness with chest tightness may signal cardiac pain.",
                    symptoms = new List<SymptomOption>
                    {
                        new("手臂皮疹/湿疹/瘙痒", "Arm rash / eczema / itching", "皮肤科", "", 15, false, 0, "皮疹", "湿疹", "过敏", "痒", "rash"),
                        new("肌肉拉伤/淤青酸痛", "Muscle strain / bruising", "运动医学科", "骨科", 14, false, 0, "拉伤", "淤青", "肌肉痛", "strain"),
                        new("左臂放射麻木伴胸闷", "Radiating left arm numbness + chest tightness", "心血管内科", "神经内科", 20, true, 0, "放射", "胸闷", "左臂麻", "arm numbness")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "left_arm_bones",
                    displayName = "左上肢骨骼（肱/尺桡骨）",
                    englishName = "Left Arm Bones",
                    regionId = BodyRegionId.LeftArm,
                    layer = AnatomyLayerType.Skeletal,
                    visualKind = TissueVisualKind.Bone,
                    objFileName = "LeftArm_Bones",
                    explodeOffset = new Vector3(-0.26f, 0.0f, -0.10f),
                    description = "左侧肱骨、桡骨与尺骨支架。",
                    descriptionEn = "Left humerus, radius, and ulna.",
                    defaultDepartment = "骨科（创伤骨科）",
                    secondaryDepartment = "急诊外科",
                    prepAdvice = "疑有骨折请临时悬吊固定，勿揉按患处。",
                    prepAdviceEn = "Splint or sling suspected fractures; do not massage.",
                    symptoms = new List<SymptomOption>
                    {
                        new("跌倒后剧痛/畸形/无法抬举", "Severe pain / deformity after fall", "急诊外科", "创伤骨科", 22, true, 0, "骨折", "畸形", "摔伤", "fracture"),
                        new("骨深部隐痛/夜间痛", "Deep / nocturnal bone ache", "骨科", "", 14, false, 0, "骨痛", "夜间痛", "bone pain")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "left_shoulder",
                    displayName = "左肩关节与肩袖",
                    englishName = "Left Shoulder Joint",
                    regionId = BodyRegionId.LeftArm,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Joint,
                    objFileName = "LeftArm_Shoulder",
                    explodeOffset = new Vector3(-0.14f, 0.12f, 0.04f),
                    description = "左肩球窝关节与肩袖肌群。",
                    descriptionEn = "Left glenohumeral joint and rotator cuff.",
                    defaultDepartment = "运动医学科 / 关节外科",
                    secondaryDepartment = "骨科 / 康复医学科",
                    prepAdvice = "疑似脱位切勿自行强力复位。",
                    prepAdviceEn = "Do not attempt to force a dislocated shoulder back yourself.",
                    symptoms = new List<SymptomOption>
                    {
                        new("抬肩受限/夜间肩痛", "Limited lift / night shoulder pain", "运动医学科", "骨科", 16, false, 0, "肩周炎", "肩袖", "抬不起", "rotator cuff", "shoulder"),
                        new("肩部脱位/方肩畸形", "Shoulder dislocation / deformity", "急诊骨科", "关节外科", 22, true, 0, "脱臼", "脱位", "dislocation")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "left_elbow",
                    displayName = "左肘关节",
                    englishName = "Left Elbow Joint",
                    regionId = BodyRegionId.LeftArm,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Joint,
                    objFileName = "LeftArm_Elbow",
                    explodeOffset = new Vector3(-0.12f, 0.0f, 0.06f),
                    description = "左肘屈伸与前臂旋转关节。",
                    descriptionEn = "Left elbow hinge and pivot joint.",
                    defaultDepartment = "骨科 / 运动医学科",
                    secondaryDepartment = "康复医学科",
                    prepAdvice = "减少反复提重物与拧腕动作，必要时护肘制动。",
                    prepAdviceEn = "Rest from repetitive gripping/twisting; brace if sore.",
                    symptoms = new List<SymptomOption>
                    {
                        new("拧物/提重肘外侧痛（网球肘）", "Outer elbow pain gripping (Tennis elbow)", "运动医学科", "骨科", 16, false, 0, "网球肘", "肘痛", "tennis elbow"),
                        new("肘部肿胀/屈伸卡顿", "Elbow swelling / locking", "骨科", "风湿免疫科", 14, false, 0, "肘肿", "卡顿", "elbow")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "left_hand",
                    displayName = "左腕关节与手部",
                    englishName = "Left Wrist & Hand",
                    regionId = BodyRegionId.LeftArm,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Joint,
                    objFileName = "LeftArm_Hand",
                    explodeOffset = new Vector3(-0.12f, -0.10f, 0.08f),
                    description = "左腕管、掌骨及手指关节。",
                    descriptionEn = "Left carpal tunnel, wrist, and finger joints.",
                    defaultDepartment = "手外科 / 骨科",
                    secondaryDepartment = "风湿免疫科",
                    prepAdvice = "多指对称晨僵肿痛建议加查风湿免疫指标。",
                    prepAdviceEn = "Symmetric morning stiffness warrants rheumatology lab work.",
                    symptoms = new List<SymptomOption>
                    {
                        new("腕痛/腱鞘炎弹响", "Wrist pain / trigger finger", "手外科", "骨科", 16, false, 0, "腱鞘炎", "腕痛", "妈妈手", "wrist pain"),
                        new("手指麻木/夜间麻醒", "Finger numbness (Carpal tunnel)", "手外科", "神经内科", 15, false, 0, "手麻", "腕管", "carpal tunnel"),
                        new("多指对称肿痛/晨僵", "Symmetric joint swelling / morning stiffness", "风湿免疫科", "骨科", 17, false, 0, "晨僵", "类风湿", "指关节", "arthritis")
                    }
                },

                // ================= RIGHT ARM (Unity X > 0, explode OUTWARD +X!) =================
                new AnatomicalPartInfo
                {
                    partId = "right_arm_skin",
                    displayName = "右上肢皮肤与软组织",
                    englishName = "Right Arm Soft Tissue",
                    regionId = BodyRegionId.RightArm,
                    layer = AnatomyLayerType.SurfaceSkin,
                    visualKind = TissueVisualKind.SkinShell,
                    objFileName = "RightArm_SkinShell",
                    explodeOffset = new Vector3(0.22f, 0.0f, 0.18f),
                    description = "右侧上臂、前臂肌肉与体表皮肤。",
                    descriptionEn = "Right upper/forearm muscles and skin.",
                    defaultDepartment = "皮肤科",
                    secondaryDepartment = "运动医学科 / 普外科",
                    prepAdvice = "局部外伤或红肿化脓请及时清创换药。",
                    prepAdviceEn = "Clean and dress cuts or infected swelling promptly.",
                    symptoms = new List<SymptomOption>
                    {
                        new("手臂皮疹/湿疹/瘙痒", "Arm rash / eczema / itching", "皮肤科", "", 15, false, 0, "皮疹", "湿疹", "痒", "rash"),
                        new("肌肉拉伤/淤青酸痛", "Muscle strain / bruising", "运动医学科", "骨科", 14, false, 0, "拉伤", "肌肉痛", "strain"),
                        new("红肿热痛/脓肿或割伤", "Red warm swelling / abscess / cut", "普外科", "急诊外科", 16, false, 0, "脓肿", "割伤", "感染", "abscess", "cut")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "right_arm_bones",
                    displayName = "右上肢骨骼（肱/尺桡骨）",
                    englishName = "Right Arm Bones",
                    regionId = BodyRegionId.RightArm,
                    layer = AnatomyLayerType.Skeletal,
                    visualKind = TissueVisualKind.Bone,
                    objFileName = "RightArm_Bones",
                    explodeOffset = new Vector3(0.26f, 0.0f, -0.10f),
                    description = "右侧肱骨、桡骨与尺骨支架。",
                    descriptionEn = "Right humerus, radius, and ulna.",
                    defaultDepartment = "骨科（创伤骨科）",
                    secondaryDepartment = "急诊外科",
                    prepAdvice = "外伤疑骨折时先制动，再拍片确诊。",
                    prepAdviceEn = "Immobilize first, then obtain an X-ray.",
                    symptoms = new List<SymptomOption>
                    {
                        new("跌倒后剧痛/畸形/无法抬举", "Severe pain / deformity after fall", "急诊外科", "创伤骨科", 22, true, 0, "骨折", "畸形", "摔伤", "fracture"),
                        new("骨深部隐痛/活动受限", "Deep bone ache / limited motion", "骨科", "", 14, false, 0, "骨痛", "bone pain")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "right_shoulder",
                    displayName = "右肩关节与肩袖",
                    englishName = "Right Shoulder Joint",
                    regionId = BodyRegionId.RightArm,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Joint,
                    objFileName = "RightArm_Shoulder",
                    explodeOffset = new Vector3(0.14f, 0.12f, 0.04f),
                    description = "右肩球窝关节及肩袖稳定肌群。",
                    descriptionEn = "Right glenohumeral joint and rotator cuff.",
                    defaultDepartment = "运动医学科 / 关节外科",
                    secondaryDepartment = "骨科",
                    prepAdvice = "右肩痛伴右上腹绞痛需留意胆囊放射痛。",
                    prepAdviceEn = "Right shoulder pain with RUQ colic may be referred gallbladder pain.",
                    symptoms = new List<SymptomOption>
                    {
                        new("抬肩受限/夜间肩痛", "Limited lift / night shoulder pain", "运动医学科", "骨科", 16, false, 0, "肩周炎", "肩袖", "肩痛", "shoulder"),
                        new("肩部脱位/剧痛", "Shoulder dislocation / severe pain", "急诊骨科", "关节外科", 22, true, 0, "脱臼", "脱位", "dislocation")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "right_elbow",
                    displayName = "右肘关节",
                    englishName = "Right Elbow Joint",
                    regionId = BodyRegionId.RightArm,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Joint,
                    objFileName = "RightArm_Elbow",
                    explodeOffset = new Vector3(0.12f, 0.0f, 0.06f),
                    description = "右肘屈伸与前臂旋转关节。",
                    descriptionEn = "Right elbow hinge and pivot joint.",
                    defaultDepartment = "骨科 / 运动医学科",
                    secondaryDepartment = "康复医学科",
                    prepAdvice = "减少反复用力屈伸腕肘，必要时佩戴护肘。",
                    prepAdviceEn = "Rest repetitive motion; wear an elbow strap if needed.",
                    symptoms = new List<SymptomOption>
                    {
                        new("拧物/用鼠标肘痛（网球肘）", "Outer elbow pain (Tennis elbow)", "运动医学科", "骨科", 16, false, 0, "网球肘", "鼠标手", "肘痛", "tennis elbow"),
                        new("肘部肿胀/活动卡顿", "Elbow swelling / locking", "骨科", "风湿免疫科", 14, false, 0, "肘肿", "卡顿", "elbow")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "right_hand",
                    displayName = "右腕关节与手部",
                    englishName = "Right Wrist & Hand",
                    regionId = BodyRegionId.RightArm,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Joint,
                    objFileName = "RightArm_Hand",
                    explodeOffset = new Vector3(0.12f, -0.10f, 0.08f),
                    description = "右手腕管、掌骨及手指关节。",
                    descriptionEn = "Right carpal tunnel, wrist, and finger joints.",
                    defaultDepartment = "手外科 / 骨科",
                    secondaryDepartment = "风湿免疫科",
                    prepAdvice = "手部锐器伤需评估肌腱与神经感觉功能。",
                    prepAdviceEn = "Sharp hand injuries require tendon and nerve assessment.",
                    symptoms = new List<SymptomOption>
                    {
                        new("腕痛/弹响指/腱鞘炎", "Wrist pain / trigger finger", "手外科", "骨科", 16, false, 0, "腱鞘炎", "腕痛", "弹响", "wrist pain"),
                        new("手指麻木/握力下降", "Finger numbness / weak grip", "手外科", "神经内科", 15, false, 0, "手麻", "腕管", "carpal tunnel"),
                        new("指关节对称肿痛/晨僵", "Symmetric joint swelling / morning stiffness", "风湿免疫科", "骨科", 17, false, 0, "晨僵", "类风湿", "arthritis")
                    }
                },

                // ================= LEFT LEG (Unity X < 0, explode OUTWARD -X!) =================
                new AnatomicalPartInfo
                {
                    partId = "left_leg_skin",
                    displayName = "左下肢皮肤与浅表静脉",
                    englishName = "Left Leg Soft Tissue",
                    regionId = BodyRegionId.LeftLeg,
                    layer = AnatomyLayerType.SurfaceSkin,
                    visualKind = TissueVisualKind.SkinShell,
                    objFileName = "LeftLeg_SkinShell",
                    explodeOffset = new Vector3(-0.22f, 0.0f, 0.18f),
                    description = "左下肢皮肤、肌肉与浅表静脉。",
                    descriptionEn = "Left leg skin, muscles, and superficial veins.",
                    defaultDepartment = "血管外科",
                    secondaryDepartment = "皮肤科 / 运动医学科",
                    prepAdvice = "单侧小腿突发肿痛切勿按摩，立即排查深静脉血栓。",
                    prepAdviceEn = "Do NOT massage sudden one-sided calf swelling; rule out DVT promptly.",
                    symptoms = new List<SymptomOption>
                    {
                        new("小腿静脉蚯蚓状迂曲", "Varicose veins on calf", "血管外科", "", 17, false, 0, "静脉曲张", "青筋", "蚯蚓", "varicose"),
                        new("单侧小腿突发肿胀压痛发热", "Sudden unilateral calf swelling/redness (DVT)", "血管外科", "急诊科", 24, true, 0, "血栓", "单侧肿胀", "小腿肿", "dvt", "calf swelling"),
                        new("行走间歇性跛行/发凉", "Pain walking / cold foot (Claudication)", "血管外科", "脊柱外科", 16, false, 0, "跛行", "发凉", "脉管", "claudication"),
                        new("下肢皮疹/足癣/瘙痒", "Leg rash / athlete's foot / itch", "皮肤科", "", 14, false, 0, "脚气", "足癣", "皮疹", "湿疹", "rash")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "left_leg_bones",
                    displayName = "左下肢骨骼（股/胫腓骨）",
                    englishName = "Left Leg Bones",
                    regionId = BodyRegionId.LeftLeg,
                    layer = AnatomyLayerType.Skeletal,
                    visualKind = TissueVisualKind.Bone,
                    objFileName = "LeftLeg_Bones",
                    explodeOffset = new Vector3(-0.24f, 0.0f, -0.10f),
                    description = "左下肢承重骨：股骨、胫骨与腓骨。",
                    descriptionEn = "Left femur, tibia, and fibula.",
                    defaultDepartment = "骨科（创伤骨科）",
                    secondaryDepartment = "急诊外科",
                    prepAdvice = "疑有骨折切勿站立或负重行走。",
                    prepAdviceEn = "Do not bear weight if fracture is suspected.",
                    symptoms = new List<SymptomOption>
                    {
                        new("外伤后剧痛不能站立", "Severe leg pain / unable to stand", "急诊骨科", "创伤骨科", 22, true, 0, "骨折", "不能走", "摔伤", "fracture"),
                        new("骨质疏松/骨深部隐痛", "Osteoporosis / deep bone ache", "骨科", "内分泌科", 14, false, 0, "骨质疏松", "骨痛", "osteoporosis")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "left_hip",
                    displayName = "左髋关节",
                    englishName = "Left Hip Joint",
                    regionId = BodyRegionId.LeftLeg,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Joint,
                    objFileName = "LeftLeg_Hip",
                    explodeOffset = new Vector3(-0.12f, 0.08f, 0.04f),
                    description = "骨盆髋臼与左股骨头承重关节。",
                    descriptionEn = "Left acetabulum and femoral head joint.",
                    defaultDepartment = "关节外科（骨科）",
                    secondaryDepartment = "运动医学科",
                    prepAdvice = "老年人跌倒后髋痛需警惕股骨颈骨折。",
                    prepAdviceEn = "Elderly hip pain after a fall requires urgent X-ray for hip fracture.",
                    symptoms = new List<SymptomOption>
                    {
                        new("腹股沟或臀深部痛/盘腿受限", "Groin/deep gluteal pain / stiff hip", "关节外科", "骨科", 17, false, 0, "髋关节", "股骨头", "腹股沟痛", "hip pain"),
                        new("跌倒后髋部剧痛无法站立", "Hip pain after fall / cannot stand", "急诊骨科", "关节外科", 24, true, 0, "跌倒", "股骨颈", "fall")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "left_knee",
                    displayName = "左膝关节与半月板",
                    englishName = "Left Knee Joint",
                    regionId = BodyRegionId.LeftLeg,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Joint,
                    objFileName = "LeftLeg_Knee",
                    explodeOffset = new Vector3(-0.12f, 0.0f, 0.08f),
                    description = "左膝半月板、软骨及交叉韧带。",
                    descriptionEn = "Left knee meniscus, cartilage, and ligaments.",
                    defaultDepartment = "关节外科 / 运动医学科",
                    secondaryDepartment = "风湿免疫科",
                    prepAdvice = "急性扭伤 24h 内冰敷制动，减少爬楼深蹲。",
                    prepAdviceEn = "Ice and rest within 24h of sprain; avoid stairs and squats.",
                    symptoms = new List<SymptomOption>
                    {
                        new("上下楼梯膝痛/骨擦音", "Stair knee pain (Osteoarthritis)", "关节外科", "骨科", 16, false, 0, "膝盖痛", "楼梯", "关节炎", "knee pain"),
                        new("扭伤后肿胀/卡顿交锁", "Swelling / locking after twist (Meniscus)", "运动医学科", "关节外科", 18, false, 0, "半月板", "韧带", "扭伤", "卡顿", "meniscus", "sprain"),
                        new("膝关节红肿热痛（痛风/滑膜炎）", "Red hot swollen knee (Gout/Synovitis)", "风湿免疫科", "关节外科", 16, false, 0, "滑膜炎", "痛风", "积液", "gout")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "left_foot",
                    displayName = "左踝关节与足部",
                    englishName = "Left Ankle & Foot",
                    regionId = BodyRegionId.LeftLeg,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Joint,
                    objFileName = "LeftLeg_Foot",
                    explodeOffset = new Vector3(-0.12f, -0.04f, 0.12f),
                    description = "左踝关节、跟腱、足底筋膜及足趾。",
                    descriptionEn = "Left ankle, Achilles, plantar fascia, and toes.",
                    defaultDepartment = "足踝外科 / 骨科",
                    secondaryDepartment = "风湿免疫科 / 皮肤科",
                    prepAdvice = "大脚趾夜间剧痛红肿常见于痛风，可记录既往尿酸值。",
                    prepAdviceEn = "Sudden night big-toe pain suggests gout; bring prior uric acid labs.",
                    symptoms = new List<SymptomOption>
                    {
                        new("崴脚/踝关节扭伤肿痛", "Ankle sprain / swelling", "足踝外科", "运动医学科", 16, false, 0, "崴脚", "扭伤", "踝关节", "ankle", "sprain"),
                        new("大脚趾夜间剧痛红肿（痛风）", "Acute big-toe pain/redness (Gout)", "风湿免疫科", "内分泌科", 19, false, 0, "痛风", "大脚趾", "尿酸", "gout", "toe"),
                        new("晨起第一步足跟痛", "Morning heel pain (Plantar fasciitis)", "足踝外科", "骨科", 15, false, 0, "足跟痛", "脚后跟", "筋膜炎", "heel pain"),
                        new("甲沟红肿化脓/嵌甲", "Ingrown toenail / paronychia", "皮肤科", "普外科", 15, false, 0, "甲沟炎", "嵌甲", "脚趾甲", "ingrown")
                    }
                },

                // ================= RIGHT LEG (Unity X > 0, explode OUTWARD +X!) =================
                new AnatomicalPartInfo
                {
                    partId = "right_leg_skin",
                    displayName = "右下肢皮肤与浅表静脉",
                    englishName = "Right Leg Soft Tissue",
                    regionId = BodyRegionId.RightLeg,
                    layer = AnatomyLayerType.SurfaceSkin,
                    visualKind = TissueVisualKind.SkinShell,
                    objFileName = "RightLeg_SkinShell",
                    explodeOffset = new Vector3(0.22f, 0.0f, 0.18f),
                    description = "右下肢皮肤、肌肉与浅表静脉。",
                    descriptionEn = "Right leg skin, muscles, and superficial veins.",
                    defaultDepartment = "血管外科",
                    secondaryDepartment = "皮肤科 / 运动医学科",
                    prepAdvice = "小腿突发不对称肿痛勿按摩，尽快血管超声排查血栓。",
                    prepAdviceEn = "Do NOT massage sudden asymmetric calf swelling; get Doppler ultrasound.",
                    symptoms = new List<SymptomOption>
                    {
                        new("小腿静脉蚯蚓状迂曲", "Varicose veins on calf", "血管外科", "", 17, false, 0, "静脉曲张", "青筋", "varicose"),
                        new("单侧小腿突发肿胀压痛发热", "Sudden unilateral calf swelling (DVT)", "血管外科", "急诊科", 24, true, 0, "血栓", "单侧肿胀", "dvt"),
                        new("行走间歇性跛行/发凉", "Pain walking / cold foot", "血管外科", "脊柱外科", 16, false, 0, "跛行", "发凉", "claudication"),
                        new("下肢皮疹/湿疹/足癣", "Leg rash / athlete's foot", "皮肤科", "", 14, false, 0, "脚气", "皮疹", "湿疹", "rash")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "right_leg_bones",
                    displayName = "右下肢骨骼（股/胫腓骨）",
                    englishName = "Right Leg Bones",
                    regionId = BodyRegionId.RightLeg,
                    layer = AnatomyLayerType.Skeletal,
                    visualKind = TissueVisualKind.Bone,
                    objFileName = "RightLeg_Bones",
                    explodeOffset = new Vector3(0.24f, 0.0f, -0.10f),
                    description = "右下肢承重骨：股骨、胫骨与腓骨。",
                    descriptionEn = "Right femur, tibia, and fibula.",
                    defaultDepartment = "骨科（创伤骨科）",
                    secondaryDepartment = "急诊外科",
                    prepAdvice = "疑有骨折请勿负重，保持患肢稳定。",
                    prepAdviceEn = "Do not bear weight; keep the limb stabilized.",
                    symptoms = new List<SymptomOption>
                    {
                        new("外伤后剧痛不能站立", "Severe leg pain / unable to stand", "急诊骨科", "创伤骨科", 22, true, 0, "骨折", "不能走", "fracture"),
                        new("骨质疏松/骨深部痛", "Osteoporosis / deep bone pain", "骨科", "内分泌科", 14, false, 0, "骨质疏松", "骨痛", "osteoporosis")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "right_hip",
                    displayName = "右髋关节",
                    englishName = "Right Hip Joint",
                    regionId = BodyRegionId.RightLeg,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Joint,
                    objFileName = "RightLeg_Hip",
                    explodeOffset = new Vector3(0.12f, 0.08f, 0.04f),
                    description = "右侧骨盆髋臼与股骨头深层关节。",
                    descriptionEn = "Right acetabulum and femoral head joint.",
                    defaultDepartment = "关节外科（骨科）",
                    secondaryDepartment = "运动医学科",
                    prepAdvice = "老年人外伤后髋痛切忌强行搀扶行走。",
                    prepAdviceEn = "Avoid moving elderly patients with post-fall hip pain.",
                    symptoms = new List<SymptomOption>
                    {
                        new("腹股沟或臀深部痛/盘腿受限", "Groin/deep gluteal pain / stiff hip", "关节外科", "骨科", 17, false, 0, "髋关节", "股骨头", "hip pain"),
                        new("跌倒后髋部剧痛无法站立", "Hip pain after fall / cannot stand", "急诊骨科", "关节外科", 24, true, 0, "跌倒", "股骨颈", "fall")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "right_knee",
                    displayName = "右膝关节与半月板",
                    englishName = "Right Knee Joint",
                    regionId = BodyRegionId.RightLeg,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Joint,
                    objFileName = "RightLeg_Knee",
                    explodeOffset = new Vector3(0.12f, 0.0f, 0.08f),
                    description = "右膝滑膜、半月板及韧带结构。",
                    descriptionEn = "Right knee meniscus, synovium, and ligaments.",
                    defaultDepartment = "关节外科 / 运动医学科",
                    secondaryDepartment = "风湿免疫科",
                    prepAdvice = "避免剧烈跑跳深蹲，留意是否伴发热积液。",
                    prepAdviceEn = "Avoid running/squats; check for warmth or fluid buildup.",
                    symptoms = new List<SymptomOption>
                    {
                        new("上下楼梯膝痛（骨关节炎）", "Stair knee pain (Osteoarthritis)", "关节外科", "骨科", 16, false, 0, "膝盖痛", "楼梯", "knee pain"),
                        new("运动扭伤肿胀/卡顿", "Swelling / locking after twist", "运动医学科", "关节外科", 18, false, 0, "半月板", "韧带", "扭伤", "meniscus"),
                        new("膝关节红肿热痛（滑膜炎/痛风）", "Red hot swollen knee (Gout/Synovitis)", "风湿免疫科", "关节外科", 16, false, 0, "滑膜炎", "痛风", "gout")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "right_foot",
                    displayName = "右踝关节与足部",
                    englishName = "Right Ankle & Foot",
                    regionId = BodyRegionId.RightLeg,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Joint,
                    objFileName = "RightLeg_Foot",
                    explodeOffset = new Vector3(0.12f, -0.04f, 0.12f),
                    description = "右踝关节、跟腱、足底筋膜及足趾。",
                    descriptionEn = "Right ankle, Achilles, plantar fascia, and toes.",
                    defaultDepartment = "足踝外科 / 骨科",
                    secondaryDepartment = "风湿免疫科 / 皮肤科",
                    prepAdvice = "急性崴脚遵循休息、冰敷、加压、抬高原则（RICE）。",
                    prepAdviceEn = "For acute sprains follow RICE (Rest, Ice, Compression, Elevation).",
                    symptoms = new List<SymptomOption>
                    {
                        new("崴脚/踝关节扭伤肿痛", "Ankle sprain / swelling", "足踝外科", "运动医学科", 16, false, 0, "崴脚", "扭伤", "踝关节", "ankle"),
                        new("大脚趾剧痛红肿（痛风）", "Acute big-toe pain/redness (Gout)", "风湿免疫科", "内分泌科", 19, false, 0, "痛风", "大脚趾", "gout"),
                        new("晨起足跟刺痛", "Morning heel pain (Plantar fasciitis)", "足踝外科", "骨科", 15, false, 0, "足跟痛", "脚后跟", "heel pain"),
                        new("甲沟红肿化脓/嵌甲", "Ingrown toenail / paronychia", "皮肤科", "普外科", 15, false, 0, "甲沟炎", "嵌甲", "ingrown")
                    }
                }
            };
        }
    }
}
