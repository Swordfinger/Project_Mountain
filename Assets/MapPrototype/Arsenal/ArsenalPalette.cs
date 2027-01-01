using UnityEngine;
public sealed class ArsenalPalette : MonoBehaviour {
    public Sprite[] icons,marks;
    public TrailRenderer bladeTrail;
    [Range(.02f,.1f)] public float lightStop=.037f,heavyStop=.078f;
    [Range(.01f,1)] public float focusSpeed=.15f;
    [Range(4,8)] public int sectors=8;
    [Range(30,100)] public float deadZone=72;
    [Range(0,6)] public float hysteresis=2;
    public Sprite Icon(Strike a)=>a!=null&&(int)a.kind<icons.Length&&icons[(int)a.kind]?icons[(int)a.kind]:a?.icon;
    public static string Info(ArtKind k)=>k switch{
        ArtKind.Slam=>"蓄力下劈，重创架势",ArtKind.Crack=>"前方七段地裂，单次命中",ArtKind.Spin=>"环身挥斩，击退周围敌人",ArtKind.Lift=>"防御成功后挑起巨剑",
        ArtKind.Frost=>"指定区域，冰刺减速",ArtKind.Beam=>"贯穿前方的魔力光束",ArtKind.Pulse=>"释放法力，推开近敌",
        ArtKind.Pierce=>"精准穿刺，强化破绽伤害",ArtKind.Back=>"后撤并向原方向投掷",ArtKind.Rain=>"向前连续投掷七枚飞刀",ArtKind.Fan=>"向四周投出十二枚飞刀",
        ArtKind.Draw=>"踏步拔刀，见切后加速",ArtKind.Cross=>"见切成功后交叉反击",ArtKind.Moon=>"三段连斩，放出月牙剑气",ArtKind.Slip=>"短暂侧身化解正面攻击",_=>""};
}