# Milepæl 2: første succesfulde show med Stefan Lazar

**Mål:** I grå klodser kan 1 til 4 spillere gå ind i hvert sit prep room, vælge tools, gå på
scenen og lave ét nummer sammen med den skæggede dame Stefan Lazar. Et publikum reagerer
undervejs, og bagefter får showet en score. Showet er "succesfuldt", når publikum er glade
nok til sidst.

Det er den første rigtige milepæl (K10). Den bygger oven på milepæl 1 (`docs/milestone-1.md`,
PR #113): netværket, first-person spilleren og grå klods-scenen derfra genbruges.

**Status:** spec. Der er ikke skrevet kode til milepæl 2 endnu.

**Kilder:** scope-siden (https://claude.ai/artifact/4Xd5sUjBHve4KQ4DbPEar7), beslutningstræet
(`docs/decision-tree.md`, PR #2), handoverne og issues i milestone *M2 Første succesfulde show
med Stefan Lazar* (#12 til #18, #57, #69, #87 til #90, #99, #100).

### Sådan læses dokumentet

- Det, der er **besluttet**, har en kilde i parentes, fx (K4) eller (Q27).
- Alt mærket **[gæt]** er Claudes forslag. Det er ikke besluttet og må gerne rettes.
  Tal (sekunder, point, procenter) er altid gæt og ligger i data, så de kan tunes uden kode.
- De åbne spørgsmål til sidst er nummereret med en anbefaling. "Ja" betyder enig.

## 1. Det, vi skal kunne mærke

Søjlerne fra scope-siden, oversat til hvad en playtest skal vise:

1. **Sjovt at fejle.** Når stigen vælter, eller man lander på hovedet, griner både spillerne og
   publikum. Et fail er indhold, ikke bare minuspoint.
2. **Freakshowet er stjernen.** Stefan har sit eget nummer. Spilleren er partner og assistent,
   ikke hovedpersonen alene.
3. **Cigaretterne er én ingrediens.** En røgring kan give et ekstra trick, men nummeret virker
   også uden (K2, K10).
4. **Publikum er UI'en.** Man kan høre og se, hvordan det går, uden at kigge på en bjælke.

**Testen for milepælen:** to spillere laver showet to gange i træk og vil gerne en tredje gang.

## 2. Hvad er med, og hvad er ikke

| Med i milepæl 2 | Ikke med (kommer senere) |
|---|---|
| Ét show i starterteltet i grå klodser | Rigtig art, rigtigt telt (art-issues #87 til #90 kan køre sideløbende) |
| Prep room pr. optrædende med to tools: **stigen** og **en pakke cigaretter** (Q29) | Flere tools, køb og oplåsning af tools |
| Stefan Lazar som NPC med ét nummer | Andre crew-medlemmer og deres numre |
| Tricks med stigen, hop, posering, buk og røgring | Stage-editoren (Q41: bygges efter milepæl 2) |
| Publikum som reagerende NPC'er med lyd | Blandinger og deres effekter på scenen (milepæl 4, Koblingen) |
| Score: publikum altid, vennerne som dommere i co-op (K4, Q27) | Penge der kan bruges, ry pr. by, hvidvask (milepæl 3 og 4) |
| Resultattavle efter showet | Natskiftet, salg, lommetyveri, politibjørnen |
| Solo og co-op med 2 til 4 spillere | Ansigtsmaling og omklædning i prep room (se spørgsmål M2-6) |
| EditMode-tests af hype og score | Customization, hænder med gule fingre (#69 er art, ikke kode her) |

## 3. Showets forløb

Et show er en række faser, som serveren styrer. Alle spillere ser den samme fase.

```
Telt (lobby)  →  Prep room  →  Entré  →  Nummeret (beats)  →  Finale og buk  →  Resultattavle  →  Telt
```

| Fase | Hvad sker der | Længde [gæt] |
|---|---|---|
| **Telt** | Spillerne går rundt i teltet fra milepæl 1. Værten trykker på en stor knap ved scenen ("Start show"). Hver spiller vælger rolle ved at gå hen til et skilt: *Optræder* eller *Dommer*. | Fri |
| **Prep room** | Hver optrædende teleporteres til sit eget rum bag scenen og vælger tools fra et stativ. Man går ud gennem døren til scenen, når man er klar. | 60 sek, så åbner døren af sig selv |
| **Entré** | Lyset går ned, trommehvirvel, spotlight. Stefan og de optrædende går ind i manegen. Publikum klapper. | ca. 10 sek |
| **Nummeret** | Stefans nummer som en række beats (afsnit 4). | 2 til 3 min |
| **Finale og buk** | Alle optrædende stiller sig ved Stefan og bukker. Publikums slutreaktion: stående ovationer, høflig klapsalve eller tomater. | ca. 10 sek |
| **Resultattavle** | En tavle backstage viser scoren (afsnit 6). Alle står foran den. | Til værten trykker "Tilbage" |

Showet kan altid stoppes af værten (fx hvis nogen går ud), og så kommer alle tilbage til teltet.

## 4. Stefans nummer: "Skæg og stige" [gæt]

Selve nummeret er Claudes forslag. Det er bygget, så det kun kræver stigen, valgfrie
cigaretter og ting, man kan lave i grå klodser.

**Idéen:** Stefan Lazar er en stolt og streng artist. Hun klatrer op ad stigen, som spilleren
holder, fletter sit skæg til et reb og hejser spilleren op til sig. Deroppe laver spilleren sine
egne tricks, og nummeret slutter med et spring ned i manegen. Stefan gør aldrig fejl. Det er
altid spilleren, der fejler, og det er sjovt.

### Beats

Et **beat** er et kort øjeblik i nummeret med et signal (*cue*), et tidsvindue og nogle tricks,
der tæller. Beats kører i rækkefølge. Hvis et beat mislykkes, går nummeret videre, så showet
aldrig går i stå.

| # | Beat | Hvad spilleren gør | Godt | Fail (sjovt) |
|---|---|---|---|---|
| 1 | **Stil stigen op** | Bærer stigen ind og stiller den op i manegen. | Står i spotlightet, når trommen slår. | Stigen vælter, før Stefan når den. Hun kigger surt på publikum, de griner. |
| 2 | **Hold stigen** | Stefan klatrer op. Spilleren holder stigen og modvirker, at den svajer (mus eller stik). | Stigen holdes rolig hele vejen. Publikum gisper, når den svajer meget. | Stigen vælter. Stefan hænger i luften et halvt sekund og lander med armene oppe. Stort grin. |
| 3 | **Skægrebet** | Stefan sænker sit flettede skæg. Spilleren griber det (E) og bliver hejst op. | Griber i vinduet. | Misser og bliver slæbt hen ad gulvet, mens Stefan hejser videre. |
| 4 | **Frit nummer** | 20 sek, hvor spilleren selv vælger tricks oppe på stigen: posér, hop, buk, røgring. | Mange *forskellige* tricks. | Falder ned. Må klatre op igen, mens tiden går. |
| 5 | **Røgringen** (kun med cigaretter) | Spilleren tænder en cigaret, inhalerer og puster en røgring. Stefan stikker skægget igennem den. | Ringen er stor og rammer Stefan. | Hoster midt i det. Publikum griner, ingen ring. |
| 6 | **Springet** | Spilleren hopper fra toppen ned i manegen. | Lander stående. Højere start giver mere. | Lander på hovedet med en ragdoll-agtig rullen. Første gang er det et stort grin. |
| 7 | **Buk** | Alle bukker (Q) ved Stefan, når trommen slår. | Bukker i takt. | Bukker forkert vej, med numsen mod publikum. Også grin. |

**Uden stige:** Glemmer man stigen i prep room, kan nummeret stadig gennemføres. Stefan sukker
og laver en kortere udgave på gulvet: beat 1 til 3 og 6 erstattes af ét beat, hvor hun
løfter spilleren med skægget. Det giver færre tricks og dermed et lavere loft for scoren.
Sådan betyder valget i prep room noget, uden at man kan "tabe" showet før det starter.

**Uden cigaretter:** Beat 5 springes over. Det koster kun det ekstra trick.

### Signaler (cues) uden HUD

Spilleren skal vide, hvornår et beat starter, uden en tekst på skærmen:

- **Trommehvirvel** starter et beat, **bækkenslag** markerer "nu".
- **Spotlightet** flytter sig dertil, hvor det næste beat sker.
- **Stefan** peger og råber en kort replik på et opdigtet rumænsk-agtigt sprog.
- En lille tekst nederst på skærmen (fx "Hold stigen!") kan slås til som hjælp. Den er slået til
  som standard i milepæl 2, fordi spillerne ikke kender nummeret endnu [gæt].

### Co-op: to på scenen

Med to optrædende deler de beats: den ene holder stigen (beat 2), den anden bliver hejst op
(beat 3 til 6). Bagefter kan de bytte. Med 3 eller 4 spillere er der stadig højst 2
optrædende [gæt], og resten er dommere. Det holder nummeret overskueligt og giver altid
nogen at optræde for.

## 5. Tricks

Tricks er det, publikum reagerer på. Et trick registreres af spilleren selv og sendes til
serveren som en hændelse.

| Trick | Input [gæt] | Hvornår det tæller | Grundpoint [gæt] |
|---|---|---|---|
| Posér | Hold Q (ikke på jorden i manegen) | Stående på stigens øverste trin | 5 |
| Hop fra stigen | Mellemrum oppe på stigen | Når man forlader stigen | 8 |
| Flip | Hop og drej kameraet hurtigt rundt | Mindst 300° rotation i luften | 15 |
| Landing | Automatisk | Lander stående efter hop eller flip | 10 |
| Hold stigen | Mus/højre stik mod svajet | Pr. sekund stigen er rolig med Stefan på | 2/sek |
| Grib skægget | E i vinduet | Beat 3 | 10 |
| Røgring | Venstre klik: tænd, hold: inhalér, slip: pust | Ringen er pustet ud | 12, dobbelt hvis den rammer Stefan |
| Buk | Q på jorden | I finalen eller efter et godt trick | 3 |

**Fail-hændelser** sendes også: *stigen vælter*, *faldt ned*, *landede forkert*, *hostede*,
*missede skægget*, *bukkede forkert*.

**Kamera:** Flips i first person kan give køresyge. Milepæl 2 holder kameraet i first person og
begrænser flip-rotationen til spillerens egen musebevægelse. En replay udefra efter nummeret er
en kan-opgave (afsnit 9).

## 6. Score

### Publikum bedømmer altid (K4)

Publikum har en fælles **hype** fra 0 til 100, som serveren regner ud. Den starter på 30
[gæt].

| Hvad sker der | Effekt på hype [gæt] |
|---|---|
| Trick | + grundpoint × timing × variation, skaleret ned (fx ÷ 2) |
| Timing | ×1,5 inden for 0,3 sek af bækkenslaget, ×1 i vinduet, ×0,5 lige efter |
| Variation | Samme trick igen giver ×0,6 hver gang (publikum keder sig) |
| Fare | +2 pr. sek, mens spilleren står øverst på en stige, der svajer (publikum gisper) |
| Første store fail i et show | +8 (publikum griner, søjle 1) |
| De næste fails | −5 hver |
| Ingenting sker i 5 sek | −1 pr. sek |
| Røgring i salen | +5 ekstra, fordi publikum elsker røgen (K6: topkvalitet gør dem glade, her uden blandinger) |

**Succesfuldt show:** hype er mindst **60** ved finalen [gæt]. Under 60 er showet stadig
gennemført, men publikum går skuffede hjem, og der flyver tomater.

**Publikumsstjerner (1 til 5):** ud fra hype ved finalen (0–19, 20–39, 40–59, 60–79, 80–100)
[gæt]. Det er de stjerner, der senere bliver til ry i byen.

### Vennerne dømmer i co-op (K4, Q27)

- **Solo:** kun publikum bedømmer. Ingen NPC-dommere (Q27).
- **Co-op:** spillere, der ikke optræder, kan sætte sig ved dommerbordet. Det er frivilligt.
  En spiller kan også bare stå og se på.
- Dommere har et **pointkort fra 1 til 10**, som de løfter (scroll for at vælge tal, venstre
  klik for at holde det op). De kan løfte det under nummeret så tit de vil, og det sidste tal
  tæller.
- Dommere har også en **klap**- og en **buh**-knap. De giver en lille effekt på publikums hype
  (+1 / −1, højst én gang pr. 3 sek) [gæt]. Så kan vennerne drille, uden at de kan ødelægge
  showet.
- **Dommerne afgør ikke, om showet er succesfuldt.** Det gør publikum. Dommernes tal er til
  ære, grin og clips [gæt]. Hvor meget dommerne skal vægte, er åbent (K4), se spørgsmål M2-2.

### Resultattavlen

Efter finalen viser tavlen backstage:

- **Succesfuldt show!** eller **Publikum gik hjem**
- Publikum: ★★★☆☆
- Dommere: hvert tal for sig og gennemsnittet (kun i co-op)
- **Aftenens trick** (flest hype-point) og **Aftenens fail** (det første store fail)
- Billetsalg: et tal i lei, som kun vises [gæt]. Penge, der kan bruges, kommer i milepæl 3 og 4.

## 7. Publikum som UI

Publikum er grå kapsler på bænke rundt om manegen (20 til 30 stk. [gæt]). De og lyden er den
vigtigste feedback. Der er ingen hype-bjælke på skærmen.

| Hype | Hvad man ser | Hvad man hører |
|---|---|---|
| 0–19 | Sidder stille, nogle rejser sig og går. Tomater flyver. | Buh, piften, tavshed |
| 20–39 | Sidder og vipper lidt. | Mumlen, spredt klap |
| 40–59 | Klapper. | Klapsalve |
| 60–79 | Armene i vejret, hopper på bænken. | Jubel |
| 80–100 | Står op. Hatte og blomster flyver ind i manegen. | Brøl, stående ovationer |

Hændelser giver korte reaktioner oven i niveauet:

- **Gisp**, når stigen svajer, eller nogen står øverst.
- **Grin**, ved et fail.
- **"Uuuh!"**, ved et flip eller et stort hop.
- **Tomat**, ved buh fra en dommer eller lav hype. En tomat, der rammer spilleren, giver en
  splat på skærmen i 2 sek.

Valgfrit i indstillinger: en lille hype-måler for dem, der ikke kan høre lyden (tilgængelighed)
[gæt]. Den er slået fra som standard.

Lyd i milepæl 2 er pladsholdere (gratis lydeffekter). Rigtige publikumslyde og showmusik er
issue #100 og #99.

## 8. Teknik

Bygger på koden fra milepæl 1 (`SessionService`, `FirstPersonPlayer`, `OwnerNetworkTransform`,
`Greybox.unity`). Alt nyt ligger i `Assets/Scripts/Runtime/Show/` i den eksisterende assembly
`CircusGame.Runtime`. Forslaget er [gæt] og må gerne ændres, når koden skrives.

### Hvem bestemmer hvad

- **Serveren** ejer showets fase, beats, hype, score og Stefan.
- **Spilleren** ejer sin egen bevægelse (som i milepæl 1) og registrerer sine egne tricks. Et
  trick sendes til serveren med en `ServerRpc`, og serveren tjekker groft, at det er muligt
  (rigtig fase, rigtig rolle, ikke spam).
- **Klienterne** viser publikums reaktioner ud fra den hype og de hændelser, serveren sender.
  Publikum er ren grafik og lyd hos hver klient, ikke netværksobjekter.
- **Stigen** er et `NetworkObject`. Ejerskabet flyttes til den spiller, der bærer eller holder
  den, så den føles uden forsinkelse.

### Nye dele

| Del | Type | Ansvar |
|---|---|---|
| `ShowDirector` | NetworkBehaviour | Faserne fra afsnit 3, kører beats, sender hændelser |
| `ShowPhase` | enum | Telt, PrepRoom, Entre, Act, Finale, Results |
| `ActDefinition` / `BeatDefinition` | ScriptableObject | Stefans nummer som data: beats, vinduer, tricks der tæller, point |
| `ShowTuning` | ScriptableObject | Alle tal fra afsnit 5 og 6 |
| `HypeModel` | ren C# | Regner hype ud fra hændelser og tid. Ingen Unity-afhængigheder, så den kan testes |
| `ScoreCalculator` | ren C# | Stjerner, succes, aftenens trick og fail, dommer-gennemsnit |
| `TrickDetector` | MonoBehaviour på spilleren | Genkender tricks og fails og sender dem til serveren |
| `PerformerRole` | NetworkVariable på spilleren | Ingen, Optræder eller Dommer |
| `Ladder` | NetworkBehaviour | Bære, stille op, holde, klatre, svaje, vælte |
| `CigarettePack` | NetworkBehaviour | Tænd, inhalér, pust røgring (simpelt partikelsystem) |
| `StefanController` | NetworkBehaviour | Stefans bevægelse og replikker pr. beat. Kapsel med en skægklods |
| `PrepRoom` | MonoBehaviour | Toolstativ, dør til scenen, nedtælling |
| `JudgeSeat` | NetworkBehaviour | Pointkort, klap og buh |
| `AudienceCrowd` | MonoBehaviour | Animerer kapslerne og spiller lyde ud fra hype og hændelser |
| `ResultBoard` | MonoBehaviour | Tavlen backstage |

### Scenen

Udvid `Greybox.unity` (eller lav en `Show.unity` ved siden af, se spørgsmål M2-5) med:
manege med spotlight, publikumsbænke, dommerbord til 3, to prep rooms bag scenen med døre ud
til manegen, en tavle backstage og en "Start show"-knap.

### Tests

- **EditMode:** `HypeModel` (timing, variation, fail-regler, at hype holder sig mellem 0 og 100),
  `ScoreCalculator` (stjernegrænser, succes ved 60, dommer-gennemsnit, solo uden dommere),
  `ActDefinition` (beats i rækkefølge, springer røgring over uden cigaretter, kort udgave uden
  stige).
- **Manuelt med 2 spillere:** tjeklisten i afsnit 10.

### Input

Nye handlinger i `Assets/InputSystem_Actions.inputactions` [gæt]: `Interact` (E / X),
`UseItem` (venstre klik / højre trigger), `Pose` (Q / Y), `Steady` genbruger `Look`.
Dommerkortet bruger scroll / skulderknapper.

## 9. Rækkefølge

Byg det sjove først, så det kan testes tidligt:

1. **Stigen alene.** Bære, stille op, klatre, svaje, vælte og hoppe ned i teltet fra milepæl 1.
   *Test:* er det sjovt at vælte med stigen sammen?
2. **Tricks og hype.** `TrickDetector`, `HypeModel` med tests, og en midlertidig hype-tekst i
   hjørnet til udvikling.
3. **Publikum.** Kapsler og lyde, der følger hype. Den midlertidige tekst fjernes.
4. **Stefan og beats.** `ShowDirector`, `ActDefinition` og Stefans nummer.
5. **Prep room og roller.** Rum, toolstativ, cigaretpakke og røgring, valg af rolle.
6. **Dommere og resultattavle.** `JudgeSeat`, `ScoreCalculator` og tavlen.
7. **Kan-opgaver**, hvis der er tid: replay udefra efter nummeret, ansigtsmaling i prep room,
   flere replikker til Stefan.

## 10. Færdig når

- [ ] Solo: en spiller kan gå fra teltet gennem prep room, lave Stefans nummer og se
      resultattavlen uden at sidde fast.
- [ ] Co-op med 2: begge kan optræde sammen, eller den ene kan optræde og den anden dømme.
- [ ] Co-op med 3 til 4: højst 2 optrædende, resten kan dømme eller se på.
- [ ] Glemmer man stigen eller cigaretterne, kan nummeret stadig gennemføres i den korte udgave.
- [ ] Publikum reagerer synligt og hørbart på tricks og fails, uden en hype-bjælke.
- [ ] Et show kan blive succesfuldt (hype mindst 60) og kan mislykkes, og tavlen viser hvilket.
- [ ] Dommerne kan løfte pointkort, og tallene står på tavlen. Solo har ingen dommere.
- [ ] Hvis en spiller forlader spillet midt i showet, går showet ikke i stå (værten kan stoppe
      det, og resten kommer tilbage til teltet).
- [ ] EditMode-tests af `HypeModel`, `ScoreCalculator` og `ActDefinition` er grønne i CI.
- [ ] Playtest med 2 spillere: showet spillet mindst to gange, og I har grinet mindst én gang.

## 11. Åbne spørgsmål

Nummereret med en anbefaling. "Ja" betyder enig i anbefalingen.

| # | Spørgsmål | Anbefaling |
|---|---|---|
| M2-1 | Er "Skæg og stige" (Stefan holder ikke stigen, hun klatrer op og hejser spilleren med skægget) det rigtige første nummer? | Ja, fordi det kun kræver stigen og gør Stefan til stjernen, mens spilleren står for fails. |
| M2-2 | Hvor meget skal dommerne vægte? | Dommerne afgør ikke succes i milepæl 2. Deres tal står på tavlen til ære og grin. Vægt kan tilføjes senere, når der er en økonomi. |
| M2-3 | Hvornår er et show "succesfuldt"? | Hype mindst 60 ved finalen, så det er nemt at forstå og tune. |
| M2-4 | Højst 2 optrædende ad gangen? | Ja, resten dømmer eller ser på. Det passer til "to og to på scenen" (K4). |
| M2-5 | Ny scene `Show.unity` eller udvide `Greybox.unity`? | Udvid `Greybox.unity` i milepæl 2, så man går fra telt til show uden scene-skift. Scene management kan komme senere. |
| M2-6 | Skal ansigtsmaling og omklædning (Q29) med i milepæl 2? | Nej, de er kan-opgaver. Demoen får dem, men de gør ikke showet sjovere at teste nu. |
| M2-7 | Skal der være en lille hjælpetekst ("Hold stigen!") som standard? | Ja i milepæl 2, slået fra senere, når publikum og lyd selv kan bære det. |
| M2-8 | Skal dommere kunne kaste tomater? | Nej, kun klap og buh (der kan få publikum til at kaste). Det holder drilleriet sjovt uden at ødelægge showet. |

## 12. Hvad milepæl 3 og 4 bygger videre på

- **Milepæl 3 (Første nat):** billetsalget fra tavlen bliver til rigtige penge i en fælles pung.
- **Milepæl 4 (Koblingen):** en blanding røget i beat 5 giver effekter på scenen (bad batch gør
  dig smadret og koster hype, topkvalitet gør publikum glade, K6), og penge fra natten køber nye
  tools til prep room.
- **Efter milepæl 2:** stage-editoren med få dele på et grid (Q41) erstatter den faste
  placering af stigen.
