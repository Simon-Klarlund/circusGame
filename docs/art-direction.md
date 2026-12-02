# Art direction: Circus & Cigarettes (forslag)

**Status:** Besluttet af Peter 30. nov. 2026: **AD1** retning A med lån fra C, **AD2** egen palet og eget lys
per by, **AD3** synlige, komiske sygdomsfølger er med. B er valgt fra.
Den visuelle version med paletter og lysstemninger: se linket i `docs/decision-tree.md` under AD1.

Spillet forbliver grey-box, indtil looperne er sjove. Art style udvikles parallelt, så den er klar
til milepæl 5 (Braila-demoen). Denne doc ændrer ingen scener og ingen assets.

## Det, der allerede ligger fast

- **K12:** Grubby charm i low-poly med bløde kanter og varmt lys. Aldrig 8- eller 16-bit.
- **K13:** Realistisk rygning med komiske konsekvenser.
- **Teknik:** Unity 6.6 (6000.6.11f1) med URP. First-person, så **hænderne er det, spilleren ser mest**.
- **Tone:** Rusten lastbil, gule fingre, retro freakshow-cirkus i Østeuropa, Braila som første by.

Spørgsmålet er altså ikke *om* det skal være low-poly og varmt, men *hvilken slags* low-poly.

## Fælles for alle tre retninger

- **Hænderne først.** Lidt for store, kraftige hænder med synlige negle og knoer. Gule fingerspidser
  styres af en maske i shaderen, så de bliver gulere, jo mere man ryger. Ringe, plastre og tatoveringer
  kan senere være customization (Q30).
- **Rygning er signaturbilledet.** Gløden i cigaretten er emissive, røgen er partikler, og røg i en
  lyskegle (spot over manegen, gadelampe om natten) er det billede, spillet skal kendes på.
- **Bløde kanter:** få polygoner, men afrundede (bevelede) kanter og bløde normaler på runde ting.
  Ingen skarpe "PS1"-kanter og ingen pixelerede teksturer.
- **Snavs uden dyre teksturer:** vertex-farver, decals (pletter, rust, plakatrester) og én fælles
  palettetekstur i stedet for unikke højopløste teksturer.
- **Hver by kan få sit eget lys og sin egen palet,** så en ny by føles ny uden nye modeller.

## Retning A: "Braila i støv" (malerisk low-poly) – valgt

Kusturica-film i low-poly. Flade, let maleriske farveflader, varm eftermiddagssol, støv og røg i luften.
Farverne er mættede, men beskidte: falmet manegerød, rust, tobaksgul, patinagrøn.

- **Spil:** *Schedule I* (low-poly og kriminel natøkonomi), *Jalopy* (rusten bil gennem Østeuropa),
  *Peak* (bløde former og varmt lys i co-op), *Firewatch* (farvestyret stemning).
- **Film og foto:** *Sort kat, hvid kat* og *Zigeunernes tid* (Emir Kusturica), Josef Koudelkas
  fotos fra Rumænien og Slovakiet, gamle østeuropæiske cirkusfotos.
- **Palet:**
  | Navn | Hex |
  |---|---|
  | Tobaksgul | `#D9A441` |
  | Rust | `#A4502A` |
  | Manegerød, falmet | `#B23A2E` |
  | Nikotinbrun | `#6B4A2B` |
  | Patinagrøn | `#5E7F6B` |
  | Røgblå | `#7C8C99` |
  | Lærredscreme | `#EFE3C8` |
  | Natblå | `#1F2A3A` |
- **Lys:** Dag: lav, gylden sol og støvdis. Show: glødelamper og spots, røg i lyskeglerne.
  Nat: orange natriumgadelamper mod koldt blåt måneskin, nøgne pærer og gløder i fabrikken.
- **I URP:** URP Lit med lav glans og én palettetekstur, URP-tåge, bloom, farvekorrektion med LUT,
  let film grain og vignette. Bagt lys med Adaptive Probe Volumes til byen og en realtime sol.
  Dag og nat kan være to lyssæt, der blendes (APV lighting scenarios).
- **To personer:** Lettest af de tre. Asset-pakker (fx Synty POLYGON eller Kenney) kan bruges som
  placeholder og farves om til paletten. Nye modeller er hurtige at lave i Blender.
- **Risiko:** Kan ligne et "asset flip", hvis snavs, farver og lys ikke presses. Det løses med
  stærk palet, decals og lys, ikke med flere polygoner.

## Retning B: "Gummi og ler" (blød karikatur)

Sylvain Chomets *Trillingerne fra Belleville* møder Aardman. Runde, overdrevne proportioner, store
næser og hænder, glatte former med lidt tekstur, lys i få trin (toon-rampe). Mere tegnefilm og mere
humor i ansigterne.

- **Spil:** *Content Warning*, *Gang Beasts*, *Moving Out*.
- **Film:** *Trillingerne fra Belleville* og *Illusionisten* (Sylvain Chomet), *Wallace & Gromit* (Aardman).
- **Palet:** Hud `#E8B98A`, teglrød `#C9603C`, mosgrøn `#8FA36B`, sennep `#E3C766`,
  dueblå `#5B6C8F`, papir `#F4ECDD`, mørk sepia `#3A2E2A`.
- **Lys:** Blødt med lav kontrast, toon-rampe i 3 trin og rim light, så figurerne står ud fra baggrunden.
- **I URP:** Kræver en egen toon-shader i Shader Graph (URP har ikke toon ud af boksen) og evt.
  outlines som renderer feature. Ansigter skal have blend shapes for at være sjove.
- **To personer:** Middel. Karaktererne er dyrest, og crewet er på over 20 artister, når alt er med.
- **Risiko:** Kan blive for sød og miste det grubby. Hver ny artist koster mere end i A.

## Retning C: "Cirkusplakat" (riso og plakattryk)

Gamle sovjetiske, tjekkiske og polske cirkusplakater i 3D. Få farver (5–6), skarpe skyggetrin,
halftone-prikker og blæklinjer som efterbehandling på hele billedet.

- **Spil:** *Sable* (linjer og flade farver), *Disco Elysium* (palet og østeuropæisk forfald).
- **Grafik:** Vintage østeuropæiske cirkusplakater, den polske plakatskole, risograf-tryk.
- **Palet:** Plakatrød `#E23D28`, trykgul `#F2C14E`, koboltblå `#1C4E80`, papir `#F3E9D2`,
  trykgrøn `#3F7D58`, sværte `#1A1A1A`.
- **Lys:** Hårde, posteriserede skygger i 2–3 trin. Stemningen bærer af farvevalg mere end af lys.
- **I URP:** Full Screen Pass-renderer feature til halftone og posterisering, outlines via kantdetektion
  på dybde og normaler. Billige modeller, men dyr og skrøbelig shader.
- **To personer:** Middel til svær. Røg og partikler ser mærkelige ud med halftone, læsbarheden i
  first-person er usikker, og stilen kan trætte øjet over 20–30 timer. Kan også komme tæt på "retro",
  som K12 siger nej til.
- **Bedst til:** UI, menuer, telefon-apps, plakater i byen og Steam-capsule.

## Sammenligning

| | A Braila i støv | B Gummi og ler | C Cirkusplakat |
|---|---|---|---|
| Rammer grubby charm | Stærkt | Middel | Middel |
| Hænder i first-person | Godt | Bedst | Usikkert |
| Røg og varmt lys | Bedst | Godt | Svært |
| Pris per ny artist | Lav | Høj | Lav |
| Teknisk risiko i URP | Lav | Middel | Høj |
| Asset-pakker som start | Ja | Delvist | Nej |
| Skalerer til 10+ byer | Ja, ny palet og nyt lys | Ja | Ja, men ensformigt |

## Beslutning

**Retning A som grundstil, med lån fra C** (Peter, 30. nov. 2026). Lånet fra B (karikerede hænder
og ansigter) er ikke med.

- **Fra C:** Alt 2D (UI, telefonens apps, plakater i Braila, logo, Steam-capsule) laves i
   plakatstil. Det giver spillet et genkendeligt ansigt udadtil uden at gøre 3D-billedet svært.

Hvorfor (fra forslaget): A er billigst for to personer, kan lægges oven på greyboxen uden at ændre gameplay,
skalerer til mange byer ved at skifte palet og lys, og røg i varmt lys er det stærkeste billede for
et spil om cirkus og cigaretter.

## Plan frem mod milepæl 5

Tallene er gæt og justeres, når vi har en style-test.

1. **Moodboard** (en aften): 30–40 billeder fordelt på hænder, lastbil, cirkus, Braila, nat og røg.
2. **Hænder og cigaret** først: model, rig, gule fingre, glød og røg. Det er det, man ser hele tiden.
3. **Palettetekstur og lys:** én palettetekstur (256×256), et dag-, show- og natlyssæt og en LUT per stemning.
4. **Style-test-scene:** "Stefans vogn i skumringen" med lastbil, manegekant, gadelampe og hænder
   med cigaret. Kan laves nu, AD1 er besluttet, i sin egen scene og mappe (`Assets/Art/StyleTest/`),
   så greyboxen ikke røres.
5. **Budgetter (gæt):** hænder 3–5k trekanter, artist 5–8k, lastbil 8–12k, små props 100–1.500.
   Én fælles palettetekstur til miljø og props, 1k-teksturer kun til hænder og ansigter.
6. **Pipeline:** Blender → FBX via Git LFS → Unity, med mapperne `Assets/Art/Models`, `Materials`,
   `Textures` og `VFX`.

## Beslutninger

- **AD1:** Retning A "Braila i støv" med lån fra C (alt 2D i plakatstil). B er valgt fra.
- **AD2:** Ja. Hver by får sin egen palet og sit eget lys.
- **AD3:** Synlige, komiske sygdomsfølger af rygningen er med, oven på realistisk glød, aske, røg og
  gule fingre og tænder (K13). Det er slapstick, ikke medicinsk realisme. Alle disse er med
  (Peter, 30. nov. 2026):
  - skæve ansigter,
  - grøn i hovedet,
  - hosteanfald, der puster en røgsky ud (og kan ødelægge et trick),
  - rystende hænder, så cigaretten og sigtet svajer,
  - rødt, hævet næsetip og vandige, posede øjne,
  - hæs stemme i emotes og spillerlyde,
  - en tand, der falder ud og ruller hen over manegen,
  - svedperler og stritende hår efter en bad batch,
  - blod fra øjnene (tegneserieagtigt, ikke gore),
  - man bliver mega fed (kroppen vokser, fx med blend shapes),
  - man skider over det hele (slapstick med lyd, pletter og en sky, ikke detaljeret).

  Hvordan de udløses og eskalerer, står i `docs/decision-tree.md` (SY-1 til SY-7). Blod og afføring kan trække
  aldersgrænsen op og skal oplyses i Steams content survey.

## Gratis assets i spillet (AD4 til AD6)

Fra 30. nov. 2026 ligger de gratis CC0-assets (se `Assets/ThirdParty/CREDITS.md`) oven på greyboxen.
Det er ren pynt: kun materialer og modeller skifter, og alle collidere, sæder og gameplay-positioner er
de samme som før. Hvis `ArtLibrary` mangler, ser spillet ud som før.

- **Hvor:** `Assets/Resources/ArtLibrary.asset` peger på teksturer, himle og modeller.
  `Assets/Scripts/Runtime/Art/` lægger dem på: `ArtDressing` installerer sig selv, når scenen er
  loadet, `YardDressing` sætter teksturer på pladsen og manegen ud fra objekternes navne,
  `BrailaBackdrop` bygger den fjerne kulisse uden for byen (marker, Donau-bredden, bakker, popler, fjerne tage), `SkyAtmosphere` skifter himmel og tåge mellem dag
  og nat, og `TruckSkin` klæder lastbilen på, når den spawner.
- **Palet per by (AD2):** `CityPalette.Braila` har facadefarverne, støvtonen og tågen. En ny by får sin
  egen `CityPalette`.
- **Teksturer:** kun diffuse-teksturer, flisebelagt i meter, med lav glans. Normal maps er ikke slået til
  endnu, fordi de kræver, at teksturerne importeres som normal maps.
- **Modeller:** skaleres til en ønsket højde i meter ud fra deres egne bounds, så pakkernes forskellige
  enheder ikke betyder noget. Kenney-farverne tones mod paletten.

## Peters inspirationsmappe (AD7, 1. dec. 2026)

Peter har lagt `circus inspo.pdf` i projektets fælles mappe. Den er stemning og retning, ikke noget, der
skal kopieres: stilen er stadig low-poly (AD1), "det skal ikke være perfekt, og det skal være polygons".
Det, vi tager med:

- **Lastbil:** en rund 50'er-lastbil, der trækker en malet vogn med store "CIRCUS"-bogstaver og malede
  sidepaneler.
- **Pladsen:** støvet plads i gyldent lys, stort telt i røde og cremefarvede striber med vimpler fra
  masterne, gamle træ-showvogne med skilte ("Side Show").
- **Teltet:** lodrette røde og cremefarvede baner, en takket kant (kappe) under taget, røde forhæng og en
  rød løber ved indgangen og et flag på toppen.
- **Billetbod:** rød og hvid med en guldstjerne og et "TICKETS"-skilt.
- **Backstage og omklædning:** bag manegen, varm og slidt: mønstrede tæpper, røde stribede vægge, runde
  pærer, spejle med pærer rundt om, træborde og kufferter.
- **Inde i teltet:** træbænke i rundkreds, rød manegekant, savsmuld, lyskæder og spots, en scene-portal
  med forhæng og bannere med stjerner.
- **Figurer:** 1930'ernes freakshow (skægget dame, mænd med seler og slips, blomstrede kjoler) og
  sprechstallmeister-looket (rød kjole med guldkant, høj hat, sorte bukser, støvler). Tøj og ansigter skal
  kunne tilpasses, så det bliver sjovt.

Første skridt fra mappen er teltdugen (GFX-19). Billetbod, scene-portal, backstage-spejle og den malede
vogn er oplagte næste skridt.

## Stillås (reference-to-game, 1. dec. 2026)

Peter bad om, at vi bruger workflowet fra `gokayfem/reference-to-game` til at føre inspo-mappen ind i spillet. Vi
bruger kun den motorneutrale del (lås stilen, byg én lille poleret scene, sammenlign, ret den største forskel) og
springer Three.js og fal over. Det her er låsen; nye ting i spillet skal holde sig inden for den.

**Hvem bestemmer hvad:** inspo-mappen bestemmer stemning, farver og motiver. AD1 (low-poly, A + C) bestemmer
formsproget, og scope-siden bestemmer alt om gameplay. Mappen er fotos og malerier; dem efterligner vi ikke, vi
oversætter dem til polygoner.

**Paletroller:**

| Rolle | Farve | Bruges til |
|---|---|---|
| Cirkusrød | ca. `#B32621` | teltbaner, stolper, skilte, manegekant |
| Creme | ca. `#EDDBB8` | de andre teltbaner, skiltefelter, kappe |
| Fløjlsrød (mørk) | ca. `#851214` | forhæng, løber, sæder |
| Guld | ca. `#F2B838` | stjerner, bindebånd, kanter, pærer |
| Falmet blå | ca. `#40618C` | kun som accent (vimpler, enkelte vogne) |
| Støv og træ | Brailas palet (AD2) | jorden, plankerne, lyset |

Rød og creme står altid side om side (striber, ikke flader). Guld er lille og spredt. Blå er aldrig hovedfarve.

**Ufravigelige kendetegn (dem, man skal kunne genkende teltet på):**

1. Lodrette røde og cremefarvede baner på teltdugen med en takket kappe under kanten og flag på toppen.
2. En tydelig indgang: røde forhæng bundet op, en rød løber og en guldstjerne.
3. Vimpelsnore fra teltet ud i gården.
4. Varmt lys: gyldent om dagen, lyskæder og pærer om aftenen (AD1, NightLights).
5. Flade, kantede flader i lav polygon (ingen glatte, realistiske overflader og aldrig pixel art).

**Materialer:** lærred (Hessian-tekstur tintet), slidte planker, rustent metal, savsmuld. Lidt glans på metal og
glas, næsten ingen på stof.

**Kamera og skala:** første person i øjenhøjde (ca. 1,7 m). Teltet skal kunne læses fra gården ved lastbilen,
og indgangen skal ses, når man kommer gående derfra.

**Ændringer, Peter vil have:** færre tomme flader, mere cirkus, figurer med ansigter og tøj (GFX-17, GFX-18), men
stadig polygoner.

### Den polerede scene: teltet set fra gården

Scenen er det store telt set fra lastbilen ved dagslys, i øjenhøjde, med HUD'en på. Sammenligning med mappens
billeder af teltet udefra:

| Kendetegn | Før | Nu |
|---|---|---|
| Stribet teltdug, kappe, flag | mangler (kun stænger og reb) | GFX-19 |
| Indgang med forhæng, løber, stjerne | mangler; teltet lignede et åbent skur | GFX-20 |
| Vimpelsnore | mangler | GFX-20 |
| Varmt lys og lyskæder | findes (GFX-1 og senere, NightLights) | uændret |

Største forskel var teltdugen (rettet i GFX-19); den næststørste var, at teltet ikke havde nogen indgang, så det
lignede et åbent skur på pæle (rettet i GFX-20). Vi har ikke kunnet tage billeder i Unity fra skyen, så
sammenligningen er lavet ud fra koden og mappen; den skal tjekkes på et billede fra næste build.

**Tilbageværende forskelle (næste skridt):** teltet har ingen sidevægge (bevidst, så man kan se ind og gå ind
overalt), bænkene er lige planker uden rødt, der er ingen scene-portal eller stjernebannere inde i teltet, ingen
billetbod og ingen malet cirkusvogn. Indefra er den største forskel bænke og portal.
