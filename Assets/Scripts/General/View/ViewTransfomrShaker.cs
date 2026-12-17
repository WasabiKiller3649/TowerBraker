using LitMotion;
using UnityEngine;
using VContainer;

public class ViewTransformShaker {
    private readonly SerializableMotionSettings<Vector3, NoOptions> _settings = default;
    private Transform _transform = default;
    private CompositeMotionHandle _motionHandles = default;

    public ViewTransformShaker(SerializableMotionSettings<Vector3, NoOptions> settings, 
        [Key("ViewTransform")]Transform viewTransform) {
        _motionHandles = new CompositeMotionHandle();

        _settings = settings;
        _transform = viewTransform;
    }

    public void OnHit() {
        _motionHandles.Complete();

        Vector3 startValues = _settings.StartValue;
        Vector3 endValue = _settings.EndValue;
        float duration = _settings.Duration;
        Ease ease = _settings.Ease;
        LMotion.Shake.Create(startValues, endValue, duration)
            .WithEase(ease)
            .Bind(value => {
                _transform.position += value;
            })
            .AddTo(_motionHandles);
    }
}