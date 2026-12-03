using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Enemy", menuName = "Card Game/New Enemy")]
public class EnemyData : ScriptableObject
{
    public string enemyName;
    public Sprite sprite;
    public int health;
    public int actionCount;
    public List<EnemyAction> actions = new List<EnemyAction>();

}
