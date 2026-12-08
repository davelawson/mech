#!/usr/bin/env python3
"""Check repository Markdown navigation and context budgets, without third-party packages."""
from __future__ import annotations

import argparse
from collections import Counter
import json
from pathlib import Path
import re
import subprocess
import sys
import unicodedata
from urllib.parse import unquote, urlsplit


def prose(text: str) -> tuple[str, bool]:
    """Ignore fenced code/prompts; GitHub does not treat their headings or links as markup."""
    lines = []
    fence = None
    for line in text.splitlines():
        match = re.match(r"^\s{0,3}(`{3,}|~{3,})", line)
        if match:
            marker = match[1]
            if fence is None:
                fence = marker
            elif marker[0] == fence[0] and len(marker) >= len(fence):
                fence = None
            continue
        if fence is None:
            lines.append(line)
    return "\n".join(lines), fence is None


def slug(title: str) -> str:
    title = re.sub(r"\[([^\]]+)\]\([^)]*\)", r"\1", title)
    title = re.sub(r"<[^>]+>", "", title).strip().lower()
    return "".join(c for c in title if c in "_- " or unicodedata.category(c)[0] in "LN").replace(" ", "-")


def anchors(text: str) -> set[str]:
    result = set(re.findall(r'<a\s+(?:id|name)=["\']([^"\']+)', text))
    occurrences: Counter[str] = Counter()
    for title in re.findall(r"^#{1,6}\s+(.+?)\s*#*\s*$", text, re.MULTILINE):
        base = slug(title)
        number = occurrences[base]
        occurrences[base] += 1
        result.add(base + (f"-{number}" if number else ""))
    return result


def targets(text: str):
    """Inline links/images and reference definitions; destinations may use angle brackets."""
    for match in re.finditer(r"\[[^\]\n]*\]\(\s*(<[^>\n]+>|[^\s)]+)(?:\s+[^)\n]*)?\)", text):
        yield match[1].strip("<>")
    for match in re.finditer(r"^\s{0,3}\[[^\]\n]+\]:\s*(<[^>\n]+>|\S+)", text, re.MULTILINE):
        yield match[1].strip("<>")


def compatibility_targets(text: str, relative: str) -> set[str]:
    """Only the task index's marked legacy catalog may link to compatibility pages."""
    if relative == "docs/README.md":
        text = re.sub(r"<!-- compatibility-index-catalog -->\n[^\n]*", "", text)
    return set(targets(text))


def markdown_files(root: Path) -> list[Path]:
    result = subprocess.run(
        ["git", "-C", str(root), "ls-files", "--cached", "--others", "--exclude-standard", "-z", "--", "*.md"],
        capture_output=True,
    )
    if result.returncode == 0:
        return sorted({root / p.decode() for p in result.stdout.split(b"\0") if p and (root / p.decode()).is_file()})
    return sorted(root.rglob("*.md"))


def check(root: Path) -> tuple[list[str], dict[Path, int]]:
    config_path = root / "docs/tools/context-budgets.json"
    config = json.loads(config_path.read_text()) if config_path.exists() else {"default_words": 2000, "file_limits": {}}
    documents = {path.resolve(): path.read_text() for path in markdown_files(root)}
    parsed = {path: prose(text) for path, text in documents.items()}
    known_anchors = {path: anchors(text) for path, (text, _) in parsed.items()}
    errors = []
    sizes = {}
    compatibility = {root / name for name in config.get("compatibility_indexes", [])}
    active = {"campaign", "combat", "tuning", "models", "ui", "audio"}
    for path, raw in documents.items():
        relative = path.relative_to(root).as_posix()
        text, balanced = parsed[path]
        indirect_targets = compatibility_targets(text, relative)
        if not balanced:
            errors.append(f"{relative}: unclosed code fence")
        if relative == "docs/README.md":
            rows = [re.split(r"(?<!\\)\|", line.strip().strip("|"))
                    for line in text.splitlines() if line.startswith("|")]
            if rows and any(len(row) != len(rows[0]) for row in rows[1:]):
                errors.append(f"{relative}: task index table has inconsistent column counts")
        size = len(raw.split())
        sizes[path] = size
        limit = config["file_limits"].get(relative, config["default_words"])
        if size > limit:
            errors.append(f"{relative}: {size} words exceeds {limit}; split the topic before raising its budget")
        parts = Path(relative).parts
        if len(parts) > 2 and parts[0] == "docs" and parts[1] in active:
            for title in re.findall(r"^#{1,6} (.+)$", text, re.MULTILINE):
                if re.search(r"\((?:confirmed|added)\s", title, re.IGNORECASE):
                    errors.append(f"{relative}: dated addendum heading {title!r}; update the current section in place")
        for target in targets(text):
            url = urlsplit(target)
            if url.scheme or url.netloc:
                continue
            filename = unquote(url.path)
            destination = (path.parent / filename).resolve() if filename else path
            if destination in compatibility and target in indirect_targets:
                errors.append(f"{relative}: links through compatibility index {target}; link directly to its canonical topic")
            # Asset/source hyperlinks are outside this Markdown-context check (and may be omitted by sparse CI).
            if destination.suffix.lower() != ".md":
                if relative == "docs/README.md" and not destination.is_file():
                    errors.append(f"{relative}: missing entry-point file {target}")
                continue
            if destination not in documents:
                errors.append(f"{relative}: missing Markdown target {target}")
            elif url.fragment and unquote(url.fragment) not in known_anchors[destination]:
                errors.append(f"{relative}: missing anchor {target}")
    return sorted(set(errors)), sizes


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2])
    args = parser.parse_args()
    errors, sizes = check(args.root.resolve())
    if errors:
        print("\n".join(errors), file=sys.stderr)
        print(f"Documentation context check failed ({len(errors)} issues).", file=sys.stderr)
        return 1
    print(f"Documentation context check passed: {len(sizes)} Markdown files; links, anchors, fences and word budgets valid.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
