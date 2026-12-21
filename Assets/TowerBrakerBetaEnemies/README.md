# TowerBraker ベータ版敵パッケージ

敵バリエーション仕様書（ストライカー／シューター／チャージャー）のベータ版実装です。
名前空間は `TowerBraker.BetaEnemies` です。ダメージの受け渡しは既存の `IDamageable` / `AttackHitResult`（グローバル名前空間）を使うため、取り込み先プロジェクトにその2ファイルが必要です（TowerBraker本体には存在します）。

## 使い方

1. UnityPackageを取り込むと `Assets/TowerBrakerBetaEnemies/` に入ります。
2. 空のGameObjectへ `BetaEnemySpawnSample`（Samples）を付け、PlayerのTransformを設定すると3種が生成されます。
3. 自前で生成する場合は `BetaEnemyFactory.Create(BetaEnemyType.Striker, 位置, ウェーブ, プレイヤーTransform)` を呼びます。ターゲット省略時は Player タグを検索します。
4. プレイヤー側で `IDamageable` を実装すると敵の攻撃ダメージを受け取れます。未実装でも敵は動作します（ダメージだけ入りません）。
5. 敵へダメージを与える場合は敵の `TakeDamage(ダメージ, 攻撃元位置)` を呼びます。
6. 死亡時は `Died` イベントで経験値・装備ドロップ率・ポーションドロップ率・死亡位置を受け取れます。ドロップ実体は未実装です。

## 注意

- パラメーターは `BetaEnemyParams`（ScriptableObject）で、Factory生成時は種別既定値が個別生成されます。Initializeでウェーブ補正を直接書き込むため、同一インスタンスを複数敵で共有しないでください。
- 見た目はプリミティブ（カプセル、種別で色分け）と実行時生成のHPバーです。Animator依存はありません。
- 弾丸は壁・地面以外の通常コライダーでも消滅します。
