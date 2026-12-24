# 《筽祀牻》（OSM）职业流派设计指南

> 依据：`FunGame-Core` 职业系统源码、`FunGame.Testing-v3/OshimaGameModules` 现状、`OshimaGameModules/Stories/Stories.txt`（2025-4-6 策划书）
> 目标：给出一套可落地的方法，把模组现有通用技能融入职业/流派池，并明确需要新增哪些技能。
> **边界**：本文讨论职业、流派、天赋、固有被动及其技能池，**明确排除角色自己的专属技能**（见 §0.2）。

---

## 0. 范围界定：哪些技能能用，哪些不能用

### 0.1 可用资产（非角色专属）

| 集合 | 数量 | 源码位置 | 说明 |
|---|---:|---|---|
| 通用战技 | 65 | `OshimaGameModules/Skills/战技/`、`SkillID.SkillID` 2001–2099 | `SkillType.Skill`，含 `转换战斗天赋`(2058)、`战术部署`(2098)、`过载`(2097)、`命运*` 机制技 |
| 通用魔法 | 55 | `OshimaGameModules/Skills/魔法/`、`MagicID` 1001–1055 | `SkillType.Magic`，含「·改/·复」变体、`十二宫星环`、`时间剥夺` |
| 通用被动 | 37 | `OshimaGameModules/Skills/被动/`、`PassiveID` 4013–4055 | `SkillType.Passive`，含 `先攻`、`战术余裕` 及辅助系被动 |
| 通用灵魂绑定爆发技 | 17 | `OshimaGameModules/Skills/爆发技/`、`SuperSkillID` 3013–3035 | 全部继承 `SoulboundSkill`，`FunGameService.CommonSuperSkills`，任何角色共享 |
| 装备技能 | 18 | `Items/`（`ItemPassiveID` 5001–5011、`ItemActiveID` 6001–6007） | 由物品挂载，作职业协同，不直接入池 |
| 祝福卡 | 26 | `BlessingCards/Cards/`、`BlessingCardID` 9xxx | 被动 `Skill` 载体，作构筑协同，不直接入池 |

> **易错点**：`SoulboundSkill` 是「通用共享爆发技」基类，**不是**角色专属标记；17 个 `SoulboundSkill` 全部可进职业爆发技池。

### 0.2 排除资产：角色自己的专属技能（36 个）

18 名角色 ×（1 专属被动 + 1 专属爆发技），位于 `Skills/<角色名>/`，判断标准：
1. 文件在 18 个角色目录中；
2. 构造函数接收 `Character? character` 并传入 `base(SkillType.Passive|SuperSkill, character)`；
3. 由 `WebAPI/Tests/FunGameService.cs:141-414` `AddCharacterSkills` 按 `character.Id` 注入 `character.Skills`；
4. 在 `FunGameService.InitFunGame()` 中归入 `PassiveSkills`(:64-65) / `SuperSkills`(:61-62)，而非 `CommonPassiveSkills` / `CommonSuperSkills`。

对应人物：`META马/熵灭极诣`(大岛シヤ)、`心灵之弦/千羽瞬华`(心音)、`蚀魂震击/咒怨洪流`(吖养)、`灵能反射/三相灵枢`(男甘雨)、`双生流转/变幻之心`(牛腩)、`零式崩解/零式灭杀`(铎京市长)、`少女绮想/绝对领域`(魔法少女)、`暗香疏影/残香凋零`(清香)、`破釜沉舟/宿命时律`(LUOLI66)、`累积之压/极寒渴望`(冷蓝)、`银隼之赐/身心一境`(绿拱门)、`弱者猎手/饕餮盛宴`(趣多多)、`开宫/放监`(时雨)、`八卦阵/归元环`(雷欧尼)、`深海之戟/海王星的野望`(海王星)、`雇佣兵团/全军出击`(CHAOS)、`不息之流/宿命之潮`(流)、`概念之骰/神之因果`(K神)。

**设计原则**：角色专属技能绑定人格与剧情演出（如「流」的极致回复、「大岛」的熵灭），不进入职业池；职业流派只描述「势力/流派/战斗职责」的通用战斗方式。

---

## 1. FunGame.Core 职业系统：设计前必须掌握的硬约束

核心实现位于 `FunGame-Core/src/Entity/Character/`、`src/Model/ClassPlan/`、`src/Model/ClassPlanner.cs`、`src/Api/DefaultClassRewardSettler.cs`。

### 1.1 数据结构

```
Class（职业，按 Id+"."+Name 判等）
├─ Skills / Magics / PassiveSkills / SuperSkills : HashSet<Skill>   // 四大技能池
├─ CombatTalents : Dictionary<RoleType, HashSet<Skill>>             // 天赋池，按定位索引
└─ AttributeLimit : ClassAttributeLimit?                           // 1 级初始分配上下限
SubClass（流派，构造需绑定 Class，等级委托 owner）
├─ RoleTypes : HashSet<RoleType>                                    // 提供的定位候选
└─ InherentPassives : Dictionary<int, HashSet<Skill>>              // key = 职业等级（1 / 6）
CharacterClass（角色职业规划）
├─ Classes / SubClasses / SubClassOrder / RewardLedgers
├─ MaxLearnedTalentCount = 3，同时至多 1 个战斗天赋生效
└─ CombatTalentSwitchSkill（转换战斗天赋战技，战斗内切换）
```

### 1.2 升级额度与池子配比（默认路线图 `ClassLevelUpReward.BuildDefaultTable()`）

| 职业等级 | 主动选择权 | 被动选择权 / 数值提升 | 固有被动 | 池主动技能等级 +1 | 魔法额外 +1 |
|---:|---:|---:|---:|---:|---:|
| 1 | 0 | 0 | 1 | 0 | 0 |
| 2 | 2 | 0 | 0 | 0 | 0 |
| 3 | 0 | 0 | 0 | 1 | 1 |
| 4 | 0 | 1（可换数值提升） | 0 | 0 | 0 |
| 5 | 2 | 0 | 0 | 1 | 1 |
| 6 | 0 | 0 | 1 | 0 | 0 |
| 7 | 0 | 0 | 0 | 1 | 1 |
| 8 | 2 | 0 | 0 | 1 | 1 |
| 9 | 0 | 2（可换数值提升） | 0 | 0 | 0 |
| 10 | 2 | 0 | 0 | 1 | 1 |
| **合计** | **8** | **3** | **2** | **5** | **5** |

由此得出**配池公式**：每职业主动池（战技+魔法+爆发技）建议 **10–14 个**（> 8 次选择权，保留取舍），被动池 **4–6 个**（> 3 次份额），每个流派 1 级 / 6 级各 1 个固有被动。核心天赋（`IsCombatTalentCore`）由内核自动给普攻与职业主动技能 `ExLevel += 1`。

### 1.3 十条不可违反的机制约束

1. **四池皆有效**：`DefaultClassRewardSettler.AllPoolSkills` 合并 `PassiveSkills + Skills + Magics + SuperSkills`；`SpendSkillChoice` 从全池按 `GetIdName()` 定位，按 `skill.IsActive` 扣主动/被动选择权。→ **魔法池和爆发技池可以直接放进职业，不需要改内核**。
2. **前置校验**：`CheckRequirement` 检查 `Skill.RequiredSubClass`（必须等于当前流派 IdName）与 `Skill.RequiredAttribute` / `RequiredAttributeValue`（STR/AGI/INT 阈值）。这是「同职业多流派差异化」的唯一内建钩子。
3. **属性交集**：`Class.AttributeLimit` 与 `Character.AttributeLimit` 取交集，约束 1 级初始分配（默认 30 点 + 3.0 成长，受限）；4/9 级数值提升（9 点 + 0.9 成长）不受模板限值约束。兼职默认不重复发初始分配权。
4. **定位推导**：主要定位 = 生效天赋所属 `RoleType`；次要定位按流派「所属职业等级降序、同级按 `SubClassOrder`」展开去重，至多 2 个，写回 `Character.PrimaryRoleType/SecondaryRoleTypes` 并驱动 `MOV`（Core 3 / Vanguard 6 / Guardian 5 / Support 4 / Medic 3）。
5. **天赋绑定职业、定位来自流派**：`CombatTalents` 挂在 `Class` 上，由流派 `RoleTypes` 决定可学哪些定位；`HasCombatTalentSwitch` 需 ≥2 个已学天赋才授予【转换战斗天赋】(2058)。
6. **固有被动门槛与路线图对齐**：`SubClass.InherentPassives` 的 key 只能是 1 和 6（与 `InherentPassive` 奖励档位一致），挂载时盖 `SkillSource.SubClass`。
7. **主动技能等级水位**：3/5/7/8/10 级对**整池**主动技能绝对重算等级（未习得也提升），习得时继承水位；被动恒 1 级。
8. **注册即契约**：`ClassDefinitionRegistry.Register(Func<Class>, Func<Class, SubClass>?)` 显式工厂注册；同职业多次注册会**覆盖**职业工厂 key，但各流派独立记录，归属必须用 `GetOwnerClassIdName(subIdName)` 判断；`RegisterSwitchSkill` 注册转换战技。
9. **存档/复活强依赖注册**：`ClassPlanSnapshot` 只存 IdName，经 Registry 重建；所有新职业/流派/天赋/固有被动 ID 必须在 `RegisterAll()` 注册，所有新技能 ID 必须在 `SkillModule.SkillFactory` 注册，否则读档报错、复活时 `Skill.Copy()` 反射构造失败。
10. **扩展点**：`ClassPlanner.Settler = IClassRewardSettler`、`DefaultClassRewardSettler.AttributeApplier = IClassAttributeApplier`、`ClassPlanner.Planned += ...` 配合 10 个 `IClassPlan*Event` 接口，可把剧情声望/记忆碎片/道德值接入职业规划。

---

## 2. OshimaGameModules 现状与缺口诊断

### 2.1 现有职业/流派（4 职业 7 流派）

| 职业 | 流派 | 战技池 | 被动池 | 天赋（按定位） | 固有被动 |
|---|---|---:|---:|---|---|
| 剑士 7001（`OshimaClasses.cs`） | 剑豪 7002 | 4 | 2 | Core×2 / Vanguard / Guardian | 1级 `剑士体魄`、6级 `剑豪意志` |
| 导械师 7101 | 晶枢术士 7111、铳械猎手 7112 | 10 | 4 | Core / Vanguard / Guardian / Support | 每组 1级+6级（能量感知/节点共鸣、枪械精通/穿透弹头） |
| 熵噬者 7201 | 熵灭剑徒 7211、实验体 7212 | 10 | 4 | Core / Vanguard / Guardian / Medic | 熵之亲和/剑势·灭、再生因子/熵核觉醒 |
| 深潮行者 7301 | 潮汐守卫 7311、深渊猎手 7312 | 10 | 4 | Core / Vanguard / Guardian / Medic | 潮汐之躯/海兽庇佑、深渊感知/猎杀本能 |

启动链路：`WebAPI/Program.cs:14-25` → 加载 `CharacterModule/SkillModule/ItemModule` → `FunGameService.InitFunGame()` → `OshimaClasses.RegisterAll(); OshimaWorldClasses.RegisterAll();`。

### 2.2 五个关键缺口

| # | 缺口 | 证据 | 影响 |
|---|---|---|---|
| A | **魔法池、爆发技池全空** | `OshimaWorldClasses.cs` 仅填 `Skills` 与 `PassiveSkills`；55 魔法 + 17 通用爆发技零引用 | 路线图「魔法额外 +1」与爆发技选择权形同虚设；法师/辅助流派无法成立 |
| B | **天赋与固有被动全是空占位** | 全部用 `new OpenSkill(id, name, [])`，`Effects` 为空、`Description` 为空 | 现有 30 个（16 天赋 + 14 固有被动）无任何实际数值，流派差异只体现在 `RoleTypes` 上 |
| C | **世界观角色阵营覆盖不全** | Stories.txt 中的「环大陆学者团」「时雨净化/时之泪」「铎京重置协议指挥」无对应职业或流派 | 主线关键势力无法用职业系统表达 |
| D | **同职业两流派缺少技能门槛** | `RequiredSubClass` / `RequiredAttribute` 在整个模组零使用 | 同职业下两流派可选技能完全一样，仅靠固有被动区分 |
| E | **定位覆盖不均** | `Support` 仅导械师有、`Medic` 仅熵噬者/深潮行者有；`Core` 每职业都有 | 5 种定位未在职业间形成完整战术分工 |

---

## 3. 从 Stories.txt 推导职业与流派地图

### 3.1 世界观要素 → 职业映射

| 世界观要素（Stories.txt 依据） | 现有对应 | 应补设计 |
|---|---|---|
| **铎京**：科技中枢、晶枢、导力机械、枪械军备、军事实力、重置协议（:24,43-49,126） | 导械师 → 晶枢术士 / 铳械猎手 | 「晶枢指挥官」流派（Support/Vanguard，指挥/重置协议/守护装置） |
| **META🐴**：力量即真理、吞噬能量节点、熵灭双手剑、人体实验、熵核塔（:26-28,69-77,92,115） | 熵噬者 → 熵灭剑徒 / 实验体 | 实验体流派的回复向技能与「熵失控」机制 |
| **深海同盟**：潮汐、海兽/利维坦、时之泪、雇佣兵团、暗流（:33-37,75,108-110,135-143） | 深潮行者 → 潮汐守卫 / 深渊猎手 | 潮汐/海兽系新技能、雇佣兵协同 |
| **环大陆学者团**：牛腩（流浪法师）、清香/男甘雨（智力系学者）、LUOLI66（数据分析师）、古语破译、能量流起源（:30,47,60,65-67） | **无** | **新增职业「研术师」**（74xx）：古语咏者 / 数据解析官 → 法师 + 辅助定位，吃满魔法池 |
| **时雨 / 筽祀牻之眼 / 时之泪**：能量流化身、唯一能净化污染、牺牲自身留下希望（:60,87-90,108,130） | 仅「开宫/放监」角色专属 | **新增流派「净眼守望」**（可挂学者团或独立职业「净眼行者」75xx）：强驱散 + 复苏 + 净化污染 |
| **配套系统**：阵营声望、记忆碎片、战术手册、道德值（:126,150-155） | 仅剧情层 | 通过 `IClassPlan*Event` 挂钩流派解锁、天赋前置、结局分支 |

### 3.2 阵营 × 定位矩阵（5 定位：Core / Vanguard / Guardian / Support / Medic）

| 阵营/职业 | Core | Vanguard | Guardian | Support | Medic |
|---|:--:|:--:|:--:|:--:|:--:|
| 铎京·导械师 | ✔ | ✔ | ✔ | ✔ | — |
| META🐴·熵噬者 | ✔ | ✔ | ✔ | — | ✔ |
| 深海·深潮行者 | ✔ | ✔ | ✔ | — | ✔ |
| 学者团·研术师（新） | ✔ | — | — | ✔ | ✔ |
| 净眼行者（新，或作学者团第三流派） | — | — | ✔ | ✔ | ✔ |

> 这样每个定位至少有 2 个阵营可提供，且每个阵营都有明确战术身份：铎京=秩序/控场/指挥，META🐴=爆发/收割/再生，深海=承伤/突袭/召唤，学者团=法术/情报/辅助，净眼=净化/守护。

---

## 4. 职业/流派设计 SOP

1. **定号段**（沿用现有 `7x01` 职业 / `7x11`、`7x12` 流派 / `7x21–7x24` 天赋 / `7x31–7x34` 固有被动规则，避开 70/71/72/73）
   - 新增职业取 `7401`（研术师·学者团）、`7501`（净眼行者）；若把净眼作为学者团第三流派，则用 `7413`，天赋 `7425/7426`、固有被动 `7435/7436`；
   - 新技能 ID：`MagicID` 1056+、`SkillID` 2090–2096（避开 2097/2098/2099）、`PassiveID` 4056+、`SuperSkillID` 3036+。
2. **写属性模板** `ClassAttributeLimit`：按势力气质设置 STR/AGI/INT 与成长上下限，注意必须与角色模板有交集（例如学者团 `intMin: 10, strMax: 12`，深渊剑士 `strMin: 10, intMax: 12`）。
3. **配四池**：主动总量 10–14（战技/魔法/爆发技按职业定位配比）、被动 4–6；同职业两流派共享池，用 `RequiredSubClass` / `RequiredAttribute` 给关键技能加流派门槛。
4. **定天赋**：每个 `RoleType` 至少 1 个 `OpenSkill` 天赋；`Core` 定位务必给 1–2 个，使核心天赋「全主动 ExLevel+1」收益可感；参考 `OshimaClasses.cs:70-76` 同一定位多候选的写法。
5. **定固有被动**：`InherentPassives[1]` 与 `[6]` 各 1 个，1 级给身份感（如「古语识读」），6 级给质变（如「时之载体」）。
6. **补技能效果**：天赋/固有被动不可再用空 `OpenSkill(..., [])`，必须配 `OpenEffects` 参数或专用 `Effect`（见 §6.1）。
7. **注册**：在 `OshimaWorldClasses.RegisterAll()` 追加 `ClassDefinitionRegistry.Register(CreateX, Create流派A/B)`；新技能在 `SkillModule.SkillFactory` 与 `FunGameService.InitFunGame()` 的**通用集合**中注册。
8. **验收**：构建通过 → `/api/classplan/definitions` 能看到新池 → 选职业/升到 6 级/学天赋/存档往返无 error → 战斗内测试技能与定位 MOV。

---

## 5. 现有通用技能融合方案（全部排除角色专属）

### 5.1 现有 4 职业的升级配池建议

> 战技与被动保留现有 10+4 主轴；**重点补齐此前完全空闲的 `Magics` 与 `SuperSkills` 池**，并给关键技能设置流派门槛。

#### 铎京·导械师（7101）——「导力机械 + 晶枢 + 军备指挥」

| 池 | 推荐技能（现有通用，均非角色专属） |
|---|---|
| 战技（保留） | 导力装甲、回复原状、精准射击、跳跃点射、快速狙击、回复弹、闪现、疾走、号令、助威 |
| **魔法（新增）** | 导力停止、反魔法领域、沉默十字、结晶防护、结晶防护复、大地之墙、时间加速/改、时间减速、灾难冲击波、弧光消耗、根源屏障 |
| **爆发技（新增）** | 卫星激光、天堂阻灭、星杯领域、魔枪洛亚、催战鼓 |
| 被动（保留+补） | 先攻、致命节奏、迅捷步法、饼干配送；可选补 `战术余裕`（节奏向） |
| 流派门槛 | `导力装甲`、`根源屏障`、`结晶防护复` → `RequiredSubClass = 晶枢术士`；`精准射击`、`跳跃点射`、`快速狙击` → `RequiredSubClass = 铳械猎手` |

#### META🐴·熵噬者（7201）——「吞噬能量 + 熵化剑技 + 实验体再生」

| 池 | 推荐技能 |
|---|---|
| 战技（保留） | 千剑之雨、无尽剑制、光破斩、光鬼斩、断罪斩、血腥旋转、死亡制裁、灾难一掷、绝影、魔眼 |
| **魔法（新增）** | 暗物质、破碎虚空、混沌烙印、地狱之门、死亡咆哮、虚弱领域、凝胶稠絮、银色荆棘、时间剥夺、灾难冲击波 |
| **爆发技（新增）** | 歼灭、八叶灭杀、漆黑之牙、裁决塔罗、樱花无双击、炎龙倒海 |
| 被动（保留） | 征服者、黑暗收割、贪欲猎手、电刑；可选补 `竭心光环`、`幽冥剧毒` |
| 流派门槛 | `千剑之雨`、`无尽剑制`、`光破斩` → `熵灭剑徒`；`公牛之怒`（自损换能，需加入池）与回复向新技能 → `实验体` |
| 缺口 | 「实验体」强调极致回复，但通用池**没有回复向被动**。→ 由 6 级固有被动「熵核觉醒」落地回复效果，或新增 §6.2 的 `熵血再生` 被动 |

#### 深海同盟·深潮行者（7301）——「潮汐 + 海兽体魄 + 暗流猎杀」

| 池 | 推荐技能 |
|---|---|
| 战技（保留） | 鲨鱼锚击、雷索吸缚、拘束之鞭、风之鞭、岚、螺旋之刃、陀螺舞、落叶、狂刃剑舞、旋风轮 |
| **魔法（新增）** | 水之矢、水蓝轰炸、岩石之息、大地之墙、盖亚之盾、凝胶稠絮、虚弱领域、沉默十字、时间减速复 |
| **爆发技（新增）** | 泰山玄武靠、炎龙倒海、圣星光旋、卫星激光、女王之怒 |
| 被动（保留） | 海妖外壳、深海重击、不灭之握、反击螺旋；可选补 `骸骨镀层`、`自然蔽护` |
| 流派门槛 | `鲨鱼锚击`、`雷索吸缚`、`盖亚之盾` → `潮汐守卫`；`风之鞭`、`绝影`、`刀光谍影` → `深渊猎手` |

#### 剑士·剑豪（7001/7002）——教学型近战模板

保持轻量 4 战技 + 2 被动；可选补 `剑风闪`、`破邪显正` 扩池，并给 `剑心通明`/`剑意凝聚` 等天赋落地效果（§6.1）作为后续新职业的设计样板。

### 5.2 建议新增职业的配池

#### 研术师（74xx，环大陆学者团）——法师 / 辅助 / 数据解析

| 池 | 推荐技能（全部为现有通用） |
|---|---|
| 战技（辅） | 养命功、龙神功、镜花水月、风花阵、无相飞刀、天堂之吻、神圣祈祷、牺牲之箭、欢乐激发、疾走 |
| **魔法（主池，10–14）** | 冰霜攻击/冰狱冥嚎、火之矢/火山咆哮、风之轮/弧形日珥、心灵之霞/苍白地狱、次元上升、钻石星尘、鬼魅之痛、时间加速复/时间减速复、反魔法领域、十二宫星环、时间剥夺 |
| **爆发技** | 光明之环、圣洁祝福、星杯领域、催战鼓、樱花残月 |
| 被动 | 奥术彗星、风暴聚集、静电场、自然蔽护、饼干配送、战术余裕 |
| 流派 | 古语咏者（Core/Support：元素与封技，1级「古语识读」、6级「能量流共鸣」）；数据解析官（Support/Medic：时间系与回合奖励 `十二宫星环`/`命运馈赠`/`战术部署`，1级「数据演算」、6级「命运推演」） |

#### 净眼行者（75xx，或作学者团第三流派 7413）——净化 / 守护 / 时雨线

| 池 | 推荐技能（全部为现有通用） |
|---|---|
| 战技 | 神圣祈祷、欢乐激发、天堂之吻、牺牲之箭、回复弹、号令、助威、镜花水月、挑拨、陀螺舞 |
| **魔法（主）** | 圣灵术、复苏术、治愈术、治愈术复、回复术复、大地之墙、盖亚之盾、神圣祝福复、根源屏障、导力停止 |
| **爆发技** | 光明之环、圣洁祝福、星杯领域、催战鼓、裁决塔罗 |
| 被动 | 生命链接、共鸣护盾、战地巡诊、同袍之誓、援护号令、战术余裕 |
| 定位 | Guardian / Support / Medic；固有被动 1级「净眼庇佑」、6级「时之载体」（呼应时雨净化与能量载体） |

### 5.3 机制/节奏维度技能的跨职业融合

`SkillID.cs` 标注的「决策点 / 节奏维度」技能是项目最新的系统级机制，建议作为主题性共享池或特定流派标志技：

| 技能 | 现有 | 推荐归属 |
|---|---|---|
| 战术部署 2098（+2 决策点、队友再 +1） | 战技 | 导械师·晶枢指挥官 / 学者团·数据解析官 |
| 过载 2097（节奏维度） | 战技 | 熵噬者·实验体 / 铳械猎手 |
| 战术余裕 4055（每 N 回合 +2 决策点） | 被动 | 所有 Support / 指挥型流派的候选被动 |
| 催战鼓 3035（全队 +决策点 +战技配额） | 通用爆发技 | 所有职业爆发技池的共享选项 |
| 抢夺命运/命运剥夺/命运馈赠/命运之赐 2059–2062、掠夺者 4049 | 战技/被动 | 学者团·数据解析官、深海·深渊猎手（命运主题构筑） |
| 十二宫星环 1054、时间剥夺 1055 | 魔法 | 学者团主池 |

---

## 6. 需要设计的新技能清单

### 6.1 P0：把现有 30 个空占位天赋/固有被动实体化（最高优先级）

现状全部是 `new OpenSkill(id, name, [])`，`Effects` 为空。核心库已提供 **35 个参数化效果**（`Effects/OpenEffects/`）与 `DynamicsEffect`，**绝大多数无需新建 Effect 类**，只需传参数字典：

```csharp
// 例：导械师 1 级固有被动「能量感知」，通过参数字典挂载 ExMP/ExCDR
definition.InherentPassives[1] = [new OpenSkill(能量感知, "能量感知", new() {
    ["exmp"] = 20.0, ["excdr"] = 0.05
}) { Level = 1 }];
```

常用参数键：`exatk/exatk2`、`exdef/exdef2`、`exstr/exagi/exint`、`exmaxhp/exmaxmp`、`excdr`、`excritrate/excritdmg`、`exevaderate`、`exlifesteal`、`expdr/exmr`、`exmov/exspd`、`exactioncoefficient`、`accelerationcoefficient`、`physicalpenetration`、`magicalpenetration`、`ignoreevade`、`normalattackhardtimereduce`、`skillhardtimereduce`（键名不区分大小写，完整列表见 `OpenSkill.cs:21-149`）。

**建议效果表**（全部为职业机制，非角色专属）：

| 职业 | 定位天赋（Core / Vanguard / Guardian / Support / Medic） | 1 级 / 6 级固有被动（按流派） |
|---|---|---|
| 导械师 | 晶枢共鸣（导力护盾+MP/CDR）/ 过载推进（过载时 ATK↑）/ 力场护盾（护甲魔抗+受击护盾）/ 后勤补给（回合末友方回能） | 晶枢术士：能量感知（ExMP+ExCDR）/ 节点共鸣（每场首次受击获混合护盾）；铳械猎手：枪械精通（物穿+降硬直）/ 穿透弹头（无视部分护甲+暴击） |
| 熵噬者 | 熵灭回响（核心，ATK+吸血）/ 噬能突进（击杀回能提速）/ 熵壁（吸血+双抗）/ 熵愈（造成伤害回复自身最大 HP 百分比） | 熵灭剑徒：熵之亲和（ExATK+ExLifesteal）/ 剑势·灭（叠层增伤）；实验体：再生因子（回合始回复最大 HP 百分比）/ **熵核觉醒（极致回复+受击获能，呼应「流」的职业侧表达，但不复制角色专属「不息之流」）** |
| 深潮行者 | 潮汐共鸣（核心，ExMaxHP+ExDEF）/ 暗流突袭（先手/加速）/ 深渊庇佑（护盾+减伤）/ 生命之泉（友方回复） | 潮汐守卫：潮汐之躯（ExMaxHP+ExDEF）/ 海兽庇佑（周期护盾+重伤抵抗）；深渊猎手：深渊感知（ExCritRate+ExEvadeRate）/ 猎杀本能（低血目标增伤） |
| 研术师（新） | 古语回响（核心，法穿+MP）/ 解析突进 / 符文壁垒 / 数据供给 | 古语咏者：古语识读（ExINT+ExCDR）/ 能量流共鸣（魔法命中回能）；数据解析官：数据演算（强运/回合奖励）/ 命运推演（决策点+1 名额） |
| 净眼行者（新） | — / — / 净眼庇护（双抗+强驱散）/ 时雨之惠（治疗加成+复苏） | 净眼庇佑（治疗加成+弱驱散）/ 时之载体（成为守护对象时全队减伤） |

> 复杂机制（如「节点共鸣」的护盾触发、「再生因子」的百分比回复）用 `OpenSkill` + 新增专用 `Effect` 类，并在 `SkillModule.EffectFactory()` 注册对应 `EffectID`。

### 6.2 P1：世界观特色新技能（通用池，不含角色专属）

现有通用池能覆盖约 70% 的职业需求，但以下**阵营专属演出**无法用现有技能贴切表达，建议新增：

| ID 建议 | 名称 | 类型 | 归属池 / 流派门槛 | 效果草案 |
|---|---|---|---|---|
| `SkillID` 2090 | 晶枢脉冲 | 战技 | 导械师（晶枢术士） | 我方多目标物理护盾 + 弱驱散，并提升自身导力伤害 |
| `SkillID` 2091 | 熵蚀斩 | 战技 | 熵噬者（熵灭剑徒） | 单体伤害，自损少量当前 HP 换取真实伤害并削减目标能量 |
| `SkillID` 2092 | 潮汐涌动 | 战技 | 深潮行者（潮汐守卫） | 多目标伤害 + 迟滞，自身获得护盾 |
| `SkillID` 2093 | 古语咏唱 | 战技 | 研术师（古语咏者） | 单体封技 + 施法解除，命中回复 MP/EP |
| `SkillID` 2094 | 净洗之息 | 战技 | 净眼行者 | 我方单体强驱散 + 百分比回复 + 净化「熵污染」类持续效果 |
| `SkillID` 2095 | 重置协议·庇护 | 战技 | 导械师 / 净眼行者 | 为指定友方或「装置」提供大额减伤/护盾，关联道德值系统 |
| `SkillID` 2096 | 熵核引爆 | 战技 | 熵噬者（实验体） | 消耗自身生命/能量，对敌全体造成基于自身已损生命的伤害 |
| `MagicID` 1056 | 晶枢过载 | 魔法 | 导械师（晶枢术士） | 多目标魔法伤害 + 护甲魔抗降低，自身进入短时加速 |
| `MagicID` 1057 | 熵流剥离 | 魔法 | 熵噬者 | 单体真实伤害 + 夺取目标能量/回合奖励 |
| `MagicID` 1058 | 深海回响 | 魔法 | 深潮行者 | 全体水属性魔法伤害 + 概率气绝 |
| `MagicID` 1059 | 时之泪 | 魔法 | 净眼行者 | 我方全体强驱散 + 复苏，消耗高额 EP（呼应时雨牺牲） |
| `MagicID` 1060 | 古语·解封 | 魔法 | 研术师 | 解除敌方增益 + 封技，对能量节点类目标额外伤害 |
| `PassiveID` 4056 | 晶枢感应 | 被动 | 导械师 | 处于护盾下时提升技能冷却缩减与能量获取 |
| `PassiveID` 4057 | 熵血再生 | 被动 | 熵噬者（实验体） | 常态回复最大 HP 百分比 + 造成伤害额外回血（职业侧回复，区别于角色专属「不息之流」） |
| `PassiveID` 4058 | 深潮之鳞 | 被动 | 深潮行者 | 受击叠加护甲/魔抗，满层生成护盾 |
| `PassiveID` 4059 | 古语记忆 | 被动 | 研术师 | 施放魔法叠加 INT，与「记忆碎片」系统联动 |
| `PassiveID` 4060 | 净眼庇佑 | 被动 | 净眼行者 | 回合末为最低血量队友弱驱散 + 小额回复 |
| `SuperSkillID` 3036 | 晶枢倾泻 | 爆发技（Soulbound） | 导械师 | 多目标伤害 + 我方全体导力护盾 |
| `SuperSkillID` 3037 | 熵核崩解 | 爆发技（Soulbound） | 熵噬者 | 全体真实伤害 + 自身进入高回复/高自损状态 |
| `SuperSkillID` 3038 | 利维坦之潮 | 爆发技（Soulbound） | 深潮行者 | 全体伤害 + 概率眩晕 + 自身大额护盾 |
| `SuperSkillID` 3039 | 筽祀牻之眼·净化 | 爆发技（Soulbound） | 净眼行者 | 我方全体强驱散 + 复苏 + 净化全场持续负面，高 EP 起步 |

**新增技能落地检查表**：每加一个技能需同时完成 ① 在 `Skills/<分类>/` 新建类（构造 `base(SkillType.X, character)` + `Effects.Add(...)`）；② 在 `SkillID.cs` 加枚举；③ 在 `SkillModule.SkillFactory()` 加 `case`；④ 在 `FunGameService.InitFunGame()` 加入**通用集合**（`Skills`/`Magics`/`CommonPassiveSkills`/`CommonSuperSkills`，**不要**加入角色专属的 `PassiveSkills`/`SuperSkills`）；⑤ 加入对应职业池并按需设置 `RequiredSubClass`。

### 6.3 P2：门槛与跨系统协同

- 给现有通用技能补 `RequiredSubClass` / `RequiredAttribute`（§5.1/5.2 已列出），让同职业不同流派有「招牌技能」。
- 装备技能（`万能钥匙` 加决策点、`节拍器` 调节奏、`共鸣核心`、`接力信标`）与祝福卡（`BlessingTag` Aggression/Defense/Utility/Magic/Stack/Map）按职业风格推荐搭配，写入「战术手册」。
- 阵营声望、记忆碎片、道德值通过 `ClassPlanner.Planned` + `IClassPlan*Event` 限制流派切换/天赋学习，实现 Stories.txt 中的光明线/混沌线分支。

---

## 7. 实施路线与验收

| 阶段 | 内容 | 关键文件 | 验收 |
|---|---|---|---|
| P0 | 现有 30 个天赋/固有被动（及新增职业的天赋/固有被动）用 `OpenSkill` + `OpenEffects` 参数落地 | `OshimaClasses.cs`、`OshimaWorldClasses.cs` | 每个天赋 `Effects.Count > 0`、`Description` 非空；战斗数值生效 |
| P1 | 把 55 魔法 / 17 通用爆发技按比例填进 4 职业四池，补 `RequiredSubClass` | `OshimaWorldClasses.cs` | 每职业主动池 10–14、被动池 4–6；两流派各有门槛技能 |
| P2 | 新增「研术师」「净眼行者」职业与流派 | `OshimaWorldClasses.cs`（或新文件）、`Program.cs` 注册 | `/api/classplan/definitions` 展示完整；存档往返无 `errors` |
| P3 | 按 §6.2 新增世界观技能并接入剧情/声望/道德值 | `Skills/`、`SkillID.cs`、`SkillModule.cs`、`FunGameService.cs`、事件实现 | 新技能可学习/施放/复活重建；前端展示与战斗测试通过 |

> **红线复核**：任何阶段都不得把 `FunGameService.PassiveSkills` / `SuperSkills` 中的 18 角色 × 2 专属技能写进职业池；新增技能一律归入通用集合。
