"""裁剪 Fluent 图标字体：只保留源码里引用到的字形。

CI 的 meta 任务会在发布前自动执行本脚本并把结果交给构建任务：仓库内保留全量字体，
产物里只带子集。本地一般无需手动运行，只有离线验证或想压缩本地产物时才用。

用法（首次需安装 fontTools）：
    python -m pip install fonttools
    python .github/scripts/subset_icon_font.py                  # 就地裁剪仓库内字体
    python .github/scripts/subset_icon_font.py --source <完整字体.ttf>
    python .github/scripts/subset_icon_font.py --output <输出路径>
    python .github/scripts/subset_icon_font.py --check          # 只校验，不改文件

在 GitHub Actions 中会跳过临时备份，并把裁剪统计写入 $GITHUB_STEP_SUMMARY。
新增或更换图标后必须重新裁剪，否则缺失的字形会回退成方块。
完整字体下载地址：
https://raw.githubusercontent.com/microsoft/fluentui-system-icons/main/fonts/FluentSystemIcons-Regular.ttf
"""

import argparse
import os
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path
from typing import NoReturn

ROOT = Path(__file__).resolve().parents[2]
APP = ROOT / "LightBoard"
FONT = APP / "FluentSystemIcons-Regular.ttf"
XAML_GLYPH = re.compile(r"&#x([0-9A-Fa-f]{4,6});")
CS_GLYPH = re.compile(r"\\u([0-9A-Fa-f]{4})|\\U([0-9A-Fa-f]{8})")
PUA_START = 0xE000
# 构建产物里的副本与测试结果不算源码引用
SKIP_DIRS = {"bin", "obj", "TestResults", ".git"}
IN_CI = os.environ.get("GITHUB_ACTIONS") == "true"


def fail(message: str) -> NoReturn:
    print(f"::error::{message}", file=sys.stderr)
    sys.exit(1)


def display(path: Path) -> str:
    try:
        return path.resolve().relative_to(ROOT).as_posix()
    except ValueError:
        return str(path)


def iter_sources(pattern: str):
    for path in APP.rglob(pattern):
        if not SKIP_DIRS.intersection(path.relative_to(APP).parts):
            yield path


def collect_codepoints() -> list[int]:
    """扫描 XAML 的 &#x....; 与 C# 的 \\uXXXX，收集私有区码点。"""
    codes: set[int] = set()
    for path in iter_sources("*.xaml"):
        text = path.read_text(encoding="utf-8-sig")
        codes.update(int(match, 16) for match in XAML_GLYPH.findall(text))
    for path in iter_sources("*.cs"):
        text = path.read_text(encoding="utf-8-sig")
        for match in CS_GLYPH.finditer(text):
            codes.add(int(match.group(1) or match.group(2), 16))
    return sorted(code for code in codes if code >= PUA_START)


def import_font_tools():
    try:
        from fontTools.ttLib import TTFont
    except ImportError:
        fail("缺少 fontTools，请先运行：python -m pip install fonttools")
    return TTFont


def read_cmap(path: Path) -> dict[int, str]:
    TTFont = import_font_tools()
    font = TTFont(str(path), lazy=True)
    try:
        return dict(font.getBestCmap())
    finally:
        font.close()


def report_missing(path: Path, codes: list[int]) -> list[int]:
    cmap = read_cmap(path)
    return [code for code in codes if code not in cmap]


def glyph_count(path: Path) -> int:
    TTFont = import_font_tools()
    font = TTFont(str(path), lazy=True)
    try:
        return font["maxp"].numGlyphs
    finally:
        font.close()


def check(font_path: Path, codes: list[int]) -> None:
    if not font_path.is_file():
        fail(f"找不到字体：{font_path}")
    missing = report_missing(font_path, codes)
    if missing:
        listing = ", ".join(f"U+{code:04X}" for code in missing)
        fail(f"{display(font_path)} 缺少 {len(missing)} 个源码引用的码点：{listing}；请用 --source 指向完整字体重新裁剪")
    print(f"检查通过：{display(font_path)} 覆盖源码引用的全部 {len(codes)} 个码点")


def subset(source: Path, output: Path, codes: list[int]) -> tuple[int, int]:
    if not source.is_file():
        fail(f"找不到源字体：{source}")
    missing = report_missing(source, codes)
    if missing:
        listing = ", ".join(f"U+{code:04X}" for code in missing)
        fail(f"源字体缺少 {len(missing)} 个码点：{listing}；请重新下载完整字体")
    if source.resolve() == output.resolve() and glyph_count(source) < len(codes) * 10:
        print("提示：源字体字形数与需求接近，可能已被裁剪过；新增图标请用完整字体作为 --source")

    tmp = Path(tempfile.gettempdir()) / "FluentSystemIcons-Regular.subset.ttf"
    command = [
        sys.executable,
        "-m",
        "fontTools.subset",
        str(source),
        "--unicodes=" + ",".join(f"U+{code:04X}" for code in codes),
        "--name-IDs=*",
        "--name-languages=*",
        "--recommended-glyphs",
        f"--output-file={tmp}",
    ]
    result = subprocess.run(command, capture_output=True, text=True)
    if result.returncode != 0:
        fail(f"fontTools.subset 执行失败：{result.stderr.strip()}")

    leftover = report_missing(tmp, codes)
    if leftover:
        listing = ", ".join(f"U+{code:04X}" for code in leftover)
        fail(f"裁剪结果仍缺少码点：{listing}")

    before = output.stat().st_size if output.is_file() else 0
    # CI 里工作区是一次性的，不必留备份；本地覆盖前留一份，方便回滚
    if not IN_CI and output.is_file():
        backup = Path(tempfile.gettempdir()) / "FluentSystemIcons-Regular.prev.ttf"
        shutil.copy2(output, backup)
        print(f"已备份原字体到 {backup}")
    output.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(tmp, output)
    after = output.stat().st_size
    print(f"码点 {len(codes)} 个；{display(output)} {before:,} -> {after:,} 字节")
    return before, after


def write_summary(source: Path, output: Path, count: int, before: int, after: int) -> None:
    target = os.environ.get("GITHUB_STEP_SUMMARY")
    if not target:
        return
    saved = max(before - after, 0)
    percent = f"{saved / before:.1%}" if before else "-"
    lines = [
        "### 图标字体裁剪",
        "",
        "| 项目 | 数值 |",
        "| --- | --- |",
        f"| 源码引用码点 | {count} |",
        f"| 源字体 | `{source.name}` |",
        f"| 输出 | `{display(output)}` |",
        f"| 大小 | {before:,} → {after:,} 字节 |",
        f"| 节省 | {saved:,} 字节（{percent}） |",
        "",
    ]
    with open(target, "a", encoding="utf-8") as stream:
        stream.write("\n".join(lines) + "\n")


def main() -> None:
    parser = argparse.ArgumentParser(description="裁剪 Fluent 图标字体")
    parser.add_argument("--source", type=Path, help="完整字体路径，默认使用目标字体自身")
    parser.add_argument("--output", type=Path, help="裁剪结果路径，默认覆盖仓库内字体")
    parser.add_argument("--check", action="store_true", help="只校验目标字体是否覆盖源码码点")
    args = parser.parse_args()

    codes = collect_codepoints()
    if not codes:
        fail("没有在源码里找到图标码点")

    output = args.output or FONT
    if args.check:
        check(output, codes)
        return

    source = args.source or output
    before, after = subset(source, output, codes)
    check(output, codes)
    write_summary(source, output, len(codes), before, after)


if __name__ == "__main__":
    main()
