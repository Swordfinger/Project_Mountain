using UnityEngine;
public enum ArtKind { Cut, Slam, Crack, Spin, Lift, Bolt, Frost, Beam, Pulse, Knife, Pierce, Back, Rain, Fan, Stab, Draw, Cross, Moon, Slip }
[System.Serializable] public class Strike {
    public string title;
    public ArtKind kind;
    public float wind,live,end,mp,st,reach,arc,delay,step,move=.22f,knock,posture,cd,buffer=.72f,speed=18,spread,weak=1;
    public int damage,count=1;
    public float Total=>wind+live+end;
    public Sprite icon;
}
public class WeaponDefinition:ScriptableObject {
    public int index;
    public ValeItem item;
    public Sprite held,sheath,missile;
    public GameObject pickup;
    public Color tint;
    [Header("Staff • crystal and current")]
    public Vector3 crystalOffset=new Vector3(.0008f,1.52f,0);
    [Min(.1f)] public float staffScale=1;
    [Min(.01f)] public float beamWidth=1.66f,beamDuration=.43f,minimumCast=.03f;
    public Color CrystalColor=>tint;
    public Strike[] attacks,skills;
    public Strike alternate;
    public float facing=65,blockCost=.6f,guardSpeed=.3f,turn=900,roll=2.5f,rollLock=.8f;
    public float start=.05f,perfect=.1f,immune=.15f,counter=.45f,release=.17f,quick=.06f;
    public float shieldOpen=8,drain=12,perDamage=.5f;
}
