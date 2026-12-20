import argparse
import json
import os
import subprocess
import sys
from typing import NoReturn


def fail(message: str) -> NoReturn:
    print(f"::error::{message}", file=sys.stderr)
    sys.exit(1)


def capture(*command: str) -> str:
    result = subprocess.run(command, text=True, capture_output=True, check=False)
    if result.returncode != 0:
        fail(result.stderr.strip() or f"{' '.join(command)} 失败")
    return result.stdout.strip()


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--workflow", required=True)
    args = parser.parse_args()

    runs = json.loads(capture(
        "gh", "run", "list", "--workflow", args.workflow,
        "--status", "success", "--limit", "1", "--json", "databaseId",
    ) or "[]")
    if not runs:
        fail(f"没有成功的 {args.workflow} 运行")

    with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as stream:
        stream.write(f"run={runs[0]['databaseId']}\n")


if __name__ == "__main__":
    main()
