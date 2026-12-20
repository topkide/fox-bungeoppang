// 첫 실행 층 (docs/dev/2026-12-15-first-run.md, 디자인 캔버스 「첫 실행」 보드 ①~④)
// 로딩(매번) → 약관(동의한 판이 낮으면) → 로그인(비었으면) → 메인. 메인은 밑에 다 그려 둔 채 무대 맨 위에 덮고, 끝나면 층을 지우고 done (튜토리얼)
using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class FirstRun
{
    public readonly RectTransform Root;
    readonly Action done;
    readonly bool[] on = new bool[3];   // [필수] 이용약관 · [필수] 개인정보 처리방침 · [선택] 푸시 알림
    RectTransform loading, termsRows, login, buttons;
    Texture2D fade;
    bool waiting;
    float msgY;
    const string EdgeHex = "#5a2d1e";

    public FirstRun(Transform stage, Action done)
    {
        this.done = done;
        Root = Ui.Node(stage, 0, 0, 390, 844, "first-run");
        Root.gameObject.AddComponent<Image>().color = Color.clear;   // 밑의 메인을 못 누름
        Ui.Img(Root, "backgrounds/region01_alley/bg_region01_alley_phone", 0, 0, 390, 844);
        var clip = Ui.Node(Root, 130, 220, 80, 63, "fox");   // 메인과 같은 자리 · 같은 숨쉬기
        clip.gameObject.AddComponent<RectMask2D>();
        MainScreen.Breathe(Ui.Img(clip, MainScreen.FoxIdle, 0, 0, 80, 80));
        Loading();
    }

    // ① 로딩: 3칸 틀에 칸 i가 0.4×i초에 반죽(pour 작게), 0.25초 뒤 다 구운 팥 붕어빵 + 김. 1.2초에 다음 (데이터 · 저장은 Awake에서 이미 읽음)
    void Loading()
    {
        loading = Ui.Node(Root, 0, 0, 390, 844, "loading");
        Ui.Img(loading, "ui/first/loading_mold3", 55, 470, 280, 95);
        float[] hole = { 73.1f, 139.1f, 206.1f };   // 홈 가운데 (판 안, 그림 px 167 · 318 · 471 / 640 × 280)
        for (int i = 0; i < 3; i++)
        {
            float cx = 55 + hole[i], cy = 470 + 42;
            Tween.After(loading, .4f * i, () =>
            {
                var batter = Ui.Img(loading, "ui/first/loading_batter", cx - 27, cy - 19.5f, 54, 39);
                Sound.Sfx("pour", .5f);
                Tween.After(loading, .25f, () =>
                {
                    Object.Destroy(batter.gameObject);
                    Ui.Bung(loading, "flour", new[] { "redbean" }, 54, cx - 27, cy - 21.5f);
                    var steam = Ui.Center(loading, cx, cy - 52, 26, 34, 0, "steam");
                    Ui.Img(steam, "ui/baking/fx_steam", 0, 0, 26, 34);
                    Rise(steam);
                });
            });
        }
        Ui.Outline(Ui.Txt(loading, "붕어빵 굽는 중...", 0, 578, 390, 20, TextAnchor.MiddleCenter, Ui.Cream), Ui.Hex(EdgeHex));
        Tween.After(loading, 1.2f, Next);
    }

    // 김: 1.6초에 6 올라갔다 내려오며 좌우로 2 흔들림 (계속)
    static void Rise(RectTransform s)
    {
        Tween.Path(s, 1.6f, new Vector2(.5f, 0), new PathKey(0, 0, 0, 1, 1), new PathKey(.25f, 2, -3, 1, 1.05f), new PathKey(.5f, 0, -6, 1, 1.1f), new PathKey(.75f, -2, -3, 1, 1.05f), new PathKey(1, 0, 0, 1, 1));
        Tween.After(s, 1.6f, () => Rise(s));
    }

    void Next()
    {
        var p = Game.I.P;
        if (p.NeedTerms) Terms();
        else if (p.NeedLogin) Login();
        else Finish();
    }

    // ②③ 약관 동의: 덮개 + 리본 패널(닫기 없음). 필수 둘이 켜져야 [동의하고 시작]
    void Terms()
    {
        var layer = Ui.Node(Root, 0, 0, 390, 844, "terms");
        layer.gameObject.AddComponent<Image>().color = Popups.Dim;
        var panel = Popups.RibbonPanel(layer, 244, 352, "약관 동의", false);
        termsRows = Ui.Node(panel, 0, 0, 342, 352, "rows");
        DrawTerms();
    }

    void DrawTerms()
    {
        foreach (Transform c in termsRows) Object.Destroy(c.gameObject);
        bool all = on[0] && on[1] && on[2], ok = on[0] && on[1];
        Row(termsRows, 58, 44, all, 19, null, "모두 동의", null, () => { on[0] = on[1] = on[2] = !all; DrawTerms(); });
        Ui.Node(termsRows, 24, 58 + 44 + 8, 294, 2, "line").gameObject.AddComponent<Image>().color = Ui.Hex("#e2cfae");
        string[] names = { "이용약관", "개인정보 처리방침", "푸시 알림 받기" }, urls = { Config.TermsUrl, Config.PrivacyUrl, null };
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            Row(termsRows, 58 + 44 + 8 + 2 + 10 + 40 * i, 40, on[i], 16, i < 2 ? "필수" : "선택", names[i], urls[i], () => { on[k] = !on[k]; DrawTerms(); });
        }
        var b = Ui.Btn(termsRows, 31, 278, 280, 54, Agree, !ok).transform;
        Ui.Part(b, ok ? "ui_btn_orange_normal" : "ui_btn_gray_disabled", 0, 0, 280, 54);
        Ui.Outline(Ui.Txt(b, "동의하고 시작", 0, 16, 280, 20, TextAnchor.MiddleCenter, Ui.Cream), ok ? Ui.ShBrown : Ui.Hex("#7d777c"));
    }

    // 한 줄: 체크 28 · 꼬리표(필수 빨강 · 선택 회색) · 이름 · 오른쪽 '›'(주소가 있을 때만, 누르면 웹). 누르는 범위는 줄 전체
    static void Row(Transform p, float y, float h, bool on, int size, string tag, string name, string url, Action toggle)
    {
        var r = Ui.Btn(p, 24, y, 294, h, toggle).transform;
        Ui.Img(r, on ? "ui/first/checkbox_on" : "ui/first/checkbox_off", 0, (h - 28) / 2, 28, 28);
        float x = 38;
        if (tag != null)
        {
            float tw = Ui.Width(tag, 12) + 12;
            Ui.Panel9(r, "ui/gen/circle", 48, 6, x, (h - 18) / 2, tw, 18).color = Ui.Hex(tag == "필수" ? "#c8381f" : "#8d8590");
            Ui.Txt(r, tag, x, (h - 12) / 2, tw, 12, TextAnchor.MiddleCenter, Ui.Cream);
            x += tw + 6;
        }
        Ui.Txt(r, name, x, (h - size) / 2, 294 - x - 30, size);
        if (string.IsNullOrEmpty(url)) return;
        var go = Ui.Btn(r, 294 - 36, (h - 36) / 2, 36, 36, () => Application.OpenURL(url)).transform;
        Ui.Txt(go, "›", 0, 8, 36, 20, TextAnchor.MiddleCenter, Ui.Hex("#8a4b16"));
    }

    void Agree()
    {
        Game.I.P.Agree(on[2], Pay.Today);
        Game.I.Persist();
        Object.Destroy(termsRows.parent.parent.gameObject);   // 덮개째
        if (!on[2]) { Next(); return; }
        Note(DateTime.Now.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture) + " 푸시 알림 수신에 동의했어요", 712, 300);
        Tween.After(Root, 2, Next);
    }

    // 짧은 쪽지 (진한 알약, 크림 글자): 위 top에 2초
    void Note(string s, float top, float w)
    {
        var t = Ui.Center(Root, 195, top + 22, w, 44, 0, "note");
        Ui.Panel9(t, "ui/gen/circle", 48, 22, 0, 0, w, 44).color = new Color(.23f, .14f, .09f, .88f);
        Ui.Txt(t, s, 0, 14.5f, w, 15, TextAnchor.MiddleCenter, Ui.Cream);
        Tween.Keys(t, .2f, Vector2.one * .8f, Vector2.one * 1.05f, Vector2.one);
        Tween.After(t, 2, () => { if (t) Object.Destroy(t.gameObject); });
    }

    // ④ 로그인: 하늘을 보라로 조금 어둡게 + 제목 + [Google] [Apple(아이폰 · 에디터)] [게스트]
    void Login()
    {
        if (loading) Object.Destroy(loading.gameObject);
        login = Ui.Node(Root, 0, 0, 390, 844, "login");
        var sky = Ui.Node(login, 0, 0, 390, 170, "sky").gameObject.AddComponent<RawImage>();
        sky.texture = fade = Fade();
        sky.raycastTarget = false;
        Ui.Bung(login, "flour", new[] { "redbean" }, 56, 195 - 28, 40);
        Ui.Outline(Ui.Txt(login, "여우의", 0, 92, 390, 26, TextAnchor.MiddleCenter, Ui.Cream), Ui.Hex(EdgeHex));
        Ui.Outline(Ui.Txt(login, "붕어빵 가게", 0, 122, 390, 44, TextAnchor.MiddleCenter, Ui.Hex("#ffcf5a")), Ui.Hex(EdgeHex));
        DrawLogin();
    }

    static Texture2D Fade()   // 위 #5b4a7a → 아래 투명 (텍스처 y는 아래가 0)
    {
        var t = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var c = Ui.Hex("#5b4a7a");
        for (int y = 0; y < 32; y++) t.SetPixel(0, y, new Color(c.r, c.g, c.b, .7f * y / 31f));
        t.Apply();
        return t;
    }

    void DrawLogin()
    {
        if (buttons) Object.Destroy(buttons.gameObject);
        buttons = Ui.Node(login, 0, 0, 390, 844, "buttons");
        float y = 560;
        Social(y, "google");
        y += 64;
        if (Application.platform == RuntimePlatform.IPhonePlayer || Application.isEditor) { Social(y, "apple"); y += 64; }   // 안드로이드는 빼고 게스트가 올라감
        var g = Ui.Btn(buttons, 45, y, 300, 50, () => Pick("guest"), waiting).transform;
        Ui.Part(g, "ui_counter_pill", 0, 0, 300, 50);
        Ui.Txt(g, "게스트로 시작하기", 0, 16, 300, 18, TextAnchor.MiddleCenter, Ui.Ink);
        msgY = y + 50 + 14;
        if (!waiting) return;
        foreach (Transform b in buttons)   // 기다리는 동안 버튼마다 반투명 회색 막
            Ui.Panel9(b, "ui/gen/circle", 48, b == g ? 22 : 6, 0, 0, 300, 50).color = new Color(.6f, .6f, .6f, .7f);   // 게스트 알약은 더 둥글게
    }

    // 공식 버튼 모양: Google = 흰 바탕 · 테두리 1 #747775 · 공식 G · #1f1f1f 글자 / Apple = 검은 바탕 · 공식 왼쪽 로고(버튼 높이) · 흰 글자
    void Social(float y, string kind)
    {
        bool google = kind == "google";
        var b = Ui.Btn(buttons, 45, y, 300, 50, () => Pick(kind), waiting).transform;
        if (google)
        {
            Ui.Panel9(b, "ui/gen/circle", 48, 5, 0, 0, 300, 50).color = Ui.Hex("#747775");
            Ui.Panel9(b, "ui/gen/circle", 48, 4, 1, 1, 298, 48).color = Color.white;
        }
        else Ui.Panel9(b, "ui/gen/circle", 48, 6, 0, 0, 300, 50).color = Color.black;
        string label = google ? "Google로 계속하기" : "Apple로 계속하기";
        int size = google ? 17 : 19;
        float lw = google ? 20 : 50 * 93 / 132f, gap = google ? 10 : 2, tw = Ui.Width(label, size);
        float x = (300 - (lw + gap + tw)) / 2;   // 로고 + 글자를 한 덩이로 가운데
        if (google) Ui.Img(b, "ui/first/logo_google_g", x, 15, 20, 20.4f);
        else Ui.Img(b, "ui/first/logo_apple_black", x, 0, lw, 50);
        Ui.Txt(b, label, x + lw + gap, (50 - size) / 2f, tw + 4, size, TextAnchor.MiddleLeft, google ? Ui.Hex("#1f1f1f") : Color.white);
    }

    void Pick(string kind)
    {
        if (waiting) return;
        if (kind == "guest") { Signed(kind, null); return; }   // 게스트는 바로
        waiting = true;
        DrawLogin();
        Auth.SignIn(kind, (ok, id) =>
        {
            waiting = false;
            if (!Root) return;
            if (ok) { Signed(kind, id); return; }
            DrawLogin();
            Note("다시 시도해 주세요", msgY, 220);
        });
    }

    void Signed(string kind, string id)
    {
        Game.I.P.SignIn(kind, id);
        Game.I.Persist();
        Finish();
    }

    void Finish()
    {
        Object.Destroy(Root.gameObject);
        if (fade) Object.Destroy(fade);
        done();
    }
}
