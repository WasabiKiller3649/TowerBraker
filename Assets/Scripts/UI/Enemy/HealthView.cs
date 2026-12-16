using LitMotion;
using LitMotion.Extensions;
using UnityEngine;
using UnityEngine.UI;

public class HealthView : MonoBehaviour, IHealthView {
    [SerializeField] private Image _healthGauge = default;
    [SerializeField] private HealthViewData _viewData = default;

    private CompositeMotionHandle _motionHandles = default;

    private void Start() {
        _motionHandles = new CompositeMotionHandle();
        _healthGauge.type = Image.Type.Filled;
    }

    public void OnTakeDamage(float current) {
        _motionHandles.Complete();

        LMotion.Create(_healthGauge.fillAmount, current, _viewData.DecreaseDuration)
            .WithEase(_viewData.DecreaseEase)
            .BindToFillAmount(_healthGauge)
            .AddTo(_motionHandles);
    }
}