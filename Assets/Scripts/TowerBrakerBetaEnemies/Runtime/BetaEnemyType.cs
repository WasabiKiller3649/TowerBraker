namespace TowerBraker.BetaEnemies
{
    /// <summary>
    /// <para>ベータ版敵の種類を定義します。</para>
    /// </summary>
    public enum BetaEnemyType : int
    {
        /// <summary>
        /// <para>近接型ストライカー。</para>
        /// </summary>
        Striker = 0,

        /// <summary>
        /// <para>遠距離型シューター。</para>
        /// </summary>
        Shooter = 1,

        /// <summary>
        /// <para>突進型チャージャー。</para>
        /// </summary>
        Charger = 2,
    }
}
