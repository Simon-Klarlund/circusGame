# Milepæl 4: Koblingen

**Mål:** I grå klodser kan 1 til 4 spillere spille flere døgn i træk, hvor dagen og natten
fodrer hinanden. Natten giver sorte penge og blandinger. Dagens show vasker de sorte penge
gennem billetsalget og giver ry. De rene penge køber ting i telefonshoppen, som gør næste show
eller næste nat bedre. En blanding fra natten kan ryges på scenen og mærkes i nummeret. Et crew,
der har knoklet hele natten, er træt dagen efter.

"Showet er det, man ser. Fabrikken er det, man tjener" (K1). Milepæl 2 byggede showet, milepæl
3 byggede fabrikken. Milepæl 4 er limen imellem dem: hvidvask, køb og konsekvenser fra den ene
halvdel af døgnet til den anden.

**Status (1. dec. 2026):** bygget. Hvidvask og ry (#35), telefonshoppen (#83), blandinger på scenen
(#40, #42), træthed (#34), lastbilens kasse (#77), cellen (PB-6) og morgentavlen (MB-1–MB-4) er i
koden. Det, der mangler, er playtesten med 2 spillere over tre døgn (afsnit 12). Afsnittene herunder
er den oprindelige spec.

**Kilder:** scope-siden (https://claude.ai/artifact/4Xd5sUjBHve4KQ4DbPEar7), beslutningstræet
(`docs/decision-tree.md`), `docs/milestone-2.md`, `docs/milestone-3.md`, `CLAUDE.md`, dag/nat-
cyklussen (#7, merget i #127), den fælles pung (#82, PR #124) og issues i milestone *M4
Koblingen*: #33 Crewet bemander stationerne, #35 Hvidvask, #40 Rygning i first person, #42 Bad
batch og topkvalitet på scenen, #77 Lastbilens kapacitet og #83 Telefonshop. Spec'en låner også
en grå udgave af to issues fra senere milepæle: #34 Træthed (M5) og #104 Ry i hver by (M6). Om
de skal med, er spørgsmål M4-6 og M4-7.

### Sådan læses dokumentet

- Det, der er **besluttet**, har en kilde i parentes, fx (K1) eller (M2-3).
- Alt mærket **[gæt]** er Claudes forslag. Det er ikke besluttet og må gerne rettes.
  Tal (lei, minutter, procenter, point) er altid gæt og ligger i data, så de kan tunes uden kode.
- De åbne spørgsmål M4-1 til M4-11 står i afsnit 11, hver med en anbefaling. Indtil de er
  besvaret, bygges anbefalingen.

## 1. Det, vi skal kunne mærke

1. **Natten betyder noget for dagen, og omvendt.** Et godt show giver plads til at vaske flere
   penge. En god nat giver penge og bedre blandinger til showet. Det skal kunne mærkes uden at
   læse en tabel.
2. **Valg med en pris.** Sælger vi den gode kirsebærpakke i nat, eller gemmer vi den til
   showet? Sover vi tidligt, så crewet er udhvilet, eller knokler vi videre for pengene?
3. **Sjovt at fejle, også på tværs.** En bad batch fra i nat, der vælter stigen i dag. Stefan,
   der gaber midt i sit nummer, fordi I lod hende rulle til solopgang.
4. **Penge, man kan se.** Pungen vokser, og det, man køber, står i prep room eller på ladet
   næste gang.

**Testen for milepælen:** to spillere spiller dag, nat, dag, nat, dag i træk. På anden dag
gør de noget andet end på første dag på grund af det, der skete om natten (de køber noget,
ryger en bestemt blanding på scenen eller lader et træt crewmedlem hvile).

## 2. Hvad er med, og hvad er ikke

| Med i milepæl 4 | Ikke med (kommer senere) |
|---|---|
| Døgnet hænger sammen: show om dagen, nat om natten, i flere døgn i træk (afsnit 3) | Gælden og afdraget til baronen (#5, M5) |
| Hvidvask: sorte penge vaskes gennem billetsalget efter showet (#35) | Mistanke, skattevæsen og revision (M4-10: ikke i M4) |
| Telefonshoppen med 6 ting for rene penge (#83) | Flere tools end stigen (#22, #109: åben beslutning) |
| Blandinger fra natten som udstyr i prep room og effekter på scenen (#40, #42) | Nye troldmandsstøv-effekter (#41, M5) og produktstigen (#45, M6) |
| Lastbilens gemte kasse har en kapacitet, der kan udvides én gang (#77) | Lastbil-niveauer (#76, M5) og styling og lager (#79, M6) |
| Grå træthed for crewet efter nattevagter (grå udgave af #34) | Crew-niveauer (#60, M5) og løn i cigaretter (#36, M6) |
| Grå ry for Braila, 1 til 5 stjerner (grå udgave af #104) | Ry i flere byer (#104, M6) |
| Fanget af bjørnen: man kan ikke optræde næste dag [gæt, M4-9] | Den fulde fængselsnat og kaution (#53, #54, M5) |
| Dagtavle og morgentavle viser, hvad det ene døgn gav det næste | Rigtig art, egen show-scene og rigtig by (M5) |
| EditMode-tests af hvidvask, ry, træthed, scene-effekter og shop | Customization og evne-inventory (#70, #71, M5) |

## 3. Døgnet

Dag/nat-cyklussen (#7) er merget (#127): 20 min dag og 20 min nat (Q35), og natten springes
over, når alle tilsluttede spillere sover. Milepæl 4 ændrer ikke i cyklussen. Den lytter kun på
`DayNightCycle.Current.PhaseChanged` og bruger `DayNightState.DayNumber` og
`SecondsLeftInPhase` (afsnit 10).

```
Morgen  →  Dagen (fri tid, telefonshop)  →  Showet  →  Dagtavle og hvidvask  →  Skumring  →  Natten  →  Morgentavle  →  Morgen ...
```

| Fase | Hvad sker der | Længde [gæt] |
|---|---|---|
| **Morgen** | Cyklussen melder "dag". Morgentavlen fra milepæl 3 viser nattens resultat og nu også crewets træthed og hvad der er klar til showet. | Indtil nogen går væk fra tavlen |
| **Dagen** | Fri tid i teltet og byen. Man kan købe i telefonshoppen, lægge pakker på showhylden i prep room og flytte crew til hvile. | Resten af dagen |
| **Showet** | Milepæl 2's show. Værten trykker "Start show". Kun **ét show pr. dag** [gæt, M4-8]. Knappen låses, når showet er spillet, og i de sidste 3 minutter af dagen, så showet kan nå at slutte, før natten starter [gæt]. | ca. 5 min |
| **Dagtavle og hvidvask** | Resultattavlen fra milepæl 2 viser nu rigtige billetpenge, ry og hvidvask-loftet. Holdet vælger, hvor mange sorte penge der skal vaskes (afsnit 4). | Til værten trykker "Færdig" |
| **Skumring og natten** | Milepæl 3's nat. Pakker fra natten kan sælges eller gemmes til showet. Crew ved stationer bliver trætte (afsnit 8). | 20 min, eller kortere hvis alle sover |
| **Morgentavle** | Nattens sorte penge og erfaring, trætte crewmedlemmer, løn, hvem der sidder i cellen, kravene for at forlade Braila og ét næste skridt (MB-1–MB-4, `MorningBoard`). | Til man lukker den med N, eller 45 sek |

**Ingen show i dag:** Hvis dagen slutter uden et show, er der intet billetsalg og ingen
hvidvask den dag, og ryet falder lidt (afsnit 5). Man taber ikke spillet. Det er bare en
dårlig dag.

**Første døgn:** spillet starter om morgenen på dag 1 med 0 lei (#82) og Stefans standardpakke
cigaretter i prep room (ren tobak, kvalitet 50, som i milepæl 2) [gæt]. Første show giver de
første rene penge, og første nat giver de første sorte.

## 4. Hvidvask gennem billetsalget (#35)

"Større shows giver flere rene penge" (K1, #35). Pungen har sorte og rene penge for sig (#82).

### Billetsalg

Hvert show sælger billetter. Det giver **rene penge**, som går direkte i pungen.

- **Tilskuere** = antal pladser × fyldningsgrad. Starterteltet har 24 pladser [gæt].
  Fyldningsgraden kommer af ryet: 40 % ved 1 stjerne, op til 100 % ved 5 stjerner [gæt].
- **Billetsalg** = tilskuere × billetpris. Billetprisen er 10 lei [gæt].
- Publikum betaler ved indgangen, så billetsalget kommer også, når showet går dårligt. Det er
  ryet, der falder (afsnit 5).

Eksempel [gæt]: ry 2 giver 55 % af 24 pladser = 13 tilskuere = 130 lei rene penge.

### Hvidvask-loftet

Efter showet kan holdet "sælge" falske billetter for sorte penge og bogføre dem som rigtige.
Sorte penge bliver så til rene, lei for lei (som i `SharedWallet.Launder` fra PR #124) [gæt].

- **Loftet** = billetsalget × 2 ved et succesfuldt show (slutscore mindst 67, M2-3), og
  billetsalget × 1 ved et mislykket show [gæt]. Et fuldt telt kan skjule mange falske billetter.
  Et tomt telt kan ikke.
- Holdet vælger beløbet på dagtavlen med en skyder i trin af 10 lei, fra 0 til loftet eller
  alle de sorte penge, hvis der er færre [gæt, M4-1]. Alle kan se skyderen, værten trykker
  "Vask".
- Ubrugt loft forsvinder. Man kan ikke spare det op til i morgen.
- Ingen gebyr i milepæl 4 [gæt]. Et gebyr eller en mistanke-måler er spørgsmål M4-10.

Grunden til at man ikke bare vasker alt: de sorte penge skal også bruges til leverandørkassen
om natten (M3-6), og telefonshoppen tager kun rene (afsnit 6). Så hvidvask er et valg mellem
nattens indkøb og dagens.

### Hvilken pung betaler hvad [gæt, M4-2]

| Køb | Betales med |
|---|---|
| Leverandørkassen i baglokalet (frø, papir, tilsætninger) | Sorte penge (M3-6) |
| Telefonshoppen (tools, opgraderinger, kaffe) | Rene penge |
| Bøde, når bjørnen fanger dig | Sorte penge (M3-5) |

## 5. Ry i Braila (grå udgave af #104)

Publikumsstjernerne fra milepæl 2 (1 til 5) bliver til ry i byen (milepæl 2, afsnit 6). Det
fulde ry pr. by er #104 i milepæl 6. Milepæl 4 laver én grå udgave for Braila [gæt, M4-6].

- **Ry** er et tal fra 1,0 til 5,0 og vises som stjerner. Det starter på 1,0 (ingen kender
  freakshowet endnu).
- Efter hvert show: ry = gennemsnittet af stjernerne fra de sidste 3 shows [gæt]. Så kan et
  dårligt show trække ned, men ikke ødelægge alt.
- En dag uden show trækker ryet 0,5 ned, dog ikke under 1,0 [gæt].
- **Hvad ryet gør:**
  - Flere tilskuere og dermed mere billetsalg og et højere hvidvask-loft (afsnit 4).
  - Publikum starter med lidt mere hype: 30 + 2 pr. stjerne over 1 [gæt]. Et kendt freakshow
    får en varmere modtagelse.
- Plakater fra telefonshoppen giver +1 stjerne til næste show (afsnit 6).

Ryet påvirker ikke natten i milepæl 4 [gæt]. At kunderne betaler mere for varer fra et kendt
cirkus, er en idé til senere.

## 6. Telefonshoppen (#83)

"Penge fra natten køber noget, der gør næste show bedre" (#83). Hver spiller har en telefon i
first person (Tab, eller Select på controller [gæt]). Telefonens skærm er 2D i plakatstil (AD1),
i milepæl 4 en simpel pladsholder.

- Alle spillere kan købe for den fælles pung. Serveren tjekker, at der er nok rene penge.
- Shoppen er åben både dag og nat [gæt].
- Tingene leveres med det samme: tools står på stativet i prep room, opgraderinger virker med det
  samme, og forbrugsting ligger i en kasse ved teltet [gæt].

### Varerne i milepæl 4 [gæt, M4-3]

Hvilke tools der findes ud over stigen, er en åben beslutning (#109). Derfor er der ingen nye
tools i listen, kun bedre udgaver af stigen og ting, der kobler dag og nat.

| Vare | Pris [gæt] | Hvad den gør | Kobler |
|---|---|---|---|
| **Stabil stige** | 150 lei | Stigen svajer 40 % mindre. Lettere at holde (beat 2). | Nat → show |
| **Høj stige** | 200 lei | 2 trin mere. Springet (beat 6) giver mere, men den svajer mere. Kan vælges i stedet for den stabile i prep room. | Nat → show |
| **Plakater i byen** | 60 lei, engangs | +1 stjerne ry til næste show. | Nat → show |
| **Ekstra bænk** | 250 lei | +6 pladser i teltet. Flere tilskuere, mere billetsalg, højere hvidvask-loft. Kan købes 2 gange. | Show → hvidvask |
| **Større gemt kasse** | 300 lei | Lastbilens gemte kasse går fra 6 til 10 pakker (#77). | Show → nat |
| **Kaffe til crewet** | 40 lei, engangs | −30 træthed for hele crewet (afsnit 8). | Show → nat og nat → show |

Køb gemmes for holdet, så længe spillet kører. Gemning mellem spil er ikke med i milepæl 4
[gæt].

## 7. Blandinger på scenen (#40, #42)

"En blanding røget i showet giver effekter på scenen" (milepæl 3, afsnit 12). "Bad batch gør dig
smadret og koster hype, topkvalitet gør publikum glade" (K6).

### Fra natten til prep room

- I prep room står en **showhylde** [gæt, M4-4]. En pakke, der lægges på hylden (en fysisk
  pakke fra natten, milepæl 3 afsnit 4), kan vælges som tool i prep room.
- Hver pakke har en blanding og en kvalitet. Den optrædende tager én pakke med på scenen. Uden en
  pakke fra natten ligger Stefans standardpakke der (ren tobak, kvalitet 50).
- En pakke på showhylden kan ikke sælges, før den tages ned igen. Det er valget: penge i nat
  eller et bedre show i morgen.
- En pakke rækker til ét show [gæt].

### Hvornår man ryger

Effekterne fra milepæl 3 varer 30 til 60 sek, og røgringen er først i beat 5, hvor kun springet
og bukket er tilbage. Derfor [gæt, M4-5]:

- Man kan **ryge op i prep room**, inden døren åbner. Så virker effekten hele nummeret (en
  "sceneudgave" af effekten, se tabellen herunder).
- Røgringen i beat 5 bruger samme pakke. Dens farve og kvalitet afgør publikums reaktion.
- Ryger man ikke i prep room, giver pakken kun noget i beat 5.

### Effekterne på scenen [gæt, M4-5]

Effekterne er sceneudgaver af nattens effekter (milepæl 3, afsnit 5), så samme blanding føles
genkendelig dag og nat.

| Blanding | Nattens effekt | På scenen | Røgring i beat 5 |
|---|---|---|---|
| Ren tobak | Ingen | Ingen. Som i milepæl 2. | Grå ring, som i milepæl 2 |
| Kirsebær | Ro | Stigen svajer 30 % mindre, når du holder den, og du vakler mindre øverst. | Lyserød ring: publikum siger "aaah", +3 hype ekstra |
| Chili | Fart | Du klatrer og drejer hurtigere, så flips er lettere. Men du hoster hvert 8. sek, og et host oven på stigen kan få den til at svaje. | Rød ring, men 30 % risiko for at hoste midt i den |
| Troldmandsstøv (arbejdsnavn) | Højt hop | Springet fra stigen er 3 gange så højt: "Uuuh!" og dobbelt point for springet. Men landingen er hårdere, så det er sværere at lande stående. | Glitrende lilla ring, +5 hype ekstra |

**Kvalitet (K6):**

- **Topkvalitet (70+):** røgringen i salen giver +10 hype i stedet for +5 (milepæl 2, afsnit 6),
  og publikum hører det (et samlet "ooh").
- **Dårlig kvalitet (30–49):** man hoster og ser sløret i 5 sek, når man ryger. Sker det på
  scenen, er det et fail-øjeblik efter milepæl 2's regler.
- **Bad batch:** du bliver smadret (K6). En dårlig tur hele nummeret: kameraet svajer, du vakler
  på stigen, og publikum mister 10 hype med det samme. Første gang du vælter, griner publikum
  stadig (milepæl 2's regel for første store fail). Det er dagens pris for en sjusket nat.

Effekterne er klient-effekter på ens egen spiller (bevægelse, kamera, lyd) som i milepæl 3.
Serveren kender pakkens blanding og kvalitet og regner hype-ændringerne ud.

**Bygget (#40, #42):** showhylden (`ShowShelf`, `ShowShelfNetwork`), `StageBlendEffects` og
`StageBlendTuning` i `Assets/Scripts/Logic/Show/` og krogene i showet
(`ShowDirector.StageBlends.cs`). Valgene undervejs står i beslutningstræet som SC-1 til SC-5:
effekten varer fra første røgring resten af showet, en bad batch tager blandingens gode effekt,
og dårlig kvalitet er 16–49 med 50 % risiko for at hoste i røgringen.

## 8. Træthed (grå udgave af #34)

"Nattevagter gør crewet træt. Man kan sove og skippe natten" (Q35). Milepæl 3 har allerede en
`Fatigue`-værdi, der altid er 0 (milepæl 3, afsnit 6). Milepæl 4 tænder den [gæt, M4-7].
Crew-niveauer og "søvn mod penge" i fuld udgave er stadig milepæl 5 (#34, #60).

- **Træthed** er 0 til 100 pr. crewmedlem. Spillerne bliver ikke trætte i milepæl 4 [gæt].
- **Om natten:** +4 pr. minut ved en station [gæt]. En hel nat på 20 min giver altså 80. Et
  crewmedlem, der ikke står ved en station, hviler i sin køje: −2 pr. minut.
- **Når alle sover**, springer cyklussen til morgen (#127), og crewet arbejder ikke mere den
  nat. At sove tidligt er altså en måde at passe på crewet på, men det koster produktion.
- **Om dagen:** −40 på en hel dag [gæt]. Stefan hviler ikke, mens hun optræder.
- **Kaffe** fra telefonshoppen: −30 med det samme.

| Træthed | Om natten | Om dagen (Stefan i showet) |
|---|---|---|
| 0–49, **frisk** | Arbejder normalt | Normalt |
| 50–79, **træt** | Arbejder 25 % langsommere, flere fejl (fx flere cigaretter, der falder fra hinanden) | Gaber i sine replikker. Signalerne kommer lidt sent, så vinduerne i beats er 20 % kortere. |
| 80–100, **udkørt** | Falder i søvn ved stationen og snorker. Arbejder ikke, før en spiller vækker hende eller ham (E). | Som træt, og publikum starter med 5 hype mindre, fordi hun ser elendig ud. |

Stefan gør stadig aldrig fejl selv (milepæl 2, afsnit 4). Trætheden gør nummeret sværere for
spilleren, ikke Stefan dårlig. Det er spilleren, der fejler, og det er sjovt.

## 9. Lastbilens kapacitet (#77) og bjørnen

### Kapacitet

"Første lastbil har ikke plads til meget" (Q28, #77). Den gemte kasse på ladet rummer 6 pakker
(milepæl 3, afsnit 7). Milepæl 4 gør tallet til en del af lastbilens data, så den kan udvides
med "Større gemt kasse" til 10 pakker [gæt, M4-11]. Lastbil-niveauer (niveau 2 for at forlade
Braila, Q36) er #76 i milepæl 5.

Pakker uden for den gemte kasse (fx på ladet eller i hænderne) kan bjørnen se. Så kapaciteten
afgør, hvor mange ture der skal køres, og hvor stor risiko man tager.

### Fanget af bjørnen [gæt, M4-9]

Milepæl 3 sætter den fangede i en celle resten af natten (M3-5). I milepæl 4 rækker
konsekvensen ind i næste dag:

- Den fangede kommer først ud ved middagstid: de første 10 min af dagen sidder man i cellen og
  kan ikke optræde i dagens show, kun se på eller dømme, hvis man når hjem [gæt].
- Solo: bliver man fanget, er der intet show næste dag (K14: "intet show"). Det koster
  billetsalg, hvidvask og ry.
- Kaution fra vennerne (Q39) og den fulde fængselsnat er #53 og #54 i milepæl 5.

## 10. Teknik

Bygger på milepæl 1, dag/nat-cyklussen (#127), den fælles pung (#82, PR #124), milepæl 2
(`Assets/Scripts/Runtime/Show/`) og milepæl 3 (`Assets/Scripts/Runtime/Night/`). Alt nyt ligger
i `Assets/Scripts/Runtime/Coupling/` (namespace `CircusGame.Coupling`) i den eksisterende
assembly `CircusGame.Runtime`. Forslaget er [gæt] og må gerne ændres, når koden skrives.

### Hvem bestemmer hvad

- **Dag/nat-cyklussen** ejer uret, dag-nummeret og spring til morgen. Milepæl 4 ændrer den ikke.
- **Serveren** ejer alt, der går på tværs af døgnet: ry, træthed, køb, showhylden, hvidvask og
  om dagens show er spillet. Ingen klient bestemmer over penge (CLAUDE.md).
- **Klienterne** viser telefonen, tavlerne og effekterne på deres egen spiller og sender ønsker
  (køb, vask, læg på hylde) til serveren, som tjekker dem.
- **Pungen** ændres kun gennem `SharedWalletNetwork.Current.Wallet` på serveren (PR #124). Hvis
  pungens API ender med andre navne, er det kun `LaunderingService` og `PhoneShop`, der skal rettes.

### Nye dele

**Status (#35):** `TicketSales`, `LaunderingModel`, `ReputationModel`, `RunState` og `CouplingTuning` ligger i
`Assets/Scripts/Logic/Coupling/` med tests. `CouplingTuning` er en almindelig klasse som `ShowTuning`, ikke et
ScriptableObject endnu, og loftets faktorer står i `BrailaEconomy` (#84). `RunDirector` (tilføjet af
`CouplingInstaller`) gør også `LaunderingService`s arbejde, fordi kun værten vasker. `DayBoard` står ved siden af
milepæl 2's resultattavle i stedet for at udvide den. Showets krog er `ShowDirector.ShowFinished` og
`ShowDirector.StartLockedReason`. Valgene undervejs er HV-1 til HV-6 i `docs/decision-tree.md`.

| Del | Type | Ansvar |
|---|---|---|
| `RunDirector` | MonoBehaviour på serveren + named messages (samme mønster som pungen og cyklussen) | Lytter på cyklussens `PhaseChanged`, showets "show slut" og nattens "nat slut". Låser "Start show" efter dagens show. Holder `RunState` og sender den til klienterne. |
| `RunState` | ren C# | Dag-nummer, om dagens show er spillet, ry, træthed pr. artist, køb, hvem der sidder i cellen |
| `CouplingTuning` | ScriptableObject | Alle tal fra afsnit 3 til 9 |
| `TicketSales` | ren C# | Tilskuere og billetsalg ud fra pladser og ry |
| `LaunderingModel` | ren C# | Loftet ud fra billetsalg og succes, hvor meget der må vaskes |
| `LaunderingService` | MonoBehaviour på serveren | Tager imod "Vask X lei" fra dagtavlen, kalder pungen |
| `ReputationModel` | ren C# | Ry ud fra de sidste 3 shows, fald uden show, plakat-bonus, starthype |
| `FatigueModel` | ren C# | Træthed pr. minut ved station og i køje, hvile om dagen, kaffe, grænserne 50 og 80 |
| `StageBlendEffects` | ren C# | Blanding og kvalitet → scenemodifikatorer (svaj, spring, hoste, hype-bonus, bad batch) |
| `StageEffectController` | MonoBehaviour på spilleren | Sceneudgaven af `SmokeEffectController` fra milepæl 3 |
| `ShowShelf` | NetworkBehaviour | Hylden i prep room: pakker fra natten bliver valgbare tools |
| `ShopItemDefinition` / `ShopCatalog` | ScriptableObject | Varerne fra afsnit 6: navn, pris, type (tool, opgradering, engangs) |
| `PhoneShop` | MonoBehaviour på serveren | Tjekker og gennemfører køb med rene penge |
| `PhoneView` | MonoBehaviour hos klienten | Telefonen i first person, IMGUI-pladsholder i milepæl 4 |
| `DayBoard` | MonoBehaviour | Dagtavlen: billetsalg, ry, loft og vaske-skyder (udvider milepæl 2's `ResultBoard`) |

### Små ændringer i milepæl 2- og 3-koden

Milepæl 4 skal kunne koble sig på showet og natten. Det kræver nogle få kroge, som laves, når
koden er merget, og som holdes så små som muligt [gæt]:

| Hvor | Krog |
|---|---|
| `ShowDirector` (M2) | En hændelse "show slut" med slutscore, stjerner og om det var succesfuldt. En måde at låse "Start show". |
| `HypeModel` / `ShowTuning` (M2) | Starthype kan sættes udefra (ry, træthed, bad batch). Ekstra hype-bonus pr. røgring efter blanding og kvalitet. |
| `Ladder` (M2) | En svaj-faktor og en højde, der kan sættes udefra (stabil og høj stige, kirsebær, chili). |
| `CigarettePack` (M2) | Bærer en blanding og en kvalitet. Standardpakken er ren tobak, kvalitet 50. |
| `ActDefinition` (M2) | En faktor for vinduernes længde (træt Stefan). |
| `NightDirector` (M3) | En hændelse "nat slut" med nattens resultat. |
| `CrewMember` / `CrewWorkModel` (M3) | `Fatigue` tæller op og nedsætter fart og præcision. |
| `TruckController` (M3) | Den gemte kasses kapacitet kommer fra data, ikke en konstant. |
| `HoldingCell` (M3) | Den fangede bliver i cellen til middag (M4-9). |

### Parallelt med milepæl 2 og 3

- Milepæl 4 starter med de rene C#-modeller og deres tests (`TicketSales`, `LaunderingModel`,
  `ReputationModel`, `FatigueModel`, `StageBlendEffects`, `RunState`). De kræver ikke showets eller
  nattens kode.
- `RunDirector` kan bygges mod cyklussen (merget) og pungen (PR #124) med udviklerknapper for
  "show slut" og "nat slut", indtil showet og natten er merget.
- Krogene i tabellen ovenfor laves én ad gangen i små PR'er, når den kode, de ændrer, er merget.
- Milepæl 4 rører ikke dag/nat-cyklussen (`Assets/Scripts/Runtime/DayNight/`).
- Nye input-handlinger i små PR'er: `Phone` (Tab / Select) [gæt].

### Tests

- **EditMode:** `TicketSales` (pladser × fyldning × pris, ekstra bænke), `LaunderingModel` (loft ×2
  og ×1, aldrig mere end de sorte penge, ubrugt loft forsvinder), `ReputationModel` (gennemsnit af
  3, fald uden show, aldrig under 1 eller over 5, plakat), `FatigueModel` (nat, køje, dag, kaffe,
  grænserne 50 og 80, aldrig under 0 eller over 100), `StageBlendEffects` (hver blanding, topkvalitet,
  dårlig kvalitet, bad batch), `RunState` (ét show pr. dag, nyt døgn nulstiller) og `PhoneShop`-
  reglerne i en ren C#-model (nok rene penge, sorte tæller ikke, engangsvarer).
- **Manuelt med 2 spillere:** tjeklisten i afsnit 12.

## 11. Spørgsmål M4-1 til M4-11 (besvaret)

**Peter svarede 30. nov. 2026:** ja til alle anbefalingerne, med disse tilføjelser:

- **M4-2:** Sorte penge er kontanter. De kan bruges til cash-only-køb, fx mindre ting som gadgets
  og tobak købt personligt hos lyssky typer (leverandøren). Alt andet kræver rene penge, så de skal
  hvidvaskes først.
- **M4-3:** De 6 varer er fine til start. Shoppen skal have mange flere ting senere.
- **M4-5:** Man kan også ryge på scenen, ikke kun i prep room.
- **M4-10:** Gebyr eller mistanke-måler skal komme på et tidspunkt, men ikke i milepæl 4.
- **M4-11:** 6 og 10 pakker er til start. Senere i spillet kan kassen rumme en del mere.

Tabellen herunder er de oprindelige spørgsmål og anbefalinger.

| # | Spørgsmål | Anbefaling |
|---|---|---|
| M4-1 | Hvidvask efter showet: loft = billetsalget × 2 ved et succesfuldt show og × 1 ved et mislykket, og holdet vælger beløbet med en skyder på dagtavlen? | **Ja.** Så giver et godt show direkte flere rene penge (#35), og holdet skal vælge mellem at vaske og at beholde sorte penge til leverandørkassen. |
| M4-2 | Sorte penge til leverandørkassen og bøder, rene penge til telefonshoppen? | **Ja.** Det er det, der gør hvidvask nødvendig. Uden reglen er sorte og rene penge det samme. Det svarer også på det åbne punkt fra pungen (#82). |
| M4-3 | Telefonshoppens første 6 varer: stabil stige, høj stige, plakater, ekstra bænk, større gemt kasse og kaffe til crewet? | **Ja.** Ingen nye tools, så #109 stadig er åben, men hver vare kobler dag og nat. |
| M4-4 | Pakker fra natten lægges på en showhylde i prep room og bliver valgbare tools, så man vælger mellem at sælge dem og at bruge dem på scenen? | **Ja.** Det er det enkleste "blandinger som udstyr", og det giver et rigtigt valg. |
| M4-5 | Man kan ryge op i prep room, så effekten varer hele nummeret, og hver blanding har en sceneudgave (kirsebær ro, chili fart med host, troldmandsstøv højt spring)? | **Ja.** Røgringen i beat 5 kommer for sent til, at en effekt kan nå at betyde noget. Samme blanding føles genkendelig dag og nat. |
| M4-6 | En grå udgave af ry for Braila (1 til 5 stjerner, gennemsnit af de sidste 3 shows) i milepæl 4, mens ry i flere byer (#104) bliver i milepæl 6? | **Ja.** Ry er det, der gør et godt show værd at gentage, og det styrer billetsalget og dermed hvidvasken. Lav et nyt M4-issue "Ry i Braila, grå udgave". |
| M4-7 | Tændes crewets træthed i milepæl 4 (grå udgave af #34), mens crew-niveauer bliver i milepæl 5? | **Ja.** "Trætte crew efter lange nattevagter" er en af de mest direkte koblinger mellem nat og dag. Flyt #34 til M4, eller lav et nyt M4-issue til den grå udgave. |
| M4-8 | Kun ét show pr. dag, og "Start show" låses i dagens sidste 3 minutter? | **Ja.** Så er showet dagens begivenhed, og man kan ikke farme billetsalg og hvidvask. |
| M4-9 | Fanget af bjørnen: man sidder i cellen til middag og kan ikke optræde i dagens show. Solo betyder det intet show. | **Ja.** Det er en billig udgave af "intet show" (K14), som gør risikoen om natten mærkbar om dagen. Kaution og den fulde fængselsnat kommer i milepæl 5. |
| M4-10 | Skal hvidvask have et gebyr eller en mistanke-måler, der gør bjørnen mere opmærksom? | **Nej, ikke i milepæl 4.** Loftet er nok til at gøre det interessant. Mistanke kan prøves, når gælden til baronen kommer i milepæl 5. |
| M4-11 | Lastbilens gemte kasse er 6 pakker og kan udvides én gang til 10 i telefonshoppen, mens lastbil-niveauer bliver i milepæl 5? | **Ja.** Det løser #77 uden at bygge niveau-systemet (#76) før tid. |

Tal i milepæl 4 (lei, minutter, procenter, hype) er gæt og tunes efter playtest.

## 12. Færdig når

- [ ] Man kan spille mindst tre døgn i træk (dag, nat, dag, nat, dag) uden at sidde fast.
- [x] Hvert show giver billetsalg i rene penge, og antallet af tilskuere følger ryet. (bygget i #35, ikke playtestet endnu)
- [x] Efter et show kan holdet vaske sorte penge op til loftet, og loftet er højere efter et
      succesfuldt show. (bygget i #35, ikke playtestet endnu)
- [x] Ryet stiger efter gode shows, falder efter dårlige og uden show, og publikum starter varmere
      med højt ry. (bygget i #35, ikke playtestet endnu)
- [x] Telefonshoppen kan købe de 6 varer for rene penge, sorte penge tæller ikke, og varerne virker. (bygget i #83, ikke playtestet endnu)
- [x] En pakke fra natten kan lægges på showhylden, vælges i prep room og ryges på scenen, og hver
      blanding, topkvalitet og bad batch kan mærkes i nummeret. (bygget i #40, #42, ikke playtestet endnu)
- [ ] Crewet bliver trætte af nattevagter, hviler om dagen og i køjen, og en træt Stefan kan ses
      og mærkes i showet.
- [x] Lastbilens gemte kasse rummer 6 pakker, og 10 efter købet. (bygget i #77)
- [x] En spiller, der blev fanget om natten, kan ikke optræde i næste dags show. (bygget, PB-5, PB-6)
- [x] Kun ét show pr. dag, og "Start show" er låst efter det. (bygget i #35, ikke playtestet endnu)
- [ ] Hvis en spiller forlader spillet, går døgnet ikke i stå, og pungen, ryet og købene er der stadig.
- [ ] EditMode-tests af `TicketSales`, `LaunderingModel`, `ReputationModel`, `FatigueModel`,
      `StageBlendEffects`, `RunState` og shop-reglerne er grønne i CI.
- [x] Morgentavlen viser, hvad natten gav dagen, og hvad holdet skal gøre for at forlade Braila (MB-1–MB-4).
- [ ] Playtest med 2 spillere: tre døgn spillet, og I har gjort noget andet på dag 2 end dag 1
      på grund af natten.

## 13. Rækkefølge

Byg det, der kan testes uden showet og natten, først:

1. **Modellerne.** `TicketSales`, `LaunderingModel`, `ReputationModel`, `FatigueModel`,
   `StageBlendEffects` og `RunState` med tests.
2. **`RunDirector` på cyklussen.** Dag-nummer, ét show pr. dag, udviklerknapper for "show slut"
   og "nat slut". Tal på en midlertidig HUD.
3. **Hvidvask og dagtavle** mod pungen (PR #124).
4. **Telefonshoppen** med de 6 varer, først opgraderinger uden synlig effekt.
5. **Koblingen til showet**, når milepæl 2 er merget: "show slut", starthype, stigens svaj og
   højde, showhylden og blandinger på scenen.
6. **Koblingen til natten**, når milepæl 3 er merget: "nat slut", træthed i crewet, lastbilens
   kapacitet og cellen til middag.
7. **Playtest med 2 spillere** over tre døgn og tuning af tallene i `CouplingTuning`.

## 14. Hvad milepæl 5 bygger videre på

- **Braila-demoen:** gælden til baronen og første afdrag (#5), lastbil-niveauer (#76) og
  crew-niveauer (#60), så man kan forlade Braila (Q36). Søvn mod penge i fuld udgave (#34),
  fængselsnatten og kaution (#53, #54), lommetyveri (#51), flere troldmandsstøv-effekter (#41) og
  rigtig art (#101). Ry, træthed og hvidvask fra milepæl 4 er dem, demoens økonomi tunes på.
