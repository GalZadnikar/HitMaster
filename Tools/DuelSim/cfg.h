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
#define FREL 1.0f
#define FDMG 19
#endif
static Hero H[7]={
 {STRAIGHT,30,18,14.5f,.12f,1,1.15f,.25f,4.1f,100,20,17,8,.38f,BB(1,1,1,0,1,0,0),1,4,1,1,.55f,1,0,1,0,1,2,0,0,0,0,1,1,2.f,UN,1,1,0},
 {FIRE,20,13.5f,14.5f,.16f,2,1.6f,.35f,4.1f,95,20,17,8,.42f,BB(1,1,0,1,0,1,0),1,5,1,1,.55f,1,0,1,0,1,2,0,0,0,0,1,1,2.f,UN,1,1,0},
 {BOOM,19,15.5f,12.5f,.12f,1,2.6f,.35f,4.2f,95,20,17,8,.46f,BB(0,1,1,1,0,1,0),1,4,1,1,.55f,1,1,1,0,1,2,0,0,0,0,1,1,2.f,UN,1,1,0},
 {SPLIT,18,14,13,.12f,PAMMO,PREL,.25f,4.2f,90,16,17,9,.35f,BB(0,1,0,1,0,1,1),1,4,1,1,.55f,1,0,1,0,1,2,0,0,0,0,1,1,2.f,UN,1,1,0},
 {LOB,29,15,14.5f,.16f,2,2.6f,.45f,3.7f,115,20,17,8,.35f,BB(1,1,0,1,1,0,0),1,4,1,1,.55f,1,0,1,0,1,2,0,0,0,0,1,1,2.f,UN,1,1,0},
 {FROST,FDMG,16,14.5f,.1f,FAMMO,FREL,.18f,4.3f,90,20,17,8,.36f,BB(1,1,0,0,0,1,1),1,4,1,1,.55f,1,0,1,0,1,2,0,0,0,0,1,1,2.f,UN,1,1,0},
 {VOID,24,12.5f,14,.16f,2,2.2f,.35f,3.9f,105,24,13,14,.42f,BB(0,1,0,1,1,0,1),1,4,1,1,.55f,1,0,1,0,1,2,0,0,0,0,1,1,2.f,UN,1,1,0}};
static const char*NAME[]={"Chopper","Blaze","Boomer","Prism","Bombo","Frost","Gulp"};
#define D0 .28f
#define D1 .72f
#define RT0 .34f
#define RT1 .16f
#define E0 9.f
#define E1 2.f
#define X0 .26f
#define X1 .1f
#define SL0 .3f
#define SL1 .13f
#define WAVE .1f
//                          dodge think burst box err depth
static const float ST[6][6]={{1,1,1,1,1,-1},{.88f,.6f,1.5f,.6f,1,.9f},{1.18f,1.3f,.7f,.9f,1,.1f},{.97f,1,.9f,1.8f,1,.5f},{1,1.5f,.4f,.7f,.6f,.25f},{.95f,.8f,1.2f,1,1.25f,.6f}};
static const int THIRD[]={B_GIANT,B_DMG,B_TINY,B_DMG,B_GIANT,B_SPEED,B_GIANT}; // with the special and healing: what a hero's boxes hold at first
static const char*SN[]={"Even","Bully","Cautious","Collector","Sniper","Wild"};

static const char*ON[7][4][2]={{{"SECOND CLEAVER","QUICK HANDS"},{"BIG BOY","LIGHT FEET"},{"ULTI","-"},{"FREE THROW","HEAVY IRON"}},{{"HOT HANDS","BIG POOL"},{"LIGHT","THICK"},{"ULTI","-"},{"SLOW BURN","WILDFIRE"}},{{"FAST RANG","BOX BREAKER"},{"LUCKY","SECOND RANG"},{"TRAP","-"},{"STUN HUNTER","RAZOR RETURN"}},{{"SNAP","BIG SHARDS"},{"SLIM","CRYSTAL"},{"ULTI","-"},{"FOUR-WAY","SHARP"}},{{"QUICK","SHORT FUSE"},{"THIRD BOMB","SHORTER FUSE"},{"ULTI","-"},{"BOUNCY","BLAST"}},{{"FAST SNOW","COLD HANDS"},{"PIERCE","-"},{"ULTI","-"},{"ICE AGE","DEEP FREEZE"}},{{"HUNGER","PULL"},{"BIG BELLY","FLOAT"},{"ULTI","-"},{"WIDE HOLE","LEFTOVERS"}}};
static float BOXX=1.7f,LUCK=.5f,CATCH2=.13f,STUNX=2,BREL=1,STUNT=1,LONGER=.5f;
static void pick(Hero*h,int i,int s,int o){int k=i*100+s*10+o;switch(k){
 case 0:h->ammo++;h->reload*=1.4f;break;case 1:h->reload*=.7f;break;case 10:h->size=1.1f;h->hp*=1.15f;break;case 11:h->size=.95f;h->move*=1.08f;break;case 30:h->freeEvery=4;break;case 31:h->shotSize*=1.35f;h->dmg*=1.07f;break;
 case 100:h->reload*=.7f;break;case 101:h->psize*=1.3f;break;case 110:h->move*=1.12f;break;case 111:h->hp*=1.08f;break;case 130:h->ptime*=2.25f;break;case 131:h->burn*=1.75f;break;
 case 200:h->pspd*=1.12f;break;case 201:h->boxX=BOXX;break;case 210:h->luck=LUCK;h->longer=LONGER;break;case 211:h->ammo++;h->catchA=CATCH2;break;case 230:h->stunX=STUNX;h->stunT=STUNT;break;case 231:h->retMul=1.6f;break;
 case 300:h->sdelay=.5f;break;case 301:h->srad=1.35f;break;case 310:h->size=.93f;h->move*=1.05f;break;case 311:h->hp*=1.06f;break;case 330:h->fwd=2;break;case 331:h->cdmg*=1.25f;break;
 case 400:h->reload*=.88f;break;case 401:h->ptime*=.9f;break;case 410:h->ammo++;h->reload*=BREL;break;case 411:h->ptime*=.9f;break;case 430:h->hopKeep=2;break;case 431:h->blast*=1.12f;break;
 case 500:h->pspd*=1.1f;break;case 501:h->reload*=.85f;break;case 510:h->pierce=1;break;case 511:break;case 530:h->ice=1;h->ptime*=.6f;break;case 531:h->slow=.4015f;h->ptime*=1.6f;break;
 case 600:h->reload*=.75f;break;case 601:h->hpull*=1.15f;break;case 610:h->size=1.1f;h->hp*=1.2f;break;case 611:h->move*=1.15f;break;case 630:h->hsize*=1.25f;break;case 631:h->heal=10;break;}}
