// 지역 이동 로딩 (docs/dev/2026-12-14-region-loading.md): 길 배경 한 장이 왼쪽으로 흐르고 여우는 제자리에서 걸음,
// 길 카드에서 여우 표시가 출발 → 도착. 1.6초, 누르기 막음 (건너뛰기 없음)
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public static class RegionLoading
{
    const float Len = 1.6f;

    // PopLayer 맨 위에 그림 → 0.2초 (다 덮인 뒤) swap → 1.6초에 지우고 done
    public static void Play(string fromId, string toId, Action swap, Action done)
    {
        var root = Ui.Node(Game.I.PopLayer, 0, 0, 390, 844, "loading");
        root.gameObject.AddComponent<Image>().color = Color.clear;   // 뒤를 못 누름
        var cg = root.gameObject.AddComponent<CanvasGroup>();
        var anim = root.gameObject.AddComponent<ReceiptAnim>();

        // 배경: 좌우가 이어지는 가로 타일 (.meta wrapU = Repeat). 높이 844에 맞추면 가로 2532, 10초에 한 바퀴
        var bg = Ui.Img(root, "backgrounds/loading/bg_loading_road", 0, 0, 390, 844);
        anim.Track(0, Len, q => bg.uvRect = new Rect(q * Len / 10, 0, 390 / 2532f, 1));

        var shadow = Ui.Node(root, 140, 718, 110, 16, "shadow").gameObject.AddComponent<Image>();
        shadow.sprite = Art.Sliced("circle");
        shadow.color = new Color(0x5a / 255f, 0x3c / 255f, 0x28 / 255f, .18f);
        shadow.raycastTarget = false;
        var fox = Ui.Img(root, "characters/fox/frames/char_fox_walk_strip", 105, 551, 180, 180);   // 발 = 화면 위에서 86% (길 가운데)
        StripAnim.Play(fox, 8, Enumerable.Range(0, 8).ToArray(), new[] { 4, 3, 3, 3, 4, 3, 3, 3 }.Select(n => n / 24f).ToArray());

        // 눈송이 8개: 5~8초에 한 번 위에서 아래로, 왼쪽으로 30 비스듬히 (시작 시각 제각각)
        for (int i = 0; i < 8; i++)
        {
            float d = UnityEngine.Random.Range(3f, 6f), x0 = UnityEngine.Random.Range(10f, 420f), period = UnityEngine.Random.Range(5f, 8f), phase = UnityEngine.Random.value;
            var flake = Ui.Disc(root, x0, 0, d, new Color(1, 1, 1, .9f)).rectTransform;
            anim.Track(0, Len, q =>
            {
                float f = (q * Len / period + phase) % 1;
                flake.anchoredPosition = new Vector2(x0 - 30 * f, -(f * (844 + 2 * d) - d));
            });
        }

        // 길 카드: 출발 · 도착 동그라미 사이 위로 살짝 휜 점선, 여우 표시가 그 위를 지나감
        var card = Ui.Part(root, "ui_panel_next_upgrade", 30, 170, 330, 150, 22).transform;   // 큰 판 테두리는 굽기 화면 판과 같은 22
        Stop(card, fromId, 70);
        Stop(card, toId, 260);
        Vector2 a = new Vector2(104, 66), b = new Vector2(226, 66), c = new Vector2(165, 66 - 26);   // 가운데가 13 위
        Vector2 Road(float q) => (1 - q) * (1 - q) * a + 2 * (1 - q) * q * c + q * q * b;
        const int gaps = 10;   // 길이 약 125 → 12 간격
        for (int i = 1; i < gaps; i++)
        {
            var pt = Road(i / (float)gaps);
            Ui.Disc(card, pt.x - 2.5f, pt.y - 2.5f, 5, Ui.Hex("#a0704a"));
        }
        var mark = Popups.HereMark(card, a.x, a.y);
        anim.Track(.2f, 1.2f, q => { var pt = Road(Mathf.SmoothStep(0, 1, q)); mark.anchoredPosition = new Vector2(pt.x, -pt.y); });

        string name = Name(toId);
        Ui.Outline(Ui.Txt(root, name + Popups.Ro(name) + " 가는 중", 0, 344, 390, 24, TextAnchor.MiddleCenter, Ui.Cream), Ui.Hex("#6b3f2a"));

        anim.Track(0, .2f, q => cg.alpha = q);
        Tween.After(root, .2f, () => { swap?.Invoke(); root.SetAsLastSibling(); });
        anim.Track(Len - .2f, .2f, q => cg.alpha = 1 - q);
        Tween.After(root, Len, () => { UnityEngine.Object.Destroy(root.gameObject); done?.Invoke(); });
    }

    // 지역 동그라미 (지름 68, 테두리 4, 그 지역 배경을 잘라 넣음) + 아래 이름
    static void Stop(Transform card, string id, float cx)
    {
        Popups.Picture(card, id, cx - 34, 32, 68, 68, 34, 4, true);
        Ui.Txt(card, Name(id), cx - 60, 103, 120, 15, TextAnchor.MiddleCenter, Ui.Ink);
    }

    static string Name(string id) => Config.Map.FirstOrDefault(m => m.id == id).name ?? id;
}
