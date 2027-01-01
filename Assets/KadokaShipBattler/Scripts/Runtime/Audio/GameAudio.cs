using System.Collections.Generic;
using KadokaShipBattler.Characters;
using KadokaShipBattler.Core;
using UnityEngine;

namespace KadokaShipBattler.Audio
{
    /* {
      "責務": { "GameAudio": "戦闘の公開状態の変化を監視し、対応する効果音を鳴らす。Mキーで消音を切り替える" },
      "フィールド": {
        "volume": "再生音量（0から1）。Inspector から調整できる",
        "muted": "消音中かどうか",
        "clips": "種類ごとに生成済みの AudioClip",
        "arena": "監視する戦闘。Initialize で設定する",
        "baselineTaken": "監視の基準値を取ったかどうか。初回の更新では鳴らさない"
      },
      "処理": [
        "Initialize で生成した効果音と AudioSource を用意する",
        "毎フレーム、船の耐久・大砲の装填・弾の所持数・終了状態を前回値と比べる",
        "変化に応じて SoundKind を再生する",
        "Mキーで消音を切り替える"
      ],
      "副作用": {
        "AudioSource": "このコンポーネントの GameObject に1つ追加する",
        "static current": "最後に初期化したインスタンスを保持する"
      },
      "補足": [
        "親は BattlePrototype と同じ GameObject に AddComponent してから Initialize を呼ぶ",
        "BattlePrototype 本体は変更しない。公開プロパティを読むだけ"
      ]
    } */
    public sealed class GameAudio : MonoBehaviour
    {
        // 効果音のサンプルレート（Hz）です。
        private const int SampleRate = ToneModel.DefaultSampleRate;
        // 消音を切り替えるキーです。
        private const KeyCode MuteKey = KeyCode.M;

        [SerializeField, Range(0f, 1f)] private float volume = 0.6f;

        // 最後に初期化されたインスタンスです。Play はこれを使って鳴らします。
        private static GameAudio current;

        private readonly Dictionary<SoundKind, AudioClip> clips = new();
        private AudioSource source;
        private BattlePrototype arena;
        private bool muted;
        private bool baselineTaken;
        private bool finishedPlayed;
        private float lastPlayerHp;
        private float lastEnemyHp;
        private int lastPlayerAmmo;
        private bool lastPlayerLoaded;

        /* {
          "責務": { "Volume": "再生音量を取得・設定する。設定時は0から1に収める" }
        } */
        public float Volume
        {
            get => volume;
            set => volume = Mathf.Clamp01(value);
        }

        /* {
          "責務": { "IsMuted": "消音中かどうかを返す" }
        } */
        public bool IsMuted => muted;

        /* {
          "責務": { "Initialize": "監視する戦闘を設定し、効果音と再生先を用意する" },
          "処理": [
            "効果音が未生成なら、ToneModel から全種類を生成する",
            "AudioSource を取得するか追加し、2D の再生設定にする",
            "現在の公開状態を次の比較の基準にする（初回は鳴らさない）"
          ],
          "引数": { "battle": "監視する戦闘。null の時は何もしない" },
          "副作用": { "current": "このインスタンスへ置き換える" }
        } */
        public void Initialize(BattlePrototype battle)
        {
            if (battle == null) return;
            // 生成は一度だけ行い、再初期化では既存の clip を使う
            if (clips.Count == 0) CreateClips();
            source = GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            arena = battle;
            baselineTaken = false;
            finishedPlayed = false;
            current = this;
        }

        /* {
          "責務": { "Play": "指定した効果音を、初期化済みのインスタンスで鳴らす" },
          "引数": { "kind": "鳴らす効果音の種類" },
          "副作用": { "AudioSource": "1回再生する" },
          "補足": [
            "未初期化、消音中、または未生成の種類の時は何もしない",
            "どこからでも呼べるように static にしている"
          ]
        } */
        public static void Play(SoundKind kind)
        {
            if (current == null) return;
            current.PlayClip(kind);
        }

        /* {
          "責務": { "SetMuted": "消音状態を設定する" },
          "引数": { "value": "true で消音、false で再生する" }
        } */
        public void SetMuted(bool value) => muted = value;

        /* {
          "責務": { "OnDestroy": "このインスタンスが現在の再生先だった時に参照を外す" },
          "副作用": { "static current": "自分なら null に戻す" }
        } */
        private void OnDestroy()
        {
            if (current == this) current = null;
        }

        /* {
          "責務": { "Update": "Mキーを処理し、戦闘の状態変化を効果音へ変換する" },
          "処理": ["消音キーを処理する", "初期化済みなら状態の変化を監視する"]
        } */
        private void Update()
        {
            if (Input.GetKeyDown(MuteKey)) muted = !muted;
            Watch();
        }

        /* {
          "責務": { "Watch": "戦闘の公開状態を前回値と比べ、変化した時に効果音を鳴らす" },
          "処理": [
            "船・大砲・弾の現在値を読む",
            "初回は基準値として保存し、鳴らさずに終わる",
            "値の減少・増加・状態の切り替わりを効果音へ対応させる",
            "戦闘が終わった最初の更新で勝敗の効果音を1回鳴らす"
          ],
          "副作用": { "last値": "次の比較用に現在値を保存する" }
        } */
        private void Watch()
        {
            // 戦闘の準備前（船や大砲がまだ無い時）は何もしない
            if (arena == null || arena.PlayerShip == null || arena.EnemyShip == null) return;

            float playerHp = arena.PlayerShip.CurrentHull + arena.PlayerShip.CurrentCore;
            float enemyHp = arena.EnemyShip.CurrentHull + arena.EnemyShip.CurrentCore;
            int ammo = PlayerAmmoCount();
            bool loaded = arena.PlayerCannon != null && arena.PlayerCannon.IsLoaded;

            if (!baselineTaken)
            {
                // 初回は比較の基準を保存するだけにする
                baselineTaken = true;
                SaveBaseline(playerHp, enemyHp, ammo, loaded);
                return;
            }

            if (ammo > lastPlayerAmmo) PlayClip(SoundKind.Pickup);
            // 装填と発射は大砲の装填状態の切り替わりで判定する
            if (loaded && !lastPlayerLoaded) PlayClip(SoundKind.Load);
            if (!loaded && lastPlayerLoaded) PlayClip(SoundKind.Fire);
            if (enemyHp < lastEnemyHp) PlayClip(SoundKind.Hit);
            if (playerHp < lastPlayerHp) PlayClip(SoundKind.Damage);

            // 終了は1回だけ鳴らす
            if (!finishedPlayed && arena.IsFinished)
            {
                finishedPlayed = true;
                PlayClip(arena.PlayerWon ? SoundKind.Victory : SoundKind.Defeat);
            }

            SaveBaseline(playerHp, enemyHp, ammo, loaded);
        }

        /* {
          "責務": { "SaveBaseline": "次の比較に使う現在値を保存する" },
          "引数": {
            "playerHp": "自船の耐久の合計",
            "enemyHp": "敵船の耐久の合計",
            "ammo": "味方の弾の所持数の合計",
            "loaded": "自船の大砲に弾が装填されているか"
          },
          "副作用": { "last値": "各フィールドを引数の値で上書きする" }
        } */
        private void SaveBaseline(float playerHp, float enemyHp, int ammo, bool loaded)
        {
            lastPlayerHp = playerHp;
            lastEnemyHp = enemyHp;
            lastPlayerAmmo = ammo;
            lastPlayerLoaded = loaded;
        }

        /* {
          "責務": { "PlayerAmmoCount": "味方の乗員が持つ弾の合計を返す" },
          "処理": ["味方の乗員を順に見る", "各乗員の所持数を足す"],
          "戻り値": { "total": "味方全体の所持数。乗員がいない時は0" }
        } */
        private int PlayerAmmoCount()
        {
            var crew = arena.PlayerCrew;
            if (crew == null) return 0;
            int total = 0;
            for (int i = 0; i < crew.Count; i++)
            {
                // 乗員が破棄済みの時は数えない
                if (crew[i] == null) continue;
                var inventory = crew[i].GetComponent<CrewAmmoInventory>();
                if (inventory != null) total += inventory.Count;
            }
            return total;
        }

        /* {
          "責務": { "PlayClip": "消音中と未生成を確認してから、効果音を1回再生する" },
          "引数": { "kind": "鳴らす効果音の種類" },
          "副作用": { "AudioSource": "PlayOneShot で1回再生する" }
        } */
        private void PlayClip(SoundKind kind)
        {
            if (muted || source == null) return;
            // 未生成の種類は鳴らさない
            if (!clips.TryGetValue(kind, out var clip) || clip == null) return;
            source.PlayOneShot(clip, volume);
        }

        /* {
          "責務": { "CreateClips": "全種類の効果音を ToneModel で生成し、AudioClip にする" },
          "処理": ["種類ごとに波形を生成する", "モノラルの AudioClip を作り、サンプルを書き込む"],
          "副作用": { "clips": "全種類の AudioClip を登録する" }
        } */
        private void CreateClips()
        {
            foreach (SoundKind kind in System.Enum.GetValues(typeof(SoundKind)))
            {
                var data = ToneModel.Generate(kind, SampleRate);
                var clip = AudioClip.Create(kind.ToString(), data.Length, 1, SampleRate, false);
                clip.SetData(data, 0);
                clips[kind] = clip;
            }
        }
    }
}
