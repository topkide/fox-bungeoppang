# 개발 인계 (2026-12-13 저녁): 유니티 플레이 피드백

기획자(땃쥐)가 유니티 빌드를 해 보고 준 피드백 묶음. 순서는 상관없지만 아래 순서를 권장 (작은 것부터).

| 순서 | 할 일 | 요청서 | 새 파일 |
|---|---|---|---|
| 1 | 영수증 멘트 2줄 빼기 | `2026-12-13-receipt-trim.md` | 없음 |
| 2 | 메인 윗부분 · 빠른 버튼 · 다음 강화 바를 배치도대로 (코인 · 보석을 칸 앞으로) | `2026-12-13-hub-topbar-align.md` | 없음 |
| 3 | 고른 재료 표시 (주황 테두리 · 들림 · 둥실 + 틀 가운데 '든 것' 배지) | `2026-12-13-pick-clear.md` | `ui/gen/sel_frame.png` |
| 4 | 강화 팝업 목록 틀 + 강화하기 연출 · 효과음 | `2026-12-13-upgrade-feel.md` | `ui/gen/well` · `well_shade` · `fx_ring` · `fx_sparkle` · `fx_rays`, `audio/sfx/sfx_upgrade` · `sfx_unlock` |
| 5 | 메인 광장 분수대 · 벤치 (강화 5 · 10 · 15개마다 하나씩 생김) + 앉아서 먹는 주민 | `2026-12-13-town-plaza.md` | `props/town/prop_fountain` · `prop_bench` · `prop_bench_lamp`, `characters/residents/char_res_*_sit_{eat,happy}` 6장 |

- 새 그림 · 소리는 `unity/Assets/Resources/` 아래에 이미 넣어 둠 (`.meta`는 유니티가 만듦 → 함께 커밋)
- `ui/gen/` 그림은 `tools/gen_unity_ui.py`로 다시 만들 수 있음 (`borders.json`에 `well` · `sel_frame` 추가)
- 배치 기준은 배치도 캔버스: `UpgradeWell` · `UpgradeFx` · `BakeTray` · `Result` · `Hub` · `TownPlaza` 보드

## 다 하면

- [ ] 각 요청서의 확인 항목 체크
- [ ] 코어 테스트 통과
- [ ] 메인 화면(광장 포함) · 강화 팝업(강화하기 누르는 순간) · 굽기 화면(재료 고른 상태) · 영수증 스크린샷을 기획자에게 공유

## Claude Code에 붙여 넣을 요청

```
fox-bungeoppang 저장소를 pull 받고 docs/dev/2026-12-13-feedback-handoff.md의 1~5번 요청서대로 유니티에 반영해줘.
각 요청서의 확인 항목을 체크하고, 코어 테스트를 돌리고, 메인 화면(광장 포함) · 강화 팝업 · 재료 고른 굽기 화면 · 영수증 스크린샷을 보여줘.
```
