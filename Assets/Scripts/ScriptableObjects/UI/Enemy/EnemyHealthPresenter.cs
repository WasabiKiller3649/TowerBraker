using R3;
using VContainer.Unity;

public class EnemyHealthPresenter :  IStartable {
    private readonly IHealthModel _model = default;
    private readonly IHealthView _view = default;

    public EnemyHealthPresenter(IHealthModel model, IHealthView view) {
        _model = model;
        _view = view;
    }

    public void Start() {
        _model.Health.Subscribe(value => _view.OnTakeDamage(value));
    }
}