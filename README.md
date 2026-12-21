# 交互式人体科普和智能导诊系统 (SmartTriage)

基于 **Unity 6 (`6000.6.11f1`, URP 3D)** 与 **Blender 5.3** 打造的桌面端 **3D 交互式医学科普 + 智能医疗导诊** 一体化系统。支持男女双模型分层展开、36 个精细解剖结构医学科普与互动微测验、症状评估与红旗急症预警、建筑级 3D 虚拟医院科室寻路导航、可拖动自定义大模型 AI 问诊助手（DeepSeek / OpenAI / Ollama），以及中英双语实时无重启切换。

---

## 核心功能亮点

- **精致男女双 3D 解剖模型（共 72 个独立网格）**
  - 由 Blender 5.3 体素重网格雕刻并按零接缝边界分区：男性 36 件（含前列腺）与女性 36 件（独立胸廓/腰臀比例、子宫及双侧卵巢）。
  - 自定义 URP 菲涅尔半透明皮肤着色器（`MedicalSkinFresnel.shader`，带深度预通道防止 360° 旋转排序闪烁）。
  - 双 `MeshCollider` 预烘焙设计，运行时无缝切换男女模型且零卡顿。
  - 点击任意区域平滑**向外侧分层展开**（皮肤 / 骨骼 / 脏器 / 关节），配备引导线与自由居中轨道相机（上下拖动与鼠标同向，缩放无近裁剪切穿）。

- **医学科普模块（覆盖全部 36 个解剖结构）**
  - 右侧面板支持 **`智能导诊 | 医学科普`** 双模式一键切换。
  - 内置中英双语知识库：所属系统、趣味冷知识、核心生理功能、常见相关疾病、日常科学养护、常见误区辟谣。
  - 每部位均配备**互动科普小测验（3 选 1）**，点击即时判定正误并显示原理解析。
  - 热门器官专题快捷直达（心、肺、脑、肝、胃、肾）。

- **智能分诊引擎与 3D 虚拟医院科室导航**
  - 支持勾选症状、自定义主诉输入（中英文关键词匹配）、严重程度与持续时间评估，以及性别专属症状自动过滤。
  - 自动识别急症红旗信号，生成简洁要点式推荐报告（推荐科室 / 急诊预警 / 就诊准备 / 温馨提示）。
  - 弹窗内置**建筑级 4 层 3D 医院剖面模型**（广场、斑马线、绿化树、玻璃幕墙竖挺、双轿厢观光电梯、屋顶停机坪与 24 间带家具开放诊室）：**橘色高亮目标诊室 + 3D 动态流动金色虚线导航路线**，支持主/备选科室联动切换与楼层视角切换（`智能定位 / 全景4层 / 1F–4F`）。

- **可拖动 AI 问诊与科普助手**
  - 右下角悬浮胶囊支持自由拖动与展开抽屉，默认内置双模板简洁回答（科普 3 段式 / 导诊 4 段式）与离线预问诊兜底。
  - 完整兼容 **DeepSeek 官方 Chat Completions API**（含 `deepseek-chat` 与 `deepseek-reasoner`）、OpenAI 及本地 Ollama，内置 API Key 显示/隐藏切换与一键连通性测试。

- **4 步交互式新手引导与一键复位**
  - 启动自动弹出 4 步圆角引导卡片，随时可通过顶部 **`操作引导 / Guide`** 按钮重播。
  - 在 3D 导航弹窗及结果卡片均提供 **`结束导诊 / Finish`** 按钮，一键收起模型、清空症状与 AI 记录并恢复初始导诊模式，适合展厅/导医台连续使用。

- **中英双语实时切换**
  - 顶部栏 **`中文 | EN`** 实时无重启切换全部界面、解剖名、症状、科普测验、3D 地图房号与路线指引。
  - 中文使用 `SimHei_SDF`，英文自动切换至清爽现代的 `SegoeUI_SDF`（挂载中文回退字库，混排无缺字）。

---

## 界面预览

| 新手引导与男性模型总览 | 腹部分层展开 |
| :---: | :---: |
| ![新手引导与男性总览](Screenshots/01_onboarding_male.png) | ![腹部分层展开](Screenshots/03_abdomen_exploded.png) |

| 医学科普与互动微测验（心脏） | 3D 虚拟医院科室导航（橘色高亮 + 金色虚线） |
| :---: | :---: |
| ![医学科普与微测验](Screenshots/04_science_heart_zh.png) | ![3D医院科室导航](Screenshots/05_modal_3d_map_zh.png) |

<p align="center">
  <img src="Screenshots/06_english_segoe_ui.png" width="88%" alt="英文模式 Segoe UI 界面" />
  <br />
  <sub>英文模式（Segoe UI SDF 字体）与女性骨盆解剖/专属症状联动</sub>
</p>

---

## 目录结构

```text
SmartTriage/
├── Assets/
│   ├── Editor/                 # 场景一键构建脚本 SmartTriageSceneBuilder.cs
│   ├── Fonts/                  # SimHei_SDF 与 SegoeUI_SDF 动态字体资源
│   ├── Materials/              # 临床浅色工作室与半透明皮肤材质
│   ├── Models/Anatomy/         # 男性 36 件 OBJ 网格
│   │   └── Female/             # 女性 36 件 OBJ 网格
│   ├── Scenes/SmartTriage.unity
│   ├── Scripts/
│   │   ├── AI/                 # CustomAIClient.cs（DeepSeek / OpenAI / Ollama）
│   │   ├── Anatomy/            # AnatomyBodyController.cs, AnatomyPartController.cs
│   │   ├── Camera/             # TriageCameraController.cs（轨道相机与触控射线）
│   │   ├── Core/               # AppLocalization.cs, TriageEngine.cs, TriagePalette.cs
│   │   ├── Data/               # AnatomyDatabase.cs, MedicalScienceDatabase.cs
│   │   ├── Hospital/           # HospitalDirectory.cs, Hospital3DMapController.cs
│   │   └── UI/                 # SmartTriageUIController.cs 等
│   └── Shaders/                # MedicalSkinFresnel.shader
├── BlenderSource/              # Blender 5.3 源码工程与程序化雕刻脚本
├── Packages/                   # Unity UPM 依赖配置
├── ProjectSettings/            # Unity 项目配置
└── Screenshots/                # README 展示截图
```

---

## 环境与运行方式

- **Unity 版本**：Unity 6 (`6000.6.11f1`)，URP 3D + New Input System + uGUI + TextMeshPro
- **Blender 版本**（可选，仅重新生成模型时需要）：Blender 5.3
- **快速启动**：
  1. 使用 Unity Hub 打开本项目根目录。
  2. 打开 `Assets/Scenes/SmartTriage.unity` 直接点击 Play 运行（如需重新构建场景与字体资源，可点击菜单 `SmartTriage → Build Complete Scene`）。
  3. 重新导出模型可运行：
     ```powershell
     & "D:\Blender\blender.exe" --background --python "BlenderSource\blender_anatomy_sculpt.py"
     ```
  4. **AI 接入配置**：运行后点击右下角 **AI 导诊助手 → API设置**，填入 DeepSeek API Key（默认端点 `https://api.deepseek.com/chat/completions`，支持 `deepseek-chat` / `deepseek-reasoner`）即可启用在线大模型问答；未配置 Key 时自动使用本地离线预问诊与科普兜底。

---

## 免责声明

本系统仅用于**医学知识科普展示与就医科室分流参考**，不构成任何执业医师的临床诊断或治疗依据。如出现剧烈胸痛、呼吸困难、意识异常等紧急症状，请立即前往医院急诊科或拨打急救电话 `120`。
