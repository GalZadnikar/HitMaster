#ifndef QS
#define QS 16
#endif
#ifndef QP
#define QP 4.5f
#endif
#ifndef QA
#define QA 3
#endif
#ifndef QD
#define QD 15
#endif
#ifndef QR
#define QR 1.6f
#endif
#ifndef RD
#define RD 13
#endif
#ifndef RS
#define RS 5.2f
#endif
#ifndef RR_
#define RR_ 1.6f
#endif
#ifndef RG
#define RG 2.f
#endif
#ifndef RU
#define RU 1.4f
#endif
#ifndef RB
#define RB 1.35f
#endif
#ifndef BDM
#define BDM 15
#endif
#ifndef BR
#define BR 2.2f
#endif
#ifndef BU
#define BU .8f
#endif
#ifndef BT
#define BT 50
#endif
#ifndef BS
#define BS 4
#endif
#ifndef VD
#define VD 46
#endif
#ifndef VW
#define VW .28f
#endif
#ifndef VR
#define VR 1.25f
#endif
#ifndef VRAD
#define VRAD .32f
#endif
#ifndef VU
#define VU .36f
#endif
#ifndef VC
#define VC .85f
#endif
#ifndef VB
#define VB 1.3f
#endif
// kind dmg pspd range wind ammo reload fint move hp cdmg cspd crange rad bon size burn ptime psize slow blast catch ret heal shot hops keep ice fwd free hsize hpull ultiDmg ultiNeed
// double, rapid, triple, damage, giant, tiny, speed (healing and the special are always there)
#define BB(d,r,t,g,G,y,s) ((d)|(r)<<1|1<<2|(s)<<3|(t)<<4|1<<5|(g)<<6|(G)<<7|(y)<<8)
#define UN 70
#ifndef PAMMO
#define PAMMO 1
#define PREL 1.2f
#endif
#ifndef FREL
#define FAMMO 3
#define FREL 1.3f
#define FDMG 19
#endif
static Hero H[NH]={
 {STRAIGHT,30,18,14.5f,.12f,1,1.15f,.25f,4.1f,100,20,17,8,.38f,BB(1,1,1,0,1,0,0),1,4,1,1,.55f,1,0,1,0,1,2,0,0,0,0,1,1,2.f,UN,1,1,0},
 {FIRE,28,14.5f,14.5f,.16f,2,1.8f,.35f,4.1f,95,20,17,8,.42f,BB(1,1,0,1,0,1,0),1,5,1.33f,1.15f,.55f,1,0,1,0,1,2,0,0,0,0,1,1,2.f,UN,1,1,0},
 {BOOM,20,15.5f,12.5f,.12f,1,2.6f,.35f,4.2f,95,20,17,8,.46f,BB(0,1,1,1,0,1,0),1,4,1,1,.55f,1,1,1,0,1,2,0,0,0,0,1,1,2.f,UN,1,1,0},
 {SPLIT,18,14,13,.12f,PAMMO,PREL,.25f,4.2f,90,16,17,9,.35f,BB(0,1,0,1,0,1,1),1,4,1,1,.55f,1,0,1,0,1,2,0,0,0,0,1,1,2.f,UN,1,1,0},
 {LOB,29,16,14.5f,.16f,2,2.6f,.45f,3.7f,115,20,17,8,.35f,BB(1,1,0,1,1,0,0),1,4,1,1,.55f,1,0,1,0,1,2,0,0,0,0,1,1,2.f,UN,1,1,0},
 {FROST,FDMG,16,14.5f,.1f,FAMMO,FREL,.18f,4.3f,90,20,17,8,.36f,BB(1,1,0,0,0,1,1),1,4,1,1,.55f,1,0,1,0,1,2,0,0,0,0,1,1,1.5f,UN,1,1,0},
 {VOID,24,12.5f,14,.16f,2,2.3f,.35f,3.9f,105,24,13,14,.42f,BB(0,1,0,1,1,0,1),1,4,1,1,.55f,1,0,1,0,1,2,0,0,0,0,1,1,2.f,UN,1,1,0},
 {QUILLS,QD,QS,13.5f,.13f,QA,QR,.38f,4.2f,92,20,17,8,.17f,BB(1,1,0,1,0,0,1),1,4,1,1,.55f,1,0,1,0,1,2,0,0,0,0,1,1,1.5f,UN,1,1,0,.pel=2,.ppel=4,.upel=2,.full=3,.pang=QP,.uang=7},
 {ROLL,RD,RS,14.5f,.17f,3,RR_,.45f,3.95f,108,20,17,8,.36f,BB(0,1,1,0,1,0,1),1,4,1,1,.55f,1,0,1,0,1,2,0,0,0,0,1,1,RU,UN,1,1,0,.grow=2.8f,.gdmg=RG,.gdist=8.5f,.ulk=3,.ucd=5,.ubl=RB,.ufl=.75f},
 {SEEK,BDM,9.5f,15,.15f,2,BR,.4f,4.25f,96,20,17,8,.28f,BB(1,1,0,1,0,1,0),1,4,1,1,.55f,1,0,1,0,1,2,0,0,0,0,1,1,BU,UN,1,1,0,.pel=1,.ppel=2,.upel=5,.pang=30,.uang=14,.turn=BT,.str=BS,.ugap=.17f},
 {BEAM,VD,60,16,VW,1,VR,.35f,4.0f,75,20,17,8,VRAD,BB(0,1,0,1,0,1,1),1,4,1,1,.55f,1,0,1,0,1,2,0,0,0,0,1,1,VU,UN,1,1,0,.tapR=4.5f,.tapD=.5f,.ctime=VC,.cwalk=.62f,.uwind=.4f,.ulk=4,.upel=3,.ugap=.55f,.ubl=VB,.ufl=.7f,.ustr=.4f}};
static const char*NAME[]={"Chopper","Blaze","Boomer","Prism","Bombo","Frost","Gulp","Quill","Rollo","Buzzy","Volt"};
#ifndef D0
#define D0 .26f
#endif
#ifndef D1
#define D1 .78f
#endif
#ifndef RT0
#define RT0 .34f
#endif
#ifndef RT1
#define RT1 .14f
#endif
#ifndef E0
#define E0 9.5f
#endif
#ifndef E1
#define E1 1.5f
#endif
#ifndef X0
#define X0 .26f
#endif
#ifndef X1
#define X1 .1f
#endif
#ifndef SL0
#define SL0 .3f
#endif
#ifndef SL1
#define SL1 .13f
#endif
#ifndef WAVE
#define WAVE .07f
#endif
//                          dodge think burst box err depth
static const float ST[6][6]={{1,1,1,1,1,-1},{.88f,.6f,1.5f,.6f,1,.9f},{1.18f,1.3f,.7f,.9f,1,.1f},{.97f,1,.9f,1.8f,1,.5f},{1,1.5f,.4f,.7f,.6f,.25f},{.95f,.8f,1.2f,1,1.25f,.6f}};
static const int THIRD[]={B_GIANT,B_DMG,B_TINY,B_DMG,B_GIANT,B_SPEED,B_GIANT,B_SPEED,B_GIANT,B_TINY,B_SPEED}; // with the special and healing: what a hero's boxes hold at first
static const char*SN[]={"Even","Bully","Cautious","Collector","Sniper","Wild"};

static const char*ON[NH][4][2]={{{"SECOND CLEAVER","QUICK HANDS"},{"BIG BOY","LIGHT FEET"},{"ULTI","-"},{"FREE THROW","HEAVY IRON"}},{{"HOT HANDS","BIG POOL"},{"LIGHT","THICK"},{"ULTI","-"},{"SLOW BURN","WILDFIRE"}},{{"FAST RANG","BOX BREAKER"},{"LUCKY","SECOND RANG"},{"TRAP","-"},{"STUN HUNTER","RAZOR RETURN"}},{{"SNAP","BIG SHARDS"},{"SLIM","CRYSTAL"},{"ULTI","-"},{"FOUR-WAY","SHARP"}},{{"QUICK","SHORT FUSE"},{"THIRD BOMB","SHORTER FUSE"},{"ULTI","-"},{"BOUNCY","BLAST"}},{{"FAST SNOW","COLD HANDS"},{"PIERCE","-"},{"ULTI","-"},{"ICE AGE","DEEP FREEZE"}},{{"HUNGER","PULL"},{"BIG BELLY","FLOAT"},{"ULTI","-"},{"WIDE HOLE","LEFTOVERS"}},{{"QUICK Q","THICK"},{"FAT","SNEAKERS"},{"ULTI","-"},{"SEVEN","SHARP"}},{{"DOWNHILL","BUSY LEGS"},{"SHELL","SCUTTLE"},{"ULTI","-"},{"STICKY","STUCK"}},{{"BUSY BEES","SHARP TURNS"},{"HONEY","FAST WINGS"},{"ULTI","-"},{"SISTER","BIG STING"}},{{"FAST CHARGE","BATTERY"},{"PLATES","LIGHT STEPS"},{"ULTI","-"},{"WIDE","AFTERSHOCK"}}};
static float BOXX=1.7f,LUCK=.5f,CATCH2=.13f,STUNX=2,BREL=1,STUNT=1,LONGER=.5f;
#ifndef O700
#define O700 .95f
#endif
#ifndef O701
#define O701 1.f
#endif
#ifndef O701S
#define O701S 1.35f
#endif
#ifndef O730
#define O730 .65f
#endif
#ifndef O731
#define O731 1.15f
#endif
#ifndef O800D
#define O800D 1.06f
#endif
#ifndef O830S
#define O830S 1.15f
#endif
#ifndef O800
#define O800 1.15f
#endif
#ifndef O801
#define O801 .8f
#endif
#ifndef O830
#define O830 .5f
#endif
#ifndef O831
#define O831 1.5f
#endif
#ifndef O900
#define O900 .9f
#endif
#ifndef O901
#define O901 1.06f
#endif
#ifndef O1001
#define O1001 .7f
#endif
#ifndef O1010
#define O1010 1.07f
#endif
#ifndef O1011
#define O1011 1.05f
#endif
#ifndef O1030
#define O1030 1.45f
#endif
static void pick(Hero*h,int i,int s,int o){int k=i*100+s*10+o;switch(k){
 case 0:h->ammo++;h->reload*=1.4f;break;case 1:h->reload*=.7f;break;case 10:h->size=1.1f;h->hp*=1.15f;break;case 11:h->size=.95f;h->move*=1.08f;break;case 30:h->freeEvery=4;break;case 31:h->shotSize*=1.35f;h->dmg*=1.07f;break;
 case 100:h->reload*=.7f;break;case 101:h->psize*=1.3f;break;case 110:h->move*=1.12f;break;case 111:h->hp*=1.08f;break;case 130:h->ptime*=2.25f;break;case 131:h->burn*=1.75f;break;
 case 200:h->pspd*=1.12f;break;case 201:h->boxX=BOXX;break;case 210:h->luck=LUCK;h->longer=LONGER;break;case 211:h->ammo++;h->catchA=CATCH2;break;case 230:h->stunX=STUNX;h->stunT=STUNT;break;case 231:h->retMul=1.6f;break;
 case 300:h->sdelay=.5f;break;case 301:h->srad=1.35f;break;case 310:h->size=.93f;h->move*=1.05f;break;case 311:h->hp*=1.06f;break;case 330:h->fwd=2;break;case 331:h->cdmg*=1.25f;break;
 case 400:h->reload*=.88f;break;case 401:h->ptime*=.9f;break;case 410:h->ammo++;h->reload*=BREL;break;case 411:h->ptime*=.9f;break;case 430:h->hopKeep=2;break;case 431:h->blast*=1.12f;break;
 case 500:h->pspd*=1.1f;break;case 501:h->reload*=.85f;break;case 510:h->pierce=1;break;case 511:break;case 530:h->ice=1;h->ptime*=.6f;break;case 531:h->slow=.4015f;h->ptime*=1.6f;break;
 case 600:h->reload*=.75f;break;case 601:h->hpull*=1.15f;break;case 610:h->size=1.1f;h->hp*=1.2f;break;case 611:h->move*=1.15f;break;case 630:h->hsize*=1.25f;break;case 631:h->heal=10;break;
 case 700:h->reload*=O700;break;case 701:h->pang*=O701;h->uang*=O701;h->shotSize*=O701S;break;case 710:h->size=1.1f;h->hp*=1.15f;break;case 711:h->move*=1.08f;break;case 730:h->pel+=1;h->ppel+=1;h->upel+=1;h->dmg*=O730;break;case 731:h->dmg*=O731;break;
 case 800:h->pspd*=O800;h->dmg*=O800D;break;case 801:h->reload*=O801;break;case 810:h->hp*=1.1f;break;case 811:h->move*=1.1f;break;case 830:h->gdist*=O830;h->shotSize*=O830S;break;case 831:h->hslow=O831;break;
 case 900:h->reload*=O900;break;case 901:h->turn*=O901;break;case 910:h->heal=2;break;case 911:h->move*=1.1f;break;case 930:h->freeEvery=6;break;case 931:h->dmg*=1.12f;break;
 case 1000:h->ctime*=.75f;break;case 1001:h->reload*=O1001;break;case 1010:h->hp*=O1010;break;case 1011:h->cwalk=1.f;h->move*=O1011;break;case 1030:h->shotSize*=O1030;break;case 1031:h->echo=.18f;break;}}
