using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

[DefaultExecutionOrder(-100)]
public class ValeJourney:MonoBehaviour {
    public enum Page {World,Chest,Bag,Dialog,Journal,Reward}
    public Page page;
    [System.NonSerialized] public SummitCast visitors;
    public ValeSite[] sites;
    public ValeItem[] items;
    public List<int> bag=new();
    public int[] slots={-1,-1,-1,-1};
    public int[] stages={0,0};
    public int coins,xp,selection,category,focus,near=-1;
    public string notice;
    public float messageUntil;
    public int revision;
    public ValeMotor motor;
    public ValeHealth health;
    public int Atk=>16+Bonus(0);
    public int Def=>10+Bonus(1);
    public bool Locked=>page!=Page.World||shield==Time.frameCount;
    int shield=-1;
    int Bonus(int kind){
        int n=0;foreach(int i in slots)if(i>=0)n+=kind==0?items[i].attack:kind==1?items[i].defense:items[i].life;return n;
    }
    public string Progress(int q)=>stages[q]==2?"已完成":stages[q]==0?"待接取":bag.Contains(q)?"可交付":"寻找中";
    public string Person(int q)=>q==0?"铁匠 · 洛恩":"村长 · 赫伯";
    public string Quest(int q)=>q==0?"铁匠的委托":"守卫的护甲";
    public string Prize(int q)=>q==0?"金币 × 100    旅者护符 × 1":"金币 × 100    经验 × 300";
    void Start(){
        if(!GetComponent<DuelHero>())visitors=TryGetComponent<SummitCast>(out var cast)?cast:gameObject.AddComponent<SummitCast>();
        Apply();near=Nearest();
    }
    void Apply(){
        motor.Combat.damage=Atk;health.defense=Def;health.SetLimit(120+Bonus(2));
        bool swift=slots[2]>=0;motor.walk=swift?3.3f:3;motor.run=swift?5.5f:5;revision++;
    }
    public void Tell(string text){notice=text;messageUntil=Time.time+2.3f;revision++;}
    public void Show(Page next){
        page=next;shield=Time.frameCount;revision++;
        if(next==Page.Bag){category=0;selection=bag.Count>0?bag[0]:-1;}
    }
    public int Nearest(){
        int idx=-1;float best=2.45f;
        for(int i=0;i<sites.Length;i++){
            var t=sites[i];if(t.opened)continue;
            float d=Vector3.Distance(t.transform.position,transform.position);
            if(d<best){idx=i;best=d;}
        }
        // Never change a chest or quest focus while its page is already open.
        if(page==Page.World&&visitors&&visitors.Nearby(out float distance)>=0&&distance<best)return -1;
        return idx;
    }
    public void Use(){
        if(page==Page.World){
            near=Nearest();if(near<0){if(visitors&&visitors.Interact())return;Tell("走近宝箱或村民，再按 E 互动");return;}
            focus=near;Show(near<2?Page.Chest:Page.Dialog);return;
        }
        if(page==Page.Chest){
            var site=sites[focus];if(site.opened||Nearest()!=focus)return;
            foreach(var id in site.loot)if(!bag.Contains(id))bag.Add(id);
            site.Open();if(visitors)visitors.Cue("chest",.28f);
            motor.Combat.Pixels.Play("loot-beam",site.transform.position+Vector3.up*.42f,.61f,.94f,.86f);
            motor.Combat.Pixels.Play("collect-burst",site.transform.position,.97f,.72f);
            Tell("已拾取   "+items[site.loot[0]].title+"  ·  "+items[site.loot[1]].title);
            Show(Page.World);return;
        }
        if(page==Page.Bag){ToggleGear(selection);return;}
        if(page==Page.Dialog){
            int q=focus-2;if(Nearest()!=focus)return;
            if(stages[q]==0){stages[q]=1;Tell("接取任务   "+Quest(q));Show(Page.World);return;}
            if(stages[q]==2||!bag.Contains(q)){Show(Page.World);return;}
            if(slots[items[q].slot]==q)slots[items[q].slot]=-1;
            bag.Remove(q);stages[q]=2;coins+=100;if(q==0)bag.Add(4);else xp+=300;
            Apply();motor.Combat.Pixels.Play("collect-burst",transform.position,1.38f,1);Show(Page.Reward);return;
        }
        Show(Page.World);
    }
    public void ToggleGear(int id){
        if(!bag.Contains(id))return;
        int slot=items[id].slot;slots[slot]=slots[slot]==id?-1:id;Apply();motor.Combat.Pixels.Play("collect-burst",transform.position,.74f,.48f);
    }
    public bool Included(int id)=>category==0||category==1&&items[id].slot==0||category==2&&(items[id].slot==1||items[id].slot==2)||category==3&&items[id].slot==3;
    public void Filter(int c){category=c;selection=-1;foreach(int i in bag)if(Included(i)){selection=i;break;}revision++;}
    void Update(){
        if(Time.timeScale<=0||Time.deltaTime<=0)return;
        if(page==Page.World)near=Nearest();
        if(motor.Combat.Busy||motor.state==ValeMotor.Mode.Dodge||Camera.main.GetComponent<ElderFollow>().Overview)return;
        var k=Keyboard.current;if(k==null)return;
        if(k.escapeKey.wasPressedThisFrame)Show(Page.World);
        else if(k.bKey.wasPressedThisFrame||k.iKey.wasPressedThisFrame)Show(page==Page.Bag?Page.World:Page.Bag);
        else if(k.jKey.wasPressedThisFrame)Show(page==Page.Journal?Page.World:Page.Journal);
        else if(k.eKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame)Use();
        else if(page==Page.Bag){
            int dir=k.rightArrowKey.wasPressedThisFrame?1:k.leftArrowKey.wasPressedThisFrame?-1:0;
            if(dir!=0&&selection>=0){
                int i=bag.IndexOf(selection);do{i=(i+dir+bag.Count)%bag.Count;}while(!Included(bag[i]));
                selection=bag[i];revision++;
            }
        }
    }
}
