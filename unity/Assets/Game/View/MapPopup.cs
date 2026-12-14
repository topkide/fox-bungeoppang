// 지도 화면 (docs/dev/2026-12-14-map-classic.md): 화면 전체 — 위 바 · 리본 제목 · 엽서 지도(지역 표시 4종) · 아래 판 [다음 지역] / [지난 지역] 탭
// 이사 · 다시 가기는 로딩 화면을 거쳐 새 지역으로 (docs/dev/2026-12-14-region-loading.md)
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public static partial class Popups
{
    static readonly Color MapOk = Ui.Hex("#4f9a2e"), MapSub = Ui.Hex("#7a5a40"), MapOff = Ui.Hex("#d9c7b0"), MapBrown = Ui.Hex("#6b3f2a");
    const float BoxX = 30, BoxW = 330, BoxTop = 348, BoxBottom = 762;   // 아래 판(16, 334, 358, 446) 안쪽 14, 아래 18
    static readonly Vector2[] Spots = { new Vector2(.131f, .789f), new Vector2(.406f, .547f), new Vector2(.663f, .326f), new Vector2(.894f, .158f) };   // 엽서 그림 기준 비율 (Sub:Map 순서)

    public static void Map() => Map(false);

    static void Map(bool past)
    {
        var p = Game.I.P;
        var root = Open("map");

        // 위 바: 돈 칸 · 보석 칸 (이사 보석이 여기로 날아옴) · 닫기
        Ui.Part(root, "ui_counter_pill", 12, 10, 118, 34);
        Ui.Img(root, "ui/icons/icon_coin", 18, 16, 22, 22);
        Ui.Txt(root, Names.Won(p.Save.money), 42, 18.5f, 76, 17, TextAnchor.MiddleRight);
        Ui.Part(root, "ui_counter_pill", 138, 10, 80, 34);
        Ui.Img(root, "ui/icons/icon_gem", 144, 16, 24, 22);
        Ui.Txt(root, p.Save.gems.ToString(), 170, 18.5f, 38, 17, TextAnchor.MiddleRight).name = "map-gems";
        var x = Ui.Btn(root, 334, 8, 44, 44, Close).transform;
        Ui.Sliced(x, "x_btn", 0, 0, 44, 47);

        Ui.Img(root, "ui/common/ui_ribbon_red", 115, 56, 160, 60);
        Ui.Outline(Ui.Txt(root, "지도", 115, 66, 160, 28, TextAnchor.MiddleCenter, Ui.Cream), Ui.Hex("#8a2a26"));

        // 엽서 지도 (−1.5° 기울임) + 오른쪽 위 우표, 지역 표시는 그림 위에 엔진이
        var card = Ui.Center(root, 195, 222, 346, 196, -1.5f, "postcard");
        Ui.Part(card, "ui_panel_next_upgrade", 0, 0, 346, 196, 22);   // 큰 판 테두리는 굽기 화면 판과 같은 22
        Ui.Img(card, "ui/map/map_postcard", 10, 10, 326, 176);
        Ui.Img(Ui.Center(card, 335, 7.5f, 46, 43, 8, "stamp"), "ui/map/map_stamp", 0, 0, 46, 43);
        for (int i = 0; i < Config.Map.Length && i < Spots.Length; i++)
            Spot(card, Config.Map[i].id, Config.Map[i].name, 10 + 326 * Spots[i].x, 10 + 176 * Spots[i].y);

        Ui.Part(root, "ui_panel_next_upgrade", 16, 334, 358, 446, 22);
        if (past) Past(root); else Next(root);
        Tab(root, 22, "다음 지역", !past, () => Map(false));
        Tab(root, 198, "지난 지역", past, () => Map(true));
    }

    // 지도 위 표시: 지금 여기(여우 얼굴) · 다음 지역(누르면 [다음 지역] 탭) · 가 본 지역(누르면 [가기]) · 잠김 · 준비 중
    static void Spot(Transform card, string id, string name, float cx, float cy)
    {
        var p = Game.I.P;
        bool here = id == Config.Region, seen = !here && p.Save.Find(id) != null, next = !here && !seen && id == p.NextRegion && p.NextReady;
        if (here) HereMark(card, cx, cy);
        else
        {
            float d = next ? 36 : 28;
            var at = seen || next ? Ui.Btn(card, cx - 22, cy - 22, 44, 44, seen ? () => Go(id) : (Action)(() => Map(false))).transform : card;   // 누르는 칸은 44
            float ox = at == card ? cx - d / 2 : 22 - d / 2, oy = at == card ? cy - d / 2 : 22 - d / 2;
            Ui.Img(at, "ui/map/" + (next ? "map_next" : seen ? "map_visited" : "map_locked"), ox, oy, d, d);
        }
        Ui.Outline(Ui.Txt(card, name, cx - 50, cy + 17, 100, 13, TextAnchor.MiddleCenter, here || seen || next ? Ui.Ink : Ui.Hex("#7c7480")), Ui.Hex("#eef2f8"));
    }

    // '지금 여기': 주황 고리 36 + 가운데 지름 22에 여우 얼굴 (튜토리얼 말풍선 얼굴과 같은 자르기). 로딩 길 카드도 씀
    internal static RectTransform HereMark(Transform p, float cx, float cy)
    {
        var m = Ui.Center(p, cx, cy, 36, 36, 0, "here");
        Ui.Img(m, "ui/map/map_here", 0, 0, 36, 36);
        var face = Ui.Disc(m, 7, 7, 22, Ui.Hex("#ffe8c4"));
        face.gameObject.AddComponent<Mask>();
        const float k = 22 / 58f;
        Ui.Img(face.transform, "characters/fox/frames/char_fox_idle_strip", -11 * k, 5 * k, 80 * k, 80 * k).uvRect = new Rect(0, 0, .25f, 1);
        return m;
    }

    // 아래 탭: 고른 탭은 6 올려 판에 붙임
    static void Tab(Transform root, float x, string s, bool on, Action pick)
    {
        float y = on ? 774 : 780, h = on ? 50 : 46;
        var b = Ui.Btn(root, x, y, 170, h, on ? null : pick, false, on ? null : "tap").transform;
        Ui.Part(b, on ? "ui_tab_on" : "ui_tab_off", 0, 0, 170, h);
        Ui.Txt(b, s, 0, (on ? 6 : 0) + 12, 170, 17, TextAnchor.MiddleCenter, on ? Ui.Ink : Ui.Hex("#5a4028"));
    }

    // 판 맨 위 진갈색 띠 (가운데, 최소 폭 180) → 띠 아래 y
    static float Band(Transform root, string s)
    {
        float w = Mathf.Max(180, Ui.Width(s, 16) + 48);
        Ui.Part(root, "ui_map_title_bar", 195 - w / 2, BoxTop, w, 32);
        Ui.Txt(root, s, 195 - w / 2, BoxTop + 7, w, 16, TextAnchor.MiddleCenter, Ui.Cream);
        return BoxTop + 32 + 8;
    }

    // [다음 지역]: 그 지역 그림 · 조건 4줄 · (판 아래쪽) 선물 줄 + 이사 버튼. 준비 중 · 마지막 지역 · 이미 가 본 지역은 조건 없이
    static void Next(Transform root)
    {
        var p = Game.I.P;
        string id = p.NextRegion, name = Config.Map.FirstOrDefault(m => m.id == id).name;
        float y = Band(root, id == null ? "다음 지역" : "다음 지역 · " + name);
        bool ready = p.NextReady, seen = ready && p.Save.Find(id) != null;
        Picture(root, id, BoxX, y, BoxW, 62, 12, 3, ready);
        y += 62 + 8;
        if (!ready) { Ui.Txt(root, "준비 중이에요", BoxX, y + 40, BoxW, 20, TextAnchor.MiddleCenter, MapSub); return; }
        if (seen)   // 처음 이사 선물은 이미 받음: [지난 지역]의 [가기]와 같음
        {
            Ui.Txt(root, "가 본 지역이에요", BoxX, y + 40, BoxW, 20, TextAnchor.MiddleCenter, MapSub);
            var g = Ui.Btn(root, BoxX, BoxBottom - 56, BoxW, 56, () => Go(id)).transform;
            Ui.Part(g, "ui_btn_green_normal", 0, 0, BoxW, 56);
            Ui.Outline(Ui.Txt(g, name + Ro(name) + " 가기", 0, 14, BoxW, 22, TextAnchor.MiddleCenter, Ui.Cream), Ui.ShGreen);
            return;
        }

        // 조건 4줄 (지금 지역 값). 평론가는 셋을 다 채우면 다음 영업부터 옴
        var here = p.Save.Here;
        int menus = p.UnlockedMenus().Count;
        var counts = new[] { menus + " / " + Config.MenuIds.Length, here.stars + " / " + Config.NextRegionStars, Names.Won(p.Save.money) + " / " + Names.Won(Config.NextRegionGoal) };
        float rightW = Mathf.Max(74, counts.Max(c => Ui.Width(c, 14)) + 4);
        Cond(root, y, GameRes.Body(Config.Menu[Config.MenuIds[0]].Batter), "붕어빵 모두 열기", menus / (float)Config.MenuIds.Length, p.AllMenus, counts[0], rightW);
        Cond(root, y + 48, "ui/map/icon_star", "명성 별", here.stars / (float)Config.NextRegionStars, p.StarsOk, counts[1], rightW);
        Cond(root, y + 96, "ui/icons/icon_coin", "가진 돈", p.Save.money / (float)Config.NextRegionGoal, p.MoneyOk, counts[2], rightW);
        var row = Ui.Part(root, "ui_row_card", BoxX, y + 144, BoxW, 44).transform;   // 평론가: 막대 없음
        Ui.Contain(row, "ui/map/icon_critic", 8, 6, 32, 32);
        Ui.Txt(row, "평론가 손님", 48, 13, 150, 15);
        if (here.critic)
        {
            Ui.Img(row, "ui/map/icon_check", BoxW - 12 - 24, 9, 24, 24);
            Ui.Txt(row, "합격", BoxW - 12 - 24 - 4 - 60, 14, 60, 14, TextAnchor.MiddleRight, MapSub);
        }
        else
        {
            string s = p.CriticDue ? "오는 중" : "셋 다 채우면";
            Ui.Txt(row, s, BoxW - 12 - 120, 14, 120, 14, TextAnchor.MiddleRight, MapSub);
            if (!p.CriticDue) Ui.Contain(row, "ui/map/icon_lock", BoxW - 12 - Ui.Width(s, 14) - 4 - 16, 12, 16, 20);
        }

        // 선물 줄 (이사할 수 있기 전에도 늘 보임) + 이사 버튼: 판 아래쪽에 붙임
        const float by = BoxBottom - 56, gy = by - 8 - 25;
        Ui.Contain(root, "ui/map/icon_gift", BoxX + 4, gy, 25, 25);
        Ui.Txt(root, "처음 이사 선물", BoxX + 36, gy + 5, 150, 15, TextAnchor.MiddleLeft, MapSub);
        var plus = "+" + Config.MoveRewardGem;
        float pw = Ui.Width(plus, 18);
        Ui.Txt(root, plus, BoxX + BoxW - 6 - pw, gy + 3.5f, pw + 6, 18, TextAnchor.MiddleLeft, MapOk);
        var gem = Ui.Img(root, "ui/icons/icon_gem", BoxX + BoxW - 6 - pw - 4 - 20, gy + 3.5f, 20, 18).rectTransform;
        string label = name + Ro(name) + " 이사하기";
        if (p.CanMove)
        {
            var b = Ui.Btn(root, BoxX, by, BoxW, 56, () => Move(id, name, gem), false, null).transform;
            Ui.Part(b, "ui_btn_orange_normal", 0, 0, BoxW, 56);
            Ui.Outline(Ui.Txt(b, label, 0, 14, BoxW, 22, TextAnchor.MiddleCenter, Ui.Cream), Ui.ShBrown);
            return;
        }
        Ui.Part(root, "ui_btn_gray_disabled", BoxX, by, BoxW, 56);   // 못 누름
        float lx = BoxX + (BoxW - 22 - 6 - Ui.Width(label, 22)) / 2;
        Ui.Contain(root, "ui/map/icon_lock", lx, by + 12, 22, 26);
        Ui.Outline(Ui.Txt(root, label, lx + 28, by + 14, 260, 22, TextAnchor.MiddleLeft, Ui.Cream), Ui.Hex("#7d777c"));
    }

    // 조건 줄 (높이 44): 아이콘 32 · 이름 15 · 막대 16 (메인 위 바와 같은 것, 다 차도 색 그대로) · 오른쪽 'n / m' 또는 체크
    static void Cond(Transform root, float y, string icon, string name, float ratio, bool ok, string count, float rightW)
    {
        var row = Ui.Part(root, "ui_row_card", BoxX, y, BoxW, 44).transform;
        Ui.Contain(row, icon, 8, 6, 32, 32);
        Ui.Txt(row, name, 48, 4, 160, 15);
        float bw = BoxW - 48 - 12 - rightW - 8;
        Ui.Part(row, "ui_progress_frame", 48, 22, bw, 16);
        Ui.Fill9(Ui.Part(row, "ui_progress_fill", 50, 23, bw - 4, 14), bw - 4, ratio);
        if (ok) Ui.Img(row, "ui/map/icon_check", BoxW - 12 - 24, 9, 24, 24);
        else Ui.Txt(row, count, BoxW - 12 - rightW, 14, rightW, 14, TextAnchor.MiddleRight, MapSub);
    }

    // [지난 지역]: 지금 지역을 뺀 가 본 지역 줄 (많으면 밀어서) + 아래 점선 쪽지
    static void Past(Transform root)
    {
        var p = Game.I.P;
        float y = Band(root, "가 본 지역");
        var seen = Config.Map.Where(m => m.id != Config.Region && p.Save.Find(m.id) != null).ToList();
        string mark = seen.Count > 0 ? seen[0].name.Split(' ').Last() : "가 본 지역";
        var lines = Ui.Wrap("키워 둔 가게 · 광장 · 돈이 그대로예요. 구경도 영업도 돼요. 위 지도에서 " + mark + " 표시를 눌러도 가요", 14, BoxW - 36);
        float nh = lines.Count * 20 + 30, ny = BoxBottom - nh;
        Ui.Part(root, "ui_note_card", BoxX, ny, BoxW, nh);
        Ui.Lines(root, lines, BoxX + 18, ny + 14, BoxW - 36, 14, 20, 0, Ui.Hex("#6b4a33"));
        if (seen.Count == 0) { Ui.Txt(root, "아직 가 본 지역이 없어요", BoxX, y + 50, BoxW, 17, TextAnchor.MiddleCenter, MapSub); return; }

        const float rowH = 84;
        float viewH = ny - 8 - y, listH = seen.Count * (rowH + 8) - 8;
        var view = Ui.Node(root, BoxX, y, BoxW, viewH, "scroll");
        view.gameObject.AddComponent<Image>().color = Color.clear;   // 줄 사이를 끌어도 스크롤
        view.gameObject.AddComponent<RectMask2D>();
        var list = Ui.Node(view, 0, 0, BoxW, listH, "list");
        var sr = view.gameObject.AddComponent<ScrollRect>();
        sr.content = list; sr.viewport = view; sr.horizontal = false;
        sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 30;
        for (int i = 0; i < seen.Count; i++) PastRow(list, i * (rowH + 8), seen[i].id, seen[i].name);
    }

    // 가 본 지역 한 줄: 그림 84 × 64 · 이름 19 · '강화 n/m · 별' / 동전 + 돈 13 (한 줄이면 [가기] 밑으로 들어가서 두 줄) · [가기]
    static void PastRow(Transform list, float y, string id, string name)
    {
        var s = Game.I.P.Save.Find(id);
        var row = Ui.Part(list, "ui_row_card", 0, y, BoxW, 84, 14).transform;
        Picture(row, id, 8, 8, 84, 64, 10, 2, true);
        Ui.Txt(row, name, 102, 9, 140, 19);
        var up = "강화 " + s.bought.Count + "/" + (Config.RegionUpgrades.TryGetValue(id, out var total) ? total : 0) + " · ";
        float ux = 102 + Ui.Width(up, 13);
        Ui.Txt(row, up, 102, 37, 140, 13, TextAnchor.MiddleLeft, MapSub);
        Ui.Contain(row, "ui/map/icon_star", ux, 35, 16, 16);
        Ui.Txt(row, s.stars.ToString(), ux + 18, 37, 60, 13, TextAnchor.MiddleLeft, MapSub);
        Ui.Img(row, "ui/icons/icon_coin", 102, 54, 15, 15);
        Ui.Txt(row, Names.Won(s.money), 120, 55, 120, 13, TextAnchor.MiddleLeft, MapSub);
        var go = Ui.Btn(row, BoxW - 8 - 76, 17, 76, 46, () => Go(id)).transform;
        Ui.Part(go, "ui_btn_green_normal", 0, 0, 76, 46);
        Ui.Outline(Ui.Txt(go, "가기", 0, 11, 76, 19, TextAnchor.MiddleCenter, Ui.Cream), Ui.ShGreen);
    }

    // 그 지역 배경을 칸 비율로 잘라 둥근 테(#6b3f2a) 안에 (가운데 · 위쪽 38% 기준). 흐림 = 갈 수 없는 지역. 그림이 없으면 빈 칸
    internal static void Picture(Transform p, string id, float x, float y, float w, float h, float radius, float border, bool bright)
    {
        Ui.Panel9(p, "ui/gen/circle", 48, radius, x, y, w, h).color = MapBrown;
        var clip = Ui.Panel9(p, "ui/gen/circle", 48, radius - border, x + border, y + border, w - 2 * border, h - 2 * border);
        clip.color = MapOff;
        clip.gameObject.AddComponent<Mask>();
        w -= 2 * border; h -= 2 * border;
        var path = id == null ? null : GameRes.Background(id);
        var tex = path == null ? null : bright ? Art.Tex(path) : Resources.Load<Texture2D>("art/" + path);   // 준비 중 지역은 그림이 없어도 경고 없이
        if (tex == null) return;
        var im = Ui.Img(clip.transform, path, 0, 0, w, h);
        im.texture = tex;
        im.enabled = true;
        float want = w / h, cw = tex.width, ch = cw / want;
        if (ch > tex.height) { ch = tex.height; cw = ch * want; }
        float top = Mathf.Clamp(tex.height * .38f - ch / 2, 0, tex.height - ch);
        im.uvRect = new Rect((tex.width - cw) / 2 / tex.width, 1 - (top + ch) / tex.height, cw / tex.width, ch / tex.height);
        if (!bright) im.color = new Color(.8f, .8f, .8f, .45f);
    }

    // 받침이 있으면 '으로' (ㄹ 받침은 '로')
    internal static string Ro(string s)
    {
        char c = s[s.Length - 1];
        if (c < 0xAC00 || c > 0xD7A3) return "로";
        int jong = (c - 0xAC00) % 28;
        return jong == 0 || jong == 8 ? "로" : "으로";
    }

    // [가기] · 지도의 가 본 지역 표시: 지도 닫기 → 로딩 → 그 지역 메인. 저장은 누르자마자
    static void Go(string id)
    {
        string fromId = Config.Region;
        if (Game.I.MoveTo(id) < 0) return;
        Close();
        RegionLoading.Play(fromId, id, Game.I.ShowRegion, null);
    }

    // [이사하기]: ① 보석이 이 화면 위 바 보석 칸으로 → ② 로딩 (다 덮인 뒤 지도를 닫고 새 지역) → ③ 새 지역 메인 위에 엽서 톡. 저장은 누르자마자 (연출 중에 꺼도 선물은 한 번)
    static void Move(string id, string name, RectTransform giftGem)
    {
        var from = UpgradeFx.StageRect(giftGem).center;
        string fromId = Config.Region;
        int before = Game.I.P.Save.gems, gift = Game.I.MoveTo(id);
        if (gift < 0) return;
        var fx = Ui.Node(Game.I.PopLayer, 0, 0, 390, 844, "move-fx");
        fx.gameObject.AddComponent<Image>().color = Color.clear;   // 연출 중엔 뒤를 못 누름
        var anim = fx.gameObject.AddComponent<ReceiptAnim>();

        // ① 보석 6개가 위 바 보석 칸으로, 보석 수를 세면서 늘림
        var to = new Vector2(156, 27);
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

        // ② 로딩: 다 덮인 뒤 지도 · 보석 층을 지우고 새 지역 → ③
        Tween.After(fx, .9f, () => RegionLoading.Play(fromId, id, () => { UnityEngine.Object.Destroy(fx.gameObject); Close(); Game.I.ShowRegion(); }, () => Arrived(id, name)));
    }

    // ③ 새 지역 메인 위에 빛줄기 앞에 새 지역 엽서가 톡 + sfx_unlock → 사라짐 (탭하면 바로)
    static void Arrived(string id, string name)
    {
        var fx = Ui.Node(Game.I.PopLayer, 0, 0, 390, 844, "move-fx");
        fx.gameObject.AddComponent<Image>().color = new Color(30 / 255f, 18 / 255f, 40 / 255f, .62f);
        var anim = fx.gameObject.AddComponent<ReceiptAnim>();
        var rays = Ui.Center(fx, 195, 400, 300, 300, 0, "rays");
        var rim = Ui.Img(rays, "ui/gen/fx_rays", 0, 0, 300, 300);
        anim.Track(0, 1.4f, q => { rays.localEulerAngles = new Vector3(0, 0, -50 * q); rim.color = new Color(1, 1, 1, Mathf.Clamp01(q * 1.4f / .2f)); });
        var card = Ui.Center(fx, 195, 400, 240, 168, 0, "new");
        Ui.Sliced(card, "row", 0, 0, 240, 168);
        Picture(card, id, 12, 12, 216, 112, 10, 3, true);
        Ui.Txt(card, name, 0, 134, 240, 22, TextAnchor.MiddleCenter, Ui.Ink);
        anim.Track(.05f, .4f, q => card.localScale = Vector3.one * ReceiptAnim.Key(q, .6f, 0, 1.15f, 1));
        anim.Sfx(.05f, "unlock");
        UpgradeFx.Sparkles(fx, anim, new Vector2(195, 400), .05f);

        var cg = fx.gameObject.AddComponent<CanvasGroup>();
        anim.Track(1.5f, .35f, q => cg.alpha = 1 - q);
        Tween.After(fx, 1.85f, () => UnityEngine.Object.Destroy(fx.gameObject));
        var skip = fx.gameObject.AddComponent<Button>();
        skip.transition = Selectable.Transition.None;
        skip.onClick.AddListener(() => { anim.Skip(); UnityEngine.Object.Destroy(fx.gameObject); });
    }
}
