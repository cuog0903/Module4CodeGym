using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInput : MonoBehaviour
{
    public RoleBase player;
    public RoleBase enemy;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            player.SetCurrentTarget(enemy);
            player.DealDamage(enemy, 20);
            Debug.Log("PlayerInput: Gọi vào đây chua");
        }
    }
}

