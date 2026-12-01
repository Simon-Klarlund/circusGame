# Beslutningstræ: Circus & Cigarettes

Status pr. 1. dec. 2026 (CH-1–CH-18: kapitel 1, se `docs/chapter-1.md`). Status pr. 30. nov. 2026. Beslutningerne er Peters svar på K1–K14, Q27–Q42 og M2-1–M2-8. Valgene M2-T1–M2-T9 blev truffet, da testshowet i milepæl 2 blev bygget. M4-1–M4-11 og SB-1–SB-6 besvaret af Peter 30. nov. 2026. SB-7 og frem er Claudes valg, da stage builderen blev koblet til showet (SB-11–SB-14 1. dec. 2026: scenenummer, kombinationer og publikumsreaktioner). SC-1–SC-5 er Claudes valg, da blandinger fra natten kom på scenen (#40, #42). LB-1–LB-4 (lastbil-niveauer, #76) besvaret af Simon 30. nov. 2026. ØK-1–ØK-6 (priser og balance, #84) er Claudes valg 30. nov. 2026 under Simons natlige fuldmagt; tallene er gæt. M3-1–M3-10 er åbne; anbefalingerne bygges, og valgene undervejs står som M3-T1 og frem.
Status pr. 1. dec. 2026 (CH-1–CH-18: kapitel 1, se `docs/chapter-1.md`). Status pr. 30. nov. 2026. Beslutningerne er Peters svar på K1–K14, Q27–Q42 og M2-1–M2-8. Valgene M2-T1–M2-T9 blev truffet, da testshowet i milepæl 2 blev bygget. M4-1–M4-11 og SB-1–SB-6 besvaret af Peter 30. nov. 2026. SB-7 og frem er Claudes valg, da stage builderen blev koblet til showet (SB-11–SB-14 1. dec. 2026: scenenummer, kombinationer og publikumsreaktioner). LB-1–LB-4 (lastbil-niveauer, #76) besvaret af Simon 30. nov. 2026. ØK-1–ØK-6 (priser og balance, #84) er Claudes valg 30. nov. 2026 under Simons natlige fuldmagt; tallene er gæt. HV-1–HV-6 (billetsalg, ry og hvidvask, #35) er Claudes valg 30. nov. 2026. LT-1–LT-4 (lommetyveri, #51) er Claudes valg 1. dec. 2026; tallene er gæt. FN-1–FN-6 (finalen, #9) er Claudes valg 1. dec. 2026. MB-1–MB-4 (morgentavlen, milepæl 4) er Claudes valg 1. dec. 2026. PK-1–PK-5 (numre/pranks, #73) er Claudes valg 1. dec. 2026; tallene er gæt. RY-1–RY-4 (ry i hver by, #104) og TA-1–TA-5 (byernes smag og publikum, der keder sig, #105) er Claudes valg 1. dec. 2026; tallene er gæt. FG-1–FG-6 (fængslets NPC'er og tatoveringer, #55) er Claudes valg 1. dec. 2026. NA-1–NA-5 (bybo og byunikke evner, #74) er Claudes valg 1. dec. 2026; tallene er gæt. AR-1–AR-8 (de senere crew-artister og skjulte talenter, #61–#66) er Claudes valg 1. dec. 2026; tallene er gæt. M3-1–M3-10 er åbne; anbefalingerne bygges, og valgene undervejs står som M3-T1 og frem. GF-1–GF-6 (gule fingre, #44) er Claudes valg 1. dec. 2026; tallene er gæt. CG-1–CG-7 (cigarer, #46) er Claudes valg 1. dec. 2026; tallene er gæt.
**Simown har ikke bekræftet dem endnu**, så alt herunder er foreløbigt, indtil han har sagt ja.

Kilden er scope-siden (https://claude.ai/artifact/4Xd5sUjBHve4KQ4DbPEar7). Der står begrundelserne.
Den interaktive version af træet: https://claude.ai/artifact/N3Nfi4WaE1vgeRbxN3LyPU.
**Regel (Peter, 30. nov. 2026):** Hver gang der tages en ny beslutning, opdateres denne fil i
samme PR som beslutningen, så alle devs arbejder ud fra samme træ. Detaljer må gerne stå i en
milepæls-doc (fx `docs/milestone-2.md`), men beslutningen skal også stå her med en reference.

> **Om dagen et omrejsende freakshow. Om natten en ulovlig cigaretfabrik.**
> Showet giver ry og hvidvasker pengene. Fabrikken betaler for at vokse.

## Træet

```mermaid
flowchart TD
    ROOT["Circus & Cigarettes<br/>Dag: freakshow · Nat: cigaretfabrik"]

    ROOT --> B1["01 Rød tråd og ramme"]
    ROOT --> B2["02 Dag: Showet"]
    ROOT --> B3["03 Nat: Natskiftet"]
    ROOT --> B4["04 Byen og vejen"]
    ROOT --> B5["05 Crew og spillere"]
    ROOT --> B6["06 Look og teknik"]
    ROOT --> B7["07 Milepæle"]
    ROOT --> B8["08 Kapitel 1: de første timer"]

    B1 --> K1["K1 Show + fabrik, hvidvask som lim"]:::d
    B1 --> P1["Sjovt at fejle"]:::d
    B1 --> K11["K11 Gæld til tobaksbaron, slut i Aarhus"]:::d
    B1 --> K9["K9 Steam, ingen deadline"]:::d
    B1 --> Q35a["Q35 20–30 t i alt, Braila ca. 4 t"]:::demo
    B1 --> FN1["FN-1 til FN-6 Lille finale: vellykket show, sidste rate, slutning"]:::later
    B1 --> O1["Finalens twist (rivaler eller razzia, #108)"]:::o
    B1 --> W1["Simowns bekræftelse"]:::w

    B2 --> K10["K10 Milepæl: første show med Stefan Lazar"]:::demo
    B2 --> K5["K5/Q29 Prep room, stige + cigaretter"]:::demo
    B2 --> K4["K4/Q27 Publikum bedømmer, venner dømmer i co-op"]:::demo
    B2 --> K2["K2 Cigaretter som ingrediens i tricks"]:::demo
    B2 --> K6a["K6 Bad batch smadrer dig, topkvalitet hyper"]:::demo
    B2 --> Q41["Q41 Stage-editor efter milepæl 2"]:::later
    B2 --> SB1["SB-1 til SB-6 Første grå stage builder"]:::later
    B2 --> SB7["SB-7 til SB-9 Byggede dele giver tricks i showet"]:::later
    K6a --> SC1["SC-1 til SC-5 Showhylde og blandinger på scenen"]:::demo
    B2 --> SB7["SB-7 til SB-10 Byggede dele giver tricks i showet, scenen står i manegen"]:::later
    SB7 --> SB11["SB-11 til SB-14 Scenenummer, kombinationer og publikumsreaktioner"]:::later
    B2 --> TA1["TA-1 til TA-5 Byernes smag og publikum, der keder sig"]:::demo
    B2 --> O2["Flere tools end stigen"]:::o

    B3 --> N1["Bland, rul, sælg, hvidvask"]:::demo
    B3 --> W82["Fælles pung: sorte og rene penge, styret af værten"]:::demo
    B3 --> W83["Telefonbutik: egen telefon, kun rene penge"]:::demo
    B3 --> OK1["ØK-1–ØK-6 Priser og balance i Braila: klar til at rejse ca. dag 6"]:::demo
    B3 --> HV1["HV-1–HV-6 Billetsalg efter ry, hvidvask på dagtavlen, ét show om dagen"]:::demo
    B3 --> Q28["Q28/Q37 Salg fra lastbil ved drop-offs"]:::demo
    B3 --> Q38["Q38 Crewet bemander stationer"]:::demo
    B3 --> Q35b["Q35 Træthed, sov og skip natten"]:::demo
    B3 --> Q35s["Q35 Alle skal sove for at skippe (gæt)"]:::o
    B3 --> Q33["Q33 Troldmandsstøv-effekter"]:::demo
    B3 --> K6b["K6 Cigaretter, måske cigarer, ingen snus/stoffer"]:::d
    K6b --> CG1["CG-1 til CG-7 Cigarer: cigarbænk fra shoppen, hjemmedyrket blad, sælges stykvis"]:::demo
    B3 --> O3["Flere effekter og navne"]:::o

    B4 --> K7["K7 Demo = kun Braila"]:::demo
    B4 --> Q36["Q36 Forlad Braila: lastbil 2, crew 3, 1. afdrag"]:::demo
    B4 --> RY1["RY-1 til RY-4 Ry i hver by, rygtet rejser i forvejen"]:::later
    B4 --> LB1["LB-1–LB-4 Lastbil niveau 2: købes i shoppen, større kasse, hurtigere"]:::demo
    B4 --> Q35c["Q35 Dag 20 min, nat 20 min"]:::demo
    B4 --> K14["K14/Q32 Lommetyveri, politibjørn, fængsel"]:::demo
    B4 --> Q39["Q39 Kaution i co-op"]:::demo
    B4 --> Q31a["Q31 Afgrænset by med easter eggs"]:::demo
    B4 --> Q32["Q32 Fængsels-NPC'er, tattoos, pranks"]:::later
    B4 --> FG1["FG-1–FG-6 Cellekammerater: legendarisk evne og ansigtstatovering"]:::later
    B4 --> K3["K3 Kør selv mellem byer"]:::later
    B4 --> K8["K8 Byer og rute efter Braila"]:::w
    B4 --> RU["RU-1–RU-6 Udkast til ruten (12 byer, kun Braila i demoen), palet og vartegn pr. by"]:::later

    B5 --> Q34a["Q34 Stefan Lazar er første artist"]:::demo
    B5 --> Q34b["Q34 + 14 godkendte artister"]:::later
    B5 --> Q42["Q42 Skjulte talenter"]:::d
    Q34b --> AR1["AR-1 til AR-6 Bjørn, tiger, dværg, tyk mand, blind mand; crew op til 6"]:::later
    Q42 --> AR7["AR-7, AR-8 Skjulte talenter: publikums favorit, guldnæse, utrættelig"]:::later
    B5 --> Q30["Q30 Ens start, simple sliders"]:::demo
    B5 --> Q31b["Q31 12-slot evne-inventory"]:::demo
    B5 --> Q40["Q40 Hvor evner kommer fra"]:::d
    Q40 --> PK1["PK-1 til PK-5 Numre (pranks) og lobby-indstilling"]:::later
    Q40 --> NA1["NA-1 til NA-5 Bybo giver evner om dagen, Braila charm fra byens NPC"]:::demo
    B5 --> CC["CC-1–CC-5 Karakter-customization i grå klodser (omklædning på O)"]:::demo

    B6 --> K12["K12 Low-poly, bløde kanter, varmt lys"]:::d
    B6 --> K13["K13 Realistisk rygning, komiske følger"]:::d
    B6 --> T1["Unity + Netcode for GameObjects, direkte IP"]:::d
    B6 --> T2["Unity 6.6 (6000.6.11f1), som repoet kører"]:::d
    B6 --> T3["CI: .NET-logiktests på dev, Unity-tests kun mod main"]:::d
    B6 --> AD1["AD1 Art direction: A Braila i støv + plakat-2D fra C"]:::d
    B6 --> AD2["AD2 Egen palet og lys per by"]:::d
    B6 --> AD3["AD3 Komiske sygdomsfølger: grøn, fed, blod fra øjnene, diarré m.fl."]:::d
    AD3 --> SY1["SY-1–SY-7 Rygning hæver en belastning, følgerne kommer en efter en; bad batch og uheld i showet giver anfald"]:::demo
    AD3 --> GF1["GF-1–GF-6 Gule fingre: nikotinbelægning vokser med hver cigaret og forsvinder næsten ikke (Claudes valg)"]:::demo
    B6 --> M1["Milepæl 1: 2 spillere over LAN, grå klodser, Netcode installeres"]:::demo

    B7 --> MS0["Rækkefølge: M1 Skelet, M2 Første show, M3 Første nat, M4 Koblingen, M5 Braila-demoen, M6 Efter demoen"]:::d
    B7 --> MS1["M1 Gå rundt sammen: færdig"]:::d
    B7 --> M21["M2-1 Første nummer: Skæg og stige"]:::demo
    B7 --> M22["M2-2 Dommere vægter lidt, ±5 point"]:::demo
    B7 --> M23["M2-3 Succes ved slutscore 67"]:::demo
    B7 --> M24["M2-4 Højst 2 optrædende"]:::demo
    B7 --> M25["M2-5 Show i Greybox, egen scene i M5"]:::demo
    B7 --> M26["M2-6 Ansigtsmaling og omklædning venter (kom senere som FP-1–FP-6)"]:::later
    B7 --> M27["M2-7 Hjælpetekst slået til"]:::demo
    B7 --> M28["M2-8 Dommere drikker øl, kaster tomater og flasker"]:::demo
    B7 --> M2T["M2-T1–T8 Valg i testshowet, fx ét fælles prep room"]:::demo
    B7 --> M3S["M3 spec: første nat (docs/milestone-3.md)"]:::demo
    B7 --> M3Q["M3-1 til M3-10 åbne"]:::o
    B7 --> M4S["M4 spec: koblingen (docs/milestone-4.md)"]:::demo
    B7 --> M4Q["M4-1 til M4-11 besluttet (M4-10 senere)"]:::demo

    B8 --> CH1["CH-1 Engelsk tekst i spillet"]:::d
    B8 --> CH2["CH-2 Hovedmenu + lobby + Play"]:::demo
    B8 --> CH3["CH-3 Ankomst i lastbilen, første mission"]:::demo
    B8 --> CH4["CH-4 Plads i forstaden, større by, spredte NPCer"]:::demo
    B8 --> CH6["CH-5/CH-6 Mød Stefan, byg teltet selv, varevogn som baglokale"]:::demo
    B8 --> CH7["CH-7 til CH-10 Fuld skærm, små prompts, hotbar, ansigter"]:::demo
    B8 --> CH11["CH-11 til CH-14 Rækkefølge, frit teltvalg, autosave hver morgen, campingvogn"]:::demo
    B8 --> CH15["CH-15 Lobby: Ready, Play, invite-adresse"]:::demo
    B8 --> CH16["CH-16 Ankomst: cutscene over Braila, kør til pladsen"]:::demo
    B8 --> CH17["CH-17 og CH-18 Fast teltplads nu, rejs teltet, pak prep room ud"]:::demo

    classDef d fill:#dcefe2,stroke:#2f7a4a,color:#1f1c1a
    classDef o fill:#f6dedb,stroke:#a8322a,color:#1f1c1a
    classDef w fill:#f4e8c8,stroke:#8a6a12,color:#1f1c1a
    classDef demo fill:#1f1c1a,stroke:#1f1c1a,color:#f8f7f4
    classDef later fill:#f8f7f4,stroke:#c9c1b8,color:#6a625b,stroke-dasharray:4 3
```

Farver: grøn = besluttet (hele spillet), sort = besluttet og i Braila-demoen,
stiplet = besluttet men senere, rød = åben, gul = venter på nogen.

## Listen

**Status:** Besluttet · Åben · Venter. **Hvornår:** Demo (Braila-demoen) · Senere · – (gælder hele spillet).

### 01 Rød tråd og ramme

| Ref | Beslutning | Status | Hvornår |
|---|---|---|---|
| K1 | Show og fabrik bærer spillet sammen, med hvidvask som lim. Showet er det, man ser. Fabrikken er det, man tjener. | Besluttet | – |
| Søjle | Sjovt at fejle. Fails er indhold. | Besluttet | – |
| K11 | Gæld til en tobaksbaron. Afdrag i hver by, sidste betaling i Aarhus. | Besluttet | – |
| K9 | Steam som mål, ingen deadline. | Besluttet | – |
| Q35 | Hele spillet 20–30 timer. Braila-kapitlet cirka 4 timer. | Besluttet | Demo |
| IN-1 | Introen er et grå kasse-forløb for en ny session (dag 1): find Stefans lastbil, tal med hende (E, én linje ad gangen), hun melder sig ind i holdet, vej til teltet/prep-rummet, og første nat viser hun bagrummets stationer. Værten bestemmer; klienter ser kun det aktuelle trin, så sene spillere bare ser, hvor holdet er. Se `Assets/Scripts/Logic/Intro/`. | Claudes valg (kan rettes) | Demo |
| IN-2 | Stefan har ingen ny figur: introen låner crew-kapslen (`CrewView`) og giver hende en midlertidig plads 4–5 m fra lastbilen, senere midt i bagrummet under rundvisningen. Bagefter går hun tilbage til sin køje. | Claudes valg (kan rettes) | Demo |
| IN-3 | Stefans replikker (grove, lidt sjove): hvem hun er, tobaksbaronens gæld (rate i hver by, sidste i Aarhus), at showet giver ry og natten giver penge. Teksten står i `IntroDialogue` og kan rettes frit. | Claudes valg (kan rettes) | Demo |
| IN-4 | Dialogen er fælles: den, der trykker E inden for 3,5 m af Stefan, fører alle videre. Værten tjekker afstanden og har 0,35 s pause mellem tryk. "Stefan er med i holdet" vises i 4 s. | Claudes valg (kan rettes) | Demo |
| IN-5 | Vejen til teltet er en markør (rude + meter) ved prep-rummets dør. Når en spiller kommer inden for 4 m, venter introen på natten. Kommer natten før teltet er fundet, starter rundvisningen alligevel. | Claudes valg (kan rettes) | Demo |
| IN-6 | Rundvisningen første nat går i fast rækkefølge: bagrum, tobakshylde, blandebord, rullebord, pakkeholder. Trinnet går videre, når en spiller står inden for 3,2 m af stationen (ikke med E, så det ikke støder ind i fabrikkens E). Sidste replik står i 7 s. | Claudes valg (kan rettes) | Demo |
| IN-7 | Spring over: værten trykker F10, eller starter med `-skipintro`. Klienter kan ikke springe over. Dag 2 afslutter en uafsluttet intro. | Claudes valg (kan rettes) | Demo |
| IN-8 | Introen starter altid i en ny session; der er ingen gemte spil endnu. Alle tal står i `IntroTuning`. | Claudes valg (kan rettes) | Demo |
| OB-1 | Ud over introen får nye spillere små tip-kort til første show og første nat: telefonen, tilmelding til showet, prep-rummet, optræder, dommer, resultatet og hvidvask, natfabrikken, blandinger, rulning, salg, crewet, politibjørnen, sengetid, løn og tobaksbaronens gæld. Tippene forklarer hvorfor og hvad nu; tasterne står allerede i de eksisterende prompts. Se `Assets/Scripts/Logic/Onboarding/`. | Claudes valg (kan rettes) | Demo |
| OB-2 | Hvert tip vises én gang pr. maskine (gemt i PlayerPrefs). F1 lukker kortet, og et kort der løber ud (14 s) tæller også som set. F2 slår alle tip fra; "Vis tips" og "Vis alle tips igen" ligger i indstillingerne. Kortene står nederst til venstre og venter, mens telefon, garderobe, dagtavle, Stefans replikker eller søvn fylder skærmen. | Claudes valg (kan rettes) | Demo |
| OB-3 | Tippene er rent lokale: hver klient læser den tilstand, værten allerede sender (dag/nat, showfase, egen rolle, hvad man holder, crew, bjørnen, gælden), og sender intet selv. Så virker det med 1–4 spillere, og hver spiller ser sine egne tip. | Claudes valg (kan rettes) | Demo |
| OB-4 | Dagtip venter, til introen har fundet Stefan og teltet. Løn og gæld kommer først fra dag 2 (løn kun hos værten, der betaler med J), og sengetid først i nattens sidste 5 minutter. Reglerne står i `HintRules`, teksterne i `HintCatalog`. | Claudes valg (kan rettes) | Demo |
| FN-1 | Finalen i lille udgave (#9): sidste stop på touren, hvor tobaksbaronen selv sidder i publikum. Der er ingen ny modstander eller razzia; finalen er et almindeligt show med højere indsats. Kan bygges ud senere (se rækken herunder). Claudes valg (kan rettes). | Claudes valg (kan rettes) | Senere |
| FN-2 | Ved finalen er kun den sidste rate tilbage (et afdrag, 800 lei). Resten af gælden regnes som betalt i byerne før. `FinaleRun.PrepareDebt`. | Claudes valg (kan rettes) | Senere |
| FN-3 | Baronen tager kun imod den sidste rate efter et vellykket finaleshow (samme succesgrænse som andre shows), og kun i rene penge (ØK-2). Han vil have hele resten på én gang, ellers tages intet. Mislykkes showet, koster det kun en dag (én show om dagen), og crewet prøver igen næste dag; der er ingen game over ("Sjovt at fejle"). | Claudes valg (kan rettes) | Senere |
| FN-4 | Når raten er betalt, er spillet slut: alle spillere ser en slutskærm med en kort epilog (baronen går, Stefan tænder en cigaret med kvitteringen), crewets tal og rulletekster. Man kan blive i manegen eller afslutte. Teksten står i `FinaleTexts` og kan rettes frit. | Claudes valg (kan rettes) | Senere |
| FN-5 | Under finalen viser en linje øverst på skærmen og telefonens side "Gæld og afrejse" status: venter på show, show vundet (betal nu), eller betalt. "Forlad Braila" er slået fra under finalen. | Claudes valg (kan rettes) | Senere |
| FN-6 | Aarhus findes ikke som by endnu, så finalen kan spilles nu ved at starte værten med `-finale`: den spilles i Braila-teltet. Når touren (K8) kommer med rigtige byer, startes finalen i stedet ved ankomsten til Aarhus. | Claudes valg (kan rettes) | Senere |
| – | Finalens twist: opgør med det rivaliserende cirkus eller en razzia midt i showet (#108). FN-1 bygger finalen uden. Bemærk at natlige razziaer er skåret fra scope. | Åben | Senere |
| – | Simowns bekræftelse af alle beslutninger. | Venter | – |

### 02 Dag: Showet

| Ref | Beslutning | Status | Hvornår |
|---|---|---|---|
| K10 | Første milepæl er det første succesfulde show med Stefan Lazar. | Besluttet | Demo |
| K5 · Q29 | Prep room: hver får sit eget rum og vælger tools. Først kun en stige og cigaretter. | Besluttet | Demo |
| Q29 | Ansigtsmaling og omklædningsrum i prep room. | Besluttet | Demo |
| K4 · Q27 | Publikum bedømmer altid, ud fra fede tricks. Solo bedømmes kun af publikum. | Besluttet | Demo |
| K4 | Vennerne kan dømme i co-op, fx to og to på scenen. | Besluttet | Demo |
| K2 | Cigaretter er én ingrediens: røgringe, style points, karisma. | Besluttet | Demo |
| K6 | Bad batch på scenen: du bliver smadret og mister hype. Topkvalitet gør publikum glade. | Besluttet | Demo |
| Q41 | Fri stage-editor bygges efter milepæl 2, startende med få dele på et grid. | Besluttet | Senere |
| SB-1 | Stage builderen har sin egen scene (`StageBuilder.unity`) lige nu, men skal ind i teltet. I Braila kan scenen stå udenfor, og med et større telt senere kommer den indenfor. Se `docs/stage-builder.md`. | Besluttet | Senere |
| SB-2 | Grid på 0,25 m med snap på 1 m, 0,5 m eller 0,25 m. Drej i trin af 15°. Scenen er 16 × 16 m, 12 m høj, højst 250 dele. | Besluttet | Senere |
| SB-3 | 10 dele til start: platform, stang, kasse, trappe, stige, reb, gynge, ring, trampolin, røgventil. Længde og 8 farver kan vælges. Udvides senere. | Besluttet | Senere |
| SB-4 | En del skal stå på noget, der kan bære, eller hænge under det. Fjernes støtten, falder det ovenpå ned (bygget i #136). | Besluttet | Senere |
| SB-5 | Et byggeri vælter, når tyngdepunktet (spillere tæller med 80 kg) kommer ud over foden, eller når det er over 10 gange så højt som foden er smal. Høje byggerier svajer. | Besluttet | Senere |
| SB-6 | Alle kan bygge og fjerne i co-op; kun værten kan rydde scenen. Byggeriet gemmes ikke endnu. | Besluttet | Senere |
| SB-7 | Byggede dele giver tricks i showet: trampolin = *trampolinhop*, ring = *hop gennem ringen*, gynge = *spring fra gyngen*, reb og stige = *klatrede helt op*. Platform, stang, kasse og trappe giver kun højde: et hop fra 2,4 m eller højere tæller som *hop fra højden* ligesom fra Stefans stige. Stage-tricks tæller fuldt i frit nummer, ellers med off-beat-faktoren, og gentagelser keder publikum som alle andre tricks. Point i `ShowTuning`. Se `docs/stage-builder.md`. | Claudes valg (kan rettes) | Senere |
| SB-8 | Trampolinen kaster ca. 2 m op. Hvert hop lige efter det forrige går lidt højere, op til ca. 5 m; holder man mellemrum nede, når man lander, går det ekstra højt. Lander man et andet sted, starter det forfra. Tal i `TrampolineBounce`. | Claudes valg (kan rettes) | Senere |
| SC-1 | Showhylden står i prep room og rummer 6 pakker. Med en pakke fra natten i hænderne trykker man E for at lægge den på hylden, og med tomme hænder tager man den nyeste ned igen (fx for at sælge den). I prep room-fasen tager en optrædende med E den næste pakke fra hylden som sin showpakke; trykker man igen, går pakken tilbage, og man får den næste. Ved cigaretbordet kan man bytte tilbage til Stefans standardpakke. En pakke, der er røget af, er brugt; en pakke, der ikke blev røget af, kommer tilbage på hylden, når showet slutter. Serveren ejer hylden. Se `ShowShelf` og `ShowShelfNetwork`. | Claudes valg (kan rettes) | Demo |
| SC-2 | Blandingen virker fra den første røgring fra pakken og resten af showet. Ryger man i prep room, virker den altså hele nummeret; ryger man først på scenen, virker den derfra (M4-5). Hver røgring er én cigaret for sygdomsreglerne med pakkens kvalitet (`SicknessDirector.ReportSmoked`). | Claudes valg (kan rettes) | Demo |
| SC-3 | Sceneeffekterne: kirsebær får stigen til at svaje 30 % mindre, når man står på den eller holder den, og giver +3 hype pr. røgring. Chili giver 25 % hurtigere gang og klatring, et host hvert ca. 8. sek (svajer stigen, hvis man står på den eller holder den, men er ikke et fail) og 30 % risiko for at hoste midt i røgringen (et fail). Troldmandsstøv gør springet 3 gange så højt, når man hopper fra mindst 1,5 m, giver dobbelt point for springet fra stigen og +5 hype pr. røgring. Tal i `StageBlendTuning`. | Claudes valg (kan rettes) | Demo |
| SC-4 | Kvalitet på scenen: topkvalitet er 70+ som om natten og giver +10 hype pr. røgring i salen i stedet for +5. Dårlig kvalitet (16–49) giver 50 % risiko for at hoste i røgringen. En bad batch (15 eller derunder) tager blandingens gode effekt: publikum mister 10 hype med det samme, man vælter (skub og kameraet tipper), vakler hvert ca. 7. sek, kameraet svajer, stigen svajer 50 % mere, og hver røgring er en bad batch for sygdomsreglerne (SY-3). De fald, der følger, dømmes efter de normale regler, så første fald giver stadig grin. | Claudes valg (kan rettes) | Demo |
| SC-5 | Man kan se blandingen uden ny art: røgringen og pakken i hånden farves (grå ren tobak, lyserød kirsebær, rød/orange chili, lilla troldmandsstøv, grågrøn bad batch), HUD'en viser blanding og kvalitet på dansk ("Kirsebær, kvalitet 82 (topkvalitet)") og hvad den gør, når man har røget. | Claudes valg (kan rettes) | Demo |
| SB-9 | Vælter et byggeri, mens en optræder står på det, er det et fail (*scenen væltede*), med de normale fail-regler: første fail giver grin og hype. At stå 3 m eller højere på et byggeri, der svajer, er fare og giver hype, ligesom på Stefans stige. | Claudes valg (kan rettes) | Senere |
| HV-1 | Der er én formel for billetsalget: pladser (24 + 6 pr. ekstra bænk) × fyldning efter ryet (40 % ved 1 stjerne til 100 % ved 5) × 10 lei, rundet ned til hele tilskuere. Den gamle pladsholder fra milepæl 2 (27 × 8 lei × (0,5 + score/100)) er væk, og resultattavlen viser det beløb, der faktisk blev betalt i den fælles pung som rene penge. Se `TicketSales` og `CouplingTuning`. (#35) | Claudes valg (kan rettes) | Demo |
| HV-2 | Billetterne sælges ved indgangen, så de regnes med ryet *før* showet; showets stjerner tæller først fra næste show. Plakater giver +1 stjerne (højst 5) til næste shows billetsalg og starthype og bruges op, når showet slutter; selve ryet ændres ikke af dem. Starthypen (30 + 2 pr. stjerne over 1) sættes ud fra ryet før showet. (#35) | Claudes valg (kan rettes) | Demo |
| HV-3 | "Start show" er også låst om natten (ingen shows om natten), og teksten ved startknappen siger, hvorfor den er låst. Et show, der stopper før resultattavlen (ingen optrædende tilbage, eller værten stopper det), tæller ikke som dagens show og sælger ingen billetter. (#35, M4-8) | Claudes valg (kan rettes) | Demo |
| HV-4 | Hver dag, der ender uden show, trækker ryet 0,5 ned, også dage der springes helt over. Efter næste show er ryet igen gennemsnittet af de sidste 3 shows (M4-6). (#35) | Claudes valg (kan rettes) | Demo |
| SB-10 | Stage builderen står i manegen i teltet (Greybox): 6 × 6 m midt i manegen, 9 m høj, højst 80 dele. Man bygger med B, når man står inden for 6 m af scenen, og kun mellem shows: fra prep room til resultattavlen er byggeriet låst og bliver stående, så det kan bruges i nummeret. Midten (1 m omkring stigens plads) holdes fri til Stefans stige. `StageBuilder.unity` bliver som testbane. Serveren tjekker hvert stage-trick: delen skal findes, give det trick og stå inden for 4 m af optræderen. | Claudes valg (kan rettes) | Senere |
| SB-11 | Har scenen i manegen mindst én del, der giver et trick (trampolin, ring, gynge, reb eller stige), får Stefans nummer et ekstra beat lige efter det frie nummer: *Scenenummer* (18 sek). Stefan bliver på stigen (eller står i manegen uden stige) og giver scenen til optræderne. Stage-tricks, kombinationer og hop, flip og landinger tæller fuldt; røgring og buk gør ikke. Kun platforme, kasser og lignende giver intet scenenummer. Se `ActDefinition` og `docs/stage-builder.md`. | Claudes valg (kan rettes) | Senere |
| SB-12 | Fire kombinationer giver bonus oven i de tricks, de består af: *Kanonkuglen* (trampolinhop og så gennem ringen inden for 2,5 sek, 18 point), *Gyngeflugten* (spring fra gyngen og så gennem ringen inden for 2,5 sek, 20 point), *Højdespringet* (klatrede helt op og så hop fra højden inden for 5 sek, 14 point) og *Trampolinserien* (4 trampolinhop i træk med højst 2 sek imellem, 10 point, én gang pr. serie). Et flip undervejs bryder ikke en kombination, kun tiden gør. Kombinationer tæller fuldt i frit nummer og scenenummer og keder ved gentagelse som alle andre tricks. Tal i `StageComboTuning`. | Claudes valg (kan rettes) | Senere |
| SB-13 | Serveren finder kombinationerne selv ud fra de tricks, den allerede har tjekket og betalt; klienten kan ikke melde en kombination. Ét hop starter højst én kombination, og har man både hoppet og gynget, vinder det seneste. Se `StageComboTracker`. | Claudes valg (kan rettes) | Senere |
| SB-14 | Fem nye publikumsreaktioner: publikum tæller trampolinhop højt fra andet hop ("En! To! Tre!"), piber efter en kombination, laver bølgen hele vejen rundt første gang i et show, hypen når 85 (stående ovationer), en tilskuer besvimer ved et slemt fald (scenen væltede, landede på hovedet, stigen væltede), og et vellykket show med 4 stjerner eller flere ender med stampen og "Ekstranummer!". De er kun stemning og ændrer ikke hypen. Lydene er lavet i kode som de andre. Se `CrowdCues` og `AudienceCrowd`. | Claudes valg (kan rettes) | Senere |
| TA-1 | Hver by har en smag (#105): tricks deles i fire familier (rutinen: stige op, hold, skæg, buk; stigehop; røgtricks; scenetricks). Hver by elsker én familie (+20 % hype) og synes, én er lidt kedelig (-10 %). Braila elsker røg og har set nok skæg og buk; de andre byers smag står i `TownTaste.For`. Byens smag siges højt, når showet starter. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| TA-2 | Publikum keder sig: en by husker, hvilke tricks den så i sine sidste 2 shows. Hver gang den har set et trick, giver det 10 % mindre hype (ganget op), men aldrig under 60 %. Det kommer oven i reglen om gentagelser i samme show. Rutinen (stige op, hold stigen, buk) keder aldrig, så selve nummeret ikke straffes. Se `AudienceMemory` og `AudienceTuning`. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| TA-3 | Noget nyt belønnes: et trick, byen aldrig har set (i de husker), giver +15 % første gang i showet. Det skubber holdet til at prøve scenedele, røgtricks og nye hop. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| TA-4 | Første gang i et show, publikum ser et trick, de er trætte af (under 80 %), siges det højt: "The audience yawns …". Kun én gang pr. show. Claudes valg (kan rettes) | Besluttet (bygget) | Demo |
| TA-5 | Resultattavlen får en linje under hypen med byens smag, det trick, byen var mest træt af, og hvor mange nye tricks den så. Hukommelsen gælder for én session (ingen gemning endnu), og et show, der stoppes før resultatet, glemmes. Byen er den, `RunState.Towns` siger, crewet står i (#104). Claudes valg (kan rettes) | Besluttet (bygget) | Demo |
| – | Hvilke tools findes ud over stigen. | Åben | Senere |

### 03 Nat: Natskiftet

| Ref | Beslutning | Status | Hvornår |
|---|---|---|---|
| K1 | Bland, rul, sælg og hvidvask i baglokalet. | Besluttet | Demo |
| #82 | Fælles pung: hele crewet deler én pung med sorte og rene penge (lei). Værten styrer den, så ingen spiller kan snyde. Man starter flad (0 lei), og en ny session starter med en tom pung. | Besluttet | Demo |
| #83 | Telefonen: alle spillere har deres egen. Butikken på telefonen tager kun rene penge (Simon, 30. nov. 2026). Detaljer: `docs/phone-shop.md`. | Besluttet | Demo |
| #83 | Telefonen åbnes med Tab (Select på controller), og det man køber, ejes af hele crewet. Shoppen starter med de 6 varer fra M4-3. | Besluttet | Demo |
| #83 | Flere sjove varer til shoppen senere (sømseng, menneskekanon, tomatparaply, honning til politibjørnen m.fl.): forslag i `docs/phone-shop.md`. | Venter | Senere |
| TM-1 | Telefonens "Kort"-side (#85) er et enkelt kort set ovenfra over hele gården (60 × 60 m, nord op, ingen zoom): telt, prep room, baglokale, lastbil, de tre købere og alle spillere som farvede prikker (din egen har hvid kant). Kun visning; den sender og ændrer intet. | Claudes valg (kan rettes) | Senere |
| TM-2 | Politibjørnen står kun på kortet, når en spiller er højst 20 m fra den, så nogen faktisk kan se den. Kortet er ikke en politiradar. | Claudes valg (kan rettes) | Senere |
| TM-3 | Købernes status på kortet: gul prik og "vil have N pakker mere", når de stadig vil have pakker i nat; grå, når de er mætte; om dagen står der "åbner i nat". | Claudes valg (kan rettes) | Senere |
| TM-4 | Telefonens "Marketing"-side (#85) er adskilt fra butikken og tager kun rene penge. "Plakater i byen" bliver i butikken. To nye reklamer: Udråber på torvet (30 lei, +15 % af pladserne fyldt) og Radiospot (80 lei, +35 %). Priser og tal er gæt (`MarketingTuning`). | Claudes valg (kan rettes) | Senere |
| TM-5 | En reklame gælder ét show: dagens, hvis "Start show" stadig er åben, ellers i morgens. Den bruges op af showet og forsvinder, når dagen slutter uden show (ingen refundering). Kun én reklame ad gangen. | Claudes valg (kan rettes) | Senere |
| TM-6 | Reklamens bonus lægges oven i ryets fyldningsgrad (aldrig over 100 %) og ændrer ikke ryet. Den hæver publikum og billetsalg, dermed også hvidvaskens loft, men ikke starthypen. | Claudes valg (kan rettes) | Senere |
| – | Hvad der betales med sorte og rene penge, og hvidvaskens loft og gebyr: besvaret i M4-1, M4-2 og M4-10. Hvad politibjørnen tager af pungen er M3-5. | Besluttet | Demo |
| ØK-1 | Tempo i Braila: et crew, der spiller godt (vellykkede shows, gode pakker af den rigtige blanding, alle kunder), har råd til alle opgraderinger i shoppen, lastbil niveau 2 og første afdrag omkring dag 6 (6 × 40 min ≈ 4 timer, Q35). Uden opgraderinger kan de rejse fra dag 4. Detaljer: `docs/economy.md`. (#84) | Besluttet (gæt) | Demo |
| ØK-2 | Første afdrag til baronen er 800 lei og betales med rene penge, så hvidvasken (K1) også betyder noget for gælden. (#84) | Besluttet (gæt) | Demo |
| ØK-3 | De nuværende priser beholdes, fordi de rammer ØK-1: shoppen 150/200/60/250 (×2)/300/40 lei, lastbil niveau 2 1.200 lei (LB-1), billetsalg 24 pladser × fyldning efter ry × 10 lei (fra milepæl 4, se HV-1; før 27 × 8 lei × (0,5 + score/100)), kunderne 30/40/35 lei pr. pakke (M3-T5). (#84) | Besluttet (gæt) | Demo |
| ØK-4 | Hvidvask-loftet (M4-1) begrænser ikke et godt crew: efter et vellykket show kan hele nattens salg vaskes. Loftet mærkes kun efter mislykkede shows. Natten giver 1–2 gange så meget som showets billetsalg (K1). (#84) | Besluttet (gæt) | Demo |
| ØK-5 | Pengetallene, der ikke hører til ét system (afdraget, hvidvask-loftet, måldagen), står i `BrailaEconomy`, og `EconomyProjection` regner en tur gennem Braila med spillets rigtige regler. Testene fejler, hvis en ændring gør Braila meget hurtigere eller langsommere. (#84) | Besluttet | Demo |
| ØK-6 | Sjovt at fejle (Søjle): et crew, der kæmper (mislykkede shows, dårlige pakker af forkert blanding, få salg), kan stadig rejse uden opgraderinger, ca. dag 8 og senest dag 10. (#84) | Besluttet (gæt) | Demo |
| HV-5 | Hvidvask efter showet: dagtavlen står i højre side ved siden af resultattavlen, og alle kan se den. Kun værten kan tage den (L, så musen bliver fri; V er lastbilens horn), flytte skyderen og trykke "Vask". Skyderen starter på det højeste beløb, går i trin af 10 lei, men toppen er præcis det, der må vaskes, så de sidste lei også kan komme med. Der er ét "Vask" pr. dag; resten af loftet forsvinder ved "Vask" eller når natten kommer. Slutter et show først efter mørkets frembrud, er loftet åbent til næste morgen. Loftets faktorer står i `BrailaEconomy` (M4-1). (#35) | Claudes valg (kan rettes) | Demo |
| HV-6 | Med billetsalget efter ry (HV-1) giver første show kun ca. 90 lei, så pacing-testen kræver nu, at dag 1 kan købe plakaterne (60 lei), ikke stigen. Et godt crew kan rejse dag 5 og har alt købt dag 7; et crew, der kæmper, kan rejse dag 9. Det er stadig inden for ØK-1 og ØK-6. Se `docs/economy.md`. (#35, #84) | Claudes valg (kan rettes) | Demo |
| MB-1 | Morgentavlen (milepæl 4, afsnit 3) kommer op hos alle ved daggry og viser nattens sorte penge, crewets nye erfaring, pungen, hvad der kræver omsorg i dag (trætte crewmedlemmer, løn, spillere i cellen) og de tre krav for at forlade Braila. Den blokerer ikke: den lukker med N, efter 45 sek, eller når en menu åbnes, og N åbner den igen når som helst. Spec'ens "værten trykker Ny dag" er droppet, så morgenen aldrig venter på værten. `MorningBoard`, `MorningReport`. | Claudes valg (kan rettes) | Demo |
| MB-2 | Nattens resultat måles på hver maskine ud fra det, der allerede synkes (pungens sorte penge og crewets erfaring ved skumring og daggry). Ingen ny netværksbesked. En spiller, der kom ind om natten, ser kun pungen. Tallet er nettoændringen, så indkøb, bøder og kaution trækkes fra. | Claudes valg (kan rettes) | Demo |
| MB-3 | Tavlen giver ét "næste skridt" mod at forlade Braila i denne rækkefølge: rejs, hvis alt er klaret; betal første afdrag, hvis der er rene penge nok; køb lastbil niveau 2, hvis der er rene penge nok; ellers hvor mange rene lei der mangler (og om de skal vaskes eller tjenes); til sidst den erfaring, crewet mangler. Afdraget kommer før lastbilen, fordi det er billigst. `BrailaNextStep`. | Claudes valg (kan rettes) | Demo |
| MB-4 | Morgentavlen vises ikke på dag 1 (introen står for den første morgen), ikke i finalen og ikke efter afrejsen. | Claudes valg (kan rettes) | Demo |
| – | Priser for leverandørkassen (M3-6), bjørnens bøde (M3-5), kaution (Q39) og crew-niveauer (#60) sættes, når de bygges, og lægges i `BrailaEconomy` og projektionen. | Åben | Demo |
| – | Priser for leverandørkassen (M3-6), bjørnens bøde (M3-5) og kaution (Q39) sættes, når de bygges, og lægges i `BrailaEconomy` og projektionen. | Åben | Demo |
| Q28 · Q37 | Salg fra lastbilen ved drop-off points i byen. Erstatter morgensalget. | Besluttet | Demo |
| Q38 | Crewet bemander stationerne. Rigtig artist på rigtig plads. | Besluttet | Demo |
| Q35 | Nattevagter gør crewet træt. Man kan sove og skippe natten. | Besluttet | Demo |
| Q35-sov | I co-op springes natten først over, når alle tilsluttede spillere sover (Z). Solo: med det samme. Claudes gæt i #7, ikke bekræftet. | Åben | Demo |
| GD-1 | Dyrk og tør (#37): plantekasserne og tørrestativet står i baglokalet (vestvæggen og nordvæggen), ikke på lastbilens lad, fordi lastbilen bevæger sig og stationerne er faste. Derfor findes "planterne vælter ved hårde sving" (milepæl 3, afsnit 4.1) ikke endnu. Claudes valg (kan rettes). Se `docs/milestone-3.md`, afsnit 4.1. | Besluttet (gæt) | Demo |
| GD-2 | Frø: en gratis frøbakke i baglokalet, fordi der ikke er nogen leverandørkasse (M3-6) endnu. Man tager ét frø ad gangen (en hånd, en ting). Kommer leverandørkassen, kan frøene flyttes dertil. Claudes valg (kan rettes). | Besluttet (gæt) | Demo |
| GD-3 | Tallene (`GrowTuning`): 4 plantekasser, 6 kroge. Plante 6 min vandet (uvandet halv fart), 3 bundter pr. høst, tørring 3 min, sprød efter 3 min mere (-20 kvalitet). Kvalitet af pleje: vandet i tide (første minut) 80, for sent 55, aldrig 40. Starttobakken fra hylden er 60. Claudes valg (kan rettes). | Besluttet (gæt) | Demo |
| GD-4 | Planter gror og blade tørrer kun, mens fabrikken er åben (om natten), ligesom resten af baglokalet. Vanding er ét E uden en kande i hånden, så man kan vande, mens man bærer et frø. Claudes valg (kan rettes). | Besluttet (gæt) | Demo |
| GD-5 | Crewet passer ikke planterne endnu (ikke trivielt: ingen post til det). Det kan komme som en ny crew-post senere. Claudes valg (kan rettes). | Åben | Senere |
| GD-6 | Starttobakken på hylden beholdes (M3-T1), så intet går i stykker. Hjemmedyrket tobak kommer aldrig tilbage på hylden (det ville flade kvaliteten ud til 60): man lægger den i blandeskålen eller på arbejdsbordet. Friske blade er ulovlige at bære, som tørret tobak. Claudes valg (kan rettes). | Besluttet (gæt) | Demo |
| Q33 | Troldmandsstøv (arbejdsnavn): hop højt, smeltende ansigt, bliv til bjørn, paranoia. | Besluttet | Demo |
| TS-1 | Én cigaret troldmandsstøv ruller én af fire effekter, vægtet (mega hop 3, smeltende ansigt 2, bjørn 2, paranoia 2). Værten ruller ved første cigaret i showet og synkroniserer. Tal i `WizardDustTuning`. Claudes valg (kan rettes), #41. | Besluttet | Demo |
| TS-2 | Effekten varer et stykke tid (mega hop 90 s, smeltende ansigt 75 s, bjørn 60 s, paranoia 75 s) og ruller ikke igen af samme pakke. Før var højt hop hele showet. Claudes valg (kan rettes), #41. | Besluttet | Demo |
| TS-3 | Smeltende ansigt: hovedet klemmes sammen, ansigtet glider ned og hudfarvede dråber løber af hagen. Alle ser det. Claudes valg (kan rettes), #41. | Besluttet | Demo |
| TS-4 | Bjørn: en brun grey-box-bjørn erstatter kroppen for alle, 1,5 gange større og 30 % langsommere. Politibjørnen tror, du er en kollega, og ser dig ikke (selv med ulovlige varer). Claudes valg (kan rettes), #41. | Besluttet | Demo |
| TS-5 | Paranoia: kun for spilleren selv. Falske sirener, blå/røde skygger i skærmkanten og hviskende tekst. Ingen straf i spillet. Claudes valg (kan rettes), #41. | Besluttet | Demo |
| TS-6 | Effekterne virker kun på scenen og i prep room. Der er ingen ryge-handling om natten endnu, så troldmandsstøv kan ikke ryges i baglokalet. Kommer, når natten får en ryge-handling. Claudes valg (kan rettes), #41. | Åben | Demo |
| UD-1 | Rullemaskine (#38): en ny station ved siden af rullebordet, købt én gang i telefonshoppen (450 lei). Den ruller af blandingen på rullebordet: et tryk giver én cigaret med det samme (2 s før næste tryk), uden minigame og uden at papiret rives. Kvaliteten er jævn men begrænset: aldrig under 50 og aldrig over 75, og kun blandingen tæller, ikke hænderne. Tal i `ExpansionTuning`. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| UD-2 | Crew kan stå ved rullemaskinen som en tredje post: de er dobbelt så hurtige som ved rullebordet og ruller altid kvalitet 50 til 75, så selv Musen ikke ødelægger noget. Maskinen er ikke så god som en dygtig spiller (Stefan 90, eller et top-resultat), så håndrullet har stadig en grund. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| UD-3 | Større tørrestativ (#38): 220 lei, én gang. Fra 6 til 10 kroge, og bladene tørrer 25 % hurtigere. Det sprøde-tidspunkt følger med (samme tid efter, at de er tørre). Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| UD-4 | Alle tre udvidelser købes med rene penge, ligesom resten af shoppen (M4-2): telefonshoppen kan kun tage rene penge, og at lave en sort-penge-køber til tre ting var mere end opgaven. De kan senere flyttes til cash-only hos en lyssky type. De tæller ikke med i "køb alt"-målet for Braila (`ShopItemKind.Expansion`), for de er valgfrie. Priser: rullemaskine 450, tørrestativ 220, hemmeligt rum 350. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| UD-5 | Hemmeligt rum (#38): 350 lei, én gang. En skjult luge i baglokalets nordøstlige hjørne med plads til 4 pakker (kun pakker). E med en pakke i hånden skjuler den, E med tomme hænder tager den sidst skjulte. Politibjørnen kigger ikke i baglokalet i dag, den tager kun det, man bærer (PB-3), så pakkerne er altid i sikkerhed der, og over natten og dagen. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| UD-6 | Hemmeligt rum giver også en lille lettelse ved en fangst: bøden er 15 % af de sorte penge i stedet for 20 % (`ExpansionTuning.SecretRoomFinePercent`, `PoliceRules.FinePercentFor`). Det er den eneste ændring i politiets regler. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| K6 | Primært cigaretter, måske cigarer. Ingen snus, ingen stoffer. | Besluttet | – |
| CG-1 | Cigarer (#46) bygges nu, fordi ejeren bad om det. Cigarbænken er en engangsudvidelse i telefonshoppen (400 lei, rene penge, `ShopItemKind.Expansion`, ligesom UD-4), så Brailas tidlige økonomi er uændret, til den er købt, og den tæller ikke med i "køb alt"-målet. Tal i `CigarTuning`. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| CG-2 | En cigar rulles af ét tørret, hjemmedyrket blad fra tørrestativet (#37), ikke af en blanding fra skålen og ikke af starttobakken fra hylden (den er skåret til blanding). Et hjemmedyrket blad med præcis kvalitet 60 tæller som hyldetobak (samme regel som GD-6). Bænken står i baglokalets sydøstlige hjørne syd for døren og er skjult, til den er købt. `CigarBench`, `FactoryTarget.CigarBench`. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| CG-3 | Arbejdsgangen: læg bladet på bænken, rul det med tomme hænder i 6 tryk (2 s hvile mellem tryk, så mindst ca. 10 s), og så ligger cigaren i pressen i 90 s (kun mens fabrikken er åben), før den kan tages. Alle spillere kan tage et tryk. Der er ingen crew-post ved bænken. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| CG-4 | Cigarens kvalitet er bladets kvalitet + 10 (højst 100): et helt blad uden blanding, der kan ødelægges. Ingen tilsætning, ingen minigame, og den falder ikke fra hinanden. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| CG-5 | Salg: drop-off-kunderne køber én cigar ad gangen for sorte penge, og en cigar bruger ét af kundens salg i nat (samme efterspørgsel som pakker). Pris = kundens grundpris × 1,5 × samme kvalitetsfaktor som en pakke; kundens ønske om blanding betyder intet. Én cigar er altså cirka en hel pakke værd, men tager ét blad i stedet for en blanding til ti cigaretter. Den tæller med i nattens indtjening, ikke i "pakker solgt". `SalePricing.CigarPrice`. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| CG-6 | Risiko: en cigar er ulovlig at bære som al anden tobak (`PoliceRules.IsIllegal`), og den kan kun være i hænderne eller på arbejdsbordet, ikke i pakkeholderen, lastbilens gemte kasse, det hemmelige rum eller showhylden. En fangst på vej til kunden koster derfor en hel pakkes værdi. Politiets regler er ellers uændrede. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| CG-7 | At ryge en cigar på scenen for en "stor røgsky"-bonus er ikke bygget, fordi det ville røre showhylden, `ShowParticipant` og pointene. Kan komme senere. Claudes valg (kan rettes) | Åben | Senere |
| – | Flere effekter og bedre navne på blandinger. | Åben | Senere |

### 04 Byen og vejen

| Ref | Beslutning | Status | Hvornår |
|---|---|---|---|
| K7 | Demoen er kun Braila. En ekstra by vurderes senere. | Besluttet | Demo |
| Q36 | Forlad Braila med lastbil niveau 2, crew niveau 3 og første afdrag. | Besluttet | Demo |
| LB-1 | Lastbil niveau 2 købes i telefonshoppen for rene penge, ca. 1.200 lei (prisen er et gæt og tunes i #84). Én gang. Varen hedder "Lastbil niveau 2" i shoppen (`docs/phone-shop.md`). (Simon, 30. nov. 2026, #76) | Besluttet | Demo |
| LB-2 | Niveau 2 giver en større gemt kasse (6 → 12 pakker, 10 → 16 med "Større gemt kasse"), ca. 25 % højere topfart (ca. 40 → 50 km/t) og et nyt look: frisk rød maling og højere sider på ladet. "Større gemt kasse" følger med op. (Simon, 30. nov. 2026, #76) | Besluttet | Demo |
| LB-3 | Niveau 2 kræver kun pengene, ikke crew-niveau eller afdrag. Q36 tjekker de tre krav hver for sig. (Simon, 30. nov. 2026, #76) | Besluttet | Demo |
| LB-4 | Niveau 2 er det højeste i demoen. Koden kan have flere niveauer efter Braila. (Simon, 30. nov. 2026, #76) | Besluttet | Demo |
| TR-1 | Lastbilens maling er tre farver (tivoliblå, flaskegrøn, sennepsgul) à 120 rene lei i telefonshoppen, én gang hver. Har crewet flere, vinder den sidste farve på shoplisten. Maling vises som malet karrosseri og farvebånd på ladet og dørene og slår niveau 2-malingen. Claudes valg (kan rettes). (#79) | Besluttet (gæt) | Senere |
| TR-2 | Et håndmalet cirkusskilt på begge sider af lastbilen koster 90 rene lei, én gang. Kun udseende. Claudes valg (kan rettes). (#79) | Besluttet (gæt) | Senere |
| TR-3 | Lyskæde på ladet (små glødende pærer langs siderne og forkanten) koster 110 rene lei, én gang. Kun udseende. Claudes valg (kan rettes). (#79) | Besluttet (gæt) | Senere |
| TR-4 | Cirkushorn (80 rene lei, én gang) ændrer lyden af hornet (V) til en lille trompetfanfare for alle. Intet ændrer sig i spillet ud over lyden. Claudes valg (kan rettes). (#79) | Besluttet (gæt) | Senere |
| TR-5 | Lastbilen har et åbent, synligt lad til lovligt gods, adskilt fra den gemte kasse: 4 pladser på niveau 1 og 8 på niveau 2. Rullepapir lægges på og tages af med Y ved ladet (en bæret rullepapir pr. plads), og crewets stiger kører med af sig selv (en plads hver). Serveren ejer ladet. Claudes valg (kan rettes). (#79) | Besluttet (gæt) | Senere |
| TR-6 | Gods på ladet er altid lovligt: politibjørnen leder ikke efter det, intet kan konfiskeres derfra, og det tæller ikke med i salg. Hver læsning logges. Pyntekøb og lad ændrer ikke på den gemte kasse (Q28, M4-11). Claudes valg (kan rettes). (#79) | Besluttet (gæt) | Senere |
| Q35 | En dag er 20 minutter, en nat 20 minutter. | Besluttet | Demo |
| BR-1 | Crew-niveau (1–3 i Braila) er én fælles erfaring for hele crewet, ikke pr. spiller: 3 XP for et vellykket show, 1 XP for et mislykket (fails er indhold), 2 XP for en nat, hvor crewet solgte mindst én pakke. Niveau 2 ved 8 XP, niveau 3 ved 20 XP. Et godt crew når niveau 3 omkring dag 4, et crew der kæmper omkring dag 7, så crew-niveauet aldrig er det, der holder dem tilbage længst (ØK-1, ØK-6). Tal står i `CrewLevels` og testes i `BrailaProgressTests`. Claudes valg (kan rettes). (#60) | Besluttet (gæt) | Demo |
| BR-2 | Crew-niveau købes ikke i telefonshoppen og kan ikke tabes. Niveauet vises i telefonens side "Gæld og afrejse". Hvad hvert niveau giver ud over at åbne for afrejsen er ikke bestemt endnu. Claudes valg (kan rettes). (#60) | Besluttet (gæt) | Demo |
| BR-3 | Hele gælden til baronen er 20.000 lei (`BrailaEconomy.TotalDebtLei`), betalt i afdrag på 800 lei (ØK-2) by for by. Gælden vises altid i telefonen, også solo, som spillets ramme (K11). Claudes valg (kan rettes). (#5) | Besluttet (gæt) | Demo |
| BR-4 | I Braila kan kun første afdrag betales (af alle spillere, med rene penge fra den fælles pung). Når det er betalt, står knappen på "Betalt". Resten af gælden hører til de næste byer. Claudes valg (kan rettes). (#5) | Besluttet (gæt) | Demo |
| BR-5 | Kun værten kan trykke "Forlad Braila", og kun når lastbil niveau 2, crew niveau 3 og første afdrag alle er opfyldt (Q36, LB-3). Telefonen viser de tre krav med hver sin statuslinje på dansk. Claudes valg (kan rettes). (#6) | Besluttet (gæt) | Demo |
| BR-6 | Når værten forlader Braila, ser alle spillere en afslutningsskærm: "Tak for at spille demoen!" med dage, shows, natskift, crew- og lastbil-niveau og betalt gæld. Man kan blive i Braila lidt endnu eller afslutte spillet. Demoen slutter her (K7). Claudes valg (kan rettes). (#6) | Besluttet (gæt) | Demo |
| K14 · Q32 | Lommetyveri. Fanget af politibjørnen: mist inventory og penge, fængsel natten over. | Besluttet | Demo |
| Q39 | Vennerne kan betale kaution i co-op. | Besluttet | Demo |
| PB-1 | Politibjørnen (#52) patruljerer kun om natten en fast rute i gaderne uden for teltpladsen (syd-, øst- og vestgaden forbi drop-off points), går 3 m/s og ser 14 m. Den ser kun spillere til fods med tobak, blanding, cigaret eller pakke i hænderne, uden for teltpladsen og ikke i lastbilen. Rullepapir alene er lovligt. Pakker i den gemte kasse ses aldrig. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| PB-2 | Jagten: bjørnen cykler 6 m/s (hurtigere end gang, langsommere end sprint), fanger inden for 1,5 m og giver op efter 15 sek, ved 30 m afstand, hvis man smider varen, sætter sig i lastbilen eller løber ind på teltpladsen. Efter opgivelse ignorerer den alle i 3 sek. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| PB-3 | Fanget (#53): man mister det, man bærer, og 20 % af de sorte penge i den fælles pung (afrundet ned) som bøde. Man teleporteres til en grå celle langt uden for gården, kan ikke bevæge sig, men kan se sig omkring og sove. Cellen har et tralvindue; man ser ikke de andre derigennem endnu. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| PB-4 | Kaution (#54, Q39): enhver fri spiller kan betale 100 lei fra de sorte penge i den fælles pung (kontanter, jf. M4-2) for at løslade en ven med det samme (tast K eller knap). Rene penge bruges ikke. Er der ikke nok sorte penge, eller sidder betaleren selv inde, sker intet. Vennerne kan også lade en sidde eller sove natten væk. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| PB-5 | Løsladelse: den fangede kommer ud ved middag (halvvejs i dagfasen, 10 min) dagen efter fangsten, jf. M4-9. Fanget om dagen før middag: samme middag. Løsladte sættes uden for sydporten. Forlader en fanget spillet, glemmes vedkommende. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| PB-6 | En fanget spiller kan ikke vælge rolle i showet og får ingen rolle, når værten starter det (M4-9). Er alle spillere i fængsel, startes showet ikke; solo betyder det intet show. `PoliceJail.IsJailed(clientId)` er den statiske læsning. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| PB-7 | Udviklertaster i udviklerbuilds: F11 på værten lader bjørnen patruljere også om dagen, F12 fængsler eller løslader værten. Alle tal ligger i `PoliceTuning`. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| LT-1 | Lommetyveri (#51, K14): alle spillere, der ikke er optrædende, kan tage lommetyv fra publikum, også som dommer og før eller efter showet. Kun om dagen (om natten er der bjørn og fabrik), ikke fra fængslet og ikke fra lastbilen. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| LT-2 | Sådan gøres det: stil dig højst 1,4 m fra en publikumsplads og hold E i 1,6 s. Serveren afgør alt (tid på dagen, rolle, afstand, tilfældige tal). Udbyttet er 6–18 lei sorte penge i den fælles pung. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| LT-3 | Risiko og loft: chancen for at blive set er 10 % + 12 % for hvert forsøg, man har lavet i dag, og +40 % hvis publikummet ser mod en (man står foran, ikke bagved), højst 90 %. Højst 4 forsøg pr. spiller pr. dag, og en lomme kan kun tømmes én gang pr. dag. Højst ca. 72 lei pr. spiller pr. dag. Tallene ligger i `PickpocketTuning`. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| LT-4 | Set: tyveriet mislykkes, publikum råber "Tyv!" (alle ser linjen), showets hype falder 4 point hvis et show kører, og politibjørnen kaldes (`PoliceNetwork.ReportThief`): den dukker op lige uden for teltpladsens nærmeste kant, også om dagen, og jagter den eftersøgte, som teltpladsen ikke skjuler (25 s). Samme jagt, bøde og fængsel som ellers (PB-2, PB-3); lastbilen skjuler stadig. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| Q31 | Afgrænset by med ekstra huse og easter eggs. | Besluttet | Demo |
| EE-1 | Tre grå easter egg-huse (#50) står inde i tegnebogens gård, langs vest- og østkanten, så de ligger "i udkanten": Uglehuset, Knirkehuset og Spåkonens hus. Byen er ikke bygget ud endnu (#48), så de flyttes med. Hvert hus er en solid kasse uden indgang; belønningen er evnen. Man banker på med E ved døren (inden for 3 m, værten tjekker, hvor man står). Ingen tivoliboder (K14). (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| EE-2 | Uglehuset: døren åbner kun om natten. Om dagen er den låst med et skilt ("Åbent for ugler"). Om natten er den et oplyst hul. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| EE-3 | Knirkehuset: en skjult trykplade i jorden rundt om siden. Står en spiller på den i 2,5 sek, klikker kældelugen foran døren op, og den forbliver åben for hele crewet resten af sessionen. Pladsen tømmes dobbelt så hurtigt, når ingen står på den. Hver spiller henter derefter sin egen belønning ved lugen. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| EE-4 | Spåkonens hus: hun vil se en pakke cigaretter af topkvalitet (kvalitet 70 eller mere, samme grænse som showets "topkvalitet"). Pakken skal være i hænderne. Hun beholder den, og man får en legendarisk evne. Forkert ting eller for dårlig pakke koster intet. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| EE-5 | Hvert hus giver hver spiller sin legendariske evne én gang pr. session (`AbilitySource.EasterEgg`, Q40). Kun værten bestemmer; svaret på dansk sendes til spilleren. Forlader en spiller sessionen, glemmes vedkommendes hentninger. Puljen har kun 2 legendariske evner, så det tredje hus kan give en evne, man har. Er inventoryet fuldt, gælder byttereglen EV-2. Alle tal ligger i `EasterEggTuning`. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| Q32 | Fængslets NPC'er, face tattoos og prank-evner. | Besluttet | Senere |
| FG-1 | To grå cellekammerater står i politicellen (#55): Gamle Grigore ved tralvinduet og tatovøren Mira ved køjens fodende. De er bygget af samme grå figur som spillerne (`CharacterAvatar`), står stille og har ingen kollision. Hver maskine bygger dem selv. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Senere |
| FG-2 | Kun en fængslet spiller kan tale med dem: kig mod en af dem (inden for 50°) og tryk E inden for 2,6 m. Man står fast midt i cellen (PB-3), så begge kan nås derfra. Værten tjekker, at afsenderen sidder i fængsel og står tæt nok på (plus 1 m slæk), ligesom ved easter egg-husene. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Senere |
| FG-3 | Hver cellekammerat giver hver spiller én ting pr. fængselsophold (ikke pr. session). Opholdet slutter ved middag, ved kaution eller når spilleren forlader spillet. Grigore lærer én en legendarisk evne (`AbilitySource.Jail`, Q40). Fængslet koster allerede varer, bøde og showet, så en evne pr. ophold er en trøst og ikke en genvej. Er inventoryet fuldt, gælder byttereglen EV-2. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Senere |
| FG-4 | Mira giver en ansigtstatovering, som hun selv vælger blandt fem grå designs (tåre, tre prikker, stjerne på kinden, anker, lyn), aldrig den man allerede har. Altid mørkt blæk. Den ligger i den sidste ledige byte i `AppearanceExtras`; gemmeformat 3 gemte allerede alle 64 bit, så formatet er uændret, og gamle gemte udseender har ingen tatovering. Værten sender den med den eksisterende udseende-besked. (Claudes valg, kan rettes) | Besluttet (bygget) | Senere |
| FG-5 | Tatoveringen er permanent: den gemmes med resten af udseendet og følger med til næste session. I omklædningen kan man kun fjerne den (for altid), ikke vælge en ny; færdige figurer, "Tilfældig" og "Nulstil" beholder den. Værten husker, hvilken tatovering hver spiller må bære (den man kom med, eller den Mira gav, `FaceTattooLedger`) og viser alt andet som ingen. (Claudes valg, kan rettes) | Besluttet (bygget) | Senere |
| FG-6 | Når man bliver smidt ind, siger en af dem efter 3 sek. en kort engelsk velkomstreplik (kun for den fængslede); svarene ved E er også engelske (CH-1). Prank-evner (#73) er ikke koblet på endnu: Grigore kan senere lære en prank efter id, når evnesystemet kan give en bestemt evne. Alle tal ligger i `CellmateTuning`, teksterne i `CellmateTexts`. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Senere |
| K3 | Vejen: kør selv 2–5 min, cutscene, 2 min ind i ny by. | Besluttet | Senere |
| VJ-1 | Vejen (#80) har fire trin: kør ud af Braila ad en lang lige grå vej (1800 m, ca. 2,5 min med topfart, højst 5 min), en cutscene på 24 sek. med bjælker og fire tekstkort om vejen og baronen, kør ind i næste by (1300 m, ca. 2 min, højst 3 min) og en ankomstplade i 10 sek. ("Næste by kommer efter demoen"). Vejene bygges i kode langt fra gården; lastbilen og alle på den flyttes derhen. Alle tal ligger i `RoadTripTuning`. (Claudes valg, kan rettes) | Besluttet (bygget, tal er gæt) | Senere |
| VJ-2 | Turen starter, når værten trykker "Forlad Braila" (kravene fra Q36 er opfyldt) og alle forbundne spillere sidder i lastbilen (én ved rattet, op til tre på ladet). Ellers starter den ikke, og værten får en dansk besked om hvorfor. En spiller i fængsel stopper også turen. (Claudes valg, kan rettes) | Besluttet (bygget) | Senere |
| VJ-3 | Hopper nogen af under turen, får de 2 sek. og bliver så sat tilbage på lastbilen af serveren (i førersædet, hvis det er ledigt, ellers på ladet). Man kan altså ikke gå fra turen, og at stige af (E) betyder i praksis "skift til førersædet", hvis det er ledigt. (Claudes valg, kan rettes) | Besluttet (bygget) | Senere |
| VJ-4 | Cutscenen er et ekstra kamera, der kredser om den stillestående lastbil, med sorte bjælker og fire danske tekstkort. Værten kan springe den over med Enter. Ingen ny kunst. (Claudes valg, kan rettes) | Besluttet (bygget) | Senere |
| VJ-5 | "Forlad Braila" starter turen først, når kontakten `RoadTrip.Enabled` er tændt (standard: tændt, logges ved start; `-noroadtrip` slukker). Slukket går værten direkte til demo-slutskærmen som før. Selve slutskærmen (#6) vises først, når turen er færdig. (Claudes valg, kan rettes) | Besluttet (bygget) | Senere |
| VJ-6 | Når ankomstpladen er væk, flyttes lastbilen og crewet tilbage til Braila, før slutskærmen kommer, så "Bliv i Braila lidt endnu" passer. Dag/nat-uret og politibjørnen kører videre under turen (ingen pause). (Claudes valg, kan rettes) | Besluttet (bygget) | Senere |
| K14 | Skåret: tivoliboder, toldkontrol og natlige raids. | Besluttet (skåret) | – |
| K8 | Byer og rute efter Braila. Et udkast til ruten er bygget som data (RU-1–RU-6), men antallet af byer (12 eller 10) og rækkefølgen venter stadig. | Venter | Senere |
| RU-1 | Rækkefølgen på touren i koden (`TourRoute.CreateTour`): Braila, Bukarest, Sofia, Beograd, Sarajevo, Venedig, Budapest, Wien, Prag, Krakow, Kaunas, Aarhus. Nordvest gennem Balkan, en afstikker til Venedig, op gennem Centraleuropa og færgen fra Litauen til finalen i Aarhus. Se `docs/cities.md`. Claudes forslag (kan rettes). | Besluttet (gæt) | Senere |
| RU-2 | Venedig er markeret som "måske" (`Optional`), fordi den ligger for sig selv på ruten; hvis touren skal ned på 10 byer (K8), er den den første, der ryger. Claudes forslag (kan rettes). | Besluttet (gæt) | Senere |
| RU-3 | Kun byer med `InDemo` kan spilles, og kun Braila har det (K7). Man rejser videre, når byens krav er opfyldt (Q35) og næste by kan spilles; i demoen slutter det derfor med afslutningsskærmen (BR-6), som nu siger "kørte mod Bukarest". Claudes valg (kan rettes). | Besluttet | Demo |
| RU-4 | Afstanden mellem byerne er luftlinjen gange 1,3 (vejfaktor), ca. 230 km fra Braila til Bukarest og ca. 5.700 km for hele turen. Tallet er klar til kørsel og benzin senere (K3). Telefonens side "Gæld og afrejse" viser næste stop med km og hele ruten (fold ud). Claudes valg (kan rettes). | Besluttet (gæt) | Demo |
| RU-5 | Hver by på ruten har en første palet og tåge i `CityPalette.For(id)` (AD2), fx Wien i Schönbrunn-gul og hvid med klar luft, Prag i røde tage og flodtåge, Aarhus i gule og røde mursten. Kun Braila bruges i demoen; de andre er gæt til at starte fra. Claudes forslag (kan rettes). | Besluttet (gæt) | Senere |
| RU-6 | Hver by får et vartegn, man kan se fra gården. Braila: et grå-klods-ur-tårn (Turnul cu Ceas) bag nordgaden, ca. 36 m højt, i byens palet, uden kollision (`BrailaLandmarks`). Claudes valg (kan rettes). | Besluttet (grey-box) | Demo |
| RY-1 | Hver by på touren har sit eget ry på 1–5 stjerner (#104), med de samme regler som i Braila (HV-2/M4-6: gennemsnittet af de sidste 3 shows, -0,5 for en dag uden show). Et show flytter kun ryet i den by, crewet står i, og en dag uden show koster kun i den by. Se `TownReputation`. Claudes valg (kan rettes) | Besluttet (bygget) | Senere |
| RY-2 | Rygtet rejser i forvejen: en ny by starter ikke på 1 stjerne, men på 1 + halvdelen af det, den sidste by lå over 1 (`CouplingTuning.WordOfMouthShare` = 0,5). Forlader man Braila på 5 stjerner, starter Bukarest på 3; et dårligt ry følger også med, men aldrig under 1. Rundet til tiendedele. Claudes valg (kan rettes) | Besluttet (gæt) | Senere |
| RY-3 | En by, man har forladt, husker ryet, som det var, da man kørte (det falder ikke, mens man er væk). Kommer man tilbage, gælder det gamle ry. Claudes valg (kan rettes) | Besluttet (bygget) | Senere |
| RY-4 | Dagtavlen viser "Reputation in <town>", og telefonens rute-liste viser ry og stjerner ud for hver by, crewet har spillet i. Demoen har kun Braila, så skiftet til en ny by (`RunState.ArriveIn`) kobles på, når næste by kan spilles (#102/#103). Claudes valg (kan rettes) | Besluttet (bygget) | Senere |

### 05 Crew og spillere

| Ref | Beslutning | Status | Hvornår |
|---|---|---|---|
| Q34 | Stefan Lazar, den skæggede dame, er første artist. | Besluttet | Demo |
| Q34 | Bjørn, tiger, mus, dværg, en meget overvægtig mand og en blind mand. | Besluttet | Senere |
| – | 14 nye artister godkendt, fx den blinde knivkaster og slangemennesket. | Besluttet | Senere |
| CR-1 | Demoens crew bygges op (#58, #59): det starter med Stefan alene (hun kommer med i introen, Q34). Musen, Den blinde mand og et nyt demo-medlem kan ansættes én gang hver; de dukker først op ved køjerne, når de er ansat, og kan ikke kaldes før. Højst 4 i crewet. Reglerne står i `CrewRoster`, og listen sendes til alle (også sene tilkomne) sammen med natstaten. Crew-niveauet (BR-1) er uændret og tæller ikke ansatte. Claudes valg (kan rettes) | Besluttet (bygget, gæt) | Demo |
| CR-2 | Ansættelse sker i telefonshoppen (sektionen "Ansæt crew") og kræver rene penge, som alt andet i shoppen (M4-2): Musen 120 lei (billig og ikke særlig god, Q34), Den blinde mand 350, Slangemennesket 450. Ansættelser tælles ikke med i "køb alt"-målet for Braila (`EconomyProjection`), for de er valgfrie. Tal står i `CrewRoster`. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| CR-3 | Demoens fjerde artist er slangemennesket (fra de 14 godkendte): 7 s pr. job og rul-kvalitet 50–75, altså hurtigere end den blinde mand men mere sjusket. Idé til hans rolle i showet: han folder sig gennem den brændende ring og ned i kufferten til finalen (bygges senere). Claudes valg (kan rettes) | Besluttet (gæt) | Demo |
| WG-1 | Crewet får løn i cigaretter (#36): hver morgen forventer hvert ansat crewmedlem en dagsløn. Lønnen tælles i "lønpoint" (Stefan 2, Musen 3, Den blinde mand 4, Slangemennesket 4), og de betales af værten med én knap eller tasten J. Reglerne står i `CrewWages` og `WagePayment`, alle tal i `WageTuning` (dotnet-testet i `CrewWagesTests`). Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| WG-2 | Gode cigaretter tæller ekstra: fra kvalitet 70 er en cigaret 2 point i stedet for 1 ("de kan lide det gode"). Claudes valg (kan rettes) | Besluttet (bygget, gæt) | Demo |
| WG-3 | Humør: betalt = glad. Ubetalt ved morgen nummer 1 og 2 i træk = sur (20 % langsommere, 8 point lavere kvalitet pr. cigaret, 50 % hurtigere træt ved en post, dansk brok). Fra 3 ubetalte morgener i træk strejker de og arbejder ikke, før de er betalt. Betaling virker med det samme. Første nat er alle glade, så ingen straffes, før de har haft en dag til at betale. Claudes valg (kan rettes) | Besluttet (bygget, gæt) | Demo |
| WG-4 | Brok på dansk pr. artist (sur og strejke) vises i lønpanelet og som "strejker: ingen løn" ved stationen. Claudes valg (kan rettes) | Besluttet (bygget) | Demo |
| WG-5 | Solo med kun Stefan skal være let: hendes løn er den mindste (2 point = 1 god eller 2 almindelige cigaretter), så en enkelt pakke på 10 betaler hende i flere dage. Nyansatte skylder løn fra dagen, de ansættes. Claudes valg (kan rettes) | Besluttet (bygget, gæt) | Demo |
| WG-6 | Lønnen tages kun fra færdige pakker på bagrummets arbejdsbord (ikke fra lastbilens skjulte kasse eller fra spillernes hænder), laveste kvalitet først, så de bedste pakker bliver til salg. En artist betales kun, hvis pakkerne dækker hele lønnen, og der betales i rækkefølge Stefan, Musen, Den blinde mand, Slangemennesket. Brudte pakker bliver til en mindre pakke. Claudes valg (kan rettes) | Besluttet (bygget, gæt) | Demo |
| WG-7 | Lønpanelet (`WagePanel`) står til venstre om dagen hos alle spillere og viser skyldig løn, humør og brok; kun værten kan betale (knap "Betal lønnen" eller J). Tilstanden (ubetalte morgener og hvem der er betalt) ligger sidst i bagrummets state-besked. Dagtavlen (hvidvask) er uændret. Claudes valg (kan rettes) | Besluttet (bygget) | Demo |
| AR-1 | De senere artister (#62–#65) kommer med som `CrewId.Bear`, `Tiger`, `Dwarf`, `FatMan` (id 4–7, lagt til sidst, så maskerne stadig er én byte). Crewet må nu være **6** inkl. Stefan (`ArtistTuning.MaxCrew`, før 4): der er 8 artister, så man vælger 5. De får en ekstra række køjer i bagrummet og hver sit grå-klods-look i `CrewView`. Alle tal står i `ArtistTuning` (dotnet-testet i `CrewArtistTests`). Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Senere |
| AR-2 | De nye artister ansættes i telefonshoppen som de andre (rene penge, én gang) og koster mere end demo-crewet (500–700 lei mod 120–450), så de kommer senere i et run; der er ingen by-lås. De tæller ikke med i Brailas "køb alt"-mål (som CR-2). Bjørnen (#62): 3,5 s pr. job (hurtigst) men rul-kvalitet 15–55 (mange falder fra hinanden), 650 lei, løn 5 point. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Senere |
| AR-3 | Tigeren (#63) kan følge en spiller, men bemander aldrig en station. Den vogter cirkuset: så længe den er ansat og ikke strejker, ser politibjørnen kun 10 m i stedet for 14 m (`PoliceRules.SightRange`). Én lille effekt; den jager ikke bjørnen væk. 700 lei, løn 5. Claudes valg (kan rettes) | Besluttet (bygget, gæt) | Senere |
| AR-4 | Dværgen (#64) er en jævn arbejder (8 s, kvalitet 55–80), men kravler ind i rullemaskinen og klarer sine job dér på 60 % af den normale crew-tid. Der er intet crew-job ved det hemmelige rum, så det blev maskinen. 550 lei, løn 3. Claudes valg (kan rettes) | Besluttet (bygget, gæt) | Senere |
| AR-5 | Den meget overvægtige mand (#65) er langsom (15 s, kvalitet 50–75) og bliver dobbelt så hurtigt træt ved en station. Issuet siger, at han kun kan sidde på scenen og være tyk; om natten kan han stadig arbejde (langsomt), og hans scene-rolle kommer gennem talentet (AR-7). 500 lei, løn 3. Claudes valg (kan rettes) | Besluttet (bygget, gæt) | Senere |
| AR-6 | Den blinde mand bærer aldrig varer ud i lastbilen (#66, Q38). Der findes endnu intet crew-job, der bærer varer til lastbilen, så det står som regel i `CrewDefinition.CanCarryToTruck` (falsk kun for ham), som sådan et job skal spørge først. Claudes valg (kan rettes) | Besluttet (regel, testet) | Senere |
| AR-7 | Skjulte talenter (#61, Q42): hver svag artist har ét talent med én betingelse, låses op én gang pr. session og kun når han er ansat. Den tykke mand bliver **publikums favorit**, når en blanding i topkvalitet ryges på scenen, mens han er i crewet: +6 hype ved starten af hvert show (og med det samme). Den blinde mand får **guldnæse** efter 25 håndrullede cigaretter, der holder: +12 kvalitet på dem. Dværgen bliver **utrættelig** efter 40 job: bliver halvt så hurtigt træt. Reglerne står i `CrewTalents`. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Senere |
| AR-8 | Talenterne sendes som én byte til sidst i bagrummets state-besked (en bit pr. artist; tælleren bliver på værten). Før oplåsning viser crew-prompten og telefonshoppen (under den ansatte artist) et vink, "Hidden talent: ?", bagefter talentet og dets effekt. Ny tekst er på engelsk (CH-1). Talenter gemmes ikke mellem sessioner endnu. Claudes valg (kan rettes) | Besluttet (bygget) | Senere |
| Q42 | Svage artister har et skjult talent, der låses op senere. | Besluttet | – |
| Q30 | Alle starter ens og kan customizes med simple sliders. | Besluttet | Demo |
| Q31 | Evner i et inventory med 12 pladser: common, rare, legendary. | Besluttet | Demo |
| Q40 | Common fra NPC-snak, rare fra leveringer, legendary fra easter eggs og fængslet. | Besluttet | – |
| EV-1 | Evne-menuen er et gitter med 12 pladser (4 × 3), man åbner ved at holde X (D-pad op; V er lastbilens horn). Peg på en evne og slip X for at bruge den, eller klik. Musen er fri, mens menuen er åben. Hver spiller har sit eget inventory, og kun værten bestemmer. | Claudes valg (kan rettes) | Demo |
| EV-2 | Er inventoryet fuldt, når en ny evne kommer, venter den som et tilbud: spilleren klikker en plads for at bytte, eller smider den nye væk. Kun ét tilbud ad gangen; kommer et nyt, mens et venter, går det tabt. | Claudes valg (kan rettes) | Demo |
| EV-3 | Rarity-regel: en ny evne må kun bytte en evne af samme eller lavere rarity ud, så en legendary aldrig tabes ved en fejl. | Claudes valg (kan rettes) | Demo |
| EV-4 | Demo-puljen er 9 evner: 4 common (røgring, højt fløjt, jonglering, ekstra langt hop), 3 rare (maveplasker, sleske ord, håndstandstrick) og 2 legendary (røgsky-forsvinding, grande finale). Man kan få den samme evne to gange (egen plads og egen nedkøling), men evner, man ikke har, trækkes først. | Claudes valg (kan rettes) | Demo |
| EV-5 | Levering giver en rare evne med 12 % chance pr. vellykket salg ved et afleveringspunkt (til sælgeren). NPC-snak, easter egg-huse og fængslet har ingen kilde endnu og har udviklertaster på værten (F5, F6, F7; kun i debug-builds). (NPC-snak har fået sin kilde i NA-1–NA-5; F5 virker stadig til test.) | Claudes valg (kan rettes) | Demo |
| EV-6 | Evner har nedkøling efter rarity (30 / 90 / 180 s) og virker i 20–45 s. Bruges samme evne igen, forlænges effekten i stedet for at lægge sig oven på. Alle tal står i `AbilityTuning`. | Claudes valg (kan rettes) | Demo |
| EV-7 | Evner med effekt på show, hop eller politi læses gennem statiske forespørgsler i `AbilityEffectQuery` (show-bonus, publikums-latter, hop-højde, politibjørn blind), så andre systemer selv kan koble på senere. Kun to ting er koblet: sleske ord hæver salgsprisen, og det høje fløjt vækker sovende crew. | Claudes valg (kan rettes) | Demo |
| PK-1 | Numre (pranks, #73) er tre nye evner i den samme pulje: "Smoke in the eyes" (almindelig, skærmen bliver grå af røg i 6 s), "Jelly legs" (almindelig, man går med 55 % fart og vakler i 6 s) og "Upside down" (sjælden, verden vendes på hovedet i 5 s, issuets eksempel). De gives som andre evner efter rarity (Q40), så fængslet (#55) kan give dem senere. Effekten rammer målet, ikke den der bruger evnen, og ændrer ikke penge, point eller hype. Tal i `PrankTuning`. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Senere |
| PK-2 | Man sigter med kameraet: nummeret rammer den nærmeste anden spiller inden for 8 m og 30° til hver side foran én. Står der ingen, får man det at vide, og evnen bruges ikke (ingen nedkøling). Værten finder målet. Se `PrankRules.TryPickTarget`. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Senere |
| PK-3 | Lobby-indstillingen "Pranks" har tre valg: Off, Not during shows (standard) og Always, even in the show. "Under show" er fra prep room til resultattavlen. Værten skifter i Esc-menuen, valget huskes på værtens maskine til næste spil, og de andre ser det men kan ikke ændre det. Claudes valg (kan rettes) | Besluttet (bygget) | Senere |
| PK-4 | Man kan ikke lave numre med en spiller i fængslet eller med den, der kører lastbilen. Passagerer på ladet kan godt rammes. Claudes valg (kan rettes) | Besluttet (bygget) | Senere |
| PK-5 | Samme nummer igen på samme spiller forlænger det i stedet for at lægge sig ovenpå (som EV-6). Alle ser en linje som "Player 1 pranked you: Jelly legs!" (engelsk, CH-1). Sene spillere får de numre, der kører, med. F8 giver værten de tre numre i debug-builds. Claudes valg (kan rettes) | Besluttet (bygget) | Senere |
| NA-1 | Unikke evner fra byens NPC'er (#74, K14): tre grå bybo i Braila står i den sydlige halvdel af gården mellem spawn og sydmuren, fri af kasser, rampe, lejr og afleveringspunkter: Vasile the fisherman (fiskestang og spand), Rodica the baker (kurv med covrigi) og old Petru, the accordion player. De er bygget af primitiver i kode med øjne og næse (CH-10), har en solid krop og vender sig mod den lokale spiller inden for 5 m. Kun om dagen; om natten er de gået hjem og vises ikke. Byen er ikke bygget ud endnu (#48), så de flyttes med. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| NA-2 | Hver by har én "byens NPC" fra `TourCity.Npc`. Brailas er Stefan Lazar, som allerede er crew fra introen, så gamle Petru harmonikaspilleren står i hendes sted som Brailas NPC (`TownsfolkCatalog.TryGetTownNpc`). Kan rettes, hvis Stefan selv skal give byens evne. Claudes valg (kan rettes) | Besluttet (bygget) | Demo |
| NA-3 | Byens NPC giver en byunik evne i stedet for en almindelig: "Braila charm" (rare-rarity, så byttereglen EV-3 beskytter den; 90 s nedkøling; +10 % salgspris i 45 s, en lille fætter til sleske ord; deler effekt-plads med sleske ord, så den sidst brugte gælder, EV-6). Én gang pr. spiller pr. session. Byunikke evner har en by (`AbilityDefinition.TownId`) og kommer aldrig i de tilfældige puljer (`AbilityCatalog.PoolOf`), så hverken NPC-snak, levering eller F5 kan give dem. Kataloget er kun udvidet bagtil. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| NA-4 | Man taler med E inden for 2,5 m; værten tjekker, hvor spilleren står (+1,5 m slæk), og tiden på dagen. En almindelig bybo giver den, der taler, én common evne (`AbilitySource.NpcTalk`) én gang pr. ingame-dag pr. bybo, så tre bybo giver op til tre evner om dagen. Svaret og evnen går kun til den spiller, så evnerne bliver personlige: det, én har, har de andre ikke (K14). Er alle pladser fulde, og venter der allerede et tilbud (EV-2), gives intet, og intet bruges op. Forlader en spiller sessionen, glemmes vedkommendes samtaler. Claudes valg (kan rettes) | Besluttet (bygget, tal er gæt) | Demo |
| NA-5 | Al tekst er engelsk (CH-1): hver bybo har navn, to snak-replikker, der skifter fra dag til dag, og en gave-replik (`TownsfolkTexts`). Beskeden "New ability: ..." er nu også engelsk (`AbilityTexts`). Alle tal står i `TownsfolkTuning` og `AbilityTuning.BrailaCharmSalesBonus`. F5 virker stadig til test i debug-builds. Claudes valg (kan rettes) | Besluttet (bygget) | Demo |
| CC-1 | Karakteren kan customizes med 8 sliders (vægt, hovedbredde, næse, øjne, øjenafstand, bryn trist–vred, mund, ører) og 4 valg (hudfarve, hår, hårfarve, skæg). Ikke dybere end det. Alle starter ens (Q30). | Besluttet (grey-box) | Demo |
| CC-2 | Omklædningen åbnes med O hvor som helst i spillet, og kameraet vender, så man ser sig selv. Den flytter ind i prep room og omklædningsrummet sammen med ansigtsmaling (M2-6). | Besluttet (grey-box) | Demo |
| CC-3 | Hver spiller vælger selv sit udseende; værten deler det med alle, også dem der joiner senere. Udseendet gemmes lokalt mellem sessioner. Trøjen har spillerens farve, så man kan kende hinanden. | Besluttet (grey-box) | Demo |
| CC-4 | Sygdomsfølgerne (AD3) er et lag oven på udseendet med 16 trin pr. følge, og kun værten kan sætte dem. "Mega fed" kan gå ud over vægt-sliderens maks. Hvad der udløser dem, står i SY-1 til SY-6. | Besluttet (grey-box) | Demo |
| CC-5 | Mens spillet er grey-box, har omklædningen test-sliders for alle sygdomsfølger. De slås fra før demoen (`CharacterAppearanceNetwork.AllowSicknessTesting`). Test-sliderne lægges oven på det, reglerne giver (det stærkeste vinder), så de ikke slås med SY-reglerne. | Besluttet (grey-box) | Demo |
| FP-1 | Ansigtsmaling har seks valg i grå klodser: ingen, klovnehvid (hvidt ansigt, rød næse), trist pierrot (hvidt ansigt og en tåre), tigerstriber, tegnet overskæg og en stjerne om det ene øje. Hver har en farve at vælge mellem seks (rød, blå, sort, guld, grøn, lilla). Maling og farve sendes sammen med resten af udseendet (`AppearanceExtras`). Claudes valg (kan rettes). | Besluttet (grey-box) | Demo |
| FP-2 | Kostume har fire valg: hverdag, direktørfrakke (guldknapper), stribet strongman og palietvest, med en hovedfarve af seks. Kostumet ligger ovenpå trøjen under skuldrene, så spillerfarven stadig ses ved halsen (CC-3). Claudes valg (kan rettes). | Besluttet (grey-box) | Demo |
| FP-3 | Gamle gemte udseender indlæses uændret uden maling og i hverdagstøj (gemmeformat 2 er 1 plus et ekstra tal). Claudes valg (kan rettes). | Besluttet (grey-box) | Demo |
| FP-4 | Omklædningsrummet er et hjørne i prep room (sydvest) med et spejl; E ved spejlet åbner omklædningen på fanen Ansigtsmaling. Omklædningen har tre faner: Udseende, Ansigtsmaling og Kostume. Claudes valg (kan rettes). | Besluttet (grey-box) | Demo |
| FP-5 | O virker stadig hvor som helst (CC-2), så man kan teste uden at gå til prep room. Før demoen kan O begrænses til prep room og omklædningsrummet. Claudes valg (kan rettes). | Besluttet (grey-box) | Demo |
| FP-6 | Åben idé: en lille første-entré-hype for optrædende med ansigtsmaling eller kostume (`AppearanceExtras.IsDressedUp`, tal i `ChangingRoomTuning.DressedUpEntranceHype`). Ikke koblet på showet endnu, fordi det kræver en ændring i `ShowDirector`. Claudes valg (kan rettes). | Åben | Demo |
| CU-1 | Flere valg i omklædningen: 8 frisurer (nye: krøllet, knold, glatkæmmet, hestehale), 6 skæg (nye: cirkusoverskæg, fipskæg, bakkenbarter), 9 hårfarver (nye: hvid, pink, blå, grøn) og 7 hudfarver (nye: rosa, oliven). Nye valg lægges altid bagest, så gemte udseender beholder deres betydning. Udvider CC-1. Claudes valg (kan rettes). | Besluttet (grey-box) | Demo |
| CU-2 | Ny plads til hat og tilbehør. Hatte: ingen, høj hat, bowlerhat, fez, klovnehat, kasket, strikhue, papirkrone, med en farve af otte. Tilbehør: intet, monokel, runde briller, øjenklap, butterfly, halstørklæde, guldørering. Butterfly og halstørklæde får kostumets farve (eller hattens i hverdagstøj), så der ikke kommer endnu en farverække. Kun cirkushatte (høj hat, fez, klovnehat, papirkrone) tæller som "klædt ud" (FP-6). En hat skjuler hanekam og knold. Claudes valg (kan rettes). | Besluttet (grey-box) | Demo |
| CU-3 | Tre nye kostumer (klovnedragt med pompomknapper og pibekrave, akrobattrikot med guldskærf og bælte, tryllekappe med høj krave) og tre nye ansigtsmalinger (harlekin-ruder, dødningehoved, røde kinder). Accentpaletten går fra seks til otte farver (+ hvid, brun). Udvider FP-1 og FP-2. Claudes valg (kan rettes). | Besluttet (grey-box) | Demo |
| CU-4 | Seks færdige figurer øverst i omklædningen (Direktøren, Klovnen, Den stærke mand, Tryllekunstneren, Akrobaten, Sømanden). Et klik erstatter hele udseendet, og man kan rette videre bagefter. Claudes valg (kan rettes). | Besluttet (grey-box) | Demo |
| CU-5 | Omklædningen har nu fem faner: Ansigt (figurer og sliders), Hår og hud, Maling, Kostume, Hat og pynt. Spejlet åbner stadig på Maling (FP-4). Mens omklædningen er åben, kan man hverken gå eller dreje kameraet, uanset musens tilstand. Claudes valg (kan rettes). | Besluttet (grey-box) | Demo |
| CU-6 | Gemmeformat 3: maling, kostume, hat og tilbehør ligger i ét 64-bit tal (de fire gamle bytes uændrede nederst). Format 1 og 2 indlæses stadig. Netværksbeskeden for udseende er 4 bytes større, så alle spillere skal køre samme build. Claudes valg (kan rettes). | Besluttet (grey-box) | Demo |

### 06 Look og teknik

| Ref | Beslutning | Status | Hvornår |
|---|---|---|---|
| K12 | Grubby charm i low-poly med bløde kanter og varmt lys. Aldrig 8- eller 16-bit. | Besluttet | – |
| K13 | Realistisk rygning med komiske konsekvenser. | Besluttet | – |
| Teknik | Unity med Netcode for GameObjects, direkte IP nu, Steam senere. | Besluttet | – |
| Teknik | Unity 6.6 (6000.6.11f1), som repoet og CI kører. Ikke 6.3 LTS. | Besluttet | – |
| Teknik | CI (Simon, 30. nov. 2026): motorfri spillogik ligger i `CircusGame.Logic` (`Assets/Scripts/Logic`) og testes med almindelig `dotnet test` uden Unity og licens. Det er testkravet for PR'er ind i `dev`. Unity-tests og Windows-build kører kun for PR'er ind i `main`, pushes til `main` og manuelle kørsler, og de står i kø, så de ikke slås om licensen. Se AGENTS.md. | Besluttet | – |
| AD1 | Art direction inden for K12: retning A "Braila i støv" (malerisk low-poly) med lån fra C (alt 2D i plakatstil: UI, telefon, plakater, Steam-capsule). B "Gummi og ler" er valgt fra. Se `docs/art-direction.md` og https://claude.ai/artifact/9dYq8TQp9xP8nr8aS1ib8Y. Spillet forbliver grey-box til looperne er sjove; stilen skal være klar til M5. | Besluttet | Demo |
| AD2 | Hver by får sin egen palet og sit eget lys. | Besluttet | – |
| AD3 | Rygningen vises realistisk, med synlige, komiske sygdomsfølger som slapstick: skæve ansigter, grøn i hovedet, hosteanfald med røgsky, rystende hænder, rød hævet næse, hæs stemme, tand der falder ud, sved, blod fra øjnene, man bliver mega fed og man skider over det hele. Se `docs/art-direction.md`. | Besluttet | – |
| SY-1 | Sygdomsfølgerne udløses af rygning. Hver spiller har en usynlig "belastning" (0–100), som hver cigaret hæver: +7 for en almindelig (showets pakke, én røgring = én cigaret), +12 for dårlig kvalitet (under 30), kun +4 for topkvalitet (80+) og +25 for en bad batch. Belastningen falder 1,5 pr. minut af sig selv. Se `SicknessModel` og `SicknessTuning`. | Besluttet (tal er gæt) | Demo |
| SY-2 | Følgerne kommer en efter en, efterhånden som belastningen stiger: hoste (fra 5), rød næse (15), sved (20), hæs stemme (25), rystende hænder (30), grøn i hovedet (40), skævt ansigt (50), fed (55), tanden falder ud (60), blod fra øjnene (70) og diarré (80). Når man sover til en ny dag, halveres belastningen; fedmen går kun ned om natten (til ca. 2/3), og tanden er væk resten af sessionen. | Besluttet (tal er gæt) | Demo |
| SY-3 | En bad batch rammer med det samme, uanset belastning: diarré i 45 sek, grøn, sved og hoste i op til 1 min og lidt blod fra øjnene i 20 sek. Nattens bad batch og blandinger røget i showet (M4-5) melder sig gennem `SicknessDirector.ReportSmoked(spiller, kvalitet)`; kvalitet 15 eller derunder er en bad batch. | Besluttet | Demo |
| SY-4 | Kæderygning (3 cigaretter på halvandet minut) giver et kort anfald: sved, grøn i hovedet og hoste i 10–20 sek. | Besluttet (tal er gæt) | Demo |
| SY-5 | Uheld i showet giver korte, passende følger: hoster man (holder røgen for længe), kommer en røgsky og lidt grønt; falder man eller lander dårligt, sidder ansigtet skævt og man sveder i 10 sek, og er man allerede storryger (belastning 40+), bløder øjnene også; bliver man ramt af en tomat eller flaske, får man rød, hævet næse. Uheld hæver ikke belastningen. | Besluttet | Demo |
| SY-6 | Følgerne har betydning i showet: rygerhoste gør, at man kun kan holde røgen ca. halvt så længe, før man hoster og fejler, og rystende hænder skubber røgringen op til 12 grader ved siden af, så Stefan er sværere at ramme. Spilleren får en kort tekst under sigtekornet, når en ny følge viser sig ("Dine øjne bløder!"). | Besluttet | Demo |
| SY-7 | Kun værten bestemmer, hvor syg man er; klienter melder intet selv. Showet melder røgringe og uheld til værtens `SicknessDirector`, som sender resultatet ud gennem `CharacterAppearanceNetwork.SetSickness`. Natsystemet behøver kun at kalde `ReportSmoked`. | Besluttet | Demo |
| GF-1 | Claudes valg (kan rettes): Fingrene bliver gulere, jo mere man ryger (#44). Hver spiller har en "nikotinbelægning" (0–100), som hver cigaret hæver: +1,8 for en almindelig eller dårlig, +1,3 for topkvalitet (80+). Omkring 60 cigaretter, altså næsten hele Braila-kapitlet på ca. 4 timer, gør fingrene helt gulbrune. Se `NicotineStainTuning` (nås som `SicknessTuning.Stain`). | Claudes valg (kan rettes) | Demo |
| GF-2 | Claudes valg (kan rettes): Belægningen er næsten permanent. Den falder kun 0,01 pr. minut (ca. 2,4 over et kapitel) og mister 3 % hver nat. Den er ikke en sygdom: ingen anfald, den går ikke væk af sig selv, og der er ingen sæbe eller vask. | Claudes valg (kan rettes) | Demo |
| GF-3 | Claudes valg (kan rettes): Værten ejer værdien og regner den i `SicknessModel`, der hvor `SicknessDirector.ReportSmoked` allerede melder hver cigaret. Den sendes i de 4 ubrugte bits efter følgerne i `SicknessState` (bit 44–47, 16 trin), så den følger med den eksisterende sygdomsbesked og kræver ingen ny. `IsHealthy` ignorerer den. | Claudes valg (kan rettes) | Demo |
| GF-4 | Claudes valg (kan rettes): Håndfarven går fra hudfarven (med evt. grøn sygdom) mod en gulbrun (`CharacterPalette.NicotineStain`), op til 85 % ved fuld belægning. Det er `CharacterLook.HandSkin`; ansigtet påvirkes ikke. | Claudes valg (kan rettes) | Demo |
| GF-5 | Claudes valg (kan rettes): Egne hænder (`FirstPersonHands`) og andre spilleres hænder (`CharacterRig` har nu sit eget hudmateriale til de to håndkugler) bruger `HandSkin`. Der er ingen enkelte fingerspidser, hele hånden farves. | Claudes valg (kan rettes) | Demo |
| GF-6 | Claudes valg (kan rettes): Tallene er gæt og skal tunes efter playtest, især hvor hurtigt det går (kapitel-længden afhænger af, hvor meget man ryger). | Claudes valg (kan rettes) | Demo |
| AD4 | Gratis CC0-assets (Kenney, Poly Haven, ambientCG) lægges oven på greyboxen som ren pynt: kun materialer og modeller skifter, alle collidere og gameplay-positioner bliver. Det hele styres fra `Assets/Resources/ArtLibrary.asset` og `Assets/Scripts/Runtime/Art/`. Se `docs/art-direction.md`, afsnittet "Gratis assets i spillet". | Besluttet (grey-box) | Demo |
| AD5 | Lastbilen er en cab-over-lastbil (Kenney "delivery-flat") med et langt træladslag med plankesider og ekstra baghjul. Farverne er støvede og falmede. | Besluttet (grey-box) | Demo |
| AD6 | Braila (AD2): tør, støvet mudderjord, hegn af rustent bølgeblik, savsmuldsmanege, en solnedgangs-HDRI om dagen og en nattehimmel om natten, varm støvdis som tåge og en ring af huse i bypaletten uden for hegnet. | Besluttet (grey-box) | Demo |
| UI-1 | Alle IMGUI-skærme (menu, HUD, telefon, omklædning) bruger ét fælles plakat-tema (`UiTheme`): mørke kort med tobaksgul kant, plakatrøde knapper, Rye til logoet, Alfa Slab One til store overskrifter, Oswald til knapper og IBM Plex Sans til brødtekst, plus Kenneys interface-lyde. Det er stadig IMGUI; rigtig uGUI/UI Toolkit kommer, når UI'et designes. | Besluttet (polish) | Demo |
| UI-2 | Loadingscreen i plakatstil med en brændende cigaret som fremskridtslinje og et tip, når man hoster, joiner eller skifter scene. Den vises mindst ca. 1 sekund og indtil ens spiller er spawnet, og kan annulleres, mens man forbinder. Lange teleports (fx ind i prep room) og respawn efter fald får en kort fade fra sort. | Besluttet (polish) | Demo |
| UI-3 | Pungen blinker grønt eller rødt med beløbet, når de fælles penge ændrer sig, og der kommer en lyd ved indtægt. | Besluttet (polish) | Demo |
| UI-4 | Når man tager noget op (vare i baglokalet, cigaretterne eller stigen i showet), kommer der en kort lyd og en lille tekst under sigtekornet, fx "Du har: Tørret tobak". Når man slipper, kommer en anden lyd. Rullebordet giver lyd for godt og dårligt resultat, og sweet spot vises som et grønt felt. | Besluttet (polish) | Demo |
| UI-5 | Indstillinger for lydstyrke, musefølsomhed (0,2x til 3x) og fuld skærm. De ligger i hovedmenuen (knappen Indstillinger) og i panelet øverst til venstre, når man trykker Esc i spillet. De gemmes på maskinen (PlayerPrefs) og deles ikke med de andre spillere. | Besluttet (polish) | Demo |
| UI-6 | Show-HUD i plakat-tema: tasterne vises som gule tast-mærker (fx [E] brug) i stedet for én lang sætning, statuspanelet har fase og tid som overskrift, sigtekornet er en lille prik, og slutskærmen er en plakat med stor slutscore, fem stjerner (Kenney-ikoner) og billetsalg i grønt, plus en lyd for succes eller fiasko. Skiltene i manegen bruger Oswald. | Besluttet (polish) | Demo |
| UI-7 | Telefon, omklædning og rullebord deler musen ordentligt: Esc lukker det åbne panel, musen låses kun igen, når intet andet panel er åbent, og telefon og omklædning kan ikke åbnes, mens man sover eller ruller. | Besluttet (polish) | Demo |
| UI-8 | Claudes valg (kan rettes): Loadingskærmen er en cirkusplakat (AD1 C-stil): plakat på papir med rød ramme, logo trykt i tre forskudte farver, rødt bånd med "I aften: <by>", solstråler der drejer bag den, guirlande-flag og spotlys, halvtone-prikker i kanten og støv i lyset. Baggrund, stråler og flag tager farverne fra byens palet (AD2, `CityPalette`), så hver by får sin egen loadingskærm. Nederst skifter et kort hvert 6. sekund mellem et tip og en komisk "advarsel" som på en cigaretpakke om rygesygdommene (AD3). Teksterne ligger i `LoadingLines` (Logic). Alt tegnes i kode, uden billedfiler. | Claudes valg (kan rettes) | Demo |
| UI-9 | Claudes valg (kan rettes), under CH-8: Alle interaktions-prompts tegnes ét sted (`InteractPrompt`): en gul tast-chip og et kort udsagnsord lige under sigtekornet, fx "[E] Take the ladder", med et lille navn over (fx "TRUCK", "DRYING RACK") og evt. en svag detaljelinje under (det der stod i parentes). Ingen tekstboks. Tekst uden tast vises som en svag hint-linje. Lange kontrol-lister (dommerbordet, kørsel) står stadig som tast-chips nederst. | Claudes valg (kan rettes) | Demo |
| UI-10 | Claudes valg (kan rettes), under CH-9: Hotbar nederst i midten med en "hænder"-plads (det man bærer: baglokale-ting, showpakken eller stigen, med ikon) og 6 hurtigpladser til de første 6 evner på tasterne 1-6. Under den står det man holder + "G: Drop", over den næste-skridt-hintet. I åbner en inventory-skærm med hænder, alle 12 evne-pladser (navn, sjældenhed, cooldown, beskrivelse) og crewets ting (penge, skjult kasse). X-hjulet findes stadig. Reglen om én ting i hænderne er uændret; en rigtig flerplads-taske kræver en designbeslutning. Ikonerne er tegnet i kode som pladsholdere. | Claudes valg (kan rettes) | Demo |
| UI-11 | Claudes valg (kan rettes), under CH-7: Spillet starter i borderless fuld skærm i skærmens egen opløsning. Indstillinger: visning (Borderless / Fullscreen / Windowed), opløsning og UI-størrelse (75-150 %). Alt+Enter skifter mellem fuld skærm og vindue, vinduet kan ændre størrelse, og HUD'en skalerer nu også ned i små vinduer (før kun op). To kopier på én PC til test: start med `-screen-fullscreen 0`. | Claudes valg (kan rettes) | Demo |
| UI-12 | Claudes valg (kan rettes): Panelet i øverste venstre hjørne er væk mens man spiller. Esc åbner en pausemenu i midten (Resume, indstillinger, Quit/Leave). FPS-tælleren er skjult som standard (F3 viser den). | Claudes valg (kan rettes) | Demo |
| PERF-1 | Claudes valg (kan rettes): Indstillingerne (UI-5) har nu grafik med fire forvalg, Lav, Mellem, Høj og Ultra. Høj er standard og svarer præcis til PC-indstillingen fra før, så intet ændrer sig, før man selv vælger. Lav: 75 % opløsning, skygger til 25 m med én kaskade og 1024 px, ingen bløde skygger eller skygger fra lamper. Mellem: fuld opløsning, skygger til 35 m, 2 kaskader og 1024 px. Ultra: 4x MSAA, skygger til 80 m i 4096 px og højere LOD. Gemmes på maskinen (PlayerPrefs) som de andre indstillinger. | Claudes valg (kan rettes) | Demo |
| PERF-2 | Claudes valg (kan rettes): En skyder for opløsning (50 til 100 % i trin af 5), som sænker 3D-billedets opløsning men ikke UI'ets. Når man vælger et forvalg, sættes skyderen til forvalgets værdi. | Claudes valg (kan rettes) | Demo |
| PERF-3 | Claudes valg (kan rettes): VSync er slået til som standard. Slår man det fra, kan man vælge et FPS-loft på 30, 60 (standard), 120, 144 eller intet loft. | Claudes valg (kan rettes) | Demo |
| PERF-4 | Grafikken ændres på en kopi af URP-indstillingen, der laves, når spillet starter, så projektets egen fil aldrig ændres (heller ikke i Editoren). Grå-boks-materialer med samme farve deles nu i stedet for at blive lavet på ny hver gang (bjørne, publikum, celle), så de ikke hober sig op i hukommelsen. | Besluttet (polish) | Demo |
| GFX-1 | Claudes valg (kan rettes): Billedets farvegrading følger døgnet glidende i stedet for at skifte på én gang: varm, mættet og med kraftig glød (bloom) ved solopgang og solnedgang, blødere ved middag, og kold og mørkere om natten med blå skygger og varme højlys, så lamper, gløder og spotlyset står ud. Tågen bliver en varm orange dis ved solnedgang og glider over i nattetågen. Byens palet farver graderingen en smule (AD2). Tallene står i `ScreenGradeValues` (Logic). | Claudes valg (kan rettes) | Demo |
| GFX-2 | Claudes valg (kan rettes): Svævende støvkorn i luften omkring spilleren ("Braila i støv"), tættest og mest gyldne i det lave sollys, tynde og blålige om natten. Antallet følger grafikforvalget: ingen på Lav, flest på Ultra. | Claudes valg (kan rettes) | Demo |
| GFX-3 | Claudes valg (kan rettes): Husene i byen uden for hegnet tænder varme vinduer ét efter ét i skumringen og slukker dem igen ved daggry. Omkring to tredjedele af vinduerne bliver tændt; resten forbliver mørke. Om dagen er vinduerne skjult. | Claudes valg (kan rettes) | Demo |
| GFX-4 | Claudes valg (kan rettes): Lejrbålet sender små gløder op, der danser i luften og lyser (bloom). | Claudes valg (kan rettes) | Demo |
| GFX-5 | Claudes valg (kan rettes): Lejrbålet kaster bløde, flakkende skygger om natten på grafikforvalgene Høj og Ultra. På Lav og Mellem er der ingen skygger fra bålet, så de forbliver billige. | Claudes valg (kan rettes) | Demo |
| GFX-6 | Claudes valg (kan rettes): Lastbilen tænder forlygter (varme lyskegler foran førerhuset) og røde baglygter i skumringen og slukker dem ved daggry. Lygterne følger tiden på døgnet, ikke om nogen kører. | Claudes valg (kan rettes) | Demo |
| GFX-7 | Claudes valg (kan rettes): Skridt på jord sparker en lille støvsky op (ikke på trægulve og ikke på grafikforvalget Lav). | Claudes valg (kan rettes) | Demo |
| GFX-8 | Claudes valg (kan rettes): Under showet (entré, nummer og finale) tændes en varm spotlampe under teltets top. Den lyser ned på manegen med en blød, støvet lyskegle og glider ind og ud på et sekund. | Claudes valg (kan rettes) | Demo |
| GFX-9 | Claudes valg (kan rettes): Hver fjerde hus i byen har tynd røg fra skorstenen (ikke på grafikforvalget Lav), og pærekæden over manegen blafrer en smule, som om den kører på en gammel generator. | Claudes valg (kan rettes) | Demo |
| GFX-10 | Claudes valg (kan rettes): Om natten flagrer små møl omkring pærekædens lys over manegen (ikke på grafikforvalget Lav). | Claudes valg (kan rettes) | Demo |
| GFX-11 | Claudes valg (kan rettes): Flagene på teltstængerne svajer og blafrer i en let vind med vindstød, lidt i utakt med hinanden. | Claudes valg (kan rettes) | Demo |
| GFX-12 | Claudes valg (kan rettes): Den gamle lastbil ryger fra udstødningen: en tynd pust i tomgang og en mørkere sky, der trækker efter den, når den kører. Slået fra på Lav. | Claudes valg (kan rettes) | Demo |
| GFX-13 | Claudes valg (kan rettes): Om natten ligger en svag, blålig dis lavt over pladsen omkring spilleren og bliver tættere, jo dybere natten er. Kun på Høj og Ultra. | Claudes valg (kan rettes) | Demo |
| GFX-14 | Claudes valg (kan rettes): Om dagen kredser en lille flok krager højt over pladsen; de flyver væk om natten. Slået fra på Lav. | Claudes valg (kan rettes) | Demo |
| GFX-15 | Claudes valg (kan rettes): Byens tændte vinduer blafrer svagt som petroleumslamper og gamle pærer, så byen ser beboet ud. | Claudes valg (kan rettes) | Demo |
| GFX-16 | Claudes valg (kan rettes): Lastbilens forlygter tegner en svag, synlig lyskegle i den støvede natteluft. | Claudes valg (kan rettes) | Demo |
| GFX-17 | Claudes valg (kan rettes), efter Peters playtest (NPC'er lignede ansigtsløse klatter): Publikum, crewet, kunderne og Stefan får ansigter (øjne med pupiller, bryn, næse, mund), hår, overskæg og hatte (bowler, kasket, tørklæde, fez) og stærkere plakatfarver på tøjet, så man kan kende dem fra hinanden. Grey-box indtil rigtige modeller (AD1). | Claudes valg (kan rettes) | Demo |
| GFX-18 | Claudes valg (kan rettes): Politibjørnen får ansigt (snude, næse, øjne med vrede bryn, indre ører), marineblå uniformsjakke med guldskilt og arme på cykelstyret, så den kan genkendes på afstand. | Claudes valg (kan rettes) | Demo |
| MP-1 | 4 spillere (#96): et show har højst 2 optrædende; resten er dommere (1 optrædende og 3 dommere er et gyldigt show). Man der slutter sig til midt i et show, ser til uden rolle til næste show. Claudes valg (kan rettes). | Besluttet (kan rettes) | Demo |
| MP-2 | Når en spiller forlader spillet, frigives alt det vedkommende holdt: lastbilsædet (føreren giver rattet tilbage til værten), crew-følgeren går i hvile, det bårne emne havner på arbejdsbordet, stigen falder, og natten springes over, hvis de resterende alle sover. Hvis værten går, slutter sessionen for alle. Se `docs/multiplayer-testing.md`. Claudes valg (kan rettes). | Besluttet (kan rettes) | Demo |
| LY-1 | Claudes valg (kan rettes): Lyd til lastbil, rygning og natfabrik (#101) laves som kode i stedet for lydfiler, ligesom showets stedfortræder-lyde, så der ingen nye binære filer er. Motorlyden følger fart og gas (højere tone og højere lyd, når den speeder op), og kører, så længe nogen sidder bag rattet, med en start- og en stop-lyd. Tallene står i `AudioTuning` og kan justeres på gehør. | Claudes valg (kan rettes) | Demo |
| LY-2 | Claudes valg (kan rettes): Håndbremse og hård opbremsning over gangfart giver dækvræl (bremser hårdere end 6 m/s² over 3 m/s). Det måles på lastbilens bevægelse, så alle hører det uden ekstra synk. | Claudes valg (kan rettes) | Demo |
| LY-3 | Claudes valg (kan rettes): Hornet er tasten V (fri tast), kun for føreren, og afspilles for alle spillere som 3D-lyd fra lastbilen. Værten tjekker, at afsenderen sidder bag rattet. Der er en lille pause på 0,4 sek mellem to dyt. | Claudes valg (kan rettes) | Demo |
| LY-4 | Claudes valg (kan rettes): Alle nye lyde er 3D (lineær aftagen), så man hører retning og afstand: lastbilen op til 60 m, rygning op til 25 m og fabrikken op til 30 m. Lastbilens dør (førersædet) og lad-bump (bagsædet) høres, når nogen stiger ind eller ud. Lydstyrken fra indstillingerne (UI-5) virker på dem alle uden mere kode. | Claudes valg (kan rettes) | Demo |
| LY-5 | Claudes valg (kan rettes): Rygning i showet: lighter-klik og knitren, mens man holder røgen inde (kun den, der ryger, hører det), udåndingen for hver røgring høres af alle fra stedet, den blæses, og lader man røgen blive for længe (over 85 % af bjælken), hoster man. | Claudes valg (kan rettes) | Demo |
| LY-6 | Claudes valg (kan rettes): Hoste fra sygdommen (SY-2) bruger de indspillede hostelyde, hvis der er nogen i `SicknessVfxAssets`, og ellers den hoste, der laves i kode. | Claudes valg (kan rettes) | Demo |
| LY-7 | Claudes valg (kan rettes): Natfabrikken lyder ved skift i fabrikkens tilstand: ske i blandeskålen (en skefuld eller tobak i skålen), papirraslen når noget rulles, smæk når en pakke bliver fuld eller taget, og dunk på arbejdsbordet, når noget lægges. Alle spillere hører det som 3D fra stationen. | Claudes valg (kan rettes) | Demo |
| LY-8 | Claudes valg (kan rettes): Kun hornet sendes over nettet. Resten ses ud fra tilstand, alle maskiner allerede har (lastbilens position og sæder, fabrikkens tilstand), så der ikke kommer nye beskeder eller ændringer i `ShowDirector`. | Claudes valg (kan rettes) | Demo |
| LY-9 | Showmusik (#99): proceduralt cirkusorgel (vals/march) indtil rigtig musik. En otte takters vals i C-dur (bas på 1, akkord på 2-3, melodi fra en fast nodetabel), lavet i kode og afspillet under indgang, nummer og finale. Toner ind og ud, spiller lidt hurtigere og får et lyst lag ved høj hype. Lydstyrken følger indstillingerne (UI-5). Tallene står i `AudioTuning`. | Besluttet (kan rettes) | Demo |
| Milepæl 1 | Skelet med 2 spillere over LAN/direkte IP og grå klodser. Netcode for GameObjects installeres her. 4 spillere kommer senere. | Besluttet | Demo |

### 07 Milepæle

Detaljer og begrundelser: `docs/milestone-1.md`, `docs/milestone-2.md` (afsnit 11) og
`docs/milestone-3.md` (afsnit 11) og `docs/milestone-4.md` (afsnit 11).

| Ref | Beslutning | Status | Hvornår |
|---|---|---|---|
| M1 | Milepæl 1 (gå rundt sammen over LAN/direkte IP) er færdig og testet med 2 spillere (#113). | Besluttet | Demo |
| M2-1 | Stefans første nummer er "Skæg og stige" (7 beats). "Ja, vi prøver." | Besluttet | Demo |
| M2-2 | Dommerne vægter en lille smule: deres gennemsnit flytter slutscoren højst ±5 point (tallet er et gæt). | Besluttet | Demo |
| M2-3 | Et show er succesfuldt ved slutscore mindst 67. | Besluttet | Demo |
| M2-4 | Højst 2 optrædende ad gangen. Resten dømmer eller ser på. | Besluttet | Demo |
| M2-5 | Showet bygges i `Greybox.unity`. En særskilt show-scene bygges først i milepæl 5 (Braila-demoen). | Besluttet | Demo |
| M2-6 | Ansigtsmaling og omklædning kommer ikke med i milepæl 2. | Besluttet | Senere |
| M2-7 | Hjælpetekst som "Hold stigen!" er slået til som standard. | Besluttet | Demo |
| M2-8 | Dommerne kan kaste tomater og tomme ølflasker mod scenen. Slapstick, ingen skade. | Besluttet | Demo |
| M2-8+ | Dommerne kan drikke øl. En drukket øl giver en tom flaske at kaste. | Besluttet | Demo |
| M2-T1 | Testshowet har ét fælles prep room til begge optrædende, med én stige og en cigaretbunke. Eget rum pr. optrædende (K5) kommer, når prep room bygges rigtigt. | Besluttet (testshow) | Demo |
| M2-T2 | Uden stige: Stefan kaster spilleren op i luften med skægget (kort udgave). Uden cigaretter springes røgringen over. | Besluttet (testshow) | Demo |
| M2-T3 | Vælter stigen, rejser Stefan den surt igen efter 2,5 sek, så nummeret aldrig går i stå. | Besluttet (testshow) | Demo |
| M2-T4 | Rolle vælges ved to skilte foran manegen. Spillere uden rolle bliver optrædende (op til 2) og ellers dommere, når værten starter. | Besluttet (testshow) | Demo |
| M2-T5 | Hver dommer har 3 tomater pr. show og højst 8 øl. Højreklik kaster tomater først, så tomme flasker. | Besluttet (testshow) | Demo |
| M2-T6 | Showets netværkstilstand ligger på værtens spillerobjekt (ingen ekstra netværks-prefab), indtil spillet får rigtige scener. | Besluttet (testshow) | Demo |
| M2-T7 | Lyd i testshowet er pladsholdere lavet i kode. Rigtige publikumslyde og musik er #100 og #99. | Besluttet (testshow) | Demo |
| M2-T8 | Alle tal for hype og score ligger samlet i `ShowTuning` og justeres efter playtest. | Besluttet (testshow) | Demo |
| M2-T9 | Showet dæmper ikke solen (den styres af dag/nat-cyklussen). Entréen markeres med spotlight og trommehvirvel. | Besluttet (testshow) | Demo |
| – | Tal i milepæl 2 (point, sekunder, antal tomater osv.) er gæt og tunes efter playtest. | Åben | Demo |
| M3 | Spec for milepæl 3 (Første nat) er skrevet: ét stationsloop (dyrk, tør, bland, rul, pak), crew på stationer, ryg din blanding, salg fra lastbilen og politibjørnen i grå klodser. Dag/nat-cyklussen (#7) bygges af den anden dev, og milepæl 3 kobler sig kun på dens hændelser. Se `docs/milestone-3.md`. | Besluttet | Demo |
| M3-1 | Grå udgave af crew på stationer (#33), rygning (#40) og politibjørnen (#52) i milepæl 3? Anbefaling: ja. | Åben | Demo |
| M3-2 | Crew i den grå nat: Stefan, musen og den blinde mand? Anbefaling: ja. | Åben | Demo |
| M3-3 | Korte timere, så dyrk og tør kan nås på én nat? Anbefaling: ja. | Åben | Demo |
| M3-4 | Tre tilsætninger: kirsebær (ro), chili (fart), troldmandsstøv (højt hop)? Anbefaling: ja. | Åben | Demo |
| M3-5 | Politibjørnen ser kun spillere til fods med varer; fanget = mist det, man bærer, 20 % sorte penge, celle resten af natten? Anbefaling: ja. | Åben | Demo |
| M3-6 | Leverandørkasse til frø, papir og tilsætninger for sorte penge? Anbefaling: ja. | Åben | Demo |
| M3-7 | Rulning er minispil for spillere, crew ruller automatisk? Anbefaling: ja. | Åben | Demo |
| M3-8 | Kobl på dag/nat-cyklussens hændelser (nat starter, nat slutter, spring til morgen)? Anbefaling: ja. | Åben | Demo |
| M3-9 | Simpel bil-fysik, én fører og op til 3 på ladet? Anbefaling: ja. | Åben | Demo |
| M3-10 | Natten bygges som prefabs i `Greybox.unity` for at undgå konflikter med milepæl 2? Anbefaling: ja. | Åben | Demo |
| M3-T1 | Bygget (#129): baglokalet bygges i kode bag starterteltet ligesom `GreyboxLevel`, ikke i scenen. En spiller bærer én ting ad gangen. Startforråd: 6 bundter tørret tobak (kvalitet 60) og 20 rullepapir [gæt]. | Besluttet (bygget, tal er gæt) | Demo |
| M3-T2 | Bygget (#140): én tilsætning pr. blanding. Sødt punkt: kirsebær 3, chili 2, troldmandsstøv 1 skefuld. Ramt +30 kvalitet, én ved siden +10, to ved siden −10, mere end to over = bad batch (kvalitet 15). Én skål giver 10 portioner = én pakke. Tilsætninger er gratis, indtil leverandørkassen (M3-6) bygges [gæt]. | Besluttet (bygget, tal er gæt) | Demo |
| M3-T3 | Bygget (#143): cigaretkvalitet = blanding × 0,25 + mængde op til 35 + roligt tempo op til 40. Under 30 falder den fra hinanden, 70+ er topkvalitet. Revet papir koster papiret; for meget tobak koster også portionen. Færdige cigaretter går direkte i pakkeholderen, og 10 af samme blanding giver en pakke med gennemsnittets kvalitet [gæt]. | Besluttet (bygget, tal er gæt) | Demo |
| M3-T4 | Bygget (#145): fabrikken virker kun om natten (`NightDirector` læser dag/nat-cyklussen, M3-8). Det, man bærer, kan altid smides. F9 på værten i udviklerbuilds holder fabrikken åben om dagen til test. | Besluttet (bygget) | Demo |
| M3-T5 | Bygget (#32, #49): tre kunder ved drop-off points: den nervøse bager (alt, 2 pakker pr. nat, 30 lei), den gamle dame ved kirken (kirsebær, 2, 40 lei, ×1,5 for kirsebær) og havnearbejderen under broen (chili, 3, 35 lei, ×1,25 for chili). Pris = grundpris × (0,5 + kvalitet/100) × blandingsbonus; forkert blanding = halv pris og en sur replik. Efterspørgslen nulstilles hver ny nat. Man sælger med pakken i hænderne (E); salget går som sorte penge i den fælles pung. Kunderne står i gårdens hjørner, indtil byen (#48) findes [gæt]. | Besluttet (bygget, tal er gæt) | Demo |
| M3-T6 | Bygget (#33): crew på stationerne i grå. Tre kapsler: Stefan Lazar (12 s pr. job, rul-kvalitet 90), Musen (5 s, 0–40: cirka halvdelen falder fra hinanden) og Den blinde mand (8 s, 65–85); cigaretkvalitet = ¾ crewets hænder + ¼ blandingen. E på en artist: "Kom med" (eller tag dem af en post); E på blandeskålen eller rullebordet med en artist i hælene sætter dem på posten; E igen sender dem til køjerne. Én artist pr. post og én følger pr. spiller. Ved skålen blander crew en bundt fra hylden efter den sidste opskrift, en spiller tog fra skålen (ellers ren tobak), og lægger blandingen på rullebordet, ellers arbejdsbordet. Ved rullebordet ruller de ned i pakkeholderen og lægger en fuld pakke på arbejdsbordet. Crew venter, når de mangler input eller plads, og arbejder kun om natten. De flytter sig ved at "teleportere" i stedet for at gå, og bærejob, plantekasser og tørrestativ kommer senere [gæt]. | Besluttet (bygget, tal er gæt) | Demo |
| M3-T7 | Bygget (#34, M4-7): træthed 0–100 pr. crewmedlem efter milepæl 4, afsnit 8: +4/min ved en post om natten, −2/min i køjen og −2/min for alle om dagen (−40 på en dag). Fra 50 er de trætte (25 % langsommere, −10 kvalitet pr. cigaret, kapslen hænger), fra 80 falder de i søvn ved posten. En spiller vækker dem med E, og så er trætheden 70 [gæt], så de holder et stykke tid. Sovende og følgende crew bliver hverken trætte eller udhvilede om natten. Morgenen vækker alle. Kaffe (−30) findes som funktion, til telefonshoppen (#83). Stefans dårligere show om dagen venter på showkoden fra milepæl 2. | Besluttet (bygget, tal er gæt) | Demo |
| PT-1 | Efter første playtest: G smider det, man bærer i baglokalet. Varer ligger aldrig løst på gulvet: tørret tobak ryger tilbage på hylden, alt andet på arbejdsbordet. Ting på bordet vises nu som klodser. | Besluttet (playtest) | Demo |
| PT-2 | FPS-tæller øverst på midten, slås til og fra med F3 og er tændt fra start. Viser gennemsnit, værste frame i sidste sekund og antal GC. | Besluttet (playtest) | Demo |
| PT-3 | Spillet kører videre, når vinduet ikke har fokus (vigtigt for værten), og V-sync er slået til. | Besluttet (playtest) | Demo |
| PT-4 | Førerhuset tegnes hult indefra (tag, døre, instrumentbræt, rat, åben forrude), og håndbremsen bremser blødere (8 m/s² i stedet for 16). | Besluttet (playtest) | Demo |
| PT-5 | Efter playtest 2: værten stopper showet med Backspace (F8 virker stadig). FPS-tælleren kan også slås til og fra med tasten til venstre for 1. | Besluttet (playtest) | Demo |
| PT-6 | Cigaretpakken ses i hånden, og man kan ryge og puste røgringe i hele showet (prep room og entré også). Kun røgringe i selve nummeret giver hype. | Besluttet (playtest) | Demo |
| PT-7 | Stefan følger stigen, når den svajer, og klatrer hurtigt op (1,5 sek) i stedet for at teleportere op på toppen. At spillerne kan stå oppe på stigen er med vilje (frit nummer på toppen, M2 beat 4). | Besluttet (playtest) | Demo |
| PT-8 | Resultattavlen viser, hvor hypen kom fra og forsvandt hen: start, tricks, fejl, kedsomhed og andet. | Besluttet (playtest) | Demo |
| CT-1 | Cigarettricks (#43) er bonus oven på en almindelig røgring (som stadig giver sine 12 point): ring gennem ringen (10), dobbeltring (9), røg fra toppen (7) og Stefan hopper gennem røgringen (11). Gives gennem det samme hypesystem som andre tricks, så gentagelser kedes (×0,6). Tal i `CigaretteTrickTuning`. **Claudes valg (kan rettes).** | Besluttet (gæt) | Demo |
| CT-2 | Ring gennem ringen: røgringen skal gå gennem en bygget ring-del på scenen (op til 14 m væk, 15 cm margen). Stefans skæg-bøjle er ikke en ting endnu, så kun stage-ringe tæller. **Claudes valg (kan rettes).** | Besluttet (gæt) | Demo |
| CT-3 | Dobbeltring: en ny ring inden for 2,4 sek., som går gennem den forrige ring, mens den stadig svæver og vokser (samme bane som `SmokeRingEffect`). **Claudes valg (kan rettes).** | Besluttet (gæt) | Demo |
| CT-4 | Røg fra toppen: en røgring blæst med fødderne mindst 2,2 m oppe (stigens top, eller bygget platform). **Claudes valg (kan rettes).** | Besluttet (gæt) | Demo |
| CT-5 | Stefan hopper gennem røgringen: en ring blæst mod Stefan på 2–9 m, mens hun står eller går på gulvet; hun hopper en meter op (kun visuelt). Maks. hver 8. sek. pr. optræder. **Claudes valg (kan rettes).** | Besluttet (gæt) | Demo |
| CT-6 | Resultattavlen viser røgtricks som en note ved "tricks", fx "tricks +22 (røgtricks +6)"; vises kun, hvis der er nogen (PT-8). **Claudes valg (kan rettes).** | Besluttet | Demo |
| PT-9 | Showet kan ikke startes, mens nogen sidder i lastbilen; værten får en besked om at stå af først. | Besluttet (playtest) | Demo |
| M4 | Spec for milepæl 4 (Koblingen) er skrevet: døgnet hænger sammen over flere dage, hvidvask gennem billetsalget, telefonshoppen, blandinger fra natten på scenen, grå træthed for crewet, grå ry for Braila og lastbilens kapacitet. Ændrer ikke dag/nat-cyklussen. Se `docs/milestone-4.md`. | Besluttet | Demo |
| M4-1 | Hvidvask-loft = billetsalget × 2 ved succesfuldt show, × 1 ved mislykket; holdet vælger beløbet på dagtavlen. | Besluttet | Demo |
| M4-2 | Sorte penge er kontanter. De kan bruges til cash-only-køb: mindre ting som gadgets og tobak købt personligt hos lyssky typer (leverandøren). Alt andet kræver rene penge, så de skal hvidvaskes først. | Besluttet | Demo |
| M4-3 | Telefonshoppen starter med 6 varer: stabil stige, høj stige, plakater, ekstra bænk, større gemt kasse, kaffe til crewet. Shoppen skal have mange flere ting senere. | Besluttet | Demo |
| M4-4 | Pakker fra natten ligger på en hylde i prep room; man kan sælge dem eller bruge dem på scenen. | Besluttet | Demo |
| M4-5 | Man kan ryge op i prep room før showet, så effekten varer hele nummeret, og man kan også ryge på scenen. Sceneudgaver af kirsebær, chili og troldmandsstøv. | Besluttet | Demo |
| M4-6 | Grå ry for Braila: 1–5 stjerner regnet ud fra de sidste 3 shows. Ry i flere byer (#104) bliver i M6. | Besluttet | Demo |
| M4-7 | Crewet bliver trætte i M4 (grå udgave af #34); crew-niveauer venter til M5. | Besluttet | Demo |
| M4-8 | Kun ét show om dagen; "Start show" låses i dagens sidste 3 min. | Besluttet | Demo |
| M4-9 | Fanget af bjørnen: i cellen til middag og misser dagens show (solo: intet show). | Besluttet | Demo |
| M4-10 | Hvidvask skal have et gebyr eller en mistanke-måler på et tidspunkt, men ikke i M4. | Besluttet | Senere |
| M4-11 | Lastbilens gemte kasse rummer 6 pakker og kan udvides til 10 i shoppen. Senere i spillet kan den rumme en del mere. | Besluttet | Demo |
| NQ-1 | Pakkeholderen kan tømmes som en halv pakke, så en anden blanding aldrig blokerer rullingen; crewet lægger selv en halv pakke af en anden blanding på arbejdsbordet. En halv pakke (også efter løn) sælges for sin andel af en hel pakke (antal/10). QA-rapport punkt 1. | Besluttet (QA-fix) | Demo |
| HD-1 | Første udgave af hænderne i first person (#69): to bløde grå-boks-hænder med korte ærmer nederst i billedet, hudfarve fra karakteren (sygdom som gule fingre vises også), ærmefarve fra kostumet, let gyng når man går. Kun lokalt; andre ser stadig hele figuren. Rigtig model kommer senere. | Besluttet (grå-boks) | Demo |
| Milepæle | Rækkefølgen følger GitHub-milepælene: M1 Skelet over LAN, M2 Første succesfulde show med Stefan Lazar, M3 Første nat, M4 Koblingen, M5 Braila-demoen, M6 Efter demoen. Stage-editoren (Q41) kommer efter M2. | Besluttet | – |

### 08 Kapitel 1: de første timer

Fra Peters playtest-feedback 1. dec. 2026. Detaljer: `docs/chapter-1.md`.

| Ref | Beslutning | Status | Hvornår |
|---|---|---|---|
| CH-1 | Al spillerrettet tekst er på **engelsk** (menuer, prompts, dialog, HUD). Erstatter den tidligere regel om dansk i CLAUDE.md. Kode og repo-docs er stadig engelsk, design-docs må være dansk. (Peter, 1. dec. 2026) | Besluttet | – |
| CH-2 | Spillet starter i en rigtig hovedmenu (New Game, Load Game, Join, Settings, Quit) med en flot backdrop lavet af et billede fra spillet. New Game åbner en lobby, hvor man inviterer venner og trykker Play. (Peter) | Besluttet | Demo |
| CH-3 | Man spawner i lastbilen på vej ind til Braila (4 spillere: 2 i førerhuset, 2 på ladet). Første mission er at køre hen til cirkuspladsen, GTA-agtigt, med en intro/cutscene af byen på vejen. Erstatter IN-1's start ved Stefans lastbil. (Peter) | Besluttet | Demo |
| CH-4 | Pladsen ligger i en forstad til Braila, ikke midt i byen, og byen er større og semi-open world med NPC'erne spredt ud. Pladsen er bygget som et rigtigt omrejsende cirkus: forplads, telt, bagplads. (Peter; opbygningen er Claudes forslag) | Besluttet | Demo |
| CH-5 | Man møder Stefan Lazar, når man kommer til pladsen, som en lille sjov scene hvor I giver hende jobbet. Spillet skal hænge mindre på Stefan; objektiverne kommer fra en missionsliste. (Peter) | Besluttet | Demo |
| CH-6 | Pladsen er tom ved ankomst. Man vælger selv hvor teltet skal stå og bygger det, og pakker prep room-udstyret ud fra lastbilens lad. Baglokalet er der ikke fra start: en lille varevogn/RV er baglokalet i begyndelsen og opgraderes senere til det rigtige baglokale. Telt, prep room og baglokale kan opgraderes. (Peter) | Besluttet | Demo |
| CH-7 | Spillet kører i fuld skærm i skærmens opløsning fra start, Alt+Enter skifter, vinduet kan ændre størrelse, og al HUD skalerer op og ned. (Peter: "kan ikke fullscreene") | Besluttet | Demo |
| CH-8 | Interaktion vises som en kort prompt ved sigtekornet, fx "[E] Pick up", "[E] Interact", ikke som store tekstbokse. (Peter) | Besluttet | Demo |
| CH-9 | Gamified UI med hotbar og inventory, objective-liste og få faste HUD-elementer, efter research i friend-slop-spil som Schedule I. (Peter) | Besluttet | Demo |
| CH-10 | NPC'er og publikum skal have ansigter og ligne figurer, ikke blobs, og looket skal være mindre kantet polygon-agtigt. (Peter) | Besluttet | Demo |
| CH-11 | Rækkefølge: 1) fuld skærm, skalering, små prompts, engelsk, 2) hovedmenu + lobby, 3) ankomst i lastbilen, 4) tom plads og byg teltet, 5) Stefan-scene og missionsliste, 6) hotbar og inventory, 7) større by og NPC-ansigter. Claudes forslag, godkendt af Peter 1. dec. 2026. | Besluttet | Demo |
| CH-12 | Teltpladsen: frit valg inden for pladsens område, med et grønt/rødt spøgelsestelt der viser om det kan stå der. Claudes forslag, godkendt af Peter 1. dec. 2026 (alternativ: 3 faste pladser). | Besluttet | Demo |
| CH-13 | Load Game: værten gemmer automatisk hver morgen (én gemt run pr. værts-maskine), og Continue starter derfra. Claudes forslag, godkendt af Peter 1. dec. 2026 (alternativ: Load Game vises grå, til spillet er længere). | Besluttet | Demo |
| CH-14 | Varevognen/RV'en er en campingvogn hægtet på lastbilen, så der kun er én bil at køre, og den kan kobles af på bagpladsen. Claudes forslag, godkendt af Peter 1. dec. 2026 (alternativ: en selvstændig varevogn som spiller nr. 2 kører). | Besluttet | Demo |
| CH-15 | Lobbyen (første udgave): New Game åbner lobbyen med 4 pladser, Ready-markeringer, adressen vennerne skal skrive (med Copy-knap) og værtens prank-indstilling. Værten kan trykke Play, selv om ikke alle er klar (knappen siger det). Uret starter forfra på dag 1 morgen, når værten trykker Play, så tid i lobbyen ikke tæller. Garderoben (O) kan bruges i lobbyen. `-host` fra kommandolinjen springer lobbyen over. Continue er grå, til autosave (CH-13) er bygget. Claudes valg (kan rettes). | Besluttet (Claudes valg) | Demo |
| CH-16 | Ankomsten (første udgave): når værten trykker Play, sættes alle i lastbilen (værten ved rattet, så passagersædet i førerhuset, så ladet; lastbilen har nu 2 pladser i førerhuset og 2 på ladet). En 24 s cutscene flyver hen over Braila med kort ("Chapter 1: Braila", Donau, gælden, den tomme plads), værten kan springe den over med Enter. Så kører værten de sidste ca. 1,3 km ind ad landevejen med missionen "Drive to the circus lot", og til sidst står lastbilen på cirkuspladsen. Vejen er stadig grå-boks-vejen fra #80 langt fra byen; en rigtig vej ind til pladsen kommer med den større by (CH-4). `-host`, `-skipintro` og `-noroadtrip` springer ankomsten over. Claudes valg (kan rettes). | Besluttet (Claudes valg) | Demo |
| CH-17 | Teltpladsen indtil den store forstadsplads findes: teltet rejses på en fast, markeret plads (pæle og et skilt "TENT GOES HERE"), og frit valg med spøgelsestelt (CH-12) kommer med den større plads (CH-4). Den nuværende indhegnede plads er for lille til at flytte telt, prep room og baglokale. Peters valg 1. dec. 2026. | Besluttet | Demo |
| CH-18 | Opbygningen (første udgave): et nyt spil fra lobbyen starter med teltet og prep room-udstyret (stiger, cigaretbord, spejl) pakket på lastbilens lad. Én spiller bærer teltet hen til pladsen, holdet holder E sammen for at rejse det (30 s alene, hver hjælper +60 %, højst 4), og så bæres udstyret ind i prep room. Man bærer én ting ad gangen; den ryger tilbage på ladet, hvis man går eller ryger i fængsel. Showet kan ikke starte, før alt står, og publikum er der først, når teltet er rejst. `-host` og `-skipintro` starter med alt stillet op; værten kan afslutte med F4 i debug-builds. Claudes valg (kan rettes). | Besluttet (Claudes valg) | Demo |

## Afstemning med repoet

Afgjort af Peter 30. nov. 2026:

1. **Unity-version:** Vi bliver på Unity 6.6 (6000.6.11f1), som repoet og CI kører. Scope-siden og handoveren skal rettes fra 6.3 LTS.
2. **Netcode for GameObjects** installeres som en del af milepæl 1.
3. **Milepæl 1** er for 2 spillere først. Spillet er stadig til 1–4 spillere.

Noter:

- **Render pipeline:** Repoet bruger URP. Den gamle prototype brugte Built-in, men den er ikke fundamentet. URP passer til varmt lys og bløde low-poly-flader.
