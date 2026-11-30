# Milepæl 1: gå rundt sammen

**Mål:** Et Unity-skelet hvor 2 spillere går rundt sammen i first person over LAN eller direkte IP
i en grå klods-scene. Alt er bygget til op til 4 spillere, men vi tester med 2 først.

Besluttet 30. nov. 2026: vi bliver på Unity 6.6 (6000.6.11f1, URP), som repoet allerede bruger,
og bruger Netcode for GameObjects med Unity Transport. Steam-lobbyer kommer senere.

## Hvad er med

- **Netværk:** Netcode for GameObjects 2.13.3 og Unity Transport 2.6.0, client-server.
  Én spiller er vært (server og spiller på samme maskine), de andre joiner via IP.
  Maks 4 spillere; spiller nr. 5 får beskeden "Spillet er fuldt".
- **Udskifteligt forbindelseslag:** Menuen og spillet kender kun `SessionService` og
  `IConnectionMethod`. I dag findes `DirectIpConnection`; en `SteamConnection` kan sættes ind
  ved siden af uden at røre resten.
- **First-person spiller:** WASD/venstre stik for at gå, Shift for at løbe, mellemrum for at
  hoppe, mus/højre stik for at kigge. Esc frigør musen. Bevægelsen er owner-authoritative
  (ingen input-lag for den der går), og de andre ser den interpoleret.
- **Grå klods-scene (`Greybox.unity`):** indhegnet plads med telt, lastbil, kasser, rampe og
  trappe. Hver spiller får sin egen farve (rød, turkis, sennep, violet) og et visir, så man kan
  se hvilken vej de kigger. Man spawner i en ring og kigger på hinanden.
- **Menu:** Host, Join med IP og port, statusbeskeder på dansk, og din egen IP vist nederst.
- **Tests:** EditMode-tests af IP-parsing, spillerpladser, spawnpunkter og startparametre.

## Sådan tester du med 2 spillere

**På samme netværk (to PC'er):**

1. Begge åbner `Assets/Scenes/Greybox.unity` og trykker Play (eller kører et build).
2. Spiller 1 klikker **Host spil**.
3. Spiller 2 skriver spiller 1's IP (står nederst i spiller 1's menu, fx `192.168.1.20`) og
   klikker **Join spil**.

**Over internettet:** Installer [Tailscale](https://tailscale.com) på begge PC'er og brug
værtens Tailscale-IP (`100.x.y.z`). Alternativt: åbn UDP-port 7777 i værtens router og brug
værtens offentlige IP. Windows Firewall spørger første gang; tillad privat netværk.

**På én PC (to vinduer):** Byg til Windows (File → Build Profiles → Windows) og start to
vinduer fra en terminal:

```
CircusAndCigarettes.exe -screen-fullscreen 0 -host
CircusAndCigarettes.exe -screen-fullscreen 0 -join 127.0.0.1
```

`-port 7778` vælger en anden port. Man kan også køre editoren som vært og et build som klient.

## Færdig når

- [ ] Projektet åbner i Unity 6000.6.11f1 uden compile-fejl, og pakkerne er hentet.
- [ ] EditMode-tests er grønne i Test Runner og i CI.
- [ ] To spillere på to PC'er kan hoste/joine og se hinanden gå, løbe og hoppe.
- [ ] Når klienten forlader spillet, forsvinder dens krop hos værten, og den kan joine igen.
- [ ] Når værten stopper, kommer klienten tilbage til menuen med en besked.
- [ ] Windows-build virker med `-host` / `-join`.

## Første gang projektet åbnes

Koden er skrevet uden en Unity-editor ved hånden (kun compile-tjekket mod en kopi af API'et),
så første åbning er også første rigtige test:

- Unity henter Netcode og Transport og opdaterer `Packages/packages-lock.json`. Commit den.
- Netcode kan genberegne `GlobalObjectIdHash` på `NetworkPlayer.prefab`. Gem og commit, hvis
  prefab'en bliver markeret som ændret.
- Tjek konsollen for fejl og advarsler, før du trykker Play.

## Bevidst udskudt

- Steam-lobbyer og Steam-transport.
- Rigtig menu (uGUI/UI Toolkit) i stedet for IMGUI.
- Synk af hovedets op/ned-kig, navneskilte, voice chat, animationer, hænder.
- Scene management i Netcode (slås til når der kommer flere scener).
- PlayMode-test der starter en vært og en klient automatisk.
