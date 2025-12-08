using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttackController : MonoBehaviour
{
    private PlayerInputs playerInputs;

    [SerializeField] private AttackController attackController;

    void Awake()
    {
        playerInputs = new PlayerInputs();
        // fallback: tự tìm AttackController nếu người dùng quên gán
        if (attackController == null)
        {
            attackController = GetComponent<AttackController>();
            if (attackController == null)
            {
                Debug.LogWarning("PlayerController: No AttackController found on same GameObject. Please assign in Inspector.");
            }
        }
    }

    void OnAttackPerformed(InputAction.CallbackContext context)
    {
        if (!context.performed) return;
        string keyName = context.control.name;
  
        int attackIndex = 0;
        switch (keyName)
        {
            case "1": attackIndex = 0; break;
            case "2": attackIndex = 1; break;
            case "3": attackIndex = 2; break;
            case "4": attackIndex = 3; break;
        }
        if (attackController != null)
        {
            bool started = attackController.TryAttack(attackIndex);
            if (!started) Debug.Log("Can't attack now.");
        }

    }

    private void OnEnable()
    {
        playerInputs.Player.Enable();
        playerInputs.Player.Attack.performed += OnAttackPerformed;
    }
    private void OnDisable()
    {

        playerInputs.Player.Attack.performed -= OnAttackPerformed;
        playerInputs.Player.Disable();
    }

}
