namespace CircusGame.Decor
{
    /// <summary>Player-facing English lines for building decor (#502).</summary>
    public static class DecorTexts
    {
        public const string MenuTitle = "Build and decorate";

        public const string KeyHints = "0: build menu · Click: place · Scroll or , / .: turn · Right click: stop";

        public const string RemoveHint = "Click: pick up and move · Delete: take down";

        public static string CategoryName(DecorCategory category) =>
            category == DecorCategory.LightsAndFlags ? "Lights and flags" : category == DecorCategory.SignsAndGate ? "Signs and gate" : "Freakshow";

        public static string MaterialName(DecorMaterial material) =>
            material == DecorMaterial.Wood ? "Wood" : material == DecorMaterial.Fabric ? "Fabric" : "Paint";

        public static string Result(DecorResult result)
        {
            switch (result)
            {
                case DecorResult.Ok: return "Done.";
                case DecorResult.OutsideLot: return "That is outside the lot.";
                case DecorResult.InTheWay: return "That is in the way of the tent, a path, the caravan or the truck.";
                case DecorResult.TouchesAnother: return "Another piece is already there.";
                case DecorResult.TooMany: return "The lot is full of decor.";
                case DecorResult.TooManyOfKind: return "You only need one of those.";
                case DecorResult.NeedMaterials: return "Not enough materials. Buy more in the build menu.";
                case DecorResult.NotEnoughMoney: return "Not enough clean money.";
                case DecorResult.StockFull: return "The crew cannot hold more of that.";
                case DecorResult.TooFar: return "Too far away.";
                case DecorResult.UnknownPiece: return "No such piece.";
                default: return "You cannot build now.";
            }
        }

        public static string CostLine(DecorCost cost) => $"{cost.Wood} wood · {cost.Fabric} fabric · {cost.Paint} paint";

        public static string BuyLine(DecorMaterial material) =>
            $"Buy {DecorTuning.BundleUnits} {MaterialName(material).ToLowerInvariant()} ({UnitPrice(material) * DecorTuning.BundleUnits} lei)";

        public static int UnitPrice(DecorMaterial material) =>
            material == DecorMaterial.Wood ? DecorTuning.WoodPriceLei : material == DecorMaterial.Fabric ? DecorTuning.FabricPriceLei : DecorTuning.PaintPriceLei;

        /// <summary>The line on the result board: what the lot's decor added to this show.</summary>
        public static string BoardLine(double score)
        {
            var fill = (int)System.Math.Round(DecorScore.FillBonus(score) * 100.0);
            return $"Lot decor: +{fill}% seats filled, +{DecorScore.StartHype(score):0.#} start hype";
        }
    }
}
