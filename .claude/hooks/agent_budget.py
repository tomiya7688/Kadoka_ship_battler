"""サブエージェント（Agent ツール）の呼び出し割合を、モデル別の上限で強制するフック。

PreToolUse(Agent) で呼ばれ、モデル未指定・fork・割合の上限超過の呼び出しを拒否する。
割合の上限は CLAUDE.md「サブエージェントのモデル配分」に合わせる:
  sonnet ≤ 25%、opus ≤ 5%、haiku ≥ 70%（sonnet と opus が合計 30% 以下なら haiku は自動的に 70% 以上）。
この呼び出しを加えた後の割合で判定する。集計は transcript_path（このセッションの記録）から数える。
"""
import json
import sys

# モデル別の割合の上限（全 Agent 呼び出しに占める割合、0〜1）。haiku は下限のため上限は設けない
MAX_SHARE = {"sonnet": 0.25, "opus": 0.05}
MODELS = ("haiku", "sonnet", "opus")


def count_past_calls(transcript_path):
    """
    処理: セッションの transcript を読み、これまでの Agent 呼び出しをモデル別に数える。
    引数: transcript_path（str）。読めない場合は空の集計を返す。
    戻り値: dict（モデル名 → 回数）。
    """
    counts = {k: 0 for k in MODELS}
    if not transcript_path:
        return counts
    try:
        with open(transcript_path, encoding="utf-8") as f:
            for line in f:
                try:
                    obj = json.loads(line)
                except ValueError:
                    continue
                content = (obj.get("message") or {}).get("content")
                if not isinstance(content, list):
                    continue
                for block in content:
                    if isinstance(block, dict) and block.get("type") == "tool_use" and block.get("name") == "Agent":
                        model = str((block.get("input") or {}).get("model") or "").lower()
                        if model in counts:
                            counts[model] += 1
    except OSError:
        pass
    return counts


def deny(reason):
    """
    処理: 拒否の理由を Claude に返し、ツール呼び出しを止める。
    引数: reason（str）。
    戻り値: なし（標準出力に JSON を書き、終了コード 0 で返す）。
    """
    print(json.dumps({"hookSpecificOutput": {"hookEventName": "PreToolUse",
                                             "permissionDecision": "deny",
                                             "permissionDecisionReason": reason}}, ensure_ascii=False))
    sys.exit(0)


def main():
    """
    処理: 標準入力のフック情報を読み、Agent 呼び出しの可否を決める。
    引数: なし（標準入力の JSON）。
    戻り値: なし。拒否時は deny で終了する。
    """
    data = json.load(sys.stdin)
    if data.get("tool_name") != "Agent":
        return
    tool_input = data.get("tool_input") or {}
    if tool_input.get("subagent_type") == "fork":
        deny("fork はモデルを指定できず、上限の対象外になるため使わない。model を haiku/sonnet/opus のどれかで指定する。")
    model = str(tool_input.get("model") or "").lower()
    if model not in MODELS:
        deny("Agent 呼び出しには model（haiku / sonnet / opus）の明示が必要。モデル配分は CLAUDE.md「サブエージェントのモデル配分」。")
    if model in MAX_SHARE:
        counts = count_past_calls(data.get("transcript_path"))
        total = sum(counts.values()) + 1
        share = (counts[model] + 1) / total
        if share > MAX_SHARE[model]:
            deny(f"{model} の割合が上限 {MAX_SHARE[model]:.0%} を超える（この呼び出し後 {share:.0%}）。"
                 "haiku で足りるか、直接の1〜2回の操作で済むなら自分で行う。")


if __name__ == "__main__":
    main()
