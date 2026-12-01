namespace CircusGame.Onboarding
{
    /// <summary>
    /// The Danish text of every onboarding hint (OB-3). The hints explain why and what next; the existing prompts
    /// (back room HUD, rolling panel, show prompts) already say which key does what at the station, so the hints
    /// don't repeat them. Edit freely.
    /// </summary>
    public static class HintCatalog
    {
        public const string Footer = "F1: forstået · F2: slå alle tips fra";

        public static HintText Get(HintId id)
        {
            switch (id)
            {
                case HintId.Phone:
                    return new HintText("Telefonen",
                        "Tryk Tab for telefonen. Her er butikken (rene penge), kortet og gælden til tobaksbaronen. Alt I køber, deles af hele holdet.");
                case HintId.ShowSignUp:
                    return new HintText("Dagens show",
                        "Gå til skiltene i teltet og bliv optræder (højst 2) eller dommer. Værten starter showet. Der er kun ét show om dagen, og det låses i dagens sidste 3 minutter.");
                case HintId.PrepRoom:
                    return new HintText("Prep-rummet",
                        "Tag stigen og jeres værktøj, før tiden løber ud. Pakker fra natten ligger på showhylden, og ryger I op her, varer effekten hele nummeret.");
                case HintId.Performer:
                    return new HintText("Du optræder",
                        "Følg Stefans kort øverst til venstre. Hold stigen stabil, og mod-styr svajet med musen. Jo gladere publikum, jo mere ry.");
                case HintId.Judge:
                    return new HintText("Du er dommer",
                        "Giv point med scroll og vis kortet med venstreklik. Klap (C), bu (B), drik (hold R) og kast med højreklik. Publikum giver altid også karakter.");
                case HintId.ShowResults:
                    return new HintText("Efter showet",
                        "Showet giver ry og rene billetpenge. Værten kan hvidvaske nattens sorte penge ved dagtavlen (L), men kun op til dagens loft.");
                case HintId.NightFactory:
                    return new HintText("Natten",
                        "Teltet er nu fabrik: tobak fra hylden, bland i skålen, rul ved rullebordet, pak 10 ens i pakkeholderen, og sælg. Natten giver sorte penge.");
                case HintId.Blending:
                    return new HintText("Blandinger",
                        "Krukkerne giver blandingen smag og effekt: kirsebær er sikkert, chili og troldmandsstøv er vildere. God tobak og god rulning giver højere pris.");
                case HintId.Rolling:
                    return new HintText("Rulning",
                        "Roligt tempo og den rigtige mængde tobak giver topkvalitet. For hurtigt river papiret, for meget tobak drysser ud. Esc giver op uden at spilde.");
                case HintId.Selling:
                    return new HintText("Sælg pakken",
                        "Sælg pakker ved drop-off points i byen (bageriet, kirken, broen), eller læg dem i lastbilens gemte kasse (Y). Hver kunde vil kun have et vist antal pr. nat.");
                case HintId.Crew:
                    return new HintText("Crewet",
                        "Sig \"Kom med\" ved køjerne, og stil crewet ved en station, så arbejder de selv. De bliver trætte, så send dem i køjen igen. Nyt crew ansættes på telefonen.");
                case HintId.PoliceBear:
                    return new HintText("Politibjørnen",
                        "Bjørnen patruljerer om natten. Bliver du fanget, sidder du i cellen til middag og misser dagens show. Hold afstand.");
                case HintId.Sleep:
                    return new HintText("Sengetid",
                        "Tryk Z for at sove, når I er færdige. Natten slutter tidligt, når alle sover.");
                case HintId.Wages:
                    return new HintText("Lønningsdag",
                        "Om morgenen vil crewet have løn i pakker. Værten betaler med J. Ubetalt crew strejker.");
                case HintId.BaronDebt:
                    return new HintText("Tobaksbaronen",
                        "Gælden betales i rater på telefonen (Tab, Gæld og afrejse). For at forlade Braila skal lastbilen op i niveau 2, crewet i niveau 3, og første rate være betalt.");
                default:
                    return null;
            }
        }
    }
}
