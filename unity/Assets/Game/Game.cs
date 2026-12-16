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
    public RectTransform Stage, MainLayer, PopLayer, BakeLayer;
    [System.NonSerialized] public MainScreen Main;
    [System.NonSerialized] public Town Town;          // 메인 화면 주민 (메인 층에 한 번만)
    [System.NonSerialized] public TownView TownView;
    [System.NonSerialized] public Day Today;        // 굽는 중이면 그날 영업, 메인이면 null
    [System.NonSerialized] public BakeScreen Bake;
    [System.NonSerialized] public TutorialLayer TutLayer;
    Tutorial tut;
    public Tutorial Tut => tut != null && tut.Save == P.Save ? tut : (tut = new Tutorial(P.Save));   // 처음부터 다시(새 저장)면 새로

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
        LoadSaveRegion();   // 앱을 켜면 마지막 지역으로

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
        Town = new Town();
        TownView = TownView.Build(MainLayer, Town);

        Sound.Init(gameObject);
        Sound.UpdateBgm();
        Main = new MainScreen();
        Main.Render();
        First = new FirstRun(Stage, () => { First = null; ShowTutorial(); });   // 로딩 · 약관 · 로그인을 맨 위에 덮고, 끝나면 튜토리얼
    }

    [System.NonSerialized] public FirstRun First;   // 첫 실행 층이 있는 동안 (배너 · 튜토리얼 안 보임)

    // 첫 튜토리얼이 남았으면 안내 층 (끝나면 층이 스스로 사라짐)
    void ShowTutorial()
    {
        if (First == null && Tut.Active && !TutLayer) TutLayer = TutorialLayer.Build(Stage);
    }

    public void Persist() => Store.Save(P.Save);

    // 저장의 지역(region)으로 수치 · 리소스를 맞춤 (앱을 켤 때 · 처음부터 다시). 못 읽으면(시트 오류) 기본값 지역으로
    public void LoadSaveRegion()
    {
        if (P.Save.region != Config.Region && !GameDataBoot.Load(P.Save.region)) P.Save.region = Config.Region;
        _ = P.Save.Here;
    }

    // 지도에서 지역 바꾸기 (메인에서만): 그 지역 수치 · 리소스를 다시 읽고 저장. 처음 가는 지역이면 보석 선물을 돌려줌, 못 가면 -1
    // 화면은 ShowRegion이 (이사 연출은 보석이 날아간 뒤에)
    public int MoveTo(string id)
    {
        if (Today != null || Tut.Locks || id == Config.Region) return -1;
        int gift = P.Gift(id);
        Persist();
        if (!GameDataBoot.Load(id)) { GameDataBoot.Load(P.Save.region); return -1; }
        P.Arrive(gift);
        Persist();
        return gift;
    }

    // 지금 지역으로 메인을 새로: 광장 · 주민 · 배경음악 · 배경 · 돈
    public void ShowRegion()
    {
        if (TownView) Destroy(TownView.gameObject);
        Town = new Town();
        TownView = TownView.Build(MainLayer, Town);
        Sound.UpdateBgm();
        Refresh();
    }

    // 화면 좌표(픽셀, 왼쪽 아래 0) → 무대 px (왼쪽 위 0,0, 아래로 +)
    public static Vector2 ToStage(Vector2 screen)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(I.Stage, screen, null, out var p);
        return new Vector2(p.x + 195, 422 - p.y);
    }

    // ToStage의 반대: 무대 px (왼쪽 위 0,0, 아래로 +) → 화면 좌표
    public static Vector2 ToScreen(Vector2 stage) =>
        RectTransformUtility.WorldToScreenPoint(null, I.Stage.TransformPoint(new Vector3(stage.x - 195, 422 - stage.y, 0)));

    // 한 프레임: 하루 영업을 진행하고 굽기 화면을 맞춤 (프로토타입 frame())
    void Update()
    {
        AdsTick();
        if (Today == null) return;
        var done = Today.Advance(Time.deltaTime);
        Bake.Tick(done);
        if (Today.Closed && !Today.Over) FinishDay();
    }

    // 배너 (메인이 보이고 · 덮은 것이 없고 · 광고 제거를 안 샀고 · 첫 튜토리얼이 끝났을 때) + 메인 위 UI를 BannerH만큼 내림 · [×2] · 광고 보상 팝업 남은 시간
    void AdsTick()
    {
        bool main = Today == null && MainLayer.gameObject.activeSelf;
        Pay.Banner(main && First == null && !Popups.Covered && !P.NoAds && P.Save.tutorial >= Tutorial.Done);
        if (Main != null && Main.Top)
        {
            var at = new Vector2(0, -Pay.BannerH);
            if (Main.Top.anchoredPosition != at) Main.Top.anchoredPosition = at;
            if (main) Main.TickBoost();
        }
        Popups.TickBoost();
    }

    // 하루 끝 (시간 끝나고 손님이 다 떠남 · 영업 마치기): 끌던 것을 제자리로 → 남은 것을 못 판 것으로 셈 → 저장 → 영수증. 한 번만
    public void FinishDay()
    {
        if (Today == null || Today.Over) return;
        Bake.Drag.Cancel();
        Sound.Voice(null);   // 굽기 → 영수증: 여우 목소리 끊기
        Today.Finish();
        Today.Tutor?.On("close");   // 튜토리얼 날 끝 → tutorial = 10 (아래에서 저장)
        Persist();
        Popups.Result();
    }

    // 앱이 뒤로 가면 굽는 중엔 일시정지 (돌아왔을 때 다 익어 있지 않게)
    void OnApplicationPause(bool paused)
    {
        if (paused && Today != null && !Today.Paused) Popups.Pause();
    }

    public void StartDay()
    {
        var first = Tut.Active && P.Save.tutorial < Tutorial.DayDone ? Tut : null;   // 첫 영업일 = 튜토리얼 날
        first?.On("enter");
        Today = new Day(P, first);
        MainLayer.gameObject.SetActive(false);
        BakeLayer = Ui.Node(Stage, 0, 0, 390, 844, "Bake");
        PopLayer.SetAsLastSibling();
        Bake = new BakeScreen(Today);
        Bake.Build(BakeLayer);
    }

    public void ShowMain()
    {
        if (BakeLayer) Destroy(BakeLayer.gameObject);
        BakeLayer = null;
        Today = null;
        Bake = null;
        MainLayer.gameObject.SetActive(true);
        Tut.On("home");
        Refresh();   // 오늘 쓴 재료비가 반영된 돈을 저장하고 다시 그림
    }

    // 영수증 [다음 영업]: 메인을 거치지 않고 새 하루 굽기 화면 (docs/dev/2026-12-16-receipt-next-day.md 2절)
    public void NextDay()
    {
        if (BakeLayer) { BakeLayer.gameObject.SetActive(false); Destroy(BakeLayer.gameObject); }   // Destroy는 프레임 끝: 옛 굽기 화면이 이번 프레임에 돌지 않게
        BakeLayer = null;
        Today = null;
        Bake = null;
        Persist();
        StartDay();
    }

    // 돈 · 강화가 바뀐 뒤: 저장 → 메인 화면 → 강화 팝업 · 영수증이 열려 있으면 그것도 다시 (프로토타입 buy())
    public void Refresh()
    {
        Persist();
        Main.Render();
        if (Popups.IsOpen("up")) Popups.Upgrades();
        if (Popups.IsOpen("result")) Popups.Result(true);
        ShowTutorial();
    }
}
