using System.Collections;
using System.Collections.Generic;
using UnityEditor.Search;
using UnityEngine;
using UnityEngine.UI;

public class HealthBarStone : MonoBehaviour
{
    [SerializeField] private Slider slider;
    [SerializeField] private CanvasGroup canvasGroup;
    private HealthComponent target;
    public void Bind(HealthComponent healthComponent)
    {
        Debug.Log("BIND HEALTH BAR STONE");
        this.target = healthComponent;
        target.OnHealthChanged += UpdateBar;
        target.OnDied += Hide;
        UpdateBar(healthComponent.Current, healthComponent.MaxHealth);
    }
    private void OnDestroy()
    {
        if(target != null)
        {
            target.OnHealthChanged -= UpdateBar;
            target.OnDied -= Hide;
        }
    }
    private void UpdateBar(float current, float max)
    {
        slider.value = current/max;
        //Lần đầu nhận Damage sẽ hiển thị HealthBar
        if(current < max)
        {
            Show();
        }
    }
    public void Show()=> canvasGroup.alpha = 1f;
    public void Hide() => canvasGroup.alpha = 0f;

}
