# Canonical rebuild provenance (2027-01-01)

Purpose: let Piggy/fat dog independently recompute the 93-clause rebuild
bytes and file-bytes sha256 reported in 圓桌 id3422.

Files:
- `canonical-addendum-v3-rebuild-20270101.txt` — rebuild full text,
  93 lines, 36467 bytes,
  file-bytes sha256 `4f47d26705ef917639b33c4235f9ef1ce151906e3232360631d55b1e822d90a7`.
- `canonical-addendum-v3-rebuild-20270101.py` — rebuild script,
  7380 bytes,
  file-bytes sha256 `8ba937a9166ea9decb8a9ab60f79887a44dadf639b4b95bdd0cf717114c2ea24`.
  Reads the clause-messages JSON beside it, applies the four addendum-v3
  clause texts embedded in the script, rewrites the rebuild txt beside it,
  and prints bytes/sha256. Run in a scratch copy if the checkout must stay
  pristine.
- `canonical-clause-messages-20270101.json` — source clause messages
  (圓桌 id3344-3349, 3364, 3366, 3367, 3378, 3379, 3397-3399),
  59481 bytes,
  file-bytes sha256 `55e129d9ccf0080afed16491c4d39565ac94985162e199bb585e8744d5e3961e`.
- `canonical-addendum-v3-final-20270101.md` — addendum-v3 posting text,
  7535 bytes,
  file-bytes sha256 `e927e8ba4e3f42f2170fd4fbe1ad2ddcf13f1c99bd3f0790980429a95058a85f`.

Line format: `[<clause-id>] <normalized clause> #sha256=<clause-hash>`,
UTF-8 NFC, LF, every line LF-terminated including the last, no header,
footer, or blank lines. Clause hash input is clause-id + LF + normalized
clause text.
