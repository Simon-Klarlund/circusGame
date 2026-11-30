# Beslutningstræ: Circus & Cigarettes

Status pr. 30. nov. 2026. Beslutningerne er Peters svar på K1–K14, Q27–Q42 og M2-1–M2-8, plus de valg (M2-T1 til M2-T8), der blev truffet, da testshowet i milepæl 2 blev bygget.
**Simown har ikke bekræftet dem endnu**, så alt herunder er foreløbigt, indtil han har sagt ja.

Kilden er scope-siden (https://claude.ai/artifact/4Xd5sUjBHve4KQ4DbPEar7). Der står begrundelserne.
Den interaktive version af træet: https://claude.ai/artifact/N3Nfi4WaE1vgeRbxN3LyPU.
Når en beslutning ændres, opdateres scope-siden først og derefter denne fil. Nye beslutninger, der tages under bygningen, skrives ind her i samme PR, så flere devs kan arbejde samtidig.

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

    B1 --> K1["K1 Show + fabrik, hvidvask som lim"]:::d
    B1 --> P1["Sjovt at fejle"]:::d
    B1 --> K11["K11 Gæld til tobaksbaron, slut i Aarhus"]:::d
    B1 --> K9["K9 Steam, ingen deadline"]:::d
    B1 --> Q35a["Q35 20–30 t i alt, Braila ca. 4 t"]:::demo
    B1 --> O1["Finalen i Aarhus"]:::o
    B1 --> W1["Simowns bekræftelse"]:::w

    B2 --> K10["K10 Milepæl: første show med Stefan Lazar"]:::demo
    B2 --> K5["K5/Q29 Prep room, stige + cigaretter"]:::demo
    B2 --> K4["K4/Q27 Publikum bedømmer, venner dømmer i co-op"]:::demo
    B2 --> K2["K2 Cigaretter som ingrediens i tricks"]:::demo
    B2 --> K6a["K6 Bad batch smadrer dig, topkvalitet hyper"]:::demo
    B2 --> Q41["Q41 Stage-editor efter milepæl 2"]:::later
    B2 --> O2["Flere tools end stigen"]:::o

    B3 --> N1["Bland, rul, sælg, hvidvask"]:::demo
    B3 --> Q28["Q28/Q37 Salg fra lastbil ved drop-offs"]:::demo
    B3 --> Q38["Q38 Crewet bemander stationer"]:::demo
    B3 --> Q35b["Q35 Træthed, sov og skip natten"]:::demo
    B3 --> Q33["Q33 Troldmandsstøv-effekter"]:::demo
    B3 --> K6b["K6 Cigaretter, måske cigarer, ingen snus/stoffer"]:::d
    B3 --> O3["Flere effekter og navne"]:::o

    B4 --> K7["K7 Demo = kun Braila"]:::demo
    B4 --> Q36["Q36 Forlad Braila: lastbil 2, crew 3, 1. afdrag"]:::demo
    B4 --> Q35c["Q35 Dag 20 min, nat 20 min"]:::demo
    B4 --> K14["K14/Q32 Lommetyveri, politibjørn, fængsel"]:::demo
    B4 --> Q39["Q39 Kaution i co-op"]:::demo
    B4 --> Q31a["Q31 Afgrænset by med easter eggs"]:::demo
    B4 --> Q32["Q32 Fængsels-NPC'er, tattoos, pranks"]:::later
    B4 --> K3["K3 Kør selv mellem byer"]:::later
    B4 --> K8["K8 Byer og rute efter Braila"]:::w

    B5 --> Q34a["Q34 Stefan Lazar er første artist"]:::demo
    B5 --> Q34b["Q34 + 14 godkendte artister"]:::later
    B5 --> Q42["Q42 Skjulte talenter"]:::d
    B5 --> Q30["Q30 Ens start, simple sliders"]:::demo
    B5 --> Q31b["Q31 12-slot evne-inventory"]:::demo
    B5 --> Q40["Q40 Hvor evner kommer fra"]:::d

    B6 --> K12["K12 Low-poly, bløde kanter, varmt lys"]:::d
    B6 --> K13["K13 Realistisk rygning, komiske følger"]:::d
    B6 --> T1["Unity + Netcode for GameObjects, direkte IP"]:::d
    B6 --> T2["Unity 6.6 (6000.6.11f1), som repoet kører"]:::d
    B6 --> M1["Milepæl 1: 2 spillere over LAN, grå klodser, Netcode installeres"]:::demo
    B2 --> M2["Milepæl 2: testshow «Skæg og stige» i grå klodser"]:::demo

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
| – | Hvordan finalen i Aarhus slutter. | Åben | Senere |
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
| M2-1 | Første nummer er "Skæg og stige" med Stefan Lazar. Milepæl 2 bygges som et testshow i grå klodser. | Besluttet | Demo |
| M2-2 | Dommernes gennemsnit flytter slutscoren højst ±5 point. | Besluttet | Demo |
| M2-3 | Et show er succesfuldt ved slutscore mindst 67. | Besluttet | Demo |
| M2-4 | Højst 2 optrædende ad gangen. Resten dømmer eller ser på. | Besluttet | Demo |
| M2-5 | Showet ligger i `Greybox.unity` indtil milepæl 5. | Besluttet | Demo |
| M2-6 | Ansigtsmaling og omklædning venter til efter milepæl 2. | Besluttet | Senere |
| M2-7 | Hjælpetekst nederst på skærmen er slået til som standard. | Besluttet | Demo |
| M2-8 | Dommerne drikker øl og kaster tomater og tomme ølflasker, med cooldown. | Besluttet | Demo |
| M2-T1 | Testshowet har ét fælles prep room til begge optrædende, med én stige og en cigaretbunke. Eget rum pr. optrædende (K5) kommer, når prep room bygges rigtigt. | Besluttet (testshow) | Demo |
| M2-T2 | Uden stige: Stefan kaster spilleren op i luften med skægget (kort udgave). Uden cigaretter springes røgringen over. | Besluttet (testshow) | Demo |
| M2-T3 | Vælter stigen, rejser Stefan den surt igen efter 2,5 sek, så nummeret aldrig går i stå. | Besluttet (testshow) | Demo |
| M2-T4 | Rolle vælges ved to skilte foran manegen. Spillere uden rolle bliver optrædende (op til 2) og ellers dommere, når værten starter. | Besluttet (testshow) | Demo |
| M2-T5 | Hver dommer har 3 tomater pr. show og højst 8 øl. Højreklik kaster tomater først, så tomme flasker. | Besluttet (testshow) | Demo |
| – | Hvilke tools findes ud over stigen. | Åben | Senere |

### 03 Nat: Natskiftet

| Ref | Beslutning | Status | Hvornår |
|---|---|---|---|
| K1 | Bland, rul, sælg og hvidvask i baglokalet. | Besluttet | Demo |
| Q28 · Q37 | Salg fra lastbilen ved drop-off points i byen. Erstatter morgensalget. | Besluttet | Demo |
| Q38 | Crewet bemander stationerne. Rigtig artist på rigtig plads. | Besluttet | Demo |
| Q35 | Nattevagter gør crewet træt. Man kan sove og skippe natten. | Besluttet | Demo |
| Q33 | Troldmandsstøv (arbejdsnavn): hop højt, smeltende ansigt, bliv til bjørn, paranoia. | Besluttet | Demo |
| K6 | Primært cigaretter, måske cigarer. Ingen snus, ingen stoffer. | Besluttet | – |
| – | Flere effekter og bedre navne på blandinger. | Åben | Senere |

### 04 Byen og vejen

| Ref | Beslutning | Status | Hvornår |
|---|---|---|---|
| K7 | Demoen er kun Braila. En ekstra by vurderes senere. | Besluttet | Demo |
| Q36 | Forlad Braila med lastbil niveau 2, crew niveau 3 og første afdrag. | Besluttet | Demo |
| Q35 | En dag er 20 minutter, en nat 20 minutter. | Besluttet | Demo |
| K14 · Q32 | Lommetyveri. Fanget af politibjørnen: mist inventory og penge, fængsel natten over. | Besluttet | Demo |
| Q39 | Vennerne kan betale kaution i co-op. | Besluttet | Demo |
| Q31 | Afgrænset by med ekstra huse og easter eggs. | Besluttet | Demo |
| Q32 | Fængslets NPC'er, face tattoos og prank-evner. | Besluttet | Senere |
| K3 | Vejen: kør selv 2–5 min, cutscene, 2 min ind i ny by. | Besluttet | Senere |
| K14 | Skåret: tivoliboder, toldkontrol og natlige raids. | Besluttet (skåret) | – |
| K8 | Byer og rute efter Braila. | Venter | Senere |

### 05 Crew og spillere

| Ref | Beslutning | Status | Hvornår |
|---|---|---|---|
| Q34 | Stefan Lazar, den skæggede dame, er første artist. | Besluttet | Demo |
| Q34 | Bjørn, tiger, mus, dværg, en meget overvægtig mand og en blind mand. | Besluttet | Senere |
| – | 14 nye artister godkendt, fx den blinde knivkaster og slangemennesket. | Besluttet | Senere |
| Q42 | Svage artister har et skjult talent, der låses op senere. | Besluttet | – |
| Q30 | Alle starter ens og kan customizes med simple sliders. | Besluttet | Demo |
| Q31 | Evner i et inventory med 12 pladser: common, rare, legendary. | Besluttet | Demo |
| Q40 | Common fra NPC-snak, rare fra leveringer, legendary fra easter eggs og fængslet. | Besluttet | – |

### 06 Look og teknik

| Ref | Beslutning | Status | Hvornår |
|---|---|---|---|
| K12 | Grubby charm i low-poly med bløde kanter og varmt lys. Aldrig 8- eller 16-bit. | Besluttet | – |
| K13 | Realistisk rygning med komiske konsekvenser. | Besluttet | – |
| Teknik | Unity med Netcode for GameObjects, direkte IP nu, Steam senere. | Besluttet | – |
| Teknik | Unity 6.6 (6000.6.11f1), som repoet og CI kører. Ikke 6.3 LTS. | Besluttet | – |
| Milepæl 1 | Skelet med 2 spillere over LAN/direkte IP og grå klodser. Netcode for GameObjects installeres her. 4 spillere kommer senere. | Besluttet | Demo |
| M2-T6 | Showets netværkstilstand ligger på værtens spillerobjekt (ingen ekstra netværks-prefab), indtil spillet får rigtige scener. | Besluttet (testshow) | Demo |
| M2-T7 | Lyd i testshowet er pladsholdere lavet i kode. Rigtige publikumslyde og musik er #100 og #99. | Besluttet (testshow) | Demo |
| M2-T8 | Alle tal for hype og score ligger samlet i `ShowTuning` og justeres efter playtest. | Besluttet (testshow) | Demo |

## Afstemning med repoet

Afgjort af Peter 30. nov. 2026:

1. **Unity-version:** Vi bliver på Unity 6.6 (6000.6.11f1), som repoet og CI kører. Scope-siden og handoveren skal rettes fra 6.3 LTS.
2. **Netcode for GameObjects** installeres som en del af milepæl 1.
3. **Milepæl 1** er for 2 spillere først. Spillet er stadig til 1–4 spillere.

Noter:

- **Render pipeline:** Repoet bruger URP. Den gamle prototype brugte Built-in, men den er ikke fundamentet. URP passer til varmt lys og bløde low-poly-flader.
