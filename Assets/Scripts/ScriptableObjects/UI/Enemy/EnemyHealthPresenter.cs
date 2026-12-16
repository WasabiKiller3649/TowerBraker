using R3;

public class EnemyHealthPresenter {
    private readonly IHealthModel _model = default;
    private readonly IHealthView _view = default;

    public EnemyHealthPresenter(IHealthModel model, IHealthView view) {
        model.Health.Subscribe(value => view.OnTakeDamage(value));
    }
}