using LitMotion;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/HealthViewData")]
public class HealthViewData : ScriptableObject {
    [SerializeField] private float _decreaseDuration = 0.0f;
    [SerializeField] private Ease _decreaseEase = default;

    public float DecreaseDuration => _decreaseDuration;
    public Ease DecreaseEase => _decreaseEase;
}