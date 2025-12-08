using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(menuName = "GameCombat/Config/StatConfigBase")]
public class StatConfigBase: ScriptableObject
{
    public StatType statType;
    public float baseValue;
    [Tooltip("Relative % added to baseValue, e.g. 0.2 = +20% of base")]
    public float basePercentValue = 0f;
    [Tooltip("Flat additional value")]
    public float otherValue = 0f;
    [Tooltip("global percent after others, e.g. 0.1 means *1.1")]
    public float allPercentValue = 0f;
    

}
