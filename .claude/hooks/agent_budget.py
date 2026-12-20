"""サブエージェント（Agent ツール）の呼び出し回数を、モデル別の上限で強制するフック。

PreToolUse(Agent) で呼ばれ、モデル未指定・fork・上限超過の呼び出しを拒否する。
上限は CLAUDE.md「サブエージェントのモデル配分」の目安（haiku 70 / sonnet 25 / opus 5）に合わせる。
集計は transcript_path（このセッションの記録）から数える。
"""
import json
import sys

# 1セッションあたりの上限（CLAUDE.md の目安と同じ値）
LIMITS = {"haiku": 70, "sonnet": 25, "opus": 5}


def count_past_calls(transcript_path):
    """
    処理: セッションの transcript を読み、これまでの Agent 呼び出しをモデル別に数える。
    引数: transcript_path（str）。読めない場合は空の集計を返す。
    戻り値: dict（モデル名 → 回数）。
    """
    counts = {k: 0 for k in LIMITS}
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
    if model not in LIMITS:
        deny("Agent 呼び出しには model（haiku / sonnet / opus）の明示が必要。モデル配分は CLAUDE.md「サブエージェントのモデル配分」。")
    counts = count_past_calls(data.get("transcript_path"))
    if counts[model] >= LIMITS[model]:
        deny(f"{model} の呼び出しが上限（{LIMITS[model]} 回/セッション）に達した。"
             "直接の1〜2回の操作で済むならサブエージェントを使わず自分で行う。")


if __name__ == "__main__":
    main()
