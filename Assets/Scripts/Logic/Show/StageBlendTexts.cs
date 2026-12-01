using CircusGame.Night;

namespace CircusGame.Show
{
    /// <summary>English player-facing text for blends on stage and the show shelf (#40, #42).</summary>
    public static class StageBlendTexts
    {
        /// <summary>The pack you hold, for the HUD: "Cherry, quality 82 (top quality)".</summary>
        public static string PackLabel(StageBlendModifiers pack)
        {
            var name = Capitalized(NightItem.AdditiveName(pack.Additive));
            return $"{name}, quality {pack.Quality}{QualitySuffix(pack)}";
        }

        /// <summary>Same as <see cref="PackLabel(StageBlendModifiers)"/> for a pack from the night.</summary>
        public static string PackLabel(StageBlendEffects effects, NightItem pack) => PackLabel(effects.For(pack.Additive, pack.Quality));

        /// <summary>A short line on what the pack does once smoked.</summary>
        public static string EffectLine(StageBlendModifiers pack)
        {
            if (pack.IsBadBatch)
            {
                return "Bad batch: you get wrecked, stagger and lose crowd hype";
            }

            string line;
            switch (pack.Additive)
            {
                case Additive.Cherry:
                    line = "Calm: the ladder sways less";
                    break;
                case Additive.Chili:
                    line = "Speed: you run and climb faster, but cough";
                    break;
                case Additive.WizardDust:
                    line = WizardDustTexts.PackLine;
                    break;
                default:
                    line = "Plain tobacco: no effect";
                    break;
            }

            if (pack.IsTopQuality)
            {
                line += " · top quality: extra hype for smoke rings";
            }
            else if (pack.IsPoorQuality)
            {
                line += " · poor quality: you may start coughing";
            }

            return line;
        }

        /// <summary>The event feed line when a performer's blend kicks in.</summary>
        public static string KickedIn(string who, StageBlendModifiers pack)
        {
            if (pack.IsBadBatch)
            {
                return $"{who} smoked a bad batch and is completely wrecked! The crowd groans.";
            }

            switch (pack.Additive)
            {
                case Additive.Cherry:
                    return $"{who} smokes cherry and turns calm as a monk.";
                case Additive.Chili:
                    return $"{who} smokes chili and speeds up. Cough, cough!";
                case Additive.WizardDust:
                    return $"{who} smokes wizard dust. Their legs are tingling!";
                default:
                    return pack.IsTopQuality ? $"{who} lights a top quality cigarette. The crowd can smell it." : null;
            }
        }

        public static string Cough(string who) => $"{who} coughs mid smoke ring!";

        /// <summary>The prompt at the show shelf for an action, or null for none.</summary>
        public static string ShelfPrompt(ShelfAction action, StageBlendEffects effects, NightItem held, NightItem next)
        {
            switch (action)
            {
                case ShelfAction.Put:
                    return $"E: Put the pack ({PackLabel(effects, held)}) on the show shelf";
                case ShelfAction.TakeDown:
                    return $"E: Take the pack ({PackLabel(effects, next)}) off the show shelf";
                case ShelfAction.ChooseForShow:
                    return $"E: Take the pack ({PackLabel(effects, next)}) on stage";
                case ShelfAction.Full:
                    return "The show shelf is full";
                case ShelfAction.Empty:
                    return "The show shelf is empty. Put packs from the night here and you can smoke them on stage";
                case ShelfAction.AlreadySmoked:
                    return "You already smoked your pack this show";
                default:
                    return null;
            }
        }

        static string QualitySuffix(StageBlendModifiers pack)
        {
            if (pack.IsBadBatch) return " (BAD BATCH)";
            if (pack.IsTopQuality) return " (top quality)";
            if (pack.IsPoorQuality) return " (poor)";
            return string.Empty;
        }

        static string Capitalized(string text) =>
            string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
    }
}
