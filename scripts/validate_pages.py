from html.parser import HTMLParser
from pathlib import Path
from urllib.parse import unquote, urlsplit

ROOT = Path(__file__).resolve().parents[1]
SITE = ROOT / "site"
ENTRY = SITE / "index.html"

class PageParser(HTMLParser):
    def __init__(self):
        super().__init__()
        self.links = []
        self.anchors = set()
    def handle_starttag(self, tag, attrs):
        values = dict(attrs)
        if values.get("id"):
            self.anchors.add(values["id"])
        if tag == "a" and values.get("href"):
            self.links.append((values["href"], "route"))
        for key in ("src", "poster"):
            if values.get(key):
                self.links.append((values[key], "asset"))

def fail(message):
    raise SystemExit(f"Pages validation failed: {message}")

if not ENTRY.is_file():
    fail("site/index.html is missing")

parser = PageParser()
parser.feed(ENTRY.read_text(encoding="utf-8"))
errors = []
for raw, kind in parser.links:
    parsed = urlsplit(raw)
    if parsed.scheme or parsed.netloc or raw.startswith(("mailto:", "tel:", "data:", "javascript:")):
        continue
    path = unquote(parsed.path)
    if path:
        target = (SITE / path.lstrip("/")) if not path.startswith("/") else (SITE / path.lstrip("/"))
        target = target.resolve()
        if SITE.resolve() not in target.parents and target != SITE.resolve():
            errors.append(f"{kind} escapes site root: {raw}")
            continue
        if not target.is_file():
            errors.append(f"missing {kind}: {raw}")
            continue
        if parsed.fragment and target.suffix.lower() == ".html":
            target_parser = PageParser()
            target_parser.feed(target.read_text(encoding="utf-8"))
            if unquote(parsed.fragment) not in target_parser.anchors:
                errors.append(f"missing fragment #{parsed.fragment} in {raw}")
    elif parsed.fragment and unquote(parsed.fragment) not in parser.anchors:
        errors.append(f"missing page fragment: {raw}")

if errors:
    fail("\n".join(errors))
print(f"Validated {len(parser.links)} local routes/assets and {len(parser.anchors)} page anchors.")
