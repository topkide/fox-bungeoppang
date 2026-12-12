// 시작점: 씬에 아무것도 놓지 않아도 Play만 누르면 캔버스 · 무대 · 화면을 코드로 만든다 (프로토타입이 HTML을 그리듯)
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[AutoStaticsCleanup]   // 이 프로젝트는 Play 때 도메인 리로드를 끔 → I를 Play마다 비움
public partial class Game : MonoBehaviour
{
    public static Game I;
    [System.NonSerialized] public Progress P;   // 저장은 Store가 PlayerPrefs로
    public RectTransform Stage, MainLayer, PopLayer;
    [System.NonSerialized] public MainScreen Main;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (I != null) return;
        var go = new GameObject("Game");
        DontDestroyOnLoad(go);
        go.AddComponent<Game>();
    }

    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        P = new Progress(Store.Load());

        var cam = Camera.main;
        if (cam) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Ui.Hex("#e9dcf4"); }

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
            DontDestroyOnLoad(es);
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        // 화면 맞춤 = 프로토타입 fit(): 390 × 844를 작은 쪽에 맞추고 남는 곳은 카메라 배경색
        var cgo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform, false);
        cgo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = cgo.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(390, 844);
        sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        Stage = (RectTransform)new GameObject("Stage", typeof(RectTransform)).transform;
        Stage.SetParent(cgo.transform, false);
        Stage.sizeDelta = new Vector2(390, 844);   // 앵커 · 피벗 기본값이 가운데
        var bg = Stage.gameObject.AddComponent<Image>();
        bg.color = Ui.Hex("#efe1f8");
        bg.raycastTarget = false;
        Stage.gameObject.AddComponent<RectMask2D>();
        MainLayer = Ui.Node(Stage, 0, 0, 390, 844, "Main");
        PopLayer = Ui.Node(Stage, 0, 0, 390, 844, "Pop");

        Sound.Init(gameObject);
        Sound.UpdateBgm();
        Main = new MainScreen();
        Main.Render();
    }

    public void Persist() => Store.Save(P.Save);

    // 돈 · 강화가 바뀐 뒤: 저장 → 메인 화면 → 강화 팝업이 열려 있으면 그것도 다시 (프로토타입 buy())
    public void Refresh()
    {
        Persist();
        Main.Render();
        if (Popups.IsOpen("up")) Popups.Upgrades();
    }
}
