# Stage builder: første grå version (Q41)

Første version af stage-editoren (epic #23, issues #24 til #27). Den ligger i sin egen scene,
`Assets/Scenes/StageBuilder.unity`, så den ikke rammer arbejdet med showet og natten i `Greybox.unity`.
Koden ligger i `Assets/Scripts/Runtime/Stage/` (namespace `CircusGame.Stage`).

**Status:** grå klodser, compilet og testet i CI, men ikke spilletestet endnu. Tal tunes efter playtest.
Byggeren står nu også i manegen i `Greybox.unity`, hvor den bruges i showet (SB-10). `StageBuilder.unity` bliver som testbane.

**Beslutninger (Peter, 30. nov. 2026):** SB-1 til SB-6 i `docs/decision-tree.md` er besluttet som
bygget. Egen scene er fint lige nu, men stage builderen skal ind i teltet: i Braila kan scenen stå
udenfor, og med et større telt senere kommer den indenfor (SB-1). Delene og farverne er en start og
udvides senere (SB-3). At det ovenpå falder ned, når støtten fjernes, er allerede bygget (SB-4).

## Sådan prøver du den

1. Start spillet. I hovedmenuen er der en knap nederst: **"Prøv stage builderen"**.
2. Host eller join som normalt (to spillere: `-host` og `-join 127.0.0.1` virker også i scenen).
3. Tryk **B** for byggetilstand.

Det virker også i manegen i det normale spil. Stå ved ringen i teltet og tryk **B**.

| Tast | Gør |
|---|---|
| B | Byggetilstand til/fra |
| 1–0 eller scroll | Vælg del |
| Venstreklik | Sæt delen (grøn = kan sættes, rød = kan ikke) |
| Højreklik | Fjern delen. Det, den holdt oppe, falder ned |
| R / T | Drej 90° / 15° |
| Q / E | Kortere / længere (platform, stang, stige, reb, gynge) |
| C | Skift farve (8 farver) |
| G | Grid: 1 m, 0,5 m eller 0,25 m |
| F eller midterklik | Kopiér delen under sigtekornet |
| F9 | Ryd scenen (kun værten) |

## Delene

Platform (2 × 2 m, op til 8 m lang), stang (2–8 m), kasse (1 m), trappe (1 m op), stige, reb,
gynge, ring på fod, trampolin og røgventil. Platforme, stænger, kasser og trappens top kan bære
andre dele. Reb og gynger hænger under en platform: sigt på platformen.

## Sådan bruges delene

- **Trampolin:** Hop op på den. Hvert hop lige efter det forrige går højere, fra ca. 2 m op til ca. 5 m.
  Hold mellemrum nede, når du lander, så går det ekstra højt.
- **Stige og reb:** Gå ind i dem og hold W for at klatre. Tryk mellemrum for at hoppe af.
- **Gynge:** Gå ind til sædet og tryk mellemrum for at springe fremad.
- **Ring:** Hop eller spring igennem den.

## I showet

Byg med **B** i nærheden af ringen mellem shows. Fra prep room til resultattavlen er byggeriet låst
og bliver stående, så det kan bruges i nummeret. Midten, 1 m omkring stigens plads, holdes fri til
Stefans stige.

Under showet giver de byggede dele tricks, som publikum giver point for:

- Trampolinen giver *trampolinhop*.
- Ringen giver *hop gennem ringen*.
- Gyngen giver *spring fra gyngen*.
- Reb og stige giver *klatrede helt op*.

Platform, stang, kasse og trappe giver ikke et trick, men et hop fra 2,4 m eller højere på en
hvilken som helst del tæller som *hop fra højden*. Stage-tricks tæller fuldt i et frit nummer.

At stå 3 m eller højere på et byggeri, der svajer, er fare og giver hype.

### Scenenummer og kombinationer (SB-11 til SB-14)

Har scenen mindst én trampolin, ring, gynge, reb eller stige, får nummeret et ekstra beat efter det
frie nummer: *Scenenummer* (18 sek). Her tæller stage-tricks, kombinationer, hop, flip og landinger fuldt.

Kombinationer giver bonus oven i tricksene:

- *Kanonkuglen*: trampolinhop og så gennem ringen inden for 2,5 sek.
- *Gyngeflugten*: spring fra gyngen og så gennem ringen inden for 2,5 sek.
- *Højdespringet*: klatre helt op ad reb eller stige og så hop fra højden inden for 5 sek.
- *Trampolinserien*: 4 trampolinhop i træk med højst 2 sek imellem.

Publikum reagerer: de tæller trampolinhop højt, piber efter kombinationer, laver bølgen første
gang hypen når 85, en tilskuer besvimer ved et slemt fald, og et show med 4 stjerner eller flere
ender med stampen og "Ekstranummer!".

Hvis et byggeri vælter, mens en optræder står på det, er det et fail (*scenen væltede*). Det første
fail i et show får publikum til at grine.

Serveren tjekker hvert trick. Delen skal findes, og optræderen skal stå inden for 4 m af den.

## Regler

- Scenen er 16 × 16 m og 12 m høj, højst 250 dele.
- En del skal stå på gulvet eller på noget, der kan bære, eller hænge under noget. Dele må ikke
  overlappe.
- Høje, smalle byggerier svajer. Et byggeri vælter, når tyngdepunktet (spillere, der står på det,
  tæller med med 80 kg) kommer ud over kanten af dets fod på gulvet, eller når det er mere end 10
  gange så højt som foden er smal. Det vakler i 0,6 sek, før det vælter, så man kan nå at hoppe af.
- Væltede og nedfaldne dele bliver til løse fysik-klodser i 6 sek og forsvinder så.

## Netværk

Serveren (værten) ejer scenen. Klienter beder om at sætte eller fjerne en del, serveren tjekker
reglerne og sender ændringen til alle. Nye spillere får hele scenen, når de joiner. Svaj og
fysik-klodser er kun kosmetiske og regnes lokalt. Det bruger named messages som dag/nat-cyklussen,
så der er ingen NetworkObjects i scenen.

## Ikke med endnu

- Byggeriet gemmes ikke, når man lukker spillet.
- Ingen pris på dele og intet prep room-valg endnu.
