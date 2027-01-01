using UnityEngine;
using System.Collections;
using System.IO;
using V=UnityEngine.Vector3;
var h=Object.FindAnyObjectByType<DuelHero>();
if(!h||!Application.isPlaying||!h.Hold)return "Run in isolated arena with kit";
var m=h.motor;var c=m.body;var q=h.pose;
var blade=q.hand.Find("Held").GetComponent<SpriteRenderer>();
var sheath=q.sheath.Find("Scabbard").GetComponent<SpriteRenderer>();
var when=new WaitForEndOfFrame();
var path=Path.GetFullPath("Screenshots/ClippingStaff/Gear-"+System.DateTime.UtcNow.ToString("HHmmssfff")+".tsv");
var states=new[]{"idle","walk","run","turn","strike","guard","skill wind","skill release","dodge","hit","swap","unarmed"};
var log=new System.Text.StringBuilder("status\tweapon\tangle\tstate\tbodySprite\thand\ttip\tscale\tblade\tscabbard\n");
int pass=0,fail=0;
IEnumerator Test(){
    var rate=Time.captureFramerate;
    try{
        Time.captureFramerate=60;
        for(int id=0;id<4;id++)for(int k=0;k<8;k++)for(int a=0;a<states.Length;a++){
            yield return null;
            h.act=null;h.v.Reset();h.v.guard=false;h.ClearInput();h.swap=h.freeze=h.shake=h.combo=0;
            h.staff.Stop();m.ResetMotion();h.shots.Clear();
            System.Array.Clear(h.cooldown,0,h.cooldown.Length);
            if(h.arm!=id)h.Equip(id);
            if(a!=10)h.swap=0;
            c.enabled=false;h.transform.position=new V(-3,.03f,1);c.enabled=true;
            V dir=Quaternion.AngleAxis(k*45,V.up)*V.forward;h.aim=dir;h.point=h.transform.position+dir*5;
            bool ok=h.arm==id;
            if(a==1||a==2||a==8)m.Step(new Vector2(dir.x,dir.z),a==2,false,a==8,dir,.085f);
            if(a==3)h.aim=-dir;
            if(a==4){ok&=h.Begin(-1);h.Advance(h.wind+.017f);}
            if(a==5){h.Guard(true);ok&=h.v.guard;}
            if(a==6||a==7){ok&=h.Begin(id==1?1:0);h.Advance(a==6?h.wind*.68f:h.wind+.012f);}
            if(a==8)ok&=m.state==ValeMotor.Mode.Dodge;
            if(a==9){h.Receive(h.transform.position+dir,3,1,true);ok&=h.v.hp<100;}
            if(a==10){ok&=h.Equip((id+1)%4);h.Advance(.07f);}
            if(a==11){ok&=h.Equip(-1);h.swap=0;}
            yield return when;
            var scale=q.hand.localScale;
            ok&=h.look.body.sprite&&StaffCast.Valid(q.hand.position)&&StaffCast.Valid(q.tip.position)&&V.Distance(h.transform.position,q.hand.position)<5;
            if(a==11)ok&=!blade.enabled&&!sheath.enabled;
            else{
                ok&=(blade.enabled&&blade.sprite||sheath.enabled&&sheath.sprite)&&scale.x>.01f&&Mathf.Abs(scale.x-scale.y)<.001f;
                if(h.arm==1)ok&=V.Distance(q.hand.TransformPoint(h.w.crystalOffset),q.CrystalEmissionPoint.position)<.001f;
                if(h.arm==2&&a==4)ok&=System.Array.Exists(h.shots.pool,s=>s.live&&s.knife)&&!blade.enabled;
                if(h.arm==3)ok&=sheath.enabled;
                if(h.arm==1&&a==7)ok&=h.staff.Visible&&V.Distance(h.staff.LastOrigin,h.staff.Origin)<.01f;
            }
            if(ok)pass++;else fail++;
            log.AppendLine($"{(ok?"PASS":"FAIL")}\t{id}\t{k*45}\t{states[a]}\t{h.look.body.sprite?.name}\t{q.hand.position:F4}\t{q.tip.position:F4}\t{scale:F3}\t{blade.enabled}\t{sheath.enabled}");
        }
    }finally{
        Time.captureFramerate=rate;
        if(h){h.ResetFighter();h.Hold=true;h.note=$"Gear states {pass} passed {fail} failed";}
        log.AppendLine($"TOTAL\t{pass} passed {fail} failed");File.WriteAllText(path,log.ToString());
    }
}
h.StartCoroutine(Test());
return path;