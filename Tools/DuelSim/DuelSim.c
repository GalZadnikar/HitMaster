// HitMaster duel simulator: the rules of Fighter / Projectile / BlackHole / FirePatch / BonusBox / EnemyAI, circle islands, no map hazards.
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <math.h>
#include <stdint.h>
typedef struct {float x,z;} V;
static uint64_t S=88172645463325252ULL;
static inline float R(){S^=S<<13;S^=S>>7;S^=S<<17;return (float)((S>>11)*(1.0/9007199254740992.0));}
static inline float RR(float a,float b){return a+(b-a)*R();}
static inline V v(float x,float z){V a={x,z};return a;}
static inline V add(V a,V b){return v(a.x+b.x,a.z+b.z);} static inline V sub(V a,V b){return v(a.x-b.x,a.z-b.z);}
static inline V mul(V a,float s){return v(a.x*s,a.z*s);} static inline float dot(V a,V b){return a.x*b.x+a.z*b.z;}
static inline float len(V a){return sqrtf(dot(a,a));} static inline V nrm(V a){float l=len(a);return l>1e-6f?mul(a,1/l):v(0,1);}
static inline V rot(V d,float deg){float a=deg*(float)M_PI/180,c=cosf(a),s=sinf(a);return v(d.x*c+d.z*s,-d.x*s+d.z*c);}
static inline float cl(float x,float a,float b){return x<a?a:x>b?b:x;} static inline float lp(float a,float b,float t){return a+(b-a)*t;}
enum{STRAIGHT,FIRE,BOOM,SPLIT,LOB,FROST,VOID};
enum{B_DOUBLE,B_RAPID,B_HEAL,B_SPEED,B_TRIPLE,B_SPEC,B_DMG,B_GIANT,B_TINY,NB};
#ifndef GSIZE
#define GSIZE 1.3f
#define GTOUGH .5f
#define TSIZE .65f
#define TSPEED 1.3f
#define DX 2.f
#define DTIME 6
#endif
static float TRAPR=1.25f,TRAPSTUN=2.5f,TRAPARM=.35f,TRAPLIFE=12,TRAPDMG=0,TRAPFLY=.7f,BOOMR=3.2f,BOOMT=1.9f,BOOMEDGE=.6f;static int TRAPN=1;
#define DT (1.f/60)
typedef struct {
  int kind; float dmg,pspd,range,wind; int ammo; float reload,fint,move,hp,cdmg,cspd,crange,rad; int bon; // bon = bit mask
  float size,burn,ptime,psize,slow,blast,catchA,retMul,heal,shotSize; int hops,hopKeep,ice,fwd,freeEvery; float hsize,hpull; float ultiDmg,ultiNeed; float sdelay,srad; int star; int p1,p2,p3; float boxX,stunX,luck,stunT,longer; int pierce,ulk; // ulk: 1 = the ulti is a trap, 2 = a giant slow bomb
  // p1!=p2: the three bonuses picked for the boxes, all equally likely (see BoxBonuses.cs)
} Hero;
#include "cfg.h"
typedef struct {float dodge,react,err,i0,i1,l0,l1,box,trap,split,think0,think1,burst,punish,wa,wb,depth,extra;} AI;
typedef struct {
  Hero h; V p,mv,kn,drag,vel; float hp,ammo,fire,slowT,chT,chM,stun,inv,burnT,wind; int winding; V wd; float wdist; int wulti,wice; float dbl; V dd; float ddist; int dead; float down;
  float ulti; int ultiOn; float bon[NB]; int team; int throws,hits; float dealt; int nth;
  // ai
  AI a0; float skill; int style; V wt; float nw,nt; int dg; float ds,dr; int holeId,holeMiss; float holeAt; float ph,per; int wait,left;
} F;
typedef struct {int on,own,kind,slot,power,ulti,ret,id,ice; V p,d,tgt,o; float spd,range,dmg,rad,blast,trav,life,delay,pt,lt,lf,base,bb; int hop,touched,eval;float sl;int bxm;} P;
typedef struct {int on,own,ice; V p; float r,age,dur,tick,slow;} Pa;
typedef struct {int on,own,power,id,sw; V p; float age,dur,r,bite,dmg,pull;} Ho;
typedef struct {int on,isl; V p; float hp,age,air; int type;} Bx;
#define NP 96
#define NPa 96
static F f[2]; static P pr[NP]; static Pa pa[NPa]; static Ho ho[8]; static Bx bx[6]; static float T; static int ids; static float nextEv,evRound; static int lastIsl,islStreak,lastTrap,kindStreak;
static int NEWAI=0;
static V ctr(int t){return v(0,t?6.9f:-6.9f);} static float fw(int t){return t?-1:1;}
static V clampI(int t,V p,float pad){V o=sub(p,ctr(t));float r=6-pad,l=len(o);if(l>r)o=mul(o,r/l);float al=o.z*fw(t);if(al<-1.5f)o.z+=fw(t)*(-1.5f-al);return add(ctr(t),o);}
static int onI(int t,V p){return len(sub(p,ctr(t)))<=6;}
static V rnd(int t){for(int i=0;i<12;i++){float a=RR(0,6.2831853f),r=5.3f*sqrtf(R());V o=v(r*cosf(a),r*sinf(a));if(o.z*fw(t)>=-1.5f)return add(ctr(t),o);}return ctr(t);}
static V zone(int t){return add(ctr(t),v(0,fw(t)));}
static float dscale(F*q){return q->bon[B_DMG]>0?DX:1;}
static float sz(F*q){return q->h.size*(q->bon[B_GIANT]>0?GSIZE:1)*(q->bon[B_TINY]>0?TSIZE:1);}
static float tough(F*q){return q->bon[B_GIANT]>0?GTOUGH:1;}
typedef struct {int on,own;V p;float age;} Tr;static Tr tr[16];
static P* spawn(int own,int slot,V o,V d,V tgt,float spd,float range,float dmg,int power,int ulti,int ice){
  for(int i=0;i<NP;i++)if(!pr[i].on){P*p=&pr[i];memset(p,0,sizeof*p);p->on=1;p->own=own;p->slot=slot;F*q=&f[own];p->kind=slot?STRAIGHT:q->h.kind;p->power=power;p->ulti=ulti;p->id=++ids;p->ice=ice;p->p=p->o=o;p->d=d;p->tgt=tgt;p->spd=spd;p->range=range;p->dmg=p->base=dmg;
    p->rad=(slot?0.32f:q->h.rad)*q->h.shotSize;p->blast=1.7f*q->h.blast;if(power){if(p->kind==LOB)p->blast*=1.5f;else if(p->kind==STRAIGHT&&!slot)p->rad*=2.2f;else if(p->kind==BOOM)p->rad*=1.7f;}p->bb=p->blast;if(slot){p->delay=.24f*q->h.sdelay;p->rad*=q->h.srad;}
    if(p->kind==LOB)p->lf=cl(len(sub(tgt,o))/fmaxf(1,spd),.6f,1.15f)*q->h.ptime;
    if(ulti&&q->h.ulk==1){p->kind=LOB;p->blast=TRAPR;p->lf=TRAPFLY;p->ret=0;}if(ulti&&q->h.ulk==2){p->blast=p->bb=BOOMR*q->h.blast;p->lf=BOOMT*q->h.ptime;p->hop=99;}return p;}
  return 0;}
static void volley(int i,V d,float dist,int ulti,int ice){F*q=&f[i];q->throws++;int power=ulti||q->bon[B_SPEC]>0;float dm=q->h.dmg*dscale(q)*(ulti?q->h.ultiDmg:1);
  int n=q->bon[B_TRIPLE]>0?3:1;for(int k=0;k<n;k++){V dd=k==0?d:rot(d,k==1?-18:18);V tg=add(q->p,mul(dd,cl(dist,4,q->h.range)));spawn(i,0,add(q->p,mul(dd,.6f)),dd,tg,q->h.pspd,q->h.range,dm,power,ulti,k==0&&ice);}}
static int canThrow(F*q){return !q->dead&&!q->winding&&q->stun<=0&&q->fire<=0&&q->ammo>=1&&q->dbl<=0;}
static int canUlti(F*q){return !q->dead&&!q->winding&&q->stun<=0&&q->ultiOn&&q->ulti>=1&&q->dbl<=0;}
static void startThrow(F*q,V d,float dist,int ulti){q->winding=1;q->wind=q->h.wind+q->a0.extra;q->wd=nrm(d);q->wdist=dist;q->wulti=ulti;q->wice=(q->h.kind==FROST)&&(ulti||q->ammo>=q->h.ammo||q->h.ice);}
static void kill(F*q){q->hp=0;q->dead=1;q->down=5;q->winding=0;q->dbl=0;q->stun=0;memset(q->bon,0,sizeof q->bon);}
static void healF(F*q,float a){if(!q->dead)q->hp=fminf(q->h.hp,q->hp+a);}
static void hit(int vi,float dm,V dir,int own){F*q=&f[vi];if(q->dead||q->inv>0)return;dm*=tough(q);if(q->stun>0)dm*=1+f[own].h.stunX;dm=fminf(dm,q->hp);q->hp-=dm;q->kn=mul(nrm(dir),6);q->slowT=.25f;F*a=&f[own];a->hits++;a->dealt+=dm;if(a->h.heal>0)healF(a,a->h.heal);if(a->ultiOn&&a->ulti<1)a->ulti=fminf(1,a->ulti+dm/a->h.ultiNeed);if(q->hp<=1e-3f)kill(q);}
static int PU;static void patch(int own,V p,int power,float scale,int ice){int o=1-own;if(!onI(o,p))return;for(int i=0;i<NPa;i++)if(!pa[i].on){Hero*h=&f[own].h;Pa*a=&pa[i];a->on=1;a->own=own;a->ice=ice;a->p=p;a->age=0;a->r=.85f*scale*h->psize;a->dur=(ice?3.5f:3)*h->ptime;if(power){a->r*=1.5f;a->dur*=1.6f;}a->tick=ice?0:h->burn*(PU?h->ultiDmg:1);a->slow=ice?h->slow:1;return;}}
static void hole(int own,V p,int power,int ulti){for(int i=0;i<8;i++)if(!ho[i].on){Ho*h=&ho[i];Hero*q=&f[own].h;h->on=1;h->own=own;h->power=power;h->id=++ids;h->sw=0;h->p=p;h->age=0;h->dur=1.5f;h->r=2.08f*q->hsize;h->bite=1.44f*q->hsize;h->pull=2.3f*q->hpull;h->dmg=q->cdmg*dscale(&f[own])*(ulti?q->ultiDmg:1);if(power){h->dur*=1.6f;h->r*=1.4f;h->bite*=1.4f;}return;}}
static void bonus(F*q,int t){if(!(q->h.bon>>t&1))t=B_SPEC;if(t==B_HEAL){healF(q,25*q->h.hp/100);return;}q->bon[t]=(t==B_RAPID?6:t==B_DMG?DTIME:8)*(1+q->h.longer);}
static void boxHit(int b,float dm,int own){Bx*x=&bx[b];dm*=1+f[own].h.boxX;float was=x->hp;x->hp-=dm;F*a=&f[own];if(x->type==B_HEAL&&x->isl==own)healF(a,(was-fmaxf(0,x->hp))*.4f*a->h.hp/100);if(x->hp<=0){x->on=0;if(x->isl==own)bonus(a,x->type);}}
static void splitP(P*p){F*q=&f[p->own];p->on=0;if(p->kind==VOID){hole(p->own,p->p,p->power,p->ulti);return;}
  static const float A2[]={-90,90},A4[]={-90,-45,45,90};int n=p->power?4:2;const float*A=p->power?A4:A2;V o=p->p,d=p->d;int own=p->own;float sd=q->h.cdmg*dscale(q)*(p->ulti?q->h.ultiDmg:1);if(q->h.fwd>1){n=2;A=A2;}for(int i=0;i<n;i++)spawn(own,1,o,rot(d,A[i]),o,q->h.cspd,q->h.crange,sd,0,0,0);if(q->h.fwd)spawn(own,1,o,d,o,q->h.cspd,q->h.crange,sd,0,0,0);if(q->h.star)spawn(own,1,o,rot(d,180),o,q->h.cspd,q->h.crange,sd,0,0,0);if(q->h.fwd>1){spawn(own,1,o,rot(d,-60),o,q->h.cspd,q->h.crange,sd,0,0,0);spawn(own,1,o,rot(d,60),o,q->h.cspd,q->h.crange,sd,0,0,0);}}
static void endAt(P*p){if(p->kind==FIRE){PU=p->ulti;patch(p->own,p->p,p->power,1.6f,0);PU=0;}else if(p->kind==VOID)hole(p->own,p->p,p->power,p->ulti);p->on=0;}
static void explode(P*p){int own=p->own,vi=1-own;F*q=&f[vi];int any=0;V c=p->tgt;V o=sub(q->p,c);if(p->ulti&&f[own].h.ulk==1){if(onI(vi,c))for(int i=0;i<16;i++)if(!tr[i].on){tr[i]=(Tr){1,own,c,0};break;}p->on=0;return;}
  if(!q->dead&&q->inv<=0&&len(o)<=p->blast+.6f*sz(q)*.5f){hit(vi,p->dmg*(p->ulti&&f[own].h.ulk==2&&len(o)>p->blast*.55f?BOOMEDGE:1),len(o)>.1f?o:p->d,own);any=1;}
  for(int i=0;i<6;i++)if(bx[i].on&&bx[i].air<=0&&len(sub(bx[i].p,c))<=p->blast+.6f){boxHit(i,p->dmg,own);any=1;}
  Hero*h=&f[own].h;static const float BD[]={2.8f,2.2f,2.0f},BM[]={.6f,.35f,.35f};
  if(!any&&p->hop<h->hops+(h->hopKeep==2)){p->o=c;p->tgt=add(c,mul(p->d,BD[p->hop]));p->dmg=p->base*(h->hopKeep==2?1.f:h->hopKeep?.7f:BM[p->hop]);p->blast=p->bb*(h->hopKeep==2?1:.85f);p->lf=.53f;p->lt=0;p->hop++;p->eval=0;return;}p->on=0;}
static V clo(V a,V b,V c){V ab=sub(b,a);float t=cl(dot(sub(c,a),ab)/fmaxf(1e-6f,dot(ab,ab)),0,1);return add(a,mul(ab,t));}
static void stepP(P*p){float dt=DT;F*own=&f[p->own];if(p->delay>0){p->delay-=dt;if(p->delay>0)return;dt=-p->delay;}p->life+=dt;
  if(p->kind==LOB){p->lt+=dt/p->lf;V x=add(p->o,mul(sub(p->tgt,p->o),fminf(1,p->lt)));p->p=x;if(p->lt>=1)explode(p);return;}
  if(p->ret){V b=sub(own->p,p->p);if(len(b)<=.9f||p->life>8){if(len(b)<=.9f&&own->h.catchA>0&&!own->dead)own->ammo=fminf(own->h.ammo,own->ammo+own->h.catchA);p->on=0;return;}p->d=nrm(b);}
  float st=p->spd*(p->ret?1.25f:1)*dt;V a=p->p,b=add(a,mul(p->d,st));
  int thru=p->kind==FROST&&own->h.pierce;if(!p->ret)for(int i=0;i<6;i++)if(bx[i].on&&bx[i].air<=0&&!(p->bxm>>i&1)){V c=clo(a,b,bx[i].p);if(len(sub(bx[i].p,c))<=p->rad+.6f){if(thru){p->bxm|=1<<i;boxHit(i,p->dmg,p->own);continue;}p->p=c;boxHit(i,p->dmg,p->own);if(p->kind==BOOM){p->ret=1;p->touched=0;}else if(p->kind==SPLIT||p->kind==VOID)splitP(p);else endAt(p);return;}}
  int vi=1-p->own;F*q=&f[vi];if(!q->dead&&q->inv<=0&&!p->touched){V c=clo(a,b,q->p);if(len(sub(q->p,c))<=p->rad+.6f*sz(q)){p->touched=1;if(!thru)p->p=c;hit(vi,p->dmg*(p->ret?own->h.retMul:1),p->d,p->own);if(p->kind!=BOOM&&!thru){endAt(p);return;}}}
  p->p=b;p->trav+=st;if(p->ice){p->pt+=st;while(p->pt>=.9f){p->pt-=.9f;patch(p->own,sub(p->p,mul(p->d,p->pt)),p->power,1,1);}}
  if(p->ret)return;int out=fabsf(b.x)>8.4f||fabsf(b.z)>13.3f;if(p->trav<p->range&&!out)return;if(p->kind==BOOM){p->ret=1;p->touched=0;}else if(p->kind==SPLIT||p->kind==VOID)splitP(p);else endAt(p);}
// ---- AI
static AI mk(float t,int st){AI a;t=cl(t,0,1);
  if(!NEWAI){a.dodge=cl(.55f*lp(.5f,1.35f,t),0,1);a.react=.2f*lp(1.6f,.7f,t);a.err=5*lp(1.9f,.4f,t);float k=lp(1.3f,.85f,t);a.i0=1.3f*k;a.i1=2.4f*k;a.l0=lp(0,.45f,t);a.l1=lp(.55f,1,t);a.box=.45f;a.trap=.85f;a.split=.5f;a.extra=.18f;a.wa=.5f;a.wb=1.3f;a.depth=-1;a.burst=0;a.punish=0;a.think0=a.think1=0;return a;}
  a.dodge=lp(D0,D1,t);a.react=lp(RT0,RT1,t);a.err=lp(E0,E1,t);a.l0=lp(0,.5f,t);a.l1=lp(.5f,1,t);a.box=.40f;a.trap=lp(.6f,.95f,t);a.split=.5f;a.extra=lp(X0,X1,t);a.wa=.5f;a.wb=1.3f;a.depth=-1;a.burst=lp(.25f,.6f,t);a.punish=lp(0,.7f,t);a.think0=lp(.55f,.08f,t);a.think1=lp(1.7f,.6f,t);a.i0=a.i1=0;
  a.dodge*=ST[st][0];a.think0*=ST[st][1];a.think1*=ST[st][1];a.burst*=ST[st][2];a.box*=ST[st][3];a.err*=ST[st][4];a.depth=ST[st][5];a.dodge=cl(a.dodge,0,.95f);a.burst=cl(a.burst,0,1);a.box=cl(a.box,0,.9f);return a;}
static int fireAt(V p,int team,float m,int end){for(int i=0;i<NPa;i++)if(pa[i].on&&pa[i].own!=team&&len(sub(pa[i].p,p))<pa[i].r+m)return 1;return 0;}
static int trapWay(F*q,V b){for(int i=0;i<16;i++)if(tr[i].on&&tr[i].own!=q->team&&len(sub(clo(q->p,b,tr[i].p),tr[i].p))<TRAPR+.4f)return 1;return 0;}
static V wander(F*q){V b=rnd(q->team);AI*a=&q->a0;for(int k=0;k<(a->depth>=0?2:0);k++){V c=rnd(q->team);float want=ctr(q->team).z+fw(q->team)*lp(-1.5f,5,a->depth);if(fabsf(c.z-want)<fabsf(b.z-want))b=c;}
  if(R()>a->trap)return b;for(int i=0;i<8&&(fireAt(b,q->team,.5f,1)||trapWay(q,b));i++)b=rnd(q->team);return b;}
static int pickBox(F*q){int best=-1;float bd=1e9f;for(int i=0;i<6;i++)if(bx[i].on&&bx[i].air<=0){float d=len(sub(bx[i].p,q->p));if(d>=q->h.range-.5f)continue;if(d<bd){bd=d;best=i;}}return best;}
static void ai(F*q){if(NEWAI&&q->nt>1e8f&&!q->wait)q->nt=T;F*t=&f[1-q->team];AI*a=&q->a0;
  if(NEWAI){float w=sinf((T+q->ph)*6.2832f/q->per)*WAVE;q->a0=mk(q->skill+w,q->style);}
  if(q->dead){q->mv=v(0,0);q->wait=0;q->nt=fmaxf(q->nt>1e8f?0:q->nt,T+.6f);return;}
  V move=v(0,0);
  // incoming
  for(int i=0;i<NP;i++){P*p=&pr[i];if(!p->on||p->own==q->team||p->eval)continue;float lat;if(p->kind==LOB){V o=sub(q->p,p->tgt);if(len(o)>p->blast+.6f*sz(q)+.45f)continue;lat=o.x;}else{if(p->ret)continue;V r=sub(q->p,p->p);if(dot(r,p->d)<=0)continue;lat=r.x*p->d.z-r.z*p->d.x;if(fabsf(lat)>.6f*sz(q)+p->rad+.45f)continue;}
    p->eval=1;if(R()>a->dodge)continue;q->dg=p->id;q->ds=fabsf(lat)<.05f?(R()<.5f?-1:1):(lat>0?1:-1);q->dr=T+a->react;}
  P*d=0;if(q->dg){for(int i=0;i<NP;i++)if(pr[i].on&&pr[i].id==q->dg)d=&pr[i];if(!d)q->dg=0;}
  if(d){int lob=d->kind==LOB;if(!lob&&dot(sub(q->p,d->p),d->d)<=0){q->dg=0;d=0;}else if(T>=q->dr){if(lob){V w=sub(q->p,d->tgt);move=len(w)>.2f?nrm(w):v(q->ds,0);}else{V pp=mul(v(d->d.z,-d->d.x),q->ds);V pb=add(q->p,mul(pp,1.2f));if(len(sub(clampI(q->team,pb,.7f),pb))>.5f){q->ds=-q->ds;pp=mul(pp,-1);}move=pp;}}}
  if(!q->dg){if(T>=q->nw||len(sub(q->p,q->wt))<.4f||fireAt(q->p,q->team,.3f,0)){q->wt=wander(q);q->nw=T+RR(a->wa,a->wb);}V to=sub(q->wt,q->p);if(len(to)>.2f)move=nrm(to);}
  for(int i=0;i<8;i++)if(ho[i].on&&ho[i].own!=q->team&&ho[i].age<ho[i].dur&&len(sub(q->p,ho[i].p))<ho[i].r+.2f){if(q->holeId!=ho[i].id){q->holeId=ho[i].id;q->holeMiss=R()>.35f+.65f*a->dodge;q->holeAt=T+a->react*1.8f;}if(!q->holeMiss&&T>=q->holeAt){V w=sub(q->p,ho[i].p);if(len(w)<.2f)w=add(sub(zone(q->team),q->p),v(.1f,0));V pb=add(q->p,nrm(w));V bk=sub(clampI(q->team,pb,.7f),pb);if(len(bk)>.316f)w=add(add(nrm(w),mul(nrm(bk),.9f)),mul(nrm(v(w.z,-w.x)),.8f));move=nrm(w);q->nw=0;}break;}
  q->mv=move; // desired dir, speed applied later
  int two=q->h.kind==SPLIT||q->h.kind==VOID;
  if(t->dead){if(T>=q->nt&&canThrow(q)&&!two){int b=pickBox(q);if(b>=0){V to=sub(bx[b].p,q->p);startThrow(q,to,len(to),0);if(NEWAI){q->wait=1;q->left=q->ammo>=2;q->nt=1e9f;}else q->nt=T+RR(a->i0,a->i1)*.6f;}}return;}
  if(two){int any=0;for(int i=0;i<NP;i++)if(pr[i].on&&pr[i].own==q->team&&pr[i].slot==0){any=1;P*b=&pr[i];float reach=q->h.kind==VOID?1.36f:q->h.crange;V r=sub(t->p,b->p);float al=dot(r,b->d),la=fabsf(r.x*b->d.z-r.z*b->d.x);if(!NEWAI){if(al<=.3f&&al>-1.5f&&la<=reach&&(q->h.kind==VOID||la>.9f)&&b->trav>=1.5f){splitP(b);return;}}else{if(b->sl==0&&al<=.3f&&al>-1.5f&&la<=reach&&(q->h.kind==VOID||la>.9f)&&b->trav>=1.5f)b->sl=T+RR(0,lp(SL0,SL1,cl(q->skill,0,1)));if(b->sl>0&&T>=b->sl){splitP(b);return;}}}if(any)return;}
  if(NEWAI&&q->wait&&canThrow(q)){q->wait=0;q->nt=T+(q->left?(R()<a->burst?RR(.03f,.25f):RR(a->think0,a->think1)+.4f):RR(a->think0,a->think1));}
  if(NEWAI&&q->nt>T&&q->ammo>=1&&(t->stun>0||t->chT>0||t->winding)&&R()<a->punish*DT*4)q->nt=T;
  if(T<q->nt||!(canThrow(q)||canUlti(q)))return;
  float fl=q->h.kind==LOB?.9f:len(sub(t->p,q->p))/q->h.pspd,tr=fl+q->h.wind+a->extra,ld=RR(a->l0,a->l1);V pd=clampI(1-q->team,add(t->p,mul(t->vel,tr*ld)),.7f);V dr=sub(pd,q->p);float dist=len(dr);dr=rot(dr,RR(-a->err,a->err));
  if(q->h.kind==SPLIT&&R()<a->split&&dist>4){V s=mul(nrm(v(dr.z,-dr.x)),R()<.5f?-1:1);dr=sub(add(pd,mul(s,RR(2,4))),q->p);}
  int b=R()<a->box?pickBox(q):-1;if(b>=0){dr=sub(bx[b].p,q->p);dist=len(dr);}
  int ul=b<0&&canUlti(q)&&(!NEWAI||t->stun>0||t->winding||t->chT>0||dist<8||R()<.35f);if(NEWAI&&!ul&&!canThrow(q)){q->nt=T+.15f;return;}if(!ul&&!canThrow(q))return;startThrow(q,dr,dist,ul);
  if(!NEWAI)q->nt=T+RR(a->i0,a->i1);
  else if(ul)q->nt=T+q->wind+RR(.25f,.6f);else{q->wait=1;q->left=q->ammo>=2;q->nt=1e9f;}
}
static void stepF(F*q){float dt=DT;q->fire-=dt;q->slowT-=dt;q->chT-=dt;q->burnT-=dt;q->stun-=dt;q->inv-=dt;for(int i=0;i<NB;i++)q->bon[i]-=dt;
  if(q->dead){q->down-=dt;if(q->down<=0){int ulti=q->ultiOn;(void)ulti;q->dead=0;q->hp=q->h.hp;q->ammo=q->h.ammo;q->p=rnd(q->team);q->inv=2.7f;q->mv=q->kn=q->vel=v(0,0);q->nt=T+1.4f;q->fire=q->slowT=q->chT=q->stun=0;}return;}
  if(q->ammo<q->h.ammo)q->ammo=fminf(q->h.ammo,q->ammo+dt/(q->h.reload*(q->bon[B_RAPID]>0?.35f:1)));
  if(q->winding){q->wind-=dt;if(q->wind<=0){q->winding=0;volley(q->team,q->wd,q->wdist,q->wulti,q->wice);if(q->wulti)q->ulti=0;else{q->ammo=fmaxf(0,q->ammo-1);q->nth++;if(q->bon[B_DOUBLE]>0||(q->h.freeEvery&&q->nth%q->h.freeEvery==0)){q->dbl=.16f;q->dd=q->wd;q->ddist=q->wdist;}}q->fire=q->h.fint;}}
  else if(q->dbl>0){q->dbl-=dt;if(q->dbl<=0&&q->stun<=0)volley(q->team,q->dd,q->ddist,0,0);}
}
static V vel[2];
static void moveF(F*q){float dt=DT;if(q->dead)return;V des=v(0,0);if(q->stun<=0){float s=q->h.move;if(q->bon[B_SPEED]>0)s*=1.5f;if(q->bon[B_TINY]>0)s*=TSPEED;if(q->slowT>0)s*=.35f;else if(q->winding)s*=.55f;if(q->chT>0)s*=q->chM;des=mul(q->mv,s);}
  V*m=&vel[q->team];V dv=sub(des,*m);float l=len(dv),mx=45*dt;*m=l<=mx?des:add(*m,mul(dv,mx/l));q->kn=mul(q->kn,expf(-9*dt));V a=add(q->p,mul(add(add(*m,q->kn),q->drag),dt));q->drag=v(0,0);
  for(int i=0;i<6;i++)if(bx[i].on&&bx[i].air<=0){V o=sub(a,bx[i].p);float mn=1.05f,ll=len(o);if(ll<mn&&ll>.01f)a=add(bx[i].p,mul(o,mn/ll));}
  a=clampI(q->team,a,.7f);q->vel=mul(sub(a,q->p),1/dt);q->p=a;}
static void putBox(int is){int c=0,fr=-1;for(int i=0;i<6;i++){if(bx[i].on&&bx[i].isl==is)c++;if(!bx[i].on)fr=i;}if(c<2&&fr>=0){V p=rnd(is);if(fabsf(p.x)<4.1f){int ty;Hero*bh=&f[is].h;int full=f[is].hp>=bh->hp;if(bh->p1!=bh->p2){int c3[3]={bh->p1,bh->p2,bh->p3},k3=(int)(R()*3);ty=c3[k3];if(ty==B_HEAL&&full)ty=c3[(k3+1+(R()<.5f))%3];}else do ty=(int)(R()*NB);while(!(bh->bon>>ty&1)||(ty==B_HEAL&&full));bx[fr]=(Bx){1,is,p,50,0,1.14f,ty};}}}
static void world(){
  for(int i=0;i<NPa;i++)if(pa[i].on){Pa*p=&pa[i];p->age+=DT;if(p->age>=p->dur){p->on=0;continue;}F*q=&f[1-p->own];if(q->dead)continue;if(len(sub(q->p,p->p))>p->r+.25f)continue;if(p->slow<1&&q->inv<=0){q->chM=p->slow;q->chT=fmaxf(q->chT,.5f);}if(p->tick>0&&q->inv<=0&&q->burnT<=0){q->burnT=.5f;float d=fminf(p->tick*tough(q),q->hp);q->hp-=d;f[p->own].dealt+=d;if(q->hp<=1e-3f)kill(q);}}
  for(int i=0;i<8;i++)if(ho[i].on){Ho*h=&ho[i];h->age+=DT;F*q=&f[1-h->own];V o=sub(q->p,h->p);float l=len(o);int gr=!q->dead&&q->inv<=0;if(h->age<h->dur){if(gr&&l<=h->r&&l>=.02f){float s=fminf(1,h->age/.15f)*h->pull;q->drag=add(q->drag,mul(o,-s*fminf(1,l/.4f)/l));}if(h->power)for(int k=0;k<NP;k++)if(pr[k].on&&pr[k].own!=h->own&&len(sub(pr[k].p,h->p))<=h->r){pr[k].on=0;h->sw++;}}
    else{if(gr&&l<=h->bite)hit(1-h->own,h->dmg,l>.1f?o:v(0,fw(h->own)),h->own);if(h->sw){int n=h->sw>3?3:h->sw;V to=nrm(sub(q->p,h->p));for(int k=0;k<n;k++)spawn(h->own,1,h->p,rot(to,(k-(n-1)*.5f)*22),h->p,f[h->own].h.cspd,f[h->own].h.crange,h->dmg,0,0,0);}h->on=0;}}
  for(int i=0;i<16;i++)if(tr[i].on){Tr*t=&tr[i];t->age+=DT;if(t->age>=TRAPLIFE){t->on=0;continue;}F*q=&f[1-t->own];if(t->age<TRAPARM||q->dead||q->inv>0||len(sub(q->p,t->p))>TRAPR)continue;t->on=0;if(TRAPDMG>0)hit(1-t->own,f[t->own].h.dmg*TRAPDMG,v(0,1),t->own);if(!q->dead){q->stun=fmaxf(q->stun,TRAPSTUN+f[t->own].h.stunT);q->winding=0;q->dbl=0;q->mv=v(0,0);}}
  for(int i=0;i<6;i++)if(bx[i].on){if(bx[i].air>0)bx[i].air-=DT;else{bx[i].age+=DT;if(bx[i].age>14)bx[i].on=0;}}
  if(T>=nextEv){float ramp=cl((T-8)/60,0,1);nextEv=T+lp(7,3,ramp)*RR(.8f,1.2f);int trap=R()<.45f;if(trap==lastTrap&&kindStreak>=2)trap=!trap;kindStreak=trap==lastTrap?kindStreak+1:1;lastTrap=trap;if(!trap){int is=R()<.5f;if(is==lastIsl&&islStreak>=2)is=!is;islStreak=is==lastIsl?islStreak+1:1;lastIsl=is;putBox(is);for(int t=0;t<2;t++)if(f[t].h.luck>0&&R()<f[t].h.luck)putBox(t);}}
}
typedef struct {double win,n,len,kos,throws,hits,dealt,koT,close;} Res;
static void initF(int i,Hero h,float skill,int style){F*q=&f[i];memset(q,0,sizeof*q);q->h=h;q->team=i;q->skill=skill;q->style=style;q->a0=mk(skill,style);q->hp=h.hp;q->ammo=h.ammo;q->ultiOn=1;q->p=zone(i);q->nt=1.4f;q->ph=RR(0,100);q->per=RR(9,16);}
static int duel(Hero a,Hero b,float sa,float sb,int ua,int ub,int sta,int stb,Res*r){
  memset(pr,0,sizeof pr);memset(pa,0,sizeof pa);memset(ho,0,sizeof ho);memset(bx,0,sizeof bx);memset(tr,0,sizeof tr);vel[0]=vel[1]=v(0,0);T=0;nextEv=8;lastIsl=0;islStreak=0;lastTrap=0;kindStreak=0;initF(0,a,sa,sta);initF(1,b,sb,stb);f[0].ultiOn=ua;f[1].ultiOn=ub;int sc[2]={0,0};int was[2]={0,0};
  while(T<600){T+=DT;for(int i=0;i<2;i++)ai(&f[i]);for(int i=0;i<2;i++)stepF(&f[i]);for(int i=0;i<2;i++)moveF(&f[i]);for(int i=0;i<NP;i++)if(pr[i].on)stepP(&pr[i]);world();for(int i=0;i<2;i++){if(f[i].dead&&!was[i])sc[1-i]++;was[i]=f[i].dead;}if(sc[0]>=2||sc[1]>=2)break;}
  int w=sc[0]>=2&&sc[1]>=2?(R()<.5f):sc[0]>sc[1];if(r){r->n++;r->win+=w;r->len+=T;r->kos+=sc[0]+sc[1];for(int i=0;i<2;i++){r->throws+=f[i].throws;r->hits+=f[i].hits;r->dealt+=f[i].dealt;}r->close+=(sc[0]+sc[1]==3);}
  return w;}
#include "run.h"
int main(int c,char**a){return run(c,a);}
