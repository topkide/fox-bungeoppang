# 시장 강화 더 깊게 (2026-12-16)

기획서: claude.ai 프로젝트 `기획서/12-플레이-피드백-반영-기획서.md` 4절

플레이 피드백: 돈 쓸 곳이 없음. 기획자 결정: 첫 지역(골목)은 그대로, 지역이 넘어갈수록 강화를 더 깊게.

## 1. 바뀐 것 (이 PR의 CSV에 들어 있음, 코드 변경 없음)

- `data/numbers/Upgrade.csv` `Sub:Market`에 **U35 ~ U47 13줄** 추가: 시장 붕어빵 7가지가 가격 강화 3단계(+30%)까지
  - 2단계: 가게 Lv6 ~ 11, 3단계: Lv11 (지역 미션을 다 받은 뒤)
  - 비용 = 앞 단계 × 1.6. 시장 강화 합계 33,500 → 78,300원
- 가격 단계는 지금도 '산 가격 강화 수'로 셈(`Progress.PriceLevel`) → 게임 코드는 그대로
- 다음 강화 바는 표 순서라 기본 강화(U14 ~ U34)를 다 산 뒤 차례로 뜸. 강화 팝업에서는 레벨이 되면 언제든

## 2. 테스트 고칠 것

- `unity-tests/CoreTests/fixtures/numbers/Upgrade.csv`를 이 CSV로 바꾸면 시장 강화 수가 21 → 34로 바뀌어 4개가 실패함 (값 비교만): `AllFixtures_NoErrors_ApplyKeepsCurrentValues` · `ColumnOrderChanged_ReadsTheSame` · `Map_ReadsOrderAndReadiness` · `Market_ReadsWithoutErrors` → 기대값을 34로
- fixture `BaseConfig.csv`에도 `Sub:Tip`(요청서 `2026-12-16-tip.md`)을 넣을지는 팁 테스트를 쓰면서 정함

## 3. 확인

- 시장 강화 팝업에 붕어빵마다 가격 강화가 3줄까지 보이고, 레벨이 모자란 줄은 자물쇠 + Lv
- 시장 지도 '지난 지역' 줄의 강화 수가 34 기준
