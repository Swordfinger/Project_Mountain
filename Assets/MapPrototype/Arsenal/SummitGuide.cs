using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Small self-contained overlay shared by the two prototype scenes.
// Never takes the slow-motion clock away from the equipment wheel.
[DefaultExecutionOrder(-300)]
public sealed class SummitGuide:MonoBehaviour {
    public const string Court="Assets/MapPrototype/Arsenal/Scenes/CombatTestArena.unity";
    public const string Village="Assets/MapPrototype/Wayfarer/Village_Wayfarer.unity";
    DuelHero hero;
    ValeJourney journey;
    Canvas canvas;
    Font font;
    RectTransform frame;
    Image[] cells;
    Text[] titles;
    Text heading,info;
    int selected,confirm;
    bool resume,loading;
    float prior=1;
    Vector2 lastPointer;
    public bool IsOpen=>canvas&&canvas.gameObject.activeSelf;
    public int Selection=>selected;
    public bool Confirming=>confirm!=0;
    string Destination=>hero?"村庄":"演武场";
    string Target=>hero?Village:Court;
    Color gold=new Color32(245,205,130,255),ivory=new Color32(255,246,222,255);
    Color jade=new Color32(143,226,189,255);
    void Awake(){hero=GetComponent<DuelHero>();journey=GetComponent<ValeJourney>();}
    T Part<T>(string name,float x,float y,float w,float h) where T:Graphic{
        var g=new GameObject(name,typeof(RectTransform)).AddComponent<T>();
        var tr=g.rectTransform;
        tr.SetParent(frame,false);
        tr.sizeDelta=new Vector2(w,h);
        tr.anchoredPosition=new Vector2(x,y);
        g.raycastTarget=false;
        return g;
    }
    Text Label(string value,float x,float y,float w,float h,Color c,int size=16,TextAnchor where=TextAnchor.MiddleCenter){
        var label=Part<Text>("Guide text",x,y,w,h);
        label.font=font;label.text=value;label.fontSize=size;label.alignment=where;
        label.color=c;label.verticalOverflow=VerticalWrapMode.Overflow;
        return label;
    }
    void Layout(){
        canvas=new GameObject("Summit • field guide",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=360;
        var sc=canvas.GetComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution=new Vector2(960,540);sc.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        frame=canvas.GetComponent<RectTransform>();
        font=Font.CreateDynamicFontFromOSFont(new[]{"PingFang SC","Heiti SC","Microsoft YaHei","Arial"},32);
        var shade=Part<Image>("Backdrop",0,0,4,4);
        shade.rectTransform.anchorMin=Vector2.zero;shade.rectTransform.anchorMax=Vector2.one;
        shade.color=new Color(.025f,.027f,.063f,.72f);
        var panel=Part<Image>("Pause",0,0,705,425);
        panel.sprite=GetComponent<SummitCast>().Panel;
        panel.type=Image.Type.Sliced;
        heading=Label("",0,164,625,50,gold,27);
        Part<Image>("Divider",0,128,605,1).color=new Color(.75f,.54f,.27f,.65f);
        Label(hero?"演 武 场":"村 庄", -213,92,155,24,jade,18);
        Label("操 作",86,92,120,24,gold,18);
        var art=Part<Image>("Traveler",-210,4,176,176);art.sprite=GetComponent<SummitCast>().Portrait();
        Guideline(54,"W A S D","移动    ·    Shift 奔跑");
        Guideline(21,"空格 / 左键","闪避 / 攻击");
        Guideline(-12,"E",hero?"拾取武器、恢复、互动":"开箱、交谈、抚摸");
        Guideline(-45,hero?"R / 1–4":"B / J",hero?"装备轮盘 / 切换武器":"打开行囊 / 查看委托");
        Guideline(-78,hero?"右键":"Tab",hero?"防御、精瞄或见切":"切换村庄全景");
        info=Label("",0,-111,645,26,ivory,14);
        int n=Application.isEditor?2:3;
        cells=new Image[n];titles=new Text[n];
        for(int i=0;i<n;i++){
            float x=(i-(n-1)*.5f)*192;
            cells[i]=Part<Image>("Choice",x,-159,178,43);
            titles[i]=Label("",x,-159,176,42,ivory,17);
        }
    }
    void Guideline(float y,string key,string action){
        Label(key,-35,y,109,32,gold,16,TextAnchor.MiddleRight);
        Label(action,47+125,y,250,32,ivory,16,TextAnchor.MiddleLeft);
    }
    void Refresh(){
        bool ask=confirm!=0;
        heading.text=loading?"正在前往"+Destination:ask?(confirm==1?"前往"+Destination+"？":"退出游戏？"):"创界山    ·    休息";
        info.text=ask?"离开后，本场的装备、任务和战斗进度将重置。":hero?
            "Q、G、F、C 使用战技    ·    B 行囊    ·    T 倒地后重返演武场":
            "靠近宝箱按 E 查看，再按 E 拾取。打开背包后，用方向键选装备。";
        for(int i=0;i<cells.Length;i++){
            bool hot=selected==i;
            cells[i].enabled=titles[i].enabled=!loading&&(!ask||i<2);
            cells[i].color=hot?new Color32(219,168,92,255):new Color32(77,61,59,255);
            titles[i].color=hot?new Color32(41,28,28,255):ivory;
            titles[i].text=ask?(i==0?"取消":"确认离开"):i==0?"继续   Esc":i==1?"前往"+Destination:"退出试玩";
            if(ask&&i<2){
                var p=new Vector2((i-.5f)*192,-159);
                cells[i].rectTransform.anchoredPosition=titles[i].rectTransform.anchoredPosition=p;
            }else{
                var p=new Vector2((i-(cells.Length-1)*.5f)*192,-159);
                cells[i].rectTransform.anchoredPosition=titles[i].rectTransform.anchoredPosition=p;
            }
        }
    }
    void Open(){
        if(!canvas)Layout();
        selected=confirm=0;resume=false;
        canvas.gameObject.SetActive(true);
        lastPointer=Mouse.current?.position.ReadValue()??Vector2.zero;
        if(hero)hero.ClearInput();
        prior=Time.timeScale;Time.timeScale=0;
        Refresh();
    }
    void Choose(){
        if(confirm==0){
            if(selected==0){resume=true;return;}
            confirm=selected;selected=0;Refresh();return;
        }
        if(selected==0){confirm=0;Refresh();return;}
        if(confirm==2){Application.Quit();return;}
        loading=true;Refresh();
        Time.timeScale=prior;
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Target,new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadSceneAsync(Target,LoadSceneMode.Single);
#endif
    }
    void Update(){
        var k=Keyboard.current;
        if(k==null||loading)return;
        bool esc=k.escapeKey.wasPressedThisFrame;
        if(!IsOpen){
            if(!esc||Time.timeScale<=0||journey.Locked||(hero&&(hero.bag||hero.wheel.open)))return;
            Open();return;
        }
        if(esc){selected=0;Choose();return;}
        int limit=confirm==0?cells.Length:2;
        int step=k.leftArrowKey.wasPressedThisFrame?-1:k.rightArrowKey.wasPressedThisFrame?1:0;
        if(step!=0){selected=(selected+step+limit)%limit;Refresh();}
        if(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame){Choose();return;}
        var mouse=Mouse.current;if(mouse==null)return;
        var p=mouse.position.ReadValue();
        bool click=mouse.leftButton.wasPressedThisFrame;
        if(p==lastPointer&&!click)return;
        lastPointer=p;
        for(int i=0;i<limit;i++){
            if(!RectTransformUtility.RectangleContainsScreenPoint(cells[i].rectTransform,p))continue;
            if(i!=selected){selected=i;Refresh();}
            if(click)Choose();
            return;
        }
    }
    void LateUpdate(){
        if(!resume)return;
        // Release after the frame's input processing to keep the click off the attack key.
        resume=false;canvas.gameObject.SetActive(false);Time.timeScale=prior;
    }
    void OnDisable(){if(IsOpen){canvas.gameObject.SetActive(false);if(!loading)Time.timeScale=prior;}}
    void OnDestroy(){if(canvas)Destroy(canvas.gameObject);if(font)Destroy(font);}
}