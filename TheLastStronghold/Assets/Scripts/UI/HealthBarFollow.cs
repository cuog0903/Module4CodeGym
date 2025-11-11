using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HealthBarFollow : MonoBehaviour
{
    [Header("Target Settings")]
    private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0, 2f, 0);
    private Camera myCamera;

    private void Start()
    {
        myCamera = Camera.main;
        if (target == null)
        {
            Debug.LogError("HealthBarFollow: Target not asigned");
            enabled = false;
            return;
        }
        if (myCamera == null)
        {
            Debug.LogError("HealthBarFollow: Main Camera not found");
            enabled = false;
            return;
        }
    }

    public void Attach(Transform attachTarget)
    {
        if (attachTarget == null)
        {
            Debug.LogError("HealthBarFollow.Attach: attachTarget is null!");
            return;
        }

        target = attachTarget;

        // Tùy bạn muốn nó nằm trong Canvas riêng hay giữ nguyên cha
        transform.SetParent(null); // giữ nó độc lập, vì là World Space
    }

    private void LateUpdate()
    {
        if (target == null || myCamera == null) return;
        //1. Luôn theo dõi vị trí mục tiêu
        transform.position = target.position + offset; //Luôn luôn ở trên đầu mục tiêu
        //2. Luôn hướng thanh máu ra phía màn hình (theo hướng nhìn cảu camera)
        //Giữ cho nó luôn thẳng đứng (không nghiêng theo góc nhín)
        Vector3 forward = myCamera.transform.forward;
        forward.y = 0f; //Giữ thanh máu thẳng, không nghiêng theo góc pitch
        if (forward.sqrMagnitude < 0.001f) return;//Tránh lỗi khi camera nhìn thẳng đứng lên/xuống
        forward.Normalize(); //Chuẩn hóa vector
        transform.rotation = Quaternion.LookRotation(forward, Vector3.up); //Cập nhật góc quay thanh máu

    }
}
