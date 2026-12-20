// 메인 화면 주민 그리기 (프로토타입 .npc · place · emote). 규칙 · 움직임은 Core/Town
// 메인 층 아래에 한 번만 만들고 MainScreen.Render가 지우지 않음 → 강화를 사서 다시 그려도 주민은 이어서 걸음
// 메인 층이 꺼지면(굽기 화면) Update가 안 돌아서 주민도 그 자리에 멈춤
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TownView : MonoBehaviour
{
    Town town;
    readonly Dictionary<Npc, NpcView> views = new Dictionary<Npc, NpcView>();
    readonly List<RectTransform> props = new List<RectTransform>();   // 지금까지 보여 준 광장 구조물 (Town.Props 순서)
    bool baking, started;

    public static TownView Build(RectTransform mainLayer, Town town)
    {
        var r = Ui.Node(mainLayer, 0, 0, 390, 844, "npcs");
        var v = r.gameObject.AddComponent<TownView>();
        v.town = town;
        town.Sold = v.Sold;
        return v;
    }

    void Update()
    {
        town.P = Game.I.P;   // 지역을 옮기면 바뀜
        town.Tick(Time.deltaTime, Game.I.P.Save.bought.Count);
        // 여우 굽기: 건네기 BakeLen초 전, 맨 앞 주민이 서 있으면 시작 → 끝나는 순간 ServeFront (주민이 받아 감)
        if (!baking && town.ServeIn <= MainScreen.BakeLen && town.FrontReady) baking = true;
        else if (baking && town.ServeIn > MainScreen.BakeLen) baking = false;   // 건넨 뒤 다음 차례로 넘어감
        Game.I.Main.FoxBake(baking ? MainScreen.BakeLen - town.ServeIn : -1);
        foreach (var gone in views.Keys.Where(n => !town.Npcs.Contains(n)).ToList())
        {
            Destroy(views[gone].Root.gameObject);
            views.Remove(gone);
        }
        foreach (var n in town.Npcs)
        {
            if (!views.TryGetValue(n, out var v)) views[n] = v = new NpcView(transform, town, n);
            v.Place();
        }
        Props();
        // 가까운(아래)이 위에 (z-index: y): 주민과 구조물을 바닥 y로 함께. 반짝이 같은 나머지는 맨 위
        int i = 0;
        foreach (var r in town.Npcs.Select(n => (y: town.SortY(n), r: views[n].Root)).Concat(props.Select((r, k) => (y: Town.Props[k].y, r))).OrderBy(e => e.y).Select(e => e.r))
            r.SetSiblingIndex(i++);
    }

    // 진열장에서 하나 팔림 (보드 ③): 바로 저장. 맨 앞 붕어빵이 0.2초 동안 작아지며 사라짐 → 진열장 다시 그림 · 동전 + 초록 '+값'이 0.8초 위로 떠오르며 사라짐 · 위 돈 칸이 셈 · coin
    static readonly Color Green = Ui.Hex("#4f9a2e");
    void Sold(string key, int price)
    {
        Game.I.Persist();
        if (Popups.IsOpen("up")) Popups.Upgrades();   // 강화 팝업의 돈 · 살 수 있는지 (보던 자리 그대로)
        var main = Game.I.Main;
        var fx = Ui.Node(Game.I.MainLayer, 0, 0, 390, 844, "case-sold");   // 메인 맨 위 (동전이 ×2 버튼 위로). 메인을 다시 그리면 같이 지워짐
        var anim = fx.gameObject.AddComponent<ReceiptAnim>();
        if (main.Case && main.Case.Find("c0") is RectTransform first) Tween.Keys(first, .2f, Vector2.one, Vector2.zero);
        Tween.After(fx, .2f, main.DrawCase);

        var at = new Vector2(140, 256);   // 노점 쟁반 위에서 떠오름
        var pop = Ui.Node(fx, at.x, at.y, 120, 22, "coin");
        var cg = pop.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        Ui.Img(pop, "ui/icons/icon_coin", 0, 1, 20, 20);
        Ui.Outline(Ui.Txt(pop, "+" + Names.Won(price), 23, 2, 97, 18, TextAnchor.MiddleLeft, Green), Ui.Cream);
        anim.Track(0, 1, t => { float q = Mathf.Clamp01((t - .2f) / .8f); pop.anchoredPosition = new Vector2(at.x, -(at.y - 30 * q)); cg.alpha = t < .2f ? 0 : q < .6f ? 1 : 1 - (q - .6f) / .4f; });   // Track은 바로 한 번 부르므로 0초부터 (0.2초까지 숨김)

        int after = Game.I.P.Save.money, before = after - price;
        anim.Sfx(.2f, "coin");
        anim.Track(.2f, .45f, q => { if (main.Money) main.Money.text = Names.Won(Mathf.RoundToInt(Mathf.Lerp(before, after, q))); });
        Tween.After(fx, 1.1f, () => Destroy(fx.gameObject));
        if (Game.I.Tut.Step?.Next == "caseSold") Tween.After((RectTransform)transform, 1.1f, TutSold);
    }

    // ⑩ 쟁반: 동전을 보고 여우 말(3.4초)을 다 들은 뒤 강화 안내로 (첫 판매는 1초 뒤라 말이 끊기지 않게)
    void TutSold()
    {
        if (Sound.Speaking) Tween.After((RectTransform)transform, .2f, TutSold);
        else Game.I.Tut.On("caseSold");
    }

    // 강화 개수만큼 구조물. 처음(앱을 켬)엔 그냥 두고, 그 뒤 새로 생기면 메인 화면이 보일 때(팝업 · 강화 연출이 없을 때) 하나씩 톡
    void Props()
    {
        int want = Town.PropCount(Game.I.P.Save.bought.Count);
        while (props.Count > want) { Destroy(props[props.Count - 1].gameObject); props.RemoveAt(props.Count - 1); }   // 처음부터 다시
        if (props.Count == want) { started = true; return; }
        if (started && (Popups.IsOpen("up") || UpgradeFx.Busy)) return;
        var p = Town.Props[props.Count];
        float s = Town.Scale(p.y);
        var r = Ui.Img(transform, "props/town/" + p.pic, 0, 0, p.w, p.h).rectTransform;
        r.pivot = new Vector2(.5f, 0);   // 바닥 가운데
        r.anchoredPosition = new Vector2(p.x, -p.y);
        r.localScale = Vector3.one * s;
        props.Add(r);
        if (!started) return;
        var fx = Ui.Node(transform, 0, 0, 390, 844, "prop-pop");
        var anim = fx.gameObject.AddComponent<ReceiptAnim>();
        anim.Track(0, .35f, q => r.localScale = Vector3.one * s * (q < .6f ? Mathf.Lerp(0, 1.15f, q / .6f) : Mathf.Lerp(1.15f, 1, (q - .6f) / .4f)));
        UpgradeFx.Sparkles(fx, anim, new Vector2(p.x, p.y - p.h * s / 2), 0);
        Tween.After(fx, .6f, () => Destroy(fx.gameObject));
        Sound.Sfx("unlock");
    }
}

// 주민 하나: 발 위치가 피벗(바닥 가운데). 몸만 좌우로 뒤집고 머리 위 표시는 그대로
class NpcView
{
    public readonly RectTransform Root;
    readonly RectTransform body;
    readonly RawImage pic;
    readonly Npc n;
    readonly Town town;
    readonly float w;
    RectTransform emo;
    CanvasGroup emoAlpha;
    string pose, emoKind;
    float hop = -1;   // 탭하면 톡 (지난 초)

    public NpcView(Transform layer, Town town, Npc n)
    {
        this.n = n;
        this.town = town;
        w = Town.W[n.Animal];
        Root = Ui.Node(layer, 0, 0, w, 70, "npc-" + n.Animal);
        Root.pivot = new Vector2(.5f, 0);
        body = Ui.Center(Root, w / 2, 35, w, 70, 0, "bd");
        pic = Ui.Img(body, GameRes.Resident(n.Animal, n.Pose), 0, 0, w, 70);
        pose = n.Pose;
        pic.raycastTarget = true;
        pic.gameObject.AddComponent<NpcTap>().Down = () => { town.Poke(n); hop = 0; Sound.Sfx("tap"); };
    }

    public void Place()
    {
        if (n.Pose != pose)
        {
            pose = n.Pose;
            pic.texture = Art.Tex(GameRes.Resident(n.Animal, pose));
            // 앉은 그림은 크기가 달라서 그림 px ÷ 3, 아래 가운데를 발 위치에 (서 있는 그림은 w × 70)
            var sz = pose.StartsWith("sit_") && pic.texture ? new Vector2(pic.texture.width, pic.texture.height) / 3 : new Vector2(w, 70);
            body.sizeDelta = pic.rectTransform.sizeDelta = sz;
            body.anchoredPosition = new Vector2(w / 2, -(70 - sz.y / 2));
        }
        body.localScale = new Vector3(n.Dir < 0 ? -1 : 1, 1, 1);
        float y = n.Y + (pose == "walk2" ? -2 : 0);
        if (hop >= 0)
        {
            hop += Time.deltaTime;
            y += hop < .13f ? -10 * hop / .13f : hop < .26f ? -10 * (1 - (hop - .13f) / .13f) : 0;
            if (hop >= .26f) hop = -1;
        }
        Root.anchoredPosition = new Vector2(n.X, -y);
        Root.localScale = Vector3.one * town.ScaleOf(n);
        Emote();
    }

    // 하트: 1.4초 동안 톡 커졌다가 위로 사라짐 (@keyframes emo, 칸 사이 선형) / 주문: 붕어빵 말풍선 (움직임 없음)
    void Emote()
    {
        if (n.Emo != emoKind)
        {
            if (emo) Object.Destroy(emo.gameObject);
            emo = null;
            emoKind = n.Emo;
            if (emoKind == "heart")
            {
                emo = Ui.Center(Root, w / 2, -13, 26, 26, 0, "emo");
                Ui.Img(emo, "ui/common/ui_heart", 0, 0, 26, 26);
                emoAlpha = emo.gameObject.AddComponent<CanvasGroup>();
                emoAlpha.blocksRaycasts = false;
            }
            else if (emoKind == "want")
            {
                emo = Ui.Node(Root, w / 2 - 17, -32, 34, 28, "emo want");
                Ui.Sliced(emo, "want", 0, 0, 34, 28);
                Ui.Bung(emo, "flour", new[] { "redbean" }, 26, 3, 2);
            }
        }
        if (emoKind != "heart") return;
        float p = Mathf.Clamp01(n.EmoT / 1.4f);
        float s = p < .15f ? 1.15f * p / .15f : p < .3f ? 1.15f - .15f * (p - .15f) / .15f : 1;
        float a = p < .15f ? p / .15f : p < .8f ? 1 : 1 - (p - .8f) / .2f;
        float up = p < .8f ? 8 * p / .8f : 8 + 6 * (p - .8f) / .2f;
        emo.localScale = Vector3.one * s;
        emo.anchoredPosition = new Vector2(w / 2, 13 + up);
        emoAlpha.alpha = a;
    }
}

public class NpcTap : MonoBehaviour, IPointerDownHandler
{
    public System.Action Down;
    public void OnPointerDown(PointerEventData e) => Down?.Invoke();
}
