# 게임 리소스 리터칭 v1 (2026-12-13)

ChatGPT로 실제 게임 리소스를 리터칭해 **같은 이름·같은 픽셀 크기**로 교체함. 코드 변경 없음 (Unity도 파일만 바뀜).

| 묶음 | 파일 수 | 입력 시트 → 결과 시트 |
|---|---|---|
| 굽기 화면 UI (`art/ui/baking`) | 28 | `src_retouch_in_baking.png` → `src_retouch_out_baking.png` |
| 아이콘·작은 UI (`art/ui/icons`, `art/ui/common` 5개) | 17 | `…_in_small` → `…_out_small` |
| 붕어빵 틀 (`art/props/mold`) | 21 | `…_in_mold` → `…_out_mold` |
| 붕어빵 몸통·도장 (`art/props/bungeoppang`) | 16 (+ 조합 275장 재합성) | `…_in_bung` → `…_out_bung` |
| 배경 5장 (`art/backgrounds/*`) | 5 (+ `_phone` 5장 재생성) | 원본 배경을 그대로 입력 |

- 자르기: `python3 tools/retouch_sheet.py cut SHEET.json OUT.png` — 부품마다 원본 파일의 내용 영역에 맞춰 넣음.
- 배경: 리터칭본을 원본 구도에 맞춰 정렬(어긋남 최대 약 6px → 0)한 뒤 `make_phone_bg.py` / `make_baking_bg.py`로 폰판 재생성. 굽기 배경 카운터 윗선 266pt 유지.
- 조합: `compose_bungeoppang.py`로 275장과 `art/reference/ref_bungeoppang_all.png` 재합성.
- Unity: `tools/sync_unity_assets.py` 실행 완료 (`--check` ok).
- 제외: 캐릭터(손님·주민·여우 — 디자이너 작업), `fx_steam`, `btn_recipe`, UI 부품 v2(PR #43에서 이미 교체).
- AI 리터칭은 참고용 품질. 디자이너가 다시 그리면 같은 파일 이름으로 덮어쓰면 됨.
