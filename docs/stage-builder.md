# Stage builder: første grå version (Q41)

Første version af stage-editoren (epic #23, issues #24 til #27). Den ligger i sin egen scene,
`Assets/Scenes/StageBuilder.unity`, så den ikke rammer arbejdet med showet og natten i `Greybox.unity`.
Koden ligger i `Assets/Scripts/Runtime/Stage/` (namespace `CircusGame.Stage`).

**Status:** grå klodser, compilet og testet i CI, men ikke spilletestet endnu. Tal tunes efter playtest.

**Beslutninger (Peter, 30. nov. 2026):** SB-1 til SB-6 i `docs/decision-tree.md` er besluttet som
bygget. Egen scene er fint lige nu, men stage builderen skal ind i teltet: i Braila kan scenen stå
udenfor, og med et større telt senere kommer den indenfor (SB-1). Delene og farverne er en start og
udvides senere (SB-3). At det ovenpå falder ned, når støtten fjernes, er allerede bygget (SB-4).

## Sådan prøver du den

1. Start spillet. I hovedmenuen er der en knap nederst: **"Prøv stage builderen"**.
2. Host eller join som normalt (to spillere: `-host` og `-join 127.0.0.1` virker også i scenen).
3. Tryk **B** for byggetilstand.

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

- Trampolinen hopper ikke, og stige, reb og gynge kan ikke klatres eller gynges på. Det kræver
  `FirstPersonPlayer.Launch` og klatre-zonen fra milepæl 2 (PR #132), som kobles på bagefter.
- Byggeriet gemmes ikke, når man lukker spillet.
- Ingen pris på dele, intet prep room-valg og ingen kobling til showets score.
