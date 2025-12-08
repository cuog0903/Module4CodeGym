using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HealthBarFollow : MonoBehaviour
{
    [Header("Target Settings")]
    public Transform target;
    public Vector3 offset = new Vector3(0, 2f, 0);
    public Camera myCamera;
    public bool faceCamera = true;
    public float keepScale = 1.0f;
    public bool hideWhenOffscreen = true;
    public float offscreenPadding = 0.05f;
    private RectTransform rect;
    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        if(myCamera == null)
        {
            myCamera = Camera.main;
        }
        rect.localScale = Vector3.one * keepScale;
    }
    private void LateUpdate()
    {
        if (target == null || myCamera == null) return;
        //1. Luôn theo dõi vị trí mục tiêu
        transform.position = target.position + offset; //Luôn luôn ở trên đầu mục tiêu
        //2. Luôn hướng thanh máu ra phía màn hình (theo hướng nhìn cảu camera)
        //Giữ cho nó luôn thẳng đứng (không nghiêng theo góc nhín)
        if (faceCamera)
        {
            transform.forward = myCamera.transform.forward;
        }
        rect.localScale = Vector3.one *keepScale;
        //Ẩn thanh máu khi ra khỏi màn hình
        if (hideWhenOffscreen)
        {
            Vector3 vp = myCamera.WorldToViewportPoint(transform.position);
            bool visible = (vp.z > 0f) && (vp.x >= -offscreenPadding && vp.x <= 1f + offscreenPadding)
                                      && (vp.y >= -offscreenPadding && vp.y <= 1f + offscreenPadding);
            var cg = GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = visible ? 1f : 0f;
            else
            {
                // fallback: disable VisualRoot if exists
                Transform vr = transform.Find("VisualRoot");// VÔ hiệu hóa VisualRoot nếu có tồn tại
                if (vr) vr.gameObject.SetActive(visible);
            }
        }



    }
}
