using System;
using System.Collections.Generic;

namespace TrinomialPricer.Core
{
    /// <summary>
    /// Calculateur de dérivées numériques
    /// </summary>
    public class CalculateDerivatives
    {
        private readonly Func<double, double> _function;

        public CalculateDerivatives(Func<double, double> functionToDerivate)
        {
            _function = functionToDerivate;
        }

        public double CalculateFirstDerivative(double point, double h = 1e-5)
        {
            return (_function(point + h) - _function(point - h)) / (2 * h);
        }

        public double CalculateSecondDerivative(double point, double h = 1e-5)
        {
            return (_function(point + h) - 2 * _function(point) + _function(point - h)) / (h * h);
        }
    }

    /// <summary>
    /// Calcul des grecques d'une option par différences finies
    /// </summary>
    public class Greeks
    {
        public Market Market { get; set; }
        public Option Option { get; set; }

        public int N { get; set; }

        public Greeks(Market market, Option option, int n)
        {
            Market = market;
            Option = option;
            N = n;
        }

        public double ComputeOptionPriceFromAssetPrice(double s)
        {
            // Créer un nouveau marché avec le prix modifié
            var tempMarket = new Market(s, Market.Rate, Market.Sigma, Market.Dividend, Market.ExDivDate);
            var modelTree = new Tree(tempMarket, Option, N);
            return modelTree.GetOptionPrice();
        }

        public double ComputeOptionPriceFromVolatility(double sigma)
        {
            // Créer un nouveau marché avec la volatilité modifiée
            var tempMarket = new Market(Market.S0, Market.Rate, sigma, Market.Dividend, Market.ExDivDate);
            var modelTree = new Tree(tempMarket, Option, N);
            return modelTree.GetOptionPrice();
        }

        public double ComputeOptionPriceFromRate(double rate)
        {
            var tempMarket = new Market(Market.S0, rate, Market.Sigma, Market.Dividend, Market.ExDivDate);
            var modelTree = new Tree(tempMarket, Option, N);
            return modelTree.GetOptionPrice();
        }

        public double ComputeOptionPriceFromTime(double t)
        {
            var tempOption = new Option(Option.K, Option.Type, Option.Style, t);
            var modelTree = new Tree(Market, tempOption, N);
            return modelTree.GetOptionPrice();
        }

        public double ComputeDelta()
        {
            var calcDeriv = new CalculateDerivatives(ComputeOptionPriceFromAssetPrice);
            // Perturbation de 0.001€ sur le spot
            double delta = calcDeriv.CalculateFirstDerivative(Market.S0, h: 0.001);
            return delta;
        }

        public double ComputeGamma()
        {
            // Calcul direct avec formule de dérivée seconde
            double h = 1.0; // Pas d'1€ pour plus de stabilité

            double priceUp = ComputeOptionPriceFromAssetPrice(Market.S0 + h);
            double priceDown = ComputeOptionPriceFromAssetPrice(Market.S0 - h);
            double priceBase = ComputeOptionPriceFromAssetPrice(Market.S0);

            // Formule de dérivée seconde centrale: f''(x) ≈ [f(x+h) - 2f(x) + f(x-h)] / h²
            double gamma = (priceUp - 2 * priceBase + priceDown) / (h * h);

            return gamma;
        }

        public double ComputeTheta()
        {
            var calcDeriv = new CalculateDerivatives(ComputeOptionPriceFromTime);
            
            // Theta est la dérivée par rapport au temps, exprimée par jour
            // Perturbation de 1 jour (1/365 d'année)
            double thetaPerDay = -calcDeriv.CalculateFirstDerivative(Option.T, h: 1.0 / 365.0);
            return thetaPerDay;
        }

        public double ComputeVega()
        {
            var calcDeriv = new CalculateDerivatives(ComputeOptionPriceFromVolatility);
            // Vega pour 1% de volatilité (0.01)
            double vega = calcDeriv.CalculateFirstDerivative(Market.Sigma, h: 0.01);
            return vega;
        }

        public double ComputeRho()
        {
            var calcDeriv = new CalculateDerivatives(ComputeOptionPriceFromRate);
            // Rho pour 1% de taux (0.01)
            double rho = calcDeriv.CalculateFirstDerivative(Market.Rate, h: 0.01);
            return rho;
        }

        public Dictionary<string, double> CalculateAllGreeks()
        {
            var baseTree = new Tree(Market, Option, N);
            double basePrice = baseTree.GetOptionPrice();

            var greeks = new Dictionary<string, double>
            {
                ["delta"] = ComputeDelta(),
                ["gamma"] = ComputeGamma(),
                ["theta"] = ComputeTheta(),
                ["vega"] = ComputeVega(),
                ["rho"] = ComputeRho(),
                ["base_price"] = basePrice
            };

            return greeks;
        }
    }
}