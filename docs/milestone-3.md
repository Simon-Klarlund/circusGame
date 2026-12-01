# Milepæl 3: første nat (Natskiftet)

**Mål:** I grå klodser kan 1 til 4 spillere gennemføre én nat i den ulovlige cigaretfabrik
bag starterteltet. Stefan Lazar viser baglokalet, fordi "cirkusset betaler ikke regningerne".
Spillerne tørrer, blander og ruller cigaretter, sætter crewet på stationer, ryger deres egne
blandinger og mærker effekten, kører varerne ud i lastbilen til drop-off points og sælger dem.
Politibjørnen på cykel patruljerer gaderne. Om morgenen ligger der sorte penge i en fælles pung.

Det er den anden rigtige milepæl. Showet er det, man ser. Fabrikken er det, man tjener (K1).
Milepæl 3 bygger fabrikken. Koblingen mellem nat og show (hvidvask, blandinger på scenen,
køb af tools) er milepæl 4.

**Status:** spec. Der er ikke skrevet kode til milepæl 3 endnu. Milepæl 2 bygges sideløbende
i en anden tråd, så milepæl 3 må ikke ændre i showets kode (afsnit 8, "Parallelt med milepæl 2").

**Kilder:** scope-siden (https://claude.ai/artifact/4Xd5sUjBHve4KQ4DbPEar7), beslutningstræet
(`docs/decision-tree.md`), handoverne, `docs/milestone-2.md` og issues i milestone *M3 Første
nat* (#7, #29 til #32, #49, #78, #82). Spec'en låner også en grå udgave af tre issues, der i dag
ligger i senere milepæle: #33 Crewet bemander stationerne (M4), #40 Rygning i first person (M4)
og #52 Politibjørnen på cykel (M5). Om de skal flyttes, er spørgsmål M3-1.

### Sådan læses dokumentet

- Det, der er **besluttet**, har en kilde i parentes, fx (Q38) eller (K14).
- Alt mærket **[gæt]** er Claudes forslag. Det er ikke besluttet og må gerne rettes.
  Tal (sekunder, point, priser, procenter) er altid gæt og ligger i data, så de kan tunes uden kode.
- De åbne spørgsmål M3-1 til M3-10 står i afsnit 11, hver med en anbefaling. Indtil de er
  besvaret, bygges anbefalingen.

## 1. Det, vi skal kunne mærke

1. **Sjovt at fejle.** En cigaret, der falder fra hinanden, en blind mand, der går ind i en
   væg med en kasse varer, en spiller, der bliver til en bjørn midt i salget. Fails er indhold.
2. **Rigtig artist på rigtig plads.** Hvem står hvor, betyder noget, og det er sjovt at
   gætte forkert (Q38).
3. **Travlt, men ikke stress.** Natten er 20 minutter (Q35). Der skal være mere at lave, end
   man kan nå, så man må dele sig op.
4. **Spænding på gaden.** Varerne skal ud af teltet, og politibjørnen kan komme. Det er den
   eneste rigtige fare i milepæl 3.
5. **Man ryger det, man laver.** Blandingerne kan mærkes i kroppen (K13, Q33).

**Testen for milepælen:** to spillere gennemfører en nat, sælger mindst én pakke og vil gerne
have en nat mere for at gøre det bedre.

## 2. Hvad er med, og hvad er ikke

| Med i milepæl 3 | Ikke med (kommer senere) |
|---|---|
| Baglokalet bag starterteltet som natfabrik i grå klodser (#29) | Rigtig art til fabrik, lastbil og by (#101, M5) |
| Ét stationsloop: dyrk, tør, bland, rul og pak (#30, #31) [gæt: dyrk og tør i kort udgave] | Rullemaskine, større tørrestativ, hemmelige rum i lastbilen (udvidelser) |
| 3 tilsætninger med hver sin effekt (afsnit 5) [gæt] | Hele produktstigen og cigarer (K6) |
| Ryg din egen blanding og mærk effekten i first person (grå udgave af #40) | Blandinger på scenen, bad batch og topkvalitet i showet (#42, M4) |
| Crewet sættes på stationer: Stefan og 2 pladsholdere (grå udgave af #33) | Crew-niveauer, løn, træthed og søvn mod penge (#34, #60, M5) |
| Kør selv i lastbilen til 2–3 drop-off points (#78, #32, #49) | Lastbilens kapacitet og niveauer (#77 M4, #76 M5) |
| Fælles pung med sorte og rene penge (#82) | Hvidvask gennem billetsalget (#35, M4) og telefonshoppen (#83, M4) |
| Politibjørnen på cykel patruljerer om natten (grå udgave af #52) | Fængselsnat, kaution og tab af inventory i fuld udgave (#53, #54, M5) |
| Kobling til dag/nat-cyklussen (#7), som den anden dev bygger, og "sov og skip natten" (Q35) | Lommetyveri (#51, M5) |
| Morgentavle med nattens resultat | Gælden og afdraget til baronen (#5, M5) |
| EditMode-tests af kvalitet, blanding, crew-arbejde, salg og pung | Customization og evne-inventory (#70, #71, M5) |

## 3. Nattens forløb

Selve dag/nat-cyklussen (#7: uret, 20 min dag og 20 min nat, lys og skift) bygges af den anden dev
og er et **eksternt system** for milepæl 3. Milepæl 3 beskriver ikke, hvordan den virker indeni,
kun hvad natten gør, når cyklussen melder start og slut (afsnit 8, "Kobling til dag/nat-cyklussen").
Faserne herunder er nattens egne faser inde i cyklussens nat, og serveren styrer dem.

```
Skumring  →  Stefans rundvisning (kun første nat)  →  Natskiftet  →  Daggry  →  Morgentavle  →  Dag
```

| Fase | Hvad sker der | Længde [gæt] |
|---|---|---|
| **Skumring** | Cyklussen melder "nat starter". Teltets bagdør låses op, og fabrikken vågner. | ca. 10 sek |
| **Stefans rundvisning** | Første nat går Stefan med spillerne gennem baglokalet og peger på hver station med en kort replik. Hjælpetekster er slået til som i milepæl 2 (M2-7). Kan springes over med en knap fra anden nat. | 1 til 2 min |
| **Natskiftet** | Den frie del. Spillerne og crewet producerer, kører ud og sælger. Politibjørnen patruljerer gaderne. | Resten af de 20 min (Q35) |
| **Daggry** | Cyklussen melder "nat slutter", eller alle spillere har lagt sig i en køjeseng (Q35: man kan sove og skippe natten), og natten beder cyklussen om at springe til morgen. Lastbilen skal være tilbage ved teltet, ellers mister man det, der ligger på ladet [gæt]. | ca. 10 sek |
| **Morgentavle** | En tavle i baglokalet viser nattens resultat (afsnit 7). | Til værten trykker "Ny dag" |
| **Dag** | Uden for milepæl 3. Indtil cyklussen er merget, starter en udviklerknap "Start nat" natten direkte. Showet og natten kobles i milepæl 4. | Styres af cyklussen |

**Første nat:** Stefan har et startforråd af tørret tobak og 20 stykker rullepapir stående,
så spillerne kan rulle fra første minut, før de selv har dyrket og tørret noget [gæt].

## 4. Stationerne

Loopet fra handoveren er *dyrk → tør → bland → rul → sælg → udvid*. Milepæl 3 laver de fem
første i grå klodser. Udvid er milepæl 4 (telefonshoppen).

Alle varer er **fysiske ting**, man bærer i hænderne eller i en kasse: friend-slop-stil, så
man kan tabe dem, kaste dem til hinanden og falde med dem. En spiller kan bære én ting eller én
kasse ad gangen [gæt]. En kasse rummer 6 ting af samme slags [gæt].

| Ting | Ser ud som (grå klods) |
|---|---|
| Frø | Lille brun pose |
| Blade | Grønt bundt |
| Tørret tobak | Brunt bundt |
| Blanding | Skål med farvet top, efter tilsætningen |
| Rullepapir | Hvid blok |
| Cigaret | Hvid pind, farvet spids efter blandingen |
| Pakke | Lille kasse med 10 cigaretter og en farvet stribe |

### 4.1 Dyrk (plantekasser på ladet)

Handoveren siger tobaksplanter i kasser på ladet. 4 plantekasser står på lastbilens lad [gæt].

- Sæt frø i en tom kasse (E), vand den én gang med en kande.
- Planten vokser synligt i **6 minutter** [gæt], så den kan nås samme nat. Uvandet vokser den
  halvt så hurtigt.
- Høst (E) giver 3 bundter blade.
- **Fail:** kører man med lastbilen, mens planterne står der, vælter de ved hårde sving og må
  plantes igen [gæt]. Det giver et valg mellem at køre ud og at lade planterne gro.

**Bygget i grå kasser (#37, GD-1–GD-6):** plantekasserne og tørrestativet står i baglokalet, ikke på ladet, og frøene kommer fra en gratis frøbakke. Se `docs/decision-tree.md`.

Korte timere er et kompromis for milepæl 3 (M3-3). Senere kan dyrkning gå over flere døgn.

### 4.2 Tør (tørrestativet)

- Hæng et bundt blade på et af 6 kroge (E).
- Det tørrer på **3 minutter** [gæt] og skifter farve fra grøn til brun.
- Lader man det hænge mere end 3 minutter ekstra, bliver det **sprødt**: det kan stadig bruges,
  men giver lavere kvalitet [gæt].

### 4.3 Bland (blandebordet, #31)

- Læg tørret tobak i skålen og tilsæt **én** tilsætning med en lille ske (klik pr. skefuld).
- Mængden afgør kvaliteten: hver tilsætning har et sødt punkt i antal skefulde [gæt, i data].
  En skærm-fri hjælp: røgen fra skålen skifter farve, når man rammer rigtigt.
- Uden tilsætning bliver det **ren tobak**, som altid virker, men er billigst.
- Tilsætningerne og deres effekter står i afsnit 5.

### 4.4 Rul og pak (rullebordet, #30)

Kernen i første nat. Rulning er et kort minispil i first person, når en spiller står ved bordet.

1. Læg et rullepapir (venstre klik).
2. Drys blanding på (hold venstre klik; for lidt er tyndt, for meget kan ikke lukkes).
3. Rul (træk musen op og ned i et roligt tempo; for hurtigt river papiret).
4. Slik og luk (E).

Resultatet er en cigaret med en **kvalitet fra 0 til 100**, der regnes ud af mængde, rulletempo
og blandingens kvalitet [gæt].

- Under 30: cigaretten **falder fra hinanden** i hånden, en lille tobakssky, og den er væk.
  Første gang griner man. Det er søjle 1.
- 30 til 69: almindelig.
- 70 og op: **topkvalitet**, en lille glimt-effekt.

**Pak:** 10 cigaretter i pakkeholderen giver en pakke (E). Pakkens kvalitet er
gennemsnittet [gæt]. Det er kun pakker, der kan sælges.

## 5. Ryg din blanding (grå udgave af #40)

Cigaretterne er noget, man selv ryger dag og nat (K2), og blandingerne påvirker spilleren
(handoveren). I milepæl 3 kan en spiller tage en af sine egne cigaretter op og ryge den.
Røgringen og selve rygningen er bygget i milepæl 2 (`CigarettePack`). Milepæl 3 tilføjer kun,
at cigaretten bærer en blanding og en kvalitet, og at det at ryge den giver en effekt.

| Tilsætning | Røg | Effekt på spilleren [gæt] | Længde [gæt] |
|---|---|---|---|
| Ingen (ren tobak) | Grå | Ingen. Billigst at sælge. | – |
| Kirsebær | Lyserød | **Ro:** kameraet svajer mindre, man bærer stabilt og taber ikke ting, når man løber. | 60 sek |
| Chili | Rød | **Fart:** løber 30 % hurtigere, men hoster hvert 8. sekund (stopper et kort øjeblik). | 45 sek |
| Troldmandsstøv (arbejdsnavn) | Glitrende lilla | **Højt hop:** hopper 3 gange så højt (Q33). Lander man hårdt, taber man det, man bærer. | 30 sek |

**Kvalitet betyder noget (K6, K13):**

- **Topkvalitet (70+):** effekten varer 50 % længere.
- **Dårlig kvalitet (30–49):** effekten kommer, men man hoster og ser sløret i 5 sek først.
- **Bad batch:** en blanding med alt for meget tilsætning giver en **dårlig tur** i stedet for
  effekten: kameraet svajer, man vakler og taber ting i 20 sek. Komisk, ikke farligt.

De andre troldmandsstøv-effekter fra Q33 (smeltende ansigt, bliv til bjørn, paranoia) venter til
#41 i milepæl 5. Effekterne i milepæl 3 er valgt, fordi de også kan bruges i natten: ro til at
bære, fart til at nå ud og hjem, højt hop til at slippe væk fra bjørnen.

Effekter er rene klient-effekter på ens egen spiller (bevægelse, kamera, lyd) og vises for de
andre som farvet røg og en lille ikon-sky over hovedet [gæt].

## 6. Crewet på stationerne (grå udgave af #33)

Crewet bemander stationerne om natten. Rigtig artist på rigtig plads (Q38). Hver artist har
egenskaber: bjørnen er hurtig men sjusket, den skæggede dame langsom men perfekt (handoveren).

### Crewet i milepæl 3 [gæt]

Milepæl 3 bruger tre grå kapsler. Hvilke artister der er med i demoen, afgøres i milepæl 5 (#59).

| Artist | Fart | Præcision | Kan bære | Særligt |
|---|---|---|---|---|
| **Stefan Lazar** | Langsom | Perfekt | Ja | Ruller altid topkvalitet. Brokker sig på rumænsk-agtigt, hvis hun skal bære. |
| **Musen** (#58) | Hurtig | Sjusket | Kun én ting ad gangen, ingen kasser | Billig og ikke særlig god (Q34). God til at vande og høste. |
| **Den blinde mand** | Middel | God ved bordene | **Nej** | Mærker tobakken med fingrene: god til blanding og rulning. Sættes han til at bære, går han ind i ting og taber dem (Q38). |

Egenskaberne ligger i data (`CrewDefinition`), så bjørnen, tigeren, dværgen og de andre kan
tilføjes senere uden ny kode.

### Sådan sætter man crew på en station

1. Gå hen til en artist og tryk E. Artisten følger efter dig ("Kom med").
2. Gå hen til en station og tryk E igen. Artisten stiller sig der og begynder at arbejde.
3. Tryk E på en artist ved en station for at tage dem af.

En artist ved en station tager selv input fra stationens **indbakke** og lægger resultatet i
**udbakken**. Spillerne flytter varer mellem stationerne, med mindre en artist er sat på
**bærejobbet** (en station ved døren, der flytter udbakker videre til næste station).

| Station | Hvad crew gør der |
|---|---|
| Plantekasser | Vander og høster |
| Tørrestativ | Hænger blade op og tager dem ned til tiden (ingen sprøde blade) |
| Blandebord | Blander efter den sidste opskrift, en spiller lavede ved bordet [gæt] |
| Rullebord | Ruller og pakker. Kvalitet efter præcision. |
| Bærejob | Flytter udbakker fra station til station |

**Sjovt at fejle:** den blinde mand på bærejobbet går ind i teltstangen, og musen ved
rullebordet laver en pakke, hvor halvdelen falder fra hinanden. Det skal kunne ses, så
spillerne lærer det af at se på, ikke af en tabel.

Crew kører kun på serveren og er ikke styret af spillerne direkte. Der er ingen træthed i
milepæl 3. Træthed og "søvn mod penge" er #34 i milepæl 5. Koden skal bare have en
`Fatigue`-værdi klar, som altid er 0 indtil da [gæt].

## 7. Salg og politibjørnen

### Lastbilen (#78)

- Lastbilen fra `Greybox.unity` kan køres. Én fører, op til 3 på ladet [gæt].
- Simpel bil-fysik: speeder, bremse, styr. Grå klodser, ingen skader.
- Pakker lægges i en **gemt kasse** på ladet (6 pakker i milepæl 3 [gæt]). Kapacitet og niveauer
  er #77 og #76 senere.

### Drop-off points (#32, #49)

En lille afgrænset by af grå klodser rundt om teltpladsen med 3 drop-off points [gæt]. Ved hvert
står en kunde-NPC (kapsel med hat), der vil have noget bestemt.

| Drop-off | Kunde [gæt] | Vil have | Betaler |
|---|---|---|---|
| Bag bageriet | Den nervøse bager | 1–2 pakker, hvad som helst | Lavt |
| Ved kirken | Den gamle dame med kirsebær-tand | Kirsebær, gerne topkvalitet | Højt for kirsebær |
| Under broen | Havnearbejderen | Chili, mange pakker | Middel, men tager op til 3 |

- Man kører hen, stiger ud, tager en pakke fra den gemte kasse og rækker den til kunden (E).
- **Pris** = grundpris × kvalitet × "rigtig blanding"-bonus [gæt]. Forkert blanding sælges til
  halv pris, og kunden siger noget surt.
- En kunde køber højst sin efterspørgsel pr. nat. Så må man køre videre.
- Salget giver **sorte penge** i den fælles pung.

### Politibjørnen på cykel (grå udgave af #52)

Går man rundt med ulovlige ting, kan politiet komme, fx en bjørn på en lille cykel med
politihat (handoveren, K14). Natlige raids på fabrikken er skåret (K14), så bjørnen kommer
aldrig ind i teltet.

- Bjørnen cykler en fast rute gennem byens gader om natten [gæt].
- Den reagerer kun på en spiller **til fods uden for teltpladsen med en ulovlig ting i hænderne**.
  Pakker i den gemte kasse på lastbilen kan den ikke se. Det gør det farligt lige ved
  drop-off'et, når man går de sidste meter.
- Ser den dig: fløjte, udråbstegn, og den cykler efter dig i 15 sek [gæt]. Smid tingen, løb
  væk, hop over et hegn (troldmandsstøv hjælper) eller kom ind i lastbilen.
- **Fanget:** du mister det, du bærer, og 20 % af de sorte penge i pungen [gæt]. Du bliver sat
  i en grå celle ved politistationen resten af natten og kan se de andre fra et vindue.
  Det er en simpel pladsholder for fængselsnatten (K14, Q32).
- Den fulde fængselsnat, tab af inventory, intet show næste dag og kaution fra vennerne
  (Q39) bygges i #53 og #54 i milepæl 5.

### Den fælles pung (#82)

- Én pung for hele holdet med to tal: **sorte penge** og **rene penge** (lei).
- Natsalget giver sorte penge. Billetsalget fra milepæl 2's resultattavle giver rene penge,
  hvis milepæl 2 er færdig, ellers bare 0 [gæt].
- I milepæl 3 kan sorte penge kun bruges ét sted: en **leverandørkasse** i baglokalet, hvor man
  køber frø, rullepapir og tilsætninger [gæt, M3-6]. Så betyder pengene noget fra første nat.
- Hvidvask (sort til ren) er milepæl 4 (#35).

### Morgentavlen

- Pakker lavet, pakker solgt, og hvor mange cigaretter der faldt fra hinanden
- Sorte penge tjent i nat, og pungen nu (sort og ren)
- **Nattens bedste blanding** (højest solgte pakke) og **nattens fail** (fx "Den blinde mand
  tabte 4 kasser", "Spiller 2 blev taget af bjørnen")
- Hvilken artist stod hvor, og hvor meget hver lavede

## 8. Teknik

Bygger på koden fra milepæl 1 (`SessionService`, `FirstPersonPlayer`, `OwnerNetworkTransform`,
`Greybox.unity`) og genbruger `CigarettePack` fra milepæl 2. Alt nyt ligger i
`Assets/Scripts/Runtime/Night/` i den eksisterende assembly `CircusGame.Runtime`. Forslaget er
[gæt] og må gerne ændres, når koden skrives.

### Hvem bestemmer hvad

- **Dag/nat-cyklussen** (den anden devs system) ejer uret og skiftet mellem dag og nat.
- **Serveren** ejer nattens faser, alle varer, stationerne, crewet, kunderne, politibjørnen og pungen.
- **Spilleren** ejer sin egen bevægelse og sine effekter fra rygning (som i milepæl 1). Rulle-
  minispillet køres lokalt, og kun resultatet (kvalitet) sendes til serveren med en `ServerRpc`,
  som tjekker groft, at det er muligt (står ved bordet, har papir og blanding).
- **Varer** er `NetworkObject`s. Ejerskabet flyttes til den, der bærer dem, så de føles uden
  forsinkelse, og tilbage til serveren, når de lægges fra.
- **Lastbilen** ejes af føreren, mens der køres (samme mønster som stigen i milepæl 2).

### Nye dele

| Del | Type | Ansvar |
|---|---|---|
| `NightDirector` | NetworkBehaviour | Nattens faser fra afsnit 3. Lytter på cyklussens start og slut, starter og rydder op i natten |
| `NightPhase` | enum | Dusk, Tour, Shift, Dawn, Summary, Day |
| `NightTuning` | ScriptableObject | Alle tal fra afsnit 4 til 7 |
| `ItemDefinition` / `CarryItem` | ScriptableObject / NetworkBehaviour | Varetyper og den fysiske ting med type, kvalitet og blanding |
| `ItemCrate` | NetworkBehaviour | Kasse med op til 6 ting af samme slags |
| `Station` | NetworkBehaviour (base) | Indbakke, udbakke, hvem der arbejder, fremskridt |
| `PlanterBox`, `DryingRack`, `BlendingTable`, `RollingTable`, `CarryJob` | Station | De fem stationer |
| `RollingMinigame` | MonoBehaviour | Rullespillet hos klienten |
| `AdditiveDefinition` | ScriptableObject | Tilsætning: farve, sødt punkt, effekt, pris |
| `BlendCalculator` | ren C# | Kvalitet ud fra mængde og tilsætning, bad batch |
| `RollQuality` | ren C# | Cigarettens kvalitet ud fra drys, tempo og blanding |
| `SmokeEffect` / `SmokeEffectController` | ScriptableObject / MonoBehaviour på spilleren | Effekterne fra afsnit 5, varighed efter kvalitet |
| `CrewDefinition` | ScriptableObject | Fart, præcision, kan bære, særlige regler |
| `CrewMember` | NetworkBehaviour | Følg, arbejd ved station, fail-animationer. `Fatigue` = 0 indtil M5 |
| `CrewWorkModel` | ren C# | Tid og kvalitet pr. job ud fra artist og station |
| `TruckController` | NetworkBehaviour | Kørsel, sæder, gemt kasse |
| `DropOffPoint` / `CustomerDefinition` | NetworkBehaviour / ScriptableObject | Kunde, efterspørgsel, betaling |
| `SalePricing` | ren C# | Pris ud fra kvalitet, blanding og efterspørgsel |
| `PoliceBear` | NetworkBehaviour | Rute, syn, jagt og anholdelse (NavMesh på serveren) |
| `HoldingCell` | MonoBehaviour | Cellen resten af natten |
| `SharedWallet` / `WalletModel` | NetworkBehaviour / ren C# | Sorte og rene penge, tab ved anholdelse |
| `SupplierCrate` | NetworkBehaviour | Køb af frø, papir og tilsætninger |
| `Bunk` | NetworkBehaviour | Læg dig og sov. Alle i seng skipper natten |
| `NightSummaryBoard` | MonoBehaviour | Morgentavlen |

### Scenen

Milepæl 2 udvider `Greybox.unity` sideløbende (M2-5), og to personer må ikke redigere samme scene
samtidig (AGENTS.md). Derfor bygges natten som **prefabs**, der placeres i `Greybox.unity` med
så få ændringer i selve scenen som muligt [gæt, M3-10]:

- `Assets/Prefabs/Night/BackRoom.prefab`: baglokalet med de fem stationer, leverandørkasse,
  køjesenge og morgentavle, bag starterteltet.
- `Assets/Prefabs/Night/Town.prefab`: de grå gader, 3 drop-off points, politistation med celle
  og bjørnens rute.
- Lastbilen fra milepæl 1 får `TruckController` og plantekasser på ladet.
- En scene-ændring til sidst: placér de to prefabs og bag NavMesh. Den laves, når milepæl 2's
  scene-arbejde er merget.

### Kobling til dag/nat-cyklussen

Cyklussen (#7) bygges af den anden dev. Milepæl 3 kobler sig på den udefra og antager kun
dette om den [gæt, afstemmes med den anden dev]:

- En hændelse, når **natten starter**, og en, når **natten slutter**, fyret på serveren
  (og gerne også hos klienterne til lys og lyd).
- En måde at spørge, om det er nat lige nu, og hvor lang tid der er tilbage (til morgentavlen og
  til Stefans replikker, fx "Solen står snart op!").
- En måde at bede om at **springe til morgen**, når alle sover (Q35).

`NightDirector` er den eneste klasse i milepæl 3, der kender cyklussen. Resten af natten lytter på
`NightDirector`. Indtil cyklussen er merget, kan `NightDirector` startes og stoppes med en
udviklerknap, så milepæl 3 kan bygges og testes uafhængigt. Hvis cyklussens rigtige navne og
hændelser er anderledes, er det kun `NightDirector`, der skal rettes.

### Parallelt med milepæl 2

- Milepæl 3 rører ikke `Assets/Scripts/Runtime/Show/`.
- Rygning bygger på milepæl 2's `CigarettePack`. Indtil den er merget, laves `SmokeEffectController`
  og testes med en midlertidig "ryg"-knap. Kun selve koblingen til `CigarettePack` venter.
- Nye input-handlinger tilføjes i `Assets/InputSystem_Actions.inputactions` i små PR'er, så
  konflikter med milepæl 2 bliver små: `Drive` (WASD i lastbilen), `ExitVehicle` (F) [gæt].
  `Interact` og `UseItem` fra milepæl 2 genbruges.

### Tests

- **EditMode:** `BlendCalculator` (sødt punkt, ren tobak, bad batch), `RollQuality` (grænserne
  30 og 70, at kvalitet holder sig mellem 0 og 100), `CrewWorkModel` (Stefan altid topkvalitet,
  den blinde mand taber ved bærejob, musen bærer ikke kasser), `SalePricing` (rigtig og forkert
  blanding, efterspørgsel), `WalletModel` (sort og ren for sig, 20 % tab ved anholdelse, aldrig
  under 0), nattens faser i en ren C#-model (start, slut, skip når alle sover) med en falsk cyklus.
- **Manuelt med 2 spillere:** tjeklisten i afsnit 10.

## 9. Rækkefølge

Byg det sjove først, så det kan testes tidligt:

1. **Bær og tab.** `CarryItem`, kasser, at bære, kaste og tabe ting i teltet fra milepæl 1.
2. **Rullebordet.** Rulleminispillet, `RollQuality` med tests og pakning. *Test:* er det sjovt
   at rulle sammen, og griner man, når en cigaret falder fra hinanden?
3. **Blandebord og tilsætninger.** `BlendCalculator` med tests.
4. **Ryg din blanding.** `SmokeEffectController` med de tre effekter og bad batch.
5. **Tør og dyrk.** Tørrestativ og plantekasser med korte timere, startforrådet.
6. **Crew.** `CrewMember`, de tre grå artister, følg og sæt på station, bærejobbet.
7. **Lastbil, by og salg.** `TruckController`, byen, drop-off points, `SalePricing` og pungen.
8. **Politibjørnen.** Rute, syn, jagt, celle.
9. **Koblingen og morgentavlen.** `NightDirector` på cyklussens hændelser, Stefans rundvisning,
   køjesenge og tavlen.
10. **Kan-opgaver**, hvis der er tid: flere replikker til Stefan og kunderne, en bjørne-fløjte,
    der kan høres i hele byen, og en "nattens fail"-replay på tavlen.

## 10. Færdig når

- [ ] Solo: en spiller kan gennemføre en hel nat fra skumring til morgentavle og sælge en pakke.
- [ ] Co-op med 2: spillerne kan dele sig op, fx én ruller og én kører ud.
- [ ] Alle fem stationer virker: dyrk, tør, bland, rul og pak.
- [ ] En cigaret kan falde fra hinanden, være almindelig eller være topkvalitet, og det kan ses.
- [ ] Man kan ryge sin egen blanding, og de tre effekter og bad batch kan mærkes.
- [ ] Stefan, musen og den blinde mand kan sættes på stationer, og det kan ses, når en står
      forkert (fx at den blinde mand taber ting på bærejobbet).
- [ ] Lastbilen kan køres til de 3 drop-off points, og kunderne betaler efter blanding og kvalitet.
- [ ] Politibjørnen kan se en spiller med varer til fods, jage og fange, og den fangede sidder i
      cellen resten af natten.
- [ ] Pungen viser sorte og rene penge, og de sorte kan bruges i leverandørkassen.
- [ ] Natten starter og slutter på dag/nat-cyklussens hændelser (eller udviklerknappen), alle i
      seng springer til morgen, og morgentavlen viser resultatet.
- [ ] Hvis en spiller forlader spillet midt i natten, går natten ikke i stå, og deres varer
      bliver liggende.
- [ ] EditMode-tests af `BlendCalculator`, `RollQuality`, `CrewWorkModel`, `SalePricing`,
      `WalletModel` og nattens faser er grønne i CI.
- [ ] Playtest med 2 spillere: en hel nat spillet, og I har grinet mindst én gang.

## 11. Åbne spørgsmål (M3-1 til M3-10)

Svar gerne bare med "ja" for at sige ja til anbefalingen. Indtil der er svar, bygges anbefalingen.

| # | Spørgsmål | Anbefaling |
|---|---|---|
| M3-1 | Crewet på stationer (#33, M4), rygning (#40, M4) og politibjørnen (#52, M5) ligger i senere milepæle. Skal en grå udgave af dem med i milepæl 3? | **Ja.** Uden dem er natten bare et rullespil. Flyt #33 og #40 til M3, og lav et nyt M3-issue "Politibjørnen, grå udgave", så #52 bliver i M5 for den fulde udgave. |
| M3-2 | Hvilket crew er med i den grå nat? | **Stefan, musen og den blinde mand.** Tre klart forskellige egenskaber er nok til, at valget betyder noget. Demo-crewet afgøres i milepæl 5 (#59). |
| M3-3 | Skal dyrk og tør kunne nås på én nat med korte timere (plante 6 min, tør 3 min)? | **Ja, i milepæl 3.** Så kan hele loopet testes på én nat. Lange timere over flere døgn kan prøves, når dag og nat er koblet i milepæl 4. |
| M3-4 | Tre tilsætninger: kirsebær (ro), chili (fart) og troldmandsstøv (højt hop)? | **Ja.** De tre effekter hjælper hver med noget i natten. Resten af Q33 kommer i #41. |
| M3-5 | Ser politibjørnen kun spillere til fods med varer uden for teltpladsen, og koster det at blive fanget det, man bærer, 20 % af de sorte penge og resten af natten i en celle? | **Ja.** Det giver spænding ved drop-off'et uden at kunne ødelægge hele natten. Den fulde straf (K14, Q32) kommer i milepæl 5. |
| M3-6 | Skal man købe frø, papir og tilsætninger for sorte penge i en leverandørkasse allerede i milepæl 3? | **Ja.** Så har pengene en mening fra første nat, og det er ikke telefonshoppen (#83, M4). |
| M3-7 | Er rulning et minispil for spillere, mens crew ruller automatisk? | **Ja.** Spilleren skal have noget i hænderne. Crew er dem, der laver mængden. |
| M3-8 | Kobler milepæl 3 sig bare på den anden devs dag/nat-cyklus med "nat starter", "nat slutter" og "spring til morgen", og bruger en udviklerknap, indtil den er merget? | **Ja.** Så kan de to ting bygges parallelt, og kun `NightDirector` skal rettes, hvis cyklussens navne bliver anderledes. At showet og natten påvirker hinanden, er milepæl 4. |
| M3-9 | Simpel bil-fysik i lastbilen med én fører og op til 3 på ladet? | **Ja.** Co-op-kørsel er sjovt, og det er det samme som senere i K3. Nedbrud og tankstation venter. |
| M3-10 | Bygges natten som prefabs, der placeres i `Greybox.unity`, i stedet for at redigere scenen direkte? | **Ja.** Milepæl 2 redigerer `Greybox.unity` samtidig. Prefabs undgår merge-konflikter i scenen. En særskilt scene venter til milepæl 5 som for showet (M2-5). |

Tal i milepæl 3 (sekunder, priser, procenter, antal) er gæt og tunes efter playtest.

## 12. Hvad milepæl 4 og 5 bygger videre på

- **Milepæl 4 (Koblingen):** de sorte penge vaskes gennem billetsalget (#35), og pengene køber
  tools i telefonshoppen (#83). En blanding røget i showet giver effekter på scenen (#42). Lastbilens
  kapacitet styrer natsalget (#77). Dagens show og natten kobles sammen via cyklussen.
- **Milepæl 5 (Braila-demoen):** træthed og søvn mod penge (#34), crew-niveauer (#60), den fulde
  fængselsnat og kaution (#53, #54), flere troldmandsstøv-effekter (#41), lommetyveri (#51),
  gælden til baronen (#5) og rigtig art til fabrikken (#101).
