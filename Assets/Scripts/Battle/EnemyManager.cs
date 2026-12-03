using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyManager : MonoBehaviour
{
    public static EnemyManager instance;
    public GameObject enemyPrefab;  // 敌人预制体
    public GameObject IntentionPrefab;
    public ObjectPool<IntentionState> intentionPool;

    [Header("敌人列表")]
    public List<Enemy> enemies = new List<Enemy>();
    public Transform enemyParent;  // 所有敌人的父对象

    // 事件：当敌人被选中时触发
    public System.Action<Enemy> OnEnemySelected;
    public System.Action OnTargetingCancelled;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        intentionPool = new ObjectPool<IntentionState>(IntentionPrefab.GetComponent<IntentionState>());
    }

    public void GenerateAllEnemies(List<EnemyData> enemyDataList)
    {
        for (int i = 0 ; i < enemyDataList.Count; i++)
        {
            EnemyData data = enemyDataList[i];
            GameObject enemyObj = Instantiate(enemyPrefab, enemyParent);
            Enemy enemy = enemyObj.GetComponent<Enemy>();
            enemy.Initialize(data, this);
            RegisterEnemy(enemy);
        }
    }

    //获取所有活着的敌人
    public List<Enemy> GetAliveEnemies()
    {
        //从敌人列表中找出所有活着（且不为空）的敌人，返回一个新列表
        //这里的 e 是循环变量，代表列表中的每个 Enemy，在确认不为null并且存活时返回true。随后FindAll会把所有返回true的成员纳入新列表
        return enemies.FindAll(e => e != null && e.IsAlive);
    }
    //添加敌人到列表
    public void RegisterEnemy(Enemy enemy)
    {
        //判断是否在当前敌人列表中
        if (!enemies.Contains(enemy))
            enemies.Add(enemy);
    }
    //从列表移除敌人
    public void UnregisterEnemy(Enemy enemy)
    {
        if (enemies.Contains(enemy))
            enemies.Remove(enemy);
    }
    public void RefreshEnemiesIntention()
    {
        intentionPool.ReleaseAll();
        foreach (var enemy in enemies)
            enemy.RefreshEnemyIntention(intentionPool);
    }
    public void ExecuteEnemiesAction()
    {
        foreach (var enemy in enemies)
            enemy.ExecuteEnemyAction();
    }

}
