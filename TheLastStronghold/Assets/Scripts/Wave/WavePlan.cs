using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public struct WavePlan
{
    public int round;
    public Dictionary<int, int> countsPerType; // Key: enemy type, Value: count
    public float spawnInterval; //Thoi gian giua cac dot spawn
    public WavePlan(int round)
    {
        this.round = round;
        countsPerType = new Dictionary<int, int>();
        spawnInterval = 0.4f;
    }

}
