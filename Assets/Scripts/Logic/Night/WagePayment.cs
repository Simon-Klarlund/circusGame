using System.Collections.Generic;

namespace CircusGame.Night
{
    /// <summary>What <see cref="WagePayment.Pay"/> did.</summary>
    public readonly struct WagePaymentResult
    {
        public WagePaymentResult(IReadOnlyList<CrewId> paid, IReadOnlyList<CrewId> unpaid, int cigarettesTaken)
        {
            Paid = paid;
            Unpaid = unpaid;
            CigarettesTaken = cigarettesTaken;
        }

        /// <summary>Crew paid by this call.</summary>
        public IReadOnlyList<CrewId> Paid { get; }

        /// <summary>Crew who were owed but could not be covered.</summary>
        public IReadOnlyList<CrewId> Unpaid { get; }

        public int CigarettesTaken { get; }
    }

    /// <summary>
    /// Takes the crew's wages out of the finished packs (#36, WG-6): cigarettes are taken from the packs on the back
    /// room workbench, the lowest-quality pack first so the best stock stays for customers, and crew are paid in
    /// <see cref="CrewId"/> order. A crew member is only paid when the packs cover the whole wage.
    /// </summary>
    public static class WagePayment
    {
        /// <summary>
        /// Pays every unpaid hired crew member it can out of <paramref name="workbench"/>, which is changed in place
        /// (emptied packs are removed), and marks them paid in <paramref name="wages"/>. Server only.
        /// </summary>
        public static WagePaymentResult Pay(CrewWages wages, CrewRoster roster, List<NightItem> workbench)
        {
            var paid = new List<CrewId>();
            var unpaid = new List<CrewId>();
            var taken = 0;
            for (var i = 0; i < CrewDefinition.All.Count; i++)
            {
                var id = (CrewId)i;
                var due = wages.Due(roster, id);
                if (due <= 0)
                {
                    continue;
                }

                if (Available(workbench) < due)
                {
                    unpaid.Add(id);
                    continue;
                }

                taken += Take(workbench, due);
                wages.MarkPaid(id);
                paid.Add(id);
            }

            return new WagePaymentResult(paid, unpaid, taken);
        }

        /// <summary>Wage points all packs on the bench are worth together.</summary>
        public static int Available(IReadOnlyList<NightItem> workbench)
        {
            var points = 0;
            foreach (var item in workbench)
            {
                if (item.Kind == NightItemKind.Pack)
                {
                    points += item.Count * CrewWages.CigarettePoints(item.Quality);
                }
            }

            return points;
        }

        static int Take(List<NightItem> workbench, int points)
        {
            var taken = 0;
            while (points > 0)
            {
                var index = -1;
                for (var i = 0; i < workbench.Count; i++)
                {
                    if (workbench[i].Kind == NightItemKind.Pack && (index < 0 || workbench[i].Quality < workbench[index].Quality))
                    {
                        index = i;
                    }
                }

                if (index < 0)
                {
                    break;
                }

                var pack = workbench[index];
                points -= CrewWages.CigarettePoints(pack.Quality);
                taken++;
                var left = pack.WithCount(pack.Count - 1);
                if (left.IsEmpty)
                {
                    workbench.RemoveAt(index);
                }
                else
                {
                    workbench[index] = left;
                }
            }

            return taken;
        }
    }
}
