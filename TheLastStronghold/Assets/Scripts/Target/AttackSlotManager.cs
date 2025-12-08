using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static AttackSlotManager;

public static class AttackSlotManager
{
    private static Dictionary<Transform, List<Slot>> slotMap = new Dictionary<Transform, List<Slot>>();
    public class Slot
    {
        public Vector3 offset;
        public bool occupied;
        public BotControllerV2 user;
    }
    private static bool allowSlotPerFrame = false;
    private static int lastFrame = -1;
    //Tạo danh sách slot cho target nếu chưa có
    //Logic: Tôi có 1 target là tôi cần tạo ra danh sách các slot xung quanh target để user (Botcontroller có thể đứng vào)
    public static void RegisterTarget(Transform target, int slotCount, float radius)
    {
        if (target == null) return;
        if (slotMap.ContainsKey(target))
        {
            Debug.Log($"[SlotManager] Target {target.name} đã tồn tại slot list");
            return;
        }
           

        List<Slot> slots = new List<Slot>();
        float step = 360f / slotCount;

        for (int i = 0; i < slotCount; i++)
        {
            float angle = step * i * Mathf.Deg2Rad;//(pi/180)
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
            slots.Add(new Slot { offset = offset, occupied = false, user = null });
            Debug.Log($"[SlotManager] Slot #{i} offset = {offset}");
        }

        slotMap[target] = slots;
        Debug.Log($"[SlotManager] Total slots created = {slots.Count}");
    }
    public static Slot AcquireSlot(Transform target, BotControllerV2 bot)
    {
        if (target == null || bot == null) return null;
        if (!slotMap.ContainsKey(target)) return null;
        if (Time.frameCount == lastFrame)
            return null; // chỉ cho 1 bot xin slot mỗi frame

        lastFrame = Time.frameCount;
        allowSlotPerFrame = true;
        foreach (var slot in slotMap[target])
        {
            if (!slot.occupied)
            {
                slot.occupied = true;
                slot.user = bot;
                return slot;
            }
        }
        return null; // Không có slot trống
    }
    public static void ReleaseSlot(Transform target, BotControllerV2 bot)
    {
        if (target == null || bot == null) return;
        if (!slotMap.ContainsKey(target)) return;

        foreach (var slot in slotMap[target])
        {
            if (slot.user == bot)
            {
                Debug.Log($"[SlotManager] RELEASE slot by {bot.name} (offset={slot.offset})");
                slot.occupied = false;
                slot.user = null;
                return;
            }
        }
    }
    public static void ReleaseAllSlotsForBot(BotControllerV2 bot)
    {
        if (bot == null) return;
        foreach (var kv in slotMap)
        {
            var list = kv.Value;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].user == bot)
                {
                    list[i].occupied = false;
                    list[i].user = null;
                }
            }
        }
    }
    public static Vector3 GetWorldPos(Transform target, Slot slot)
    {
        if (target == null) return Vector3.zero;
        if (slot == null) return target.position;
        Vector3 basePos = target.position + slot.offset;
        Vector3 rayStart = basePos + Vector3.up * 5f;
        // Mặc định y = target.position.y (fallback)
        float groundY = target.position.y;
        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, 20f, LayerMask.GetMask("groundMask")))
        {
            groundY = hit.point.y;
        }
        return new Vector3(basePos.x, groundY, basePos.z);
    }
    public static void DebugPrintSlots(Transform target)
    {
        if (!slotMap.ContainsKey(target))
        {
            Debug.Log($"[SlotManager] Target {target.name} has NO slots!!!");
            return;
        }

        Debug.Log($"[SlotManager] --- SLOT STATUS for {target.name} ---");

        int i = 0;
        foreach (var s in slotMap[target])
        {
            string user = s.user == null ? "NONE" : s.user.name;
            Debug.Log($" Slot {i}: occ={s.occupied} user={user} offset={s.offset}");
            i++;
        }
    }

}
