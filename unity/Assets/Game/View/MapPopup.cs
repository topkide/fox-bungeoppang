// 지도 팝업 (docs/dev/2026-12-14-regions-map.md 3 · 4절): 지역 엽서를 BaseConfig Sub:Map 순서대로 세로로 (넘치면 밀어서)
// 지금 여기 · 열림 [가기] · 다음 지역 조건 4줄 · 이사할 수 있음(선물 줄 + [이사하기]) · 준비 중
using UnityEngine;
using UnityEngine.UI;

public static partial class Popups
{
    static readonly Color MapOk = Ui.Hex("#4f9a2e"), MapDim = Ui.Hex("#9a7a5e"), MapOff = Ui.Hex("#d9c7b0");
    const float CardW = 298, PicX = 10, PicY = 11, PicW = 84, TextX = 106;   // 엽서 안: 왼쪽 그림 84 × (높이 − 22), 오른쪽 글자

    public static void Map() => Show("map", panel =>
    {
        float y = H2(panel, "지도");
        Ui.Part(panel, "ui_counter_pill", 212, 19, 58, 28);   // 보석 수 (제목 오른쪽, 닫기 앞)
        Ui.Txt(panel, Game.I.P.Save.gems.ToString(), 222, 25, 46, 16, TextAnchor.MiddleCenter).name = "map-gems";   // 이사 연출이 같이 셈
        Ui.Img(panel, "ui/icons/icon_gem", 200, 22, 24, 22);
        y += Gap;
        float viewH = 648 - 6 - y;   // 패널 높이 668 (강화 팝업과 같은 모양)
        Ui.Sliced(panel, "well", Pad - 6, y - 6, Inner + 12, viewH + 12);
        var view = Ui.Node(panel, Pad, y, Inner, viewH, "scroll");
        view.gameObject.AddComponent<Image>().color = Color.clear;   // 엽서 사이를 끌어도 스크롤
        view.gameObject.AddComponent<RectMask2D>();
        var list = Ui.Node(view, 0, 0, Inner, 0, "list");
        float cy = 12;   // 위 여백: '지금 여기' 띠가 엽서 위로 조금 나옴
        foreach (var (id, name) in Config.Map) cy += Card(list, cy, id, name) + 10;
        list.sizeDelta = new Vector2(Inner, cy);
        var sr = view.gameObject.AddComponent<ScrollRect>();
        sr.content = list; sr.viewport = view; sr.horizontal = false;
        sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 30;
        return y + viewH + 6;
    });

    // 엽서 하나 → 높이
    static float Card(RectTransform list, float y, string id, string name)
    {
        var p = Game.I.P;
        var save = p.Save.Find(id);
        bool here = id == Config.Region, open = here || save != null, ready = Config.RegionUpgrades.ContainsKey(id), next = !open && ready && id == p.NextRegion;
        bool move = next && p.CanMove;
        float h = open ? 116 : next ? (move ? 226 : 140) : 92;
        var card = Ui.Sliced(list, "row", 2, y, CardW, h).rectTransform;
        if (here) Ui.Sliced(card, "sel_frame", -4, -4, CardW + 8, h + 8);   // 주황 테두리
        Picture(card, id, PicX, PicY, PicW, h - 22, open || next);
        Ui.Txt(card, name, TextX, 12, CardW - TextX - 8, 20, TextAnchor.MiddleLeft, open || next ? Ui.Ink : MapDim);

        if (open)
        {
            var s = here ? p.Save.Here : save;
            Ui.Txt(card, "강화 " + s.bought.Count + " / " + (Config.RegionUpgrades.TryGetValue(id, out var total) ? total : 0), TextX, 41, 96, 15, TextAnchor.MiddleLeft, Ui.Ink);
            Ui.Img(card, "ui/baking/ui_star_full", TextX, 61, 18, 18);
            Ui.Txt(card, s.stars.ToString(), TextX + 22, 63, 74, 15, TextAnchor.MiddleLeft, Ui.Ink);
            Ui.Img(card, "ui/icons/icon_coin", TextX, 83, 18, 18);
            Ui.Txt(card, Names.Won(s.money), TextX + 22, 85, 74, 15, TextAnchor.MiddleLeft, Ui.Ink);
            if (here)
            {
                Ui.Img(card, "ui/common/ui_ribbon_red", PicX - 8, PicY - 18, PicW + 16, 34);
                Ui.Outline(Ui.Txt(card, "지금 여기", PicX - 8, PicY - 11, PicW + 16, 13, TextAnchor.MiddleCenter, Ui.Cream), Ui.Hex("#8a2a26"));
            }
            else
            {
                var go = Ui.Btn(card, CardW - 10 - 80, h - 12 - 44, 80, 44, () => Go(id)).transform;   // 지난 지역: 연출 없이 바로
                Ui.Sliced(go, "btn_green", 0, 0, 80, 48);
                Ui.Outline(Ui.Txt(go, "가기", 0, 13, 80, 18, TextAnchor.MiddleCenter, Ui.Cream), Ui.ShGreen);
            }
            return h;
        }
        if (!next)   // 수치 칸이 없는 지역 = 준비 중 (칸은 있지만 앞 지역을 아직 안 키웠으면 잠김)
        {
            Ui.Contain(card, "ui/baking/ui_tub_locked", TextX, 42, 34, 30);
            Ui.Txt(card, ready ? "잠김" : "준비 중", TextX + 40, 49, 120, 16, TextAnchor.MiddleLeft, MapDim);
            return h;
        }

        // 다음 지역: 지금 지역 값으로 조건 4줄 (평론가는 셋을 다 채우면 다음 영업부터 옴)
        var here2 = p.Save.Here;
        var lines = new (string text, bool ok)[]
        {
            ("붕어빵 " + p.UnlockedMenus().Count + " / " + Config.MenuIds.Length, p.AllMenus),
            ("명성 별 " + here2.stars + " / " + Config.NextRegionStars, p.StarsOk),
            ("가진 돈 " + Names.Won(p.Save.money) + " / " + Names.Won(Config.NextRegionGoal), p.MoneyOk),
            ("평론가 손님 " + (here2.critic ? "합격" : p.CriticDue ? "오는 중" : "아직"), here2.critic),
        };
        for (int i = 0; i < lines.Length; i++)
        {
            Check(card, TextX, 39 + 22 * i, lines[i].ok);
            Ui.Txt(card, lines[i].text, TextX + 23, 41 + 22 * i, CardW - TextX - 31, 14, TextAnchor.MiddleLeft, lines[i].ok ? MapOk : Ui.Ink);
        }
        if (!move) return h;

        // 받는 보석은 버튼 밖에 (버튼 안 아이콘 + 숫자 = 내는 값이라서): 선물 상자 · 처음 이사 선물 · 보석 · 초록 +n
        const float gy = 133;
        GiftBox(card, TextX, gy);
        const string giftText = "처음 이사 선물";
        Ui.Txt(card, giftText, TextX + 26, gy + 3, 110, 14, TextAnchor.MiddleLeft, Ui.Ink);
        float gx = TextX + 26 + Ui.Width(giftText, 14) + 6;
        var gem = Ui.Img(card, "ui/icons/icon_gem", gx, gy, 20, 18).rectTransform;
        Ui.Txt(card, "+" + Config.MoveRewardGem, gx + 22, gy + 1, 50, 16, TextAnchor.MiddleLeft, MapOk);

        float bw = CardW - 10 - TextX;
        var b = Ui.Btn(card, TextX, 160, bw, 52, () => Move(id, name, gem), false, null).transform;
        Ui.Sliced(b, "btn_orange", 0, 0, bw, 56);
        Ui.Outline(Ui.Txt(b, name + Ro(name) + " 이사하기", 0, 16, bw, 18, TextAnchor.MiddleCenter, Ui.Cream), Ui.ShBrown);
        return h;
    }

    // 그 지역 배경을 엽서 칸 비율로 잘라 넣음 (가운데 · 위쪽 38% 기준). 흐림 = 갈 수 없는 지역. 그림이 없으면 빈 칸
    static void Picture(Transform card, string id, float x, float y, float w, float h, bool bright)
    {
        Ui.Sliced(card, "ic", x - 2, y - 2, w + 4, h + 4);
        var path = GameRes.Background(id);
        var tex = bright ? Art.Tex(path) : Resources.Load<Texture2D>("art/" + path);   // 준비 중 지역은 그림이 없어도 경고 없이
        if (tex == null) { Ui.Node(card, x, y, w, h, "pic").gameObject.AddComponent<Image>().color = MapOff; return; }
        var im = Ui.Img(card, path, x, y, w, h);
        im.texture = tex;
        im.enabled = true;
        float want = w / h, cw = tex.width, ch = cw / want;
        if (ch > tex.height) { ch = tex.height; cw = ch * want; }
        float top = Mathf.Clamp(tex.height * .38f - ch / 2, 0, tex.height - ch);
        im.uvRect = new Rect((tex.width - cw) / 2 / tex.width, 1 - (top + ch) / tex.height, cw / tex.width, ch / tex.height);
        if (!bright) im.color = new Color(.8f, .8f, .8f, .45f);
    }

    // 조건 줄 표시: 채움 = 초록 동그라미 + 흰 체크, 아직 = 빈 동그라미
    static void Check(Transform p, float x, float y, bool ok)
    {
        if (!ok) { Ui.Disc(p, x, y, 18, MapOff); Ui.Disc(p, x + 3, y + 3, 12, Ui.Cream); return; }
        Ui.Disc(p, x, y, 18, MapOk);
        Bar(p, x + 6, y + 11, 3, 6, -45, Ui.Cream);
        Bar(p, x + 10.5f, y + 9, 3, 11, 40, Ui.Cream);
    }

    // 선물 상자 (그림이 생기면 교체): 빨간 상자 · 뚜껑 · 금색 리본 · 매듭
    static void GiftBox(Transform p, float x, float y)
    {
        var gold = Ui.Hex("#ffcf3f");
        Ui.Disc(p, x + 4, y - 3, 8, gold);
        Ui.Disc(p, x + 10, y - 3, 8, gold);
        Bar(p, x + 11, y + 12, 20, 12, 0, Ui.Hex("#e0525a"));
        Bar(p, x + 11, y + 5, 23, 6, 0, Ui.Hex("#c8423f"));
        Bar(p, x + 11, y + 10, 4, 16, 0, gold);
    }

    // 색 막대 (가운데 cx, cy · CSS 시계 방향 rot)
    static void Bar(Transform p, float cx, float cy, float w, float h, float rot, Color c)
    {
        var im = Ui.Center(p, cx, cy, w, h, rot, "bar").gameObject.AddComponent<Image>();
        im.color = c;
        im.raycastTarget = false;
    }

    // 받침이 있으면 '으로' (ㄹ 받침은 '로')
    static string Ro(string s)
    {
        char c = s[s.Length - 1];
        if (c < 0xAC00 || c > 0xD7A3) return "로";
        int jong = (c - 0xAC00) % 28;
        return jong == 0 || jong == 8 ? "로" : "으로";
    }

    // [가기]: 연출 없이 바로 그 지역 메인
    static void Go(string id)
    {
        if (Game.I.MoveTo(id) < 0) return;
        Close();
        Game.I.ShowRegion();
    }

    // [이사하기]: 보석이 위 바 보석 칸으로 → 빛줄기 앞에 새 지역 엽서가 톡 + sfx_unlock → 새 지역 메인. 저장은 누르자마자 (연출 중에 꺼도 선물은 한 번)
    static void Move(string id, string name, RectTransform giftGem)
    {
        var from = UpgradeFx.StageRect(giftGem).center;
        int before = Game.I.P.Save.gems, gift = Game.I.MoveTo(id);
        if (gift < 0) return;
        var fx = Ui.Node(Game.I.PopLayer, 0, 0, 390, 844, "move-fx");
        var veil = fx.gameObject.AddComponent<Image>();   // 연출 중엔 뒤를 못 누름
        veil.color = Color.clear;
        var anim = fx.gameObject.AddComponent<ReceiptAnim>();

        // ① 보석 6개가 위 바 보석 칸으로 (지도는 아직 떠 있음), 보석 수를 세면서 늘림
        var to = new Vector2(280, 32);
        for (int i = 0; i < 6; i++)
        {
            var g = Ui.Center(fx, from.x, from.y, 22, 20, 0, "gem");
            Ui.Img(g, "ui/icons/icon_gem", 0, 0, 22, 20);
            float dx = (i - 2.5f) * 7;
            anim.Track(.06f * i, .5f, q =>
            {
                float e = q * q * (3 - 2 * q);
                var pos = Vector2.Lerp(from + new Vector2(dx, 0), to, e) - new Vector2(0, 60 * Mathf.Sin(Mathf.PI * q));   // 위로 둥글게
                g.anchoredPosition = new Vector2(pos.x, -pos.y);
                g.localScale = Vector3.one * Mathf.Lerp(1.2f, .8f, q);
                g.gameObject.SetActive(q < 1);
            });
        }
        var gems = new[] { Game.I.Main.Gems, GameObject.Find("map-gems")?.GetComponent<Text>() };
        anim.Track(.35f, .5f, q => { foreach (var t in gems) if (t) t.text = Mathf.RoundToInt(Mathf.Lerp(before, before + gift, q)).ToString(); });
        anim.Sfx(.5f, "coin");

        // ② 지도를 닫고 (어둡게는 그대로) 새 지역 메인을 그 뒤에 그림 → 빛줄기 앞에 새 엽서가 톡
        bool shown = false;
        void Show2()
        {
            if (shown) return;
            shown = true;
            Close();
            Game.I.ShowRegion();
            fx.SetAsLastSibling();
        }
        Tween.After(fx, .9f, Show2);
        anim.Track(.9f, .01f, q => { if (q > 0) veil.color = new Color(30 / 255f, 18 / 255f, 40 / 255f, .62f); });
        var rays = Ui.Center(fx, 195, 400, 300, 300, 0, "rays");
        var rim = Ui.Img(rays, "ui/gen/fx_rays", 0, 0, 300, 300);
        anim.Track(.9f, 1.4f, q => { rays.localEulerAngles = new Vector3(0, 0, -50 * q); rim.color = new Color(1, 1, 1, Mathf.Clamp01(q * 1.4f / .2f)); });
        var card = Ui.Center(fx, 195, 400, 240, 168, 0, "new");
        Ui.Sliced(card, "row", 0, 0, 240, 168);
        Picture(card, id, 12, 12, 216, 112, true);
        Ui.Txt(card, name, 0, 134, 240, 22, TextAnchor.MiddleCenter, Ui.Ink);
        anim.Track(.95f, .4f, q => card.localScale = Vector3.one * ReceiptAnim.Key(q, .6f, 0, 1.15f, 1));
        anim.Sfx(.95f, "unlock");
        UpgradeFx.Sparkles(fx, anim, new Vector2(195, 400), .95f);

        // ③ 사라지며 새 지역 메인 (탭하면 바로)
        var cg = fx.gameObject.AddComponent<CanvasGroup>();
        anim.Track(2.4f, .35f, q => cg.alpha = 1 - q);
        Tween.After(fx, 2.75f, () => Object.Destroy(fx.gameObject));
        var skip = fx.gameObject.AddComponent<Button>();
        skip.transition = Selectable.Transition.None;
        skip.onClick.AddListener(() => { if (!shown) return; anim.Skip(); Object.Destroy(fx.gameObject); });
    }
}
