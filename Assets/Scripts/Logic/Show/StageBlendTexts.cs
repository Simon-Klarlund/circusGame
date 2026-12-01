using CircusGame.Night;

namespace CircusGame.Show
{
    /// <summary>Danish player-facing text for blends on stage and the show shelf (#40, #42).</summary>
    public static class StageBlendTexts
    {
        /// <summary>The pack you hold, for the HUD: "Kirsebær, kvalitet 82 (topkvalitet)".</summary>
        public static string PackLabel(StageBlendModifiers pack)
        {
            var name = Capitalized(NightItem.AdditiveName(pack.Additive));
            return $"{name}, kvalitet {pack.Quality}{QualitySuffix(pack)}";
        }

        /// <summary>Same as <see cref="PackLabel(StageBlendModifiers)"/> for a pack from the night.</summary>
        public static string PackLabel(StageBlendEffects effects, NightItem pack) => PackLabel(effects.For(pack.Additive, pack.Quality));

        /// <summary>A short line on what the pack does once smoked.</summary>
        public static string EffectLine(StageBlendModifiers pack)
        {
            if (pack.IsBadBatch)
            {
                return "Bad batch: du bliver smadret, vakler og mister publikums hype";
            }

            string line;
            switch (pack.Additive)
            {
                case Additive.Cherry:
                    line = "Ro: stigen svajer mindre";
                    break;
                case Additive.Chili:
                    line = "Fart: du løber og klatrer hurtigere, men hoster";
                    break;
                case Additive.WizardDust:
                    line = "Højt hop: springet fra stigen bliver tre gange så højt";
                    break;
                default:
                    line = "Ren tobak: ingen virkning";
                    break;
            }

            if (pack.IsTopQuality)
            {
                line += " · topkvalitet: ekstra hype for røgringe";
            }
            else if (pack.IsPoorQuality)
            {
                line += " · dårlig kvalitet: du kan komme til at hoste";
            }

            return line;
        }

        /// <summary>The event feed line when a performer's blend kicks in.</summary>
        public static string KickedIn(string who, StageBlendModifiers pack)
        {
            if (pack.IsBadBatch)
            {
                return $"{who} røg en bad batch og er helt smadret! Publikum stønner.";
            }

            switch (pack.Additive)
            {
                case Additive.Cherry:
                    return $"{who} ryger kirsebær og bliver rolig som en munk.";
                case Additive.Chili:
                    return $"{who} ryger chili og får fart på. Host, host!";
                case Additive.WizardDust:
                    return $"{who} ryger troldmandsstøv. Benene kribler!";
                default:
                    return pack.IsTopQuality ? $"{who} tænder en cigaret af topkvalitet. Publikum dufter det." : null;
            }
        }

        public static string Cough(string who) => $"{who} hoster midt i røgringen!";

        /// <summary>The prompt at the show shelf for an action, or null for none.</summary>
        public static string ShelfPrompt(ShelfAction action, StageBlendEffects effects, NightItem held, NightItem next)
        {
            switch (action)
            {
                case ShelfAction.Put:
                    return $"E: Læg pakken ({PackLabel(effects, held)}) på showhylden";
                case ShelfAction.TakeDown:
                    return $"E: Tag pakken ({PackLabel(effects, next)}) ned fra showhylden";
                case ShelfAction.ChooseForShow:
                    return $"E: Tag pakken ({PackLabel(effects, next)}) med på scenen";
                case ShelfAction.Full:
                    return "Showhylden er fuld";
                case ShelfAction.Empty:
                    return "Showhylden er tom. Læg pakker fra natten her, så kan de ryges på scenen";
                case ShelfAction.AlreadySmoked:
                    return "Du har allerede røget af din pakke i dette show";
                default:
                    return null;
            }
        }

        static string QualitySuffix(StageBlendModifiers pack)
        {
            if (pack.IsBadBatch) return " (BAD BATCH)";
            if (pack.IsTopQuality) return " (topkvalitet)";
            if (pack.IsPoorQuality) return " (dårlig)";
            return string.Empty;
        }

        static string Capitalized(string text) =>
            string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
    }
}
