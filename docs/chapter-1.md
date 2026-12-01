# Kapitel 1: Braila, de første timer

Status 1. dec. 2026. Skrevet ud fra Peters playtest-feedback samme dag ("det er stadig meget development-agtigt").
Beslutningerne står også i `docs/decision-tree.md` under **08 Kapitel 1** (CH-1 og frem). CH-1 til CH-6 er
Peters egne ord fra feedbacken. CH-7 og frem er Claudes forslag, og dem markeret **Åben** venter på Peter.

## Problemet

En ny spiller bliver smidt direkte ind foran teltet midt i det hele. Alt står allerede klar (telt, prep room,
baglokale, Stefan), NPC'erne står klumpet sammen i en lille kasse, og intet forklarer, hvad man skal. UI'et er
stort, dansk og tekstboks-tungt, og vinduet kan ikke gå i ordentlig fuld skærm, så HUD'en klumper sammen.
Målet er, at vi selv kan playteste og *se visionen*.

## Det nye forløb, fra start til første show

1. **Hovedmenu** (CH-2). Titel og knapper på en plakat-backdrop lavet ud fra et billede fra spillet:
   *New Game*, *Continue/Load Game*, *Join Game*, *Settings*, *Quit*. Musik og lidt bevægelse (røg, lys).
2. **Lobby** (CH-2). *New Game* åbner en lobby: værten ser sin IP/invite-kode, vennerne joiner og står i et
   lille rum (eller på plakaten) med navn og karakter. Garderoben (O) kan bruges her. Værten trykker *Play*.
3. **Ankomsten: første mission** (CH-3). Man loader ind siddende i lastbilen på landevejen uden for Braila.
   Med 4 spillere sidder 2 i førerhuset og 2 på ladet. En kort cutscene (ca. 20–30 s, kan skippes) flyver hen
   over byen: Donau, havnekranerne, klokketårnet, med en titelplakat "Chapter 1: Braila". Så får chaufføren
   rattet, og missionen "Drive to the circus lot" starter (GTA-agtig objective øverst + markør). Turen er ca.
   2 min ind gennem forstaden og bruger det samme kørselssystem som vejen mellem byer (K3, `RoadTrip`).
   Undervejs lærer man at køre, dytte og hoppe af/på.
4. **Pladsen i forstaden** (CH-4). Cirkuspladsen er en tom grusplads i udkanten af Braila, ikke midt i byen.
   Byen er større, og NPC'erne er spredt ud over den (kiosker, drop-off-steder, easter egg-huse, politibjørnen),
   ikke stablet ved teltet. Opbygningen følger et rigtigt omrejsende cirkus:
   - **Forpladsen** (offentlig): indgangsbue, billetvogn, plakattavle, stien ind til teltet.
   - **Det store telt** (manegen) i midten.
   - **Bagpladsen** (privat, bag teltet): lastbilen, varevognen/RV'en, prep room, senere baglokalet.
5. **Mød Stefan Lazar** (CH-5). Hun er ikke allerede en del af cirkusset. Hun dukker op på pladsen med sin
   kuffert og sit skæg, og scenen er en lille joke: hun søger job, I hyrer hende ("you're hired"), og hun
   skal stadig bruges til første show. Resten af introen hænger ikke længere på hende; objektiverne kommer fra
   missionslisten og telefonen.
6. **Byg cirkusset** (CH-6). Pladsen er tom. Udstyret ligger pakket på lastbilens lad:
   1. Vælg hvor teltet skal stå, og rejs det (holdet hjælper hinanden; flere spillere = hurtigere).
      Indtil den store forstadsplads findes, står teltet på en fast, markeret plads (CH-17); første udgave af
      opbygningen er beskrevet i CH-18.
   2. Pak prep room-udstyret ud fra ladet (stigen, spejlet, hylden) og sæt det på plads.
   3. Baglokalet findes ikke endnu. I starten er **varevognen/RV'en** baglokalet: lille og trangt, med plads
      til få stationer. Det rigtige baglokale bag teltet bygges senere som en opgradering.
7. **Første show med Stefan** (K10), så **første nat** i varevognen, så morgentavlen. Herfra kører det loop,
   der allerede er bygget (show, fabrik, salg, telefonshop, gæld).
8. **Lær at vokse**: købe ting, opgradere teltet, baglokalet, prep room og lastbilen. Hint-kortene (OB, #237)
   bliver til missioner i samme objective-liste, så man altid kan se næste skridt.

## UI og præsentation (CH-1, CH-7 til CH-10)

- **Engelsk** i alt spillerrettet tekst (CH-1). Danske tekster oversættes; koden har dem allerede samlet i
  `*Texts`/`*Dialogue`/`*Catalog`-klasser de fleste steder.
- **Fuld skærm og skalering** (CH-7): spillet starter i fuld skærm i skærmens egen opløsning, Alt+Enter skifter,
  vinduet kan ændre størrelse, og HUD'en skalerer både op og ned, så intet klumper sammen i et lille vindue.
- **Små interaktionsprompts** (CH-8): når man kigger på noget, står der kun en kort linje ved sigtekornet, fx
  `[E] Pick up`, `[E] Drive`, `[Hold E] Ride`. Ingen store tekstbokse midt på skærmen.
- **Hotbar og inventory** (CH-9): en hotbar nederst i midten med 1–9 (det man har i hænderne, cigaretpakker,
  værktøj, evner) og et inventory, man åbner. Objective-listen øverst til venstre, pengene øverst til højre.
  Inspireret af Schedule I og andre friend-slop-spil: lidt UI, tydelige ikoner, alt andet i telefonen.
- **Udseende** (CH-10): NPC'er og publikum får ansigter (øjne, næse, mund, frisure) og mere varierede kroppe,
  så de ikke ligner blobs. Bløde low-poly-kanter (K12) frem for hårde polygoner.

## Rækkefølge (forslag)

Små PR'er ind i `dev`, hver kan playtestes for sig:

1. **Playtest-klar præsentation:** fuld skærm, skalering, små prompts, engelsk tekst.
2. **Hovedmenu og lobby** med backdrop.
3. **Ankomsten:** spawn i lastbilen, 2 i førerhus + 2 på ladet, cutscene, mission "Drive to the lot".
4. **Den tomme plads og opbygningen:** vælg teltplads, rejs teltet, pak ud, varevognen som baglokale.
5. **Mød Stefan** som job-scene, og missionslisten i stedet for den gamle intro.
6. **Hotbar og inventory.**
7. **Større by med spredte NPC'er og NPC-ansigter.**

## Åbne spørgsmål til Peter

Se CH-11 til CH-14 i `docs/decision-tree.md`. Kort: rækkefølgen, frit valgt teltplads eller faste pladser,
gemt spil nu eller senere, og om Stefan skal ankomme til pladsen eller allerede være der.

## Polish

Tjeklisten for at åbningen føles færdig (POL-1 og frem) står i `docs/chapter-1-polish.md`.
