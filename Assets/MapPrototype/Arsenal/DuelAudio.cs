using System.Collections.Generic;
using UnityEngine;
using static ArtKind;

// One bank and a bounded voice pool per local player. UI, defence and
// vital breaks have reserved channels, independent of the missile barrage.
public sealed class DuelAudio : MonoBehaviour {
    sealed class Cue {
        public readonly List<AudioClip> takes=new();
        public int cursor;
        public float next;
    }
    readonly Dictionary<string,Cue> bank=new();
    readonly AudioSource[] voices=new AudioSource[16];
    public int Plays {get;private set;}
    public int Loaded {get;private set;}
    public string Last {get;private set;}
    public int Roles=>bank.Count;
    public int Playing {
        get { int n=0;foreach(var s in voices)if(s.isPlaying)n++;return n; }
    }
    void Awake(){
        foreach(var clip in Resources.LoadAll<AudioClip>("DuelSounds")){
            // Pay the small decode cost once, never on the first hit.
            if(clip.loadState==AudioDataLoadState.Unloaded&&!clip.LoadAudioData()){
                Debug.LogWarning("Earshot clip unavailable: "+clip.name);continue;
            }
            string key=clip.name.Split('_')[0];
            if(!bank.TryGetValue(key,out var cue))bank.Add(key,cue=new Cue());
            cue.takes.Add(clip);Loaded++;
        }
        for(int i=0;i<voices.Length;i++){
            var src=voices[i]=gameObject.AddComponent<AudioSource>();
            src.playOnAwake=false;src.spatialBlend=0;src.dopplerLevel=0;src.loop=false;
        }
    }
    public void Play(string key,float level=.45f,float pitch=1,float gap=.052f,bool priority=false){
        if(!bank.TryGetValue(key,out var cue)||Time.unscaledTime<cue.next)return;
        int begin=priority?12:0,limit=priority?16:12;
        int slot=begin;
        for(int i=begin;i<limit;i++){
            if(!voices[i].isPlaying){slot=i;break;}
            if(voices[i].volume<voices[slot].volume)slot=i;
        }
        var s=voices[slot];
        if(s.isPlaying&&!priority&&s.volume>=level)return;
        cue.next=Time.unscaledTime+gap;
        s.clip=cue.takes[cue.cursor];
        cue.cursor=(cue.cursor+1)%cue.takes.Count;
        s.volume=level;
        s.pitch=pitch*(1+.014f*(cue.cursor%5-2));
        s.Play();Plays++;Last=key;
    }
    public void Release(Strike a,int i,bool stab){
        if(stab){Play("slash",.29f,1.35f);return;}
        switch(a.kind){
            case Bolt: Play("bolt",.18f,.85f); break;
            case Beam: Play("ray",.32f,.89f);break;
            case Pulse: Play("cast",.24f,1.25f);break;
            case Frost: Play("ice",.34f,1.12f);break;
            case Crack: if(i%2==0)Play("stone",i==0?.47f:.23f,.88f+i*.045f);break;
            case Slam: Play("stone",.48f,.95f);break;
            case Knife: case Back: case Pierce: case Rain: case Fan:
                Play("throw",a.count>3?.19f:.32f,a.kind==Pierce?1.35f:1.16f,.059f);break;
            case Moon: case Cross: Play("slash",.3f,1.12f+i*.07f);break;
            case Lift: case Spin: Play("cleave",.41f,1.13f);break;
        }
    }
    public void StrikeSound(bool weak,bool heavy,bool wood){
        if(weak){
            Play("critical",.51f,1.04f,.09f,true);
            Play("break",.32f,1.42f,.09f,true);
        }else Play(wood?"block":"hit",heavy?.43f:.29f,heavy?.81f:1.04f);
    }
}