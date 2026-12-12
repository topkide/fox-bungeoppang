// 메인 화면: 프로토타입 renderMain()과 같은 좌표 · 같은 순서(뒤에 놓은 것이 위)
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class MainScreen
{
    const string FoxIdle = "characters/fox/frames/char_fox_idle_strip", FoxBaking = "characters/fox/frames/char_fox_bake_strip";
    public RawImage Fox;
    StripAnim foxAnim;
    bool foxBaking;

    public void Render()
    {
        var root = Game.I.MainLayer;
        foreach (Transform c in root) if (c != Game.I.TownView.transform) Object.Destroy(c.gameObject);   // 주민 층은 남김 (걷던 주민이 이어서)
        var p = Game.I.P;
        int total = Config.Upgrades.Length, done = p.Save.bought.Count;

        Ui.Img(root, "backgrounds/region01_alley/bg_region01_alley_phone", 0, 0, 390, 844);

        // 여우: 80 × 80 그림의 위 49px만 (clip-path: inset(0 0 31px 0)), 숨쉬기 24fps 기준 4·4·2·2·4·8장
        var clip = Ui.Node(root, 130, 234, 80, 49, "fox");
        clip.gameObject.AddComponent<RectMask2D>();
        Fox = Ui.Img(clip, FoxIdle, 0, 0, 80, 80);
        foxAnim = null;
        FoxBake(foxBaking);

        Ui.Img(root, "ui/gen/smell_paths", 0, 290, 390, 140);
        Game.I.TownView.transform.SetAsLastSibling();   // 냄새 길 위, 상단 바 아래

        // 상단 바
        Ui.Img(root, "ui/common/ui_topbar_bg", 6, 6, 378, 52);
        Ui.Img(root, "ui/common/ui_level_badge", 12, 12, 58, 34);
        Ui.Txt(root, "Lv." + p.Level, 12, 20, 58, 17, TextAnchor.MiddleCenter);
        Ui.Txt(root, "동네 골목", 76, 13, 96, 15, TextAnchor.MiddleLeft, Ui.Hex("#fff1d6"));
        Ui.Img(root, "ui/common/ui_progress_frame", 76, 34, 92, 16);
        Ui.Img(root, "ui/common/ui_progress_fill", 78, 35, Mathf.Max(2, 88f * done / total), 14);
        Ui.Img(root, "ui/icons/icon_coin", 176, 17, 26, 26);
        Ui.Img(root, "ui/common/ui_counter_pill", 194, 16, 76, 28);
        Ui.Txt(root, Names.Won(p.Save.money), 200, 23, 66, 16, TextAnchor.MiddleCenter);
        Ui.Img(root, "ui/icons/icon_gem", 276, 19, 24, 22);
        Ui.Img(root, "ui/common/ui_counter_pill", 292, 16, 48, 28);
        Ui.Txt(root, "0", 298, 23, 36, 16, TextAnchor.MiddleCenter);
        var set = Ui.Btn(root, 344, 10, 40, 40, Popups.Settings).transform;
        Ui.Img(set, "ui/common/ui_btn_square_small", 0, 0, 40, 40);
        Ui.Img(set, "ui/icons/icon_settings", 7, 7, 26, 26);

        // 빠른 버튼 (준비 중)
        Quick(root, "goal", 8, 70, "0/3", true);
        Quick(root, "book", 8, 134, "1/275");
        Quick(root, "ad", 8, 198, "×2");
        Quick(root, "map", 324, 70);
        Quick(root, "shop", 324, 134);

        // 다음 강화 바
        Ui.Img(root, "ui/common/ui_panel_next_upgrade", 8, 688, 374, 66);
        Ui.Btn(root, 8, 688, 374, 66, Popups.Upgrades);   // 바 어디를 눌러도 강화 창 ('강화하기' 버튼은 위에 있어서 따로 동작)
        var nu = p.NextUpgrade();
        var arrow = Ui.Node(root, 14, 694, 54, 54, "arrow");
        Ui.Img(arrow, "ui/common/ui_btn_square_small", 0, 0, 54, 54);
        if (nu != null)
        {
            var (name, tag) = Names.UpInfo(nu);
            bool ok = p.CanBuy(nu);
            Ui.UpIcon(arrow, nu);
            Ui.Img(arrow, "ui/icons/icon_arrow_up", -4, -6, 22, 24);
            Ui.Lines(root, Ui.Wrap(name, 16, 118), 76, 700, 118, 16, 16 * 1.15f);
            Ui.Img(root, "ui/common/ui_ribbon_red", 196, 704, 64, 26);
            Ui.Txt(root, tag, 196, 710, 64, 13, TextAnchor.MiddleCenter, Ui.Cream);

            RectTransform buy = null;
            buy = (RectTransform)Ui.Btn(root, 270, 694, 106, 54, () => { if (Game.I.P.Buy(nu)) Game.I.Refresh(); else Tween.Shake(buy); }, !ok).transform;
            Ui.Img(buy, ok ? "ui/common/ui_btn_green_normal" : "ui/common/ui_btn_gray_disabled", 0, 0, 106, 54);
            Ui.Outline(Ui.Txt(buy, "강화하기", 0, 10, 106, 16, TextAnchor.MiddleCenter, Ui.Cream), Ui.ShGreen);
            Ui.Img(buy, "ui/icons/icon_coin", 26, 30, 15, 15);
            Ui.Outline(Ui.Txt(buy, Names.Won(nu.Cost), 44, 31, 54, 14, TextAnchor.MiddleLeft, Ui.Cream), Ui.ShGreen);
        }
        else
        {
            Ui.Img(arrow, "ui/icons/icon_mold", 8, 6, 38, 42);
            Ui.Txt(root, "동네 골목 강화 완료", 76, 712, 290, 18);
        }

        // 꾸미기 (준비 중) · 붕어빵 만들기 → 굽기 화면
        var deco = Ui.Btn(root, 8, 762, 70, 70, null, true).transform;
        Ui.Img(deco, "ui/common/ui_btn_square_small", 0, 0, 70, 70);
        Ui.Img(deco, "ui/icons/icon_deco", 12, 8, 46, 28);
        Ui.Txt(deco, "꾸미기", 0, 44, 70, 14, TextAnchor.MiddleCenter);
        var go = Ui.Btn(root, 86, 762, 296, 72, () => Game.I.StartDay()).transform;
        Ui.Img(go, "ui/common/ui_btn_orange_normal", 0, 0, 296, 72);
        Ui.Img(go, "ui/icons/icon_mold", 16, 12, 40, 44);
        Ui.Outline(Ui.Txt(go, "붕어빵 만들기", 60, 24, 220, 24, TextAnchor.MiddleCenter, Ui.Cream), Ui.ShBrown);
    }

    // 여우: 숨쉬기 24fps 기준 4·4·2·2·4·8장 / 굽기(주민에게 건넬 붕어빵) 4장 0.9초 반복 (.fox.bake)
    public void FoxBake(bool on)
    {
        foxBaking = on;
        if (!Fox) return;
        if (foxAnim) { foxAnim.enabled = false; Object.Destroy(foxAnim); }   // Destroy는 프레임 끝이라 이번 프레임에 둘이 돌지 않게
        Fox.texture = Art.Tex(on ? FoxBaking : FoxIdle);
        foxAnim = on ? StripAnim.Play(Fox, 4, new[] { 0, 1, 2, 3 }, new[] { .225f, .225f, .225f, .225f })
                     : StripAnim.Play(Fox, 4, new[] { 0, 1, 2, 3, 1, 0 }, new[] { 4f, 4, 2, 2, 4, 8 }.Select(d => d / 24).ToArray());
    }

    static void Quick(Transform root, string icon, float x, float y, string caption = "", bool dot = false)
    {
        var b = Ui.Btn(root, x, y, 58, 58, null, true).transform;
        Ui.Img(b, "ui/common/ui_btn_square_normal", 0, 0, 58, 58);
        Ui.Img(b, "ui/icons/icon_" + icon, 12, caption.Length > 0 ? 6 : 12, 34, 34);
        if (caption.Length > 0) Ui.Txt(b, caption, 0, 42, 58, 12, TextAnchor.MiddleCenter);
        if (dot) Ui.Img(b, "ui/common/ui_dot_red", 44, -6, 18, 18);
    }
}
