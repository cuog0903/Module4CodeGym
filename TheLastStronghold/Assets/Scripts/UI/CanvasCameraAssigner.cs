using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CanvasCameraAssigner : MonoBehaviour
{
    private void Awake()
    {
        Canvas canvas = GetComponent<Canvas>();
        if(canvas.renderMode == RenderMode.WorldSpace && canvas.worldCamera == null)
        {
            Camera myCamera = Camera.main;
            if(myCamera != null)
            {
                canvas.worldCamera = myCamera;
                Debug.Log($"[CanvasCameraAssigner] Assigned {myCamera.name} to {name}");
            }
            else
            {
                Debug.LogWarning("CanvasCameraAssigner: No main camera found to assign to the Canvas.");
            }
        }
    }

}
