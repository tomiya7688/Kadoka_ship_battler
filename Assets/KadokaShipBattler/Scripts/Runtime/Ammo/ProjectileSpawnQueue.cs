using System;
using System.Collections.Generic;
using KadokaShipBattler.Characters;

namespace KadokaShipBattler.Ammo
{
    /* { 責務: 効果が出した生成要求を溜め、Unity側が1フレームに1度まとめて受け取るための待ち行列です。 } */
    public sealed class ProjectileSpawnQueue
    {
        private readonly List<ProjectileSpawnRequest> pending = new();

        public int Count => pending.Count;

        /* { 処理: 要求を末尾に追加します。 } */
        public void Enqueue(ProjectileSpawnRequest request) => pending.Add(request);

        /* { 処理: 溜まった要求を登録順に取り出して空にします。戻り値: 取り出した要求の一覧（なければ空）。 } */
        public IReadOnlyList<ProjectileSpawnRequest> Drain()
        {
            var drained = Array.AsReadOnly(pending.ToArray());
            pending.Clear();
            return drained;
        }
    }
}
