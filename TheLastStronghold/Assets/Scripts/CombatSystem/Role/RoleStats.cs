using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[System.Serializable]
public class RoleStats
{
    public List<StatElement> stats = new List<StatElement>();

    [System.Serializable]
    public class StatElement
    {
        public StatType type;
        public StatConfigBase value;
    }

}
