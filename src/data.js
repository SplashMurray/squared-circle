// ===== THE SQUARED CIRCLE — WORLD DATABASE (snapshot: late 2026, best effort; edit in-game) =====
const REGIONS = { NA: 'North America', UK: 'UK & Ireland', EU: 'Europe', JP: 'Japan', MX: 'Mexico & Latin America', OZ: 'Australia & NZ' };
const MARKET = { NA: 1, UK: 0.32, EU: 0.35, JP: 0.45, MX: 0.28, OZ: 0.12 };
// shows: lvl = broadcast level (0 none, 1 own streaming/YouTube, 2 niche streaming/regional TV, 3 national cable, 4 major network, 5 global streamer)
const COMPANIES = [
  {id:'WWE', name:'World Wrestling Entertainment', short:'WWE', color:'#c8102e', color2:'#1a1a1a', home:'NA', base:'Stamford, CT', money:260000, target:78,
   rp:{NA:95,UK:86,EU:80,JP:58,MX:76},
   shows:[{name:'Monday Night Raw',dow:1,lvl:5,cap:15000,len:120},{name:'Friday Night SmackDown',dow:5,lvl:4,cap:14000,len:120}],
   ppv:{dow:6,every:4,off:1,lvl:5,cap:45000,len:180,names:['Royal Rumble','Elimination Chamber','WrestleMania','Backlash','Night of Champions','SummerSlam','Clash in Paris','Wrestlepalooza','Crown Jewel','Survivor Series',"Saturday Night's Main Event",'Money in the Bank']}},
  {id:'AEW', name:'All Elite Wrestling', short:'AEW', color:'#c9a227', color2:'#111111', home:'NA', base:'Jacksonville, FL', money:70000, target:74,
   intl:{UK:3},rp:{NA:80,UK:64,EU:52,JP:46,MX:44},
   shows:[{name:'AEW Dynamite',dow:3,lvl:4,cap:6000,len:120},{name:'AEW Collision',dow:6,lvl:3,cap:4000,len:120}],
   ppv:{dow:0,every:4,off:2,lvl:3,cap:15000,len:180,names:["Worlds End",'Revolution','Dynasty','Double or Nothing','All In','Forbidden Door','All Out','WrestleDream','Full Gear','Grand Slam']}},
  {id:'NXT', name:'WWE NXT', short:'NXT', color:'#e5b80b', color2:'#202020', home:'NA', base:'Orlando, FL', money:22000, target:30,
   rp:{NA:62,UK:46,EU:40,JP:26,MX:26},
   shows:[{name:'NXT',dow:2,lvl:3,cap:1500,len:120}],
   ppv:{dow:0,every:4,off:3,lvl:3,cap:6000,len:150,names:['Vengeance Day','Roadblock','Stand & Deliver','Battleground','Heatwave','No Mercy','Halloween Havoc','Deadline','Great American Bash']}},
  {id:'TNA', name:'Total Nonstop Action Wrestling', short:'TNA', color:'#1f6fd1', color2:'#0b0b14', home:'NA', base:'Nashville, TN', money:9000, target:30,
   intl:{UK:2},rp:{NA:52,UK:36,EU:26,JP:16,MX:22},
   shows:[{name:'TNA iMPACT!',dow:4,lvl:3,cap:1500,len:120}],
   ppv:{dow:0,every:4,off:0,lvl:2,cap:4500,len:180,names:['Genesis','Hard To Kill','Sacrifice','Rebellion','Unbreakable','Slammiversary','Emergence','Victory Road','Bound For Glory','Turning Point','Final Resolution']}},
  {id:'NJPW', name:'New Japan Pro-Wrestling', short:'NJPW', color:'#d4002a', color2:'#0d0d0d', home:'JP', base:'Tokyo, Japan', money:32000, target:28,
   intl:{NA:2},rp:{JP:80,NA:44,UK:40,EU:34,MX:20},
   shows:[{name:'NJPW Road To…',dow:5,lvl:4,cap:2500,len:150}],
   ppv:{dow:0,every:4,off:1,lvl:4,cap:20000,len:210,names:['Wrestle Kingdom','The New Beginning','Sakura Genesis','Wrestling Dontaku','Dominion','G1 Climax Final','Destruction','King of Pro-Wrestling','Power Struggle','World Tag League Final']}},
  {id:'CMLL', name:'Consejo Mundial de Lucha Libre', short:'CMLL', color:'#00843d', color2:'#121212', home:'MX', base:'Mexico City, Mexico', money:11000, target:20,
   rp:{MX:75,NA:30,JP:26,UK:10,EU:10},
   shows:[{name:'Viernes Espectacular',dow:5,lvl:3,cap:8000,len:120}],
   ppv:{dow:6,every:4,off:2,lvl:3,cap:15000,len:150,names:['Fantastica Mania','Homenaje a Dos Leyendas','Arena México Aniversario','Noche de Campeones','Juicio Final','Aniversario CMLL','Sin Piedad']}},
  {id:'AAA', name:'Lucha Libre AAA Worldwide', short:'AAA', color:'#e0115f', color2:'#101010', home:'MX', base:'Mexico City, Mexico', money:9000, target:22,
   intl:{NA:3},rp:{MX:70,NA:34,JP:10,UK:10,EU:10},
   shows:[{name:'AAA en Vivo',dow:6,every:2,off:0,lvl:3,cap:5000,len:120}],
   ppv:{dow:6,every:6,off:3,lvl:3,cap:18000,len:180,names:['Rey de Reyes','Triplemanía','Verano de Escándalo','Héroes Inmortales','Guerra de Titanes','Worlds Collide']}},
  {id:'NOAH', name:'Pro Wrestling NOAH', short:'NOAH', color:'#00a651', color2:'#0c1a12', home:'JP', base:'Tokyo, Japan', money:4000, target:24,
   rp:{JP:55,NA:16,UK:15,EU:10,MX:6},
   shows:[{name:'NOAH Star Navigation',dow:0,lvl:2,cap:1500,len:150}],
   ppv:{dow:0,every:6,off:2,lvl:2,cap:8000,len:180,names:['The New Year','Memorial Voyage','Destination','Grand Ship','N-1 Victory Final','Star Navigation Premium']}},
  {id:'STARDOM', name:'World Wonder Ring Stardom', short:'STRDM', color:'#ff4fa3', color2:'#1a0f16', home:'JP', base:'Tokyo, Japan', money:5000, target:20,
   rp:{JP:58,NA:22,UK:18,EU:12,MX:5},
   shows:[{name:'Stardom New Blood',dow:0,lvl:2,cap:1500,len:150}],
   ppv:{dow:0,every:6,off:4,lvl:2,cap:7000,len:180,names:['Supreme Fight','Cinderella Tournament Final','All Star Grand Queendom','Historic X-Over','Dream Queendom','5STAR Grand Prix Final']}},
  {id:'MLW', name:'Major League Wrestling', short:'MLW', color:'#b5121b', color2:'#0b0b0b', home:'NA', base:'New York, NY', money:2500, target:20,
   rp:{NA:30,UK:9,EU:7,JP:8,MX:8},
   shows:[{name:'MLW Fusion',dow:6,every:2,off:1,lvl:2,cap:1500,len:120}],
   ppv:{dow:6,every:8,off:3,lvl:2,cap:2500,len:150,names:['Kings of Colosseum','Battle Riot','Fury Road','War Chamber','Never Say Never','SuperFight']}},
  {id:'GCW', name:'Game Changer Wrestling', short:'GCW', color:'#ffffff', color2:'#111111', home:'NA', base:'New Jersey', money:1500, target:20,
   rp:{NA:34,UK:12,EU:10,JP:10,MX:8},
   shows:[{name:'GCW Live',dow:6,every:2,off:0,lvl:2,cap:1000,len:150}],
   ppv:{dow:6,every:8,off:5,lvl:2,cap:3000,len:180,names:['The Collective','Spring Break','Tournament of Survival','Homecoming','Fight Club','Highest in the Room']}},
  {id:'PROGRESS', name:'PROGRESS Wrestling', short:'PROG', color:'#e4002b', color2:'#141414', home:'UK', base:'London, England', money:900, target:22, ppa:true,
   rp:{UK:45,NA:14,EU:15,JP:6,MX:3},
   shows:[{name:'PROGRESS Chapter',dow:0,every:2,off:1,lvl:2,cap:900,len:150}],
   ppv:{dow:0,every:8,off:6,lvl:2,cap:3000,len:180,names:['Super Strong Style 16','Wrestling Over Everything','Unboxing Live','Hello Wembley',"The Deadly Viper Tour",'In Brightest Day']}},
  {id:'REVPRO', name:'Revolution Pro Wrestling', short:'RevPro', color:'#c40000', color2:'#1b1b1b', home:'UK', base:'London, England', money:800, target:22, ppa:true,
   rp:{UK:42,NA:10,EU:12,JP:12,MX:3},
   shows:[{name:'Live in London',dow:0,every:2,off:0,lvl:2,cap:800,len:150}],
   ppv:{dow:6,every:8,off:2,lvl:2,cap:4000,len:180,names:['High Stakes','Epic Encounters','Summer Sizzler','Anniversary Show','Uprising','Revolution Rumble']}},
  {id:'EVE', name:'Pro-Wrestling: EVE', short:'EVE', color:'#9b1c8c', color2:'#160b14', home:'UK', base:'London, England', money:250, target:16, ppa:true,
   rp:{UK:30,NA:10,EU:8,JP:10,MX:2},
   shows:[{name:'EVE Live',dow:5,every:4,off:1,lvl:1,cap:500,len:120}],
   ppv:{dow:0,every:12,off:7,lvl:1,cap:2000,len:150,names:['Wrestle Queendom','She-1 Final','Riot Grrrls Rising','Anniversary Spectacular']}},
  {id:'ICW', name:'Insane Championship Wrestling', short:'ICW', color:'#f5a300', color2:'#141414', home:'UK', base:'Glasgow, Scotland', money:400, target:18, ppa:true,
   rp:{UK:32,NA:6,EU:6,JP:3,MX:2},
   shows:[{name:'ICW Fight Club',dow:0,every:2,off:1,lvl:1,cap:900,len:120}],
   ppv:{dow:0,every:12,off:9,lvl:1,cap:4000,len:180,names:['Square Go!','Shug\u2019s Hoose Party','Barramania','Fear & Loathing']}},
  {id:'OTT', name:'Over The Top Wrestling', short:'OTT', color:'#16a34a', color2:'#0c140f', home:'UK', base:'Dublin, Ireland', money:300, target:16, ppa:true,
   rp:{UK:28,NA:5,EU:6,JP:2,MX:1},
   shows:[{name:'OTT Invasion',dow:6,every:4,off:2,lvl:1,cap:1200,len:150}],
   ppv:{dow:6,every:12,off:5,lvl:1,cap:2000,len:180,names:['ScrapperMania','Anniversary Supershow','We Run This','WrestleRama']}},
  {id:'WXW', name:'Westside Xtreme Wrestling', short:'wXw', color:'#e2001a', color2:'#121212', home:'EU', base:'Oberhausen, Germany', money:600, target:18, ppa:true,
   rp:{EU:38,UK:10,NA:8,JP:6,MX:2},
   shows:[{name:'wXw Shortcut to the Top',dow:6,every:2,off:1,lvl:2,cap:700,len:150}],
   ppv:{dow:6,every:12,off:4,lvl:2,cap:2500,len:180,names:['16 Carat Gold','Back to the Roots','World Tag Team Festival','AMBITION Finals']}}
];

// company|name|gender|age|nationality|style|popularity|alignment(F=face H=heel T=tweener)
// Styles: B brawler, T technician, H high-flyer, P powerhouse, E entertainer, A all-rounder, L luchador, S strong style
const ROSTER = `
WWE|Roman Reigns|M|41|USA|P|97|F
WWE|Cody Rhodes|M|41|USA|A|95|F
WWE|CM Punk|M|48|USA|T|92|F
WWE|Seth Rollins|M|40|USA|A|91|H
WWE|Gunther|M|39|AUT|S|89|H
WWE|Brock Lesnar|M|49|USA|P|90|H
WWE|Randy Orton|M|46|USA|T|87|F
WWE|Jey Uso|M|41|USA|E|86|F
WWE|Drew McIntyre|M|41|SCO|B|85|H
WWE|Bron Breakker|M|28|USA|P|85|H
WWE|Jacob Fatu|M|34|USA|P|84|T
WWE|LA Knight|M|43|USA|E|82|F
WWE|Dominik Mysterio|M|29|USA|E|81|H
WWE|Logan Paul|M|31|USA|E|80|H
WWE|Oba Femi|M|28|NGA|P|80|T
WWE|Sami Zayn|M|42|CAN|A|80|F
WWE|Kevin Owens|M|42|CAN|B|79|H
WWE|Penta|M|41|MEX|L|80|F
WWE|Damian Priest|M|43|PUR|B|77|F
WWE|Rey Mysterio|M|51|USA|H|77|F
WWE|Rey Fénix|M|35|MEX|L|76|F
WWE|Bronson Reed|M|38|AUS|P|76|H
WWE|Finn Bálor|M|45|IRL|A|75|H
WWE|Solo Sikoa|M|33|USA|P|74|H
WWE|Trick Williams|M|32|USA|E|74|F
WWE|Jimmy Uso|M|41|USA|B|71|F
WWE|The Miz|M|46|USA|E|70|T
WWE|Ilja Dragunov|M|33|RUS|S|70|F
WWE|Rusev|M|40|BUL|P|69|H
WWE|Carmelo Hayes|M|31|USA|H|68|H
WWE|Shinsuke Nakamura|M|46|JPN|S|67|H
WWE|Je'Von Evans|M|22|USA|H|66|F
WWE|Chad Gable|M|40|USA|T|66|H
WWE|Johnny Gargano|M|39|USA|T|65|F
WWE|Montez Ford|M|36|USA|H|63|F
WWE|Pete Dunne|M|33|ENG|S|62|H
WWE|Nathan Frazer|M|28|ENG|H|62|F
WWE|Axiom|M|30|ESP|H|62|F
WWE|Powerhouse Hobbs|M|35|USA|P|62|H
WWE|JC Mateo|M|44|USA|P|60|H
WWE|Austin Theory|M|29|USA|A|60|H
WWE|Angelo Dawkins|M|36|USA|P|58|F
WWE|JD McDonagh|M|36|IRL|T|58|H
WWE|Ludwig Kaiser|M|35|GER|T|58|H
WWE|Grayson Waller|M|36|AUS|E|57|H
WWE|Tama Tonga|M|43|USA|B|55|H
WWE|Danhausen|M|36|USA|E|58|F
WWE|Otis|M|35|USA|P|50|F
WWE|Talla Tonga|M|29|USA|P|52|H
WWE|Rhea Ripley|F|29|AUS|P|90|F
WWE|Becky Lynch|F|39|IRL|B|88|H
WWE|Charlotte Flair|F|40|USA|A|86|F
WWE|Liv Morgan|F|32|USA|E|84|H
WWE|Iyo Sky|F|36|JPN|H|82|F
WWE|Bianca Belair|F|37|USA|P|82|F
WWE|Tiffany Stratton|F|27|USA|A|82|F
WWE|Jade Cargill|F|34|USA|P|80|F
WWE|Stephanie Vaquer|F|33|CHI|T|78|F
WWE|Alexa Bliss|F|35|USA|E|76|F
WWE|Asuka|F|45|JPN|S|75|H
WWE|Bayley|F|37|USA|T|72|F
WWE|Lyra Valkyria|F|29|IRL|T|72|F
WWE|Naomi|F|39|USA|A|72|H
WWE|Giulia|F|32|JPN|S|72|H
WWE|Nikki Bella|F|42|USA|E|70|F
WWE|Nia Jax|F|42|AUS|P|70|H
WWE|Chelsea Green|F|35|CAN|E|70|H
WWE|Roxanne Perez|F|24|USA|T|70|H
WWE|Raquel Rodriguez|F|35|USA|P|66|H
WWE|Zelina Vega|F|35|USA|L|62|F
WWE|Maxxine Dupri|F|28|USA|H|58|F
WWE|Piper Niven|F|35|SCO|P|56|H
WWE|Candice LeRae|F|40|USA|T|55|H
WWE|Natalya|F|44|CAN|T|55|F
WWE|Michin|F|36|USA|B|55|F
WWE|Ivy Nile|F|33|USA|T|54|H
NXT|Ricky Saints|M|36|USA|E|70|F
NXT|Ethan Page|M|37|CAN|E|66|H
NXT|Tony D'Angelo|M|30|USA|B|62|F
NXT|Myles Borne|M|28|USA|A|58|F
NXT|Noam Dar|M|33|SCO|T|56|H
NXT|Josh Briggs|M|32|USA|P|56|F
NXT|Shawn Spears|M|45|CAN|T|54|H
NXT|Tavion Heights|M|29|USA|P|52|H
NXT|Lexis King|M|35|USA|T|50|H
NXT|Stacks|M|30|USA|B|50|F
NXT|Sol Ruca|F|27|USA|H|70|F
NXT|Jacy Jayne|F|29|USA|E|66|H
NXT|Jordynne Grace|F|30|USA|P|66|F
NXT|Kelani Jordan|F|25|USA|H|64|F
NXT|Blake Monroe|F|29|USA|E|64|T
NXT|Jaida Parker|F|27|USA|B|62|H
NXT|Lola Vice|F|28|USA|S|60|F
NXT|Zaria|F|28|ENG|P|58|F
NXT|Tatum Paxley|F|33|USA|E|56|T
NXT|Lash Legend|F|29|USA|P|54|H
NXT|Fallon Henley|F|28|USA|B|52|H
NXT|Thea Hail|F|23|USA|T|50|F
NXT|Wren Sinclair|F|25|ENG|T|48|F
NXT|Izzi Dame|F|28|USA|P|46|H
AEW|Hangman Adam Page|M|35|USA|A|88|F
AEW|MJF|M|30|USA|E|88|H
AEW|Will Ospreay|M|33|ENG|H|86|F
AEW|Kenny Omega|M|43|CAN|A|85|F
AEW|Swerve Strickland|M|36|USA|A|84|F
AEW|Jon Moxley|M|41|USA|B|84|H
AEW|Kazuchika Okada|M|39|JPN|S|82|H
AEW|Samoa Joe|M|48|USA|B|80|F
AEW|Adam Copeland|M|53|CAN|A|80|F
AEW|Darby Allin|M|33|USA|H|78|F
AEW|Konosuke Takeshita|M|31|JPN|S|78|H
AEW|Místico|M|33|MEX|L|76|F
AEW|Kyle Fletcher|M|27|AUS|A|74|H
AEW|Orange Cassidy|M|42|USA|E|74|F
AEW|Christian Cage|M|53|CAN|E|74|H
AEW|Kofi|M|45|GHA|H|72|F
AEW|Austin Creed|M|40|USA|A|68|F
AEW|Claudio Castagnoli|M|46|SUI|P|72|H
AEW|Jay White|M|34|NZL|A|72|H
AEW|Bandido|M|31|MEX|L|72|F
AEW|Dax Harwood|M|42|USA|T|72|H
AEW|Cash Wheeler|M|39|USA|T|70|H
AEW|Matt Jackson|M|41|USA|H|70|H
AEW|Nick Jackson|M|37|USA|H|70|H
AEW|Ricochet|M|38|USA|H|70|H
AEW|Andrade|M|36|MEX|A|68|H
AEW|Brody King|M|39|USA|P|68|F
AEW|PAC|M|40|ENG|H|66|H
AEW|Josh Alexander|M|39|CAN|T|66|H
AEW|Mark Briscoe|M|41|USA|B|66|F
AEW|Tommaso Ciampa|M|41|USA|B|64|H
AEW|Jack Perry|M|29|USA|A|64|H
AEW|Daniel Garcia|M|27|USA|T|62|T
AEW|Hook|M|27|USA|B|60|F
AEW|Wheeler Yuta|M|29|USA|T|60|H
AEW|Kyle O'Reilly|M|39|CAN|T|60|F
AEW|Roderick Strong|M|43|USA|T|60|F
AEW|Hechicero|M|38|MEX|T|60|H
AEW|Máscara Dorada|M|37|MEX|L|60|F
AEW|Chris Sabin|M|44|USA|H|58|F
AEW|Alex Shelley|M|43|USA|T|58|F
AEW|Sammy Guevara|M|33|USA|H|58|T
AEW|Dustin Rhodes|M|57|USA|B|58|F
AEW|Komander|M|28|MEX|L|58|F
AEW|Juice Robinson|M|37|USA|B|56|H
AEW|Bryan Keith|M|32|USA|B|56|H
AEW|Zachary Wentz|M|32|USA|H|52|F
AEW|Dezmond Xavier|M|32|USA|H|52|F
AEW|Big Bill|M|38|USA|P|54|H
AEW|Lance Archer|M|49|USA|P|54|H
AEW|Toni Storm|F|31|AUS|E|84|F
AEW|Mercedes Moné|F|34|USA|A|84|H
AEW|Kris Statlander|F|31|USA|P|80|F
AEW|Jamie Hayter|F|31|ENG|B|74|F
AEW|Thunder Rosa|F|40|USA|L|68|F
AEW|Athena|F|38|USA|A|68|H
AEW|Willow Nightingale|F|32|USA|P|68|F
AEW|Harley Cameron|F|26|AUS|E|64|F
AEW|Hikaru Shida|F|38|JPN|S|62|F
AEW|Megan Bayne|F|30|USA|P|62|H
AEW|Riho|F|28|JPN|H|58|F
AEW|Thekla|F|33|AUT|E|58|H
AEW|Julia Hart|F|25|USA|E|58|H
AEW|Persephone|F|31|MEX|L|56|F
AEW|Skye Blue|F|26|USA|H|54|H
AEW|Anna Jay|F|28|USA|T|54|F
AEW|Cassie Lee|F|37|AUS|E|54|F
AEW|Jessie McKay|F|36|AUS|E|52|F
AEW|Marina Shafir|F|37|USA|S|52|H
AEW|Queen Aminata|F|30|SEN|B|52|F
TNA|Mike Santana|M|34|PUR|B|70|F
TNA|Joe Hendry|M|38|SCO|E|74|F
TNA|Nic Nemeth|M|46|USA|A|70|F
TNA|Jeff Hardy|M|49|USA|H|66|F
TNA|Matt Hardy|M|52|USA|E|62|F
TNA|Moose|M|42|USA|P|64|H
TNA|Leon Slater|M|21|ENG|H|64|F
TNA|Frankie Kazarian|M|49|USA|T|62|H
TNA|Mustafa Ali|M|40|USA|H|60|H
TNA|Steve Maclin|M|39|USA|B|60|H
TNA|Matt Cardona|M|41|USA|E|60|H
TNA|Eddie Edwards|M|42|USA|T|56|H
TNA|Eric Young|M|47|CAN|B|56|H
TNA|Mance Warner|M|33|USA|B|56|F
TNA|Elijah|M|38|USA|E|54|F
TNA|AJ Francis|M|38|USA|E|54|H
TNA|Jake Something|M|36|USA|B|50|F
TNA|Masha Slamovich|F|30|RUS|S|66|T
TNA|Tessa Blanchard|F|31|USA|T|62|H
TNA|Ash by Elegance|F|31|USA|E|56|H
TNA|Rosemary|F|43|CAN|B|54|T
TNA|Arianna Grace|F|24|CAN|E|52|H
TNA|Xia Brookside|F|28|ENG|E|52|F
TNA|Lei Ying Lee|F|29|MAS|H|52|F
TNA|Jody Threat|F|33|CAN|B|50|F
TNA|Tasha Steelz|F|33|USA|E|50|H
NJPW|Zack Sabre Jr.|M|39|ENG|T|78|T
NJPW|Yota Tsuji|M|32|JPN|A|72|F
NJPW|Shingo Takagi|M|43|JPN|S|68|F
NJPW|Hiromu Takahashi|M|36|JPN|H|66|F
NJPW|El Desperado|M|42|JPN|L|66|H
NJPW|Shota Umino|M|29|JPN|A|66|F
NJPW|Gabe Kidd|M|29|ENG|B|64|H
NJPW|Hirooki Goto|M|47|JPN|S|64|F
NJPW|David Finlay|M|33|USA|B|62|H
NJPW|Callum Newman|M|23|ENG|H|62|H
NJPW|EVIL|M|39|JPN|B|60|H
NJPW|Jake Lee|M|37|JPN|P|60|H
NJPW|SANADA|M|38|JPN|T|58|H
NJPW|Boltin Oleg|M|32|KAZ|P|58|F
NJPW|Kevin Knight|M|29|USA|H|58|F
NJPW|Taiji Ishimori|M|43|JPN|H|58|H
NJPW|Taichi|M|46|JPN|E|56|T
NJPW|Great-O-Khan|M|35|JPN|P|56|H
NJPW|Drilla Moloney|M|29|ENG|P|54|H
NJPW|Kosei Fujita|M|24|JPN|H|54|F
NJPW|Ren Narita|M|28|JPN|T|54|H
NJPW|Yoh|M|37|JPN|H|52|F
NJPW|Master Wato|M|29|JPN|H|50|F
CMLL|Atlantis Jr.|M|28|MEX|L|62|F
CMLL|Templario|M|32|MEX|L|58|F
CMLL|Titán|M|35|MEX|L|58|F
CMLL|Último Guerrero|M|53|MEX|T|58|H
CMLL|Ángel de Oro|M|37|MEX|L|56|F
CMLL|Soberano Jr.|M|28|MEX|L|56|F
CMLL|Niebla Roja|M|36|MEX|L|54|F
CMLL|Averno|M|49|MEX|B|54|H
CMLL|Bárbaro Cavernario|M|34|MEX|B|54|H
CMLL|Star Jr.|M|26|MEX|L|52|F
CMLL|Euforia|M|46|MEX|B|52|H
CMLL|Volador Jr.|M|44|MEX|L|60|T
CMLL|Lluvia|F|31|MEX|L|50|F
CMLL|Zeuxis|F|37|MEX|L|48|H
CMLL|Reyna Isis|F|30|MEX|P|46|H
CMLL|La Catalina|F|29|MEX|L|46|F
PROGRESS|Malakai Black|M|41|NED|S|66|H
PROGRESS|Cara Noir|M|39|ENG|S|46|T
PROGRESS|Man Like DeReiss|M|30|ENG|A|46|F
PROGRESS|Big Damo|M|41|IRL|P|44|H
PROGRESS|Spike Trivet|M|32|ENG|E|40|H
PROGRESS|Kid Lykos|M|30|WAL|H|38|F
PROGRESS|Charles Crowley|M|29|ENG|A|36|F
PROGRESS|Tommy Tanner|M|27|ENG|B|34|F
PROGRESS|Gene Munny|M|33|ENG|E|34|T
PROGRESS|Saxon Huxley|M|37|ENG|P|34|H
PROGRESS|Nico Angelo|M|34|ENG|E|33|H
PROGRESS|Will Kroos|M|34|ENG|P|32|H
PROGRESS|Simon Miller|M|37|ENG|P|30|F
PROGRESS|Rhio|F|31|ENG|T|44|F
PROGRESS|Alexxis Falcon|F|28|USA|A|38|F
PROGRESS|Rayne Leverkusen|F|25|ENG|B|36|H
PROGRESS|Emersyn Jayne|F|27|ENG|E|33|H
REVPRO|Michael Oku|M|27|ENG|H|46|F
REVPRO|Connor Mills|M|27|ENG|A|42|H
REVPRO|Jay Joshua|M|29|ENG|A|38|F
REVPRO|Mark Haskins|M|38|ENG|T|38|H
REVPRO|Sha Samuels|M|42|ENG|B|36|H
REVPRO|Leyton Buzzard|M|28|ENG|H|36|F
REVPRO|Joe Lando|M|31|ENG|H|36|F
REVPRO|Luke Jacobs|M|28|ENG|P|34|H
REVPRO|Ethan Allen|M|27|ENG|T|32|H
REVPRO|Robbie X|M|31|ENG|H|32|F
REVPRO|1 Called Manders|M|30|USA|B|30|F
REVPRO|Thomas Shire|M|30|ENG|T|28|H
REVPRO|Liam Slater|M|24|ENG|H|28|F
REVPRO|Nino Bryant|M|26|ENG|H|28|F
REVPRO|Cameron Khai|M|26|ENG|H|28|F
REVPRO|Kanji|F|25|ENG|S|38|H
REVPRO|Alex Windsor|F|32|ENG|T|40|F
EVE|Session Moth Martina|F|34|IRL|E|40|T
EVE|Nikki Storm|F|37|SCO|E|40|H
EVE|Dakota Kai|F|38|NZL|T|56|F
EVE|Emi Sakura|F|49|JPN|T|34|H
EVE|Nightshade|F|30|ENG|P|32|H
EVE|Debbie Keitel|F|30|ENG|B|30|F
EVE|Vertvixon|F|30|ENG|E|28|H
EVE|Amira Blair|F|26|ENG|A|28|F
EVE|Lucy Deathmatch|F|27|ENG|B|26|T
ICW|Mark Coffey|M|37|SCO|B|34|H
ICW|Wolfgang|M|39|SCO|P|32|F
ICW|BT Gunn|M|38|SCO|B|30|H
ICW|Kez Evans|M|36|SCO|B|28|H
ICW|Jason Reed|M|32|SCO|P|28|F
ICW|Stevie Boy|M|32|SCO|E|26|H
ICW|Myles Kayman|M|26|SCO|H|24|F
ICW|Colton Davis|M|27|SCO|A|24|F
ICW|Brody Turnbull|M|27|SCO|B|22|H
ICW|Jake Lawless|M|28|SCO|B|22|H
ICW|Angel Hayze|F|27|ENG|E|30|H
ICW|Molly Spartan|F|27|SCO|T|28|F
OTT|Trent Seven|M|45|ENG|B|38|H
OTT|LJ Cleary|M|31|IRL|A|32|F
OTT|Charlie Sterling|M|33|IRL|E|30|H
WXW|Axel Tischer|M|39|GER|P|40|H
WXW|Ahura|M|31|GER|S|34|F
WXW|Robert Dreissker|M|37|GER|P|34|H
WXW|Peter Tihanyi|M|30|HUN|H|30|F
WXW|Marius Al-Ani|M|34|GER|A|30|F
WXW|Laurance Roman|M|31|GER|T|30|H
WXW|Stephanie Maze|F|26|GER|T|30|F
GCW|Effy|M|33|USA|E|40|F
GCW|Nick Gage|M|46|USA|B|40|H
GCW|Blake Christian|M|28|USA|H|40|F
GCW|Joey Janela|M|37|USA|E|38|T
GCW|Matt Tremont|M|40|USA|B|30|F
GCW|Tony Deppen|M|32|USA|T|30|H
GCW|Gringo Loco|M|39|USA|L|30|F
GCW|Atticus Cogar|M|32|USA|B|28|H
GCW|Jimmy Lloyd|M|34|USA|B|28|F
GCW|Cole Radrick|M|28|USA|H|26|F
GCW|Allie Katch|F|31|USA|B|36|T
GCW|Sawyer Wreck|F|31|USA|P|24|F
MLW|Matt Riddle|M|40|USA|S|52|T
MLW|Satoshi Kojima|M|56|JPN|P|40|F
MLW|Donovan Dijak|M|38|USA|P|38|H
MLW|Alex Kane|M|33|USA|P|36|H
MLW|Mads Krule Krügger|M|37|USA|P|32|H
MLW|Paul London|M|46|USA|H|30|F
MLW|Bad Dude Tito|M|36|USA|B|28|H
MLW|Okumura|M|50|JPN|T|28|H
MLW|Delmi Exo|F|32|USA|A|30|F
MLW|Janai Kai|F|26|USA|S|28|H
AAA|El Hijo del Vikingo|M|28|MEX|L|62|F
AAA|Alberto El Patrón|M|49|MEX|A|56|H
AAA|Psycho Clown|M|40|MEX|B|54|F
AAA|Laredo Kid|M|39|MEX|L|48|F
AAA|Pagano|M|38|MEX|B|46|H
AAA|Mr. Iguana|M|30|MEX|E|44|F
AAA|Octagón Jr.|M|33|MEX|L|44|F
AAA|Taurus|M|42|MEX|P|38|H
AAA|Niño Hamburguesa|M|38|MEX|E|36|F
AAA|Cibernético|M|50|MEX|B|36|H
AAA|Flammer|F|30|MEX|L|38|H
AAA|Dalys|F|34|MEX|P|36|H
AAA|Lady Shani|F|37|MEX|B|34|F
AAA|Faby Apache|F|45|MEX|L|34|F
NOAH|Kaito Kiyomiya|M|30|JPN|A|50|F
NOAH|KENTA|M|45|JPN|S|50|H
NOAH|Yoshiki Inamura|M|33|JPN|P|48|F
NOAH|Kenoh|M|41|JPN|S|48|H
NOAH|Naomichi Marufuji|M|47|JPN|T|46|F
NOAH|Go Shiozaki|M|44|JPN|S|44|F
NOAH|OZAWA|M|28|JPN|E|44|H
NOAH|Takashi Sugiura|M|56|JPN|B|40|H
NOAH|Galeno|M|37|JPN|P|36|H
NOAH|Jack Morris|M|31|ENG|B|36|H
NOAH|Daga|M|37|MEX|L|34|H
NOAH|Ninja Mack|M|30|USA|H|34|F
NOAH|Eita|M|33|JPN|H|32|H
NOAH|Atsushi Kotoge|M|48|JPN|H|30|F
STARDOM|Saya Kamitani|F|31|JPN|H|58|T
STARDOM|Starlight Kid|F|25|JPN|H|50|H
STARDOM|Momo Watanabe|F|26|JPN|S|50|H
STARDOM|AZM|F|23|JPN|H|46|F
STARDOM|Maika|F|30|JPN|P|44|F
STARDOM|Suzu Suzuki|F|23|JPN|B|44|H
STARDOM|Natsupoi|F|30|JPN|H|42|H
STARDOM|Hazuki|F|29|JPN|S|40|F
STARDOM|Saori Anou|F|32|JPN|T|36|F
STARDOM|Konami|F|29|JPN|S|36|H
STARDOM|Koguma|F|29|JPN|H|34|F
STARDOM|Mei Seira|F|26|JPN|H|34|F
STARDOM|Ruaka|F|21|JPN|E|30|H
STARDOM|Hanan|F|22|JPN|T|30|F
FA|Braun Strowman|M|43|USA|P|72|F
FA|Tetsuya Naito|M|44|JPN|E|74|T
FA|Chris Jericho|M|56|CAN|E|72|H
FA|Sheamus|M|48|IRL|B|70|F
FA|Karrion Kross|M|41|USA|B|66|H
FA|Ricky Starks|M|36|USA|E|64|T
FA|Santos Escobar|M|42|MEX|L|60|H
FA|Apollo Crews|M|39|USA|A|58|F
FA|Bo Dallas|M|36|USA|B|60|T
FA|Joe Gacy|M|39|USA|B|50|H
FA|Jasper Troy|M|28|USA|P|50|F
FA|Kairi Sane|F|38|JPN|H|66|F
FA|Alba Fyre|F|32|SCO|B|54|T
FA|Nikki Cross|F|37|SCO|B|52|T
FA|Scarlett|F|35|USA|E|54|H
FA|Shayna Baszler|F|46|USA|S|58|H
`;

// Hand-tuned attribute overrides (1-20)
const OVERRIDES = {
 'Roman Reigns':{char:19,star:20,look:18,mic:16},'Cody Rhodes':{mic:18,char:19,star:19,psych:18},'CM Punk':{mic:20,char:19,psych:18},
 'Seth Rollins':{char:18,aerial:15,psych:18},'Gunther':{tech:19,brawl:19,tough:19,mic:15},'Brock Lesnar':{power:20,star:20,mic:11,stamina:11},
 'Randy Orton':{psych:20,tech:17,char:17},'Jey Uso':{char:19,mic:13},'LA Knight':{mic:19,char:19},'Dominik Mysterio':{acting:18,char:18},
 'Logan Paul':{char:18,aerial:16,athl:19},'Bron Breakker':{power:19,athl:19},'Rey Mysterio':{aerial:18,stamina:11},'Penta':{aerial:18,char:17},
 'Rhea Ripley':{power:16,char:18,star:18},'Becky Lynch':{mic:18,char:18},'Charlotte Flair':{tech:17,star:18},'Iyo Sky':{aerial:19},
 'Will Ospreay':{aerial:20,tech:18,stamina:19},'Kenny Omega':{tech:18,aerial:17,psych:18},'MJF':{mic:20,char:18,acting:18},
 'Swerve Strickland':{char:18,aerial:16},'Hangman Adam Page':{acting:18,char:17},'Jon Moxley':{brawl:20,tough:20},'Samoa Joe':{brawl:18,mic:17},
 'Kazuchika Okada':{tech:18,star:18,psych:19},'Orange Cassidy':{char:19,acting:17},'Christian Cage':{mic:19,acting:18,psych:18},
 'Toni Storm':{char:19,acting:20,mic:17},'Mercedes Moné':{char:18,star:18},'Zack Sabre Jr.':{tech:20,psych:18},'Místico':{aerial:19,star:17},
 'Chris Jericho':{mic:19,char:18,psych:19},'Matt Hardy':{mic:17,acting:18},'Joe Hendry':{char:19,mic:17},'Tetsuya Naito':{char:19,psych:17},
 'Bryan Danielson':{tech:20},'Brody King':{power:16},'Oba Femi':{power:20,tough:18}
};

const TAG_TEAMS = [
 ['WWE','The Usos',['Jey Uso','Jimmy Uso']],['WWE','Street Profits',['Montez Ford','Angelo Dawkins']],['WWE','Fraxiom',['Nathan Frazer','Axiom']],
 ['WWE','Judgment Day',['Finn Bálor','JD McDonagh']],['WWE','The MFT',['Tama Tonga','Talla Tonga']],['WWE','A-Town Down Under',['Austin Theory','Grayson Waller']],
 ['AEW','The Young Bucks',['Matt Jackson','Nick Jackson']],['AEW','FTR',['Dax Harwood','Cash Wheeler']],['AEW','Brodido',['Brody King','Bandido']],
 ['AEW','The New Level',['Kofi','Austin Creed']],['AEW','Motor City Machine Guns',['Chris Sabin','Alex Shelley']],['AEW','The Rascalz',['Zachary Wentz','Dezmond Xavier']],
 ['AEW','The IInspiration',['Cassie Lee','Jessie McKay']],['TNA','The Hardys',['Matt Hardy','Jeff Hardy']],['NJPW','House of Torture',['EVIL','SANADA']],
 ['NJPW','Bishamon',['Hirooki Goto','Yoh']],['NXT','Meta-Four',['Noam Dar','Lash Legend']],['REVPRO','Young Guns',['Luke Jacobs','Ethan Allen']],['ICW','The Dangerous Brothers',['BT Gunn','Kez Evans']],['ICW','Arcade Violence',['Brody Turnbull','Jake Lawless']],['GCW','Hardcore Outlaws',['Matt Tremont','Atticus Cogar']]
];

// company: [name, division, tagTeam?, tier(1=world)]
const TITLES = {
 WWE:[['Undisputed WWE Championship','M',0,1],['World Heavyweight Championship','M',0,1],['Intercontinental Championship','M',0,2],['United States Championship','M',0,2],
      ['WWE Women’s Championship','F',0,1],['Women’s World Championship','F',0,1],['World Tag Team Championship','M',1,2],['WWE Tag Team Championship','M',1,2]],
 AEW:[['AEW World Championship','M',0,1],['AEW International Championship','M',0,2],['AEW TNT Championship','M',0,2],['AEW Women’s World Championship','F',0,1],['AEW TBS Championship','F',0,2],['AEW World Tag Team Championship','M',1,2]],
 NXT:[['NXT Championship','M',0,1],['NXT North American Championship','M',0,2],['NXT Women’s Championship','F',0,1],['NXT Women’s North American Championship','F',0,2]],
 TNA:[['TNA World Championship','M',0,1],['TNA X-Division Championship','M',0,2],['TNA Knockouts World Championship','F',0,1],['TNA World Tag Team Championship','M',1,2]],
 NJPW:[['IWGP World Heavyweight Championship','M',0,1],['NEVER Openweight Championship','M',0,2],['IWGP Junior Heavyweight Championship','M',0,2],['IWGP Tag Team Championship','M',1,2]],
 PROGRESS:[['PROGRESS Men\u2019s World Championship','M',0,1],['PROGRESS Atlas Championship','M',0,2],['PROGRESS Women\u2019s World Championship','F',0,1],['PROGRESS Tag Team Championship','M',1,2]],
 REVPRO:[['Undisputed British Heavyweight Championship','M',0,1],['Undisputed British Cruiserweight Championship','M',0,2],['Undisputed British Women\u2019s Championship','F',0,1],['Undisputed British Tag Team Championship','M',1,2]],
 EVE:[['EVE Championship','F',0,1],['EVE International Championship','F',0,2]],
 ICW:[['ICW World Heavyweight Championship','M',0,1],['ICW Zero-G Championship','M',0,2],['ICW Women\u2019s World Championship','F',0,1],['ICW World Tag Team Championship','M',1,2]],
 OTT:[['OTT World Championship','M',0,1],['OTT Women\u2019s Championship','F',0,1]],
 WXW:[['wXw Unified World Wrestling Championship','M',0,1],['wXw Shotgun Championship','M',0,2],['wXw Women\u2019s Championship','F',0,1]],
 GCW:[['GCW World Championship','M',0,1],['GCW Ultraviolent Championship','M',0,2],['JCW Women\u2019s Championship','F',0,2],['GCW Tag Team Championship','M',1,2]],
 MLW:[['MLW World Heavyweight Championship','M',0,1],['MLW National Openweight Championship','M',0,2],['MLW Women\u2019s World Featherweight Championship','F',0,1]],
 AAA:[['AAA Mega Championship','M',0,1],['AAA Latin American Championship','M',0,2],['AAA Reina de Reinas Championship','F',0,1]],
 NOAH:[['GHC Heavyweight Championship','M',0,1],['GHC National Championship','M',0,2],['GHC Junior Heavyweight Championship','M',0,2]],
 STARDOM:[['World of Stardom Championship','F',0,1],['Wonder of Stardom Championship','F',0,1],['Goddesses of Stardom Championship','F',1,2]],
 CMLL:[['CMLL World Heavyweight Championship','M',0,1],['CMLL World Middleweight Championship','M',0,2],['CMLL World Women’s Championship','F',0,1]]
};

const NAMEPOOL = {
 UK:{m:['Jack','Harry','Callum','Rhys','Connor','Lewis','Kieran','Ollie','Finn','Declan','Ewan','Jamie','Liam','Tom'],f:['Ellie','Freya','Chloe','Amber','Niamh','Isla','Megan','Lily','Erin','Cara'],l:['Walsh','Hughes','Kennedy','Fletcher','Murphy','Bennett','Doyle','Shaw','Barker','Holt','McKenzie','Byrne','Rowe','Ashdown','Kerr','Lowe'],n:['ENG','ENG','ENG','SCO','WAL','IRL','IRL']},
 EU:{m:['Lukas','Jonas','Matteo','Hugo','Mikael','Stefan','Lars','Pavel','Luca','Emil'],f:['Lena','Clara','Elin','Sofia','Nora','Mila','Ines'],l:['Brandt','Novak','Keller','Moreau','Lindqvist','Rossi','Weber','Kowalski','Dumont','Varga'],n:['GER','GER','FRA','ITA','ESP','NED','SWE','POL','AUT']},
 JP:{m:['Daiki','Ryota','Shun','Yuto','Haruki','Sota','Takumi','Kaito','Ren','Hayato'],f:['Yuka','Rin','Mio','Aoi','Hina','Saki','Kana','Natsu'],l:['Mori','Fujii','Ishida','Kondo','Ogawa','Sakamoto','Murata','Hayashi','Kudo','Endo'],n:['JPN']},
 MX:{m:['Halcón','Relámpago','Cometa','Jaguar','Tiburón','Espectro','Centella','Escorpión','Lince','Coyote','Cuervo','Trueno'],f:['Estrella','Luna','Gema','Pantera','Aurora','Brisa'],l:['Negro','Plateado','Infernal','Jr.','de Oro','Salvaje','Azul','Dorado','Celestial'],n:['MEX','MEX','MEX','PUR','CHI','PER']},
 OZ:{m:['Lachlan','Mitch','Brodie','Riley','Hamish','Cooper','Tane','Nikau','Jordie','Kale'],f:['Tahlia','Ruby','Maia','Jess','Sienna','Aroha'],l:['Murray','Kelly','Walker','Fraser','Te Ao','Parata','Nguyen','Bailey','Hollis','Ngata'],n:['AUS','AUS','AUS','NZL']},
 NA:null};
const FIRST = ['Jake','Marcus','Ty','Dante','Rio','Kai','Brandon','Cole','Nico','Ezra','Malik','Jordan','Liam','Tyson','Hiro','Kenta','Diego','Mateo','Felix','Owen','Ash','Viktor','Cruz','Remy'];
const FIRSTF = ['Nova','Skyler','Jade','Mila','Raven','Lexi','Aria','Sasha','Kira','Zoe','Luna','Tia','Maya','Dahlia','Rina','Vera'];
const LAST = ['Steele','Cross','Vance','Ryder','Blaze','Knox','Hale','Rivers','Sterling','Stone','Wolfe','Kane','Drake','Frost','Reyes','Nakamoto','Price','Valor','Locke','Mercer','Graves','Hunter','Quinn','Sato'];
const NATS = ['USA','USA','USA','CAN','ENG','MEX','JPN','AUS','IRL','PUR','GER','SCO'];
