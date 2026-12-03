using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 【可选的】对象被池取出 / 归还时的回调接口。
///
/// 什么时候需要它？
///   如果某个物体"上次被用过的状态"会影响下一次使用，就实现这个接口来重置它。
///   例如：卡牌被拖拽过，缩放变成了 1.2 倍、颜色变灰；
///         归还时不清干净，下次取出来还是一张歪掉、发灰的卡。
///
/// 不需要的话完全可以不实现，对象池照常工作。
/// </summary>
public interface IPoolable
{
    /// <summary>从池里被取出来、准备使用的那一刻调用。</summary>
    void OnTakenFromPool();

    /// <summary>被归还进池子、即将隐藏的那一刻调用。</summary>
    void OnReturnedToPool();
}

/// <summary>
/// 通用对象池（Object Pool）。
///
/// === 它解决什么问题 ===
/// 每次 Instantiate 创建、Destroy 销毁物体，都会产生内存垃圾（GC）。
/// 一回合抽 5 张牌、打 10 次伤害飘字，垃圾堆多了就会卡顿（掉帧）。
///
/// 对象池的做法是：物体用完不销毁，而是"藏起来"（SetActive(false)）放进池子；
/// 下次需要时直接拿出来（SetActive(true)）复用，避免反复创建/销毁。
///
/// === 什么时候该用 ===
/// 会大量、重复出现的物体：卡牌、伤害飘字、敌人、特效、拖拽残影等。
/// 只出现一两次的东西（比如关卡结算面板）没必要用池，直接 Instantiate 更省事。
///
/// === 用法示例（以卡牌为例，写在 BattleManager 里）===
/// <code>
/// ObjectPool&lt;CardDisplay&gt; cardPool;   // 1. 先声明一个"卡牌池"
///
/// void Awake()
/// {
///     // 2. 创建池子：预制体、预热 10 个、池子上限 40 个
///     cardPool = new ObjectPool&lt;CardDisplay&gt;(
///         cardPrefab.GetComponent&lt;CardDisplay&gt;(),   // 池子管的是 CardDisplay 组件
///         prewarmCount: 10,
///         maxSize: 40,
///         poolParent: transform);
/// }
///
/// void SpawnCardUI(CardData cardData)      // 3. 需要一张牌：从池里取
/// {
///     CardDisplay cardView = cardPool.Get(handTransform);   // 挂到"手牌区"下面
///     cardView.Initialize(cardData, CardDragManager.Instance, false);
/// }
///
/// void RecycleCard(CardDisplay cardView)   // 4. 不用了：还回池子（千万不要 Destroy！）
/// {
///     cardPool.Release(cardView);
/// }
/// </code>
///
/// === 三条最重要的规则 ===
/// 1. 拿到的对象用完一定要 Release，否则池子会一直新建对象，等于没用池。
/// 2. 不要对借出的对象调用 Destroy，请调用 Release。销毁了再 Release 会报警告。
/// 3. 同一个对象只能 Release 一次；重复归还会被检测出来并忽略。
/// </summary>
/// <typeparam name="T">
/// 池中物体的组件类型，例如 CardDisplay、Enemy、Image。
/// 必须是 Component（挂载在 GameObject 上的东西），因为池子需要通过它找到 gameObject。
/// </typeparam>
public class ObjectPool<T> where T : Component
{
    // ───────────────────────── 字段 ─────────────────────────

    /// <summary>要复制的预制体。池子里所有实例都是从它 Instantiate 出来的。</summary>
    private readonly T _prefab;

    /// <summary>池子自己的根节点。空闲（藏起来）的物体会挂在这个节点下面，方便在 Hierarchy 里查看。</summary>
    private readonly Transform _poolRoot;

    /// <summary>池子上限：空闲对象超过这个数量时，再多还回来的就直接销毁，防止内存无限增长。0 表示不限制。</summary>
    private readonly int _maxSize;

    /// <summary>空闲对象（已经创建好、正藏起来等着被使用的）。用"栈"存放，后进先出，取用最快。</summary>
    private readonly Stack<T> _idle = new Stack<T>();

    /// <summary>正在外面被使用的对象。用来判断"归还的这个东西是不是我借出去的"，以及一次性全部收回。</summary>
    private readonly HashSet<T> _active = new HashSet<T>();

    // ───────────────────────── 对外只读的状态（调试用）─────────────────────────

    /// <summary>池子里现在有几个空闲对象。</summary>
    public int IdleCount { get { return _idle.Count; } }

    /// <summary>现在有几个对象被借出去、还没归还。</summary>
    public int ActiveCount { get { return _active.Count; } }

    /// <summary>池子一共管理着多少个对象（空闲 + 借出）。</summary>
    public int TotalCount { get { return _idle.Count + _active.Count; } }

    /// <summary>这个池子管理的预制体。</summary>
    public T Prefab { get { return _prefab; } }

    // ───────────────────────── 构造 ─────────────────────────

    /// <summary>
    /// 创建一个对象池。
    /// </summary>
    /// <param name="prefab">要复用的预制体组件（必须不为空）。</param>
    /// <param name="prewarmCount">
    /// 预热数量：创建池子时先一次性做好这么多个备用。
    /// 适合"开局就要用"的物体（比如手牌），避免第一次使用时卡一下。
    /// 填 0 表示用到才创建。
    /// </param>
    /// <param name="maxSize">
    /// 空闲对象的上限。超出后归还的对象会被直接销毁，防止池子越攒越大。
    /// 填 0 表示不限制（一般建议填一个合理值，比如卡牌 40）。
    /// </param>
    /// <param name="poolParent">池子根节点挂到谁下面；不填就放在场景根目录。</param>
    /// <param name="poolName">池子根节点在 Hierarchy 里显示的名字；不填则自动用 "[Pool] 预制体名"。</param>
    public ObjectPool(T prefab, int prewarmCount = 0, int maxSize = 0, Transform poolParent = null, string poolName = null)
    {
        // 预制体是必须的，没有它池子无法创建任何东西 —— 直接报错，避免后面莫名其妙空引用
        if (prefab == null)
        {
            throw new System.ArgumentNullException(nameof(prefab), "[ObjectPool] 预制体不能为空，请检查你在 Inspector 里拖的引用。");
        }

        _prefab = prefab;
        _maxSize = Mathf.Max(0, maxSize);

        // 池子需要一个根节点来挂"藏起来的"对象。
        // 这样做的好处：Hierarchy 里能看到一个明确的 [Pool] 节点，不会和游戏对象混在一起。
        string rootName = string.IsNullOrEmpty(poolName) ? "[Pool] " + prefab.name : poolName;
        GameObject rootObject = new GameObject(rootName);
        _poolRoot = rootObject.transform;

        if (poolParent != null)
        {
            // worldPositionStays = false：使用本地坐标，不会被父节点的缩放/位置影响（UI 尤其需要这样）
            _poolRoot.SetParent(poolParent, false);
        }

        // 预热时不要超过上限，否则一开始就建多了
        if (_maxSize > 0 && prewarmCount > _maxSize)
        {
            prewarmCount = _maxSize;
        }

        Prewarm(prewarmCount);
    }

    // ───────────────────────── 取用 ─────────────────────────

    /// <summary>
    /// 从池子里取一个对象出来使用。
    /// </summary>
    /// <param name="parent">
    /// 取出来之后挂到哪个父节点下，例如手牌区 handTransform。
    /// 不填则保持在池子的根节点下。
    /// </param>
    /// <returns>一个可以立即使用的对象（已激活）。用完记得 Release。</returns>
    public T Get(Transform parent = null)
    {
        T instance = TakeFromIdle();

        // 从池里拿出来时它是隐藏的，这里把它显示出来
        instance.gameObject.SetActive(true);

        // 换到目标父节点下。
        // 第二个参数 false = 保持本地坐标不变（UI 推荐）；如果传 true 会按世界坐标换算。
        if (parent != null)
        {
            instance.transform.SetParent(parent, false);
        }

        // 记录"这个对象在外面被使用者拿着"
        _active.Add(instance);

        // 通知对象自己：你被取出来了，赶紧把上次的状态清理干净
        IPoolable poolable = instance as IPoolable;
        if (poolable != null)
        {
            poolable.OnTakenFromPool();
        }

        return instance;
    }

    /// <summary>
    /// 从池子里取一个对象，并直接摆到指定的世界坐标 / 朝向。
    /// 适合伤害飘字、特效这类"要出现在某个位置"的物体。
    /// </summary>
    public T Get(Vector3 position, Quaternion rotation, Transform parent = null)
    {
        T instance = Get(parent);
        instance.transform.SetPositionAndRotation(position, rotation);
        return instance;
    }

    /// <summary>
    /// 内部方法：从空闲栈里拿一个；没有就新建一个。
    /// </summary>
    private T TakeFromIdle()
    {
        // 栈顶可能是"已经被别处误删掉"的对象，Unity 里这种引用 == null 为 true，直接丢掉即可
        while (_idle.Count > 0)
        {
            T candidate = _idle.Pop();
            if (candidate != null)
            {
                return candidate;
            }
        }

        // 池子是空的，只能新建一个（这也是"第一次使用"的正常情况）
        return CreateNew();
    }

    // ───────────────────────── 归还 ─────────────────────────

    /// <summary>
    /// 把用完的对象还回池子。**这是使用对象池最重要的一步：不要 Destroy，要 Release。**
    /// </summary>
    /// <param name="instance">之前通过 Get 拿到的那个对象。</param>
    public void Release(T instance)
    {
        // 传 null、或者这个对象已经被销毁了 —— 没什么可回收的，安静地忽略
        if (instance == null)
        {
            return;
        }

        // 从"借出名单"里移除。如果移除失败，说明：
        //   (a) 这个对象不是本池子借出去的，或者
        //   (b) 它已经归还过一次了（重复归还）
        // 两种情况都不该继续处理，否则同一个对象会在池里出现两份，导致诡异的重影 bug
        if (!_active.Remove(instance))
        {
            Debug.LogWarning("[ObjectPool] 这个对象不属于本池，或已经归还过了，本次归还将被忽略：" + instance.name, instance);
            return;
        }

        // 通知对象自己：你要回池子了，把状态收拾干净（停止动画、清空文字等）
        IPoolable poolable = instance as IPoolable;
        if (poolable != null)
        {
            poolable.OnReturnedToPool();
        }

        // 池子已满：这个对象留着也没意义，直接销毁，避免内存无限增长
        if (_maxSize > 0 && _idle.Count >= _maxSize)
        {
            Object.Destroy(instance.gameObject);
            return;
        }

        // 隐藏 + 挂回池子根节点下，等待下次被取出
        instance.gameObject.SetActive(false);
        instance.transform.SetParent(_poolRoot, false);
        _idle.Push(instance);
    }

    /// <summary>
    /// 把当前所有借出去的对象一次性收回。
    /// 适合"回合结束清场"这种场景，省得一个个手动 Release。
    /// </summary>
    public void ReleaseAll()
    {
        // 先复制一份再遍历：因为 Release 会修改 _active，直接遍历会报"集合被修改"的错误
        T[] snapshot = new T[_active.Count];
        _active.CopyTo(snapshot);

        for (int i = 0; i < snapshot.Length; i++)
        {
            Release(snapshot[i]);
        }
    }

    // ───────────────────────── 管理 ─────────────────────────

    /// <summary>预先创建指定数量的对象放进池子，避免运行中第一次使用时卡顿。</summary>
    public void Prewarm(int count)
    {
        for (int i = 0; i < count; i++)
        {
            _idle.Push(CreateNew());
        }
    }

    /// <summary>
    /// 销毁池子里所有空闲对象（借出去的不受影响，它们归还时会按正常流程处理）。
    /// 一般只在"切换卡组 / 换关卡、确定不再用这套预制体"时调用。
    /// </summary>
    public void ClearIdle()
    {
        while (_idle.Count > 0)
        {
            T instance = _idle.Pop();
            if (instance != null)
            {
                Object.Destroy(instance.gameObject);
            }
        }
    }

    /// <summary>
    /// 彻底销毁这个对象池：收回所有借出的对象、销毁所有空闲对象、删除池子根节点。
    /// 调用之后这个池子就不能再用了。
    /// </summary>
    public void DestroyPool()
    {
        ReleaseAll();
        ClearIdle();

        if (_poolRoot != null)
        {
            Object.Destroy(_poolRoot.gameObject);
        }
    }

    /// <summary>
    /// 内部方法：真正创建新实例。
    /// 注意创建出来是"隐藏"状态，由 Get 负责显示。
    /// </summary>
    private T CreateNew()
    {
        // Instantiate(预制体, 父节点) 会复制一份出来并挂到池子根节点下
        T instance = Object.Instantiate(_prefab, _poolRoot);

        // 去掉 Unity 自动加的 "(Clone)" 后缀，Hierarchy 里看得更清楚
        instance.name = _prefab.name;

        instance.gameObject.SetActive(false);
        return instance;
    }
}
