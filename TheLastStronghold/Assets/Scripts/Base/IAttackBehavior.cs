using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IAttackBehavior
{
  void ExecuteAttack(UnitBase attacker, UnitBase target);//ĐỊnh nghĩa hành vi tấn công
}
