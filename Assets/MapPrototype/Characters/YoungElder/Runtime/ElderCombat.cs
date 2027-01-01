using System.Collections.Generic;
using UnityEngine;
public sealed class ElderCombat : MonoBehaviour {
    [Min(.01f)] public float windup=.15f,active=.12f,recovery=.28f;
    public float range=1.8f,angle=100,moveFraction=.3f;
    public int damage=20;
    public Transform origin;
    public LineRenderer arc;
    public ParticleSystem sparks;
    public Vector3 Aim {get;private set;}
    public float Age {get;private set;}
    public bool Busy {get;private set;}
    public float Sweep=>Mathf.Clamp01((Age-windup)/active);
    public float Pose=>!Busy?0:Age<windup?Mathf.SmoothStep(0,1,Age/windup):1-Mathf.SmoothStep(0,1,(Age-windup-active)/recovery);
    readonly HashSet<ElderHealth> struck=new();
    public PixelBursts Pixels {get;private set;}
    void Awake(){Pixels=PixelBursts.On(this);}
    public void Begin(Vector3 aim){
        if(Busy)return;
        Aim=aim.normalized;Age=0;Busy=true;struck.Clear();
    }
    public void Cancel(){Busy=false;arc.enabled=false;}
    public void Step(float dt){
        if(!Busy)return;
        float before=Age;Age+=dt;
        if(before<windup+active&&Age>=windup){
            if(before<windup)Pixels.Cut("sword-slash",transform.position,Aim,range,.38f);
            foreach(var c in Physics.OverlapSphere(origin.position,range,~0,QueryTriggerInteraction.Collide)){
                var target=c.GetComponentInParent<ElderHealth>();
                if(!target||target.gameObject==gameObject||struck.Contains(target))continue;
                var diff=Vector3.ProjectOnPlane(target.transform.position-transform.position,Vector3.up);
                if(diff.magnitude>range||Vector3.Angle(diff,Aim)>angle*.5f)continue;
                if(Physics.Raycast(origin.position,diff.normalized,out var hit,diff.magnitude,~0,QueryTriggerInteraction.Ignore)
                    &&hit.collider.GetComponentInParent<ElderHealth>()!=target)continue;
                struck.Add(target);target.Hit(damage);
                sparks.transform.position=origin.position+diff-diff.normalized*.33f;Pixels.Play("hit-spark",sparks.transform.position,.78f,.33f,1,Aim,0,20);
            }
        }
        arc.enabled=Age>=windup&&Age<windup+active+.09f;
        if(arc.enabled){
            arc.widthMultiplier=.065f*Mathf.Clamp01(1-(Age-windup-active)/.09f);
            for(int i=0;i<arc.positionCount;i++){
                float a=angle*(Mathf.Lerp(Mathf.Max(0,Sweep-.78f),Sweep,i/(float)(arc.positionCount-1))-.5f);
                arc.SetPosition(i,origin.position+Quaternion.AngleAxis(a,Vector3.up)*Aim*range);
            }
        }
        if(Age>=windup+active+recovery)Cancel();
    }
}
