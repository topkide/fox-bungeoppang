"""프로토타입(index.html)이 쓰는 그림 · 소리만 유니티 Resources 폴더로 복사한다.

사용: python tools/sync_unity_assets.py          # 복사
      python tools/sync_unity_assets.py --check  # 빠진 파일만 확인 (하나라도 빠지면 종료 코드 1)

경로는 프로토타입 A('…')의 '…'과 같다 → 유니티에서 Resources.Load("art/…").
디자이너 원본(idle_designer), 합성본(combos), 참고 그림(reference), 원본(source)은 복사하지 않는다.
"""
import re
import shutil
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
HTML = ROOT / "index.html"
DEST = ROOT / "unity" / "Assets" / "Resources"
SKIP = ("/idle_designer/", "/combos/", "reference/", "source/")


def wanted():
    """index.html에서 (정적 경로, 앞부분만 정해진 경로, 효과음 키)를 뽑는다."""
    src = HTML.read_text(encoding="utf-8")
    statics, prefixes = set(), set()
    for m in re.finditer(r"['`]((?:ui|props|characters|backgrounds)/[^'`$]*)['`](\s*\+)?", src):
        (prefixes if m.group(2) else statics).add(m.group(1))
    statics |= set(re.findall(r"url\(art/([^)]+)\.png\)", src))
    sfx = re.search(r"const SFX_VOL = \{([^}]*)\}", src).group(1)
    keys = re.findall(r"(\w+):", sfx)
    return statics, prefixes, keys


def art_files(statics, prefixes):
    for f in sorted((ROOT / "art").rglob("*.png")):
        rel = f.relative_to(ROOT / "art").with_suffix("").as_posix()
        if any(s in "/" + rel + "/" or rel.startswith(s) for s in SKIP):
            continue
        if rel in statics or any(rel.startswith(p) for p in prefixes):
            yield f, rel


def audio_files(keys):
    for k in keys:
        yield ROOT / "audio" / "sfx" / f"sfx_{k}.mp3"
    yield ROOT / "audio" / "bgm" / "bgm_region01_alley.wav"   # 유니티에는 압축 안 된 원본 (docs/dev/2026-12-12-bgm-region01-alley.md)


def check(statics, prefixes, keys):
    have = {p.relative_to(DEST / "art").with_suffix("").as_posix() for p in (DEST / "art").rglob("*.png")} if (DEST / "art").exists() else set()
    missing = [s for s in sorted(statics) if s not in have]
    missing += [p + "*" for p in sorted(prefixes) if not any(h.startswith(p) for h in have)]
    missing += [str(a.relative_to(ROOT)) for a in audio_files(keys) if not (DEST / a.relative_to(ROOT)).exists()]
    for m in missing:
        print("missing:", m)
    if missing:
        return 1
    print(f"ok {len(have)} art files, {len(keys) + 1} audio files")
    return 0


def main():
    statics, prefixes, keys = wanted()
    if "--check" not in sys.argv:
        n = 0
        for f, rel in art_files(statics, prefixes):
            out = DEST / "art" / (rel + ".png")
            out.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(f, out)
            n += 1
        for a in audio_files(keys):
            out = DEST / a.relative_to(ROOT)
            out.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(a, out)   # 원본이 없으면 여기서 멈춤: 프로토타입이 쓰는 소리가 저장소에 없다는 뜻
        print(f"copied {n} art files")
    sys.exit(check(statics, prefixes, keys))


if __name__ == "__main__":
    main()
