using System;
using System.Collections.Generic;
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
        public string[] keywords;
        public string primaryDepartment;
        public string secondaryDepartment;
        public int weight = 10;
        public bool isRedFlag;

        public SymptomOption(string label, string primaryDept, string secondaryDept = "", int weight = 10, bool isRedFlag = false, params string[] keywords)
        {
            this.label = label;
            this.primaryDepartment = primaryDept;
            this.secondaryDepartment = secondaryDept;
            this.weight = weight;
            this.isRedFlag = isRedFlag;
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
        public string defaultDepartment;
        public string secondaryDepartment;
        public string prepAdvice;
        public List<SymptomOption> symptoms = new List<SymptomOption>();
    }

    [Serializable]
    public class BodyRegionInfo
    {
        public BodyRegionId regionId;
        public string displayName;
        public string subtitle;
        public Vector3 focusPoint;
        public float focusDistance;
        public Vector3 focusAngles;
    }

    /// <summary>
    /// Built-in clinical anatomy & triage mapping catalog.
    /// </summary>
    public static class AnatomyDatabase
    {
        public static readonly List<BodyRegionInfo> Regions = new List<BodyRegionInfo>
        {
            new BodyRegionInfo
            {
                regionId = BodyRegionId.HeadNeck,
                displayName = "头颈部",
                subtitle = "颅脑 · 五官 · 咽喉 · 颈椎",
                focusPoint = new Vector3(0f, 1.59f, 0f),
                focusDistance = 0.78f,
                focusAngles = new Vector3(14f, 18f, 0f)
            },
            new BodyRegionInfo
            {
                regionId = BodyRegionId.Thorax,
                displayName = "胸部",
                subtitle = "胸廓 · 心脏 · 肺与支气管",
                focusPoint = new Vector3(0f, 1.31f, 0f),
                focusDistance = 0.92f,
                focusAngles = new Vector3(12f, 14f, 0f)
            },
            new BodyRegionInfo
            {
                regionId = BodyRegionId.Abdomen,
                displayName = "腹部与盆腔",
                subtitle = "肝胆 · 胃 · 肠道 · 肾脏 · 盆腔",
                focusPoint = new Vector3(0f, 1.03f, 0f),
                focusDistance = 0.96f,
                focusAngles = new Vector3(14f, 16f, 0f)
            },
            new BodyRegionInfo
            {
                regionId = BodyRegionId.SpineBack,
                displayName = "脊柱与背部",
                subtitle = "胸腰椎 · 椎间盘 · 背肌",
                focusPoint = new Vector3(0f, 1.18f, -0.02f),
                focusDistance = 1.05f,
                focusAngles = new Vector3(14f, 152f, 0f)
            },
            new BodyRegionInfo
            {
                regionId = BodyRegionId.LeftArm,
                displayName = "左上肢",
                subtitle = "左肩 · 肱骨 · 左肘 · 左手腕",
                focusPoint = new Vector3(-0.22f, 1.14f, 0.01f),
                focusDistance = 0.95f,
                focusAngles = new Vector3(12f, -24f, 0f)
            },
            new BodyRegionInfo
            {
                regionId = BodyRegionId.RightArm,
                displayName = "右上肢",
                subtitle = "右肩 · 肱骨 · 右肘 · 右手腕",
                focusPoint = new Vector3(0.22f, 1.14f, 0.01f),
                focusDistance = 0.95f,
                focusAngles = new Vector3(12f, 24f, 0f)
            },
            new BodyRegionInfo
            {
                regionId = BodyRegionId.LeftLeg,
                displayName = "左下肢",
                subtitle = "左髋 · 股骨 · 左膝 · 左踝足",
                focusPoint = new Vector3(-0.11f, 0.48f, 0.02f),
                focusDistance = 1.15f,
                focusAngles = new Vector3(10f, -18f, 0f)
            },
            new BodyRegionInfo
            {
                regionId = BodyRegionId.RightLeg,
                displayName = "右下肢",
                subtitle = "右髋 · 股骨 · 右膝 · 右踝足",
                focusPoint = new Vector3(0.11f, 0.48f, 0.02f),
                focusDistance = 1.15f,
                focusAngles = new Vector3(10f, 18f, 0f)
            }
        };

        private static List<AnatomicalPartInfo> _parts;
        public static List<AnatomicalPartInfo> Parts => _parts ??= BuildParts();

        public static BodyRegionInfo GetRegion(BodyRegionId id)
        {
            return Regions.Find(r => r.regionId == id) ?? Regions[0];
        }

        public static List<AnatomicalPartInfo> GetPartsInRegion(BodyRegionId id)
        {
            return Parts.FindAll(p => p.regionId == id);
        }

        public static AnatomicalPartInfo GetPart(string partId)
        {
            return Parts.Find(p => p.partId == partId);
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
                    explodeOffset = new Vector3(0f, 0.04f, 0.24f),
                    description = "覆盖头面部与颈部的表层皮肤及浅表软组织。",
                    defaultDepartment = "皮肤科",
                    secondaryDepartment = "整形美容外科",
                    prepAdvice = "如有皮疹或外伤，建议保持患处清洁干燥，就诊前避免自行涂抹带颜色药膏。",
                    symptoms = new List<SymptomOption>
                    {
                        new("面部皮疹/红斑/瘙痒", "皮肤科", "变态反应科", 14, false, "皮疹", "红斑", "痒", "痘", "过敏"),
                        new("头皮肿块/外伤出血", "急诊外科", "普外科", 16, true, "外伤", "出血", "肿块", "裂伤"),
                        new("面部肿胀/局部麻木", "神经内科", "口腔颌面外科", 12, false, "肿胀", "麻木", "面瘫", "嘴歪"),
                        new("颈部淋巴结肿大/包块", "头颈外科", "普外科", 13, false, "淋巴结", "包块", "脖子肿"),
                        new("脱发/头皮屑异常增多", "皮肤科", "", 11, false, "脱发", "掉发", "头皮")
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
                    explodeOffset = new Vector3(-0.22f, 0.02f, 0.04f),
                    description = "保护脑组织的颅骨、颞颌关节以及支撑头部的7节颈椎。",
                    defaultDepartment = "骨科（脊柱外科）",
                    secondaryDepartment = "神经外科",
                    prepAdvice = "如近期有撞击伤或颈部剧痛，注意制动保护颈部，携带既往X光/CT片就诊。",
                    symptoms = new List<SymptomOption>
                    {
                        new("颈部僵硬/酸痛伴手臂麻木", "脊柱外科", "骨科", 15, false, "颈椎", "脖子痛", "手麻", "僵硬"),
                        new("头部外伤/撞击后骨痛", "神经外科", "急诊外科", 18, true, "撞击", "外伤", "骨折", "颅骨"),
                        new("张口弹响/颞颌关节痛", "口腔颌面外科", "口腔科", 15, false, "张口", "下巴", "颞颌", "咬合痛"),
                        new("牙痛/牙龈肿痛", "口腔科", "", 16, false, "牙痛", "牙龈", "蛀牙", "智齿")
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
                    explodeOffset = new Vector3(0.22f, 0.08f, 0.0f),
                    description = "主管感觉、运动、语言与意识的大脑半球及小脑。",
                    defaultDepartment = "神经内科",
                    secondaryDepartment = "神经外科",
                    prepAdvice = "记录头痛发作频率、持续时间及伴随症状；若突发剧烈头痛或肢体无力请立即急诊。",
                    symptoms = new List<SymptomOption>
                    {
                        new("反复头痛/偏头痛", "神经内科", "疼痛科", 14, false, "头痛", "偏头痛", "太阳穴"),
                        new("头晕/眩晕/视物旋转", "神经内科", "耳鼻咽喉科", 13, false, "头晕", "眩晕", "天旋地转"),
                        new("突发剧烈炸裂样头痛伴呕吐", "急诊科", "神经外科", 25, true, "剧烈头痛", "炸裂", "喷射性呕吐"),
                        new("突发口角歪斜/一侧肢体无力/言语不清", "急诊科（卒中中心）", "神经内科", 30, true, "言语不清", "无力", "偏瘫", "中风"),
                        new("失眠/记忆力明显减退", "神经内科", "精神心理科", 11, false, "失眠", "健忘", "记忆")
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
                    explodeOffset = new Vector3(0.08f, 0.04f, 0.14f),
                    description = "视觉器官，包含角膜、晶状体、视网膜及眼周组织。",
                    defaultDepartment = "眼科",
                    secondaryDepartment = "神经内科",
                    prepAdvice = "就诊前请取下隐形眼镜；如出现急性眼痛伴视力骤降需尽快排查青光眼或眼底病变。",
                    symptoms = new List<SymptomOption>
                    {
                        new("眼红/眼痒/分泌物增多", "眼科", "", 15, false, "眼红", "眼痒", "眼屎", "结膜"),
                        new("视物模糊/视力下降/重影", "眼科", "神经内科", 14, false, "模糊", "看不清", "重影", "飞蚊"),
                        new("突发剧烈眼胀痛伴头痛恶心", "眼科急诊", "急诊科", 22, true, "眼痛", "眼胀", "青光眼"),
                        new("眼干涩/视疲劳", "眼科", "", 13, false, "眼干", "酸胀", "流泪")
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
                    explodeOffset = new Vector3(-0.08f, -0.05f, 0.14f),
                    description = "包含鼻腔鼻窦、双耳、咽喉及上段气管通道。",
                    defaultDepartment = "耳鼻咽喉头颈外科",
                    secondaryDepartment = "呼吸内科",
                    prepAdvice = "如有咽喉异物卡顿或呼吸不畅请勿强行吞咽食物，尽快到耳鼻喉急诊处理。",
                    symptoms = new List<SymptomOption>
                    {
                        new("鼻塞/流涕/打喷嚏/嗅觉减退", "耳鼻咽喉科", "变态反应科", 15, false, "鼻塞", "流鼻涕", "鼻炎", "喷嚏"),
                        new("咽喉肿痛/声音嘶哑/吞咽痛", "耳鼻咽喉科", "呼吸内科", 14, false, "喉咙痛", "咽痛", "沙哑", "扁桃体"),
                        new("耳鸣/耳痛/听力下降", "耳鼻咽喉科", "", 16, false, "耳鸣", "耳痛", "聋", "中耳"),
                        new("反复鼻出血", "耳鼻咽喉科", "血液内科", 14, false, "流鼻血", "鼻出血"),
                        new("甲状腺区肿大/心慌手抖", "内分泌科", "甲状腺外科", 15, false, "甲状腺", "脖子粗", "甲亢")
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
                    explodeOffset = new Vector3(0f, 0.0f, 0.28f),
                    description = "胸部表面皮肤、皮下组织及乳腺体表区域。",
                    defaultDepartment = "皮肤科",
                    secondaryDepartment = "乳腺外科 / 普外科",
                    prepAdvice = "如发现乳房无痛性肿块或带状分布的水疱刺痛，建议及时专科检查。",
                    symptoms = new List<SymptomOption>
                    {
                        new("胸壁单侧成簇水疱/针刺样疼痛", "皮肤科", "疼痛科", 16, false, "水疱", "带状疱疹", "刺痛"),
                        new("乳房肿块/胀痛/乳头溢液", "乳腺外科", "普外科", 18, false, "乳房", "乳腺", "肿块", "溢液"),
                        new("胸壁皮肤红肿/皮疹", "皮肤科", "", 13, false, "红肿", "皮疹", "瘙痒")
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
                    explodeOffset = new Vector3(-0.18f, 0.02f, 0.06f),
                    description = "由胸骨、12对肋骨及锁骨构成的骨性胸廓。",
                    defaultDepartment = "胸外科",
                    secondaryDepartment = "骨科",
                    prepAdvice = "胸部外伤或呼吸时局部肋骨剧痛建议查胸部CT排除肋骨骨折或气胸。",
                    symptoms = new List<SymptomOption>
                    {
                        new("胸部撞击伤/按压或深呼吸肋骨痛", "胸外科", "急诊外科", 17, false, "肋骨痛", "撞伤", "骨折", "胸骨"),
                        new("肋软骨局部压痛/活动牵扯痛", "胸外科", "疼痛科", 14, false, "肋软骨", "压痛", "岔气"),
                        new("锁骨区域疼痛/畸形", "骨科", "创伤骨科", 15, false, "锁骨")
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
                    explodeOffset = new Vector3(0.14f, -0.02f, 0.14f),
                    description = "位于胸腔中纵隔偏左的血液循环核心泵器官及大血管。",
                    defaultDepartment = "心血管内科",
                    secondaryDepartment = "心脏外科",
                    prepAdvice = "请尽量静坐休息，避免剧烈活动；胸痛持续不缓解伴大汗必须立即就近急诊！",
                    symptoms = new List<SymptomOption>
                    {
                        new("心悸/心慌/心跳漏拍或过快", "心血管内科", "", 16, false, "心悸", "心慌", "心动过速", "早搏"),
                        new("胸闷/活动后气短乏力", "心血管内科", "呼吸内科", 14, false, "胸闷", "气短", "乏力"),
                        new("胸骨后压榨性疼痛/向左肩臂放射伴大汗", "急诊科（胸痛中心）", "心血管内科", 30, true, "压榨", "心绞痛", "胸痛", "左肩放射", "大汗"),
                        new("血压显著升高伴头晕胸闷", "心血管内科", "高血压门诊", 15, false, "高血压", "血压高"),
                        new("突发晕厥/黑矇", "急诊科", "心血管内科", 24, true, "晕厥", "晕倒", "黑矇")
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
                    explodeOffset = new Vector3(0.16f, 0.06f, -0.04f),
                    description = "负责气体交换的左右肺组织及下呼吸道。",
                    defaultDepartment = "呼吸与危重症医学科",
                    secondaryDepartment = "胸外科",
                    prepAdvice = "佩戴口罩就诊，留意是否有发热、痰液颜色改变或血氧下降。",
                    symptoms = new List<SymptomOption>
                    {
                        new("咳嗽/咳痰/咽痒", "呼吸与危重症医学科", "发热门诊", 15, false, "咳嗽", "咳痰", "干咳", "肺炎"),
                        new("喘息/哮鸣音/呼气费力", "呼吸与危重症医学科", "", 16, false, "喘息", "哮喘", "呼吸音"),
                        new("发热伴胸痛/深吸气加重", "呼吸与危重症医学科", "感染科", 15, false, "发烧", "胸膜炎", "吸气痛"),
                        new("突发严重呼吸困难/口唇发紫/咯血", "急诊科", "呼吸与危重症医学科", 28, true, "呼吸困难", "憋气", "咯血", "发紫"),
                        new("体检发现肺结节", "胸外科", "呼吸内科", 15, false, "肺结节", "结节")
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
                    explodeOffset = new Vector3(0f, 0f, 0.28f),
                    description = "腹部前外侧皮肤、腹壁肌肉筋膜及腹股沟体表区。",
                    defaultDepartment = "普通外科（胃肠/疝外科）",
                    secondaryDepartment = "皮肤科",
                    prepAdvice = "若腹部或腹股沟出现可复性包块且突然不能回纳伴剧痛，需立即急诊排除嵌顿疝。",
                    symptoms = new List<SymptomOption>
                    {
                        new("腹部/腹股沟站立鼓起包块", "普通外科（疝外科）", "", 16, false, "疝气", "腹股沟", "鼓包"),
                        new("腹部皮肤皮疹/瘙痒/水疱", "皮肤科", "", 14, false, "皮疹", "瘙痒", "湿疹"),
                        new("腹壁外伤/手术切口红肿渗液", "普通外科", "急诊外科", 15, false, "切口", "红肿", "渗液")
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
                    explodeOffset = new Vector3(0.22f, 0.06f, 0.08f),
                    description = "位于右上腹肋缘下的代谢与解毒器官肝脏及胆囊。",
                    defaultDepartment = "肝胆外科",
                    secondaryDepartment = "消化内科 / 感染科",
                    prepAdvice = "肝胆超声及肝功能采血需保持空腹8小时以上。",
                    symptoms = new List<SymptomOption>
                    {
                        new("右上腹隐痛或阵发性绞痛", "肝胆外科", "消化内科", 17, false, "右上腹", "胆囊", "绞痛", "肝区痛"),
                        new("进食油腻后腹胀/恶心厌油", "肝胆外科", "消化内科", 15, false, "厌油", "油腻", "胆结石"),
                        new("皮肤/巩膜发黄（黄疸）/尿色深黄", "消化内科", "肝胆外科", 19, true, "黄疸", "发黄", "巩膜黄"),
                        new("右上腹剧痛伴高热寒战", "急诊外科", "肝胆外科", 24, true, "高热", "寒战", "胆管炎"),
                        new("转氨酶升高/脂肪肝/乙肝复查", "感染科（肝病门诊）", "消化内科", 15, false, "转氨酶", "脂肪肝", "乙肝")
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
                    explodeOffset = new Vector3(-0.22f, 0.06f, 0.12f),
                    description = "位于中上腹偏左的消化器官胃与十二指肠。",
                    defaultDepartment = "消化内科",
                    secondaryDepartment = "胃肠外科",
                    prepAdvice = "如需行胃镜检查或碳13呼气试验，请提前空腹；呕血或黑便请立即急诊。",
                    symptoms = new List<SymptomOption>
                    {
                        new("中上腹烧灼痛/饥饿痛或餐后痛", "消化内科", "", 16, false, "胃痛", "上腹痛", "烧心", "胃炎"),
                        new("反酸/嗳气/早饱/恶心", "消化内科", "", 15, false, "反酸", "嗳气", "打嗝", "胃胀"),
                        new("呕血或解柏油样黑便", "急诊内科", "消化内科", 28, true, "呕血", "黑便", "消化道出血"),
                        new("突发上腹刀割样剧痛/腹部僵硬", "急诊外科", "胃肠外科", 28, true, "刀割", "板状腹", "穿孔")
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
                    explodeOffset = new Vector3(0.0f, -0.02f, 0.16f),
                    description = "小肠、结直肠及位于右下腹的盲肠与阑尾。",
                    defaultDepartment = "消化内科",
                    secondaryDepartment = "胃肠外科 / 肛肠科",
                    prepAdvice = "急性腹痛未明确原因前切忌随意服用强效止痛药以免掩盖病情。",
                    symptoms = new List<SymptomOption>
                    {
                        new("腹泻/水样便/粘液脓血便", "消化内科", "肠道门诊", 16, false, "腹泻", "拉肚子", "稀便"),
                        new("转移性右下腹痛（先脐周后右下腹）", "急诊外科", "胃肠外科", 22, true, "右下腹", "阑尾", "转移性"),
                        new("腹胀/停止排气排便伴剧烈腹痛", "急诊外科", "胃肠外科", 25, true, "肠梗阻", "不排气", "剧烈腹痛"),
                        new("长期便秘/大便习惯改变/便血", "胃肠外科", "肛肠科", 16, false, "便秘", "便血", "痔疮")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "organ_kidneys",
                    displayName = "双侧肾脏与输尿管（腰腹深层）",
                    englishName = "Kidneys & Ureters",
                    regionId = BodyRegionId.Abdomen,
                    layer = AnatomyLayerType.DeepOrgan,
                    visualKind = TissueVisualKind.Kidney,
                    objFileName = "Organ_Kidneys",
                    explodeOffset = new Vector3(-0.20f, 0.02f, -0.14f),
                    description = "位于腹膜后脊柱两侧的泌尿系统核心脏器。",
                    defaultDepartment = "泌尿外科",
                    secondaryDepartment = "肾内科",
                    prepAdvice = "建议留取晨起清洁中段尿以备尿常规检查。",
                    symptoms = new List<SymptomOption>
                    {
                        new("腰部突发剧烈绞痛并向会阴放射", "泌尿外科", "急诊科", 20, true, "肾绞痛", "结石", "放射痛"),
                        new("肉眼血尿/尿液泡沫增多", "肾内科", "泌尿外科", 17, false, "血尿", "泡沫尿", "蛋白尿"),
                        new("晨起眼睑或双下肢水肿", "肾内科", "", 16, false, "水肿", "浮肿", "肾炎"),
                        new("腰酸胀伴尿频尿急发热", "泌尿外科", "肾内科", 15, false, "尿频", "发烧", "肾盂")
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
                    explodeOffset = new Vector3(0.20f, -0.10f, 0.06f),
                    description = "骨盆底及下腹膀胱、生殖系统所在盆腔区域。",
                    defaultDepartment = "泌尿外科",
                    secondaryDepartment = "妇科 / 男科",
                    prepAdvice = "盆腔超声通常需要适当憋尿，就诊前可适量饮水。",
                    symptoms = new List<SymptomOption>
                    {
                        new("尿频/尿急/尿痛/排尿困难", "泌尿外科", "", 17, false, "尿痛", "尿急", "尿路感染", "前列腺"),
                        new("女性下腹坠痛/月经异常/异常出血", "妇科", "", 18, false, "月经", "痛经", "白带", "妇科"),
                        new("停经后突发下腹撕裂样剧痛", "急诊科（妇产急诊）", "妇科", 28, true, "停经", "撕裂", "宫外孕"),
                        new("骨盆或髋骶部外伤疼痛", "骨科", "急诊外科", 15, false, "骨盆", "屁股痛")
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
                    description = "由胸椎、腰椎、椎间盘及脊髓神经根组成的躯干中轴支柱。",
                    defaultDepartment = "脊柱外科（骨科）",
                    secondaryDepartment = "疼痛科 / 康复医学科",
                    prepAdvice = "尽量平卧硬板床休息，避免弯腰负重；如出现大小便失禁或双腿无力请立即急诊。",
                    symptoms = new List<SymptomOption>
                    {
                        new("慢性腰痛/弯腰或久坐后加重", "脊柱外科", "康复医学科", 15, false, "腰痛", "腰肌劳损", "后背痛"),
                        new("腰痛伴一侧臀部及下肢放射性麻痛", "脊柱外科", "疼痛科", 18, false, "腰椎间盘", "坐骨神经", "腿麻"),
                        new("外伤后脊柱剧痛/下肢感觉减退", "急诊外科", "脊柱外科", 28, true, "脊髓", "骨折", "不能动"),
                        new("背部脊柱侧弯/姿势异常", "脊柱外科", "康复医学科", 14, false, "侧弯", "驼背")
                    }
                },

                // ================= LEFT ARM =================
                new AnatomicalPartInfo
                {
                    partId = "left_arm_skin",
                    displayName = "左上肢皮肤与肌肉软组织",
                    englishName = "Left Arm Soft Tissue",
                    regionId = BodyRegionId.LeftArm,
                    layer = AnatomyLayerType.SurfaceSkin,
                    visualKind = TissueVisualKind.SkinShell,
                    objFileName = "LeftArm_SkinShell",
                    explodeOffset = new Vector3(0.20f, 0.02f, 0.12f),
                    description = "左侧上臂、前臂肌肉筋膜与体表皮肤。",
                    defaultDepartment = "皮肤科",
                    secondaryDepartment = "运动医学科 / 普外科",
                    prepAdvice = "如左臂发麻伴胸闷胸痛，需警惕心脏牵涉痛。",
                    symptoms = new List<SymptomOption>
                    {
                        new("手臂皮肤红斑/湿疹/瘙痒", "皮肤科", "", 15, false, "皮疹", "湿疹", "过敏", "痒"),
                        new("肌肉拉伤/局部淤青酸痛", "运动医学科", "骨科", 14, false, "拉伤", "淤青", "肌肉痛"),
                        new("左臂放射性麻木伴胸闷", "心血管内科", "神经内科", 20, true, "放射", "胸闷", "左臂麻")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "left_arm_bones",
                    displayName = "左上肢骨骼（肱骨/尺桡骨）",
                    englishName = "Left Arm Bones",
                    regionId = BodyRegionId.LeftArm,
                    layer = AnatomyLayerType.Skeletal,
                    visualKind = TissueVisualKind.Bone,
                    objFileName = "LeftArm_Bones",
                    explodeOffset = new Vector3(0.28f, -0.02f, -0.08f),
                    description = "左上肢长骨支架，包含肱骨、桡骨与尺骨。",
                    defaultDepartment = "骨科（创伤骨科）",
                    secondaryDepartment = "急诊外科",
                    prepAdvice = "疑似骨折请使用夹板或三角巾临时悬吊固定，勿强行揉按。",
                    symptoms = new List<SymptomOption>
                    {
                        new("跌倒撞击后上肢剧痛/畸形/无法抬举", "急诊外科", "创伤骨科", 22, true, "骨折", "畸形", "摔伤"),
                        new("骨深部隐痛/夜间痛", "骨科", "", 14, false, "骨痛", "夜间痛")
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
                    explodeOffset = new Vector3(0.16f, 0.14f, 0.0f),
                    description = "活动度最大的球窝关节，周围有肩袖肌群稳定。",
                    defaultDepartment = "运动医学科 / 关节外科",
                    secondaryDepartment = "骨科 / 康复医学科",
                    prepAdvice = "肩部外伤脱位切勿自行强力复位。",
                    symptoms = new List<SymptomOption>
                    {
                        new("抬肩受限/夜间侧卧肩痛（肩周炎/肩袖）", "运动医学科", "骨科", 16, false, "肩周炎", "肩袖", "抬不起"),
                        new("肩部脱位/方肩畸形", "急诊骨科", "关节外科", 22, true, "脱臼", "脱位")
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
                    explodeOffset = new Vector3(0.22f, 0.02f, 0.04f),
                    description = "连接上臂与前臂的屈伸与旋转关节。",
                    defaultDepartment = "骨科 / 运动医学科",
                    secondaryDepartment = "康复医学科",
                    prepAdvice = "肘关节内侧或外侧压痛多与肌腱劳损（网球肘/高尔夫球肘）相关。",
                    symptoms = new List<SymptomOption>
                    {
                        new("肘外侧拧毛巾/提重物疼痛（网球肘）", "运动医学科", "骨科", 16, false, "网球肘", "肘痛"),
                        new("肘部肿胀/屈伸卡顿", "骨科", "风湿免疫科", 14, false, "肘肿", "卡顿")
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
                    explodeOffset = new Vector3(0.24f, -0.10f, 0.08f),
                    description = "精密抓握关节结构，包含腕管、掌骨及指间关节。",
                    defaultDepartment = "手外科 / 骨科",
                    secondaryDepartment = "风湿免疫科",
                    prepAdvice = "如双手指关节对称性晨僵肿痛，建议加查风湿免疫指标。",
                    symptoms = new List<SymptomOption>
                    {
                        new("手腕大拇指侧疼痛/腱鞘炎弹响", "手外科", "骨科", 16, false, "腱鞘炎", "腕痛", "妈妈手"),
                        new("手指麻木/夜间麻醒（腕管综合征）", "手外科", "神经内科", 15, false, "手麻", "腕管"),
                        new("多指关节对称肿痛/晨僵", "风湿免疫科", "骨科", 17, false, "晨僵", "类风湿", "指关节")
                    }
                },

                // ================= RIGHT ARM =================
                new AnatomicalPartInfo
                {
                    partId = "right_arm_skin",
                    displayName = "右上肢皮肤与肌肉软组织",
                    englishName = "Right Arm Soft Tissue",
                    regionId = BodyRegionId.RightArm,
                    layer = AnatomyLayerType.SurfaceSkin,
                    visualKind = TissueVisualKind.SkinShell,
                    objFileName = "RightArm_SkinShell",
                    explodeOffset = new Vector3(-0.20f, 0.02f, 0.12f),
                    description = "右侧上臂、前臂肌肉筋膜与体表皮肤。",
                    defaultDepartment = "皮肤科",
                    secondaryDepartment = "运动医学科 / 普外科",
                    prepAdvice = "局部外伤或感染红肿热痛请及时清创换药。",
                    symptoms = new List<SymptomOption>
                    {
                        new("手臂皮肤红斑/湿疹/瘙痒", "皮肤科", "", 15, false, "皮疹", "湿疹", "痒"),
                        new("肌肉拉伤/局部淤青酸痛", "运动医学科", "骨科", 14, false, "拉伤", "肌肉痛"),
                        new("皮下红肿热痛/脓肿或外伤", "普外科", "急诊外科", 16, false, "脓肿", "割伤", "感染")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "right_arm_bones",
                    displayName = "右上肢骨骼（肱骨/尺桡骨）",
                    englishName = "Right Arm Bones",
                    regionId = BodyRegionId.RightArm,
                    layer = AnatomyLayerType.Skeletal,
                    visualKind = TissueVisualKind.Bone,
                    objFileName = "RightArm_Bones",
                    explodeOffset = new Vector3(-0.28f, -0.02f, -0.08f),
                    description = "右上肢长骨支架，包含肱骨、桡骨与尺骨。",
                    defaultDepartment = "骨科（创伤骨科）",
                    secondaryDepartment = "急诊外科",
                    prepAdvice = "外伤疑有骨折时请及时制动并拍片确诊。",
                    symptoms = new List<SymptomOption>
                    {
                        new("跌倒撞击后上肢剧痛/畸形/无法抬举", "急诊外科", "创伤骨科", 22, true, "骨折", "畸形", "摔伤"),
                        new("骨深部隐痛/活动受限", "骨科", "", 14, false, "骨痛")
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
                    explodeOffset = new Vector3(-0.16f, 0.14f, 0.0f),
                    description = "右肩球窝关节及肩袖稳定肌群。",
                    defaultDepartment = "运动医学科 / 关节外科",
                    secondaryDepartment = "骨科",
                    prepAdvice = "右肩痛若同时伴随右上腹绞痛或恶心，需留意胆囊疾病的放射痛。",
                    symptoms = new List<SymptomOption>
                    {
                        new("抬肩受限/夜间侧卧肩痛（肩周炎/肩袖）", "运动医学科", "骨科", 16, false, "肩周炎", "肩袖", "肩痛"),
                        new("肩部脱位/剧痛无法活动", "急诊骨科", "关节外科", 22, true, "脱臼", "脱位")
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
                    explodeOffset = new Vector3(-0.22f, 0.02f, 0.04f),
                    description = "右肘屈伸与前臂旋转关节。",
                    defaultDepartment = "骨科 / 运动医学科",
                    secondaryDepartment = "康复医学科",
                    prepAdvice = "减少反复用力屈伸腕肘动作，必要时佩戴护肘。",
                    symptoms = new List<SymptomOption>
                    {
                        new("肘外侧拧物/用鼠标酸痛（网球肘）", "运动医学科", "骨科", 16, false, "网球肘", "鼠标手", "肘痛"),
                        new("肘部肿胀/活动卡顿", "骨科", "风湿免疫科", 14, false, "肘肿", "卡顿")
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
                    explodeOffset = new Vector3(-0.24f, -0.10f, 0.08f),
                    description = "右手腕管、掌骨及手指关节。",
                    defaultDepartment = "手外科 / 骨科",
                    secondaryDepartment = "风湿免疫科",
                    prepAdvice = "手部锐器切割伤需注意检查肌腱与神经感觉功能。",
                    symptoms = new List<SymptomOption>
                    {
                        new("手腕疼痛/弹响指/腱鞘炎", "手外科", "骨科", 16, false, "腱鞘炎", "腕痛", "弹响"),
                        new("手指麻木/握力下降", "手外科", "神经内科", 15, false, "手麻", "腕管"),
                        new("指关节对称肿痛/晨僵", "风湿免疫科", "骨科", 17, false, "晨僵", "类风湿")
                    }
                },

                // ================= LEFT LEG =================
                new AnatomicalPartInfo
                {
                    partId = "left_leg_skin",
                    displayName = "左下肢皮肤、肌肉与浅表静脉",
                    englishName = "Left Leg Soft Tissue",
                    regionId = BodyRegionId.LeftLeg,
                    layer = AnatomyLayerType.SurfaceSkin,
                    visualKind = TissueVisualKind.SkinShell,
                    objFileName = "LeftLeg_SkinShell",
                    explodeOffset = new Vector3(0.18f, 0.0f, 0.14f),
                    description = "左下肢皮肤、股四头肌/腓肠肌及大隐静脉浅表血管。",
                    defaultDepartment = "血管外科",
                    secondaryDepartment = "皮肤科 / 运动医学科",
                    prepAdvice = "如单侧小腿突发明显肿胀发硬伴疼痛，切勿按摩，需立即排查下肢深静脉血栓！",
                    symptoms = new List<SymptomOption>
                    {
                        new("小腿血管蚯蚓状迂曲扩张（静脉曲张）", "血管外科", "", 17, false, "静脉曲张", "青筋", "蚯蚓"),
                        new("单侧小腿突发肿胀压痛/皮肤发红发热", "血管外科", "急诊科", 24, true, "血栓", "单侧肿胀", "小腿肿"),
                        new("行走一段路后小腿酸痛乏力（间歇性跛行）", "血管外科", "脊柱外科", 16, false, "跛行", "发凉", "脉管"),
                        new("下肢皮肤皮疹/足癣/瘙痒", "皮肤科", "", 14, false, "脚气", "足癣", "皮疹", "湿疹")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "left_leg_bones",
                    displayName = "左下肢骨骼（股骨/胫腓骨）",
                    englishName = "Left Leg Bones",
                    regionId = BodyRegionId.LeftLeg,
                    layer = AnatomyLayerType.Skeletal,
                    visualKind = TissueVisualKind.Bone,
                    objFileName = "LeftLeg_Bones",
                    explodeOffset = new Vector3(0.24f, 0.0f, -0.08f),
                    description = "左下肢承重长骨：股骨、胫骨与腓骨。",
                    defaultDepartment = "骨科（创伤骨科）",
                    secondaryDepartment = "急诊外科",
                    prepAdvice = "下肢承重骨疑有骨折时切勿站立负重行走。",
                    symptoms = new List<SymptomOption>
                    {
                        new("外伤后大腿/小腿剧痛不能站立", "急诊骨科", "创伤骨科", 22, true, "骨折", "不能走", "摔伤"),
                        new("骨质疏松/下肢骨隐痛", "骨科", "内分泌科", 14, false, "骨质疏松", "骨痛")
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
                    explodeOffset = new Vector3(0.16f, 0.10f, 0.02f),
                    description = "连接骨盆与股骨头的深层承重关节。",
                    defaultDepartment = "关节外科（骨科）",
                    secondaryDepartment = "运动医学科",
                    prepAdvice = "老年人跌倒后髋部疼痛、患肢缩短外旋需警惕股骨颈骨折。",
                    symptoms = new List<SymptomOption>
                    {
                        new("腹股沟或臀深部疼痛/盘腿受限", "关节外科", "骨科", 17, false, "髋关节", "股骨头", "腹股沟痛"),
                        new("老年人跌倒后髋部剧痛无法站立", "急诊骨科", "关节外科", 24, true, "跌倒", "股骨颈")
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
                    explodeOffset = new Vector3(0.18f, 0.0f, 0.10f),
                    description = "人体最大最复杂的承重屈伸关节，含半月板及前后交叉韧带。",
                    defaultDepartment = "关节外科 / 运动医学科",
                    secondaryDepartment = "风湿免疫科",
                    prepAdvice = "尽量减少上下楼梯及深蹲动作；急诊扭伤后24小时内可适当冰敷制动。",
                    symptoms = new List<SymptomOption>
                    {
                        new("上下楼梯膝盖疼痛/骨擦音（骨关节炎）", "关节外科", "骨科", 16, false, "膝盖痛", "楼梯", "关节炎"),
                        new("运动扭伤后膝关节肿胀/卡顿交锁（半月板/韧带）", "运动医学科", "关节外科", 18, false, "半月板", "韧带", "扭伤", "卡顿"),
                        new("膝关节红肿热痛（痛风/滑膜炎）", "风湿免疫科", "关节外科", 16, false, "滑膜炎", "痛风", "积液")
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
                    explodeOffset = new Vector3(0.18f, -0.04f, 0.14f),
                    description = "左踝关节、跟腱、足底筋膜及足趾关节。",
                    defaultDepartment = "足踝外科 / 骨科",
                    secondaryDepartment = "风湿免疫科 / 皮肤科",
                    prepAdvice = "第一跖趾关节夜间突发剧痛红肿是痛风常见表现，就诊前可记录尿酸史。",
                    symptoms = new List<SymptomOption>
                    {
                        new("崴脚/踝关节扭伤肿痛", "足踝外科", "运动医学科", 16, false, "崴脚", "扭伤", "踝关节"),
                        new("大脚趾关节夜间突发剧痛红肿（痛风）", "风湿免疫科", "内分泌科", 19, false, "痛风", "大脚趾", "尿酸"),
                        new("晨起第一步足跟痛（足底筋膜炎）", "足踝外科", "骨科", 15, false, "足跟痛", "脚后跟", "筋膜炎"),
                        new("甲沟红肿化脓/嵌甲", "皮肤科", "普外科", 15, false, "甲沟炎", "嵌甲", "脚趾甲")
                    }
                },

                // ================= RIGHT LEG =================
                new AnatomicalPartInfo
                {
                    partId = "right_leg_skin",
                    displayName = "右下肢皮肤、肌肉与浅表静脉",
                    englishName = "Right Leg Soft Tissue",
                    regionId = BodyRegionId.RightLeg,
                    layer = AnatomyLayerType.SurfaceSkin,
                    visualKind = TissueVisualKind.SkinShell,
                    objFileName = "RightLeg_SkinShell",
                    explodeOffset = new Vector3(-0.18f, 0.0f, 0.14f),
                    description = "右下肢皮肤、肌肉群与浅表血管。",
                    defaultDepartment = "血管外科",
                    secondaryDepartment = "皮肤科 / 运动医学科",
                    prepAdvice = "若小腿突发不对称肿胀疼痛，请避免按揉并尽快血管超声排查血栓。",
                    symptoms = new List<SymptomOption>
                    {
                        new("小腿血管蚯蚓状迂曲扩张（静脉曲张）", "血管外科", "", 17, false, "静脉曲张", "青筋"),
                        new("单侧小腿突发肿胀压痛/发红发热", "血管外科", "急诊科", 24, true, "血栓", "单侧肿胀"),
                        new("行走乏力间歇性跛行/足部发凉", "血管外科", "脊柱外科", 16, false, "跛行", "发凉"),
                        new("下肢皮疹/湿疹/足癣", "皮肤科", "", 14, false, "脚气", "皮疹", "湿疹")
                    }
                },
                new AnatomicalPartInfo
                {
                    partId = "right_leg_bones",
                    displayName = "右下肢骨骼（股骨/胫腓骨）",
                    englishName = "Right Leg Bones",
                    regionId = BodyRegionId.RightLeg,
                    layer = AnatomyLayerType.Skeletal,
                    visualKind = TissueVisualKind.Bone,
                    objFileName = "RightLeg_Bones",
                    explodeOffset = new Vector3(-0.24f, 0.0f, -0.08f),
                    description = "右下肢承重长骨：股骨、胫骨与腓骨。",
                    defaultDepartment = "骨科（创伤骨科）",
                    secondaryDepartment = "急诊外科",
                    prepAdvice = "疑有骨折请勿负重，保持患肢稳定。",
                    symptoms = new List<SymptomOption>
                    {
                        new("外伤后大腿/小腿剧痛不能站立", "急诊骨科", "创伤骨科", 22, true, "骨折", "不能走"),
                        new("骨质疏松/下肢骨深部痛", "骨科", "内分泌科", 14, false, "骨质疏松", "骨痛")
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
                    explodeOffset = new Vector3(-0.16f, 0.10f, 0.02f),
                    description = "右侧骨盆髋臼与股骨头深层关节。",
                    defaultDepartment = "关节外科（骨科）",
                    secondaryDepartment = "运动医学科",
                    prepAdvice = "老年人外伤后髋部痛切忌强行搀扶行走。",
                    symptoms = new List<SymptomOption>
                    {
                        new("腹股沟或臀深部疼痛/盘腿受限", "关节外科", "骨科", 17, false, "髋关节", "股骨头"),
                        new("跌倒后髋部剧痛无法站立", "急诊骨科", "关节外科", 24, true, "跌倒", "股骨颈")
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
                    explodeOffset = new Vector3(-0.18f, 0.0f, 0.10f),
                    description = "右膝滑膜、半月板及韧带关节结构。",
                    defaultDepartment = "关节外科 / 运动医学科",
                    secondaryDepartment = "风湿免疫科",
                    prepAdvice = "避免剧烈跑跳及深蹲，注意观察是否伴随关节发热积液。",
                    symptoms = new List<SymptomOption>
                    {
                        new("上下楼梯膝盖疼痛（骨关节炎）", "关节外科", "骨科", 16, false, "膝盖痛", "楼梯"),
                        new("运动扭伤后膝关节肿胀/卡顿", "运动医学科", "关节外科", 18, false, "半月板", "韧带", "扭伤"),
                        new("膝关节红肿热痛（滑膜炎/痛风）", "风湿免疫科", "关节外科", 16, false, "滑膜炎", "痛风")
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
                    explodeOffset = new Vector3(-0.18f, -0.04f, 0.14f),
                    description = "右踝关节、跟腱、足底筋膜及足趾。",
                    defaultDepartment = "足踝外科 / 骨科",
                    secondaryDepartment = "风湿免疫科 / 皮肤科",
                    prepAdvice = "急性崴脚早期遵循休息、冰敷、加压、抬高原则，拍片排除撕脱骨折。",
                    symptoms = new List<SymptomOption>
                    {
                        new("崴脚/踝关节扭伤肿痛", "足踝外科", "运动医学科", 16, false, "崴脚", "扭伤", "踝关节"),
                        new("大脚趾突发剧痛红肿（痛风）", "风湿免疫科", "内分泌科", 19, false, "痛风", "大脚趾"),
                        new("晨起足跟刺痛（足底筋膜炎）", "足踝外科", "骨科", 15, false, "足跟痛", "脚后跟"),
                        new("甲沟红肿化脓/嵌甲", "皮肤科", "普外科", 15, false, "甲沟炎", "嵌甲")
                    }
                }
            };
        }
    }
}
