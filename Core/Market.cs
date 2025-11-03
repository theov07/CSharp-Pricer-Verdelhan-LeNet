using System;

namespace TrinomialPricer.Core
{
    /// <summary>
    /// Paramètres de marché pour le pricing d'options
    /// </summary>
    public class Market
    {
        public double S0 { get; set; }           // Prix initial du sous-jacent
        public double Rate { get; set; }         // Taux sans risque
        public double Sigma { get; set; }        // Volatilité
        public double Dividend { get; set; }     // Montant du dividende
        public DateTime? ExDivDate { get; set; } // Date ex-dividende

        public Market(double s0, double rate, double sigma, double dividend = 0.0, DateTime? exDivDate = null)
        {
            S0 = s0;
            Rate = rate;
            Sigma = sigma;
            Dividend = dividend;
            ExDivDate = exDivDate;
        }
    }
}