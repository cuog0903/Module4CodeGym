using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using UnityEngine.Windows;

public class Player : UnitBase
{
    private static Player instance;
    public static Player Instance => instance;
    //public HealthBar HealthBar;
    private Animator animator;
    private CharacterController controller;
    protected override void Start()
    {
        base.Start();
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);


        animator = GetComponent<Animator>();
        controller = GetComponent<CharacterController>();
    }

    //private void LateUpdate()
    //{
    //    HealthBar.SetHealth(health.Current, health.MaxHealth);       
    //}

    protected override void Die()
    {
        base.Die();
        Debug.Log("Player died!");
        animator.SetTrigger("isDeath");
        // đợi 1 frame trước khi tắt collider
        StartCoroutine(DisableControllerAfterFrame());
        StartCoroutine(WaitForDeathAnimation());

       
    }
    private IEnumerator DisableControllerAfterFrame()
    {
        yield return null; // đợi 1 frame
        if (controller != null)
        {
            controller.enabled = false;
            Debug.Log("CharacterController disabled after 1 frame");
        }
    }
    private IEnumerator WaitForDeathAnimation()
    {
        // Lấy thời lượng clip Death
        AnimatorClipInfo[] clipInfo = animator.GetCurrentAnimatorClipInfo(0);
        float duration = clipInfo.Length > 0 ? clipInfo[0].clip.length : 4f; // dự phòng 2s

        yield return new WaitForSeconds(duration);

       
    }

}