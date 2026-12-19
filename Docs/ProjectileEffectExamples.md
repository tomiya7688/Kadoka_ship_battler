# 特殊効果の例とAI接続

## 要約

[Projectile・弾特殊効果設計](ProjectileAmmoDesign.md) が定めた特殊効果の仕組みについて、具体例（盾、盾割り、反射、範囲消去、変化、召喚）、AIとの接続、参考にした点をまとめます。

## 背景と目的

設計書が300行を超えたため、仕組みの定義（`ProjectileAmmoDesign.md`）と、その具体例・接続（この文書）に分けました。内容は移しただけで、変更していません。

## 特殊効果例

### Shield

- maxHardnessを高くする。
- Shield tag。
- 基本的には専用コード不要。

### Shield Breaker Hammer

- PreClashで相手のShield tagを確認。
- 該当する場合 `DestroyOther`。
- 自分の硬さを通常衝突では減らさない。
- 盾以外には通常衝突。

### Reflector

- PreClashでReflectableなら `ReflectOther`。
- 反射後は所有陣営、進行方向、対象船を更新する。

### Area Clear

- OnHit / OnDestroyedで範囲内Projectileへ破壊要求。
- 自分を起点とする一度だけのArea Effect。

### Transform On Clash

- 1回目の衝突で別Profileへ変化。
- damage / hardness / presentationを差し替える。
- 日本刀のような「強力な1回目の迎撃後に弱体化」を表現できる。

### Summon

- Projectile自体が直接船体へダメージを与えるのではなく、OnHitShipでSummon Actionを発行する。
- 演出とダメージ計算は分離する。

## AIとの接続

AIは弾名ではなく評価用情報を読む。

最低限:

- damage
- weight
- remaining / max hardness
- flight speed
- usable cannon trajectories
- AI tags / expected effects

特殊効果は `AiUtilityHints` を定義できる。

例:

- antiShield
- interception
- areaClear
- boardingSupport
- shipDamage
- defense

AIはEffectクラスの型名を直接条件分岐に使わない。

## スラもり3から参考にした点

スラもり3では、通常弾の多くが硬さ1、スライダーバッジが硬さ2、鉄の盾が3、メタルキングの盾が5で、鉄の盾は3発まで相手弾を防ぐ。キャラクターのキラーマシンも硬さ2で、侵入時に1発なら耐える。したがってKadokaでは硬さを衝突耐久として扱う。

また、盾を一方的に壊すハンマー、反射、周囲の弾を消す弾、デッキ常駐効果、所持中効果、複数アイテムの合成など、硬さだけでは表現できない効果が多いため、Effectを領域別に分離する。
