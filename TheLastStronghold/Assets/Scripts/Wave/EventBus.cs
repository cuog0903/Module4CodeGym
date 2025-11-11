using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EventBus : MonoBehaviour
{
    public static EventBus Instance { get; private set; }
    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        else
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }
    public event Action<int> OnWaveStarted; // Sự kiện khi wave bắt đầu
    public event Action<int> OnWaveCompleted;// Sự kiện khi wave hoàn thành
    public void RaiseWaveStarted(int round) => OnWaveStarted?.Invoke(round);// Gọi sự kiện bắt đầu wave
    public void RaiseWaveCompleted(int round) => OnWaveCompleted?.Invoke(round);// Gọi sự kiện hoàn thành wave
}


