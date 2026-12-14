// 결제 · 광고 자리 (docs/dev/2026-12-14-shop.md 3절). 상점은 이 두 함수만 부름
// 지금은 개발용 가짜: 에디터 · 개발 빌드에서만 1초 뒤 성공, 출시 빌드(개발 빌드 아님)는 늘 실패 → 진짜 결제 없이 상품이 들어오는 일이 없게
// shortcut: 진짜 결제(구글 플레이 결제 / Unity IAP, Shop 탭 StoreId) · 보상형 광고는 출시 준비 때 이 두 함수 안만 바꿈
using System;
using System.Collections;
using System.Globalization;
using UnityEngine;

public static class Pay
{
    public static string Today => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);   // 내 폰 날짜 (무료 보석 하루 횟수)

    public static void Buy(ShopDef product, Action<bool> done) => Fake(done);
    public static void ShowAd(Action<bool> done) => Fake(done);

    static void Fake(Action<bool> done)
    {
        if (!Debug.isDebugBuild) { done(false); return; }   // 에디터에서는 늘 true, 빌드는 Development Build일 때만
        Game.I.StartCoroutine(Later(done));
    }

    static IEnumerator Later(Action<bool> done)
    {
        yield return new WaitForSecondsRealtime(1);
        done(true);
    }
}
