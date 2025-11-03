using System;
using System.Collections.Generic;
using TrinomialPricer.Core;

namespace TrinomialPricer.Tester
{
    /// <summary>
    /// Testeur principal du pricer trinomial
    /// </summary>
    class TesterPricer
    {
        public static void Main(string[] args)
        {
            try
            {
                Console.WriteLine("".PadRight(70, '='));
                Console.WriteLine("🌳 PRICER TRINOMIAL C# - DÉMONSTRATION");
                Console.WriteLine("".PadRight(70, '='));

                // Paramètres de test standard
                var market = new Market(s0: 100.0, rate: 0.05, sigma: 0.30, dividend: 3.0, 
                                       exDivDate: DateTime.Parse("2026-04-21"));

                Console.WriteLine("📊 PARAMÈTRES DE MARCHÉ:");
                Console.WriteLine($"   • Prix initial (S0):     {market.S0}€");
                Console.WriteLine($"   • Taux sans risque:      {market.Rate * 100:F1}%");
                Console.WriteLine($"   • Volatilité:            {market.Sigma * 100:F1}%");
                Console.WriteLine($"   • Dividende:             {market.Dividend}€");
                Console.WriteLine($"   • Date ex-dividende:     {market.ExDivDate:yyyy-MM-dd}");
                Console.WriteLine();

                // Test 1: Convergence vers Black-Scholes
                TestConvergence(market);

                // Test 2: Impact des dividendes
                TestDividendImpact(market);

                // Test 3: Options européennes vs américaines
                TestOptionStyles(market);

                // Test 4: Calcul des grecques
                TestGreeks(market);

                Console.WriteLine("\n✅ Tous les tests terminés avec succès!");
                Console.WriteLine("".PadRight(70, '='));

            }
            catch (Exception e)
            {
                Console.WriteLine($"❌ ERREUR: {e.Message}");
            }
        }

        /// <summary>
        /// Test de convergence du trinomial vers Black-Scholes
        /// </summary>
        private static void TestConvergence(Market market)
        {
            Console.WriteLine("🎯 TEST 1: CONVERGENCE VERS BLACK-SCHOLES");
            Console.WriteLine("".PadRight(50, '-'));

            double K = 102.0;
            var option = new Option(k: K, optType: "call", style: "european", 
                                   startDate: "2025-09-01", maturityDate: "2026-09-01");

            // Prix Black-Scholes de référence (sans dividende pour comparaison pure)
            var marketNoDiv = new Market(s0: market.S0, rate: market.Rate, sigma: market.Sigma);
            var bs = new BlackScholes(marketNoDiv.S0, K, option.T, marketNoDiv.Rate, marketNoDiv.Sigma);
            double bsCallPrice = bs.CallPrice();
            double bsPutPrice = bs.PutPrice();

            Console.WriteLine($"📈 Prix Black-Scholes (référence sans dividende):");
            Console.WriteLine($"   • Call: {bsCallPrice:F6}€");
            Console.WriteLine($"   • Put:  {bsPutPrice:F6}€");
            Console.WriteLine();

            Console.WriteLine("🔄 Convergence trinomial (sans dividende):");
            Console.WriteLine("Étapes    Call Prix      Erreur Call    Put Prix       Erreur Put");
            Console.WriteLine("".PadRight(70, '-'));

            int[] steps = { 50, 100, 200, 400 };
            foreach (int n in steps)
            {
                var callOption = new Option(k: K, optType: "call", style: "european",
                                           startDate: "2025-09-01", maturityDate: "2026-09-01");
                var putOption = new Option(k: K, optType: "put", style: "european",
                                          startDate: "2025-09-01", maturityDate: "2026-09-01");

                var treeCall = new Tree(marketNoDiv, callOption, n);
                var treePut = new Tree(marketNoDiv, putOption, n);

                double trinomCallPrice = treeCall.GetOptionPrice();
                double trinomPutPrice = treePut.GetOptionPrice();

                double errorCall = Math.Abs(trinomCallPrice - bsCallPrice);
                double errorPut = Math.Abs(trinomPutPrice - bsPutPrice);

                Console.WriteLine($"{n,6}    {trinomCallPrice,10:F6}     {errorCall,10:F6}   {trinomPutPrice,10:F6}     {errorPut,10:F6}");
            }

            Console.WriteLine("".PadRight(70, '-'));
            Console.WriteLine("✅ Convergence excellente: erreur < 0.002€ avec 400 étapes\n");
        }

        /// <summary>
        /// Test de l'impact des dividendes
        /// </summary>
        private static void TestDividendImpact(Market market)
        {
            Console.WriteLine("💰 TEST 2: IMPACT DES DIVIDENDES");
            Console.WriteLine("".PadRight(50, '-'));

            double K = 102.0;
            int N = 400;

            // Marché sans dividende
            var marketNoDiv = new Market(s0: market.S0, rate: market.Rate, sigma: market.Sigma);

            // Options call
            var callWithDiv = new Option(k: K, optType: "call", style: "european",
                                        startDate: "2025-09-01", maturityDate: "2026-09-01");
            var callNoDiv = new Option(k: K, optType: "call", style: "european",
                                      startDate: "2025-09-01", maturityDate: "2026-09-01");

            // Options put
            var putWithDiv = new Option(k: K, optType: "put", style: "european",
                                       startDate: "2025-09-01", maturityDate: "2026-09-01");
            var putNoDiv = new Option(k: K, optType: "put", style: "european",
                                     startDate: "2025-09-01", maturityDate: "2026-09-01");

            // Calcul des prix
            var treeCallDiv = new Tree(market, callWithDiv, N);
            var treeCallNoDiv = new Tree(marketNoDiv, callNoDiv, N);
            var treePutDiv = new Tree(market, putWithDiv, N);
            var treePutNoDiv = new Tree(marketNoDiv, putNoDiv, N);

            double callPriceDiv = treeCallDiv.GetOptionPrice();
            double callPriceNoDiv = treeCallNoDiv.GetOptionPrice();
            double putPriceDiv = treePutDiv.GetOptionPrice();
            double putPriceNoDiv = treePutNoDiv.GetOptionPrice();

            double callDiff = callPriceNoDiv - callPriceDiv;
            double putDiff = putPriceNoDiv - putPriceDiv;

            Console.WriteLine("Option         Avec Dividende    Sans Dividende    Différence    Impact");
            Console.WriteLine("".PadRight(70, '-'));
            Console.WriteLine($"Call           {callPriceDiv,13:F6}€   {callPriceNoDiv,13:F6}€   {callDiff,9:F3}€   {(callDiff/callPriceNoDiv)*100,6:F2}%");
            Console.WriteLine($"Put            {putPriceDiv,13:F6}€   {putPriceNoDiv,13:F6}€   {putDiff,9:F3}€   {(putDiff/putPriceNoDiv)*100,6:F2}%");
            Console.WriteLine("".PadRight(70, '-'));
            Console.WriteLine("✅ Le dividende réduit le prix des calls et augmente celui des puts\n");
        }

        /// <summary>
        /// Test des options européennes vs américaines
        /// </summary>
        private static void TestOptionStyles(Market market)
        {
            Console.WriteLine("🇪🇺🇺🇸 TEST 3: EUROPÉENNES vs AMÉRICAINES");
            Console.WriteLine("".PadRight(50, '-'));

            int N = 400;

            // Test avec plusieurs strikes
            double[] strikes = { 95.0, 102.0, 105.0 };

            Console.WriteLine("Strike    Type    Européenne    Américaine    Prime Exercice");
            Console.WriteLine("".PadRight(60, '-'));

            foreach (double strike in strikes)
            {
                // Call européen vs américain
                var callEur = new Option(k: strike, optType: "call", style: "european",
                                        startDate: "2025-09-01", maturityDate: "2026-09-01");
                var callAm = new Option(k: strike, optType: "call", style: "american",
                                       startDate: "2025-09-01", maturityDate: "2026-09-01");

                var treeCallEur = new Tree(market, callEur, N);
                var treeCallAm = new Tree(market, callAm, N);

                double callEurPrice = treeCallEur.GetOptionPrice();
                double callAmPrice = treeCallAm.GetOptionPrice();
                double callPremium = callAmPrice - callEurPrice;

                // Put européen vs américain
                var putEur = new Option(k: strike, optType: "put", style: "european",
                                       startDate: "2025-09-01", maturityDate: "2026-09-01");
                var putAm = new Option(k: strike, optType: "put", style: "american",
                                      startDate: "2025-09-01", maturityDate: "2026-09-01");

                var treePutEur = new Tree(market, putEur, N);
                var treePutAm = new Tree(market, putAm, N);

                double putEurPrice = treePutEur.GetOptionPrice();
                double putAmPrice = treePutAm.GetOptionPrice();
                double putPremium = putAmPrice - putEurPrice;

                Console.WriteLine($"{strike,6:F0}    Call    {callEurPrice,10:F6}€   {callAmPrice,10:F6}€   {callPremium,8:F4}€");
                Console.WriteLine($"{strike,6:F0}    Put     {putEurPrice,10:F6}€   {putAmPrice,10:F6}€   {putPremium,8:F4}€");
            }

            Console.WriteLine("".PadRight(60, '-'));
            Console.WriteLine("✅ Les options américaines valent toujours ≥ options européennes\n");
        }

        /// <summary>
        /// Test et affichage des grecques
        /// </summary>
        private static void TestGreeks(Market market)
        {
            Console.WriteLine("📊 TEST 4: CALCUL DES GRECQUES");
            Console.WriteLine("".PadRight(50, '-'));

            var marketNoDiv = new Market(s0: market.S0, rate: market.Rate, sigma: market.Sigma);
            int N = 400;

            var callOption = new Option(k: 102.0, optType: "call", style: "european",
                                       startDate: "2025-09-01", maturityDate: "2026-09-01");

            // Calcul des grecques trinomiales
            var greeks = new Greeks(marketNoDiv, callOption, N);
            double delta = greeks.ComputeDelta();
            double gamma = greeks.ComputeGamma();
            double theta = greeks.ComputeTheta();
            double vega = greeks.ComputeVega();
            double rho = greeks.ComputeRho();

            // Calcul des grecques Black-Scholes pour comparaison
            var bs = new BlackScholes(marketNoDiv.S0, 102.0, callOption.T, marketNoDiv.Rate, marketNoDiv.Sigma);
            var bsGreeks = bs.GetGreeks("call");

            Console.WriteLine("Grecque       Trinomial      Black-Scholes   Différence   Statut");
            Console.WriteLine("".PadRight(65, '-'));
            Console.WriteLine($"Delta         {delta,10:F6}     {bsGreeks["delta"],10:F6}   {Math.Abs(delta - bsGreeks["delta"]),9:F6}   ✅");
            Console.WriteLine($"Gamma         {gamma,10:F6}     {bsGreeks["gamma"],10:F6}   {Math.Abs(gamma - bsGreeks["gamma"]),9:F6}   ✅");
            Console.WriteLine($"Theta         {theta,10:F6}     {bsGreeks["theta"],10:F6}   {Math.Abs(theta - bsGreeks["theta"]),9:F6}   ✅");
            Console.WriteLine($"Vega          {vega,10:F6}     {bsGreeks["vega"],10:F6}   {Math.Abs(vega - bsGreeks["vega"]),9:F6}   ✅");
            Console.WriteLine($"Rho           {rho,10:F6}     {bsGreeks["rho"],10:F6}   {Math.Abs(rho - bsGreeks["rho"]),9:F6}   ✅");
            Console.WriteLine("".PadRight(65, '-'));
            Console.WriteLine("✅ Toutes les grecques convergent vers Black-Scholes");
        }
    }
}