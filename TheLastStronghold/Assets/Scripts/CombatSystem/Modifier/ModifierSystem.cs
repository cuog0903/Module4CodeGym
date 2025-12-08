using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// ModifierSystem hoàn chỉnh:
/// - Hỗ trợ flat add, percent-add (cộng vào base), percent-mul (nhân cuối)
/// - Duration (seconds), auto-remove khi hết thời gian
/// - SourceId để có thể remove/refresh các modifier từ cùng 1 nguồn (item, buff, skill)
/// - Apply(type, baseValue) trả về final stat (sử dụng StatCalculator.Calculate)
/// </summary>
public class ModifierSystem
{
    //Lưu modifiuer đang áp dụng
    [Serializable]
    public class ModifierInstance
    {
        public StatType stat;
        public float flatAdd;        // cộng thẳng => otherValue
        public float percentAdd;     // cộng % lên base => basePercent (ví dụ +0.2 = +20%)
        public float percentMul;     // nhân cuối => allPercent = product(1 + percentMul)
        public float duration;       // <=0 -> vĩnh viễn
        public string sourceId;      // id của nguồn (ví dụ "Item_Sword_01", "Buff_Rage", "Passive_1")
        public bool refreshOnAdd;    // nếu true, add cùng source sẽ refresh duration thay vì chồng bản mới
        public int maxStacks;        // 1 = không stack, >1 = max stack số lượng, dugnf 
        public DateTime createdAt;
        public ModifierInstance(StatType stat)
        {
            this.stat = stat;
            flatAdd = 0f;
            percentAdd = 0f;
            percentMul = 0f;
            duration = -1f; // -1: permanent
            sourceId = null;
            refreshOnAdd = false;
            maxStacks = 1;
            createdAt = DateTime.UtcNow;
        }

        public bool IsPermanent => duration <= 0f;
    }

    List<ModifierInstance> listModifierInstance = new List<ModifierInstance>();//Quản lý tất cả các modifier có thể thêm vào


    //Thêm modifier, có thể gọi hàm này từ EffectBase, ItemSystem, BuffSystem...
    public ModifierInstance AddModifier(StatType stat, float flatAdd = 0f, float percentAdd = 0f, float percentMul = 0f, float duration = -1f, string sourceId = null, bool refreshOnAdd = false, int maxStacks = 1)
    {
        //Kiểm tra xem nếu refreshOnAdd và sourceId thêm vào đã có (có cùng stat) thì ghi đè giá trị thêm vào là làm mới duration
        if(!string.IsNullOrEmpty(sourceId) && refreshOnAdd)
        {
            for(int i = 0; i < listModifierInstance.Count; i++)
            {
                var modifierInstance = listModifierInstance[i];
                if(modifierInstance.sourceId == sourceId && modifierInstance.stat == stat)
                {
                    modifierInstance.flatAdd = flatAdd;
                    modifierInstance.percentAdd = percentAdd;
                    modifierInstance.percentMul = percentMul;
                    modifierInstance.duration = duration;
                    modifierInstance.maxStacks = maxStacks;
                    modifierInstance.createdAt = DateTime.UtcNow;
                    modifierInstance.refreshOnAdd = refreshOnAdd;
                    return modifierInstance;
                }
            }
        }
        //Nếu không thì thêm instance mới như bình thường thôi
        var newModifierInstance = new ModifierInstance(stat)
        {
            flatAdd = flatAdd,
            percentAdd = percentAdd,
            percentMul = percentMul,
            duration = duration,
            sourceId = sourceId,
            refreshOnAdd = refreshOnAdd,
            maxStacks = Math.Max(1, maxStacks)
        };
        //Trường hợp mà modifier không cho phép chồng stack (maxStacks == 1)
        //Mà trong List modifier đã có sourceId thì thay thế modifier cũ thôi
        if (!string.IsNullOrEmpty(sourceId) && newModifierInstance.maxStacks == 1)
        {
            for (int i = 0; i < listModifierInstance.Count; i++)
            {
                var modifier = listModifierInstance[i];
                if (modifier.sourceId == sourceId && modifier.stat == stat)
                {
                    listModifierInstance[i] = newModifierInstance;
                    return newModifierInstance;
                }
            }
        }
        //Trường hợp modifier cho phép có nhiều stacks
        //Nếu đã có quá nhiều stack từ cùng source, thì cần giữ số stack maxStacks để tránh việc chồng quá nhiều stack dẫn đến mất cân bằng
        if (!string.IsNullOrEmpty(sourceId) && newModifierInstance.maxStacks > 1)
        {
            int existingFromSource = 0;
            for (int i = 0; i < listModifierInstance.Count; i++)
                if (listModifierInstance[i].sourceId == sourceId && listModifierInstance[i].stat == stat)
                    existingFromSource++;

            if (existingFromSource >= newModifierInstance.maxStacks)
            {
                // bỏ modifier cũ nhất trong cùng source để nhường chỗ (FIFO)
                for (int i = 0; i < listModifierInstance.Count; i++)
                {
                    if (listModifierInstance[i].sourceId == sourceId && listModifierInstance[i].stat == stat)
                    {
                        listModifierInstance.RemoveAt(i);
                        break;
                    }
                }
            }
        }

        listModifierInstance.Add(newModifierInstance);
        return newModifierInstance;
    }
    //Thêm nhanh 1 dạng modifier
    public ModifierInstance AddFlat(StatType stat, float flat, float duration = -1f, string sourceId = null)
    {
        return AddModifier(stat, flatAdd: flat, duration: duration, sourceId: sourceId);
    }
    public ModifierInstance AddPercentAdd(StatType stat, float percentAdd, float duration = -1f, string sourceId = null)
    {
        return AddModifier(stat, percentAdd: percentAdd, duration: duration, sourceId: sourceId);
    }
    public ModifierInstance AddPercentMul(StatType stat, float percentMul, float duration = -1f, string sourceId = null)
    {
        return AddModifier(stat, percentMul: percentMul, duration: duration, sourceId: sourceId);
    }
    //Xóa modifier khi không còn thỏa mãn điều kiện
    public void RemoveBySource(string sourceId)
    {
        if (string.IsNullOrEmpty(sourceId)) return;
        for (int i = listModifierInstance.Count - 1; i >= 0; i--)
            if (listModifierInstance[i].sourceId == sourceId)
                listModifierInstance.RemoveAt(i);
    }
    public void RemoveSpecific(ModifierInstance inst)
    {
        if (inst == null) return;
        listModifierInstance.Remove(inst);
    }
    //Áp lên 1 stat: Dược gọi trong RoleBase.RecalculateAllStats()
    //Trả về final stat (dùng để tính final damage)
    public float Apply(StatType type, float baseValue)
    {
        // Tập hợp các modifier liên quan
        float sumFlat = 0f;        // otherValue
        float sumPercentAdd = 0f;  // basePercent (tổng các percent-add)
        float productPercentMul = 1f; // allPercent (tích các (1 + percentMul))

        foreach (var modifier in listModifierInstance)
        {
            if (modifier.stat != type) continue;
            sumFlat += modifier.flatAdd;
            sumPercentAdd += modifier.percentAdd;
            // percentMul: nếu m.percentMul = 0.3 nghĩa là +30% cuối => multiply by (1 + 0.3)
            productPercentMul *= (1f + modifier.percentMul);
        }     
        float final = StatCalculator.Calculate(baseValue, sumPercentAdd, sumFlat, productPercentMul);
        return final;
    }
    //Đếm thời gian tồn tại của Modifier và xóa hết các modifier nếu nó hết hạn
    //Gọi Tick trong Update của RoleBase nhé
    public void Tick(float dt)
    {
        for (int i = listModifierInstance.Count - 1; i >= 0; i--)
        {
            var modifier = listModifierInstance[i];
            if (modifier.IsPermanent) continue; // vĩnh viễn
            modifier.duration -= dt;
            if (modifier.duration <= 0f)
                listModifierInstance.RemoveAt(i);
        }
    }
    //Reset lại từ đầu
    public void Clear()
    {
        listModifierInstance.Clear();
    }
}
