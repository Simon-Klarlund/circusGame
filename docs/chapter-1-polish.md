# Kapitel 1: polish-tjekliste for åbningen

Status 1. dec. 2026. Peter: "Lad os få RIGTIG godt styr på dette med fede graphics osv nu, og så kan vi gå videre i
spillet. Det hele skal virke poleret."

Denne liste dækker **åbningen**: fra man starter exe'en til "Start the show" (splash, hovedmenu, lobby, køreturen ind i
Braila, ankomsten, Stefan, grundejeren, teltet, udpakningen og rollerne før showet). Selve forløbet og de nye features
står i `docs/chapter-1.md` og i `docs/decision-tree.md` (CH-, ST-, AR-, LOT-, SH-). Her står kun det, der skal til for
at det **føles færdigt**: udseende, lyd, overgange, kamera, feedback, tekst, ydelse og fejl.

Hvert punkt har et id (POL-n), så PR'er og issues kan pege på det. Markering:

- `[x]` færdig og merget i `dev`
- `[ ]` mangler
- **Ejer** *polish* = tråden "Polér åbningen af kapitel 1". *flow* = tråden "Design kapitel 1 med intro og opbygning",
  der bygger selve features; polish-punktet bliver løst sammen med eller lige efter featuren. *UI* og *grafik* = de to
  andre tråde.

Målet for "færdig" er en tjekliste-gennemspilning (sidst i dokumentet), hvor ingen punkter falder igennem.

## 1. Opstart og splash

- [x] **POL-1** Splash ca. 3 s (ST-1): sort skærm, en tændstik strikes (lyd + gnist), en cigaret gløder op og
  røgen former titlen. Skip med ethvert tast/klik. Kun ved første opstart pr. session. *polish*
- [x] **POL-2** Ingen hvide/grå frames mellem Unitys splash, vores splash og menuen: alt fader via sort. *polish*
- [x] **POL-3** Første opstart spørger om spillernavn i en lille plakat-boks (ST-6), gemmes i indstillinger. *polish*

## 2. Hovedmenu

- [x] **POL-4** Baggrunden er en aften-scene (ST-2): menu-kameraet viser teltet i skumringen med lyskæder, røg og
  lastbilen, uanset hvad klokken er i spillet. Kameraet glider langsomt og blødt (ingen ryk ved loop). *polish*
- [x] **POL-5** Menumusik (ST-3): støvet grammofon-vals med knas, fader ind efter splash og ud når man trykker
  Play/Join. *polish*
- [x] **POL-6** Knapper med "juice": hover flytter knappen lidt og giver en lille lyd, klik lyder som et askebæger
  (ST-5), valgt knap har en tydelig gul markering. *polish*
- [x] **POL-7** Cigaret-markør i menuerne (ST-5) med en lille røgpuf ved hover. Almindelig markør tilbage i spillet. *polish*
- [x] **POL-8** Credits-knap og en simpel credits-side (holdet, CC0-kilder fra `CREDITS`). Quit også i editoren
  skjult. *polish*
- [x] **POL-9** Logoet får en plakat-behandling (tykke bogstaver, rød forskudt skygge, lille stjerne/røg-ornament)
  og en lille "ind-animation" når menuen kommer frem. *polish*
- [x] **POL-10** Menuen fader ind fra sort, og kort/sider glider ind i stedet for at poppe. *polish*

## 3. Lobby

- [x] **POL-11** Lobbyen har samme backdrop og musik som menuen, uden hårdt skift. *polish*
- [x] **POL-12** Spillerkort med navn, farve og en lille figur/portræt, "READY"-stempel der slår i med lyd. *polish*
- [x] **POL-13** Invite-adressen er stor og tydelig med Copy-knap og "Copied!"-feedback. *flow (CH-15, findes) / polish*
- [x] **POL-14** Play: kort nedtælling eller "stempel"-animation, så fade til sort med motorlyd (AR-1). *polish*

## 4. Køreturen ind i Braila

- [x] **POL-15** Ankomsten starter i sort med motorlyd og radio og fader ind i lastbilen (AR-1). *polish*
- [x] **POL-16** Skumrings-look under ankomsten: lav sol, varm himmel, Donau til venstre, lange skygger. Første
  billede skal kunne bruges som screenshot. *polish (grafik)*
- [x] **POL-17** Cutscene-kort med plakat-typografi (AR-3-teksterne), letterbox der glider ind/ud, kort der
  fader/skubber ind med en lille lyd, ingen tekst der klipper i små vinduer. *polish*
- [x] **POL-18** Cutscene-kameraet bevæger sig blødt (easing, ingen ryk ved start/slut), og overgangen tilbage til
  førstepersonskameraet er en kort fade, ikke et hop. *polish*
- [x] **POL-19** Missionsbanner i GTA-stil når en mission starter ("Drive to the circus lot"): stor titel der slår
  ind og glider op i objective-listen, med en lyd. Samme banner ved "Mission complete". *polish*
- [x] **POL-20** Waypoint/markør mod pladsen med afstand i meter, der ikke flimrer og står pænt i kanten af skærmen,
  når målet er bag én. *polish*
- [x] **POL-21** Lastbilen føles god at køre: blød acceleration, kameraryst ved hul i vejen, motorlyd der følger
  farten, horn. *polish*
- [x] **POL-22** Køre-guides (AR-4) som små tast-chips, der forsvinder, når man har prøvet dem. *polish*
- [x] **POL-23** Uncle Viorels opkald (AR-5): portræt glider ind øverst til højre med ringelyd og en lille rystelse,
  undertekster i plakat-boks. *flow + polish*
- [x] **POL-24** Vejen ind har noget at se på: vejkant, lygtepæle, træer, skilte, et par huse og biler, så det
  ikke er en grå boks-vej i ingenting. *polish (grafik)*

## 5. Ankomst og pladsen

- [x] **POL-25** "LOT FOR RENT"-skilt og en tom grusplads, der ser forladt men stemningsfuld ud (ukrudt, pytter,
  hegn, lygte). *polish (grafik)* (skiltet er `HireView`s, hegnet er gårdens vægge; ny: ukrudt, pytter og en lygte, `LotDressing`/`LotDressingSpots`.)
- [x] **POL-26** "Park the truck": en tydelig parkerings-markering på jorden, der lyser og forsvinder pænt. *polish*
- [x] **POL-27** Stefans hire-scene (LOT-1) har kamera-fokus eller i det mindste en tydelig prompt og en lille
  sjov reaktion (animation/lyd). *flow + polish* (to hop og en lille jubel-lyd, ingen kamera-fokus; `HireFx`.)
- [x] **POL-28** Grundejeren med høj tophat (LOT-4) ser ud som en figur, ikke en boks. *grafik*

## 6. Opbygning: teltet og kasserne

- [x] **POL-29** Teltet rejser sig synligt mens man holder E (stænger op, dug der folder sig ud, flag der kommer op),
  ikke bare en procentbar. *polish*
- [x] **POL-30** Pløkke-minispillet (LOT-5) har slag-lyd, støvpuf og kameraryst i takt. *flow + polish* (`TentRaiseFx`; minispillet tæller nu med, LOT-5c; LOT-5b er afløst.)
- [x] **POL-31** "Ta-da"-øjeblik når teltet står: lyskæderne tændes, lille fanfare, konfetti/støv, kort kamerapause. *polish* (`TentRaiseFx`; kamerapausen er et 1 s blik op mod teltet, LOT-5b; takten tæller, se LOT-5c.)
- [x] **POL-32** Bære-feedback: kassen sidder pænt i hænderne, ghost-preview viser hvor den lander, "klonk" når den
  sættes. *polish*
- [x] **POL-33** Spøgelses-/markeringsfeltet for teltpladsen (CH-17) ser ud som cirkus-maling på jorden, ikke debug-grafik. *polish*

## 7. Før showet

- [x] **POL-34** Rollerne (SH-2) vælges med tydelige skilte/prompts ved stederne. *flow*
- [x] **POL-35** "Start the show"-prompten ved manegen er en stor plakat-prompt med fanfare. *flow + polish*

## 8. Gennemgående

- [x] **POL-36** Al tekst i hele åbningen er engelsk, stavet rigtigt og med samme tone (CH-1). *polish*
- [x] **POL-37** Ingen debug-tekst, F-taster eller "TODO" synlige i en release-build. *polish*
- [ ] **POL-38** Alle overgange (menu → lobby → lastbil → plads, loading-skærm) går via fade, aldrig et hårdt klip. *polish*
- [ ] **POL-39** Lydniveauer: musik, motor og UI i samme loudness, intet der skriger. *polish*
- [ ] **POL-40** Stabil 60 FPS på Høj på Peters PC gennem hele åbningen; ingen hak ved scene-skift. *polish*
- [ ] **POL-41** HUD'en ser rigtig ud i 1080p, 1440p og 4K og i et lille vindue (CH-7, #246). *UI*
- [ ] **POL-42** 4 spillere: alle ser cutscene, banner, opkald og ta-da samtidig; sene joinere får den rigtige tilstand. *polish*
- [ ] **POL-43** Ingen fejl i konsollen (exceptions, manglende referencer) under en gennemspilning. *polish*

## Gennemspilning (acceptance)

Start en release-build med 2 spillere og gå hele vejen: splash → navn → menu → New Game → lobby → Play → cutscene →
kør til pladsen → park → hyr Stefan → betal grundejeren → rejs teltet → pak kasserne ud → vælg roller → "Start the
show". Skriv hvert sted, hvor noget popper, klipper, er grimt, er dansk eller er uklart, ind som et nyt POL-punkt.
