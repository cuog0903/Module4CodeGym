using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(menuName = "GameCombat/Config/ParticleCfg")]
public class ParticleCfg : ScriptableObject
{
    public string codeName;
    public GameObject prefab;
    public float delayTime;
    public float[] duration;
    public string boneName;
    public Vector3 offset;
}
