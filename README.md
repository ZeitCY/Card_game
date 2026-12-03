# Card Game · 卡牌肉鸽战斗系统（代码节选）

> 一款 2D 卡牌 Roguelike 的**战斗部分**：回合制牌堆管理、能量与格挡、敌人意图、
> 拖拽出牌与目标选择、对象池复用。
>
> ⚠️ **本仓库是节选**：只包含卡牌战斗相关代码。
> 文字冒险对话系统、背包系统、以及全部美术 / 音频 / 预制体 / ScriptableObject 资产**未包含**，
> 因此克隆后无法直接运行。

---

## 1. 玩法循环

一个回合的循环：

```
玩家回合：清空格挡 → 抽 5 张 → 能量回满 → 拖牌打向敌人
    ↓ 点击「结束回合」
弃掉全部手牌 → 敌人按预览的意图行动 → 结算 → 下一回合
    ↓ 敌人全灭 / 玩家血量归零
胜利 → 记录剩余血量 → 切回剧情场景
失败 → 显示战败面板，停留在战斗场景
```

- **能量**：每回合回满，出牌消耗 `manaCost`；
- **格挡**：抵消伤害后归零，回合开始时清零；
- **敌人意图**：开回合时刷新，展示本次将执行的行动（攻击 / 防御 / 治疗）与数值。

## 2. 操作

| 操作 | 说明 |
| --- | --- |
| 拖拽卡牌到敌人身上 | 打出指向性卡牌（`SingleEnemy`） |
| 拖拽卡牌到战场空白处 | 打出非指向卡牌（`None` / `AllEnemies`） |
| 点击「结束回合」按钮 | 弃牌并进入敌方回合 |

## 3. 技术栈

| 项 | 说明 |
| --- | --- |
| Unity | **2022.3.42f1c1** |
| UI | UGUI + TextMeshPro |
| 补间 | DOTween（血条、卡牌动画） |
| 数据 | ScriptableObject（`CardData` / `EnemyData` / `EnemyAction`） |
| 输入 | 旧版 Input Manager + `EventSystem` 拖拽事件 |

## 4. 目录结构

```
Assets/Scripts/
├─ Battle/
│  ├─ BattleManager.cs      牌堆/手牌/弃牌、能量与格挡、伤害结算、UI 事件
│  ├─ BattleArea.cs         战场区域检测（判断拖拽落点）
│  ├─ BattleRequest.cs      一场战斗的请求数据（敌人列表）
│  ├─ Enemy.cs              敌人实例：血量、血条动画、意图、行动执行
│  ├─ EnemyManager.cs       敌人生成、存活查询、意图刷新、行动调度
│  ├─ EnemyData.cs          敌人配置（SO）
│  ├─ EnemyAction.cs        敌人行动配置（SO）+ ActionType 枚举
│  └─ IntentionState.cs     意图图标 UI
├─ Cards/
│  ├─ CardData.cs           卡牌数据（SO）+ BattleContext + TargetType
│  ├─ CardDisplay.cs        卡面 UI 与拖拽接口
│  └─ CardDragController.cs 拖拽手感、手牌排布、目标高亮
├─ Roguelike/
│  ├─ TurnController.cs     回合状态机：玩家回合 / 敌方回合 / 战斗结束
│  └─ GameFlowController.cs 跨场景流程（对话 ⇄ 战斗，常驻实例）
├─ Common/
│  └─ ObjectPool.cs         泛型对象池 + IPoolable
└─ UI/
   └─ PlayerStatus.cs       玩家血量 / 格挡 / 能量 HUD
```

## 5. 架构

### 5.1 分层

```mermaid
flowchart TB
    subgraph P["表现层"]
        CD["CardDisplay<br/>卡面 UI"]
        DND["CardDragController<br/>拖拽 / 手牌排布 / 目标高亮"]
        HUD["PlayerStatus<br/>血量 · 格挡 · 能量"]
        INT["IntentionState<br/>敌人意图图标"]
    end

    subgraph L["战斗逻辑层"]
        TC["TurnController<br/>回合状态机"]
        BM["BattleManager<br/>牌堆 · 数值 · 事件"]
        EM["EnemyManager<br/>生成 / 意图 / 行动"]
        E["Enemy<br/>血量 · 血条 · 行动"]
    end

    subgraph D["数据层"]
        CARD["CardData (SO)<br/>效果开关 + 数值 + 目标类型"]
        ED["EnemyData / EnemyAction (SO)"]
        CTX["BattleContext<br/>卡牌 → 战斗的上下文"]
    end

    subgraph U["通用层"]
        POOL["ObjectPool（泛型对象池）"]
    end

    subgraph F["流程层"]
        FLOW["GameFlowController<br/>DontDestroyOnLoad"]
    end

    DND --> CD
    CD --> CARD
    CARD --> CTX
    CTX --> BM
    TC --> BM
    TC --> EM
    EM --> E
    E --> INT
    BM --> HUD
    BM --> POOL
    EM --> POOL
    TC --> FLOW
```

- **表现层**只负责显示与输入，不持有战斗规则；
- **战斗逻辑层**由 `TurnController` 驱动回合，`BattleManager` 管牌堆与数值，`EnemyManager` 管敌人；
- **数据层**全部是 ScriptableObject，策划改数值不用碰代码；
- **对象池**统一卡牌与意图 UI 的复用，避免战斗中频繁 Instantiate。

### 5.2 一个回合的时序

```mermaid
sequenceDiagram
    autonumber
    participant P as 玩家
    participant TC as TurnController
    participant BM as BattleManager
    participant EM as EnemyManager
    participant E as Enemy

    TC->>BM: StartPlayerTurn（清格挡 · 抽 5 张 · 能量回满）
    TC->>EM: RefreshEnemiesIntention
    EM->>E: 逐个刷新意图
    P->>BM: 拖拽卡牌到敌人
    BM->>BM: CardData.Execute(BattleContext)
    BM->>BM: 伤害 / 格挡 / 治疗 / 抽牌 / 加能量
    P->>TC: 点击「结束回合」
    TC->>BM: DiscardAllHandCards
    TC->>EM: ExecuteEnemiesAction
    EM->>E: 按意图结算
    TC->>TC: 胜负检查 → 下一回合 / GameOver
```

## 6. 核心系统

### 6.1 牌堆与手牌

`BattleManager` 维护三份列表：`deck` / `hand` / `discardPile`。

- `DrawCard(n)`：牌堆空了先 `ReshuffleFromDiscard()`（弃牌堆洗回牌堆），再逐张抽；
- `DiscardAllHandCards()`：手牌数据进弃牌堆，UI 对象归还对象池；
- `ShuffleDeck()`：Fisher–Yates 洗牌。

### 6.2 数据驱动的卡牌效果

`CardData` 不写逻辑，而是**一串开关 + 数值**：

```
enableDamage / damageAmount     伤害
enableDefend / blockAmount      格挡
enableHeal   / healAmount       治疗
enableDraw   / drawCount        抽牌
enableEnergy / energyGain       回能量
targetSettings (None / SingleEnemy / AllEnemies)
```

`Execute(BattleContext)` 按固定顺序依次执行启用的效果，新增卡牌只要建一个 SO 资产。
`BattleContext` 把「当前战斗 + 目标敌人」传给效果，避免卡牌直接依赖场景对象。

### 6.3 拖拽与目标选择

`CardDragController` 的核心处理：

- **拖拽阈值**：超过 `dragThreshold` 像素才进入拖拽，避免误触；
- **拖拽替身**：生成 `dragGhostPrefab` 副本跟随鼠标，原卡留在手牌区；
- **目标判定**：用 `GraphicRaycaster` 射线找当前指向的敌人，命中时按 `validTargetColor` / `invalidTargetColor` 高亮；
- **手牌排布**：按卡牌数量计算重叠间距、弧度偏移与边缘缩放，悬停时上抬。

### 6.4 敌人与意图

- `EnemyData` 配置血量、图标、行动数量与行动池；
- 开回合时 `Enemy.RefreshEnemyIntention()` 从行动池随机取 N 个，生成图标 + 数值的意图；
- `ExecuteEnemyAction()` 按 `ActionType`（attack / defense / cure）结算，攻击支持多段（`hitCount`）。

### 6.5 对象池

`ObjectPool<T> where T : IPoolable` 提供 `Get(parent)` / `Release(item)` / `ReleaseAll()`。
卡牌和意图图标都走对象池，战斗中不再重复实例化。

### 6.6 场景衔接

`GameFlowController` 是 `DontDestroyOnLoad` 单例，负责「对话 → 战斗 → 对话」：

```
对话读到战斗指令
  → 记录 BattleRequest（敌人列表）+ 回跳的对话 ID + 胜利后要结算的效果
  → 加载 BattleScene
战斗结束
  → TurnController 写回剩余血量 → 切回 DialogueScene
回到对话
  → 读走 pending 数据并清空，避免重复结算
```

## 7. 本仓库不包含的部分

| 缺失 | 影响 |
| --- | --- |
| `Dialogue/`（对话系统） | `TurnController` 里对 `ScreenFader`、`CharacterManager` 的调用在完整工程中由对话模块提供 |
| `Backpack/`（背包系统） | `TurnController.LoadPlayerDeck()` 依赖 `PlayerCollection` 取玩家卡组 |
| 全部资源（美术、音频、预制体、SO 配置） | 场景与卡牌/敌人数据无法还原，不能直接运行 |

也就是说：**这是一份用于代码阅读的节选**，不是可运行工程。完整工程在作者本地。

## 8. 构建与运行

无。本仓库不含场景、预制体与配置资产，Unity 打开后会报脚本引用缺失，属预期。

## 9. 已知限制 / 路线图

- 战斗奖励、卡牌升级、遗物系统尚未实现；
- 敌人 AI 目前是「按行动池随机」，计划加入血量阈值与阶段切换；
- 卡牌效果还是布尔开关组合，后续会换成更通用的效果列表。

## 10. 许可证

**保留所有权利（All rights reserved）。**

本仓库公开仅用于展示与交流。未经作者书面许可，不得复制、修改、分发或用于商业用途。
第三方插件（DOTween、TextMeshPro 等）遵循各自的原始许可证，其副本未包含在本仓库中。
