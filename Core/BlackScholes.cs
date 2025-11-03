using System;
using System.Collections.Generic;

namespace TrinomialPricer.Core
{
    /// <summary>
    /// Modèle Black-Scholes pour le pricing analytique d'options européennes
    /// </summary>
    public class BlackScholes
    {
        // Paramètres du marché
        public double S { get; set; }      // Prix du sous-jacent
        public double K { get; set; }      // Strike de l'option
        public double T { get; set; }      // Temps jusqu'à maturité
        public double R { get; set; }      // Taux sans risque
        public double Sigma { get; set; }  // Volatilité

        // Paramètres calculés pour Black-Scholes
        public double D1 { get; private set; }
        public double D2 { get; private set; }

        public BlackScholes(double s, double k, double t, double r, double sigma)
        {
            S = s;
            K = k;
            T = t;
            R = r;
            Sigma = sigma;

            CalculateDParameters();
        }

        /// <summary>
        /// Calcule les paramètres D1 et D2 du modèle Black-Scholes
        /// </summary>
        private void CalculateDParameters()
        {
            if (T <= 0)
            {
                D1 = S > K ? double.PositiveInfinity : double.NegativeInfinity;
                D2 = D1;
            }
            else
            {
                D1 = (Math.Log(S / K) + (R + 0.5 * Sigma * Sigma) * T) / (Sigma * Math.Sqrt(T));
                D2 = D1 - Sigma * Math.Sqrt(T);
            }
        }

        /// <summary>
        /// Prix d'un call européen selon Black-Scholes
        /// </summary>
        public double CallPrice()
        {
            if (T <= 0)
            {
                return Math.Max(S - K, 0);
            }

            double callPrice = S * NormalCdf(D1) - K * Math.Exp(-R * T) * NormalCdf(D2);
            return callPrice;
        }

        /// <summary>
        /// Prix d'un put européen selon Black-Scholes
        /// </summary>
        public double PutPrice()
        {
            if (T <= 0)
            {
                return Math.Max(K - S, 0);
            }

            double putPrice = K * Math.Exp(-R * T) * NormalCdf(-D2) - S * NormalCdf(-D1);
            return putPrice;
        }

        /// <summary>
        /// Prix générique d'une option (call ou put)
        /// </summary>
        public double Price(string optionType = "call")
        {
            switch (optionType.ToLower())
            {
                case "call":
                    return CallPrice();
                case "put":
                    return PutPrice();
                default:
                    throw new ArgumentException("optionType doit être 'call' ou 'put'");
            }
        }

        /// <summary>
        /// Fonction de répartition de la loi normale centrée réduite
        /// Approximation d'Abramowitz & Stegun
        /// </summary>
        public double Delta(string optionType = "call")
        {
            if (T <= 0)
            {
                if (optionType.ToLower() == "call")
                {
                    return S > K ? 1.0 : 0.0;
                }
                else
                {
                    return S < K ? -1.0 : 0.0;
                }
            }

            switch (optionType.ToLower())
            {
                case "call":
                    return NormalCdf(D1);
                case "put":
                    return NormalCdf(D1) - 1;
                default:
                    throw new ArgumentException("optionType doit être 'call' ou 'put'");
            }
        }

        public double Gamma()
        {
            if (T <= 0)
            {
                return 0.0;
            }

            return NormalPdf(D1) / (S * Sigma * Math.Sqrt(T));
        }

        public double Theta(string optionType = "call")
        {
            if (T <= 0)
            {
                return 0.0;
            }

            double firstTerm = -S * NormalPdf(D1) * Sigma / (2 * Math.Sqrt(T));

            switch (optionType.ToLower())
            {
                case "call":
                    double secondTermCall = -R * K * Math.Exp(-R * T) * NormalCdf(D2);
                    return firstTerm + secondTermCall;
                case "put":
                    double secondTermPut = R * K * Math.Exp(-R * T) * NormalCdf(-D2);
                    return firstTerm + secondTermPut;
                default:
                    throw new ArgumentException("optionType doit être 'call' ou 'put'");
            }
        }

        public double Vega()
        {
            if (T <= 0)
            {
                return 0.0;
            }

            return S * NormalPdf(D1) * Math.Sqrt(T);
        }

        public double Rho(string optionType = "call")
        {
            if (T <= 0)
            {
                return 0.0;
            }

            switch (optionType.ToLower())
            {
                case "call":
                    return K * T * Math.Exp(-R * T) * NormalCdf(D2);
                case "put":
                    return -K * T * Math.Exp(-R * T) * NormalCdf(-D2);
                default:
                    throw new ArgumentException("optionType doit être 'call' ou 'put'");
            }
        }

        public Dictionary<string, double> GetGreeks(string optionType = "call")
        {
            return new Dictionary<string, double>
            {
                ["delta"] = Delta(optionType),
                ["gamma"] = Gamma(),
                ["theta"] = Theta(optionType),
                ["vega"] = Vega(),
                ["rho"] = Rho(optionType)
            };
        }

        private static double NormalPdf(double x)
        {
            return Math.Exp(-0.5 * x * x) / Math.Sqrt(2 * Math.PI);
        }

        private static double NormalCdf(double x)
        {
            
            double L = Math.Abs(x);
            double K = 1.0 / (1.0 + 0.2316419 * L);
            double w = 1.0 - 1.0 / Math.Sqrt(2 * Math.PI) * Math.Exp(-L * L / 2.0) * 
                      (0.31938153 * K - 0.356563782 * K * K + 1.781477937 * K * K * K - 
                       1.821255978 * K * K * K * K + 1.330274429 * K * K * K * K * K);

            if (x > 0)
            {
                return w;
            }
            else
            {
                return 1.0 - w;
            }
        }
    }
}