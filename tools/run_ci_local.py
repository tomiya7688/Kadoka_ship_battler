"""push の前に、CI と同じ検査をローカルで順に実行する。

.github/workflows の run: ステップを読み、そのまま bash で実行する。
uses: のステップ（Unity の PlayMode など、ローカルで動かせないもの）は実行せず、skipped と表示する。
手順を二重に持たないため、CI の定義を変えると、ローカルの実行も同じ内容になる。
使い方: python3 tools/run_ci_local.py
"""
import subprocess
import sys
from pathlib import Path

import yaml

ROOT = Path(__file__).resolve().parent.parent
WORKFLOWS = [".github/workflows/ci.yml", ".github/workflows/unity-ci.yml"]


# {"責務":{"main":"workflow の run ステップを順に実行し、結果を一覧にする"},
#  "処理":["workflow を読む","uses のステップを skipped にする","run を bash で実行する","失敗があれば終了コード1"],
#  "引数":[],"戻り値":[],"副作用":{"stdout":"ステップごとの結果","process":"dotnet・python3 を実行する"}}
def main():
    failures = []
    for rel in WORKFLOWS:
        data = yaml.safe_load((ROOT / rel).read_text(encoding="utf-8"))
        for job_name, job in data["jobs"].items():
            for step in job.get("steps", []):
                name = step.get("name", step.get("uses", "(無名)"))
                if "run" not in step:
                    print(f"[skipped] {rel} / {job_name} / {name}（uses: はローカルで実行しない）")
                    continue
                result = subprocess.run(["bash", "-e", "-c", step["run"]], cwd=ROOT)
                status = "pass" if result.returncode == 0 else "FAIL"
                print(f"[{status}] {rel} / {job_name} / {name}")
                if result.returncode != 0:
                    failures.append(name)
    if failures:
        print(f"失敗: {len(failures)} 件 — " + " / ".join(failures))
        return 1
    print("OK: ローカルの CI 相当の検査は全て通過しました。")
    return 0


if __name__ == "__main__":
    sys.exit(main())
