// 강화하기 연출 · 효과음 (docs/dev/2026-12-13-upgrade-feel.md). Refresh가 화면을 다시 그리므로 연출은 팝업 층 맨 위 연출 층에:
// 사는 순간 아이콘 · 목록 창 자리를 재고 → 산 줄(메인은 다음 강화 바 내용)을 연출 층으로 옮겨 남김 → Buy → Refresh → 연출
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

[AutoStaticsCleanup]   // 연출 층은 Play마다 새로
public static partial class UpgradeFx
{
    static RectTransform layer;

    public static bool Busy => layer && layer.childCount > 0;   // 광장 구조물 톡은 연출이 끝난 뒤에

    // row = 강화 팝업의 줄 번호 (메인 다음 강화 바는 -1). 못 사면 false (부른 쪽이 흔듦)
    public static bool Buy(UpgradeDef u, RectTransform btn, RectTransform icon, RectTransform old, int row = -1)
    {
        var p = Game.I.P;
        int before = p.Save.money;
        var ic = StageRect(icon).center;
        var clip = row >= 0 ? StageRect(Popups.UpView) : new Rect(0, 0, 390, 844);
        if (!p.Buy(u)) return false;
        Game.I.Tut.On("bought");
        bool unlock = u.Kind == "unlock";
        Sound.Sfx(unlock ? "unlock" : "upgrade");

        if (!layer) layer = Ui.Node(Game.I.PopLayer, 0, 0, 390, 844, "upgrade-fx");
        var fx = Ui.Node(layer, 0, 0, 390, 844, "fx");
        var anim = fx.gameObject.AddComponent<ReceiptAnim>();
        var keep = Ui.Node(fx, clip.x, clip.y, clip.width, clip.height, "old");
        if (row >= 0) keep.gameObject.AddComponent<RectMask2D>();   // 산 줄은 목록 창 안에서만
        old.SetParent(keep, true);
        var og = old.TryGetComponent(out CanvasGroup c0) ? c0 : old.gameObject.AddComponent<CanvasGroup>();   // 메인 바는 앞 연출이 붙인 게 남아 있음 (AddComponent는 null)
        og.blocksRaycasts = false;

        Game.I.Refresh();
        layer.SetAsLastSibling();   // 다시 연 팝업보다 위

        // 버튼 꾹 · 아이콘 톡 (옮겨 둔 산 것), 0.35초에 사라짐
        CenterPivot(btn);
        CenterPivot(icon);
        anim.Track(0, .26f, q => btn.localScale = Vector3.one * Key(q * .26f, 0, 1, .06f, .92f, .16f, 1.06f, .26f, 1));
        anim.Track(.05f, .25f, q => icon.localScale = Vector3.one * Key(q, 0, 1, .5f, 1.25f, 1, 1));
        anim.Track(.35f, .1f, q => og.alpha = 1 - q);

        // 돈: 메인 위 + 팝업 돈 줄을 세면서 줄이고, 산 곳의 돈 옆에 -값
        int after = p.Save.money;
        bool rc = row < 0 && Popups.IsOpen("result");   // 영수증 강화 바에서 삼 (Refresh가 영수증도 다시 그림)
        var texts = new[] { Game.I.Main.Money, Popups.IsOpen("up") ? Popups.UpMoney : null };
        anim.Track(0, .4f, q => { foreach (var t in texts) if (t) t.text = Names.Won(Mathf.RoundToInt(Mathf.Lerp(before, after, q))); });
        var mt = row >= 0 ? Popups.UpMoney : Game.I.Main.Money;
        var mr = StageRect(mt.rectTransform);
        float end = mt.alignment == TextAnchor.MiddleCenter ? mr.center.x + Ui.Width(Names.Won(after), mt.fontSize) / 2 : mr.x + Ui.Width(Names.Won(after), mt.fontSize);
        float cx = end + 2, cy = mr.yMax + 1;   // 숫자 끝 바로 오른쪽 아래에서 시작: 떠올라도 세는 숫자를 덮지 않게
        if (rc) { var br = StageRect(btn); cx = br.center.x - 24; cy = br.y - 16; }   // 영수증엔 위 돈 칸이 없음: [강화하기] 위에서
        var cost = Ui.Txt(fx, "-" + Names.Won(u.Cost), cx, cy, 80, 16, TextAnchor.MiddleLeft, Ui.Hex("#e0525a"));
        Ui.Outline(cost, Ui.Cream);
        anim.Track(0, .6f, q => { cost.rectTransform.anchoredPosition = new Vector2(cx, -(cy - 18 * Out(q))); cost.color = new Color(cost.color.r, cost.color.g, cost.color.b, 1 - q * q); });

        // 아이콘 자리에서 빛 고리 + 반짝이
        var ring = Ui.Center(fx, ic.x, ic.y, 64, 64, 0, "ring");
        var ri = Ui.Img(ring, "ui/gen/fx_ring", 0, 0, 64, 64);
        anim.Track(.05f, .4f, q => { ring.localScale = Vector3.one * Mathf.Lerp(.3f, 1.6f, Out(q)); ri.color = new Color(1, 1, 1, 1 - q); });
        Sparkles(fx, anim, ic, .05f);

        // 새 내용: 팝업은 산 줄 아래 줄들이 80 아래에서, 메인 바는 12 아래에서 올라옴
        if (row >= 0 && Popups.IsOpen("up"))
            for (int j = row; j < Popups.UpRows.Count; j++)
            {
                var r = Popups.UpRows[j];
                var home = r.anchoredPosition;
                anim.Track(.35f, .25f, q => { if (r) r.anchoredPosition = home + new Vector2(0, -80 * (1 - Out(q))); });
            }
        else if (row < 0)
        {
            var nb = rc ? Popups.RcNextBar : Game.I.Main.NextBar;
            var g = nb.TryGetComponent(out CanvasGroup c1) ? c1 : nb.gameObject.AddComponent<CanvasGroup>();
            var shield = Ui.Node(fx, 8, 688, 374, 66, "shield").gameObject;   // 새 바가 나타나기 전에 바를 또 누르면 아무 일 없음 (아래 바 전체 버튼(강화 창)으로 새지 않게)
            shield.AddComponent<Image>().color = Color.clear;
            anim.Track(.35f, .25f, q => { shield.SetActive(q == 0); if (!nb) return; nb.anchoredPosition = new Vector2(0, -12 * (1 - Out(q))); g.alpha = q; g.blocksRaycasts = q > 0; });   // 나타나기 전엔 같은 자리 새 버튼이 눌리지 않게
        }

        if (unlock) Unlock(fx, anim, u);
        Tween.After(fx, unlock ? 1.6f : .65f, () => Object.Destroy(fx.gameObject));
        return true;
    }

    // 붕어빵 해금: 어두운 막 + 가운데 빛줄기 + 새 붕어빵 (0.3 ~ 1.6초). 막을 탭하면 바로 닫힘
    static void Unlock(RectTransform fx, ReceiptAnim anim, UpgradeDef u)
    {
        var show = Ui.Node(fx, 0, 0, 390, 844, "unlock");
        var cg = show.gameObject.AddComponent<CanvasGroup>();
        var veil = Ui.Btn(show, 0, 0, 390, 844, () => { anim.Skip(); Object.Destroy(fx.gameObject); }, false, null).GetComponent<Image>();
        anim.Track(.3f, .15f, q => { veil.color = new Color(30 / 255f, 18 / 255f, 40 / 255f, .35f * q); cg.blocksRaycasts = q > 0; });

        var rays = Ui.Center(show, 195, 400, 260, 260, 0, "rays");
        var rim = Ui.Img(rays, "ui/gen/fx_rays", 0, 0, 260, 260);
        anim.Track(.3f, 1.3f, q => { rays.localEulerAngles = new Vector3(0, 0, -40 * 1.3f * q); rim.color = new Color(1, 1, 1, Mathf.Clamp01(q * 1.3f / .2f)); });

        var m = Config.Menu[u.Menu];
        var fish = Ui.Center(show, 195, 400, 147, 0, 0, "new");   // 몸통 높이 96 (= 147 × 111 / 170)
        fish.sizeDelta = Ui.Bung(fish, m.Batter, m.Fill, 147).sizeDelta;
        anim.Track(.35f, .35f, q => fish.localScale = Vector3.one * Key(q, 0, 0, .6f, 1.15f, 1, 1));
        Sparkles(show, anim, new Vector2(195, 400), .35f);
        anim.Track(1.25f, .3f, q => { if (q > 0) { cg.alpha = 1 - q; fish.localScale = rays.localScale = Vector3.one * (1 - .4f * q); } });   // 등록할 때(q 0) 붕어빵 크기 0을 덮지 않게
    }

    // 반짝이 8개: c에서 45°마다(±10°) 28 ~ 40 튀어나가며 1 → 0.3배, 90° 돌고 사라짐 (0.5초)
    public static void Sparkles(Transform p, ReceiptAnim anim, Vector2 c, float at)
    {
        for (int i = 0; i < 8; i++)
        {
            float a = (45 * i + Random.Range(-10f, 10f)) * Mathf.Deg2Rad, dist = Random.Range(28f, 40f);
            var s = Ui.Center(p, c.x, c.y, 20, 20, 0, "sparkle");
            var im = Ui.Img(s, "ui/gen/fx_sparkle", 0, 0, 20, 20);
            anim.Track(at, .5f, q =>
            {
                float e = Out(q) * dist;
                s.anchoredPosition = new Vector2(c.x + Mathf.Cos(a) * e, -(c.y + Mathf.Sin(a) * e));
                s.localScale = Vector3.one * Mathf.Lerp(1, .3f, q);
                s.localEulerAngles = new Vector3(0, 0, -90 * q);
                im.color = new Color(1, 1, 1, 1 - q);
            });
        }
    }

    static float Out(float q) => 1 - (1 - q) * (1 - q) * (1 - q);   // ease-out

    // (시각, 값) 쌍들 사이를 선형으로
    static float Key(float t, params float[] tv)
    {
        for (int i = 2; i < tv.Length; i += 2)
            if (t <= tv[i]) return Mathf.Lerp(tv[i - 1], tv[i + 1], (t - tv[i - 2]) / (tv[i] - tv[i - 2]));
        return tv[tv.Length - 1];
    }

    // 무대 px 사각형 (왼쪽 위 0,0, 아래로 +)
    public static Rect StageRect(RectTransform r)
    {
        var w = new Vector3[4];
        r.GetWorldCorners(w);   // 왼아래 · 왼위 · 오른위 · 오른아래
        var a = Game.ToStage(RectTransformUtility.WorldToScreenPoint(null, w[1]));
        var b = Game.ToStage(RectTransformUtility.WorldToScreenPoint(null, w[3]));
        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }

    // 피벗을 가운데로 (자리는 그대로): 가운데 기준으로 커지게
    static void CenterPivot(RectTransform r)
    {
        var d = r.pivot - new Vector2(.5f, .5f);
        r.pivot = new Vector2(.5f, .5f);
        r.anchoredPosition -= Vector2.Scale(d, r.rect.size);
    }
}
