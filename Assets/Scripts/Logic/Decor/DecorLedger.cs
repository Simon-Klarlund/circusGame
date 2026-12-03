using System;
using System.Collections.Generic;
using CircusGame.Economy;

namespace CircusGame.Decor
{
    /// <summary>
    /// The crew's decor (#502): the standing pieces and the stock of building materials. The host owns the real one and decides every
    /// change (money through the <see cref="SharedWallet"/>, never from a client); clients keep a copy with <see cref="SetState"/>.
    /// Anyone in the crew can build, so a piece belongs to the lot, not to a player.
    /// </summary>
    public sealed class DecorLedger
    {
        readonly List<DecorPiece> m_Pieces = new List<DecorPiece>();
        int m_NextId = 1;

        public IReadOnlyList<DecorPiece> Pieces => m_Pieces;

        /// <summary>Materials the crew has bought and not yet built with.</summary>
        public DecorCost Stock { get; private set; }

        public int NextId => m_NextId;

        /// <summary>The decor score of what stands now.</summary>
        public double Score => DecorScore.Of(m_Pieces);

        public int Count(DecorKind kind)
        {
            var count = 0;
            foreach (var piece in m_Pieces)
            {
                if (piece.Kind == kind)
                {
                    count++;
                }
            }

            return count;
        }

        public bool TryGet(int id, out DecorPiece piece)
        {
            foreach (var candidate in m_Pieces)
            {
                if (candidate.Id == id)
                {
                    piece = candidate;
                    return true;
                }
            }

            piece = default;
            return false;
        }

        /// <summary>A new game: nothing built, nothing in stock.</summary>
        public void Clear()
        {
            m_Pieces.Clear();
            Stock = default;
            m_NextId = 1;
        }

        /// <summary>Buys <see cref="DecorTuning.BundleUnits"/> units of a material with clean money.</summary>
        public DecorResult TryBuy(DecorMaterial material, SharedWallet wallet)
        {
            if (wallet == null)
            {
                return DecorResult.NotAvailable;
            }

            var bundle = new DecorCost(material == DecorMaterial.Wood ? DecorTuning.BundleUnits : 0,
                material == DecorMaterial.Fabric ? DecorTuning.BundleUnits : 0, material == DecorMaterial.Paint ? DecorTuning.BundleUnits : 0);
            if (Stock.Of(material) + DecorTuning.BundleUnits > DecorTuning.MaxStock)
            {
                return DecorResult.StockFull;
            }

            if (!wallet.TrySpendClean(bundle.Lei))
            {
                return DecorResult.NotEnoughMoney;
            }

            Stock = Stock.Plus(bundle);
            return DecorResult.Ok;
        }

        /// <summary>Builds a piece from the stock at the snapped spot. <paramref name="id"/> is the new piece's id when it works.</summary>
        public DecorResult TryPlace(DecorKind kind, float x, float z, byte yawStep, IReadOnlyList<DecorZone> zones, out int id)
        {
            id = 0;
            var definition = DecorCatalog.Get(kind);
            if (definition == null)
            {
                return DecorResult.UnknownPiece;
            }

            if (m_Pieces.Count >= DecorTuning.MaxPieces)
            {
                return DecorResult.TooMany;
            }

            if (definition.MaxCount > 0 && Count(kind) >= definition.MaxCount)
            {
                return DecorResult.TooManyOfKind;
            }

            x = DecorRules.Snap(x);
            z = DecorRules.Snap(z);
            var spot = DecorRules.CheckSpot(kind, x, z, yawStep, m_Pieces, 0, zones);
            if (spot != DecorResult.Ok)
            {
                return spot;
            }

            if (!Stock.Covers(definition.Cost))
            {
                return DecorResult.NeedMaterials;
            }

            Stock = Stock.Minus(definition.Cost);
            id = m_NextId++;
            m_Pieces.Add(new DecorPiece(id, kind, x, z, yawStep));
            return DecorResult.Ok;
        }

        /// <summary>Moves a standing piece for free.</summary>
        public DecorResult TryMove(int id, float x, float z, byte yawStep, IReadOnlyList<DecorZone> zones)
        {
            var index = m_Pieces.FindIndex(p => p.Id == id);
            if (index < 0)
            {
                return DecorResult.NotAvailable;
            }

            x = DecorRules.Snap(x);
            z = DecorRules.Snap(z);
            var piece = m_Pieces[index];
            var spot = DecorRules.CheckSpot(piece.Kind, x, z, yawStep, m_Pieces, id, zones);
            if (spot != DecorResult.Ok)
            {
                return spot;
            }

            m_Pieces[index] = piece.At(x, z, yawStep);
            return DecorResult.Ok;
        }

        /// <summary>Takes a piece down and gives back <see cref="DecorTuning.RefundShare"/> of its materials.</summary>
        public DecorResult TryRemove(int id)
        {
            var index = m_Pieces.FindIndex(p => p.Id == id);
            if (index < 0)
            {
                return DecorResult.NotAvailable;
            }

            var back = DecorCatalog.Get(m_Pieces[index].Kind).Cost.Share(DecorTuning.RefundShare);
            var stock = Stock.Plus(back);
            Stock = new DecorCost(Math.Min(stock.Wood, DecorTuning.MaxStock), Math.Min(stock.Fabric, DecorTuning.MaxStock), Math.Min(stock.Paint, DecorTuning.MaxStock));
            m_Pieces.RemoveAt(index);
            return DecorResult.Ok;
        }

        /// <summary>Copies the host's state on a client (or restores a save). Pieces of an unknown kind are dropped.</summary>
        public void SetState(DecorCost stock, int nextId, IEnumerable<DecorPiece> pieces)
        {
            Stock = stock;
            m_NextId = Math.Max(1, nextId);
            m_Pieces.Clear();
            foreach (var piece in pieces)
            {
                if (DecorCatalog.Get(piece.Kind) != null && m_Pieces.Count < DecorTuning.MaxPieces)
                {
                    m_Pieces.Add(piece);
                }
            }
        }
    }
}
