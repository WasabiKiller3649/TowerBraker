/// <summary>
/// 体力を表示する
/// ダメージを受けた時の処理を実装する
/// </summary>
public interface IHealthView {
    public void OnTakeDamage(float current);
}