using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(Camera))]
public class DeathCameraEffect : MonoBehaviour
{
    [Header("Default Settings")]
    public Vector3 startOffset = new Vector3(0, 2, -15);
    public Vector3 endOffset = new Vector3(0, 1.5f, -10f);
    public float zoomDuration = 5.0f;
    public float pauseAfterZoom = 0.5f;
    [Range(0.01f, 1f)] public float slowMotionScale = 0.15f;
    public float positionSmoothTime = 0.35f;
    public float startFOV = 60f;
    public float endFOV = 30f;
    private Camera deathCamera;
    float originalFixedDelta;
    float originalTimeScale;
    private void Awake()
    {
        deathCamera = GetComponent<Camera>();
        originalFixedDelta = Time.fixedDeltaTime;
        originalTimeScale = Time.timeScale;
    }
    /// <summary>
    /// Bật hiệu ứng tập trung vào mục tiêu khi chết. Trả về IEnumerator để có thể sử dụng trong Coroutine.
    /// </summary>
    public IEnumerator PlayDeathEffect(Transform focusTarget,
                                       Vector3? optionalStartOffset = null,
                                       Vector3? optionalEndOffset = null,
                                       float? optionalZoomDuration = null,
                                       float? optionalPauseAfter = null,
                                       float? optionalSlowMotionScale = null,
                                       float? optionalStartFOV = null,
                                       float? optionalEndFOV = null)
    {
        if(focusTarget == null)
        {
            yield break;
        }
        //Sử dụng các tham số tùy chọn nếu được cung cấp (nếu không dùng default)
        Vector3 startPosOffset = optionalStartOffset ?? startOffset;
        Vector3 endPosOffset = optionalEndOffset ?? endOffset;
        float zDuration = optionalZoomDuration ?? zoomDuration; //Duration zoom
        float pauseAfter = optionalPauseAfter ?? pauseAfterZoom;
        float smScale = optionalSlowMotionScale ?? slowMotionScale;
        float sFOV = optionalStartFOV ?? startFOV;
        float eFOV = optionalEndFOV ?? endFOV;
        //Disable mọi camera khác trong scene
        var behaviours = GetComponents<Behaviour>();
        var disabledBehaviours = new List<Behaviour>();

        foreach (var b in behaviours)
        {
            // Đừng tắt chính DeathCameraEffect
            if (b == this)
                continue;

            // Không tắt Camera component
            if (b is Camera)
                continue;

            // Nếu script tên có chữ Follow thì tắt tạm để hiệu ứng chiếm quyền điều khiển
            string name = b.GetType().Name.ToLower();
            if (b.enabled && (name.Contains("follow") || name.Contains("controller")))
            {
                b.enabled = false;
                disabledBehaviours.Add(b);
            }
        }
        //lưu trạng thái time scale ban đầu
        originalTimeScale = Time.timeScale;
        originalFixedDelta = Time.fixedDeltaTime;
        //Càu đặt pos và fov ban đầu
        Vector3 startPos = focusTarget.position + startPosOffset;
        Vector3 targetEndPos = focusTarget.position + endPosOffset;
        transform.position = startPos;
        transform.LookAt(focusTarget.position);
        deathCamera.fieldOfView = sFOV;
        //AP dung slow motion
        Time.timeScale = smScale;
        Time.fixedDeltaTime = originalFixedDelta * Time.timeScale;
        float elapsed = 0f;
        Vector3 currentVelocity = Vector3.zero;
        while (elapsed < zDuration)
        {
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / zDuration));

            Vector3 desiredPos = Vector3.Lerp(startPos, targetEndPos, t);
            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref currentVelocity, positionSmoothTime, Mathf.Infinity, dt);

            deathCamera.fieldOfView = Mathf.Lerp(deathCamera.fieldOfView, Mathf.Lerp(sFOV, eFOV, t), Mathf.Clamp01(dt * 8f));

            transform.LookAt(focusTarget.position);

            yield return null;
        }
        //dừng lại 1 chút
        float pauseElapsed = 0f;
        while(pauseElapsed < pauseAfter)
        {
            float dt = Time.unscaledDeltaTime;
            pauseElapsed += dt;
            transform.LookAt(focusTarget.position);
            yield return null;
        }
        //Thiết lập lại time và kích hoạt lại các behaviour đã tắt
        Time.timeScale = originalTimeScale;
        Time.fixedDeltaTime = originalFixedDelta;
        foreach(var b in disabledBehaviours)
        {
           if(b!=null) b.enabled = true;
        }
        deathCamera.fieldOfView = endFOV;
        yield break;
    }

}
