using System;
using System.Collections.Generic;
using System.Linq;

#pragma warning disable CS8602 // Dereference of a possibly null reference.
#pragma warning disable CS8603 // Possible null reference return.
#pragma warning disable CS8600 // Converting null literal or possible null value to non-nullable type.

namespace TrinomialPricer.Core
{
    /// <summary>
    /// Arbre trinomial pour le pricing d'options avec dividendes
    /// </summary>
    public class Tree
    {
        public int N { get; set; }                     // Nombre d'étapes
        public Market Market { get; set; }             // Paramètres de marché
        public Option Option { get; set; }             // Option à pricer
        public double Threshold { get; set; }          // Seuil de pruning
        public List<List<Node>> NodesByStep { get; set; } // Nœuds par étape
        public Node? Root { get; set; }                // Nœud racine
        public double DeltaT { get; set; }             // Pas de temps
        public int? DividendStep { get; set; }         // Étape du dividende
        public Node? LastTrunc { get; set; }           // Dernier nœud tronqué

        public Tree(Market market, Option option, int n, double threshold = 0.0)
        {
            N = n;
            Market = market;
            Option = option;
            Threshold = threshold;
            NodesByStep = new List<List<Node>>();
        }

        /// <summary>
        /// Construit l'arbre trinomial et calcule le prix de l'option
        /// </summary>
        public void BuildTree(double threshold = 0)
        {
            Root = new Node(Market.S0, 0, this);
            DeltaT = Option.T / N;

            NodesByStep = new List<List<Node>>();
            for (int i = 0; i <= N; i++)
            {
                NodesByStep.Add(new List<Node>());
            }
            NodesByStep[0] = new List<Node> { Root };

            Root.CumProb = 1.0;
            Threshold = threshold;

            if (Market.ExDivDate.HasValue && Market.Dividend != 0)
            {
                double relativeTime;
                
                if (Option.StartDate.HasValue && Option.EndDate.HasValue)
                {
                    int daysToExDiv = (Market.ExDivDate.Value - Option.StartDate.Value).Days;
                    int daysToMaturity = (Option.EndDate.Value - Option.StartDate.Value).Days;
                    relativeTime = (double)daysToExDiv / daysToMaturity;
                }
                else
                {
                    DateTime today = DateTime.Today;
                    int daysToExDiv = (Market.ExDivDate.Value - today).Days;
                    double daysToMaturity = Option.T * 365;
                    relativeTime = daysToExDiv / daysToMaturity;
                }

                DividendStep = (int)Math.Ceiling(relativeTime * N);
            }
            else
            {
                DividendStep = null;
            }

            for (int step = 0; step < N; step++)
            {
                BuildNextStep(step);
            }

            if (DividendStep.HasValue && Market.Dividend != 0)
            {
                ApplyDividendToStep(DividendStep.Value);
            }

            LastTrunc = NodesByStep.LastOrDefault()?.FirstOrDefault();
        }

        public Node FindNodeByValue(double targetValue, int step, double tolerance = 1e-8)
        {
            if (step >= NodesByStep.Count)
            {
                return null;
            }

            foreach (var node in NodesByStep[step])
            {
                if (Math.Abs(node.Value - targetValue) < tolerance)
                {
                    return node;
                }
            }
            return null;
        }

        public void AddNodeToStep(Node node, int step)
        {
            if (step < NodesByStep.Count)
            {
                if (!NodesByStep[step].Contains(node))
                {
                    NodesByStep[step].Add(node);
                }
            }
        }

        /// <summary>
        /// Construit l'étape suivante de l'arbre avec recombinaison
        /// </summary>
        public void BuildNextStep(int currentStep)
        {
            int nextStep = currentStep + 1;
            var nextNodes = new List<Node>();

            foreach (var node in NodesByStep[currentStep])
            {
                if (node.CumProb < Threshold)
                {
                    continue; 
                }

                double alpha = node.GetAlpha();

                double midValue = node.Value * Math.Exp(Market.Rate * DeltaT);
                double upValue = midValue * alpha;
                double downValue = midValue / alpha;

                Node upNode = FindOrCreateNode(upValue, nextStep, nextNodes);
                Node midNode = FindOrCreateNode(midValue, nextStep, nextNodes);
                Node downNode = FindOrCreateNode(downValue, nextStep, nextNodes);

                node.ForwardUpNeighbor = upNode;
                node.ForwardMidNeighbor = midNode;
                node.ForwardDownNeighbor = downNode;

                if (midNode.BackwardNeighbor == null)
                {
                    midNode.BackwardNeighbor = node;
                }

                midNode.UpNeighbor = upNode;
                midNode.DownNeighbor = downNode;
                upNode.DownNeighbor = midNode;
                downNode.UpNeighbor = midNode;

                node.ComputeProbabilities();
            }

            nextNodes.Sort((n1, n2) => n2.Value.CompareTo(n1.Value));
            NodesByStep[nextStep] = nextNodes;
        }

        public Node FindOrCreateNode(double targetValue, int step, List<Node> nodesList, double tolerance = 1e-8)
        {
            foreach (var node in nodesList)
            {
                if (Math.Abs(node.Value - targetValue) < tolerance)
                {
                    return node;
                }
            }

            var newNode = new Node(targetValue, step, this);
            nodesList.Add(newNode);
            return newNode;
        }

        public Node ComputePayoff()
        {
            Node lastNode = LastTrunc;
            Node trunc = LastTrunc;
            trunc.OptionPrice = trunc.Tree.Option.Payoff(lastNode.Value);

            while (lastNode.DownNeighbor != null)
            {
                lastNode = lastNode.DownNeighbor;
                lastNode.OptionPrice = lastNode.Tree.Option.Payoff(lastNode.Value);
            }

            lastNode = trunc;

            while (lastNode.UpNeighbor != null)
            {
                lastNode = lastNode.UpNeighbor;
                lastNode.OptionPrice = lastNode.Tree.Option.Payoff(lastNode.Value);
            }

            return trunc;
        }

        public void Backpropagation()
        {
            for (int step = N - 1; step >= 0; step--)
            {
                foreach (var node in NodesByStep[step])
                {
                    node.CalculateOptionPrice(Market.Rate, DeltaT);
                }
            }
        }

        public double CalculateOptionPrice()
        {
            ComputePayoff();
            Backpropagation();
            return Root.OptionPrice;
        }

        public void ApplyDividendToStep(int step)
        {
            if (step < NodesByStep.Count && Market.Dividend != 0)
            {
                foreach (var node in NodesByStep[step])
                {
                    node.Value -= Market.Dividend;
                }
            }
        }

        public double GetOptionPrice(double? threshold = null)
        {
            if (!threshold.HasValue)
            {
                threshold = Threshold;
            }
            BuildTree(threshold.Value);
            return CalculateOptionPrice();
        }

        public int GetNodeCount()
        {
            int count = 0;
            Node node = Root;
            
            while (node != null)
            {
                count++;
                Node downNode = node.DownNeighbor;
                while (downNode != null)
                {
                    count++;
                    downNode = downNode.DownNeighbor;
                }
                node = node.ForwardMidNeighbor;
            }
            return count;
        }
    }
}