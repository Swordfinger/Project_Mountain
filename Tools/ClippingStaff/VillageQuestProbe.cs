using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using V = UnityEngine.Vector3;
using Page = ValeJourney.Page;

// Synchronous integration probe. Run once on an idle, fresh Village_Wayfarer
// play session. It clicks the game's real Button delegates (not OS input),
// projects known clear test positions, and samples camera/animation callbacks.
var sc=SceneManager.GetActiveScene();
if(!Application.isPlaying || sc.path!="Assets/MapPrototype/Wayfarer/Village_Wayfarer.unity")
    return "SKIP: requires Play Mode Village_Wayfarer";
var g=UnityEngine.Object.FindAnyObjectByType<ValeJourney>();
var ui=UnityEngine.Object.FindAnyObjectByType<ValeUI>();
var cam=Camera.main;
if(!g||!ui||ui.game!=g||!ui.actor||!g.visitors||!cam||g.sites.Length!=4||g.items.Length!=5)
    return "SKIP: missing village UI, cast or quest references (wait for Start)";
var m=g.motor;var hp=g.health;var view=cam.GetComponent<ElderFollow>();
var actor=ui.actor;var body=m.body;
if(!body||!body.enabled||!view||!m.Combat||m.Combat.Busy||m.state!=ValeMotor.Mode.Idle||
   g.Locked||view.Overview||Time.timeScale<=0||g.bag.Count!=0||g.coins!=0||g.xp!=0||
   g.stages.Any(x=>x!=0)||g.slots.Any(x=>x>=0)||g.sites.Any(x=>!x||x.opened)||hp.HP!=hp.maximum)
    return "SKIP: this probe requires an idle, fresh save-free village play session with no existing progress";
var hud=GameObject.Find("旅途 · HUD");
if(!hud)return "SKIP: wait for HUD";
var log=new System.Text.StringBuilder();
int passed=0,failed=0;
void Test(string title,bool ok,string evidence=""){
    log.AppendLine((ok?"PASS ":"FAIL ")+title+" "+evidence);
    if(ok)passed++;else failed++;
}
var hidden=BindingFlags.Instance|BindingFlags.NonPublic;
var poses=new[]{g.transform,m.interactionPoint,cam.transform,actor.transform,actor.shadow,g.sites[0].lid,g.sites[1].lid};
var starts=poses.Select(t=>t.localPosition).ToArray();
var rotations=poses.Select(t=>t.localRotation).ToArray();
var signs=g.sites.Take(2).Select(s=>s.sign.gameObject.activeSelf).ToArray();
var saved=new List<Action>();
var sceneDirty=sc.isDirty;
var initial=g.transform.position;
var baseZoom=cam.orthographicSize;
var originalBody=actor.body.sprite;
var baseTime=actor.animator.GetCurrentAnimatorStateInfo(0);
var baseSpeed=actor.animator.speed;
foreach(var owner in new MonoBehaviour[]{g,m,hp,actor,m.Combat,view}) {
    foreach(var field in owner.GetType().GetFields(hidden|BindingFlags.Public|BindingFlags.DeclaredOnly)){
        if(field.IsInitOnly||field.IsLiteral||field.IsStatic)continue;
        if(!field.FieldType.IsValueType && field.FieldType!=typeof(string) &&
            field.Name!="bag"&&field.Name!="stages"&&field.Name!="slots")continue;
        object old=field.GetValue(owner);
        saved.Add(()=>field.SetValue(owner,old));
    }
}
void Sample(object o,string method="LateUpdate"){
    o.GetType().GetMethod(method,hidden).Invoke(o,null);
}
void Draw(){
    Sample(ui);
    Canvas.ForceUpdateCanvases();
}
bool Has(string key)=>hud.GetComponentsInChildren<Text>().Any(t=>t.isActiveAndEnabled&&t.text.Contains(key));
void Click(string key){
    Draw();
    var found=hud.GetComponentsInChildren<Button>().FirstOrDefault(t=>t.isActiveAndEnabled&&t.interactable&&t.name.Contains(key));
    if(!found)throw new InvalidOperationException("No enabled UI button "+key+" on "+g.page);
    found.onClick.Invoke();Draw();
}
void Place(V at){
    body.enabled=false;
    try {g.transform.position=at;}
    finally {body.enabled=true;}
    Physics.SyncTransforms();
    m.Step(Vector2.zero,false,false,false,V.forward,1f/60f);
    Physics.SyncTransforms();
}
void Visit(int i) {
    g.Show(Page.World);
    var site=g.sites[i];
    bool ok=false;
    for(int j=0;j<16&&!ok;j++){
        V p=site.transform.position+Quaternion.Euler(0,j*22.5f,0)*V.back*1.36f;
        var floorHits=Physics.RaycastAll(p+V.up*.58f,V.down,1.2f,~0,QueryTriggerInteraction.Ignore)
            .Where(x=>!x.collider.transform.IsChildOf(g.transform)&&x.normal.y>.8f&&x.point.y<.26f)
            .OrderByDescending(x=>x.point.y).ToArray();
        if(floorHits.Length==0)continue;
        p.y=floorHits[0].point.y+.026f;
        var dy=V.up*Mathf.Max(0,body.height*.5f-body.radius);
        if(Physics.OverlapCapsule(p+body.center-dy,p+body.center+dy,body.radius,~0,QueryTriggerInteraction.Ignore)
             .Any(c=>!c.transform.IsChildOf(g.transform)))continue;
        Place(p);ok=g.Nearest()==i;
    }
    if(!ok)throw new InvalidOperationException("No reachable test position at "+site.name);
    g.near=i;Draw();
    Test("near "+site.name,Has(i<2?"打开宝箱":g.Person(i-2)),g.transform.position.ToString("F3"));
    g.Use();Draw();
    Test("open "+site.name,g.focus==i && g.Locked && g.page==(i<2?Page.Chest:Page.Dialog)&&
        Has(i<2?"发现宝箱":g.Quest(i-2)),g.page.ToString());
}
try {
    g.bag=new List<int>(g.bag);g.slots=(int[])g.slots.Clone();g.stages=(int[])g.stages.Clone();
    g.near=-1;g.revision++;Draw();
    Test("village HUD",Has("年轻的老者")&&Has("金币 0")&&Has("经验 0")&&Has("Esc 菜单"));
    Test("camera rig",view.target&&view.target.IsChildOf(g.transform)&&cam.orthographic,
        "zoom="+cam.orthographicSize);
    view.Overview=true;Sample(view);Draw();
    Test("overview",cam.orthographicSize>=42&&Has("年轻的老者")&&!Has("走近金色标记"),"size="+cam.orthographicSize);
    view.Overview=false;Sample(view);Draw();
    Test("return from map",cam.orthographicSize<25&&Has("年轻的老者"),"size="+cam.orthographicSize);
    // Short movement on the centre of the southern road. Record the actual motor
    // displacement, animator state, directional sprite and camera follow motion.
    Place(new V(0,.16f,-35));
    view.smoothTime=.0001f;
    Sample(view);Sample(view);
    V start=g.transform.position, before=cam.transform.position;
    for(int n=0;n<15;n++)m.Step(Vector2.up,true,false,false,V.forward,1f/60f);
    Sample(view);Sample(actor);Sample(g.visitors,"ShowTraveler");
    Test("run + animator",g.transform.position.z>start.z+.4f&&m.state==ValeMotor.Mode.Run&&
        actor.animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Run")&&actor.body.sprite&&actor.direction==0,
        "moved="+(g.transform.position-start)+" sprite="+actor.body.sprite.name);
    Test("camera follows",cam.transform.position.z>before.z+.1f,"moved="+(cam.transform.position-before));
    m.ResetMotion();Sample(actor);Sample(g.visitors,"ShowTraveler");
    Test("idle + foot alignment",actor.animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle")&&
        (actor.transform.position-actor.shadow.position).sqrMagnitude<.001f&&
        V.Distance(actor.transform.position,g.transform.position)<.22f,"feet="+actor.transform.position+" motor="+g.transform.position);
    for(int q=0;q<2;q++){
        Visit(q+2);Click("接受委托");
        Test("accepted "+g.Quest(q),g.page==Page.World&&g.stages[q]==1&&g.Progress(q)=="寻找中");
    }
    g.Show(Page.Journal);Draw();
    Test("journal open",Has("村庄委托")&&Has(g.Quest(0))&&Has(g.Quest(1))&&Has("寻找中"));
    Click("×");
    Visit(2);Click("告辞");Test("no item, no reward",g.coins==0&&g.stages[0]==1&&g.page==Page.World);
    for(int i=0;i<2;i++){
        Visit(i);Click("全部拾取");
        Test("loot "+i,g.sites[i].opened&&!g.sites[i].sign.gameObject.activeSelf&&
            g.sites[i].loot.All(id=>g.bag.Contains(id))&&g.page==Page.World&&g.Nearest()!=i,string.Join(",",g.bag));
    }
    Test("no duplicate loot",g.bag.Count==4&&g.bag.Distinct().Count()==4);
    g.Show(Page.Bag);Draw();
    Test("bag UI",Has("行囊")&&Has("容量")&&Has("4 / 30")&&Has(g.items[0].title));
    Click("武器");Click("装备");Sample(g.visitors,"ShowTraveler");
    Test("equip sword",g.slots[0]==0&&m.Combat.damage==28&&Has("卸下"),"atk="+g.Atk);
    Click("卸下");Test("unequip sword",g.slots[0]==-1&&m.Combat.damage==16);
    Click("装备");Click("防具");Click("装备");
    Test("leather",g.slots[1]==1&&g.Def==22&&hp.maximum==150,"def="+g.Def+" cap="+hp.maximum);
    g.selection=2;g.revision++;Click("装备");
    Test("chainmail replaces leather",g.slots[1]==2&&g.Def==28&&hp.maximum==135);
    g.selection=3;g.revision++;Click("装备");Sample(g.visitors,"ShowTraveler");
    Test("cloak",g.slots[2]==3&&Mathf.Approximately(m.run,5.5f)&&g.visitors.Outfit()==17&&actor.body.sprite,
        "sprite="+actor.body.sprite.name+" run="+m.run);
    g.selection=1;g.revision++;Click("装备");
    Click("饰品");Test("empty filter",g.selection<0&&Has("空的"));
    Click("×");
    for(int q=0;q<2;q++){
        Visit(q+2);
        Test("delivery explicitly warns of unequip",Has("自动卸下")&&g.Progress(q)=="可交付");
        Click("交付"+g.items[q].title);
        Test("reward "+q,g.page==Page.Reward&&g.stages[q]==2&&g.slots[g.items[q].slot]<0&&
            !g.bag.Contains(q)&&Has(g.Prize(q))&&g.coins==(q+1)*100,"coins="+g.coins+" xp="+g.xp);
        Click("收下奖励");
        Visit(q+2);Click("告辞");
        Test("no repeat payout "+q,g.page==Page.World&&g.coins==(q+1)*100&&g.xp==q*300&&g.bag.Count(x=>x==4)==1);
    }
    g.Show(Page.Journal);Draw();
    Test("completion",Has("已完成")&&g.stages.All(s=>s==2)&&g.coins==200&&g.xp==300,
         "coins="+g.coins+" xp="+g.xp+" bag="+string.Join(",",g.bag));
    Click("×");g.Show(Page.Bag);Click("饰品");Click("装备");
    Test("amulet equipped",g.slots[3]==4&&g.Def==14&&hp.maximum==130);
    Click("×");Test("world UI restored after modal",g.page==Page.World&&Has("金币 200")&&Has("经验 300"));
}
catch(Exception error){
    failed++;log.AppendLine("FAIL "+error.GetBaseException().ToString());
}
finally{
    foreach(var restore in saved)restore();
    body.enabled=false;
    try {for(int i=0;i<poses.Length;i++)poses[i].SetLocalPositionAndRotation(starts[i],rotations[i]);}
    finally {body.enabled=true;}
    Physics.SyncTransforms();
    cam.orthographicSize=baseZoom;
    actor.animator.speed=baseSpeed;actor.animator.Play(baseTime.fullPathHash,0,baseTime.normalizedTime);actor.animator.Update(0);
    actor.body.sprite=originalBody;
    for(int i=0;i<2;i++){g.sites[i].opened=false;g.sites[i].sign.gameObject.SetActive(signs[i]);}
    Sample(g.visitors,"ShowTraveler");
    Draw();
    Test("transient state restored",g.page==Page.World&&g.bag.Count==0&&g.coins==0&&g.xp==0&&
        g.stages.All(s=>s==0)&&g.sites.All(x=>!x.opened)&&g.slots.All(x=>x<0)&&
        V.Distance(initial,g.transform.position)<.001f&&sc.isDirty==sceneDirty&&body.enabled,
        "position="+g.transform.position+" sceneDirty="+sc.isDirty);
}
return log.ToString()+"Village checks "+passed+" passed, "+failed+" failed";

