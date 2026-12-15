// 결제 · 광고 자리 (docs/dev/2026-12-14-shop.md 3절). 상점은 이 두 함수만 부름
// 지금은 개발용 가짜: 에디터 · 개발 빌드에서만 1초 뒤 성공, 출시 빌드(개발 빌드 아님)는 늘 실패 → 진짜 결제 없이 상품이 들어오는 일이 없게
// shortcut: 진짜 결제(구글 플레이 결제 / Unity IAP, Shop 탭 StoreId) · 광고(AdMob 보상형 · 전면 · 배너, docs/dev/2026-12-15-ads.md 6절)는 출시 준비 때 이 함수들 안만 바꿈
using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]   // 배너 칸은 Play가 끝나면 파괴됨 → null로 봄
public static class Pay
{
    public static string Today => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);   // 내 폰 날짜 (무료 보석 하루 횟수)

    public static void Buy(ShopDef product, Action<bool> done) => Fake(done);
    public static void ShowAd(Action<bool> done) => Fake(done);

    // 전면 광고: 가짜는 화면 전체를 어두운 판으로 덮고 오른쪽 위 닫기 → done(true). 출시 빌드는 바로 done(false). 그동안 배경음악은 작게
    public static void ShowInterstitial(Action<bool> done)
    {
        if (!Debug.isDebugBuild) { done(false); return; }
        var root = Ui.Node(Game.I.Stage, 0, 0, 390, 844, "interstitial");
        root.gameObject.AddComponent<Image>().color = Ui.Hex("#1c1824");   // 뒤를 못 누름
        Ui.Txt(root, "전면 광고 (가짜)", 0, 411, 390, 22, TextAnchor.MiddleCenter, Ui.Cream);
        Sound.Duck(true);
        bool closed = false;
        var x = Ui.Btn(root, 340, 14, 36, 36, () =>
        {
            if (closed) return;   // 두 번 눌러도 한 번만
            closed = true;
            UnityEngine.Object.Destroy(root.gameObject);
            Sound.Duck(false);
            done(true);
        }).transform;
        Ui.Disc(x, 0, 0, 36, new Color(1, 1, 1, .85f));
        Ui.Txt(x, "×", 0, 7, 36, 22, TextAnchor.MiddleCenter, Ui.Hex("#1c1824"));
    }

    // 배너: 가짜는 화면 맨 위 가로 꽉 채움 390 × 50 회색 줄무늬 칸 (무대 맨 위 층, 앵커 적응형 배너처럼). 출시 빌드는 안 그림 → BannerH 0 (자리도 안 내림)
    static RectTransform banner;
    public static float BannerH => banner ? 50 : 0;   // 진짜 SDK: 배너 픽셀 높이 ÷ 무대 배율

    public static void Banner(bool show)
    {
        if (show && Debug.isDebugBuild)
        {
            if (!banner) banner = FakeBanner();
            else if (banner.GetSiblingIndex() != banner.parent.childCount - 1) banner.SetAsLastSibling();   // 나중에 생긴 층보다 위
        }
        else if (banner) { UnityEngine.Object.Destroy(banner.gameObject); banner = null; }
    }

    static RectTransform FakeBanner()
    {
        var b = Ui.Node(Game.I.Stage, 0, 0, 390, 50, "banner");
        b.gameObject.AddComponent<Image>().color = Ui.Hex("#c9c9c9");
        b.gameObject.AddComponent<RectMask2D>();
        for (int i = 0; i < 15; i++)
        {
            var s = Ui.Center(b, i * 30 - 10, 25, 12, 90, 30, "stripe").gameObject.AddComponent<Image>();
            s.color = Ui.Hex("#dadada");
            s.raycastTarget = false;
        }
        Ui.Txt(b, "배너 광고", 0, 17, 390, 16, TextAnchor.MiddleCenter, Ui.Hex("#6a6a6a"));
        return b;
    }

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
