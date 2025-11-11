using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(fileName = "NewClassConfig", menuName = "Configs/ClassConfig")]
public class ClassConfig : ScriptableObject
{
    public string classID;
    public string className;
    public StatConfigBase stats;

}
