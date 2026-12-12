// 그림 · 글꼴 불러오기. 경로 = 프로토타입 A('…')의 '…' (Resources/art/ 아래, 확장자 없이)
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

[AutoStaticsCleanup]   // Play마다 비움: 그 사이 넣은 그림이 보이고, 여전히 없으면 다시 경고
public static partial class Art
{
    static readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
    static readonly Dictionary<string, Sprite> sliced = new Dictionary<string, Sprite>();
    static readonly Dictionary<string, Sprite> border9 = new Dictionary<string, Sprite>();
    static Dictionary<string, Vector4> borders;
    static Font font;

    public static Font Font => font ? font : (font = Resources.Load<Font>("fonts/Jua-Regular"));

    // 없으면 경로를 한 번만 경고하고 null (게임은 계속)
    public static Texture2D Tex(string path)
    {
        if (tex.TryGetValue(path, out var t)) return t;
        t = Resources.Load<Texture2D>("art/" + path);
        if (t == null) Debug.LogWarning("그림 없음: Resources/art/" + path);
        return tex[path] = t;
    }

    // 3배 그림이라 pixelsPerUnit 300 (캔버스 기준 100) → 테두리가 1배 크기로 그려짐
    public static Sprite Sliced(string name)
    {
        if (sliced.TryGetValue(name, out var s) && s) return s;
        var t = Tex("ui/gen/" + name);
        if (t == null) return null;
        if (borders == null) borders = LoadBorders();
        borders.TryGetValue(name, out var b);
        return sliced[name] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 300, 0, SpriteMeshType.FullRect, b);
    }

    // CSS border-image용: 네 변을 slice px로 자르고, 그 slice가 화면에서 border px가 되게 pixelsPerUnit을 맞춤 (캔버스 100 기준)
    public static Sprite Border(string path, int slice, float border) => Border(path, Vector4.one * slice, border);

    // 네 변이 다른 slice (왼, 아래, 오른, 위 그림 px): 위 변이 화면에서 top px, 나머지 변은 같은 비율
    public static Sprite Border(string path, Vector4 slice, float top)
    {
        var key = path + "|" + slice + "|" + top;
        if (border9.TryGetValue(key, out var s) && s) return s;
        var t = Tex(path);
        if (t == null) return null;
        return border9[key] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f * slice.w / top, 0, SpriteMeshType.FullRect, slice);
    }

    // borders.json = {"이름": [왼, 아래, 오른, 위]} (JsonUtility는 사전을 못 읽어서 직접)
    static Dictionary<string, Vector4> LoadBorders()
    {
        var d = new Dictionary<string, Vector4>();
        var j = Resources.Load<TextAsset>("art/ui/gen/borders");
        if (j == null) { Debug.LogWarning("그림 없음: Resources/art/ui/gen/borders.json"); return d; }
        foreach (Match m in Regex.Matches(j.text, @"""(\w+)"":\s*\[\s*(\d+),\s*(\d+),\s*(\d+),\s*(\d+)\s*\]"))
            d[m.Groups[1].Value] = new Vector4(int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), int.Parse(m.Groups[4].Value), int.Parse(m.Groups[5].Value));
        return d;
    }
}
