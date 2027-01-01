using UnityEngine;
[System.Serializable] public class FoeStats {
    public string title;
    public int hp,damage;
    public float posture,speed,range,notice,wind,recovery,power,body=1,slowTime=3,weakDuration=2,weakScale=5,weakRadius=.19f;
    public bool onWhiff=true,onStagger=true,onHeavy=true,onCast=true;
    public Vector3 weakOffset=new Vector3(.32f,.9f,0);
    public Color marker=new Color(1,.19f,.06f);
}
public class DuelRules:ScriptableObject {
    public int hp=100,st=100,mp=100;
    public float posture=100,spirit=16,mana=7,poise=12,delay=1.1f,shatter=1.05f,hit=.23f,combo=.8f,swap=.23f;
    public float stop=.048f,shake=.09f,flash=.7f,slow=.35f,respawn=4,stun=1.5f,enemyShot=9,knifeRadius=.065f,boltRadius=.16f,moonRadius=.48f;
    public float stabAngle=68,daggerStab=1.15f,slipWindow=.14f,interact=2.45f,arcHeight=.9f,chargeCap=2,chargeBonus=.65f;
    [Range(0,1)] public float dodgeWindow=.67f;
    [Header("Input windows (seconds)")]
    [Min(.01f)] public float comboBuffer=.46f,actionBuffer=.25f,equipBuffer=.24f,parryTap=.085f;
    [Header("Directional openings")]
    [Min(.01f)] public float vitalCycle=5, vitalWait=.82f, vitalHasteDuration=1.25f;
    public float vitalBonus=1.55f,vitalSpeed=1.28f,vitalStamina=8;
    public int pool=80,fps=18;
    public WeaponDefinition[] arms;
    public Sprite[] stride;
    public Sprite glove;
    public Sprite ring,shard,orb,hex,moon,burn,rune,flake,trail;
    public Material ink;
    public FoeStats[] foes;
}
