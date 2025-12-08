using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(menuName = "GameCombat/Config/EffectCfg")]
public class EffectCfg : ScriptableObject
{
    public string codeName;
    public EffectActiveEvent activeEvent = EffectActiveEvent.OnTimed;
    public float[] duration;
    [Tooltip("custom params per level or usage")]
    public float[] paramsOnLevel;
    public List<ParticleCfg> particleCfgs;
    [Header("Simple effect properties (optional)")]
    public float rawDamage = 0f;
    public bool isBuff = false;
    public StatConfigBase[] statOverrides;
    [HideInInspector]
    public int[] particleIds;
}
