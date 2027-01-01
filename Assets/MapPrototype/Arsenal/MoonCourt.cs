using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using V = UnityEngine.Vector3;
using static UnityEngine.Mathf;

// Visual layer only. The original architecture and the collision world stay intact.
[DefaultExecutionOrder(232)]
public sealed class MoonCourt : MonoBehaviour {
    sealed class Flash {
        public Light light;
        public float life, remaining, power;
    }
    readonly Flash[] flashes=new Flash[4];
    readonly Dictionary<string,Sprite> shapes=new();
    readonly List<SpriteRenderer> scenery=new();
    Transform root,cam;
    DuelHero hero;
    Material ground;
    Mesh plane;
    Light shrine,focus;
    SpriteRenderer spring;
    SpriteRenderer[] glints=new SpriteRenderer[4];
    static Texture2D Load(string key)=>Resources.Load<Texture2D>("Summit/"+key);

    public static MoonCourt Dress(DuelHero h,Transform hall){
        var court=h.gameObject.AddComponent<MoonCourt>();
        court.hero=h;
        court.root=new GameObject("Moon Court • light and stone").transform;
        court.cam=Camera.main.transform;
        Camera.main.clearFlags=CameraClearFlags.SolidColor;
        Camera.main.backgroundColor=new Color(.12f,.16f,.205f);
        if(hall)court.Build(hall);
        return court;
    }
    void Build(Transform hall){
        // The floor mesh uses a single UV plane, so the ring never ripples across tile seams.
        var paving=hall.Find("Paving");
        if(paving){
            foreach(var sr in paving.GetComponentsInChildren<MeshRenderer>())sr.enabled=false;
            plane=new Mesh{name="Moonstone • inlay"};
            plane.vertices=new[]{new V(-21,0,-20),new V(-21,0,20),new V(21,0,20),new V(21,0,-20)};
            plane.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            plane.triangles=new[]{0,1,2,2,3,0};
            plane.RecalculateNormals();
            plane.RecalculateTangents();
            plane.UploadMeshData(true);
            ground=new Material(hall.Find("Grout").GetComponent<MeshRenderer>().sharedMaterial);
            ground.name="Moonstone";ground.SetColor("_BaseColor",Color.white);
            ground.SetTexture("_BaseMap",Load("moonstone"));ground.SetFloat("_Smoothness",.16f);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=plane;
            var sr0=root.gameObject.AddComponent<MeshRenderer>();
            sr0.sharedMaterial=ground;sr0.shadowCastingMode=ShadowCastingMode.Off;
        }
        int trees=0;
        foreach(Transform t in hall){
            V p=t.position;
            bool grove=t.name.StartsWith("Grove");
            bool lamp=t.name=="Lantern";
            bool banner=t.name=="Banner";
            bool atFront=p.z< -17;
            if(grove||banner||lamp||t.name=="Old Gold"&&(p.y<.1f||p.y>2&&p.y<2.3f)||
                atFront&&(t.name=="Cypress"||t.name=="Basalt"||t.name=="Old Gold")){
                foreach(var mr in t.GetComponentsInChildren<MeshRenderer>())mr.enabled=false;
            }
            if(atFront){
                if(grove)Stamp("tree_pink",171,new V(p.x,.04f,-22),.62f);
                continue;
            }
            if(grove){
                int variant=trees++%5;
                Stamp(variant==0?"tree_pink":"tree_round",variant==0?171:205,p,
                    .92f+.16f*(trees%3)).flipX=(trees%2)==0;
            }else if(lamp){
                if(p.y>2){
                    Stamp("wall_lantern_s",6,p,1.7f);
                    Stamp("wall_lantern_s_lit",6,p,1.7f).sortingOrder=1;
                }
                else{
                    t.gameObject.layer=SummitMotion.Solid;
                    Stamp("street_lamp",121,p+V.up*.04f,.86f);
                    Stamp("street_lamp_lit",121,p+V.up*.04f,.86f).sortingOrder=1;
                    Lamp("Lantern",p+V.up*1.77f,new Color(1,.51f,.18f),4.6f,5.4f);
                    Stamp("bush_pink",28,p+V.back*.37f,.93f);
                }
            }else if(banner){
                Stamp("pennant",110,p,.91f);
                Stamp("bush_blue",28,p+new V(-.28f,.04f,-1.47f),1.48f);
                Stamp("bush",28,p+new V(.36f,.06f,-1.47f),1.37f);
            }
        }
        for(int i=-4;i<=4;i++){
            var p=new V(4*i,.05f,-17.8f);
            Stamp(i%3==0?"bush_pink":"bush",28,p,1.77f);
            Stamp("bush_blue",28,p+V.right*1.2f,1.38f).flipX=i%2==1;
        }
        // Anchor tall trees just beyond the northern parapet so a close camera
        // can never look through the perimeter into a skybox.
        for(int i=-5;i<=5;i++){
            float x=i*3.8f;
            Stamp(i%3==0?"tree_pink":"tree_round",i%3==0?171:205,
                new V(x,.02f,18.65f+(i&1)*.32f),.86f+(i&1)*.16f).flipX=(i&1)!=0;
            Stamp(i%2==0?"bush_blue":"bush",28,new V(x+1.35f,2.05f,18f),1.6f);
        }
        // Soft ground light under the market and three-dimensional contact at each rack.
        Stamp("stall",89,new V(-7.52f,.05f,-12.34f),1.24f);
        Stamp("cart",38,new V(7.27f,.05f,-12.35f),1.45f);
        Stamp("sacks",21,new V(-6.04f,.05f,-12.43f),1.24f);
        Stamp("crates",31,new V(8.54f,.05f,-12.07f),1.13f);
        Stamp("sapling",105,new V(9.3f,.05f,-12.15f),1.46f);
        Stamp("tree_pink",171,new V(-10.38f,.05f,-11.96f),1.02f);
        Lamp("Amber",new V(-6.8f,1.8f,-11),new Color(1,.49f,.16f),5.4f,7.4f);
        Lamp("Honey",new V(5.6f,1.8f,-11),new Color(1,.63f,.24f),4.5f,5.1f);
        for(int i=0;i<hero.racks.Length;i++){
            var r=hero.racks[i];
            var p=r.position;
            if(i==0||i==3)Stamp("rock_a",24,p+new V(i==0?-1.54f:1.54f,.04f,.34f),.91f);
        }
        foreach(Transform t in hero.shrine){
            if(t.localPosition.y>1)t.GetComponent<Renderer>().enabled=false;
        }
        spring=Stamp("spring",33,hero.shrine.position+V.up*1.65f,.93f);
        shrine=Lamp("Jade",spring.transform.position,new Color(.18f,.94f,.87f),3.7f,4.6f);
        focus=Lamp("Channel",V.zero,Color.white,3.7f,0);
        for(int i=0;i<flashes.Length;i++)flashes[i]=new Flash{ light=Lamp("Contact",V.zero,Color.white,4,0) };
    }
    SpriteRenderer Stamp(string label,int foot,V position,float scale){
        if(!shapes.TryGetValue(label,out var sprite)){
            var t=Load(label);
            sprite=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,1-(float)foot/t.height),32,0,SpriteMeshType.FullRect);
            shapes.Add(label,sprite);
        }
        var sr=hero.fx.Make(label,sprite,root);
        sr.spriteSortPoint=SpriteSortPoint.Pivot;
        sr.transform.SetPositionAndRotation(position,cam.rotation);
        sr.transform.localScale=V.one*scale;
        if(label!="street_lamp")SummitMotion.Market(root,label,position,true);
        scenery.Add(sr);
        return sr;
    }
    Light Lamp(string label,V p,Color c,float radius,float strength){
        var source=new GameObject(label);
        source.transform.SetParent(root,false);source.transform.position=p;
        var l=source.AddComponent<Light>();
        l.type=LightType.Point;l.shadows=LightShadows.None;
        l.range=radius;l.intensity=strength;l.color=c;l.enabled=strength>0;
        return l;
    }
    // Bursts within the same short impact share a light. A full pool evicts its dimmest flash.
    public void FlashAt(V point,Color hue,float power,float radius,float seconds){
        if(!focus)return;
        Flash selected=flashes[0];
        point.y=.98f;
        foreach(var f in flashes){
            if(f.remaining>0&&(f.light.transform.position-point).sqrMagnitude<1.08f){
                selected=f;
                if(f.light.intensity>power)return;
                break;
            }
            if(f.light.intensity<selected.light.intensity)selected=f;
        }
        if(selected.light.intensity>power*1.45f)return;
        selected.light.color=hue;selected.light.transform.position=point;
        selected.light.range=radius;selected.life=selected.remaining=seconds;
        selected.light.intensity=selected.power=power;
        selected.light.enabled=true;
    }
    void LateUpdate(){
        if(!focus)return;
        float t=Time.time;
        float beat=Sin(t*2.56f);
        spring.transform.position=hero.shrine.position+V.up*(1.73f+beat*.12f);
        shrine.intensity=4.8f+.65f*beat;
        foreach(var f in flashes){
            if(f.remaining<=0)continue;
            f.remaining=Max(0,f.remaining-Time.deltaTime);
            float u=f.remaining/f.life;
            f.light.intensity=f.power*u*u;
            if(f.remaining==0)f.light.enabled=false;
        }
        bool channel=hero.w&&hero.act!=null&&hero.age<hero.wind;
        focus.enabled=channel;
        if(channel){
            var p=hero.pose.tip.position;
            focus.transform.position=p;
            focus.color=hero.arm==1?hero.w.CrystalColor:hero.w.tint;
            focus.intensity=2.6f*Clamp01(hero.age/hero.wind)+2.5f*Clamp01(hero.hold/hero.rules.chargeCap);
        }
        foreach(var sr in scenery){
            // Local fade when a foreground sprite would hide the player.
            var d=cam.InverseTransformVector(transform.position-sr.transform.position);
            float w=sr.sprite.bounds.extents.x*sr.transform.localScale.x;
            bool cover=d.z>0&&Abs(d.x)<w+.4f&&d.y>-.98f&&d.y<sr.sprite.bounds.max.y*sr.transform.localScale.y;
            var c=sr.color;
            c.a=MoveTowards(c.a,cover?.27f:1,Time.unscaledDeltaTime*6);
            sr.color=c;
        }
        for(int i=0;i<glints.Length;i++){
            bool available=hero.drops[i].activeSelf;
            var drop=hero.drops[i].transform;
            if(available)drop.localPosition=V.up*(1.38f+Round(2*Sin(t*2.22f+i))/25);
            bool shine=available&&Repeat(t+i*.91f,3.8f)<.76f;
            float high=i==0?2.16f:i==1?1.52f:i==2?.64f:1.7f;
            hero.fx.pixels.Loop(ref glints[i],shine?"edge-glint":null,drop.TransformPoint(V.up*high),.47f,.81f,default,0,18);
        }
    }
    void OnDestroy(){
        foreach(var s in shapes.Values)if(s)Destroy(s);
        if(ground)Destroy(ground);
        if(plane)Destroy(plane);
        if(root)Destroy(root.gameObject);
    }
}
