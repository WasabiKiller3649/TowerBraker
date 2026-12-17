using R3;

/// <summary>
/// 体力の実際の値を実装する
/// ReactiveProperty型のHealthを実装する
/// </summary>
public interface IHealthModel {
    public ReadOnlyReactiveProperty<float> Health { get; }
}