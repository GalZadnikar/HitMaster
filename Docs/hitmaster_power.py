"""Run with Python + reportlab from any directory inside the HitMaster checkout."""
from pathlib import Path
from reportlab.pdfgen.canvas import Canvas
from reportlab.pdfbase import pdfmetrics as fm
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.colors import HexColor
from reportlab.lib.utils import simpleSplit
D=Path(__file__).resolve().parent
A=D.parent/'Assets/_Project/Art/Breakwater/LeagueUI'
for f,n in zip('rbi',['Regular','Bold','BoldItalic']):fm.registerFont(TTFont(f,str(A/f'Rubik-{n}.ttf')))
c=Canvas(str(D/'HitMaster-Power.pdf'),pagesize=(960,660))
c.setTitle('HitMaster   /   From first throw to ranked play')
ink='#10243A'; paper='#F3F6F5'; dull='#486076'; sea='#007369'; mint='#68F4CF'; sun='#FFDC65'; red='#FF927F'; white='#FFFFFF'; ice='#BFDAEF'; panel='#203E5B'; night='#0B1D33'; blue='#165473'
def box(x,y,w,h,col,r=0):
 c.setFillColor(HexColor(col));c.roundRect(x,660-y-h,w,h,r,fill=1,stroke=0)
def t(x,y,s,z=12,col=ink,f='b',a='l',limit=999):
 z=min(z,z*limit/max(1,fm.stringWidth(s,f,z)))
 c.setFont(f,z);c.setFillColor(HexColor(col));{'l':c.drawString,'c':c.drawCentredString,'r':c.drawRightString}[a](x,660-y,s)
def link(x,y,w,h,p):
 c.linkRect('',str(p),(x,660-y-h,x+w,660-y),relative=0,thickness=0)
def art(n,x,y,w):c.drawImage(str(A/(n+'.png')),x,660-y-w,w,w,mask='auto')
def para(x,y,s,w,z=14,lead=19,col=dull):
 for l in simpleSplit(s,'r',z,w):
  t(x,y,l,z,col,'r');y+=lead
 return y
def page(p,title,sub,group='PLAYER FLOW'):
 if p>1:c.showPage()
 c.bookmarkPage(str(p));c.addOutlineEntry(title,str(p))
 box(0,0,960,660,paper)
 t(36,33,'HITMASTER',17,ink,'i');t(160,32,'/     '+group,10,sea)
 t(924,32,'DESIGN PROPOSAL     /     02',10,dull,'b','r')
 t(36,78,title,34,ink);t(36,105,sub,15,dull,'r')
 box(36,614,888,1,'#C9D7DD');t(36,639,'BREAKWATER     /     PORTRAIT MOBILE',10,dull)
 t(478,639,'SCREEN INDEX',10,sea,'b','c');link(412,618,132,40,1)
 t(924,639,f'{p:02}    /    19',11,ink,'b','r')
 if p>1:link(730,617,85,40,p-1);t(775,639,'<  PREV',10,sea,'b','c')
 if p<19:link(815,617,55,40,p+1);t(842,639,'NEXT  >',10,sea,'b','c')
def notes(*items):
 y=154
 for i,(h,s) in enumerate(items):
  t(582,y,'0'+str(i+1),11,sea);t(614,y,h,17,ink)
  y=para(614,y+24,s,308,13.7,18)+26
 if y>646: print('notes',c.getPageNumber(),y)
def phone(k,title='',back=3):
 global X
 X=36+269*k;box(X,126,250,476,ink,23);box(X+4,130,242,468,night,20)
 if title:
  u(19,34,'<',17,mint);u(125,35,title,15,white,'c');link(X+5,131,40,45,back)
def u(x,y,s,z=12,col=white,a='l',f='b',w=218):t(X+x,126+y,s,z,col,f,a,w)
def mid(y,s,z=12,col=white,f='b'):u(125,y,s,z,col,'c',f)
def b(x,y,w,h,col=panel,r=10):box(X+x,126+y,w,h,col,r)
def btn(y,s,p=0,x=16,w=218,col=sun,h=42):
 b(x,y,w,h,col,11);u(x+w/2,y+h/2+5,s,14,ink if col in (sun,mint,ice) else white,'c','b',w-10)
 if p:link(X+x,126+y,w,h,p)
def hero(n,y,w=120,x=125,col=blue):
 b(x-w/2,y,w,w,col,w*.45);art(n,X+x-w/2,126+y,w)
def bar(y,v,x=24,w=202,col=mint):
 b(x,y,w,7,'#40607B',3);b(x,y,w*v,7,col,3)
def row(y,h,s,tag='',p=0,sel=False):
 b(16,y,218,58,blue if sel else panel)
 if sel:b(16,y+8,4,42,mint,2)
 u(27,y+23,h,14,white,'l','b',185-fm.stringWidth(tag,'b',10));u(27,y+43,s,10.5,ice,'l','r',198);u(222,y+22,tag,10,mint,'r')
 if p:link(X+16,126+y,218,58,p)
def nav():
 for i,(s,p) in enumerate([('Heroes',7),('Goals',9),('Play',3),('Rank',10),('Shop',9)]):
  u(35+i*45,450,s,10,mint if i==2 else ice,'c');link(X+12+i*45,552,45,38,p)
def home():
 phone(0);u(18,34,'KAI  /  LV 6',12);u(230,34,'240 coins     •     Menu',11,ice,'r')
 btn(54,'Silver   /   1,180',10,16,115,panel,33);btn(54,'+ Invite',4,139,95,mint,33)
 hero('Chopper',103,135);mid(261,'CHOPPER',23,white,'i');mid(281,'Level 4    /    21 cards    /    Upgrade  >',11,mint);link(X+20,221,210,194,7)
 mid(311,'Daily   •   Finish 2 duels      1 / 2',11,ice);link(X+12,418,226,28,9)
 btn(325,'Quick Duel    /    1v1     >',3,16,218,panel,36);btn(370,'PLAY',5,16,218,sun,49);nav()
page(1,'From first throw to ranked play','Give players a hero to learn, a rival to beat and a reason to return after a loss.','SCREEN INDEX')
home()
t(322,157,'The Breakwater lobby',23)
para(322,186,'The selected champion owns the center of the screen. One tap starts the last eligible mode. Everything else can wait until the player wants it.',584,15,20)
for i,(h,p) in enumerate([('Boot & first duel',2),('Lobby & modes',3),('Invites & rooms',4),('Search & versus',5),('Combat & respawn',6),('Roster & hero',7),('Results & replay',8),('Goals & card shop',9),('Rank & season',10),('Hero upgrades',11),('Rewards & pacing',12),('Rating rules',13),('Release plan',14),('Pack opening',15),('Perks & ultimates',16),('Power & ranked play',17),('Visual targets',18),('Unity art plan',19)]):
 x=322+(i//9)*304;y=238+(i%9)*36;box(x,y,292,32,white,7);t(x+12,y+21,f'{p:02}',11,sea);t(x+50,y+21,h,13);t(x+274,y+21,'>',13,sea);link(x,y,292,32,p)
t(322,581,'Select a chapter or try the linked lobby buttons. Values are playtest proposals.',12,dull,'r')
page(2,'Teach one throw before showing the lobby','Start with a short bot duel on Breakwater. Returning players go directly to their last eligible mode.')
phone(0);mid(60,'D A W N   O F   P L A Y',10,ice);hero('Blaze',103,97,163,'#723F54');hero('Chopper',147,111,85)
mid(295,'HITMASTER',32,sun,'i');mid(325,'Two islands. First to 2 KOs.',14);mid(388,'Loading Breakwater    72%',12,mint);bar(402,.72);mid(441,'Break your own box for a boost.',11,ice,'r')
phone(1,'FIRST DUEL',2);mid(73,'01   /   AIM',11,mint);hero('Chopper',97,120);mid(252,'Lead your target',21)
mid(283,'Move with your left thumb.',12,ice,'r');mid(303,'Drag right to aim. Release to throw.',12,ice,'r')
btn(354,'TRY VS BOT',6);btn(407,'Skip to lobby',3,col=panel)
notes(('Load real work','Count completed assets and scene tasks. Show “Connecting” separately. After 8 seconds offer Retry or Practice offline if local assets are ready.'),('Teach by doing','Begin with Chopper. Ask for one aimed hit, then highlight a friendly box. After two misses, offer tap to auto-aim. Remove prompts once each action succeeds.'),('Finish either way','Win or lose, show the result and grant 5 Chopper cards and 50 coins once. Save tutorial completion and offer Quick Duel. Skipping keeps the tutorial available in Practice.'))
page(3,'Make Play predictable','Keep the mode directly above Play. Changing a mode never starts a match by itself.')
home();phone(1,'CHOOSE MODE')
for i,r in enumerate([('Quick Duel','Public   /   First to 2 KOs','1v1'),('Ranked Duel','5 public duels required   •   3 / 5','LOCKED'),('Crew Battle','Private   /   Fill empty seats with bots','2v2'),('Friend Duel','Private   /   Host or enter a code','1v1'),('Practice','Bots   /   Choose arena and team size','SOLO')]):row(55+i*68,*r,sel=i==0)
btn(407,'USE QUICK DUEL',3)
notes(('Remember the choice','Save hero and mode locally. Play searches for a public opponent, opens the private room setup or starts practice. Never reconnect to an old room automatically.'),('Keep queues healthy','Launch with one public 1v1 pool. Add Ranked only when real wait times support it. Keep 2v2 in rooms until demand justifies another queue.'),('Explain restrictions','A locked row opens its requirement and a Quick Duel shortcut. Offline, keep Practice available and label network modes unavailable. Menu holds settings, help and account recovery.'))
page(4,'Invite a friend in two taps','Invite opens a private room setup. A code is enough to bring someone in without building a friend list.')
phone(0,'PLAY WITH FRIENDS');row(60,'Friend Duel','You vs one friend','1v1');row(129,'Crew Battle','2–4 people   /   Bots fill open seats','2v2',sel=True)
mid(216,'<     Breakwater     >',15);btn(240,'CREATE ONLINE ROOM',4)
mid(313,'HAVE A CODE?',10,ice);btn(328,'K 7 D 4 R M',0,16,132,panel);btn(328,'JOIN',4,156,78,mint);btn(402,'Nearby Wi-Fi games',4,col=panel)
phone(1,'CREW ROOM',4);mid(79,'K7D4RM',28,sun);btn(95,'Copy invite code',0,col=panel,h=34)
for i,(n,s) in enumerate([('Kai','HOST'),('Mira','JOINED'),('Open seat','BOT IF EMPTY'),('Open seat','BOT IF EMPTY')]):
 y=150+i*45;b(16,y,218,38);u(26,y+24,n);u(221,y+24,s,10,mint,'r')
mid(357,'2 friends vs 2 bots',14);mid(377,'Breakwater   /   No rank change',11,ice);btn(402,'START AS HOST',5)
notes(('Set the arena','Offer Breakwater, Frostfall and Ember Rift in private rooms and Practice. Use Relay codes online. Hide nearby discovery on web builds.'),('Preview the teams','Two players face two bots. At three, shuffle with one bot. At four, shuffle both teams. Show the rule before Start. A duel needs two players. Only the host starts.'),('Recover gracefully','Keep mistyped codes editable. Explain full or expired rooms. If the host leaves, return everyone to setup. Replace a departing 2v2 guest with a labeled bot. End a private duel on exit.'))
page(5,'Separate finding a rival from loading the fight','A player can cancel the search. Once a match is assigned, show both players and the arena being prepared.')
phone(0,'QUICK DUEL');hero('Chopper',82,111);mid(229,'Finding a rival',21);mid(268,'00:14',27,mint);mid(304,'1v1    /    Any arena',12,ice);mid(360,'Stay here to keep searching.',11,ice,'r');btn(404,'CANCEL SEARCH',3,col=panel)
phone(1);mid(33,'QUICK DUEL     /     BREAKWATER',11,ice);b(16,54,218,139,'#67394E');hero('Blaze',63,84,125,'#965364');mid(169,'MIRA   /   BLAZE L4',14);mid(186,'Opponent ready',10,white,'r')
mid(225,'VS',27,sun,'i');b(16,240,218,139,blue);hero('Chopper',246,84);mid(351,'YOU   /   CHOPPER L4',14);mid(369,'Loading arena   85%',10,white,'r');bar(397,.85);mid(438,'First to 2 KOs wins.',13);link(X,126,250,476,6)
notes(('Search','Lock the starting hero on Play. At 30 seconds offer Keep searching or leave for Practice. Cancel removes the queue ticket. If assignment won the race, open the versus screen.'),('Synchronize the start','Mirror the court with your side below. In 2v2 place two portraits per side and mark bots. Start a shared 3–2–1 countdown only after all seats report ready.'),('Handle a failed load','At 20 seconds without readiness, void the match for both sides. Show “Opponent could not connect” with Requeue and Home. Award nothing and protect both ratings.'))
names=['Chopper','Blaze','Boomer','Prism','Bombo','Frost']
page(6,'Make the comeback choice visible','Only the fallen fighter returns at full health. The survivor keeps the damage already taken.')
for k in range(2):
 phone(k);mid(35,'YOU    0    /    1    MIRA',14)
 b(15,54,220,123,'#644156',28);b(15,185,220,66,blue,14);b(15,259,220,123,'#15605F',28)
 hero('Blaze',93,53,154,'#8C5264');bar(79,.42,119,70,red)
 mid(223,'~     ~     ~     ~     ~',18,ice)
 if not k:
  hero('Chopper',300,58,98);bar(285,.81,64,68)
  for j in range(3):b(66+j*23,295,19,4,sun,2)
  b(176,308,34,32,sun,6);u(193,329,'+',16,ink,'c')
  for x,s in [(51,'MOVE'),(199,'AIM')]:b(x-30,389,60,60,panel,30);u(x,423,s,11,ice,'c')
  mid(423,'Chat',11,mint);b(141,342,43,43,sun,21);u(162,368,'ULT',11,ink,'c')
 else:
  b(10,179,230,285,ink,18);mid(212,'Return in  4s',20,sun);mid(234,'Keep Chopper or switch now',12,ice)
  for i,n in enumerate(names):
   x=53+i%3*72;y=249+i//3*79;hero(n,y,49,x,sea if i==0 else panel);u(x,y+64,n+' '+str([4,2,1,1,2,1][i]),10,mint if i==0 else white,'c')
  mid(432,'CHOPPER SELECTED',12,mint);mid(449,'2s shield after respawn',10,ice,'r')
notes(('Read the fight','Keep score at the top and ammo under health. Phase two adds a charged ultimate above Aim for L6+ heroes. The yellow box grants a boost. Breaking a rival’s box denies theirs.'),('Five seconds to switch','Preselect the current hero. A tap changes the highlighted pick immediately. At zero, respawn safely with a two-second shield. Never open a stats page during this timer.'),('Show effective levels','In Ranked, cap every swap at the starting hero’s level. Display the adjusted level and any inactive perks before selection. Keep the hero saved in the lobby unchanged. See page 17.'))
page(7,'Help players choose a play style','Keep all six champions playable from day one so everyone can counterpick during respawn.')
phone(0,'HEROES   /   6');mid(63,'Choose your starting hero',12,ice,'r')
for i,n in enumerate(names):
 x=68+i%2*114;y=81+i//2*117;b(x-52,y,104,108,sea if not i else panel);hero(n,y+5,61,x);u(x,y+81,n,13,white,'c');u(x,y+98,['L4   •   SELECTED','L2','L1','L1','L2','L1'][i],9,ice,'c')
phone(1,'HERO DETAILS',7);hero('Chopper',53,102);mid(183,'CHOPPER',22,sun,'i');mid(204,'Straight cleaver    /    3 ammo',12,ice)
mid(237,'Throw twice to force a dodge.',12);mid(255,'Save the third for the landing.',12)
u(24,291,'Level 4',12,mint);u(226,291,'21 / 20 cards',11,ice,'r');bar(303,1);mid(335,'Next   /   108 HP   •   23.76 damage',12)
btn(357,'Try vs bot',6,16,104,panel);btn(357,'Upgrade',18,128,106,panel);btn(410,'SELECT HERO',3)
notes(('Show the shot first','Each card opens a close-up and one playable tip. Try starts a bot duel and returns to this page. Select saves the new starting hero and takes the player home.'),('Explain unusual inputs','Blaze leaves fire behind. Boomer can hit on both passes. Prism splits sideways when the player fires again. Bombo’s misses bounce. Frost charges an ice trail at full ammo.'),('Make the cost visible','Show owned cards against the next cost. Tap Upgrade for a stat comparison and confirmation. If short, link to earned packs and the exact missing card count in the shop.'))
page(8,'End every match with a useful next step','Show the score first, one lesson second and a single receipt for all earned rewards.')
for k in range(2):
 phone(k);mid(36,['RANKED DUEL','QUICK DUEL'][k],11,ice);mid(88,['VICTORY','DEFEAT'][k],30,[mint,red][k],'i');mid(127,['2   –   1','1   –   2'][k],25)
 mid(157,['8 hits   /   50% accuracy   /   1 deny','4 hits   /   25% accuracy   /   0 denies'][k],11,ice)
 b(16,178,218,125)
 for i,(a,d) in enumerate([('Account XP',['+60','+40']),('Pack progress',['2 / 3','2 / 3']),('Coins',['+45','+30']),(['Silver','Rank'][k],['+12   /   1,192','Unchanged'])]):
  u(28,204+i*27,a);u(221,204+i*27,d[k],12,mint,'r')
 mid(332,['One more win could reach Gold.','Try aiming ahead of the dodge.'][k],12,sun)
 btn(354,['QUEUE AGAIN','PLAY AGAIN'][k],5);btn(406,'Home',3,16,104,panel);btn(406,['Rank','Heroes'][k],[10,7][k],128,106,panel)
notes(('Show a clean receipt','Examples assume one hero, equal ratings and no goals crossed. Add each completed goal as a separate line. Expand Stats for damage, boosts and trap hits.'),('Avoid duplicate payouts','When a result is pending, show “Saving rewards” and let the player go home. Reopen the same receipt on sync. Never show a guessed rating or credit a second time.'),('Replay with intent','Public Play Again finds a fresh opponent. In private rooms, collect rematch votes and return to the room on refusal. Practice restarts locally. Offer hero selection after a loss.'))
page(9,'Give players a goal they can finish on a loss','Automatic rewards keep the next duel one tap away. Packs wait in the inventory until the player wants to open them.')
phone(0,'GOALS');mid(66,'Today    /    Resets in 6h 12m',12,ice)
row(85,'Finish 2 duels','Public matches   •   1 of 2','+1 pack',sel=True);bar(137,.5)
row(155,'Land 8 hits','50 coins added','PAID')
mid(247,'This week    /    3 days left',12,ice);row(267,'Play 10 duels','Public matches   •   7 of 10','+2 packs');bar(318,.7)
mid(367,'3 more matches, win or lose.',12,mint);btn(401,'QUICK DUEL',5)
phone(1,'CARD SHOP');mid(69,'240 coins   /   1 pack ready',14,mint);hero('Chopper',89,106)
mid(224,'Chopper   ×5',19);mid(248,'Choose any hero   /   2 bundles left today',11,ice)
btn(268,'BUY 5 CARDS   •   100 COINS');mid(338,'Confirm purchase?   240 to 140',13);btn(351,'Cancel',0,16,104,panel);btn(351,'Confirm',0,130,104,mint);btn(407,'Open earned packs',15,col=panel)
notes(('Daily goals','Two public finishes earn one pack. Eight cumulative hits pay 50 coins. Count Quick and Ranked, reset at 00:00 UTC and show local time remaining.'),('Weekly goal','Ten public matches by Monday 00:00 UTC earn two packs. No streak requirement. Credit automatically, then let the player open now or later.'),('Sell the exact card','Let players choose two bundles daily across the roster. Confirm hero, quantity and remaining coins. Disable purchases for capped heroes. Offer separate fixed-price card bundles for real money only after testing free progression.'))

page(10,'Show how close the next rank is','Rank belongs to the player. Changing champions never resets it or puts a veteran into a beginner pool.')
phone(0,'RANKED DUEL');mid(78,'SEASON 01   /   12 DAYS LEFT',11,ice)
b(72,101,106,106,blue,53);mid(170,'II',44,ice,'i');mid(241,'SILVER',23);mid(271,'1,180 rating',16,mint);bar(292,.9);mid(322,'20 points to Gold',13,sun)
mid(355,'Season best   /   Gold   1,213',11,ice);btn(383,'PLAY RANKED',5);mid(448,'Season rewards   >',11,mint)
phone(1,'SEASON REWARDS',10);mid(76,'Best tier counts',19);mid(98,'Five ranked finishes required',11,ice)
for i,(a,d,s) in enumerate([('Bronze','Season badge','EARNED'),('Silver','Wave pennant','EARNED'),('Gold','Gilded profile frame','EARNED'),('Platinum','Breaker emote','1,400'),('Master','Season title','1,600')]):row(116+65*i,a,d,s,sel=i==2)
notes(('Open the ladder','After five verified Quick Duels, show Ranked and explain the first five placement matches. During placements display progress and provisional points. Publish the tier after match five.'),('Protect earned cosmetics','Use an eight-week season. Mark every reward through the highest published tier as earned. Grant once at season close even if the player has since dropped a tier.'),('Start fresh carefully','Show the previous best, rewards and new provisional rating in a single recap. Retain all hero levels, cards, account XP and purchases. Page 13 specifies the reset and scoring rules.'))
def table(head,rows,widths,y=137,h=40):
 for i,rowdata in enumerate([head]+rows):
  box(36,y,888,h-2,ink if not i else [white,'#E5EEEF'][i%2],5)
  x=50
  for j,(s,w) in enumerate(zip(rowdata,widths)):
   t(x,y+h/2+4,s,12 if not i else 13,white if not i else sea if j==0 else ink,'b' if not i or j==0 else 'r','l',w-23)
   x+=w
  y+=h
 return y
def cols(y,*items):
 w=904/len(items)
 for i,(h,s) in enumerate(items):
  x=36+i*w;t(x,y,h,17,ink);end=para(x,y+24,s,w-24,13.6,18)
  if end>628:print('cols',c.getPageNumber(),end)
def spec(p,h,s):page(p,h,s,'SYSTEM RULES')
spec(11,'Cards make each champion stronger','One account rank covers the entire roster. Each champion owns a separate level, card balance and perk selection.')
table(['LEVEL','CARDS USED','COINS USED','CHOPPER HP / DAMAGE','PERMANENT UNLOCK'],[(str(i+1),str(v),str(10*v),f'{100+2*i} HP   /   {22*(1+i*.02):.2f}',s) for i,(v,s) in enumerate(zip([0,5,10,15,20,30,40,60,80,100],['Base kit','Stat increase','First perk choice','Stat increase','Stat increase','Ultimate slot in phase two','Stat increase','Second perk choice','Stat increase','Max power + signature badge']))],[95,135,130,225,303],h=27)
cols(468,('Scale from the base','Add 2% of base HP and damage per level. Scale ongoing damage once. Keep ammo, speed, reload and control duration fixed. Calculate with full precision and round only in the UI.'),('Spend deliberately','Each row is the cost of one step. A full champion takes 360 cards and 3,600 coins. Confirm once, consume both balances together and carry excess cards forward.'),('Test KO thresholds','At equal levels, Chopper still needs five hits. At L5 against L4, four hits deal 95.04 to 106 HP. Test every hero pair, including burns and return hits, before raising the cap.'))
spec(12,'Make the next upgrade predictable','Coins pay upgrade costs and buy specific cards. Packs supply most cards. Account XP never increases combat stats.')
table(['ACTIVITY','ACCOUNT XP','COINS','PACKS OR CARDS'],[
 ('First tutorial finish','0','50','5 Chopper cards, enough for level 2'),
 ('Public finish','40','30','One pack every third public finish'),
 ('Public win bonus','+20','+15','Same pack progress on a loss'),
 ('Daily goals','0','50 for 8 hits','One pack for 2 public finishes'),
 ('Weekly goal','0','0','Two packs for 10 public finishes'),
 ('Bots, rooms or voids','0','0','No repeatable rewards')],[212,146,160,370],h=34)
cols(413,('A first week example','Ten duels across two days, five wins and all goals yield 475 coins and seven packs. That gives 42 guaranteed focus cards plus 28 random cards. The tutorial is extra.'),('A clear milestone','Focus Chopper. With the tutorial, 47 guaranteed cards and 525 coins cover L4 for 30 cards and 300 coins. One shop bundle supplies the last three cards for L5, but leaves a 75-coin gap.'),('Longer progression','Start at account level 1. Add a profile level per 250 XP up to 50. Track surplus XP for records. Keep card balances and pack progress across weeks and seasons. No payout for quitting.'))
t(36,595,'A confirmed forfeit pays the winner normally. The example ignores random Chopper drops and assumes both daily goals on both days.',11,dull,'r')

spec(13,'Rank players by duel outcomes','Use one account rating for Ranked 1v1. Keep Quick Duel separate and never award ranked points for a bot match.')
table(['TIER','POINTS','SEASON REWARD','EXAMPLE'],[
 ('I    Bronze','0–999','Season badge','New players start provisionally at 1,000.'),
 ('II   Silver','1,000–1,199','Wave pennant','1,180 + 12 = 1,192.'),
 ('III  Gold','1,200–1,399','Gilded profile frame','1,192 + 12 = 1,204. Promote immediately.'),
 ('IV  Platinum','1,400–1,599','Breaker emote','1,405 − 12 = 1,393. Keep Platinum best.'),
 ('V   Master','1,600+','Season title','Use exact points to order players within a tier.')],[161,140,224,363],h=36)
cols(389,('Elo calculation','Expected win probability is 1 / (1 + 10^((rival − player) / 400)). Multiply the actual result (1 or 0) minus that probability by 24. Round to the nearest point, with ties away from zero. Floor ratings at 0.'),('Match fairly','Use both pre-match ratings. Against an equal rival, gain or lose 12. Search within 100 points, widen by 50 every 15 seconds to 250, and offer exit at 30 seconds. Only use regions with acceptable latency.'),('Disconnects & reset','Allow 15 seconds to reconnect after start. A confirmed quit or timeout loses the duel. Void mutual outages. Each new season start at 1,000 plus half the previous deviation from 1,000, rounded. Repeat five placements.'))
t(36,593,'Use the same formula during placements. Show the tier only after five results. Settle matches in the season in which they started.',11,dull,'r')
spec(14,'Build a complete loop before opening Ranked','The project has local and Relay play. Public queues, durable accounts and trusted rewards are proposed additions.')
table(['PHASE','WHAT TO SHIP','CHECK BEFORE MOVING ON'],[
 ('01    Local loop','Boot, tutorial, lobby, roster, bots, rooms, results','Finish, change hero, replay and return home on two phones.'),
 ('02    Public duel','Identity, queue, ready check, reconnect, match records','Resolve cancel vs assignment. Void a failed load cleanly.'),
 ('03    Progress','Server wallet, cards, goals, inventory, receipts','Retry the same match and purchase. Grant each only once.'),
 ('04    Competition','Trusted simulation, rating, seasons, reports','Verify hits, disconnects, placements and season rollover.'),
 ('05    Expansion','Test public 2v2 only after checking queue health','Keep a private room option if wait times grow.')],[175,338,375],h=38)
cols(398,('Protect the result','Today phones decide hits and the host decides winners. Move hit, KO and match validation to a trusted service before valuable rewards. Store one receipt per match and player. Save rating changes for both players together.'),('Keep controls usable','Use safe areas and at least 48 dp touch targets. Pair colors with labels. Block stick input under overlays. Test tall and short displays, phone Back, a reconnect and a cold launch with no signal.'),('Measure the loop','Track tutorial finish, time to first throw, queue waits, replay after loss, hero swaps and first purchase. Compare day 1 and day 7 return rates by first mode. Review hero win rates alongside pick rates.'))
t(36,593,'Project basis    /    AI_PROJECT.md, Breakwater.unity, MatchManager, NetSession, LeagueUI portraits and Rubik fonts.',11,dull,'r')

page(15,'Let the player pick a favorite before opening','A Breakwater pack contains ten cards. It has no timer, and the player can skip the reveal without losing rewards.')
phone(0,'PACKS   /   1 READY',9);mid(80,'Breakwater pack',20)
b(65,105,120,146,'#C77A32');b(66,101,118,144,sun);b(72,109,106,128,blue);b(77,114,96,118,panel);art('Cleaver',X+89,263,72)
mid(281,'6 chosen   +   4 random',14,mint);mid(303,'View odds and duplicates',11,ice);btn(330,'<    Focus   /   Chopper    >',0,col=panel);btn(401,'OPEN PACK',15)
phone(1,'PACK RECEIPT',9);mid(76,'10 cards added',18)
for i,(n,q,v) in enumerate([('Chopper',6,'15 → 21'),('Blaze',3,'2 → 5'),('Frost',1,'0 → 1')]):
 y=102+i*77;b(16,y,218,68,blue if i==0 else panel);hero(n,y+7,53,51);u(86,y+28,n,14);u(86,y+49,v.replace('→','to')+' cards',11,ice);u(218,y+36,'+'+str(q),18,sun,'r')
mid(357,'Chopper can reach level 5',13,mint);btn(387,'VIEW UPGRADE',18);mid(451,'Back to lobby',11,ice);link(X+20,555,210,35,3)
notes(('Reveal the useful drop first','Choose an eligible hero before opening. Six cards go there. Each extra draw independently picks a hero with equal odds, including the focus hero. With six eligible, each has a 1 in 6 chance per draw.'),('Handle surplus cards','Freeze the eligible list at opening. Exclude heroes with enough cards to reach L10. Convert each excess card to 10 coins, including all ten if the roster is complete. Show the conversion in the receipt.'),('Keep paid offers clear','Earn random packs through play. Sell a known quantity of chosen cards and offer cosmetics separately. Save the contents and consume the pack in one transaction before starting the reveal. Reopen the receipt after a crash.'))
spec(16,'Build a kit around each hero’s throw','Phase one unlocks perks. Phase two introduces a charged ultimate at L6. These are prototype abilities.')
table(['HERO','ULTIMATE','HOW TO RESPOND'],[
 ('Chopper','Throw one broad, slower cleaver for normal damage.','Watch the windup and move early.'),
 ('Blaze','Paint a burning crescent with a safe center.','Step into the gap before ignition.'),
 ('Boomer','Send a curved throw that returns along a marked arc.','Cross the path after the return.'),
 ('Prism','Fire a fan of five shards. Only one can hit each target.','Move between the projected rays.'),
 ('Bombo','Mark three small blasts that detonate in sequence.','Move into the first circle once clear.'),
 ('Frost','Lay a slowing strip across half the enemy island.','Avoid the frosted lane or wait it out.')],[132,443,313],h=34)
cols(410,('L3   /   Pick one','Quick Step grants 8% movement for 1 second after breaking your box. Spare Ammo restores one shot instead. Only the owner’s box triggers this perk. A denial grants neither.'),('L8   /   Pick one more','Choose a 0.3-second trap stun reduction or a 5 HP heal on a successful deny. Save one choice per row per hero. Change between matches only. Arena boosts remain temporary.'),('L6   /   Charge and aim','Gain one pip per 20 enemy HP of actual damage. Four pips fill the meter. Keep overflow toward the next pip until full. No charge from boxes, overkill or ultimates. Reset on KO. Drag to aim, release to spend.'))
t(36,594,'Show a 0.6-second warning before impact. Freeze charge while shielded. Cap at one stored cast and test whether a losing player gets to use it.',11,dull,'r')
spec(17,'One player, one rank, six hero levels','A Gold player stays Gold on every champion. A hero’s level changes the fight and the eligible opponents.')
table(['SITUATION','ACCOUNT RATING','POWER CHECK'],[
 ('Kai queues with Chopper L8','1,250   /   Gold','Search near 1,250 for L8 first, then L9.'),
 ('Kai queues with Frost L3','1,250   /   Gold','Search near 1,250 for L3 first, then L4.'),
 ('L8 Chopper falls in Ranked','Unchanged during play','L3 Frost stays L3. An L10 hero plays at L8.'),
 ('Kai wins against 1,250','1,262   /   Gold','Record a single +12 result, regardless of swaps.'),
 ('Kai upgrades Frost to L4','1,262   /   Gold','Only Frost’s permanent level changes.')],[251,215,422],h=39)
cols(410,('Start with rating','Apply page 13’s rating search and require equal starting levels for 15 seconds. Then allow a one-level gap only within the same unlock band. Use L1–2, L3–5, L6–7 and L8–10 once ultimates ship.'),('Protect the swap','Lock the starting level and loadouts on assignment. Limit swaps to that level for this duel, disabling perks above it. Show “L10 → L8” in the picker. Never spend or remove permanent upgrades.'.replace('→','to')),('Avoid a stalled queue','If the compatible pool is thin, keep Ranked closed and offer Quick Duel. Use hidden skill and a two-level target gap there, with the same swap cap. Private hosts can allow unrestricted levels.'))
t(36,593,'At 30 seconds offer another search or a mode change. Never silently cross a Ranked unlock band. Test wait times by region, tier and level.',11,dull,'r')
def poly(points,col):
 path=c.beginPath()
 for i,(x,y) in enumerate(points):(path.lineTo if i else path.moveTo)(X+x,534-y)
 path.close();c.setFillColor(HexColor(col));c.drawPath(path,stroke=0,fill=1)
def jewel(x,y,w,h,top,base):
 b(x-2,y-2,w+4,h+7,'#081633',11);b(x,y+4,w,h,base,9);b(x,y,w,h,top,9);b(x+7,y+2,w-14,2,'#FFF5BE' if top==sun else '#8FC5E9',1)
def coin(x,y):
 b(x,y,16,16,'#E47B13',8);b(x,y,16,14,sun,7);b(x+5,y+3,6,8,'#EC9025',3)
def vista(k):
 phone(k)
 c.saveState();path=c.beginPath();path.roundRect(X+5,59+5,240,464,18);c.clipPath(path,stroke=0)
 c.linearGradient(X,524,X,245,[HexColor(x) for x in ['#193487','#2F94D6','#FCB29D','#FFF4BD']])
 b(129,78,94,94,'#FFF3BA',47)
 for x,y,w in [(10,108,49),(39,103,34),(184,121,47),(208,115,31),(87,87,15)]:b(x,y,w,5,'#FFE5CD',2)
 poly([(0,193),(0,128),(34,145),(39,158),(73,151),(105,175),(184,164),(215,141),(250,146),(250,193)],'#8263A3')
 poly([(194,168),(200,97),(211,97),(218,168)],'#344070')
 b(197,89,17,11,'#FFED9F',1);poly([(191,90),(205,79),(220,90)],ink);b(193,100,24,4,ink,1)
 poly([(0,170),(27,154),(84,179),(187,169),(247,155),(250,203),(0,203)],'#254778')
 b(0,181,250,302,'#0898BF',0)
 for i in range(25):b((i*71)%238,184+(i*31)%82,10+i%6*4,2,'#69EBE2',1)
 poly([(0,271),(39,236),(183,234),(250,260),(250,480),(0,480)],'#0E2146')
 poly([(0,263),(40,231),(184,228),(250,254),(250,274),(0,284)],'#A0524F')
 poly([(0,256),(40,225),(184,222),(250,249),(250,266),(0,275)],'#FCAD64')
 for i in range(6):poly([(34+i*34,228),(36+i*34,228),(12+i*43,274),(9+i*43,274)],'#CA704B')
 c.restoreState()
 b(16,19,218,29,'#10204B',9);coin(153,26);u(177,38,'240',13);u(26,38,'KAI    /    GOLD',12,sun,'l','i')
page(18,'Breakwater at golden hour','Visual targets using existing portrait art. The Unity version would replace the bust with the animated fighter.','ART DIRECTION')
vista(0);jewel(164,61,68,28,'#184987','#112B5D');u(198,80,'+ Invite',12,white,'c')
art('Chopper',X+38,188,174)
b(45,236,160,40,'#11214B',13);mid(257,'CHOPPER',20,white,'i');mid(271,'LEVEL 4    /    UPGRADE READY',9,mint)
link(X+22,203,202,199,7);b(16,291,218,28,'#253B68',8);u(26,309,'Pack progress',11,ice);u(222,309,'2 / 3 duels',11,mint,'r')
jewel(17,330,216,32,'#235395','#122C57');mid(351,'QUICK DUEL     /     1v1      >',13)
jewel(17,376,216,46,sun,'#CF6F19');mid(407,'PLAY',25,'#281F48','i');link(X+16,500,220,53,5);nav()
vista(1);art('Chopper',X+54,189,142);b(12,191,226,268,'#0C183B',15);b(15,194,220,262,'#1A305B',14)
mid(220,'CHOPPER',22,white,'i');mid(242,'LEVEL   4    >    5',14,sun)
for i,(s,v,q) in enumerate([('Health','106','108'),('Cleaver damage','23.32','23.76')]):
 y=253+31*i;b(23,y,204,28,'#0F2044',7);u(32,y+18,s,11,ice);u(161,y+18,v,12,white,'r');u(217,y+18,'+  '+q if False else '>  '+q,12,mint,'r')
u(26,336,'Hero cards',11);u(221,336,'21 / 20',12,mint,'r');bar(344,1,26,196)
mid(373,'Ultimate unlocks at level 6',11,ice)
jewel(25,386,200,40,sun,'#C46A1C');u(45,412,'UPGRADE',16,ink,'l','i');coin(153,399);u(177,412,'200',14,ink)
mid(447,'After upgrade   /   1 card  •  40 coins',10,ice)
notes(('Make the island recognizable','Use a lighthouse, warm dock planks and turquoise water as recurring shapes. Give Frostfall an icy dawn and Ember Rift a volcanic dusk. Keep the brightest area behind the hero.'),('One action in gold','Use deep blue for navigation, mint for gains and a gold raised button for the next action. Use the same coin symbol in the shop, wallet and upgrade cost. Keep labels readable without color.'),('Make the spend legible','Preview exact old and new stats and what remains. Tap Upgrade for confirmation. After success, count up HP and damage together, play one hero pose, then highlight the next unlock.'))
page(19,'Build one reusable Unity screen kit','Start with the lobby, a pack reveal and an upgrade. Test these together before applying the style to every menu.','ART DIRECTION')
table(['SURFACE','REUSE FROM HITMASTER','MAKE OR ADAPT'],[
 ('Lobby','CM_Select, champion prefabs, AC_Fighter','Frame the full hero on a dock. Add a rim light and slow idle.'),
 ('Panels & text','LeagueUI Card, Frame, PanelDark, Rubik','Nine-slice the edges. Draw pressed, locked and focus states.'),
 ('Pack & shop','Portraits, Cleaver, Flame, Split, Prize','Design a wax-sealed pack, card backs and a coin icon.'),
 ('Loading & versus','Breakwater courts, Lagoon, ocean and foam','Render three arena backplates. Keep progress text live.'),
 ('Combat','AmmoBar, BonusBar, EmoteChat, TwinStickInput','Draw six ultimate icons, charge rings and warning shapes.'),
 ('Feedback','Victory state, VFX_Splash and VFX_Burst','Make small UI effects and record seal, deal and upgrade cues.')],[160,315,413],h=34)
cols(412,('Animate with purpose','Open a pack with a 160 ms seal break, a 220 ms fan and 100 ms between stacks. Tap skips to the receipt. Offer reduced motion and mute. Reserve haptics for a confirmed upgrade.'),('Keep mobile costs low','Use one live lobby hero. Reuse portraits everywhere else. Atlas UI sprites by screen, keep backgrounds separate and pool particles. Test a baked background against the live court on Android.'),('Release checks','Try 16:9 and 20:9 portrait phones, long names, cutouts, large prices and offline states. Profile frame times during reveal. Verify the player can find Play, open a pack and upgrade without coaching.'))
t(36,595,'Asset check   /   Existing HitMaster files supply the core art. The connected AssetVault Assets folder contained no additional UI packs.',11,dull,'r')
c.save()
