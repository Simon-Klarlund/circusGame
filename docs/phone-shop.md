# Telefonen og shoppen (#81, #83)

Status 30. nov. 2026. Detaljerne for milepæl 4 står i `docs/milestone-4.md` (afsnit 6), og
beslutningerne i `docs/decision-tree.md`.

## Besluttet

- **Alle spillere har deres egen telefon** (Simon, 30. nov. 2026). Den åbnes og lukkes med **Tab**
  (Select på controller). Musen frigøres, mens den er åben.
- **Shoppen tager kun rene penge** (Simon, 30. nov. 2026; M4-2). Sorte penge skal hvidvaskes først.
- **Shoppen starter med 6 varer** (M4-3), og den skal have mange flere ting senere.
- Alle kan købe for den fælles pung (#82), og det, man køber, ejes af hele crewet.
- Værten afgør hvert køb. En klient sender kun en forespørgsel, så ingen kan snyde sig til penge
  eller ting.

## Varerne (M4-3 og LB-1)

Priserne er gæt og sættes i #84. Effekterne kobles på, når showets og nattens kode har krogene
(milestone-4.md, afsnit 10). Indtil da registrerer et køb kun, at crewet ejer tingen. Undtagelse:
"Større gemt kasse" udvider lastbilens kasse med det samme (#77), og den kan kun købes, mens der er en
lastbil, som ikke er udvidet endnu. "Lastbil niveau 2" (LB-1, #76) kom til bagefter: den hæver lastbilen et
niveau med det samme og kan kun købes, mens lastbilen ikke er på højeste niveau.

| Vare | Pris (lei) | Type | Højst | Hvad den gør |
|---|---|---|---|---|
| Stabil stige | 150 | Udstyr | 1 | Svajer 40 % mindre |
| Høj stige | 200 | Udstyr | 1 | 2 trin mere, større spring, mere svaj |
| Plakater i byen | 60 | Engangs | – | +1 stjerne ry til næste show |
| Ekstra bænk | 250 | Opgradering | 2 | +6 pladser i teltet |
| Større gemt kasse | 300 | Opgradering | 1 | Lastbilens gemte kasse fra 6 til 10 pakker |
| Kaffe til crewet | 40 | Engangs | – | Hele crewet bliver mindre trætte |
| Lastbil niveau 2 | 1.200 | Opgradering | 1 | Kasse 12 (16 udvidet), ca. 25 % hurtigere, ny maling (LB-1–LB-4) |
| Maling (blå, grøn, gul) | 120 | Udseende | 1 hver | Lastbilens farve (TR-1) |
| Håndmalet cirkusskilt | 90 | Udseende | 1 | Skilt på begge sider af lastbilen (TR-2) |
| Lyskæde på ladet | 110 | Udseende | 1 | Glødende pærer langs ladet (TR-3) |
| Cirkushorn | 80 | Udseende | 1 | Hornet (V) lyder som en cirkustrompet (TR-4) |
| Ansæt Musen | 120 | Crew | 1 | Musen kan kaldes til stationerne (CR-1, CR-2) |
| Ansæt Den blinde mand | 350 | Crew | 1 | Den blinde mand kan kaldes til stationerne |
| Ansæt Slangemennesket | 450 | Crew | 1 | Slangemennesket kan kaldes til stationerne |
| Rullemaskine | 450 | Udvidelse | 1 | Station ved rullebordet: hurtig, jævn kvalitet 50 til 75, også for crewet (UD-1, UD-2) |
| Større tørrestativ | 220 | Udvidelse | 1 | 10 kroge i stedet for 6, 25 % hurtigere tørring (UD-3) |
| Hemmeligt rum | 350 | Udvidelse | 1 | Skjult hylde til 4 pakker, som politibjørnen ikke tager, og 15 % bøde i stedet for 20 % (UD-5, UD-6) |
| Cigar bench | 400 | Udvidelse | 1 | Station i baglokalet: rul et hjemmedyrket, tørret blad til en cigar, der sælges stykvis ved drop-offs (CG-1–CG-6) |

## Forslag til flere varer senere (venter på svar)

Simon bad om flere sjove ting, der passer til spillets verden. Inspireret af klassisk cirkus og
freakshow, af spillets egne regler (dommernes tomater og flasker i M2-8, træthed i Q35,
politibjørnen i K14) og af stilen: slapstick, grubby charm og brugte ting fra skrotpladsen.
Kun tobak, ingen stoffer (K6). Hvilke tools der findes ud over stigen, er stadig åbent (#109).

| Vare | Idé | Pris (gæt) |
|---|---|---|
| Brugt trampolin | Høje hop, men skævt, fordi en fjeder mangler | 180 |
| Sømseng | Freakshow-klassiker: lig på sømmene, mens Stefan står på dig | 150 |
| Brændende ring | Tændes med en cigaret, spring igennem | 140 |
| Ethjulet cykel med punktering | Kører mest i ring, et nummer i sig selv | 90 |
| Menneskekanon fra skrotpladsen | Skyder dig ud over manegen, sigtet er "cirka" | 600 |
| Røgmaskine | Dramatisk røg uden hoste | 110 |
| Brugt harmonika | Stemningsmusik mellem numrene, et par tangenter hænger | 200 |
| Konfettikanon | Ét brag til finalen (engangs) | 60 |
| Skægolie til Stefan | Fastere skægreb i ét show (engangs) | 40 |
| Gummikylling | Piber, når den kastes. Ingen ved hvorfor | 15 |
| Tomatparaply | Skærmer mod dommernes tomater og flasker | 35 |
| Rusten megafon | Præsentér nummeret, publikum reagerer stærkere | 50 |
| Cigaretetui i blik | Cigaretterne knækker ikke, når du falder ned fra stigen | 45 |
| Falsk overskæg | Politibjørnen genkender dig langsommere (engangs) | 70 |
| Krukke honning | Distraherer politibjørnen et øjeblik (engangs) | 80 |

## Kode

`Assets/Scripts/Runtime/Economy/`: `ShopCatalog` (varerne), `PhoneShop` (reglerne, EditMode-testet),
`CrewItems` (crewets ting), `PhoneShopNetwork` (køb over netværket) og `PhoneShopInstaller`.
Telefonen er `Assets/Scripts/Runtime/UI/PhoneMenu.cs`. Et system, der selv udfører en vares effekt, kobler sig på med `PhoneShopNetwork.Current.SetEffect(id,
kanAnvendes, anvend)` på serveren; slår `anvend` fejl, får crewet pengene tilbage. Andre systemer slår en vare op med
`PhoneShopNetwork.Current.Items.Count(ShopCatalog.ExtraBenchId)` osv.

## Kort og marketing (#85)

Telefonen har fire sider: Butik, Gæld og afrejse, Marketing og Kort (TM-1 til TM-6 i `docs/decision-tree.md`).

- **Marketing** sælger reklamer for rene penge. De er ikke i butikken, så "Plakater i byen" er der kun ét sted. Udråber på torvet (30 lei,
  +15 % af pladserne) og Radiospot (80 lei, +35 %) gælder ét show og lægges oven i ryets fyldningsgrad. Koden: `MarketingCampaign` og
  `MarketingNetwork`.
- **Kort** viser gården ovenfra med telt, baglokale, lastbil, købere og spillere. Politibjørnen ses kun, når en spiller er tæt på.
