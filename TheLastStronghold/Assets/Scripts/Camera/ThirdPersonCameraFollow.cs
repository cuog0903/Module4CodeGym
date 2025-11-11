using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class ThirdPersonCameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public Vector3 targetOffset = new Vector3(0f, 1.5f, 0f); // KHoảngng cách từ mục tiêu đến điểm nhìn
    [Header("Orbit")]
    public float distance = 4.0f; // Khoảng cách từ camera đến mục tiêu
    public float minDistance = 1.0f; // Khoảng cách tối thiểu
    public float maxDistance = 6.0f; // Khoảng cách tối đa
    public float zoomSpeed = 2.0f; // Tốc độ zoom

    public float yawSpeed = 120.0f; // Tốc độ xoay ngang
    public float pitchSpeed = 120.0f; // Tốc độ xoay dọc
    public float minPitch = -20f; // Góc dọc tối thiểu
    public float maxPitch = 60f; // Góc dọc tối đa

    [Header("Smoothing")]
    public float positionSmoothTime = 0.08f; // Thời gian làm mượt vị trí
    public float rotationSmoothTime = 0.06f; // Thời gian làm mượt góc quay

    [Header("Collision")]
    public LayerMask collisionMask = ~0; // Lớp va chạm
    public float collisionOffset = 0.1f; // Khoảng cách bù va chạm
    public float collisionRadius = 0.2f; // Bán kính va chạm
    public float maxClipPlaneDistance = 0.5f; // Khoảng cách tối đa từ camera đến mặt phẳng cắt

    private float yaw; // Góc xoay ngang hiện tại
    private float pitch; // Góc xoay dọc hiện tại
    private Vector3 currentVelocity = Vector3.zero; // Vận tốc hiện tại cho làm mượt vị trí
    private Quaternion currentRotVelocity; // Vận tốc hiện tại cho làm mượt góc quay

    // Start is called before the first frame update
    void Start()
    {
        if (target == null)
        {
            Debug.LogError("ThirdPersonCameraFollow: Target is not assigned.");
            enabled = false;
            return;
        }
        Vector3 angles = transform.eulerAngles;// Lấy góc quay hiện tại của camera
        yaw = angles.y;// Khởi tạo góc xoay ngang
        pitch = angles.x;// Khởi tạo góc xoay dọc
      
    }


    void LateUpdate()
    {
        if (target == null) return;
        HandleInput();
        Vector3 desiredCameraPosition = CalculateCameraPosition();
        Vector3 smoothPos = Vector3.SmoothDamp(transform.position, desiredCameraPosition, ref currentVelocity, positionSmoothTime);// Vị trí làm mượt
        transform.position = smoothPos;// Cập nhật vị trí camera
        Vector3 lookPoint = target.position + targetOffset;// Điểm nhìn mục tiêu
        Quaternion desiredRotation = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);// Tính toán góc quay mong muốn
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, Time.deltaTime / rotationSmoothTime);// Cập nhật góc quay camera
    }
    void HandleInput()
    {
        // Xử lý xoay camera
        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");
        float scroll = Input.GetAxis("Mouse ScrollWheel");
#if UNITY_ANDROID || UNITY_IOS
        if (Input.touchCount == 2)
        {
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);

            Vector2 prev0 = t0.position - t0.deltaPosition;
            Vector2 prev1 = t1.position - t1.deltaPosition;
            float prevMag = (prev0 - prev1).magnitude;
            float currMag = (t0.position - t1.position).magnitude;
            float delta = (prevMag - currMag) * 0.01f;
            scroll = delta;
        }
        else if (Input.touchCount == 1)
        {
            // one finger drag -> orbit
            Touch t = Input.GetTouch(0);
            mouseX = t.deltaPosition.x * 0.1f; // tweak sensitivity
            mouseY = t.deltaPosition.y * 0.1f;
        }
#endif
        yaw += mouseX * yawSpeed * Time.deltaTime;
        pitch -= mouseY * pitchSpeed * Time.deltaTime;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        // Xử lý zoom camera
     
        distance -= scroll * zoomSpeed;
        distance = Mathf.Clamp(distance, minDistance, maxDistance);
    }
    Vector3 CalculateCameraPosition()
    {
        Vector3 lookPoint = target.position + targetOffset;
        // compute rotation from yaw/pitch
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);

        // ideal camera position in local space (behind target)
        Vector3 desiredLocalPos = rot * new Vector3(0f, 0f, -distance) + lookPoint;

        // collision check: from lookPoint to desiredLocalPos
        Vector3 direction = (desiredLocalPos - lookPoint);
        float desiredDist = direction.magnitude;
        if (desiredDist <= 0.001f) return desiredLocalPos;

        direction.Normalize();

        RaycastHit hit;
        // SphereCast to avoid thin objects
        if (Physics.SphereCast(lookPoint, collisionRadius, direction, out hit, desiredDist + maxClipPlaneDistance, collisionMask, QueryTriggerInteraction.Ignore))
        {
            float hitDist = Mathf.Max(0f, hit.distance - collisionOffset);
            Vector3 correctedPos = lookPoint + direction * hitDist;
            return correctedPos;
        }

        return desiredLocalPos;

    }
    void OnDrawGizmosSelected()
    {
        if(target == null) return;
        // Vẽ hình cầu va chạm trong Scene view để dễ dàng điều chỉnh
        Gizmos.color = Color.yellow;
        if (target != null)
        {
            Vector3 direction = (transform.position - (target.position + targetOffset)).normalized;
            Gizmos.DrawWireSphere(target.position + targetOffset + direction * distance, collisionRadius);
        }
    }
}
