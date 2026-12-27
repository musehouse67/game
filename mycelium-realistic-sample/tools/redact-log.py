#!/usr/bin/env python3
"""Redact local absolute paths from a selftest/Unity log before packaging.

Unity's engine preamble prints absolute paths (Mono path, subsystems,
data path) that our own log lines already avoid. Run this on the raw
log to produce the evidence copy:

    python3 tools/redact-log.py raw.log evidence/selftest.log

Replaces /home/<user>/... and C:\\Users\\<user>\\... prefixes with
<redacted>/ keeping the tail (file/dir names) for readability.
"""
import re
import sys

PATTERNS = [
    (re.compile(r"/home/[^/\s'\"]+/"), "<redacted>/"),
    (re.compile(r"/Users/[^/\s'\"]+/"), "<redacted>/"),
    (re.compile(r"[A-Za-z]:\\Users\\[^\\\s'\"]+\\"), r"<redacted>\\"),
]


def redact(text: str) -> str:
    for pat, repl in PATTERNS:
        text = pat.sub(repl, text)
    return text


def main() -> int:
    if len(sys.argv) != 3:
        print(__doc__)
        return 2
    with open(sys.argv[1], encoding="utf-8", errors="replace") as f:
        out = redact(f.read())
    with open(sys.argv[2], "w", encoding="utf-8") as f:
        f.write(out)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
