# 《筽祀牻》（OSM）地区设计文档

> 依据：`FunGame.Core/src/Entity/Explore/Region.cs`、`FunGame.Testing-v3/OshimaGameModules/Regions/*.cs`、`Units/Region*.cs`、`Items/SpecialItem/*.cs`、`modules/oshima-studios/oshima.fungame.items.json`、`WebAPI/Tests/FunGameService.cs`
> 定位：地区是玩家**探索与收获的主要来源**——天气与动态生成决定「能遇到什么」，作物与装备决定「能收获什么」，三类任务决定「为什么去」。
> 配套文档：职业流派见 `docs/oshima-class-design.md`；世界观剧情见 `OshimaGameModules/Stories/Stories.txt`。

---

## 0. 设计总览

### 0.1 内容规模

| 层级 | 数量 | 说明 |
|---|---:|---|
| 地区（`OshimaRegion`） | 13 | 1 座主城 `铎京城`(Id 0) + 12 个探索地区(Id 1–12)，已按 Id 顺序注册于 `FunGameService.cs:126-140` |
| 地区头目（`RegionCharacter`） | 20 | ID 10101–11202，随机属性，支持天气谓词 |
| 地区生物（`RegionUnit`） | 20 | ID 20101–21202，`IsUnit=false`（作环境单位），支持天气谓词 |
| 采集作物（`RegionItem`） | 23 | ID 180101–181203，`ItemType.SpecialItem`，锻造素材 |
| 探索任务（`QuestExploration`） | 60 | 持续 20 / 即时 20 / 渐进 20 |
| 地区装备（`Others.region`） | 115 | 与 Id 1–12 一一对应，另 32 件通用/新手装无地区标签 |

### 0.2 三层收获闭环（设计目标）

```
探索准入（探索许可 + 地区难度 + 天气）
        ↓
地区遭遇（头目 / 生物 / 天气谓词动态生成）
        ↓
三类任务驱动 ──→ 采集作物（Crops 180xxx）──→ 锻造 / 兑换装备（11540–14553）
        ↓                                            ↑
地区掉落（Region.Items，按 Others.region 装配）──────┘
        ↓
装备被动（Effects / 8032）反馈职业流派构筑 → 挑战更高难度地区
```

> **现状提示**：数据层的地区设定、作物、装备标签、任务文案均已完备，但 `Region.Items` 全空、`Others.region` 无运行时代码读取、地区类无独立玩法入口。§6 给出把这张图接通的落地清单。

---

## 1. 数据结构与继承体系

### 1.1 核心基类

`FunGame.Core/src/Entity/Explore/Region.cs:7-39`：

| 成员 | 类型 | 用途 |
|---|---|---|
| `Description` / `Category` | `string` | 地区描述与分类（奇异/生态/矿区/机械/世外/此地） |
| `Characters` / `Units` | `HashSet<Character>` / `HashSet<Unit>` | 头目与生物 |
| `Crops` / `Items` | `HashSet<Item>` | 采集作物 / 地区掉落 |
| `Weather` / `Temperature` / `Weathers` | `string` / `int` / `Dictionary<string,int>` | 天气→温度表，`ChangeWeather()`、`ChangeRandomWeather()` 切换 |
| `Difficulty` | `RarityType` | 探索难度星级（OneStar–FiveStar） |
| `NPCs` / `Areas` | `List<string>` | NPC 名与子区域（如「悖论深井」「永昼庭园」） |

### 1.2 模组扩展层

`OshimaGameModules/Regions/OshimaRegion.cs:10-93`：

```csharp
public class OshimaRegion : Region
{
    public new HashSet<RegionCharacter> Characters { get; } = [];  // 强类型遮蔽
    public new HashSet<RegionUnit> Units { get; } = [];
    public new HashSet<RegionItem> Crops { get; } = [];
    public Dictionary<string, QuestExploration> ContinuousQuestList { get; set; } = [];
    public Dictionary<string, QuestExploration> ImmediateQuestList { get; set; } = [];
    public Dictionary<string, QuestExploration> ProgressiveQuestList { get; set; } = [];
}
public class QuestExploration(string description, string item = "")
{
    public string Description { get; set; } = description;
    public string Item { get; set; } = item;   // 指向 Crops 中的作物名
}
```

`ToString()`（:24-86）按「编号 / 天气 / 温度 / 描述 / 区域 / 头目 / 生物 / 作物 / NPC / 掉落 / 任务 / 探索难度」输出地区卡片，`== 掉落 ==` 段读取基类 `Items`。

### 1.3 动态生成三件套

| 类 | 位置 | 关键特性 |
|---|---|---|
| `RegionCharacter` | `Units/RegionCharacter.cs:7-55` | 20 个地区头目，随机 `PrimaryAttribute` 与 `InitialSTR/AGI/INT`（共 61 点）+ 成长（61 点）、`InitialSPD 220-451`，带 `GenerationPredicates` |
| `RegionUnit` | `Units/RegionUnit.cs:5-25` | `IsUnit => false`（不参与单位判定），随机属性，`GenerationPredicates` |
| `RegionItem` | `Items/SpecialItem/RegionItem.cs:6-22` | 构造 `RegionItem(id, name, description, story, quality, predicates)`，`ItemType.SpecialItem`，带 `GenerationPredicates` |

三者共享 `HashSet<Func<Region, bool>> GenerationPredicates`：只有全部谓词对目标地区/天气返回 `true` 时才生成。

### 1.4 准入凭证

`Items/SpecialItem/探索许可.cs:6-12`：`Id = SpecialItemID.探索许可 = 18999`，`ItemType.SpecialItem`、`QualityType.White`，文案设定为「铎京探索者协会发放的地区准入证明，可接取探索任务并享受协会救援与协助服务」。这是**主线铎京城与 12 个探索地区的世界观接口**。

### 1.5 注册方式与编号规范

- 地区：`FunGameService.InitFunGame()` 中 `Regions.AddRange([...])`（`FunGameService.cs:126-140`），按 Id 0→12 升序；`Reload()` 先 `Regions.Clear()`（:156）再重建。地区类均为无参构造，构造时通过 `ChangeRandomWeather()` 初始化天气。
- 编号段（严格分组，新增地区须延续）：
  - 地区 `Id`：0 主城、1–12 探索地区
  - 头目 `10101–11202`（`1x0y1/2`，x=地区 Id）
  - 生物 `20101–21202`（`2x0y1/2`）
  - 作物 `180101–181203`（`18x0yz`）
  - 装备 `Others.region`：等于地区 Id

---

## 2. 地区分类与探索梯度

### 2.1 类别语义

| Category | 地区 | 探索母题 |
|---|---|---|
| 此地 | 铎京城(0) | 主城、科技中枢、探索者协会所在地，无战斗/采集/任务 |
| 奇异 | 银辉城(1)、永霜裂痕(4)、千瞳镜湖(6)、时之荒漠(7)、谵妄海市(8) | 现实法则被改写（悖论、时间倒转、镜像、时间沙海、认知幻觉） |
| 生态 | 瑟兰薇歌林海(2)、腐萤沼渊(9)、双生月崖(10)、棱镜骨桥(11) | 奇异生命体与共生/记忆生态 |
| 矿区 | 永燃坩埚(3) | 火山锻造、矿石开采、活体金属 |
| 机械 | 齿轮坟场(5) | 上古机械文明、活体建筑、改造 |
| 世外 | 泰坦遗迹(12) | 世界调试法则、符文与神经矿脉 |

### 2.2 难度与装备品质梯度

`Difficulty` 星级与 `Others.region` 装备的平均品质 **并非线性正相关**，品质更取决于地区「主题稀有度」：

| 地区 | 难度 | 装备数 | 平均品质 | 橙红(Q4+) | 特征 |
|---|---|---:|---:|---:|---|
| 永燃坩埚(3) | ★1 | 10 | 2.90 | 3 | 新手矿区，品质最低 |
| 千瞳镜湖(6) / 齿轮坟场(5) | ★2 | 9 / 8 | 3.44 / 3.50 | 5 / 4 | 入门进阶 |
| 瑟兰薇歌林海(2) / 泰坦遗迹(12) | ★3 | 12 / 12 | 3.25 / 3.25 | 5 / 6 | 中段（数量多、品质平） |
| 时之荒漠(7) / 谵妄海市(8) / 腐萤沼渊(9) / 双生月崖(10) | ★4 | 8 / 7 / 6 / 11 | 3.50 / 4.14 / 4.33 / 3.55 | 3 / 6 / 5 / 7 | 高稀有度跃升 |
| 银辉城(1) / 永霜裂痕(4) / 棱镜骨桥(11) | ★5 | 13 / 9 / 10 | 3.15 / 4.11 / 4.30 | 4 / 7 / 9 | 顶级，棱镜骨桥橙红占比最高(9/10) |
| 无地区标签 | — | 32 | 1.44 | 2 | 新手装 / 通用 / 活动彩蛋（平均 Q0–Q2） |

> 设计含义：若要做「难度递进的真实掉落」，需在运行时把 `Difficulty` 纳入品质权重，而不是只依赖当前静态装备列表。

---

## 3. 12 个探索地区完整设定表

每个地区均含 `Description`、`Category`、`Weathers`（天气→温度）、`Difficulty`、`Characters`、`Units`、`Crops`、`NPCs`、`Areas` 及三类任务。

| Id | 地区 | 天气/温度 | 难度 | 头目 | 生物 | 作物 | NPC / 子区域 | 装备 |
|---:|---|---|---:|---|---|---|---|---:|
| 0 | 铎京城 | 酷暑39/炙热33/晴朗26/多云20/暴雨14/寒冷6/严寒-7/霜冻-18 | — | — | — | — | 主城，无 | 0 |
| 1 | 银辉城 | 晴朗20 / 星光16 | ★5 | 失控的悖论引擎、星辉巨母 | 星银守卫、星辉水母 | 星银合金、液态月光、星辉凝露 | 莉娅、沉默守卫G-7 / 悖论深井、星屑回廊、星辉水域、上城区、旧街道 | 13 |
| 2 | 瑟兰薇歌林海 | 多云15 / 晴朗24 | ★3 | 旋律古龙、圣树守护者 | 荧光精灵、蜜蜡蜂 | 荧蓝汁液、可编程蜜蜡 | 老祭司苔藓须、封喉歌者 / 古龙沉眠地穴、立体蜂巢市集 | 12 |
| 3 | 永燃坩埚 | 高温60 / 炎热45 | ★1 | 岩浆之王、熔岩巨兽 | 岩浆鱿鱼、火焰元素 | 活体金属苔藓、深渊火钻 | "铁颚"巴拉克、苔丝夫人 / 鱿熔血池、活体锻炉 | 10 |
| 4 | 永霜裂痕 | 极寒-25 | ★5 | 时空扭曲者 | 冰霜傀儡 | 时霜药剂、冰封记忆 | 艾萨克、冻伤的信使 / 时钟哨塔、记忆回廊 | 9 |
| 5 | 齿轮坟场 | 沙尘30 / 阴暗-5 | ★2 | 报废的构装巨龙、回廊之心 | 齿轮傀儡、改造士兵 | 机械核心碎片、活体魔力血 | "噬罪者"、7号改造体 / 忏悔教堂、造物车间 | 8 |
| 6 | 千瞳镜湖 | 阴沉10 / 微风8 | ★2 | 镜像之主 | 镜像守卫 | 量子纠缠碎片 | 奥尔加、溺亡观测者 / 倒影城、千瞳之巢 | 9 |
| 7 | 时之荒漠 | 沙尘暴35 / 不稳定38 | ★4 | 时间吞噬者、时之君王 | 流沙蝎、时之蝎 | 时间碎片、时凝液 | 卖沙人、循环勘探队 / 昨日之城、时漏绿洲、沙丘核心 | 8 |
| 8 | 谵妄海市 | 迷幻20 | ★4 | 梦魇之主 | 思维寄生虫 | 梦境碎片 | 认知矫正师、洛伦佐 / 梦境交易所、幻疡医院 | 7 |
| 9 | 腐萤沼渊 | 潮湿22 | ★4 | 共生母体 | 沼泽毒虫 | 菌类样本 | 伊芙琳、溃烂猎人 / 母体神经丛、诱捕菌林 | 6 |
| 10 | 双生月崖 | 永昼15 / 永夜-10 | ★4 | 昼夜守护者、星空巨兽 | 光鹰、浮空岛灵 | 影玫瑰、星锚晶石 | 守夜人卡尔、星锚祭司 / 永昼庭园、永夜墓园、星锚之地、中央之岛 | 11 |
| 11 | 棱镜骨桥 | 雾气14 / 阴森8 | ★5 | 远古影狼、骸骨巨龙 | 棱镜幽灵、幽灵水手 | 晶化记忆孢子、虚空骨髓、神经蕨类、龙骨碎片 | 骸骨诗人、"船长" / 骸鲸观星台、幽灵船坞 | 10 |
| 12 | 泰坦遗迹 | 雷暴5 / 幽暗10 | ★3 | 雷霆泰坦、矿脉之心 | 雷霆元素、晶簇守卫 | 泰坦符文石、神经宝石、矿脉神经纤维 | 泰坦刻录员、矿痛共生体 / 神经矿脉、雷霆王座、裁决矩阵 | 12 |

**天气机制的玩法意义**：`ChangeRandomWeather()` 在构造时随机选定天气；`ChangeWeather(string)` 可按表切换并同步温度（`Region.cs:22-39`）。天气既是环境叙事（极寒 -25℃、高温 60℃），也是动态生成的筛选条件（见 §4）。

---

## 4. 天气与动态生成机制

### 4.1 谓词驱动的遭遇生成

`GenerationPredicates` 让同一地区在不同天气下产出不同的生物与作物。当前唯一完整实现是**双生月崖**（`Regions/Ecology.cs:75-78`）：

```csharp
Units.Add(new(21001, "光鹰", [(r => r.Weather == "永昼")]));
Units.Add(new(21002, "浮空岛灵", [(r => r.Weather == "永夜")]));
Crops.Add(new(181001, "影玫瑰", "锻造物品的材料。", "只在绝对黑暗中盛开。",
    QualityType.White, [(r => r.Weather == "永夜")]));
Crops.Add(new(181002, "星锚晶石", "锻造物品的材料。", "蕴含空间束缚能量。",
    QualityType.White, [(r => r.Weather == "永昼")]));
```

配合设定「切换昼夜时若未能撤离，将触发空间湮灭」，形成「天气窗口 → 采集 / 战斗 / 撤离」的高风险节奏。

### 4.2 扩展建议

其余地区目前只填了静态 `Weathers`，尚未给生物/头目/作物挂谓词。建议按地区母题补充：
- 银辉城：`星光` 天气限定星辉水母与「星辉凝露」；`晴朗` 限定星银守卫
- 永霜裂痕：`极寒` 下冰霜傀儡强化，且「时霜药剂」与认知扭曲事件联动
- 时之荒漠：`沙尘暴` 限定「昨日之城」幻影与「时间碎片」；`不稳定` 限定「时之蝎」狂暴
- 泰坦遗迹：`雷暴` 限定雷霆元素与「泰坦符文石」（任务文案已有「避开雷暴时段/每逢子时」）

谓词签名 `Func<Region, bool>` 也可扩展为读取 `Difficulty`、任务状态、玩家声望/探索许可等级，作为地区准入与稀有遭遇的统一判定入口。

---

## 5. 三类探索任务体系

`OshimaRegion` 的三张任务字典各司其职，共 60 条，键为任务名，值为 `QuestExploration(Description, Item)`。

| 类型 | 数量 | 语义 | 触发设计 |
|---|---:|---|---|
| `ContinuousQuestList` | 20 | 持续型：建立观测站/实验室、长期研究与警戒（如「悖论引擎的暗涌之息」「星锚之地的束缚警戒」） | 地区驻留 / 声望达到阈值后常驻可接，周期性结算 |
| `ImmediateQuestList` | 20 | 即时型：限时危机（文案多含「三刻钟内」「一小时内」「十分钟内」「五分钟内」） | 天气/事件触发的限时响应，失败有后果 |
| `ProgressiveQuestList` | 20 | 渐进采集型：描述含 `{0}` 占位，且 `Item` 指向某作物名 | 收集指定数量 `Crops` 提交，`{0}` 渲染为目标数量 |

**渐进任务的 Item 绑定示例**（`Regions/Anomaly.cs:35-36`、`Mineral.cs:31-32`）：

```csharp
ProgressiveQuestList.Add("月光萃取计划",
    new("前往银辉城，采集 {0} 份液态月光（避开月光洪流的**时段/每夜丑时三刻）。", item: "液态月光"));
ProgressiveQuestList.Add("火钻精炼协议",
    new("在永燃坩埚矿工灵魂烙印的指引下获取 {0} 颗深渊火钻…", item: "深渊火钻"));
```

`Item` 与 `Crops` 中的作物名严格一致，可直接作为采集计数与任务交付的关联键。任务文案还内嵌了「避开时段」「温度/环境要求」等玩法提示，是天气谓词与探索节奏的设计线索。

---

## 6. 装备与地区的收获映射

### 6.1 唯一结构化关联：`Others.region`

`oshima.fungame.items.json`（147 件装备）中 115 件带 `"Others": { "region": N }`（N = 1–12），由 `ItemConverter.cs:115-127` 将未知键写入 `Item.Others` 字典并随 `Copy()` 传递（`Item.cs:758-766`）。

| region | 地区 | 装备数 | 代表装备 |
|---:|---|---:|---|
| 1 | 银辉城 | 13 | 黯星之刃、羔羊颂、悖论胎衣、星穹智核 |
| 2 | 瑟兰薇歌林海 | 12 | 银月弓、血脉协奏曲、终焉之紫荆花、绝唱留声机 |
| 3 | 永燃坩埚 | 10 | 熔岩裂刃、炽心熔炉、火钻圣碑 |
| 4 | 永霜裂痕 | 9 | 时渊弦歌、时光的遗嘱、时空裂痕之眼 |
| 5 | 齿轮坟场 | 8 | 忏悔齿轮、机械星、忏悔圣经 |
| 6 | 千瞳镜湖 | 9 | 千瞳折跃、镜癌、千瞳同调 |
| 7 | 时之荒漠 | 8 | 昨日借据、紫苑、时之沙漏、君王朝露皿 |
| 8 | 谵妄海市 | 7 | 谵妄探戈、梦魇织心、梦魇珊瑚石 |
| 9 | 腐萤沼渊 | 6 | 母体赐胎、菌网摇篮、菌脑星环 |
| 10 | 双生月崖 | 11 | 黑千鸟·白千鸟、永恒婚礼、星锚脐轮 |
| 11 | 棱镜骨桥 | 10 | 镇魂铃、骨桥挽歌、棱镜安魂曲、虚空行者的残章 |
| 12 | 泰坦遗迹 | 12 | 罚罪之楔、泰坦谬论、创世胚胎 |
| 无 | 通用/新手 | 32 | 花剑、木杖、圣洁之盾、金箍棒、节日限定等 |

### 6.2 装备的被动技能化

147 件全部为**被动装备**：`Skills.Active = null`，`Skills.Passives` 各 1 项（`SkillType=3`），效果通过 `Effects[].Id + 参数键` 表达：
- 旧式单一效果：`8001 exatk`（花剑 +20）、`8002 exdef`、`8003/8004/8005 exstr/exagi/exint`、`8009 exspd`、`8019 expdr`、`8020 mdftype/mdfvalue`、`8021/8022 exhr/exmr`
- 新式复合容器 `8032`：单条效果承载多属性，如「火钻圣碑」`{exppt:0.25, exatk2:0.25}`、「时之沙漏」9 参数含 `excdr/exacc/nahtr2/exer:-0.1`（带负面权衡）、「泰坦谬论」`{mdftype:0, mdfvalue:0.24, exls:0.15}`
- 概率触发 `8033 {p}`：金箍棒「普攻 60% 无视闪避」

### 6.3 叙事与采集的双绑定

`BackgroundStory` 普遍引用所在地区的头目、生物、作物，构成「地区 → 素材 → 装备」闭环：
- 「黯星之刃」(region 1)：「从银辉城悖论引擎泄露的能量中淬炼而成」
- 「火钻圣碑」(region 3)：同时引用熔岩巨兽、岩浆鱿鱼、深渊火钻、活体金属苔藓
- 「千瞳同调」(region 6)：「镜像之主剜出湖底千枚瞳孔门…」
- 「泰坦谬论」(region 12)：「泰坦调试世界时废弃的创世草案」

23 种作物 ID（180xxx）与装备 ID（11540–14553）**完全分离**，且作物正是渐进任务的交付物 → 设计意图为「采集作物 → 锻造/兑换地区装备」，而非直接掉落成品。

---

## 7. 运行时断点（待接线清单）

| # | 断点 | 证据 | 影响 |
|---|---|---|---|
| 1 | `Others.region` 无人消费 | 全仓无 `Others["region"]` 读取 | 无法按地区筛选掉落/展示来源 |
| 2 | `Region.Items`（掉落）全空 | `Regions/*.cs` 只填 `Crops`；`OshimaRegion.ToString():64-74` 的「== 掉落 ==」恒空 | 地区战斗/探索不产装备 |
| 3 | 地区类无玩法入口 | 仅在 `FunGameService.Regions` 注册，无 `RegionSet`/管理器/API | 天气、任务、头目不可达 |
| 4 | 探索许可无逻辑 | `探索许可.cs` 仅定义与文案 | 无准入判定、无协会声望/救援 |
| 5 | 作物→装备无配方 | 作物与装备 ID 分离，无合成表 | 采集成果无法兑现为装备 |
| 6 | 与主线弱耦合 | 装备故事中「铎京」1 次、「META🐴/时雨/筽祀牻」0 次 | 12 探索地区与 Stories.txt 主线尚未打通 |

---

## 8. 新地区设计 SOP

1. **定编号**：在 `Regions/` 下新建类继承 `OshimaRegion`，取 `Id = 13+`；头目 `1x0y1/2`、生物 `2x0y1/2`、作物 `18x0yz`；装备在 JSON 中补 `Others.region = 新 Id`。
2. **写地区元数据**：`Description`、`Category`、`Weathers`（天气→温度，至少 1 项）、`ChangeRandomWeather()`、`Difficulty`。
3. **填内容**：`Characters`/`Units`/`Crops`（按需挂 `GenerationPredicates`）、`NPCs`、`Areas`。
4. **配三类任务**：`ContinuousQuestList`（持续研究）、`ImmediateQuestList`（限时危机）、`ProgressiveQuestList`（`item` 必须指向 `Crops` 中的作物名，描述用 `{0}`）。
5. **配装备**：按 Id 段追加 8–13 件装备（武器/防具/鞋子/饰品），`Skills.Passives` 1 项 + `Effects` 用 `8032` 复合效果，`BackgroundStory` 引用本地区头目/生物/作物，`Others.region` 设为新 Id。
6. **注册**：在 `FunGameService.cs:126-140` 的 `Regions.AddRange([...])` 按 Id 升序追加 `new 新地区()`；`Reload()` 的 `Regions.Clear()` 已覆盖。
7. **验收**：构建通过 → 地区卡片 `ToString()` 含全部区块 → 天气切换与谓词生成正确 → 装备按 `Others.region` 可归属新地区 → 存档/重载后地区列表无重复。

---

## 9. 落地建议：让它成为探索与收获主来源

按优先级接通 §7 的断点：

| 阶段 | 目标 | 做法 |
|---|---|---|
| P0 | 掉落闭环 | 启动时按 `Others.region` 把 115 件装备装配到对应 `OshimaRegion.Items`，按 `Difficulty` + `QualityType` 建权重掉落表，激活 `== 掉落 ==` |
| P1 | 准入与动态遭遇 | 以 `探索许可` + `Difficulty` 控制地区解锁；`ChangeRandomWeather()` + `GenerationPredicates` 驱动生物/作物/头目刷新，并补齐其余地区的谓词（§4.2） |
| P2 | 采集→锻造闭环 | 以 `Crops` + `ProgressiveQuestList.Item` 为输入，结合 `BackgroundStory` 材料名建配方表，产出 `Others.region` 装备 |
| P3 | 任务闭环 | 把三类 `QuestExploration` 接入地区进入/事件/交付流程，`{0}` 渲染目标数量 |
| P4 | 构筑与主线联动 | 装备 `Effects`/`8032` 对接 `docs/oshima-class-design.md` 的职业属性与流派前置；通过「铎京探索者协会」声望把探索收获接入 Stories.txt 主线与阵营分支 |

> **不变量**：任何阶段都保持 `Id / 头目 / 生物 / 作物 / Others.region` 五套编号按地区 Id 对齐，且 `ProgressiveQuestList.Item` 与 `Crops` 名称一致。
