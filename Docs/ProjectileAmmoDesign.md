# Projectile・弾特殊効果設計

## 目的

弾、キャラクター弾、特殊弾を同じ飛翔体基盤で扱いながら、スラもり3のような多様な効果を弾名による分岐なしで追加できるようにする。

## 1. 硬さの意味

`Hardness` は大小比較用の防御力ではなく、**飛翔体同士の通常衝突に耐えられる回数を表す耐久値**とする。

定義値と実行時残量を分離する。

```text
MaxHardness       定義値
RemainingHardness 実行時残量
```

通常の発射可能Projectileは `MaxHardness >= 1`。

### 通常衝突

敵対する2つのProjectileが衝突した場合、特殊効果による上書きがなければ双方の `RemainingHardness` を1減らす。

```text
left.remainingHardness  -= 1
right.remainingHardness -= 1

remainingHardness <= 0 -> Destroyed
```

例:

- 硬さ1 vs 硬さ1 -> 両方消滅
- 硬さ2 vs 硬さ1 -> 前者は残り1で継続、後者は消滅
- 硬さ3の盾 -> 通常衝突を3回処理した時点で消滅
- 硬さ5 -> 通常衝突を5回処理できる

硬いProjectileが柔らかいProjectileに当たっても無傷ではない。

### 同一ペアの多重判定

1回の交差で同じ2個が複数フレーム衝突した扱いにならないようにする。

- 物理イベントを使う場合はEnter相当のみ。
- 独自判定の場合は「分離するまで同一ペアを再解決しない」。

## 2. 衝突対象

通常衝突を行う条件:

- 敵対陣営である。
- 2D上のProjectileの当たり判定が実際に重なる。
- 双方が `Interceptable`。
- 同一ペアの現在の接触が未処理。

**軌道の種類に関係なく、当たれば衝突する。**

味方同士のProjectileは通常衝突しない。

## 3. 弾道

Direct / Arc の違いは、2D空間上で通る軌道そのものの違いとして表現する。

```text
ProjectileState
├─ position2D
├─ trajectory
├─ speed
├─ remainingHardness
└─ status
```

- Direct: 比較的まっすぐ目標へ向かう。
- Arc: 2D上で曲線軌道を描く。
- Special: Behaviourが軌道を変更できる。

DirectとArcが交差して同じ時刻に当たり判定が重なれば衝突する。
軌道が交差していても、通過する時刻が違えば衝突しない。

軌道や高度差による衝突無効化は使用しない。

## 4. 特殊効果による通常衝突の上書き

特殊弾は `PreClash` で通常硬さ処理を上書きできる。

```text
PreClash effects
    ↓ handled?
Yes -> override result
No  -> normal hardness -1 / -1
    ↓
PostClash effects
    ↓
destroy / continue
```

上書きが複数ある場合は `Priority` の高いものを1つだけ採用する。同Priorityは定義順で決め、データ検証で警告する。

### CollisionOverride

最低限:

- `None`: 通常処理
- `Ignore`: 互いに影響せず通過
- `DestroySelf`
- `DestroyOther`
- `DestroyBoth`
- `ReflectOther`
- `TransformSelf`

## 5. Projectile Tag

効果対象を弾名で判定しない。

```text
ProjectileTag
- Shield
- Character
- Summon
- Explosive
- Reflectable
- Interceptable
```

必要になった時だけ追加する。

例:

- HammerEffect: 相手がShieldならDestroyOther。
- MirrorEffect: 相手がReflectableならReflectOther。
- GhostEffect: 通常弾との衝突をIgnoreし、専用Breakerだけ有効。

## 6. 特殊効果は4領域に分ける

特殊な「弾アイテム」の効果を1つの巨大Behaviourへ入れない。

### A. ProjectileEffect

発射後にだけ作用する。

Hook:

- OnLaunch
- Tick
- PreClash
- PostClash
- OnHitShip
- OnHitCrew
- OnDestroyed
- OnExpire

例:

- 盾
- ハンマー
- 反射
- 周囲の弾を消す
- 召喚攻撃
- 多段ヒット
- 着弾後に残留
- 追尾
- 8の字飛行

### B. CarryEffect

船員が所持している間だけ作用する。

例:

- 移動速度補正
- 透明化
- 所持者への状態変化

ProjectileEffectとは別。

### C. DeckPassiveEffect

25枠デッキに入っているだけで作用する。

例:

- 弾出現間隔補正

同じ弾を複数積んだ場合の重複方式は各EffectDefinitionが定義する。

### D. AmmoCombinationRule

複数アイテムを同時に担いだ時の変化。

例:

- Aを3つ -> B
- A/B/Cを指定順で保持 -> D

レシピは複数AmmoDefinitionを参照するため、AmmoDefinition内部ではなく独立したルールデータにする。

## 7. データ構造

```text
AmmoDefinition
├─ id
├─ damage
├─ weight
├─ maxHardness : int
├─ speed
├─ allowedTrajectories
├─ projectileTags
├─ projectileEffects[]
├─ carryEffects[]
└─ deckPassiveEffects[]

AmmoCombinationDefinition
├─ ingredients[]
├─ orderingRule
└─ resultAmmo
```

### Effect Definition

Unity側では各効果をScriptableObjectの定義アセットとして持つ。

```csharp
public abstract class ProjectileEffectDefinition : ScriptableObject
{
    public int Priority { get; }
    public abstract IProjectileEffect CreateRuntime();
}
```

RuntimeはUnity Objectを直接ルール状態として保持せず、純C#のEffect Runtimeへ変換する。

これによりCIで衝突ルールをUnity無しでも検証可能にする。

## 8. 共通Projectile Runtime

AmmoProjectileとCharacterProjectileを最終的に共通状態へ寄せる。

```text
ProjectileRuntime
├─ Source
│  ├─ AmmoDeckRound
│  └─ CrewMember
├─ TeamSide
├─ Damage
├─ MaxHardness
├─ RemainingHardness
├─ Trajectory
├─ LogicalHeight
├─ Tags
├─ Effects
└─ Status
```

キャラクター弾がHardness 2なら、通常弾1発との衝突後はRemainingHardness 1で飛び続ける。次の通常衝突で撃墜される。

撃墜されたCharacterProjectileは共通のDowned / Respawn処理へ入る。

## 9. 特殊効果例、AIとの接続、参考にした点

特殊効果の具体例（盾、盾割り、反射、範囲消去、変化、召喚）、AIとの接続、参考にした点は、[特殊効果の例とAI接続](ProjectileEffectExamples.md) に分けて書いています。

## 通常砲弾の実装状況（2026-11-07）

通常砲弾は `AmmoProjectile` として飛び、キャラクター弾と同じ衝突耐久（`UpdateContact`/`Hit`）と弾道（Direct/Arc）で衝突し、着弾時にだけ既存のダメージ処理を呼びます。詳細は [キャラクターの弾化](CharacterProjectile.md) の「通常砲弾の飛翔体化」を参照してください。共通 `ProjectileRuntime` への完全統合とEffect（盾・反射など）は Issue #41 の範囲です。

## 特殊効果の実装状況（Issue #41 第1段階、最終確認日 2026-11-07）

純C#で次を実装済みです（`Assets/KadokaShipBattler/Scripts/Runtime/Ammo/ProjectileEffects.cs`）。Unityの実行状態やScriptableObjectへの変換は後続です。

- `ClashEffectChain`: 衝突時の効果を登録順に評価し、最初に通常処理を上書きした効果で止めます。同じ効果を複数の弾で共有できます。
- `BreakTaggedProjectileEffect`（盾割り）と `IgnoreTaggedProjectileEffect`（すり抜け）: 弾名ではなくタグで相手を選びます。弾には `AddTag` / `HasTag` でタグを付けます。
- `AmmoCombinationRules`: 素材の組み合わせから結果IDを引く規則表です。弾定義の外で登録でき、素材の順序に依存せず、同じ素材集合の二重登録を拒否します。
- 検証: `Tools/CI/Projectiles` の dotnet チェックで、再利用・評価順・タグ不一致時の通常処理・素材規則を確認しています。

### 所持効果・デッキ効果（Issue #41 第2段階、最終確認日 2026-11-07）

`ScopedEffects.cs` に `ICarryEffect`（所持中だけ）と `IDeckPassiveEffect`（デッキにある間だけ）を追加しました。両者と飛翔効果は別のインターフェースで、互いに依存しません。有効化・無効化は型に依存しない `ScopedEffectLedger<TEffect>` が所有者ID単位で管理し、通知は1回ずつです。所持用とデッキ用で別の台帳を持つため、同じ効果オブジェクトを両方に使っても一方の解除が他方に影響しません。

追加（第3段階）: `AreaClearProjectileEffect`（着地時の範囲消去、保護タグ対応）、`SummonOnHitProjectileEffect`（船員命中時の召喚）を `IProjectileLifecycleEffect` として実装しました。`ProjectileHitHooks.cs` に PostClash・OnHitShip・OnExpire の任意インターフェースを定義しました。盾は高い硬さだけで成立する例として検査済みです。追加分は `ProjectileExtensionChecks.cs` で検査し、`ProjectileChecks` 全体は160件がパスします。

未接続: ScriptableObject変換、AmmoDefinitionの projectileTags・各Effect配列・maxHardness、Unity側の船員命中からの呼び出し（`NotifyHitCrew` は実装済み）、モデルからのPostClash・OnHitShip・OnExpireの呼び出し口（船への命中の通知口はまだありません）。反射・変化・ライフサイクル・時間切れは [反射・範囲消去・変化の設計](ProjectileClashEffectDesign.md) を参照してください。
