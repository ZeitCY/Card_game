using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum ActionType { attack, defense, cure };

[CreateAssetMenu(fileName ="New Action", menuName = "Battle/EnemyAction")]
public class EnemyAction : ScriptableObject
{
    public string actionId;
    public Sprite sprite;//图标
    public ActionType actionType;//类型
    public int baseValue;// 数值
    public int hitCount;// 用于多段攻击
    public string intentText;// 意图描述
}
