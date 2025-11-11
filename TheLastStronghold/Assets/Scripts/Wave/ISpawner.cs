using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface ISpawner
{
    void StartWave(WavePlan wavePlan);//Bắt đầu spawn theo kế hoạch wave được cung cấp
    void StopWave();//Dừng việc spawn hiện tại
    event Action<int> onEnemySpawned; //Sự kiện khi một kẻ địch được spawn (param là loại kẻ địch)
    event Action onWaveCompleted; //Sự kiện khi hoàn thành việc spawn

}
