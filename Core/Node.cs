using System;

#pragma warning disable CS8602 // Dereference of a possibly null reference.
#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.

namespace TrinomialPricer.Core
{
    /// <summary>
    /// Nœud de l'arbre trinomial avec calcul des probabilités
    /// </summary>
    public class Node
    {
        public double Value { get; set; }         // Prix du sous-jacent
        public int Step { get; set; }             // Étape dans l'arbre
        public Tree Tree { get; set; }            // Référence à l'arbre
        public double OptionPrice { get; set; }   // Prix de l'option
        public double CumProb { get; set; }       // Probabilité cumulée

        // Voisins dans l'arbre
        public Node? UpNeighbor { get; set; }
        public Node? DownNeighbor { get; set; }
        public Node? BackwardNeighbor { get; set; }
        public Node? ForwardUpNeighbor { get; set; }
        public Node? ForwardMidNeighbor { get; set; }
        public Node? ForwardDownNeighbor { get; set; }

        // Probabilités de transition

        public double ProbForwardUpNeighbor { get; set; }
        public double ProbForwardMidNeighbor { get; set; }
        public double ProbForwardDownNeighbor { get; set; }

        public double ProbUp => ProbForwardUpNeighbor;
        public double ProbMid => ProbForwardMidNeighbor;
        public double ProbDown => ProbForwardDownNeighbor;

        public Node(double value, int step, Tree tree)
        {
            Value = value;
            Step = step;
            Tree = tree;
            OptionPrice = 0;
            CumProb = 0;
        }

        public string GetId()
        {
            return $"node_{Step}_{Math.Round(Value, 8).GetHashCode()}";
        }

        /// <summary>
        /// Calcule les probabilités de transition vers les nœuds suivants
        /// </summary>
        public void ComputeProbabilities()
        {
            double alpha = GetAlpha();

            double forwardValue = Value * Math.Exp(Tree.Market.Rate * Tree.DeltaT);
            double esperance;
            
            // Ajustement pour dividende si nécessaire
            if (Tree.DividendStep == (Step + 1))
            {
                esperance = forwardValue - Tree.Market.Dividend;
            }
            else
            {
                esperance = forwardValue;
            }

            double variance = Math.Pow(Value, 2) * Math.Exp(2 * Tree.Market.Rate * Tree.DeltaT) * 
                             (Math.Exp(Math.Pow(Tree.Market.Sigma, 2) * Tree.DeltaT) - 1);

            if (ForwardMidNeighbor == null)
            {
                throw new InvalidOperationException("ForwardMidNeighbor est manquant avant calcul des probabilités");
            }

            double midValue = ForwardMidNeighbor.Value;

            double pDown = ((Math.Pow(midValue, -2) * (variance + Math.Pow(esperance, 2)) - 1 - 
                           (alpha + 1) * (esperance / midValue - 1)) / 
                           ((1 - alpha) * (Math.Pow(alpha, -2) - 1)));
            
            double pUp = (esperance / midValue - 1 - (1 / alpha - 1) * pDown) / (alpha - 1);
            double pMid = 1 - pUp - pDown;

            ProbForwardUpNeighbor = pUp;
            ProbForwardMidNeighbor = pMid;
            ProbForwardDownNeighbor = pDown;

            if (double.IsNaN(CumProb))
            {
                CumProb = 1.0;
            }

            if (ForwardUpNeighbor != null)
            {
                if (double.IsNaN(ForwardUpNeighbor.CumProb))
                {
                    ForwardUpNeighbor.CumProb = 0.0;
                }
                ForwardUpNeighbor.CumProb += CumProb * ProbForwardUpNeighbor;
            }

            if (ForwardMidNeighbor != null)
            {
                if (double.IsNaN(ForwardMidNeighbor.CumProb))
                {
                    ForwardMidNeighbor.CumProb = 0.0;
                }
                ForwardMidNeighbor.CumProb += CumProb * ProbForwardMidNeighbor;
            }

            if (ForwardDownNeighbor != null)
            {
                if (double.IsNaN(ForwardDownNeighbor.CumProb))
                {
                    ForwardDownNeighbor.CumProb = 0.0;
                }
                ForwardDownNeighbor.CumProb += CumProb * ProbForwardDownNeighbor;
            }
        }

        public void CalculateOptionPrice(double r, double deltaT)
        {
            if (ForwardUpNeighbor == null && ForwardMidNeighbor == null && ForwardDownNeighbor == null)
            {
                return;
            }

            double discountFactor = Math.Exp(-r * deltaT);

            double price;

            if (ForwardUpNeighbor == null && ForwardDownNeighbor == null)
            {
                price = ProbForwardMidNeighbor * ForwardMidNeighbor.OptionPrice * discountFactor;
            }
            else
            {
                price = (ProbForwardUpNeighbor * ForwardUpNeighbor.OptionPrice +
                        ProbForwardMidNeighbor * ForwardMidNeighbor.OptionPrice +
                        ProbForwardDownNeighbor * ForwardDownNeighbor.OptionPrice) * discountFactor;
            }

            if (Tree.Option.Style == "american")
            {
                double immediateExerciseValue = Tree.Option.Payoff(Value);
                OptionPrice = Math.Max(price, immediateExerciseValue);
            }
            else
            {
                OptionPrice = price;
            }
        }

        public double GetAlpha()
        {
            if (double.IsNaN(Tree.DeltaT))
            {
                throw new InvalidOperationException("DeltaT n'est pas défini dans l'arbre.");
            }

            double alpha = Math.Exp(Tree.Market.Sigma * Math.Sqrt(3 * Tree.DeltaT));
            return alpha;
        }

        public void Monomial()
        {
            ForwardDownNeighbor = null;
            ForwardUpNeighbor = null;
            ProbForwardMidNeighbor = 1.0;
        }
    }
}