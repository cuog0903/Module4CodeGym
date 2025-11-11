using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Tác dụng: giúp các hệ thống như weapon, skill, bẫy, projecttiles chỉ cần kiểm tra IAttackable mà không quan tâm đến đối tượng cụ thể là gì (bất kể đối tượng nào kế thừa IAttackable đêu có các hành vi này: player, enemy, trap...(Các đối tượng có thể nhận sát thương)
public interface IAttackable
{
    void TakeDamage(float amount, UnitBase attacker);//định nghĩa hành vi khi đối tượng nhận sát thương
    bool isDead {  get; }//Kiểm tra xem đối tượng chết chưa, đây là cách viết xử dụng property nhé
}
