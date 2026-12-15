# 광고 보상: 손님 ×2 → 자동 뒤집기 (2026-12-15)

기획서: claude.ai 프로젝트 `기획서/08-광고-기획서.md` v0.3 · 시트 BaseConfig `Sub:Ads`

같이 하는 일: **배너 가로 꽉 채우기** (4절).

기획자 결정: 광고 보상의 '손님 ×2'를 **자동 뒤집기**로 바꾼다. 가격 +50% · 30분 · 하루 5번 · 최대 60분 · 지역 유지는 그대로.

## 0. 시트 → Config

- `Sub:Ads` 4번 줄 `boostCustomerMul` 2 → **`boostFlipDelay` 0.4** (초) → `Config.BoostFlipDelay` (기본 0.4, 0 이상)
- `BoostCustomerMul` · `Progress.BoostSpeed` 와 그 읽기 · 검사 · 테스트는 삭제

## 1. 손님 ×2 빼기

- `DaySale` 252줄 손님 간격의 `/ P.BoostSpeed` 삭제
- `Town` 315줄 줄 받는 간격의 `/ (P?.BoostSpeed ?? 1)` 삭제 (쟁반 판매도 원래 속도)
- `AdsTests` 130줄 등 `BoostSpeed`를 보는 테스트 정리

## 2. 자동 뒤집기 (`Day`)

- 조건: `P.Boosted && Tutor == null` (첫 튜토리얼 날은 안 함)
- `Advance`: 칸이 `cookA`에서 `P >= 1`이 된 순간(지금 `done.Add(i)` 자리) 그 칸의 자동 뒤집기 타이머를 `Config.BoostFlipDelay`로 맞춤 (칸마다, 예: `MoldSlot.FlipIn`)
- 매 `Advance`에서 타이머를 줄이고 0 이하가 되면, 그때도 `cookA && P >= 1 && P.Boosted`이면 `St = "cookB"; P = 0` (손으로 뒤집는 `Tap`의 Flipped와 같음) → 이번 프레임에 자동으로 뒤집힌 칸 번호를 따로 알려 줌 (예: `Day.AutoFlipped` 목록, `BakeScreen.Tick`에서 읽고 비움)
- **앞쪽 3칸이 아니어도, 장갑을 안 들어도** 뒤집힘 (틀 아무 칸)
- 이미 `cookA`로 다 익어 기다리던 칸이 있는데 광고 보상이 켜지면(예: 굽기 화면에서 팝업은 못 열지만 시간 경계) 다음 `Advance`에서 바로 타이머 시작
- 광고 보상이 영업 중에 끝나면 그 뒤로는 손으로 뒤집기 (타이머가 남아 있어도 안 뒤집음)
- `cookB`가 다 익은 붕어빵 꺼내기는 그대로 끌어서 직접
- 장갑 맥박(`HandlePulse`, 다 익은 `cookA` 칸에 장갑 깜빡)은 광고 보상 중엔 끔

## 3. 화면

- 자동으로 뒤집힌 칸: 손으로 뒤집을 때와 같음 (`flip` 소리 + `Tween.Keys(slot, 0.26f, 1 → (1, 0.1) → 1)` + `DrawSlot`) + 그 칸 위에 `fx_sparkle` 작게 0.4초 (자동인 걸 알게)
- 광고 보상 팝업 (`BoostPopup` 32줄): 왼쪽 보상 `ui/ad/boost_customers` · '손님 ×2' → **`ui/ad/boost_autoflip` · '자동 뒤집기'** (숫자 없음, 이름 18pt 진갈색). 오른쪽 '가격 +50%'는 그대로
- 메인 광고 보상 버튼 (`MainScreen` 71 · 161줄): 꺼져 있으면 아래 글자 **없음** (지도 · 상점처럼), 켜져 있으면 남은 시간. `"×2"` 글자 삭제
- 굽기 화면 남은 시간 칸 (`BakeScreen` 127줄) 아이콘 `ui/icons/icon_ad` → `ui/ad/boost_autoflip`
- **`ui/ad/boost_autoflip` 그림 있음** (12-15 기획자가 고름: 붕어빵 + 도는 화살표 둘, 368 × 457 세로로 긺, 이미 `Resources/art/ui/ad/`에 들어감). 칸에 넣을 때 비율 유지(긴 쪽 맞춤)
- **메인 광고 보상 버튼 아이콘도** `ui/icons/icon_ad` → `ui/ad/boost_autoflip` (`MainScreen` 71줄, 기획자: '광고 버튼 아이콘'). 팝업의 [광고 보기] 버튼 · 상점 무료 보석의 `icon_ad`는 그대로 (광고를 본다는 뜻)

## 4. 배너 가로 꽉 채우기

기획자: 배너는 화면 가로 전체를 덮어야 함 (지금 가짜는 가운데 320 × 50이라 양옆이 비어 보임). 실제 AdMob도 가로 꽉 채운 '앵커 적응형 배너'를 권장

- `Pay.FakeBanner`: `Ui.Node(Game.I.Stage, 0, 0, 390, 50, "banner")` (x 35 → 0, 폭 320 → 390). 줄무늬는 끝까지 (`i < 15`), '배너 광고' 글자 칸 폭 390. 39줄 주석도 '가로 꽉 채움'으로
- 높이는 그대로 50 (적응형 배너의 최소). `BannerH`도 그대로
- 진짜 SDK(출시 준비 때, 지금 안 함): `AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(MobileAds.Utils.GetDeviceSafeWidth())` + `AdPosition.Top`. 높이는 기기마다 50~90 → `BannerH` = 실제 높이 ÷ 무대 배율 (`2026-12-15-ads.md` 6절)
- 한 번만 확인: `BannerH`를 잠깐 90으로 두고 메인 위 UI(빠른 버튼 · ×2)가 노점 · 쟁반 · 주민과 안 겹치는지 본 뒤 50으로 되돌림. 겹치면 어디가 겹치는지 알려 주기

## 5. 확인

- 메인 광고 보상 버튼이 자동 뒤집기 아이콘 → 팝업 왼쪽 '자동 뒤집기'(같은 아이콘), 오른쪽 '가격 +50%'
- 광고를 본 뒤 굽기: 칸을 닫고 기다리면 한 면이 익어 '띵' → 0.4초 뒤 앞쪽이 아닌 칸도 알아서 뒤집힘 (소리 · 납작 · 반짝). 다 구우면 꺼내기는 끌어서 직접
- 손님 오는 간격 · 메인 줄은 광고 보상과 상관없이 같음
- 광고 보상이 없거나 끝나면 예전처럼 장갑으로 뒤집기
- 첫 튜토리얼 날은 자동으로 안 뒤집힘
- 메인 광고 보상 버튼 아래에 '×2' 글자가 없고, 켜졌을 때만 남은 시간
- 튜토리얼이 끝난 뒤 메인 맨 위 가짜 배너가 화면 가로 끝까지 (양옆 빈 곳 없음), 위 UI는 전처럼 50 내려감
