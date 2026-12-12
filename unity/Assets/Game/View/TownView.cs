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
    bool baking;

    public static TownView Build(RectTransform mainLayer, Town town)
    {
        var r = Ui.Node(mainLayer, 0, 0, 390, 844, "npcs");
        var v = r.gameObject.AddComponent<TownView>();
        v.town = town;
        return v;
    }

    void Update()
    {
        town.Tick(Time.deltaTime, Game.I.P.Save.bought.Count);
        if (town.Baking > 0 != baking) { baking = !baking; Game.I.Main.FoxBake(baking); }   // 맨 앞 주민에게 건넬 붕어빵을 굽는 1.1초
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
        int i = 0;
        foreach (var n in town.Npcs.OrderBy(n => n.Y)) views[n].Root.SetSiblingIndex(i++);   // 가까운(아래) 주민이 위에 (z-index: y)
    }
}

// 주민 하나: 발 위치가 피벗(바닥 가운데). 몸만 좌우로 뒤집고 머리 위 표시는 그대로
class NpcView
{
    public readonly RectTransform Root;
    readonly RectTransform body;
    readonly RawImage pic, steam;
    readonly Npc n;
    readonly float w;
    RectTransform emo;
    CanvasGroup emoAlpha;
    string pose, emoKind;
    float hop = -1;   // 탭하면 톡 (지난 초)

    public NpcView(Transform layer, Town town, Npc n)
    {
        this.n = n;
        w = Town.W[n.Animal];
        Root = Ui.Node(layer, 0, 0, w, 70, "npc-" + n.Animal);
        Root.pivot = new Vector2(.5f, 0);
        body = Ui.Center(Root, w / 2, 35, w, 70, 0, "bd");
        pic = Ui.Img(body, GameRes.Resident(n.Animal, n.Pose), 0, 0, w, 70);
        pose = n.Pose;
        pic.raycastTarget = true;
        pic.gameObject.AddComponent<NpcTap>().Down = () => { town.Poke(n); hop = 0; Sound.Sfx("tap"); };
        steam = Ui.Img(body, "ui/baking/fx_steam", .62f * w, .08f * 70, 12, 20);
    }

    public void Place()
    {
        if (n.Pose != pose) { pose = n.Pose; pic.texture = Art.Tex(GameRes.Resident(n.Animal, pose)); }
        steam.enabled = pose == "eat" && steam.texture;
        body.localScale = new Vector3(n.Dir < 0 ? -1 : 1, 1, 1);
        float y = n.Y + (pose == "walk2" ? -2 : 0);
        if (hop >= 0)
        {
            hop += Time.deltaTime;
            y += hop < .13f ? -10 * hop / .13f : hop < .26f ? -10 * (1 - (hop - .13f) / .13f) : 0;
            if (hop >= .26f) hop = -1;
        }
        Root.anchoredPosition = new Vector2(n.X, -y);
        Root.localScale = Vector3.one * Town.Scale(n.Y);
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
