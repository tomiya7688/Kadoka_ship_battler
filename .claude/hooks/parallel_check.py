"""「次」の指示に対して、並列作業の候補を検討したかを確認する Stop フック。

Stop で呼ばれ、直前のユーザーの「次」以降の応答を transcript_path から読む。
Agent を目安の8件以上起動していれば通す。8件未満の場合は、
「並列数を減らした理由」を最終応答に一行書いてあるかを確認し、無ければ一度だけ差し戻す。
stop_hook_active が真なら二重に差し戻さない（無限ループ防止）。
"""
import json
import sys

PARALLEL_TARGET = 8  # 並列作業の目安（CLAUDE.md「並列作業の目安」と同じ値）
REASON_WORDS = ("並列数を減らした理由", "並列にしない理由", "並列を減らした理由")


def turn_after_next(transcript_path):
    """
    処理: transcript を読み、直前の「次」の発言以降のアシスタント発話を返す。
    引数: transcript_path（str）。読めない場合は None。
    戻り値: (Agent 起動数, 最終応答の本文) のタプル。「次」が無ければ None。
    """
    if not transcript_path:
        return None
    try:
        lines = open(transcript_path, encoding="utf-8").read().splitlines()
    except OSError:
        return None
    start = None
    agents = 0
    texts = []
    for line in lines:
        try:
            obj = json.loads(line)
        except json.JSONDecodeError:
            continue
        msg = obj.get("message") or {}
        content = msg.get("content")
        if obj.get("type") == "user" and isinstance(content, str):
            if content.strip().startswith("次"):
                start = len(texts)
                agents = 0
                texts = []
            continue
        if obj.get("type") == "assistant" and isinstance(content, list):
            for block in content:
                if not isinstance(block, dict):
                    continue
                if block.get("type") == "tool_use" and block.get("name") in ("Agent", "Workflow"):
                    agents += 1
                if block.get("type") == "text":
                    texts.append(block.get("text", ""))
    if start is None:
        return None
    return agents, "\n".join(texts[start:])


def main():
    """
    処理: 標準入力のフック情報を読み、「次」のターンで並列の検討が無ければ差し戻す。
    引数: なし（標準入力の JSON）。
    戻り値: なし。差し戻す場合は終了コード 2 と理由を標準エラーに出す。
    """
    data = json.load(sys.stdin)
    if data.get("stop_hook_active"):
        return
    result = turn_after_next(data.get("transcript_path"))
    if result is None:
        return
    agents, text = result
    if agents >= PARALLEL_TARGET or any(w in text for w in REASON_WORDS):
        return
    print(
        "「次」の指示です。並列作業の候補（触るファイルが重ならない作業、目安8件）を確認し、"
        "Agent を8件起動するか、8件未満の理由を一行（「並列数を減らした理由: ...」）書いてから終えてください。",
        file=sys.stderr,
    )
    sys.exit(2)


if __name__ == "__main__":
    main()
