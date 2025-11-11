using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraIntroEffect : MonoBehaviour
{
    [Header("Intro Target Settings")]
    public Transform focusTarget;// Mục tiêu để camera tập trung vào trong phần giới thiệu
    public Vector3 startOffset = new Vector3(0f, 2f, -15f);// vị trí bắt đầu (relative to target)
    public Vector3 endOffset = new Vector3(0f, 1.6f, -3.5f); // vị trí kết thúc (gần target)
    public float zoomDuration = 10f;// Thời gian thu phóng vào mục tiêu
    public float pauseAfterZoom = 1.5f; // Dừng lại bao lâu trước khi bắt đầu game
    public float startFOV = 60f;// Trường nhìn ban đầu của camera
    public float endFOV = 30f;// Trường nhìn cuối cùng của camera
    [Range(0.01f, 1f)] public float slowMotionScale = 0.2f;// Tỷ lệ thời gian chậm lại trong phần giới thiệu   
    [Header("AReferences to disable/enable")]
    public MonoBehaviour cameraFollowScript; // ThirdPersonCameraFollow sẽ được bật sau khi intro xong
    public Behaviour playerMovementScript; // PlayerMovementController (sẽ tắt trong intro)
    [Header("Tuning")]
    public float positionSmoothTime = 0.35f; // giảm = nhanh, tăng = mượt
    public bool disablePlayerInput = true;
    private Camera cam;
    float originalFixedDelta;
    float originalTimeScale;
    Vector3 velocity = Vector3.zero;
    // Start is called before the first frame update
    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null)
        {
            Debug.LogError("CameraIntroEffect: No Camera component found on this GameObject.");
            enabled = false;
            return;
        }

        if (focusTarget == null)
        {
            Debug.LogError("CameraIntroEffect: Focus target not assigned!");
            enabled = false;
            return;
        }

        if (cameraFollowScript != null && cameraFollowScript.gameObject != this.gameObject)
        {
         
        }

        // Start intro
        StartCoroutine(IntroSequence());

    }
    IEnumerator IntroSequence()
    {
        // Lưu lại thiết lập thời gian ban đầu
        originalTimeScale = Time.timeScale; // Lưu lại thời gian gốc
        originalFixedDelta = Time.fixedDeltaTime; // Lưu lại fixed delta time gốc
        // Tắt script điều khiển camera và player
        if (cameraFollowScript != null) cameraFollowScript.enabled = false;
        if (disablePlayerInput && playerMovementScript != null) playerMovementScript.enabled = false;

        // Thiết lập vị trí ban đầu
        Vector3 startPos = focusTarget.position + startOffset;
        Vector3 targetEndPos = focusTarget.position + endOffset;
        transform.position = startPos;
        transform.LookAt(focusTarget.position);

        cam.fieldOfView = startFOV;
        // Kích hoạt slow motion
        Time.timeScale = slowMotionScale;
        Time.fixedDeltaTime = originalFixedDelta * Time.timeScale;

        float elapsed = 0f;
        //Zoom dần
        while (elapsed < zoomDuration)
        {
           
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / zoomDuration));

         
            Vector3 desiredPos = Vector3.Lerp(startPos, targetEndPos, t);
            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref velocity, positionSmoothTime, Mathf.Infinity, dt);

          
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Lerp(startFOV, endFOV, t), Mathf.Clamp01(dt * 8f));

            transform.LookAt(focusTarget.position);

            yield return null;
        }
        //Pause sau khi zoom
        float pauseElapsed = 0f;
        while (pauseElapsed < pauseAfterZoom)
        {
            pauseElapsed += Time.unscaledDeltaTime;
            transform.LookAt(focusTarget.position); // vẫn nhìn vào viên đá
            yield return null;
        }
        //Giai đoạn kết thúc: khôi phục thời gian & bật camera follow và điều khiển player
        Time.timeScale = originalTimeScale;
        Time.fixedDeltaTime = originalFixedDelta;

        if (cameraFollowScript != null) cameraFollowScript.enabled = true;
        if (disablePlayerInput && playerMovementScript != null) playerMovementScript.enabled = true;

        cam.fieldOfView = endFOV;
    }


}
