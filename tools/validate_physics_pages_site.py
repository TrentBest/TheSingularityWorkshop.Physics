#!/usr/bin/env python3
"""Validate local HTML references before a Physics Pages artifact is uploaded."""
from __future__ import annotations

import sys
from html.parser import HTMLParser
from pathlib import Path
from urllib.parse import unquote, urlsplit


class PageReferences(HTMLParser):
    def __init__(self) -> None:
        super().__init__(convert_charrefs=True)
        self.references: list[str] = []
        self.identifiers: set[str] = set()

    def handle_starttag(self, tag: str, attrs: list[tuple[str, str | None]]) -> None:
        self._collect(attrs)

    def handle_startendtag(self, tag: str, attrs: list[tuple[str, str | None]]) -> None:
        self._collect(attrs)

    def _collect(self, attrs: list[tuple[str, str | None]]) -> None:
        values = dict(attrs)
        identifier = values.get("id")
        if identifier:
            self.identifiers.add(identifier)
        for attribute in ("href", "src", "poster"):
            value = values.get(attribute)
            if value:
                self.references.append(value.strip())


def main() -> int:
    root = Path(sys.argv[1] if len(sys.argv) > 1 else "site").resolve()
    if not root.is_dir():
        print(f"Pages root does not exist: {root}", file=sys.stderr)
        return 2

    pages = sorted(root.rglob("*.html"))
    if not pages:
        print(f"No HTML entry points found under {root}", file=sys.stderr)
        return 2

    parsed: dict[Path, PageReferences] = {}
    for page in pages:
        parser = PageReferences()
        parser.feed(page.read_text(encoding="utf-8"))
        parser.close()
        parsed[page.resolve()] = parser

    failures: list[str] = []
    for page, parser in parsed.items():
        for reference in parser.references:
            parts = urlsplit(reference)
            if parts.scheme or parts.netloc:
                continue
            if reference.startswith("//") or reference.startswith("data:"):
                continue

            # Project Pages is hosted below a repository path; root-relative URLs
            # escape that prefix and are therefore not portable.
            if parts.path.startswith("/"):
                failures.append(f"{page.relative_to(root)}: root-relative URL is not Pages-safe: {reference}")
                continue

            target = (page.parent / unquote(parts.path)).resolve() if parts.path else page
            try:
                target.relative_to(root)
            except ValueError:
                failures.append(f"{page.relative_to(root)}: reference escapes Pages artifact: {reference}")
                continue

            if target.is_dir():
                target = target / "index.html"
            if not target.is_file():
                failures.append(f"{page.relative_to(root)}: missing local target: {reference}")
                continue

            fragment = unquote(parts.fragment)
            if fragment and not fragment.startswith("/") and target.suffix.lower() == ".html":
                target_parser = parsed.get(target)
                if target_parser is None:
                    target_parser = PageReferences()
                    target_parser.feed(target.read_text(encoding="utf-8"))
                    target_parser.close()
                    parsed[target] = target_parser
                if fragment not in target_parser.identifiers:
                    failures.append(f"{page.relative_to(root)}: missing anchor #{fragment} in {target.relative_to(root)} (from {reference})")

    if failures:
        print("Physics Pages local-reference validation failed:", file=sys.stderr)
        for failure in failures:
            print(f"  - {failure}", file=sys.stderr)
        return 1

    print(f"PASS: {len(pages)} HTML page(s); every local href/src/poster target resolves inside the Pages artifact.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
