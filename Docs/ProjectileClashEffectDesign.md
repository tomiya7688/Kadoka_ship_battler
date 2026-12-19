# 反射・範囲消去・変化の設計（Issue #41 第3段階）

## 背景と目的

弾同士が衝突したとき、相手を撃ち返す、周囲の弾をまとめて消す、相手を別の弾に変える、といった特殊効果が必要です。この文書は、それらを純C#の効果クラスとして実装した範囲と、Unity側に残る未接続の範囲を示します。弾の硬さと衝突の基本規則は [Projectile・弾特殊効果設計](ProjectileAmmoDesign.md) を正とします。

## 反射・範囲消去（最終確認日 2026-11-08）

- `ReflectTaggedProjectileEffect(tag, maxReflections=1)`: 指定タグの相手を直近の撃ち出し地点（初回は発射元、再反射では前回反射された位置）へ直線で撃ち返します。相手の耐久・タグ・飛行秒数は保ち、自分は消耗しません。1つの弾が反射される回数に上限があり、上限に達した弾は通常の衝突処理に進むため、往復し続けることはありません。実体は `CharacterProjectileModel.Reflect(x, y)`（飛行中のみ成功、接触記録を消して直射に切り替え）と `OriginX/OriginY/LastLaunchX/LastLaunchY/ReflectCount` です。
- `ProjectileAreaClear.Clear(x, y, radius, projectiles, except, exceptTag)`: 中心から半径以内（境界を含む）の飛行中の弾を撃墜し、撃墜数を返します。発動した弾自身（`except`）と保護タグの弾は消しません。
- 検証: `Tools/CI/Projectiles` に反射（耐久保持・発射元への着地・上限・タグ不一致・不正値）と範囲消去（境界・保護・二重計上なし・不正値）を追加しました。

## 変化（最終確認日 2026-11-08）

`TransformOnClashProjectileEffect(tag, queue, factory)` は、指定タグの相手に当たると相手を撃墜し、`factory` が作った `ProjectileSpawnRequest`（発射位置・目標・速度・耐久）を `ProjectileSpawnQueue` に積みます。自分は消耗しません。`factory` が null を返した場合は何も変えず通常の衝突処理に進みます。Unity 側は `Drain()` で要求をまとめて受け取り、実体の弾を作ります（この接続は PlayMode が必要なため未実装）。

OnHitCrewは、弾のライフサイクル効果の1つとして `IProjectileLifecycleEffect.OnHitCrew` と `CharacterProjectileModel.NotifyHitCrew()` で実装済みです。弾の状態は変えず、撃墜するかは呼び出し側が決めます。未実装: Unity側の船員命中からの `NotifyHitCrew` 呼び出し（PlayMode が必要）、ScriptableObject変換。

## 飛行の節目で働く効果（ライフサイクル）（最終確認日 2026-12-18）

背景: Issue #41 は、発射・毎更新・着弾・撃墜といった飛行の節目でも特殊弾が働くことを求めています。衝突を上書きする `IProjectileClashEffect` だけでは、これらの節目に効果を差し込めません。

目的: 弾名による分岐なしに、節目ごとの効果を弾へ取り付けられるようにします。

手段: `IProjectileLifecycleEffect`（`Scripts/Runtime/Ammo/`）が `OnLaunch`・`OnTick`・`OnLanded`・`OnDestroyed`・`OnHitCrew` を持ちます。衝突効果とは別のインターフェースで、互いに依存しません。複数の効果は `ProjectileLifecycleChain` に登録順でまとめて渡します。

実行方法: 弾を作った直後、飛行を始める前に `CharacterProjectileModel.AttachLifecycle(effect)` を1回呼びます。

- `OnLaunch` は取り付けの直後に1回呼ばれます。
- `OnTick` は、飛行中の更新ごとに、移動の後で呼ばれます。着地した更新では呼ばれません。この中で弾を撃墜してもかまいません。
- `OnLanded` は目標への着地で1回、`OnDestroyed` は撃墜で1回呼ばれます。衝突耐久が尽きた撃墜も、効果による撃墜も含みます。両方が同じ弾で呼ばれることはありません。
- 取り付けは、null、取り付け済み、飛行中でない弾、飛行を始めた後の弾を拒否します。
- 同じ効果オブジェクトを複数の弾で共有できます。弾ごとの状態は効果に持たせず、弾の状態とタグから読みます。

検証: `Tools/CI/Projectiles/ProjectileLifecycleChecks.cs` が、通知の順序、1回限りの通知、効果内での撃墜、共有、チェーンの登録順、取り付けの拒否を確認します。

### 着弾時の召喚と時間切れ

- `SummonOnLandProjectileEffect(queue, factory)`: 弾が目標へ着地したときだけ、`factory` が着地した弾から作った `ProjectileSpawnRequest` の一覧を、登録順に `ProjectileSpawnQueue` へ積みます。撃墜された弾と、`factory` が null を返した場合は何も積みません。Unity側が `Drain()` で受け取って弾を作ります。
- `ExpireAfterSecondsProjectileEffect(lifetimeSeconds)`: 飛行秒数が上限以上になった更新で弾を撃墜します。上限は0より大きい有限値です。上限の前に着地した弾は対象外です。
- `ProjectileLifecycleChain.OnTick` は、途中の効果が弾を撃墜または着地させたら、残りの効果へ OnTick を渡しません。撃墜の通知の後に更新が届かないようにするためです。

未接続: Unity側の `CharacterProjectile` と `AmmoProjectile` はまだ効果を取り付けていません。接続はPlayMode検証が要るため、Unityのライセンス復旧後に行います。
