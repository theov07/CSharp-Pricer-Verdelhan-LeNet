using System;

namespace TrinomialPricer.Core
{
    /// <summary>
    /// Définition d'une option (call/put, européenne/américaine)
    /// </summary>
    public class Option
    {
        public double K { get; set; }            // Prix d'exercice (strike)
        public string Type { get; set; }         // "call" ou "put"
        public string Style { get; set; }        // "european" ou "american"
        public double T { get; set; }            // Temps jusqu'à maturité
        public DateTime? StartDate { get; set; } // Date de début
        public DateTime? EndDate { get; set; }   // Date de maturité

        public Option(double k, string optType = "call", string style = "european", double? t = null)
        {
            K = k;
            Type = optType.ToLower();
            Style = style.ToLower();
            
            if (t.HasValue)
            {
                T = t.Value;
                StartDate = null;
                EndDate = null;
            }
            else
            {
                throw new ArgumentException("Soit T, soit startDate et maturityDate doivent être fournis");
            }
        }

        public Option(double k, string optType, string style, DateTime startDate, DateTime maturityDate)
        {
            K = k;
            Type = optType.ToLower();
            Style = style.ToLower();
            StartDate = startDate;
            EndDate = maturityDate;
            T = (maturityDate - startDate).TotalDays / 365.0;
        }

        public Option(double k, string optType, string style, string startDate, string maturityDate)
        {
            K = k;
            Type = optType.ToLower();
            Style = style.ToLower();
            
            if (!DateTime.TryParse(startDate, out DateTime parsedStartDate) ||
                !DateTime.TryParse(maturityDate, out DateTime parsedMaturityDate))
            {
                throw new ArgumentException("Format de date invalide. Utilisez YYYY-MM-DD");
            }
            
            StartDate = parsedStartDate;
            EndDate = parsedMaturityDate;
            T = (parsedMaturityDate - parsedStartDate).TotalDays / 365.0;
        }

        /// <summary>
        /// Calcule le payoff de l'option à l'échéance
        /// </summary>
        public double Payoff(double s)
        {
            switch (Type)
            {
                case "call":
                    return Math.Max(s - K, 0);
                case "put":
                    return Math.Max(K - s, 0);
                default:
                    throw new ArgumentException("Type d'option invalide : doit être 'call' ou 'put'");
            }
        }
    }
}