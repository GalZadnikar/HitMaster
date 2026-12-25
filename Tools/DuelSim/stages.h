// ---- three moments of a hero's life (level 1, the level that brings the ulti, the last level) at three ranks, and the ranks against each other
#define LV 0.05f
static Hero atLevel(int i,int level){Hero h=H[i];float p=1+LV*(level-1);
  for(int s=0;s<4;s++){int open=s==0?3:s==1?5:s==2?6:8;if(level<open||s==2)continue;pick(&h,i,s,(i==5&&s==1)?0:R()<.5f);}
  h.hp*=p;h.dmg*=p;h.cdmg*=p;h.burn*=p;h.ultiNeed*=p;h.heal*=p;return h;}
static double meet(int i,int j,int li,int lj,float si,float sj,int N,Res*o){double w=0;for(int k=0;k<N;k++){Hero a=atLevel(i,li),b=atLevel(j,lj);int x=(int)(R()*6)%6,y=(int)(R()*6)%6;Res q={0};int ua=li>=6,ub=lj>=6;if(k&1){duel(b,a,sj,si,ub,ua,y,x,&q);w+=1-q.win;}else{duel(a,b,si,sj,ua,ub,x,y,&q);w+=q.win;}if(o){o->n++;o->len+=q.len;o->kos+=q.kos;o->throws+=q.throws;o->hits+=q.hits;o->dealt+=q.dealt;}}return w/N;}
static void stages(int N,int first,int last){static const char*RK[]={"Bronze","Gold","Diamond"};float sk[3]={.12f,.49f,.855f};int lv[3]={1,6,10};
  printf("%-8s",""); for(int l=0;l<3;l++)for(int r=0;r<3;r++)printf(" L%-2d%-7s",lv[l],RK[r]);printf("\n");
  double len[9]={0},cnt[9]={0},kos[9]={0};
  for(int i=first;i<last;i++){printf("%-8s",NAME[i]);for(int l=0;l<3;l++)for(int r=0;r<3;r++){double w=0;int n=0;Res q={0};for(int j=0;j<7;j++)if(j!=i){w+=meet(i,j,lv[l],lv[l],sk[r],sk[r],N,&q);n++;}printf("  %5.1f   ",100*w/n);if(i<7){len[l*3+r]+=q.len;cnt[l*3+r]+=q.n;kos[l*3+r]+=q.kos;}}printf("\n");fflush(stdout);}
  printf("seconds ");for(int k=0;k<9;k++)printf("  %5.1f   ",len[k]/cnt[k]);printf("\ns/K.O.  ");for(int k=0;k<9;k++)printf("  %5.1f   ",len[k]/kos[k]);printf("\n");}
static void ranks(int N){static const char*RK[]={"Bronze","Silver","Gold","Platin","Diamond","Master"};float sk[6]={.12f,.32f,.49f,.67f,.855f,.95f};int own[6]={3,7,8,9,9,10};
  printf("row beats column, same hero level (6), random heroes\n        ");for(int b=0;b<6;b++)printf("%8s",RK[b]);printf("\n");
  for(int a=0;a<6;a++){printf("%-8s",RK[a]);for(int b=0;b<6;b++){if(b>=a){printf("%8s","");continue;}double w=0;for(int k=0;k<N;k++){int i=(int)(R()*7)%7,j=(int)(R()*7)%7;w+=meet(i,j,6,6,sk[a],sk[b],1,0);}printf("%7.1f%%",100*w/N);}printf("\n");fflush(stdout);}
  printf("the same with the hero levels they have at that rank\n");
  for(int a=0;a<6;a++){printf("%-8s",RK[a]);for(int b=0;b<6;b++){if(b>=a){printf("%8s","");continue;}double w=0;for(int k=0;k<N;k++){int i=(int)(R()*7)%7,j=(int)(R()*7)%7;w+=meet(i,j,own[a],own[b],sk[a],sk[b],1,0);}printf("%7.1f%%",100*w/N);}printf("\n");fflush(stdout);}
  printf("Diamond against Bronze, by the Diamond's hero (level 6 both): ");for(int i=0;i<7;i++){double w=0;for(int k=0;k<N/3;k++){int j=(int)(R()*7)%7;w+=meet(i,j,6,6,sk[4],sk[0],1,0);}printf(" %s %.0f%%",NAME[i],300*w/N);}printf("\n");}
// the seven heroes of the game against each other, only some of the nine columns (bit mask), every pair once: seven numbers a column that add up to 350
static void cols(int N,int mask){static const char*RK[]={"Bronze","Gold","Diamond"};float sk[3]={.12f,.49f,.855f};int lv[3]={1,6,10};static double w[9][7];
  for(int k=0;k<9;k++)if(mask>>k&1)for(int i=0;i<7;i++)for(int j=i+1;j<7;j++){double x=meet(i,j,lv[k/3],lv[k/3],sk[k%3],sk[k%3],N,0);w[k][i]+=x/6;w[k][j]+=(1-x)/6;}
  printf("%-8s","");for(int k=0;k<9;k++)if(mask>>k&1)printf(" L%-2d%-7s",lv[k/3],RK[k%3]);printf("  mean\n");
  for(int i=0;i<7;i++){printf("%-8s",NAME[i]);double m=0;int n=0;for(int k=0;k<9;k++)if(mask>>k&1){printf("  %5.1f   ",100*w[k][i]);m+=w[k][i];n++;}printf(" %5.1f\n",100*m/n);}}
// one hero against the other six in some of the nine columns
static void row(int i,int N,int mask){float sk[3]={.12f,.49f,.855f};int lv[3]={1,6,10};double m=0;int n=0;printf("%-8s",NAME[i]);for(int k=0;k<9;k++)if(mask>>k&1){double w=0;int c=0;for(int j=0;j<7;j++)if(j!=i){w+=meet(i,j,lv[k/3],lv[k/3],sk[k%3],sk[k%3],N,0);c++;}printf(" %5.1f",100*w/c);m+=w/c;n++;}printf("   mean %5.1f\n",100*m/n);}
// only the three steps that matter most: Gold against Bronze, Diamond against Gold, Diamond against Bronze (hero level 6 both)
static void steps(int N){float s[3]={.12f,.49f,.855f};int p[3][2]={{1,0},{2,1},{2,0}};for(int q=0;q<3;q++){double w=0;for(int k=0;k<N;k++){int i=(int)(R()*7)%7,j=(int)(R()*7)%7;w+=meet(i,j,6,6,s[p[q][0]],s[p[q][1]],1,0);}printf(" %5.1f%%",100*w/N);}printf("\n");}
