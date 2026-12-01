# Økonomien i Braila (#84)

Status 30. nov. 2026. Beslutningerne står i `docs/decision-tree.md` som ØK-1 til ØK-6. Alle tal er gæt,
der tunes efter playtest, men pacing-testene i `Assets/Scripts/Tests/Logic/BrailaEconomyTests.cs`
siger til, hvis en ændring gør Braila meget hurtigere eller langsommere.

## Målet (ØK-1)

Demoen er ca. 4 timer (Q35), og et døgn er 40 minutter, så Braila varer ca. 6 døgn. For at rejse skal
crewet have lastbil niveau 2, crew niveau 3 og betale første afdrag (Q36). Pengene til det skal passe til:

- **Et crew, der spiller godt**, har råd til alle opgraderinger og til at rejse omkring dag 6.
- **Et crew, der kæmper**, kan stadig rejse, bare senere (ca. dag 8, senest dag 10), hvis de springer
  opgraderingerne over (ØK-6). Fails er indhold, ikke en blindgyde.
- Første show (dag 1) giver nok til plakaterne, så shoppen betyder noget fra start (HV-6). Første show spilles
  ved 1 stjerne for et telt, der kun er 40 % fyldt.

## Hvor pengene kommer fra

| Kilde | Penge | Regel | Hvor i koden |
|---|---|---|---|
| Billetsalg efter showet | Rene | Pladser (24 + 6 pr. ekstra bænk) × fyldning (40 % ved 1 stjerne til 100 % ved 5) × 10 lei. Ryet er gennemsnittet af stjernerne fra de sidste 3 shows (M4-6). | `CouplingTuning`, `TicketSales`, `RunState` |
| Salg af pakker om natten | Sorte | Grundpris × (0,5 + kvalitet/100) × blandingsbonus; 7 pakker pr. nat i alt | `CustomerDefinition`, `SalePricing` |
| Hvidvask efter showet | Sorte → rene | Højst billetsalget × 2 (vellykket) eller × 1 (mislykket), M4-1 | `BrailaEconomy.LaunderCap` |

## Hvad pengene går til

| Udgift | Lei | Penge |
|---|---|---|
| Stabil stige | 150 | Rene |
| Høj stige | 200 | Rene |
| Plakater i byen (engangs) | 60 | Rene |
| Ekstra bænk (højst 2) | 250 hver | Rene |
| Større gemt kasse | 300 | Rene |
| Kaffe til crewet (engangs) | 40 | Rene |
| Lastbil niveau 2 (LB-1) | 1.200 | Rene |
| Første afdrag til baronen (ØK-2) | 800 | Rene |

Alle opgraderinger (uden engangsting) koster 1.150 lei. At rejse koster 2.000 lei. I alt 3.150 lei.

## Regnestykket

`EconomyProjection` regner med de samme regler som spillet (den kører en `RunState`, ligesom `RunDirector` gør). Et døgn: showet sælger billetter, crewet
vasker sidste nats sorte penge (op til loftet), og natten sælger pakker.

| | Godt crew | Crew, der kæmper |
|---|---|---|
| Show-score | 75 (vellykket) | 45 (mislykket) |
| Billetsalg pr. show | 90 lei dag 1 (1 stjerne), derefter 200 lei (4 stjerner) | 90 lei dag 1, derefter 160 lei (3 stjerner) |
| Pakker pr. nat | 7, kvalitet 70, rigtig blanding | 4, kvalitet 40, forkert blanding |
| Natsalg | 372 lei sorte | 90 lei sorte |
| Hvidvask-loft | 400 lei fra dag 2 (vasker alt) | 160 lei fra dag 2 (vasker alt) |
| Rene penge i alt dag 1 / 2 / 4 / 6 | 90 / 662 / 1.806 / 2.950 | 90 / 340 / 840 / 1.340 |
| Kan rejse (2.000 lei) | dag 5 | dag 9 |
| Alt købt og kan rejse (3.150 lei) | dag 7 | – |

Natten giver altså 1–2 gange så meget som showet (K1: "fabrikken er det, man tjener"), og et godt
crew kan vaske hele natten hver dag (ØK-4). Loftet mærkes først, når showet går dårligt.

## Ikke med endnu

Leverandørkassen (M3-6, sorte penge), bjørnens bøde (M3-5) og kaution (Q39) har
ingen priser endnu. Crew-niveauer (#60) koster ingen penge, men XP (BR-1): et godt crew når niveau 3 omkring dag 4, et crew der kæmper omkring dag 7. Hele gælden er 20.000 lei (BR-3); kun første afdrag kan betales i Braila. Når de bygges, lægges deres tal i `BrailaEconomy`, og projektionen og testene
udvides, så tempoet stadig passer.
