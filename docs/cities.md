# Byer og ruten

**Status:** Udkast. Demoen er kun Braila (K7). Antallet af byer og rækkefølgen venter (K8), så alt efter
Braila her er Claudes forslag til at starte fra (RU-1 til RU-6 i `docs/decision-tree.md`).

## Ruten i koden

Ruten står i `Assets/Scripts/Logic/World/TourRoute.cs` (`TourRoute.CreateTour`) og testes i
`Assets/Scripts/Tests/Logic/TourRouteTests.cs`. Hver by er en `TourCity` med id, navn, land, position,
NPC, hvad NPC'en låser op for, og to flag: `InDemo` (kan spilles nu) og `Optional` (kan skæres, K8).

| # | By | NPC (idé) | Låser op (idé) | Vej til næste by |
|---|---|---|---|---|
| 1 | Braila, Rumænien | Den skæggede dame (Stefan Lazar) | Introen og cirkusset | ca. 226 km |
| 2 | Bukarest, Rumænien | Stærkmand | Tunge løft | ca. 384 km |
| 3 | Sofia, Bulgarien | Bjørnetræner | Bjørn og bjørnesnus | ca. 426 km |
| 4 | Beograd, Serbien | Mekaniker | Hurtigere motor | ca. 250 km |
| 5 | Sarajevo, Bosnien | Ildsluger | Ild-beats | ca. 666 km |
| 6 | Venedig, Italien (måske) | Kostumemager | Dyreoutfits | ca. 732 km |
| 7 | Budapest, Ungarn | Trapezfamilie | Dobbelt sving | ca. 279 km |
| 8 | Wien, Østrig | Magiker | Sjældne spellbooks og troldmandsstøv | ca. 326 km |
| 9 | Prag, Tjekkiet | Dukkefører | Scenetæppe | ca. 510 km |
| 10 | Krakow, Polen | Tigertæmmer | Tiger | ca. 781 km |
| 11 | Kaunas, Litauen | Djævlesamler | Sjældne prank-spells | ca. 1.134 km (færge) |
| 12 | Aarhus, Danmark | Pølsemand eller tivoli-artist | Finalen og sidste betaling | – |

Hele turen er ca. 5.700 km. Afstanden er luftlinjen gange 1,3 (`TourRoute.RoadFactor`), så den kan bruges
til kørsel og benzin, når K3 (kør selv mellem byerne) bygges.

Venedig er markeret "måske", fordi den ligger for sig selv. Skal touren ned på 10 byer, er den den første
kandidat; den anden er et åbent spørgsmål.

## Sådan rejser man

- Man forlader en by, når byens krav er opfyldt (Q35). I Braila er det lastbil niveau 2, crew niveau 3 og
  første afdrag (Q36, `LeaveTownRequirement`).
- `TourRoute.TryTravel` flytter kun videre, når kravet er opfyldt og næste by kan spilles (`InDemo`). I demoen
  kan ingen by efter Braila spilles, så "Forlad Braila" viser afslutningsskærmen (BR-6) med "kørte mod Bukarest".
- Telefonens side "Gæld og afrejse" viser næste stop med km og hele ruten (knappen "Vis").

## Udseende pr. by (AD2)

Hver by får sin egen palet og sit eget lys uden nye modeller. `CityPalette.For(id)` har en første palet til
alle 12 byer: facadefarver til husene i baggrunden, en støvfarve, tåge om dagen og om natten og tågens
afstand. Kun Braila (retning A, "Braila i støv") bruges i spillet nu.

| By | Stemning |
|---|---|
| Braila | Tobaksgul, rust, falmet manegerød, patinagrøn, lærredscreme; varm støvdis |
| Bukarest | Belle époque-creme, grå sten, falmet rosa, messing; smoggy grå-beige luft |
| Sofia | Okker, sovjetgrå, bjerggrøn, guldkupler; kølig bjergluft |
| Beograd | Betongrå, murstensrød, flodblå; flad grå luft |
| Sarajevo | Kobber, hvid puds, terrakotta, mørkt træ; varm dalstøv |
| Venedig | Terrakotta, rosa, lagunegrøn, elfenben; bleg fugtig luft |
| Budapest | Sandsten, Zsolnay-grønne og gule tage, Donaublå |
| Wien | Schönbrunn-gul, hvid, kejsergrøn, guld; klar luft og lang sigt |
| Prag | Røde tage, sandsten, skifer, gotisk sort; flodtåge |
| Krakow | Mursten, Wawel-creme, mørkegrøn, rav |
| Kaunas | Mellemkrigs-hvid, rød mursten, grå, djævlerød; koldt nordligt lys |
| Aarhus | Gule og røde danske mursten, hvid, havgråblå; lyst og festligt til finalen |

## Vartegn (RU-6)

Hver by får et vartegn, man kan se fra gården, så man ved, hvor man er. Braila har et grå-klods-ur-tårn
(Turnul cu Ceas fra den gamle bydel) bag nordgaden, ca. 36 m højt, i byens palet og uden kollision
(`Assets/Scripts/Runtime/Art/BrailaLandmarks.cs`). Idéer til de næste: Folkets Palads (Bukarest),
Alexander Nevskij-katedralen (Sofia), Kalemegdan (Beograd), Sebilj-brønden (Sarajevo), Rialtobroen (Venedig),
Parlamentet (Budapest), Riesenrad (Wien), Karlsbroen (Prag), Wawel (Krakow), Djævlemuseet (Kaunas) og ARoS'
regnbue (Aarhus).

## Ikke bygget endnu

- Selve byerne efter Braila (scener, NPC'er, oplåsninger). Det venter på K8 og demoen.
- Kørslen mellem byerne (K3: kør selv 2–5 min, cutscene, 2 min ind i ny by).
- Gemt fremskridt på tværs af byer og afdrag by for by (BR-3, BR-4).
