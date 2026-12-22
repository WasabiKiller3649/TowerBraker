using R3;
using System;
using UnityEngine;

/// <summary>
/// <para>プレイヤーの経験値とレベルを管理します。</para>
/// <para>必要量の計算式は仮のもので、定数を変更して調整できます。</para>
/// </summary>
public class PlayerExperience : IDisposable
{
    public Observable<int> OnLevelUp => _onLevelUp;

    /// <summary>
    /// <para>現在のレベルを取得します。</para>
    /// </summary>
    public int Level => _level;

    /// <summary>
    /// <para>現在のレベルで保持している経験値を取得します。</para>
    /// </summary>
    public float CurrentExperience => _currentExperience.Value;

    /// <summary>
    /// <para>次のレベルへ上がるために必要な経験値を取得します。</para>
    /// </summary>
    public int RequiredExperience => CalculateRequiredExperience(_level);

    /// <summary>
    /// <para>経験値ゲージ表示用の割合（0から1）を取得します。</para>
    /// </summary>
    public float ExperienceRatio => Mathf.Clamp01(_currentExperience.Value / RequiredExperience);

    /// <summary>
    /// <para>レベル1から2へ上がるために必要な経験値です。</para>
    /// </summary>
    private const int BASE_REQUIRED_EXPERIENCE = 40;

    /// <summary>
    /// <para>レベルが1上がるごとに必要量へ加算される経験値です。</para>
    /// </summary>
    private const int LINEAR_GROWTH_EXPERIENCE = 20;

    /// <summary>
    /// <para>レベル差の二乗に掛けて必要量へ加算される経験値です。</para>
    /// <para>後半ほどレベルアップを重くするために使います。</para>
    /// </summary>
    private const int QUADRATIC_GROWTH_EXPERIENCE = 5;

    private readonly Subject<int> _onLevelUp = default;
    private readonly ReactiveProperty<float> _currentExperience = default;
    private readonly CompositeDisposable _disposables = default;
    private readonly PlayerExperiencePresenter _experiencePresenter = default;
    private int _level = 1;

    public PlayerExperience(PlayerExperiencePresenter presenter) {
        _disposables = new CompositeDisposable();

        _onLevelUp = new Subject<int>().AddTo(_disposables);
        _currentExperience = new ReactiveProperty<float>().AddTo(_disposables);

        _experiencePresenter = presenter;
        _experiencePresenter?.OnLevelUp(_level, RequiredExperience);
    }

    public void Dispose() {
        _disposables.Dispose();
    }

    /// <summary>
    /// <para>経験値を加算し、必要量に達した分だけレベルを上げます。</para>
    /// </summary>
    /// <param name="experience">加算する経験値。</param>
    public void AddExperience(float experience)
    {
        if (experience <= 0)
        {
            return;
        }

        _currentExperience.Value += experience;

        while (_currentExperience.Value >= RequiredExperience)
        {
            _currentExperience.Value -= RequiredExperience;
            _level++;
            _onLevelUp.OnNext(_level);
            _experiencePresenter?.OnLevelUp(_level, RequiredExperience);
        }

        _experiencePresenter?.UpdateExperience(_currentExperience.Value);
    }

    /// <summary>
    /// <para>指定したレベルから次のレベルへ上がるために必要な経験値を計算します。</para>
    /// <para>計算式は「基本値 + 線形増加 × レベル差 + 二次増加 × レベル差の二乗」です。</para>
    /// </summary>
    /// <param name="level">現在のレベル。</param>
    /// <returns>次のレベルへ上がるために必要な経験値。</returns>
    private static int CalculateRequiredExperience(int level)
    {
        int levelDifference = Mathf.Max(0, level - 1);
        return BASE_REQUIRED_EXPERIENCE
            + LINEAR_GROWTH_EXPERIENCE * levelDifference
            + QUADRATIC_GROWTH_EXPERIENCE * levelDifference * levelDifference;
    }
}
