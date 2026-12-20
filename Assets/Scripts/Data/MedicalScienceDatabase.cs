using System;
using System.Collections.Generic;
using SmartTriage.Core;

namespace SmartTriage.Data
{
    [Serializable]
    public class ScienceQuizItem
    {
        public string questionZh;
        public string questionEn;
        public string[] optionsZh;
        public string[] optionsEn;
        public int correctIndex;
        public string explanationZh;
        public string explanationEn;

        public string LocalizedQuestion => AppLocalization.IsEnglish ? questionEn : questionZh;
        public string[] LocalizedOptions => AppLocalization.IsEnglish ? optionsEn : optionsZh;
        public string LocalizedExplanation => AppLocalization.IsEnglish ? explanationEn : explanationZh;
    }

    [Serializable]
    public class AnatomyScienceInfo
    {
        public string partId;
        public string systemZh;
        public string systemEn;
        public string funFactZh;
        public string funFactEn;
        public string functionsZh;
        public string functionsEn;
        public string conditionsZh;
        public string conditionsEn;
        public string dailyCareZh;
        public string dailyCareEn;
        public string mythFactZh;
        public string mythFactEn;
        public ScienceQuizItem quiz;

        public string LocalizedSystem => AppLocalization.IsEnglish ? systemEn : systemZh;
        public string LocalizedFunFact => AppLocalization.IsEnglish ? funFactEn : funFactZh;
        public string LocalizedFunctions => AppLocalization.IsEnglish ? functionsEn : functionsZh;
        public string LocalizedConditions => AppLocalization.IsEnglish ? conditionsEn : conditionsZh;
        public string LocalizedDailyCare => AppLocalization.IsEnglish ? dailyCareEn : dailyCareZh;
        public string LocalizedMythFact => AppLocalization.IsEnglish ? mythFactEn : mythFactZh;
    }

    /// <summary>
    /// Bilingual medical popular science knowledge base covering all 36 clickable 3D anatomical structures.
    /// </summary>
    public static class MedicalScienceDatabase
    {
        public static readonly string[] FeaturedTopicPartIds =
        {
            "organ_heart",
            "organ_lungs",
            "organ_brain",
            "organ_liver",
            "organ_stomach",
            "organ_kidneys"
        };

        private static Dictionary<string, AnatomyScienceInfo> _map;
        public static Dictionary<string, AnatomyScienceInfo> Entries => _map ??= BuildEntries();

        public static AnatomyScienceInfo GetScienceForPart(string partId)
        {
            if (!string.IsNullOrEmpty(partId) && Entries.TryGetValue(partId, out var info))
                return info;

            return Entries["organ_heart"];
        }

        private static Dictionary<string, AnatomyScienceInfo> BuildEntries()
        {
            var dict = new Dictionary<string, AnatomyScienceInfo>();

            void Add(AnatomyScienceInfo item) => dict[item.partId] = item;

            void AddSymmetric(string leftId, string rightId, AnatomyScienceInfo template)
            {
                Add(CloneWithId(template, leftId));
                Add(CloneWithId(template, rightId));
            }

            // ==================== HEAD & NECK ====================
            Add(new AnatomyScienceInfo
            {
                partId = "head_skin",
                systemZh = "被皮系统", systemEn = "Integumentary System",
                funFactZh = "面部皮肤约每 28 天更新一次角质层，是全身对外界最敏感的屏障。",
                funFactEn = "Facial skin renews its outer barrier roughly every 28 days.",
                functionsZh = "• 阻挡紫外线、细菌与灰尘入侵\n• 调节体温并感知冷热与痛觉\n• 参与皮脂分泌与保湿屏障维持",
                functionsEn = "• Blocks UV rays, microbes, and pollutants\n• Regulates temperature and touch sensation\n• Maintains hydration via natural lipid barrier",
                conditionsZh = "痤疮 · 接触性皮炎 · 湿疹 · 脂溢性皮炎",
                conditionsEn = "Acne · Contact Dermatitis · Eczema · Dandruff",
                dailyCareZh = "• 温和洁面，避免频繁去角质\n• 每日防晒（SPF30+ 物理/化学防晒）\n• 充足睡眠并减少高糖油腻饮食",
                dailyCareEn = "• Cleanse gently; avoid over-exfoliating\n• Wear daily sunscreen (SPF 30+)\n• Get adequate sleep and limit excess sugar",
                mythFactZh = "误区：阴天不需要防晒 → 真相：UVA 可穿透云层导致光老化，全年都应防晒。",
                mythFactEn = "Myth: No sunscreen needed on cloudy days → Fact: UVA penetrates clouds year-round.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "面部皮肤正常更新周期大约是多久？",
                    questionEn = "About how long is a normal facial skin renewal cycle?",
                    optionsZh = new[] { "约 7 天", "约 28 天", "约 120 天" },
                    optionsEn = new[] { "~7 days", "~28 days", "~120 days" },
                    correctIndex = 1,
                    explanationZh = "健康表皮角质形成细胞从基底层移行至脱落大约需要 28 天。",
                    explanationEn = "Healthy epidermal cells typically take ~28 days to migrate and shed."
                }
            });

            Add(new AnatomyScienceInfo
            {
                partId = "head_skull",
                systemZh = "骨骼系统", systemEn = "Skeletal System",
                funFactZh = "成人颅骨由 22 块骨头拼接而成，7 节颈椎承担着约 5 kg 头部重量。",
                funFactEn = "The adult skull has 22 bones; 7 neck vertebrae support a ~5 kg head.",
                functionsZh = "• 为大脑、眼球与内耳提供坚硬保护\n• 颈椎支撑头部并完成旋转屈伸\n• 下颌骨与牙齿完成咀嚼发音",
                functionsEn = "• Shields brain, eyes, and inner ears\n• Cervical spine supports head mobility\n• Jaw and teeth enable chewing and speech",
                conditionsZh = "颈椎病 · 颞颌关节紊乱 · 牙髓炎 · 颅骨外伤",
                conditionsEn = "Cervical Spondylosis · TMJ Disorder · Pulpitis",
                dailyCareZh = "• 屏幕与视线平齐，低头 30 分钟活动颈肩\n• 选择高度贴合颈曲的枕头\n• 早晚巴氏刷牙，每半年洗牙一次",
                dailyCareEn = "• Keep screens at eye level; stretch every 30 min\n• Use a pillow supporting natural neck curve\n• Brush twice daily and floss regularly",
                mythFactZh = "误区：颈椎痛就该使劲甩头 → 真相：剧烈甩头易加重椎间盘与血管损伤。",
                mythFactEn = "Myth: Cracking/whipping the neck fixes stiffness → Fact: Forceful motion risks disc injury.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "人体颈椎共有几节？",
                    questionEn = "How many cervical vertebrae do humans have?",
                    optionsZh = new[] { "5 节", "7 节", "12 节" },
                    optionsEn = new[] { "5", "7", "12" },
                    correctIndex = 1,
                    explanationZh = "几乎所有哺乳动物（包括人类和长颈鹿）都拥有 7 节颈椎。",
                    explanationEn = "Humans (and nearly all mammals) have 7 cervical vertebrae."
                }
            });

            Add(new AnatomyScienceInfo
            {
                partId = "organ_brain",
                systemZh = "神经系统", systemEn = "Nervous System",
                funFactZh = "大脑仅占体重约 2%，却消耗了全身约 20% 的氧气与能量！",
                funFactEn = "The brain is ~2% of body weight yet uses ~20% of your energy and oxygen!",
                functionsZh = "• 整合视觉、听觉、触觉等全部感官信息\n• 指挥运动、语言、思维、情感与记忆\n• 脑干维持呼吸、心跳与睡眠觉醒",
                functionsEn = "• Processes all sensory input\n• Governs movement, speech, memory, and emotion\n• Brainstem regulates breathing and heart rate",
                conditionsZh = "偏头痛 · 脑卒中 · 眩晕 · 失眠与焦虑",
                conditionsEn = "Migraine · Stroke · Vertigo · Insomnia",
                dailyCareZh = "• 每晚保证 7~8 小时规律高质量睡眠\n• 每周 150 分钟有氧运动促进脑血流\n• 控血压、控血糖，预防脑血管硬化",
                dailyCareEn = "• Sleep 7–8 regular hours nightly\n• 150 min/week aerobic exercise boosts brain flow\n• Control blood pressure and glucose",
                mythFactZh = "误区：人类只开发了 10% 大脑 → 真相：神经影像证实日常活动几乎调用全脑。",
                mythFactEn = "Myth: Humans only use 10% of their brain → Fact: Nearly all brain regions are active daily.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "大脑约消耗人体静息时多少能量？",
                    questionEn = "Roughly what share of resting energy does the brain consume?",
                    optionsZh = new[] { "约 2%", "约 20%", "约 60%" },
                    optionsEn = new[] { "~2%", "~20%", "~60%" },
                    correctIndex = 1,
                    explanationZh = "大脑神经元高频电信号传递需要大量葡萄糖与氧气，占静息能耗约 20%。",
                    explanationEn = "Continuous neural signaling makes the brain consume ~20% of resting energy."
                }
            });

            Add(new AnatomyScienceInfo
            {
                partId = "organ_eyes",
                systemZh = "感觉器官", systemEn = "Sensory System",
                funFactZh = "人眼每分钟自然眨眼约 15~20 次，每次眨眼都会重新涂匀泪膜。",
                funFactEn = "You blink ~15–20 times per minute to refresh your eye's tear film.",
                functionsZh = "• 角膜与晶状体聚焦光线至视网膜\n• 视网膜将光信号转化为神经电信号\n• 泪膜润泽角膜并提供营养保护",
                functionsEn = "• Cornea and lens focus light onto retina\n• Retina converts light into neural signals\n• Tear film lubricates and protects the cornea",
                conditionsZh = "近视 · 干眼症 · 结膜炎 · 白内障 / 青光眼",
                conditionsEn = "Myopia · Dry Eye · Conjunctivitis · Glaucoma",
                dailyCareZh = "• 遵守 20-20-20：用眼20分钟远眺20秒\n• 避免关灯侧卧刷手机\n• 40岁以上定期检查眼压与眼底",
                dailyCareEn = "• Follow 20-20-20 rule when using screens\n• Avoid phone use in dark rooms\n• Check eye pressure & retina after age 40",
                mythFactZh = "误区：眼干随便滴网红清凉眼药水 → 真相：含收缩血管成分可能越滴越干，宜选无防腐剂人工泪液。",
                mythFactEn = "Myth: Cooling drops fix dry eyes → Fact: Use preservative-free artificial tears instead.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "缓解视疲劳的「20-20-20」护眼法是指每 20 分钟？",
                    questionEn = "In the 20-20-20 eye rule, after 20 min of screen time you should:",
                    optionsZh = new[] { "闭眼用力揉 20 秒", "看 6 米外远处 20 秒", "滴 20 滴眼药水" },
                    optionsEn = new[] { "Rub eyes for 20s", "Look 20 ft away for 20s", "Use 20 drops" },
                    correctIndex = 1,
                    explanationZh = "远眺 20 英尺（约 6 米）20 秒可有效放松睫状肌痉挛。",
                    explanationEn = "Looking 20 ft (~6 m) away for 20 seconds relaxes focusing muscles."
                }
            });

            Add(new AnatomyScienceInfo
            {
                partId = "organ_ent",
                systemZh = "呼吸与五官系统", systemEn = "ENT & Upper Airway",
                funFactZh = "鼻腔每天过滤加温约 10,000 升空气，是肺部的「天然空气净化器」。",
                funFactEn = "Your nose filters and warms ~10,000 liters of air every single day.",
                functionsZh = "• 过滤、加湿、加温吸入的空气\n• 喉部声带振动发出语言，会厌防止误吸\n• 耳蜗与半规管负责听觉和身体平衡",
                functionsEn = "• Filters, warms, and humidifies inhaled air\n• Vocal cords produce speech; epiglottis prevents choking\n• Inner ear controls hearing and balance",
                conditionsZh = "过敏性鼻炎 · 急慢性咽炎 · 中耳炎 · 甲状腺结节",
                conditionsEn = "Allergic Rhinitis · Pharyngitis · Otitis Media · Thyroid Nodules",
                dailyCareZh = "• 过敏季使用生理海盐水温和冲洗鼻腔\n• 避免长时间高音量佩戴入耳式耳机（60-60原则）\n• 戒烟少酒，多饮温水润喉",
                dailyCareEn = "• Rinse nose with saline during allergy season\n• Follow 60/60 rule for headphones\n• Avoid smoking and stay hydrated",
                mythFactZh = "误区：棉签挖耳越深越干净 → 真相：易将耳垢推入深处并划伤鼓膜，耳垢会自行排出。",
                mythFactEn = "Myth: Cotton swabs clean ears deeply → Fact: They push wax inward and risk injury.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "世界卫生组织建议的耳机「60-60 原则」中音量不应超过？",
                    questionEn = "In the 60/60 headphone rule, keep volume at or below:",
                    optionsZh = new[] { "60%", "85%", "100%" },
                    optionsEn = new[] { "60%", "85%", "100%" },
                    correctIndex = 0,
                    explanationZh = "音量不超过 60%、连续佩戴不超过 60 分钟，可有效保护听力。",
                    explanationEn = "≤60% volume for ≤60 minutes at a time protects cochlear hair cells."
                }
            });

            // ==================== THORAX ====================
            Add(new AnatomyScienceInfo
            {
                partId = "thorax_skin",
                systemZh = "被皮与腺体系统", systemEn = "Skin & Mammary Region",
                funFactZh = "胸壁皮肤神经节段分布清晰，单侧带状水疱常提示神经源性病毒激活。",
                funFactEn = "Chest skin follows clear nerve dermatomes—one-sided blisters can signal shingles.",
                functionsZh = "• 保护深层胸壁肌肉、肋骨与胸腔脏器\n• 乳腺组织具有哺乳与内分泌应答功能\n• 感知胸表温度、压力与痛觉信号",
                functionsEn = "• Shields ribcage muscles and thoracic organs\n• Houses mammary gland tissue\n• Senses touch, temperature, and pain",
                conditionsZh = "带状疱疹 · 乳腺增生 · 乳腺纤维腺瘤 · 皮肤过敏",
                conditionsEn = "Shingles · Breast Lumps · Mastalgia · Dermatitis",
                dailyCareZh = "• 穿着透气纯棉内衣，减少局部摩擦闷热\n• 女性建议每月经后自查乳腺，定期超声/钼靶筛查\n• 50 岁以上可咨询接种带状疱疹疫苗",
                dailyCareEn = "• Wear breathable cotton fabrics\n• Perform routine breast self-checks & screenings\n• Ask your doctor about shingles vaccine (50+)",
                mythFactZh = "误区：乳腺疼痛多半是癌变 → 真相：周期性胀痛多与激素波动有关，无痛硬块反而需高度警惕。",
                mythFactEn = "Myth: Breast pain usually means cancer → Fact: Painless firm lumps require closer evaluation.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "胸壁单侧成簇水疱伴明显针刺样疼痛，最常见于哪种疾病？",
                    questionEn = "One-sided clustered chest blisters with burning pain commonly suggest:",
                    optionsZh = new[] { "普通湿疹", "带状疱疹", "肋骨骨折" },
                    optionsEn = new[] { "Eczema", "Shingles (Herpes Zoster)", "Rib fracture" },
                    correctIndex = 1,
                    explanationZh = "水痘-带状疱疹病毒沿单侧肋间神经激活，发病 72 小时内抗病毒治疗效果最佳。",
                    explanationEn = "Reactivated varicella-zoster virus follows a nerve; antiviral treatment works best within 72h."
                }
            });

            Add(new AnatomyScienceInfo
            {
                partId = "thorax_ribcage",
                systemZh = "骨骼系统", systemEn = "Skeletal System",
                funFactZh = "人体通常有 12 对肋骨，略带弹性的肋软骨让胸廓每次呼吸都能自由扩张！",
                funFactEn = "Your 12 pairs of ribs flex on elastic cartilage with every single breath.",
                functionsZh = "• 构筑坚固「保护笼」守护心脏、大血管和双肺\n• 随呼吸肌收缩扩张/回缩产生负压通气\n• 锁骨与肩胛骨连接上肢与躯干",
                functionsEn = "• Protects heart, great vessels, and lungs\n• Expands/contracts with muscles to draw air in\n• Clavicles anchor upper limbs to the torso",
                conditionsZh = "肋骨骨折 · 肋软骨炎 · 锁骨骨折 · 胸廓畸形",
                conditionsEn = "Rib Fracture · Costochondritis · Clavicle Fracture",
                dailyCareZh = "• 保持挺胸坐姿，避免含胸驼背压迫胸廓\n• 补充维生素 D 与钙质，坚持适量抗阻运动\n• 胸部撞击后深呼吸剧痛务必拍片排查",
                dailyCareEn = "• Maintain upright posture to avoid slouching\n• Get enough calcium, vitamin D, and strength training\n• Get X-ray/CT after trauma with breathing pain",
                mythFactZh = "误区：锁骨越深越健康 → 真相：锁骨显露度主要取决于体型与体脂，并非健康指标。",
                mythFactEn = "Myth: Deeper collarbones mean better health → Fact: Visibility simply reflects body frame.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "人体通常有多少对肋骨？",
                    questionEn = "How many pairs of ribs do humans typically have?",
                    optionsZh = new[] { "8 对", "10 对", "12 对" },
                    optionsEn = new[] { "8 pairs", "10 pairs", "12 pairs" },
                    correctIndex = 2,
                    explanationZh = "人体共有 12 对肋骨（24根），前 7 对真肋直接连接胸骨。",
                    explanationEn = "Humans have 12 pairs (24 ribs); the top 7 attach directly to the sternum."
                }
            });

            Add(new AnatomyScienceInfo
            {
                partId = "organ_heart",
                systemZh = "循环系统", systemEn = "Cardiovascular System",
                funFactZh = "心脏大小约如紧握的拳头，每天跳动约 10 万次，泵血超 7,000 升！",
                funFactEn = "Fist-sized yet mighty: your heart beats ~100,000 times and pumps >7,000 L daily!",
                functionsZh = "• 左心室将含氧动脉血泵向全身器官\n• 右心室将静脉血泵入肺部进行气体交换\n• 四组瓣膜单向启闭确保血液绝不倒流",
                functionsEn = "• Left ventricle pumps oxygenated blood body-wide\n• Right ventricle sends blood to lungs for oxygen\n• Four valves prevent backward blood flow",
                conditionsZh = "冠心病 · 心律失常 · 高血压 · 心力衰竭",
                conditionsEn = "Coronary Artery Disease · Arrhythmia · Hypertension",
                dailyCareZh = "• 控盐（<5g/天）、少油炸与反式脂肪\n• 每周 5 天快走/游泳等中等强度有氧 30 分钟\n• 戒烟限酒，定期监测静息血压与血脂",
                dailyCareEn = "• Limit salt (<5g/day) and trans fats\n• 30 min moderate cardio, 5 days/week\n• Avoid tobacco and monitor blood pressure",
                mythFactZh = "误区：胸痛忍一忍就过去 → 真相：心肌缺血每延误 1 分钟都有不可逆坏死，胸痛伴大汗立即打 120。",
                mythFactEn = "Myth: Wait out chest pressure → Fact: Time is heart muscle; call emergency services immediately.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "健康成年人在安静状态下的正常心率范围是？",
                    questionEn = "What is the normal resting heart rate for healthy adults?",
                    optionsZh = new[] { "40~55 次/分", "60~100 次/分", "110~130 次/分" },
                    optionsEn = new[] { "40–55 bpm", "60–100 bpm", "110–130 bpm" },
                    correctIndex = 1,
                    explanationZh = "静息心率 60~100 次/分为正常范围（长期运动者可略低于 60）。",
                    explanationEn = "60–100 bpm is normal at rest (well-trained athletes may be slightly lower)."
                }
            });

            Add(new AnatomyScienceInfo
            {
                partId = "organ_lungs",
                systemZh = "呼吸系统", systemEn = "Respiratory System",
                funFactZh = "双肺拥有约 3 亿个肺泡，全部铺开的总面积相当于半个网球场（约 70 m²）！",
                funFactEn = "~300 million alveoli give your lungs ~70 m² of gas-exchange surface!",
                functionsZh = "• 吸入氧气并经肺泡膜弥散进入血液\n• 将代谢产生的二氧化碳排出体外\n• 左肺2叶（为心脏让位），右肺3叶",
                functionsEn = "• Absorbs oxygen into the bloodstream\n• Expels carbon dioxide waste\n• Right lung has 3 lobes; left has 2 lobes for the heart",
                conditionsZh = "支气管炎 · 肺炎 · 支气管哮喘 · 肺结节",
                conditionsEn = "Bronchitis · Pneumonia · Asthma · Lung Nodules",
                dailyCareZh = "• 严格戒烟并远离二手烟、油烟与粉尘\n• 每日开窗通风 2 次，空气差时戴口罩\n• 练习腹式深呼吸，流感季及时接种疫苗",
                dailyCareEn = "• Stay smoke-free and avoid fumes/dust\n• Ventilate rooms twice daily; mask on smoggy days\n• Practice deep breathing and stay vaccinated",
                mythFactZh = "误区：体检发现肺结节就是肺癌 → 真相：超过 90% 的小结节为良性，按医嘱定期复查即可。",
                mythFactEn = "Myth: Every lung nodule is cancer → Fact: Most small nodules are benign and monitored safely.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "为什么人的左肺只有 2 叶，而右肺有 3 叶？",
                    questionEn = "Why does the left lung have 2 lobes while the right has 3?",
                    optionsZh = new[] { "为偏左的心脏腾出空间", "为了保护肝脏", "完全是随机生长" },
                    optionsEn = new[] { "To make room for the heart", "To shield the liver", "Purely random" },
                    correctIndex = 0,
                    explanationZh = "左肺内侧有一处明显的「心切迹」，正好贴合偏左下方的位置容纳心脏。",
                    explanationEn = "The left lung forms a cardiac notch to comfortably accommodate the heart."
                }
            });

            // ==================== ABDOMEN & PELVIS ====================
            Add(new AnatomyScienceInfo
            {
                partId = "abdomen_skin",
                systemZh = "被皮与肌壁系统", systemEn = "Abdominal Wall",
                funFactZh = "腹壁多层肌肉交错呈「天然束腰」，能维持腹压并保护内部柔软脏器。",
                funFactEn = "Layered abdominal muscles form a natural corset stabilizing core pressure.",
                functionsZh = "• 包裹并缓冲外部撞击保护腹腔内脏\n• 协助弯腰、扭转、咳嗽与排便发力\n• 腹股沟区是腹壁薄弱点需注意防疝",
                functionsEn = "• Cushions and protects internal organs\n• Powers bending, twisting, and core stability\n• Groin canals are weak spots prone to hernias",
                conditionsZh = "腹股沟疝 · 脐疝 · 湿疹 · 切口感染",
                conditionsEn = "Inguinal Hernia · Umbilical Hernia · Dermatitis",
                dailyCareZh = "• 搬重物时先屈膝蹲下，避免突然憋气猛发力\n• 保持排便通畅，减少长期腹压过高\n• 适度核心训练（平板支撑等）增强腹壁力量",
                dailyCareEn = "• Lift with your legs, not sudden breath-holding\n• Prevent chronic constipation straining\n• Strengthen core gradually (planks, bridges)",
                mythFactZh = "误区：腹股沟小鼓包不痛就不用管 → 真相：平卧可回纳仍需专科评估，防突然卡死坏死。",
                mythFactEn = "Myth: Painless groin bulges can be ignored → Fact: Evaluate early to prevent strangulation.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "哪种情况提示「腹股沟疝」可能发生了危险嵌顿？",
                    questionEn = "Which sign suggests a dangerous strangulated hernia?",
                    optionsZh = new[] { "平卧后自动缩回", "包块变硬不能回纳并剧痛", "微微发痒" },
                    optionsEn = new[] { "Pops back when lying flat", "Hard, irreducible bulge + severe pain", "Mild itch" },
                    correctIndex = 1,
                    explanationZh = "疝内容物卡住血供会迅速导致肠管缺血坏死，必须立即急诊手术。",
                    explanationEn = "A trapped bulge losing blood flow is a surgical emergency—go to ER immediately."
                }
            });

            Add(new AnatomyScienceInfo
            {
                partId = "organ_liver",
                systemZh = "消化与代谢系统", systemEn = "Digestive & Metabolic",
                funFactZh = "肝脏是人体唯一能强力再生的内脏——切除 70% 后数月即可长回原体积！",
                funFactEn = "The liver can regenerate: even after losing 70%, it can regrow within months!",
                functionsZh = "• 解毒：分解酒精、药物与代谢毒素\n• 合成蛋白质、凝血因子并储存糖原\n• 分泌胆汁至胆囊帮助消化脂肪",
                functionsEn = "• Detoxifies alcohol, meds, and metabolic waste\n• Produces proteins, clotting factors, and stores glycogen\n• Makes bile (stored in gallbladder) for fat digestion",
                conditionsZh = "脂肪肝 · 胆囊结石 · 慢性肝炎 · 胆囊炎",
                conditionsEn = "Fatty Liver · Gallstones · Hepatitis · Cholecystitis",
                dailyCareZh = "• 少饮酒或不饮酒，避免盲目乱吃保健品/中草药\n• 控制腰围与精制糖，预防非酒精性脂肪肝\n• 规律吃早餐，帮助胆囊定时排空减少结石",
                dailyCareEn = "• Avoid excess alcohol and unverified supplements\n• Keep healthy waist size to prevent fatty liver\n• Eat regular meals so gallbladder empties smoothly",
                mythFactZh = "误区：不疼就是肝好 → 真相：肝脏内部没有痛觉神经，早期病变往往毫无症状，应每年体检。",
                mythFactEn = "Myth: No pain means a healthy liver → Fact: The liver lacks pain nerves—check labs annually.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "胆囊的主要生理功能是？",
                    questionEn = "What is the gallbladder's main function?",
                    optionsZh = new[] { "制造胰岛素", "储存和浓缩胆汁", "过滤血液形成尿液" },
                    optionsEn = new[] { "Making insulin", "Storing & concentrating bile", "Filtering urine" },
                    correctIndex = 1,
                    explanationZh = "胆汁由肝脏分泌、储存在胆囊中，进食油脂后胆囊收缩排出帮助乳化脂肪。",
                    explanationEn = "The liver makes bile and the gallbladder stores/releases it to digest fats."
                }
            });

            Add(new AnatomyScienceInfo
            {
                partId = "organ_stomach",
                systemZh = "消化系统", systemEn = "Digestive System",
                funFactZh = "胃酸 pH 值低至 1.5~2.0，却靠厚实的黏液屏障保护胃壁不被自身消化！",
                funFactEn = "Stomach acid reaches pH 1.5–2.0, shielded safely by a thick mucus lining!",
                functionsZh = "• 暂时储存食物并通过蠕动研磨成食糜\n• 分泌胃酸与胃蛋白酶初步消化蛋白质\n• 幽门控速将食糜缓缓排入十二指肠",
                functionsEn = "• Stores and churns food into chyme\n• Secretes acid & pepsin to break down proteins\n• Releases food steadily into the duodenum",
                conditionsZh = "胃炎 · 胃溃疡 · 胃食管反流 · 幽门螺杆菌感染",
                conditionsEn = "Gastritis · Peptic Ulcer · Acid Reflux · H. pylori",
                dailyCareZh = "• 三餐规律、七八分饱，细嚼慢咽\n• 睡前 3 小时尽量不进食，防夜间反酸\n• 聚餐使用公筷，降低幽门螺杆菌交叉感染",
                dailyCareEn = "• Eat regular, moderate meals and chew thoroughly\n• Avoid eating within 3 hours of bedtime\n• Practice food hygiene to prevent H. pylori",
                mythFactZh = "误区：喝白粥和牛奶最养胃 → 真相：高碳水稀粥和牛奶反而刺激胃酸分泌，胃病宜温和均衡清淡饮食。",
                mythFactEn = "Myth: Milk soothes ulcers long-term → Fact: Milk temporarily buffers acid then triggers rebound secretion.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "绝大多数胃溃疡与慢性胃炎的主要致病菌是？",
                    questionEn = "Which bacterium causes most peptic ulcers and chronic gastritis?",
                    optionsZh = new[] { "大肠杆菌", "幽门螺杆菌", "金黄色葡萄球菌" },
                    optionsEn = new[] { "E. coli", "H. pylori", "Staph aureus" },
                    correctIndex = 1,
                    explanationZh = "幽门螺杆菌能耐受强胃酸并破坏黏膜屏障，规范四联疗法可根除。",
                    explanationEn = "H. pylori survives stomach acid and damages the lining; it is curable with therapy."
                }
            });

            Add(new AnatomyScienceInfo
            {
                partId = "organ_intestines",
                systemZh = "消化系统", systemEn = "Digestive System",
                funFactZh = "成年人小肠展开长约 5~6 米，肠道还栖息着重达 1~2 kg 的益生菌群！",
                funFactEn = "Your small intestine is ~5–6 m long and hosts 1–2 kg of gut microbes!",
                functionsZh = "• 小肠负责吸收 90% 以上的营养物质\n• 大肠回收水分并形成排出粪便\n• 肠道免疫组织承担人体约 70% 的免疫防线",
                functionsEn = "• Small bowel absorbs >90% of nutrients\n• Colon absorbs water and forms stool\n• Houses ~70% of immune system activity",
                conditionsZh = "急性肠炎 · 阑尾炎 · 肠易激综合征 · 结直肠息肉",
                conditionsEn = "Gastroenteritis · Appendicitis · IBS · Polyps",
                dailyCareZh = "• 每日摄入蔬菜水果与全谷物（膳食纤维 25g+）\n• 每日饮水 1500~2000 ml 并保持规律排便\n• 45 岁以上建议定期进行肠镜筛查",
                dailyCareEn = "• Eat 25g+ fiber daily (veggies, fruits, whole grains)\n• Drink 1.5–2 L water daily\n• Schedule colonoscopy screening starting age 45",
                mythFactZh = "误区：阑尾完全没有用 → 真相：阑尾富含淋巴组织，可能作为肠道益生菌的「安全避难所」。",
                mythFactEn = "Myth: The appendix is totally useless → Fact: It stores immune tissue and beneficial flora.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "急性阑尾炎最典型的腹痛演变特征是？",
                    questionEn = "What is the classic pain pattern of acute appendicitis?",
                    optionsZh = new[] { "左上腹固定隐痛", "先脐周痛后转移至右下腹", "全身游走性皮肤痛" },
                    optionsEn = new[] { "Fixed upper-left ache", "Starts near navel, shifts to lower-right", "Skin-only tingling" },
                    correctIndex = 1,
                    explanationZh = "「转移性右下腹痛」是阑尾炎最经典信号，需及时急诊外科评估。",
                    explanationEn = "Pain shifting from the belly button to the right lower quadrant is a hallmark sign."
                }
            });

            Add(new AnatomyScienceInfo
            {
                partId = "organ_kidneys",
                systemZh = "泌尿系统", systemEn = "Urinary System",
                funFactZh = "这对拳头大小的肾脏每天能过滤血液约 180 升，并精准浓缩成约 1.5 升尿液。",
                funFactEn = "Your two kidneys filter ~180 L of blood every day into ~1.5 L of urine.",
                functionsZh = "• 过滤尿素、肌酐等代谢废物与多余水分\n• 精准调控血压及钠钾钙电解质平衡\n• 分泌促红细胞生成素与激活维生素 D",
                functionsEn = "• Filters metabolic waste and excess water\n• Balances blood pressure and electrolytes\n• Produces hormones for red blood cells & bone health",
                conditionsZh = "肾结石 · 慢性肾炎 · 肾盂肾炎 · 蛋白尿",
                conditionsEn = "Kidney Stones · Nephritis · UTI · Proteinuria",
                dailyCareZh = "• 均匀足量饮水，保持尿液呈淡柠檬色\n• 清淡少盐，避免长期憋尿或滥用止痛药\n• 控制高血压与高血糖，保护肾小球滤过膜",
                dailyCareEn = "• Sip water regularly (aim for pale-yellow urine)\n• Limit salt; avoid holding urine or overusing NSAIDs\n• Keep blood pressure and sugar well controlled",
                mythFactZh = "误区：尿色黄就是肾亏 → 真相：晨尿或饮水少时尿液浓缩自然偏黄，持续泡沫尿或血尿才需查尿常规。",
                mythFactEn = "Myth: Yellow urine means kidney failure → Fact: Usually just dehydration; check persistent foam/blood.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "哪种常见习惯最容易导致尿路结石与感染？",
                    questionEn = "Which everyday habit most increases kidney stone risk?",
                    optionsZh = new[] { "足量饮白开水", "长期饮水过少且爱憋尿", "规律有氧运动" },
                    optionsEn = new[] { "Drinking enough water", "Low fluid intake & holding urine", "Regular cardio" },
                    correctIndex = 1,
                    explanationZh = "尿液过度浓缩使草酸钙等晶体析出形成结石，及时排尿能冲刷细菌。",
                    explanationEn = "Concentrated urine promotes crystal growth and bacterial buildup."
                }
            });

            Add(new AnatomyScienceInfo
            {
                partId = "organ_pelvis",
                systemZh = "泌尿与生殖系统", systemEn = "Pelvic & Reproductive",
                funFactZh = "骨盆不仅承托整个上半身，男性模型内置前列腺，女性模型内置子宫与双侧卵巢！",
                funFactEn = "Pelvis supports upper-body weight—plus male prostate or female uterus/ovaries!",
                functionsZh = "• 坚固骨盆环保护膀胱及男女特异性生殖器官\n• 膀胱弹性储尿并在神经协调下顺畅排空\n• 盆底肌像吊床一样托住内脏防止脱垂",
                functionsEn = "• Protects bladder and sex-specific pelvic organs\n• Bladder stores and releases urine smoothly\n• Pelvic floor muscles prevent organ prolapse",
                conditionsZh = "尿路感染 · 前列腺增生 · 痛经/妇科炎症 · 骨盆劳损",
                conditionsEn = "UTI · Enlarged Prostate · Menstrual Disorders · Pelvic Pain",
                dailyCareZh = "• 避免久坐（每小时起身活动 3 分钟），防盆腔充血\n• 注意个人卫生，勤换透气衣物，不憋尿\n• 凯格尔运动强化盆底肌，定期进行专科体检",
                dailyCareEn = "• Stand/stretch hourly to prevent pelvic congestion\n• Stay hydrated and practice good hygiene\n• Kegel exercises support pelvic floor health",
                mythFactZh = "误区：尿频尿急自己吃点消炎药就好 → 真相：滥用抗生素易产生耐药，应先查尿常规确定病因。",
                mythFactEn = "Myth: Self-medicate every UTI with leftover antibiotics → Fact: Get urinalysis first.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "以下哪项生活习惯对前列腺和女性盆腔都最有益？",
                    questionEn = "Which habit benefits both prostate and female pelvic health?",
                    optionsZh = new[] { "连续久坐 6 小时", "每小时起身活动并规律饮水", "长期憋尿" },
                    optionsEn = new[] { "Sitting 6h straight", "Moving hourly & drinking water", "Holding urine" },
                    correctIndex = 1,
                    explanationZh = "定时活动促进盆腔血液循环，规律排尿减少细菌滋生与充血刺激。",
                    explanationEn = "Regular movement improves pelvic circulation and lowers infection risk."
                }
            });

            // ==================== SPINE ====================
            Add(new AnatomyScienceInfo
            {
                partId = "spine_vertebrae",
                systemZh = "骨骼与中枢神经", systemEn = "Spine & Nervous System",
                funFactZh = "人体脊柱呈优美「S」型生理曲度，弹性椎间盘让你早晨比晚上高出约 1~2 cm！",
                funFactEn = "Elastic spinal discs make you ~1–2 cm taller in the morning than at night!",
                functionsZh = "• 作为躯干中轴支撑全身并缓冲跳跃震荡\n• 椎管严密保护脊髓与发往四肢的神经根\n• 实现前屈、后伸、侧弯与灵活扭转",
                functionsEn = "• Supports body weight and absorbs impact\n• Shields spinal cord and nerve roots\n• Allows flexible bending and twisting",
                conditionsZh = "腰椎间盘突出 · 腰肌劳损 · 脊柱侧弯 · 骨质疏松",
                conditionsEn = "Herniated Disc · Lumbar Strain · Scoliosis · Osteoporosis",
                dailyCareZh = "• 久坐时腰部垫小靠枕，维持腰椎自然前凸\n• 搬重物屈膝下蹲紧贴身体，避免弯腰硬拽\n• 游泳、小燕飞与核心训练强壮椎旁肌",
                dailyCareEn = "• Use lumbar support when sitting\n• Squat to lift heavy objects close to your body\n• Swimming & core training stabilize the spine",
                mythFactZh = "误区：腰痛必须睡纯硬木板床 → 真相：过硬无法贴合腰曲，中等偏硬有支撑力的床垫最护腰。",
                mythFactEn = "Myth: Harder wood boards are always best → Fact: A medium-firm mattress supports curves evenly.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "弯腰搬重物时，腰椎间盘承受的压力约为站立时的？",
                    questionEn = "Compared to standing, bending to lift multiplies lumbar disc pressure by roughly:",
                    optionsZh = new[] { "差不多相同", "2~3 倍以上", "压力变小" },
                    optionsEn = new[] { "Same", "2–3× or more", "Less" },
                    correctIndex = 1,
                    explanationZh = "杠杆效应使弯腰发力时腰椎承受数倍压力，因此一定要屈膝下蹲搬物。",
                    explanationEn = "Leverage sharply spikes disc load—always bend at the knees and hips."
                }
            });

            // ==================== ARMS & JOINTS ====================
            AddSymmetric("left_arm_skin", "right_arm_skin", new AnatomyScienceInfo
            {
                systemZh = "被皮与肌肉系统", systemEn = "Skin & Muscular Tissue",
                funFactZh = "手臂皮下分布密集浅表静脉网，既便于散热也常用于医疗采血与输液。",
                funFactEn = "Arm veins aid heat dissipation and provide accessible sites for blood draws.",
                functionsZh = "• 肱二头/三头肌与前臂肌群协同完成抓取\n• 皮肤提供触觉、温度感应与免疫屏障\n• 调节上肢末端微循环与散热",
                functionsEn = "• Arm muscles power lifting and precision grip\n• Skin provides sensory feedback and barrier\n• Superficial veins support thermoregulation",
                conditionsZh = "湿疹 · 接触性皮炎 · 肌肉拉伤 · 浅表软组织感染",
                conditionsEn = "Eczema · Contact Dermatitis · Muscle Strain",
                dailyCareZh = "• 运动前充分热身，拉伸肱二头肌与前臂\n• 户外作业做好手臂防晒与防划伤防护\n• 割伤后及时清水冲洗并碘伏消毒",
                dailyCareEn = "• Warm up and stretch before workouts\n• Protect arms from UV and scrapes outdoors\n• Wash and disinfect minor cuts promptly",
                mythFactZh = "误区：左臂发麻一定是压到了 → 真相：若伴胸闷胸痛压迫感，务必警惕心源性牵涉痛！",
                mythFactEn = "Myth: Left arm tingling is always posture → Fact: Paired with chest pain, check heart urgently!",
                quiz = new ScienceQuizItem
                {
                    questionZh = "运动拉伤出现局部红肿后的 24 小时内，正确处理是？",
                    questionEn = "Within the first 24 hours of a muscle strain, you should:",
                    optionsZh = new[] { "大力揉按并热敷", "休息制动并间断冰敷", "继续高强度训练" },
                    optionsEn = new[] { "Massage & heat", "Rest & apply wrapped ice", "Keep exercising" },
                    correctIndex = 1,
                    explanationZh = "急性期冰敷（15~20分钟/次）能收缩血管减少渗血肿胀。",
                    explanationEn = "Cold packs reduce acute swelling and bleeding during the first 24–48h."
                }
            });

            AddSymmetric("left_arm_bones", "right_arm_bones", new AnatomyScienceInfo
            {
                systemZh = "骨骼系统", systemEn = "Skeletal System",
                funFactZh = "前臂由平行的尺骨与桡骨构成，旋转手腕时桡骨像摇臂一样绕尺骨交叉！",
                funFactEn = "When twisting your palm, the radius pivots smoothly across the ulna.",
                functionsZh = "• 肱骨提供上臂力学杠杆支撑\n• 尺桡骨协同实现前臂旋前旋后动作\n• 掌骨与指骨组成高度灵活的抓取结构",
                functionsEn = "• Humerus forms the upper-arm lever\n• Radius & ulna rotate the forearm\n• Hand bones enable fine dexterity",
                conditionsZh = "桡骨远端骨折 · 肱骨骨折 · 骨膜炎",
                conditionsEn = "Wrist/Colles Fracture · Humerus Fracture",
                dailyCareZh = "• 跌倒时避免伸直手臂硬撑地面（易致腕部骨折）\n• 均衡摄入钙质、蛋白质与晒太阳\n• 适度哑铃/弹力带抗阻训练增加骨密度",
                dailyCareEn = "• Avoid locking arms out when falling\n• Get calcium, protein, and sunlight\n• Resistance training builds bone density",
                mythFactZh = "误区：骨头长好了喝骨头汤最补钙 → 真相：骨头汤钙含量极低且脂肪高，补钙首选牛奶、豆腐与深绿蔬菜。",
                mythFactEn = "Myth: Bone broth is the best calcium source → Fact: Dairy, tofu, and leafy greens contain far more.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "前臂包含哪两根长骨？",
                    questionEn = "Which two long bones form the human forearm?",
                    optionsZh = new[] { "胫骨与腓骨", "尺骨与桡骨", "股骨与肱骨" },
                    optionsEn = new[] { "Tibia & fibula", "Ulna & radius", "Femur & humerus" },
                    correctIndex = 1,
                    explanationZh = "小指侧为尺骨、大拇指侧为桡骨；胫骨和腓骨位于小腿。",
                    explanationEn = "The ulna lies on the pinky side and the radius on the thumb side."
                }
            });

            AddSymmetric("left_shoulder", "right_shoulder", new AnatomyScienceInfo
            {
                systemZh = "关节系统", systemEn = "Articular System",
                funFactZh = "肩关节是全身活动度最大的球窝关节，代价是需要 4 条肩袖肌腱严密稳定！",
                funFactEn = "The shoulder is your most mobile joint, stabilized by 4 rotator cuff tendons.",
                functionsZh = "• 支持手臂近乎 360° 空间摆动与高举\n• 肩袖肌群将肱骨头稳稳锚定在关节盂\n• 协同肩胛骨实现推、拉、投掷动作",
                functionsEn = "• Enables near-360° arm reach and elevation\n• Rotator cuff stabilizes the ball-and-socket\n• Coordinates pushing, pulling, and throwing",
                conditionsZh = "肩袖损伤 · 肩周炎（冻结肩） · 肩关节脱位",
                conditionsEn = "Rotator Cuff Tear · Frozen Shoulder · Dislocation",
                dailyCareZh = "• 避免长时间侧卧压肩或反复过顶猛挥手臂\n• 办公间隙做肩胛后缩绕环放松斜方肌\n• 夜间肩痛持续加重应排查肩袖而非盲目甩肩",
                dailyCareEn = "• Avoid repetitive overhead strain\n• Do gentle shoulder-blade squeezes hourly\n• Persistent night pain deserves rotator cuff check",
                mythFactZh = "误区：五十肩拉单杠硬拽就能拉开 → 真相：如果是肩袖撕裂，硬拉会越拉越大！",
                mythFactEn = "Myth: Hang from a bar to fix shoulder pain → Fact: Forceful pulling can worsen cuff tears.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "人体活动范围最大的关节是？",
                    questionEn = "Which joint has the greatest range of motion in the body?",
                    optionsZh = new[] { "肩关节", "膝关节", "踝关节" },
                    optionsEn = new[] { "Shoulder joint", "Knee joint", "Ankle joint" },
                    correctIndex = 0,
                    explanationZh = "浅而平的关节盂配合大肱骨头使肩关节灵活度居全身之首。",
                    explanationEn = "Its shallow socket and large humeral head give the shoulder unmatched mobility."
                }
            });

            AddSymmetric("left_elbow", "right_elbow", new AnatomyScienceInfo
            {
                systemZh = "关节系统", systemEn = "Articular System",
                funFactZh = "磕到肘部内侧「麻筋」瞬间酸麻，其实是碰到了表浅走行的尺神经！",
                funFactEn = "Hitting your 'funny bone' actually bumps the exposed ulnar nerve!",
                functionsZh = "• 完成前臂弯曲、伸直与内旋外旋\n• 将上臂力量高效传递至手腕与手指\n• 保护穿过肘窝的动脉与主要神经",
                functionsEn = "• Flexes, extends, and rotates the forearm\n• Transfers upper-arm power to hand grip\n• Channels vital nerves and arteries",
                conditionsZh = "网球肘（肱骨外上髁炎） · 高尔夫球肘 · 肘管综合征",
                conditionsEn = "Tennis Elbow · Golfer's Elbow · Cubital Tunnel",
                dailyCareZh = "• 长时间用鼠标垫护腕托，减少前臂悬空紧张\n• 提重物时掌心朝上借力，减少反复用力拧毛巾\n• 避免长时间屈肘撑头或紧压桌沿",
                dailyCareEn = "• Use a wrist rest for mouse/keyboard work\n• Avoid prolonged leaning directly on elbows\n• Take breaks from repetitive twisting motions",
                mythFactZh = "误区：只有打网球才会得网球肘 → 真相：做家务、抱娃、打字过多才是临床最常见原因。",
                mythFactEn = "Myth: Only tennis players get tennis elbow → Fact: Typing and chores are far more common causes.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "医学上俗称的「网球肘」痛点通常位于？",
                    questionEn = "Tennis elbow pain is typically located on the:",
                    optionsZh = new[] { "肘关节外侧", "肩关节后方", "手腕正中心" },
                    optionsEn = new[] { "Outer elbow", "Back of shoulder", "Center of wrist" },
                    correctIndex = 0,
                    explanationZh = "伸腕肌群反复牵拉起点发炎，典型压痛点在肘关节外上髁。",
                    explanationEn = "Overuse inflames forearm extensor tendons attached to the outer elbow."
                }
            });

            AddSymmetric("left_hand", "right_hand", new AnatomyScienceInfo
            {
                systemZh = "关节与神经末梢", systemEn = "Hand & Fine Motor",
                funFactZh = "双手拥有全身近四分之一的骨头（54 块），配合密集触觉感受器成就灵巧双手！",
                funFactEn = "Both hands hold 54 bones—nearly a quarter of your entire skeleton!",
                functionsZh = "• 完成精细捏取、书写、敲击与力量握持\n• 腕管通道保护控制拇/食/中指的正中神经\n• 指尖高密度感受器精准感知纹理与温度",
                functionsEn = "• Performs precision pinch and power grip\n• Carpal tunnel houses median nerve & tendons\n• Fingertips carry dense touch receptors",
                conditionsZh = "腕管综合征（鼠标手） · 腱鞘炎 · 类风湿关节炎",
                conditionsEn = "Carpal Tunnel · Trigger Finger · Rheumatoid Arthritis",
                dailyCareZh = "• 连续打字或刷手机 30 分钟做握拳张开拉伸\n• 保持手腕自然平直，避免长期大幅上翘压腕\n• 冬季注意手部保暖，多指对称晨僵尽早排查",
                dailyCareEn = "• Stretch fingers/wrists every 30 min of typing\n• Keep wrists neutral on desk\n• Keep hands warm in winter; check morning stiffness",
                mythFactZh = "误区：手指麻木肯定是颈椎病 → 真相：拇指至无名指半侧麻木且夜间麻醒，多为腕管卡压正中神经。",
                mythFactEn = "Myth: Finger numbness is always neck-related → Fact: Thumb/index night numbness often stems from carpal tunnel.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "单只手掌和手指共由多少块骨头组成？",
                    questionEn = "How many bones are in a single human hand and wrist?",
                    optionsZh = new[] { "12 块", "27 块", "42 块" },
                    optionsEn = new[] { "12", "27", "42" },
                    correctIndex = 1,
                    explanationZh = "每只手含腕骨 8 块、掌骨 5 块、指骨 14 块，合计 27 块。",
                    explanationEn = "8 carpals + 5 metacarpals + 14 phalanges = 27 bones per hand."
                }
            });

            // ==================== LEGS & JOINTS ====================
            AddSymmetric("left_leg_skin", "right_leg_skin", new AnatomyScienceInfo
            {
                systemZh = "血管与被皮系统", systemEn = "Vascular & Skin",
                funFactZh = "小腿肌肉被称为人体「第二心脏」，行走收缩时将静脉血逆重力泵回心脏！",
                funFactEn = "Calf muscles act as a 'second heart,' pumping venous blood upward against gravity!",
                functionsZh = "• 浅表与深静脉瓣膜协同防止血液倒流\n• 股四头肌与腓肠肌驱动站立、行走与跳跃\n• 下肢皮肤抵御磨擦并参与体温调节",
                functionsEn = "• Leg vein valves prevent blood pooling\n• Thigh & calf muscles power walking and jumping\n• Skin shields lower limbs from abrasion",
                conditionsZh = "静脉曲张 · 深静脉血栓 (DVT) · 下肢动脉硬化 · 足癣",
                conditionsEn = "Varicose Veins · DVT · Peripheral Artery Disease",
                dailyCareZh = "• 避免久站久坐，每小时踮脚尖勾脚踝 20 次\n• 长途乘机/乘车多饮水并定时活动下肢\n• 静脉曲张早期可遵医嘱穿戴医用弹力袜",
                dailyCareEn = "• Do 20 ankle pumps hourly when sitting/standing\n• Stay active and hydrated during long flights\n• Consider compression socks if prone to swelling",
                mythFactZh = "误区：单侧小腿突然肿胀按一按能消肿 → 真相：若是深静脉血栓，按摩会导致血栓脱落引起致命肺栓塞！",
                mythFactEn = "Myth: Massage sudden one-sided calf swelling → Fact: NEVER massage possible DVT—risk of lung clot!",
                quiz = new ScienceQuizItem
                {
                    questionZh = "被医学界称为人体「第二心脏」的部位是？",
                    questionEn = "Which area is nicknamed the body's 'second heart'?",
                    optionsZh = new[] { "小腿肌肉群", "手腕", "头皮" },
                    optionsEn = new[] { "Calf muscles", "Wrists", "Scalp" },
                    correctIndex = 0,
                    explanationZh = "小腿肌泵收缩能有效挤压深静脉瓣膜推动血液回流心脏。",
                    explanationEn = "Calf contractions squeeze leg veins to push blood back up toward the heart."
                }
            });

            AddSymmetric("left_leg_bones", "right_leg_bones", new AnatomyScienceInfo
            {
                systemZh = "骨骼系统", systemEn = "Skeletal System",
                funFactZh = "大腿的股骨是人体最长、最坚固的骨头，能承受超过自身体重数倍的冲击！",
                funFactEn = "The femur is your longest, strongest bone—tougher than concrete under compression!",
                functionsZh = "• 承托全身重量并传递行走、奔跑地面反作用力\n• 长骨骨髓腔持续制造红细胞、白细胞与血小板\n• 与髋、膝、踝协同形成灵活步态",
                functionsEn = "• Supports body weight and absorbs stride impact\n• Bone marrow produces new blood cells\n• Connects hip, knee, and ankle levers",
                conditionsZh = "股骨/胫骨骨折 · 骨质疏松 · 胫骨应力综合征",
                conditionsEn = "Femur/Tibia Fracture · Osteoporosis · Shin Splints",
                dailyCareZh = "• 适度负重运动（快走、慢跑）刺激骨密度维持\n• 每日晒太阳 15~20 分钟合成活性维生素 D\n• 老年人居家防滑防跌倒，定期做骨密度检测",
                dailyCareEn = "• Weight-bearing exercise maintains bone strength\n• Get 15–20 min safe sunlight for vitamin D\n• Prevent slips/falls at home and screen bone density",
                mythFactZh = "误区：年纪大了骨头变脆无法预防 → 真相：年轻期储蓄峰值骨量、中老年坚持钙+维D+抗阻运动可显著延缓。",
                mythFactEn = "Myth: Bone loss is unavoidable → Fact: Exercise, calcium, and vitamin D strongly protect bones.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "人体最长且最坚硬的骨头是？",
                    questionEn = "What is the longest and strongest bone in the human body?",
                    optionsZh = new[] { "肱骨", "股骨（大腿骨）", "肋骨" },
                    optionsEn = new[] { "Humerus", "Femur (thigh bone)", "Rib" },
                    correctIndex = 1,
                    explanationZh = "股骨约占人体身高的四分之一，是最强壮的承重长骨。",
                    explanationEn = "The femur accounts for roughly a quarter of a person's height."
                }
            });

            AddSymmetric("left_hip", "right_hip", new AnatomyScienceInfo
            {
                systemZh = "关节系统", systemEn = "Articular System",
                funFactZh = "深埋骨盆内的髋关节非常稳固，上下楼梯时承受的压力可达体重的 3~4 倍。",
                funFactEn = "The deep hip socket endures 3–4× your body weight on every stair step!",
                functionsZh = "• 连接上半身躯干与下肢承重支柱\n• 支持大腿前抬、后伸、外展与旋转\n• 缓冲走路和跳跃时传导至骨盆的震动",
                functionsEn = "• Transfers upper-body weight to the legs\n• Enables wide walking, squatting, and rotating\n• Absorbs impact between ground and spine",
                conditionsZh = "股骨头坏死 · 髋骨关节炎 · 股骨颈骨折 · 滑囊炎",
                conditionsEn = "Hip Arthritis · Hip Fracture · Bursitis · AVN",
                dailyCareZh = "• 避免长时间跷二郎腿导致骨盆倾斜劳损\n• 控体重，减轻每一步对髋软骨的磨损\n• 避免长期大量饮酒与滥用激素（防股骨头坏死）",
                dailyCareEn = "• Avoid crossing legs for long periods\n• Maintain healthy weight to protect cartilage\n• Limit excess alcohol to safeguard femoral head blood flow",
                mythFactZh = "误区：腹股沟痛只是肠胃或拉伤 → 真相：髋关节病变最常表现为腹股沟深部隐痛和盘腿受限。",
                mythFactEn = "Myth: Groin ache is only a stomach or muscle issue → Fact: It is often the earliest sign of hip joint wear.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "髋关节出现早期退变或病变时，最常见的疼痛位置是？",
                    questionEn = "Early hip joint pain is most commonly felt in the:",
                    optionsZh = new[] { "腹股沟深处或臀深部", "足底中心", "手肘内侧" },
                    optionsEn = new[] { "Deep groin or buttock", "Bottom of foot", "Inner elbow" },
                    correctIndex = 0,
                    explanationZh = "髋关节位置较深，其疼痛多投射至腹股沟前内侧而非体表侧面。",
                    explanationEn = "Deep hip joint irritation typically radiates into the front groin crease."
                }
            });

            AddSymmetric("left_knee", "right_knee", new AnatomyScienceInfo
            {
                systemZh = "关节系统", systemEn = "Articular System",
                funFactZh = "半月板像两块月牙形「天然减震垫」，默默吸收你每走一步的冲击力！",
                funFactEn = "Your crescent-shaped menisci act as precision shock absorbers on every step!",
                functionsZh = "• 完成弯曲与伸直，支撑站立、步行和蹲起\n• 半月板分散关节压力并增加稳定性\n• 交叉韧带防止小腿骨过度前后错动",
                functionsEn = "• Supports standing, walking, and squatting\n• Meniscus distributes joint load smoothly\n• ACL/PCL ligaments prevent bone sliding",
                conditionsZh = "骨关节炎 · 半月板损伤 · 韧带撕裂 · 滑膜炎",
                conditionsEn = "Osteoarthritis · Meniscus Tear · ACL Injury · Synovitis",
                dailyCareZh = "• 靠墙静蹲等动作强化股四头肌「护膝肌群」\n• 控制体重：每减重 1 kg，膝关节压力减少约 3~4 kg\n• 避免长时间深蹲跪姿及未热身急停变向",
                dailyCareEn = "• Strengthen quads (wall sits) to shield knees\n• Losing 1 kg cuts ~3–4 kg off knee load\n• Avoid prolonged deep squats or cold pivots",
                mythFactZh = "误区：膝盖一响就是坏了 → 真相：无痛清脆弹响多为气泡破裂；伴疼痛、肿胀或卡顿交锁才需就诊。",
                mythFactEn = "Myth: Clicking knees mean damage → Fact: Painless pops are normal; pain, swelling, or locking need care.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "体重每增加 1 kg，上下楼梯时膝关节承受的额外压力约为？",
                    questionEn = "Each extra 1 kg of body weight adds how much load to knees on stairs?",
                    optionsZh = new[] { "约 0.5 kg", "约 3~4 kg", "无变化" },
                    optionsEn = new[] { "~0.5 kg", "~3–4 kg", "No change" },
                    correctIndex = 1,
                    explanationZh = "上下楼梯时力学杠杆放大，控重是保护膝软骨最有效的方法之一。",
                    explanationEn = "Stair mechanics multiply force 3–4×—weight management protects knee cartilage."
                }
            });

            AddSymmetric("left_foot", "right_foot", new AnatomyScienceInfo
            {
                systemZh = "关节与承重系统", systemEn = "Foot & Ankle System",
                funFactZh = "双足共有 52 块骨头，天然的足弓像弹簧桥梁一样吸收地面冲击并推进步伐。",
                funFactEn = "Both feet hold 52 bones arranged in springy arches that cushion every stride!",
                functionsZh = "• 踝关节灵活适应高低不平地面保持平衡\n• 跟腱储存并释放跑步弹跳能量\n• 足底筋膜支撑足弓完成稳健蹬地",
                functionsEn = "• Ankle adapts smoothly to uneven ground\n• Achilles tendon powers push-off & jumping\n• Plantar fascia supports elastic foot arches",
                conditionsZh = "踝关节扭伤 · 足底筋膜炎 · 痛风性关节炎 · 甲沟炎",
                conditionsEn = "Ankle Sprain · Plantar Fasciitis · Gout · Ingrown Nail",
                dailyCareZh = "• 选择合脚有足弓支撑与缓震功能的运动鞋\n• 趾甲平剪勿剪过深，防止嵌甲发炎\n• 预防痛风：少高嘌呤海鲜内脏、少含糖饮料、多饮水",
                dailyCareEn = "• Wear supportive shoes with cushioned soles\n• Trim toenails straight across to prevent ingrowns\n• Reduce sugary drinks & high-purine foods (gout)",
                mythFactZh = "误区：崴脚不骨折随便抹红花油使劲揉 → 真相：急性期揉搓热敷会加重皮下出血，应遵循 RICE（休息/冰敷/加压/抬高）。",
                mythFactEn = "Myth: Rub hot oil into a fresh sprain → Fact: Use RICE (Rest, Ice, Compression, Elevation) first.",
                quiz = new ScienceQuizItem
                {
                    questionZh = "夜间大脚趾关节突发剧痛红肿发热，最常见的代谢性疾病是？",
                    questionEn = "Sudden overnight red, swollen, painful big toe is classic for:",
                    optionsZh = new[] { "足底筋膜炎", "痛风", "甲沟炎" },
                    optionsEn = new[] { "Plantar fasciitis", "Gout", "Ingrown nail" },
                    correctIndex = 1,
                    explanationZh = "血尿酸升高形成尿酸盐结晶沉积在第一跖趾关节引发急性痛风发作。",
                    explanationEn = "Uric acid crystals commonly trigger acute inflammation in the big-toe joint."
                }
            });

            return dict;
        }

        private static AnatomyScienceInfo CloneWithId(AnatomyScienceInfo src, string newId)
        {
            return new AnatomyScienceInfo
            {
                partId = newId,
                systemZh = src.systemZh,
                systemEn = src.systemEn,
                funFactZh = src.funFactZh,
                funFactEn = src.funFactEn,
                functionsZh = src.functionsZh,
                functionsEn = src.functionsEn,
                conditionsZh = src.conditionsZh,
                conditionsEn = src.conditionsEn,
                dailyCareZh = src.dailyCareZh,
                dailyCareEn = src.dailyCareEn,
                mythFactZh = src.mythFactZh,
                mythFactEn = src.mythFactEn,
                quiz = src.quiz
            };
        }
    }
}
