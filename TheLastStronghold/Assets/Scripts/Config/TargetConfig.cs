using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(menuName = "Configs/TargetConfig")]
public class TargetConfig : ScriptableObject
{
    public string teamID;
    public string uniqueID;
    public int baseHealth;
}
