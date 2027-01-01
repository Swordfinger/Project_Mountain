// Run from a patch-gg/pixelfx checkout at 5294518 via node --input-type=module < /path/to/Tools/RenderMountainFX.mjs.
// Copy records/mountain/*.png and catalog.json into Assets/MapPrototype/Arsenal/Resources/MountainFX.
import {loadEffect,renderFrames,spriteSheet,save,contactSheet} from "./tools/lib/fxlib.mjs";
import {PAL} from "./src/core/index.js";
const ids=[
  "melee/sword-slash",
  "melee/heavy-cleave",
  "melee/double-slash",
  "melee/uppercut",
  "melee/spin-slash",
  "melee/thrust",
  "melee/dagger-flurry",
  "melee/scythe-reap",
  "impacts/ground-slam",
  "impacts/heavy-landing",
  "impacts/hit-spark",
  "impacts/crit-hit",
  "impacts/parry",
  "impacts/shield-block",
  "impacts/ricochet",
  "arcane/arcane-orb",
  "arcane/arcane-beam",
  "arcane/spell-charge",
  "arcane/mana-burst",
  "arcane/rune-circle",
  "arcane/magic-circle-cast",
  "arcane/blink-in",
  "arcane/blink-out",
  "ice/frost-nova",
  "ice/ice-spikes",
  "ice/ice-shatter",
  "ice/snowflake-burst",
  "nature/earth-spike",
  "nature/quake",
  "projectiles/magic-missile",
  "projectiles/energy-disc",
  "projectiles/bullet-tracer",
  "holy/divine-shield",
  "holy/heal",
  "holy/heal-aoe",
  "scifi/force-field",
  "spawn/poof",
  "spawn/respawn-beam",
  "pickups/collect-burst",
  "pickups/key-glint",
  "pickups/loot-beam",
  "water/ripples",
  "water/fountain",
  "status/stunned",
  "status/slowed",
  "lightning/charge-up",
  "explosions/dirt-explosion",
  "ui/quest-complete",
  "fire/flame-pillar"
];
const catalog={clips:[]};let pixels=0;
for(let [index,alias,palette,start=0,end=1,stride=1] of [
 [0],[0,'sun-cut','fire'],[0,'foe-cut','blood'],[1,null,null,.12,.77],[2,null,'ice'],[3],[4,null,'gold'],[5],[6,null,'fire'],[7,null,null,.11,.62],
 [9,null,null,.04,.65],[10],[11],[12],[13],[15],[16],[17],[18,null,'ice',.205,.85],[19,null,null,0,1,2],
 [22,null,null,.18,.85],[23,null,null,.14,.90,2],[26,null,null,.09,.74,2],[27,null,null,.1,.81,2],
 [30],[30,'foe-disc','fire'],[31,null,'fire'],[32,null,'ice'],[34,null,null,.09,.81,2],[36],[38,null,'gold'],[40,null,'gold',0,1,2],[41,null,null,0,1,2],[43],[44],
 [8,'sundering','gold',.10,.79],[14,'steel-chip','fire'],[25,'frost-splinter','ice',.08,.75],
 [39,'edge-glint','gold'],[0,'tide-cut','ice'],[21,'evade-wisp','ice',.08,.79],
 [12,'break-flash','gold'],[17,'blade-charge','gold']
]){
 const fx=await loadEffect(ids[index]); const id=alias||fx.id.split('/')[1];
 if(palette&&!PAL[palette])throw Error(palette);
 const r=renderFrames(fx,{actor:false,fps:24,options:palette?{palette:PAL[palette]}:{}});
 r.frames=r.frames.slice(Math.floor(start*r.frames.length),Math.ceil(end*r.frames.length)).filter((_,i)=>i%stride===0);r.fps/=stride;
 const {png,json}=spriteSheet(fx,r,id), m=json.meta.pixelfx;
 const [x,y]=m.pivot,[w,h]=m.frameSize;
 catalog.clips.push({id,w,h,x,y,cols:m.columns,n:m.frames,fps:m.fps,loop:m.loop,source:fx.id});
 pixels+=json.meta.size.w*json.meta.size.h;
 save('records/mountain/'+id+'.png',png);
 save('records/mountain/'+id+'/contact.png',contactSheet(fx,r,{max:6,zoom:1}));
}
save('records/mountain/catalog.json',JSON.stringify(catalog,null,2));
console.log(catalog.clips.length, pixels*4/1048576, 'MiB');
