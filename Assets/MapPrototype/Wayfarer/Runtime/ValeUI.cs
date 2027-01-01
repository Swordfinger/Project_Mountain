using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using System;

[DefaultExecutionOrder(190)]
public sealed class ValeUI:MonoBehaviour {
    public ValeJourney game;
    public ValeLook actor;
    const string Cream="FFE8BF",Gold="F6C673",Tan="D7BA94",Ink="251D20",Rim="926943",Accent="8E532B",Green="B3DC9C";
    Canvas canvas;
    RectTransform pane;
    Font font;
    int last=-1,lastNear=-10,hp=-1;
    bool note,overview;
    float width,height;
    Text hint;
    RectTransform prompt;
    static Color C(string value){ColorUtility.TryParseHtmlString("#"+value,out var c);return c;}
    void Awake(){
        font=Font.CreateDynamicFontFromOSFont(new[]{"PingFang SC","Heiti SC","Microsoft YaHei","SimHei","Arial"},32);
        canvas=new GameObject("旅途 · HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=60;
        var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(960,540);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        if(!EventSystem.current)new GameObject("Village Input",typeof(EventSystem),typeof(InputSystemUIInputModule));
    }
    RectTransform At(string name,float x,float y,float w,float h,Transform parent=null){
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent?parent:pane,false);
        r.pivot=r.anchorMin=r.anchorMax=new Vector2(0,1);r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,-y);return r;
    }
    Image Box(float x,float y,float w,float h,string color,string name="Trim"){
        var i=At(name,x,y,w,h).gameObject.AddComponent<Image>();i.color=C(color);i.raycastTarget=false;return i;
    }
    Text Label(float x,float y,float w,float h,string msg,int size=19,string c=Cream,int align=0){
        var t=At(msg,x,y,w,h).gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.text=msg;t.color=C(c);t.raycastTarget=false;
        t.alignment=align==0?TextAnchor.MiddleLeft:align==1?TextAnchor.MiddleCenter:TextAnchor.MiddleRight;
        t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;t.lineSpacing=1.05f;return t;
    }
    void Pic(float x,float y,float size,Sprite s){
        var r=At("Portrait",x,y,size,size).gameObject.AddComponent<RawImage>();
        r.texture=s.texture;r.raycastTarget=false;
        var zone=s.rect;
        r.uvRect=new Rect(zone.x/s.texture.width,zone.y/s.texture.height,zone.width/s.texture.width,zone.height/s.texture.height);
    }
    void Card(float x,float y,float w,float h,string bg=Ink){
        Box(x+3,y+6,w,h,"100D13A8");Box(x,y,w,h,"3B2924");Box(x+2,y+2,w-4,h-4,"C19460");
        Box(x+4,y+4,w-8,h-8,bg);
        foreach(int sx in new[]{0,1})foreach(int sy in new[]{0,1}){
            float a=x+sx*(w-9),b=y+sy*(h-9);
            Box(a,b,9,9,"674231");Box(a+2,b+2,5,5,Gold);
            if(h>100){Box(a+(sx==0?9:-27),b+4,27,1,Gold);Box(a+4,b+(sy==0?9:-27),1,27,Gold);
                Box(a+(sx==0?11:-6),b+(sy==0?11:-6),4,4,Rim).rectTransform.localRotation=Quaternion.Euler(0,0,45);}
        }
    }
    void Btn(float x,float y,float w,float h,string name,Action action,bool hot=false,int fs=19){
        Box(x,y,w,h,hot?"F7D292":Rim);
        var i=Box(x+1,y+1,w-2,h-2,hot?"A8642F":"46312A",name);i.raycastTarget=true;
        var b=i.gameObject.AddComponent<Button>();b.targetGraphic=i;
        var colors=b.colors;colors.highlightedColor=new Color(1.45f,1.37f,1.28f);colors.colorMultiplier=1.1f;b.colors=colors;
        b.navigation=new Navigation{mode=Navigation.Mode.None};b.onClick.AddListener(()=>action());
        Label(x,y,w,h,name,fs,hot?"FFF7D8":Cream,1);
    }
    void Close()=>game.Show(ValeJourney.Page.World);
    void Plate(int x,int y,int w,int h,string title){
        Card(x,y,w,h);Box(x+6,y+6,w-12,52,"493129");Box(x+7,y+57,w-14,1,Rim);
        Label(x+22,y+5,w-85,50,title,24,Gold);
        Btn(x+w-50,y+13,34,32,"×",Close);
    }
    void Icon(float x,float y,int id,float size=70){
        Pic(x-size*.24f,y-size*.24f,size*1.48f,game.items[id].icon);
    }
    void Status(){
        Card(18,16,246,68,"231B1FEF");Pic(10,9,75,actor.Pose(4,0,0));
        Label(78,21,175,30,"年轻的老者",19,Gold);
        Box(78,54,160,10,"100F14");Box(79,55,158f*game.health.HP/game.health.maximum,8,"CE5641");
        Label(160,21,86,31,game.health.HP+" / "+game.health.maximum,15,Cream,2);
        Card(703,16,239,68,"231B1FEF");
        Label(720,21,206,28,"B 背包    J 委托    Esc 菜单",16,Cream,1);
        Label(712,46,220,30,"金币 "+game.coins+"     经验 "+game.xp,16,Gold,1);
        if(game.near>=0&&!overview){
            var old=pane;prompt=At("Interact",0,0,232,40);pane=prompt;
            Card(0,0,232,40,"2E201BEF");
            hint=Label(0,0,232,40,"E   "+(game.near<2?"打开宝箱":"交谈  "+game.Person(game.near-2)),18,Gold,1);
            pane=old;
        }else if(!overview){
            var q=game.stages[0]==2?1:0;
            string text=game.stages[1]==2&&game.stages[0]==2?"村庄委托已完成":game.stages[q]==0?
                (q==0?"铁匠在东南锻炉旁  ·  村长在广场南侧":"在广场南侧与村长交谈"):
                game.bag.Contains(q)?"交付给"+game.Person(q)+"   "+game.items[q].title:"寻找"+game.items[q].title+"   ·  南路宝箱";
            if(!game.sites[0].opened&&!game.sites[1].opened)text="沿南路向北  ·  走近金色标记按 E";
            if(guest>=0)text=game.visitors.Prompt();
            Card(263,480,434,42,"281E1DE6");Label(268,480,424,42,text,17,Cream,1);
        }
        if(note){Card(241,87,478,46);Label(249,88,462,44,game.notice,19,Gold,1);}
    }
    void Inventory(){
        Plate(53,38,854,466,"行囊  /  装备");
        Label(600,46,238,38,"容量  "+game.bag.Count+" / 30       金币  "+game.coins,17,Tan,2);
        string[] tabs={"全部","武器","防具","饰品"};
        for(int j=0;j<4;j++){int k=j;Btn(75+j*92,114,84,38,tabs[k],()=>game.Filter(k),game.category==k,17);}
        int pos=0;
        foreach(int id in game.bag)if(game.Included(id)){
            int a=76+(pos%4)*92,b=166+(pos/4)*92;
            Btn(a,b,83,83,"",()=>{game.selection=id;game.revision++;},game.selection==id);Icon(a+5,b+4,id,73);
            if(game.slots[game.items[id].slot]==id){Box(a+41,b+60,41,22,"254035");Label(a+41,b+60,41,22,"穿戴",14,Green,1);}
            pos++;
        }
        for(int j=pos;j<12;j++){int a=76+j%4*92,b=166+j/4*92;Box(a,b,83,83,"513933");Box(a+1,b+1,81,81,"302425");}
        Label(77,446,365,38,"左右键选择    E 穿脱    Esc 返回",16,Tan);
        Box(448,113,1,365,Rim);Box(467,114,178,220,"38292A");
        Pic(431,97,249,actor.Pose(4,0,0));
        Label(468,328,175,42,"当前装束",18,Gold,1);
        Label(472,367,172,90,"攻击   "+game.Atk+"\n防御   "+game.Def+"\n生命   "+game.health.maximum,20);
        Label(472,451,182,28,"移速   "+(game.slots[2]>=0?110:100)+"%",18,Tan);
        int sel=game.selection;
        if(sel<0){Label(650,173,230,116,"这里暂时是空的\n去南路找找宝箱吧",19,Tan,1);return;}
        var item=game.items[sel];Icon(729,109,sel,79);
        Label(653,190,229,40,item.title,24,Gold,1);
        Label(669,238,210,92,item.description,18);
        string stat=item.attack>0?"攻击力   +"+item.attack:item.slot==2?"移动速度   +10%":"防御力   +"+item.defense+(item.life>0?"     生命 +"+item.life:"");
        Label(668,339,223,52,stat,17,Green);
        Btn(669,410,204,49,game.slots[item.slot]==sel?"卸下":"装备",()=>game.ToggleGear(sel),true);
    }
    void Chest(){
        Plate(244,102,472,336,"发现宝箱");int j=0;
        foreach(int id in game.sites[game.focus].loot){
            int y=174+j++*85;Box(266,y,428,76,"37272A");Icon(282,y+2,id,70);
            Label(369,y,260,76,game.items[id].title,22);Label(609,y,63,76,"× 1",20,Gold,1);
        }
        Btn(266,363,269,51,"E   全部拾取",game.Use,true);Btn(547,363,146,51,"取消",Close);
    }
    void Dialog(){
        int q=game.focus-2,state=game.stages[q];
        if(game.page==ValeJourney.Page.Reward){
            Plate(218,144,524,248,"委托完成    /    "+game.Quest(q));
            Label(246,213,472,52,game.Prize(q),23,Gold,1);Btn(352,305,256,52,"E   收下奖励",Close,true);return;
        }
        bool owned=game.bag.Contains(q),wear=game.slots[game.items[q].slot]==q;
        Plate(97,233,766,280,game.Person(q)+"    /    "+game.Quest(q));
        Pic(89,282,205,game.sites[game.focus].GetComponent<SpriteRenderer>().sprite);
        string speech=state==2?"有你帮忙，村里的守卫又能安心巡夜了。":state==0?(q==0?"能替我找一柄青铜长剑吗？我想照着它的剑脊，为守卫打几把轻一些的剑。":"守卫的护甲磨破了。能带一件旅者皮甲来，让我补好他们的肩带吗？"):
            !owned?"南路有两只补给箱，去那里看看吧。":(wear?"你正穿戴这件装备，交付会自动卸下并移出背包。":"东西找到了！交付后会从背包中移除。");
        Label(280,296,555,82,speech,20);
        if(state<2)Label(280,377,550,39,game.items[q].title+"  "+(owned?1:0)+"/1     ·     "+game.Prize(q),17,Gold);
        Btn(282,435,320,53,state==0?"E   接受委托":state==1&&owned?"E   交付"+game.items[q].title:"E   告辞",game.Use,true);
        Btn(620,435,213,53,"稍后再聊",Close);
    }
    void Journal(){
        Plate(120,61,720,418,"村庄委托");
        for(int q=0;q<2;q++){
            int y=137+q*145;Box(143,y,674,135,"372729");Icon(157,y+22,q,87);
            Label(265,y+5,390,42,game.Quest(q)+"    ·    "+game.Person(q),21,Gold);
            Label(267,y+48,510,36,(q==0?"东南锻炉":"广场南侧")+"   /   "+game.items[q].title+" × 1",18);
            Label(267,y+86,515,32,game.Prize(q),17,Tan);
            Label(681,y+9,112,38,game.Progress(q),19,Green,2);
        }
        Label(145,427,660,42,"找到委托人，按 E 接取或交付     ·     J 返回",17,Tan,1);
    }
    int guest=-1;
    void LateUpdate(){
        bool n=Time.time<game.messageUntil,ov=Camera.main.GetComponent<ElderFollow>().Overview;
        var size=((RectTransform)canvas.transform).rect.size;
        int who=game.page==ValeJourney.Page.World&&game.near<0&&game.visitors?game.visitors.Nearby():-1;
        if(guest!=who||last!=game.revision||game.near!=lastNear||hp!=game.health.HP||note!=n||overview!=ov||size.x!=width||size.y!=height){
            if(pane){pane.gameObject.SetActive(false);Destroy(pane.gameObject);}
            guest=who;last=game.revision;lastNear=game.near;hp=game.health.HP;note=n;overview=ov;width=size.x;height=size.y;
            pane=At(game.page.ToString(),(width-960)/2,(height-540)/2,960,540,canvas.transform);
            if(game.page==ValeJourney.Page.World)Status();
            else{
                Box(-width,-height,3*width,3*height,"110B16A6");
                switch(game.page){
                    case ValeJourney.Page.Chest:Chest();break;
                    case ValeJourney.Page.Bag:Inventory();break;
                    case ValeJourney.Page.Journal:Journal();break;
                    default:Dialog();break;
                }
            }
        }
        if(prompt&&game.near>=0){
            var pos=Camera.main.WorldToViewportPoint(game.sites[game.near].transform.position);
            prompt.anchoredPosition=new Vector2(Mathf.Clamp(480+(pos.x-.5f)*width-116,12,715),-Mathf.Clamp(270-(pos.y-.5f)*height+56,133,480));
        }
    }
}
