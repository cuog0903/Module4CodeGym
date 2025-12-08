using UnityEngine;

public class SlotGroup
{
    public float radius;
    public int slotCount;
    public Vector3[] slots;
    public bool[] occupied;

    public SlotGroup(float radius, int slotCount)
    {
        this.radius = radius;
        this.slotCount = slotCount;

        slots = new Vector3[slotCount];
        occupied = new bool[slotCount];

        float angleStep = 360f / slotCount;

        for (int i = 0; i < slotCount; i++)
        {
            float angle = angleStep * i * Mathf.Deg2Rad;

            slots[i] = new Vector3(
                Mathf.Cos(angle) * radius,
                0f,
                Mathf.Sin(angle) * radius
            );
        }
    }

    public int AcquireSlot()
    {
        for (int i = 0; i < slotCount; i++)
        {
            if (!occupied[i])
            {
                occupied[i] = true;
                return i;
            }
        }
        return -1;
    }

    public void ReleaseSlot(int index)
    {
        if (index >= 0 && index < slotCount)
            occupied[index] = false;
    }
}

