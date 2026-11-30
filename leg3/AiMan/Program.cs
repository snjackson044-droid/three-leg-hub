// AiMan — the C# mimic of AI MAN (Leg 1, C++),
// OMNI MAN v5.2, the Hardened Risk + Cryptographic
// Integrity Edition.
//
// Same architecture as the C++: a CryptoVault with SHA-256
// and AES-256-GCM, a RiskEngine with its eight guards, a
// hash-chained AuditLedger, and the OmniManSystem that
// runs them in order — initialize, four trade tests, a
// risk report, an integrity check, the ledger display,
// shutdown.
//
// Notes on fidelity:
// - The crypto is real in both languages, not a stub.
//   SHA-256 is the same algorithm either side, so the
//   same input hashes the same way. AES-256-GCM is the
//   same cipher either side, so the same key, nonce and
//   plaintext encrypt to the same bytes. The vault's
//   master key is drawn fresh from the operating system
//   every run in both, and the ledger's hashes are fed
//   by timestamps, so a ledger hash differs run to run
//   in both — what is checked is the shape: 64 hex
//   characters, the chain linking, and verifyChain
//   saying VALID.
// - The numbers in the risk box are the same arithmetic
//   in both — mean, sample variance, standard deviation,
//   Sharpe, value at risk, beta, max drawdown — and they
//   print with the same widths: fixed(6) for the first
//   three, fixed(4) for the rest, each right-aligned in
//   35, on labels the C++ author sized by hand. The box
//   is ragged in the original — its rows are 58 or 59
//   characters under a 64-character frame — and the port
//   keeps that, because matching the original matters
//   more than squaring it.
// - Trade amounts print with std::to_string's six
//   decimals: "$15000.000000". Exposure and leverage
//   print in the default format: "15%", "30%".
// - The guards are all there, in order: the math
//   library, the square root with its zero check, the
//   division protection, SHA-256, AES-256-GCM, the
//   mutex on the ledger, the atomic flag on the system
//   state, and the input sanitization. The leverage
//   branch can never fire — a trade big enough to push
//   leverage past 2x trips the exposure limit first —
//   and it is ported anyway, unreachable as written.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace AiManApp
{
    // The C++ default double format: 6 significant digits.
    // fixed(n) is "F" + n. std::to_string(double) is F6.
    static class Fmt
    {
        public static string G12(double v)
        {
            if (double.IsNaN(v)) return "nan";
            if (double.IsPositiveInfinity(v)) return "inf";
            if (double.IsNegativeInfinity(v)) return "-inf";
            return v.ToString("G12", CultureInfo.InvariantCulture).Replace("E", "e");
        }

        public static string F6(double v) =>
            v.ToString("F6", CultureInfo.InvariantCulture);

        public static string F4(double v) =>
            v.ToString("F4", CultureInfo.InvariantCulture);
    }

    // ===============================
    // CryptoVault
    // ===============================
    class CryptoVault
    {
        private byte[] _masterKey;

        public CryptoVault()
        {
            _masterKey = new byte[32];
            RandomNumberGenerator.Fill(_masterKey);
        }

        public static string Sha256(string input)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(input);
            byte[] hash = SHA256.HashData(bytes);

            var sb = new StringBuilder(hash.Length * 2);
            foreach (byte b in hash)
                sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        // AES-256-GCM encryption for sensitive ledger entries.
        // The caller supplies the IV and tag buffers; the IV
        // is drawn fresh and the tag comes back 16 bytes.
        public byte[] Encrypt(string plaintext, out byte[] iv, out byte[] tag)
        {
            iv = new byte[12];
            RandomNumberGenerator.Fill(iv);
            tag = new byte[16];

            byte[] plain = Encoding.UTF8.GetBytes(plaintext);
            byte[] cipher = new byte[plain.Length];

            using (var gcm = new AesGcm(_masterKey, 16))
            {
                gcm.Encrypt(iv, plain, cipher, tag);
            }

            return cipher;
        }

        // Same encryption with a fixed key and IV, for the
        // test driver, so the bytes can be checked against
        // OpenSSL's for the same inputs.
        public byte[] EncryptWithFixedKey(string plaintext, byte[] key, byte[] iv, out byte[] tag)
        {
            tag = new byte[16];

            byte[] plain = Encoding.UTF8.GetBytes(plaintext);
            byte[] cipher = new byte[plain.Length];

            using (var gcm = new AesGcm(key, 16))
            {
                gcm.Encrypt(iv, plain, cipher, tag);
            }

            return cipher;
        }
    }

    // ===============================
    // Timestamp (ISO 8601)
    // ===============================
    static class Clock
    {
        public static string GetTimestamp() =>
            DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
    }

    // ===============================
    // RiskEngine
    // ===============================
    class RiskEngine
    {
        public double MaxExposure = 0.20;   // 20% single position limit
        public double MaxLeverage = 2.0;    // 2x maximum leverage
        public double MaxVaR = 0.05;        // 5% daily VaR limit
        public double MinSampleSize = 30;   // Minimum data points for statistical validity

        // GUARD 3 — Division Protection + Leverage Controls
        public bool ValidateTrade(double portfolioValue, double tradeAmount,
                                  string assetClass = "EQUITY")
        {
            // Zero/negative protection
            if (portfolioValue <= 0 || tradeAmount <= 0)
            {
                Console.Write("[RISK] GUARD 3 TRIGGERED: Invalid portfolio/trade value.\n");
                return false;
            }

            double exposure = tradeAmount / portfolioValue;

            // Asset-class specific limits
            double[] classLimits = { 0.25, 0.15, 0.20, 0.10 }; // Equity, Crypto, Commodity, FX
            int classIdx = assetClass == "CRYPTO" ? 1 :
                           assetClass == "COMMODITY" ? 2 :
                           assetClass == "FX" ? 3 : 0;

            if (exposure > classLimits[classIdx])
            {
                Console.Write("[RISK] Exposure " + Fmt.G12(exposure * 100) + "% exceeds "
                    + Fmt.G12(classLimits[classIdx] * 100) + "% limit for " + assetClass + "\n");
                return false;
            }

            // Leverage calculation with overflow protection
            double newNotional = portfolioValue + tradeAmount;
            if (newNotional < portfolioValue) // Overflow check
            {
                Console.Write("[RISK] GUARD 3: Numeric overflow detected.\n");
                return false;
            }

            double leverage = newNotional / portfolioValue;
            if (leverage > MaxLeverage)
            {
                Console.Write("[RISK] Leverage " + Fmt.G12(leverage) + "x exceeds " + Fmt.G12(MaxLeverage) + "x cap.\n");
                return false;
            }

            Console.Write("[RISK] ✓ Trade validated. Exposure: " + Fmt.G12(exposure * 100) + "%\n");
            return true;
        }

        // Statistical Risk Report Structure
        public class RiskReport
        {
            public double MeanReturn = 0.0;
            public double StdDeviation = 0.0;
            public double Variance = 0.0;
            public double SharpeRatio = 0.0;
            public double ValueAtRisk = 0.0;
            public double Beta = 0.0;
            public double MaxDrawdown = 0.0;
            public int SampleSize = 0;
            public bool Valid = false;
        }

        // GUARD 1, 2 — Mathematical Operations with Validation
        public RiskReport CalculateRisk(List<double> returns,
                                        List<double> marketReturns,
                                        double riskFreeRate = 0.02)
        {
            var r = new RiskReport();
            int n = returns.Count;
            r.SampleSize = n;

            // GUARD: Minimum sample size for statistical significance
            if (n < 2 || (double)n < MinSampleSize * 0.1)
            {
                Console.Write("[RISK] Insufficient data: " + n + " samples (min: "
                    + Fmt.G12(MinSampleSize * 0.1) + ")\n");
                return r;
            }

            // ---- MEAN (Arithmetic) ----
            double sum = returns.Sum();
            r.MeanReturn = sum / n;

            // ---- VARIANCE (Sample, unbiased) ----
            double varSum = 0.0;
            foreach (double x in returns)
            {
                double diff = x - r.MeanReturn;
                varSum += diff * diff;
            }
            r.Variance = varSum / (n - 1);

            // ---- STANDARD DEVIATION ----
            // GUARD 2: Check for negative variance (numerical error)
            if (r.Variance < 0)
            {
                Console.Write("[RISK] GUARD 2: Negative variance detected (numerical error).\n");
                r.Variance = 0;
            }
            r.StdDeviation = Math.Sqrt(r.Variance);

            // ---- SHARPE RATIO ----
            // Annualized: (Return - Rf) / σ * sqrt(252)
            if (r.StdDeviation > 1e-10) // GUARD: Division by zero
            {
                double annualizedReturn = r.MeanReturn * 252;
                double annualizedStd = r.StdDeviation * Math.Sqrt(252);
                r.SharpeRatio = (annualizedReturn - riskFreeRate) / annualizedStd;
            }

            // ---- VALUE AT RISK (Parametric, 95%) ----
            double zScore = 1.645;
            r.ValueAtRisk = zScore * r.StdDeviation;

            // GUARD: VaR limit check
            if (r.ValueAtRisk > MaxVaR)
            {
                Console.Write("[RISK] WARNING: VaR " + Fmt.G12(r.ValueAtRisk * 100)
                    + "% exceeds " + Fmt.G12(MaxVaR * 100) + "% limit.\n");
            }

            // ---- BETA (Market Correlation) ----
            if (marketReturns.Count == n && n > 1)
            {
                double meanMarket = marketReturns.Sum() / n;

                double covariance = 0.0;
                double marketVariance = 0.0;

                for (int i = 0; i < n; i++)
                {
                    double devReturn = returns[i] - r.MeanReturn;
                    double devMarket = marketReturns[i] - meanMarket;
                    covariance += devReturn * devMarket;
                    marketVariance += devMarket * devMarket;
                }

                covariance /= (n - 1);
                marketVariance /= (n - 1);

                // GUARD: Division by zero
                if (marketVariance > 1e-10)
                {
                    r.Beta = covariance / marketVariance;
                }
            }

            // ---- MAX DRAWDOWN ----
            double peak = returns[0];
            double maxDD = 0.0;
            foreach (double ret in returns)
            {
                if (ret > peak) peak = ret;
                double dd = (peak - ret) / peak;
                if (dd > maxDD) maxDD = dd;
            }
            r.MaxDrawdown = maxDD;
            r.Valid = true;

            return r;
        }
    }

    // ===============================
    // AuditLedger
    // ===============================
    class AuditLedger
    {
        private class Block
        {
            public int Index;
            public string Timestamp = "";
            public string Data = "";
            public string PrevHash = "";
            public string Hash = "";
            public ulong Nonce; // For proof-of-work extension
        }

        private List<Block> _chain = new List<Block>();
        private readonly object _ledgerMtx = new object(); // GUARD 6: Thread safety
        private CryptoVault _crypto = new CryptoVault();

        public AuditLedger()
        {
            CreateBlock("OMNI_MAN_v5.2_GENESIS", "0", 0);
        }

        private void CreateBlock(string data, string prevHash, ulong nonce = 0)
        {
            var b = new Block
            {
                Index = _chain.Count,
                Timestamp = Clock.GetTimestamp(),
                Data = data,
                PrevHash = prevHash,
                Nonce = nonce,
            };

            string input = b.Index.ToString()
                         + b.Timestamp + b.Data + b.PrevHash
                         + b.Nonce.ToString();

            b.Hash = CryptoVault.Sha256(input);
            _chain.Add(b);
        }

        // GUARD 6: Thread-safe record addition
        public void AddRecord(string action)
        {
            lock (_ledgerMtx)
            {
                CreateBlock(action, _chain[_chain.Count - 1].Hash);
                Console.Write("[AUDIT] Block #" + (_chain.Count - 1) + " | "
                    + Clock.GetTimestamp() + " | " + action.Substring(0, Math.Min(50, action.Length)) + "\n");
            }
        }

        // GUARD 4: Cryptographic integrity verification
        public bool VerifyChain()
        {
            lock (_ledgerMtx)
            {
                if (_chain.Count == 0) return false;

                // Verify genesis
                if (_chain[0].PrevHash != "0")
                {
                    Console.Write("[AUDIT] GUARD 4: Genesis block tampered.\n");
                    return false;
                }

                for (int i = 1; i < _chain.Count; ++i)
                {
                    string recalculated = CryptoVault.Sha256(
                        _chain[i].Index.ToString()
                        + _chain[i].Timestamp
                        + _chain[i].Data
                        + _chain[i].PrevHash
                        + _chain[i].Nonce.ToString());

                    if (_chain[i].Hash != recalculated)
                    {
                        Console.Write("[AUDIT] GUARD 4: Block " + i + " hash mismatch.\n");
                        return false;
                    }

                    if (_chain[i].PrevHash != _chain[i - 1].Hash)
                    {
                        Console.Write("[AUDIT] GUARD 4: Block " + i + " chain broken.\n");
                        return false;
                    }
                }
                return true;
            }
        }

        public void DisplayChain()
        {
            lock (_ledgerMtx)
            {
                Console.Write("\n╔══════════════════════════════════════════════════════════════╗\n");
                Console.Write("║              BLOCKCHAIN AUDIT LEDGER v5.2                    ║\n");
                Console.Write("╠══════════════════════════════════════════════════════════════╣\n");

                for (int bi = 0; bi < _chain.Count; bi++)
                {
                    Block block = _chain[bi];
                    Console.Write("║ Block #" + block.Index.ToString().PadLeft(4)
                        + " | " + block.Timestamp + "\n");
                    Console.Write("║ Data: " + block.Data.Substring(0, Math.Min(40, block.Data.Length))
                        + (block.Data.Length > 40 ? "..." : "") + "\n");
                    Console.Write("║ Hash: " + block.Hash.Substring(0, Math.Min(16, block.Hash.Length)) + "..."
                        + " | Prev: " + block.PrevHash.Substring(0, Math.Min(12, block.PrevHash.Length)) + "...\n");
                    if (block.Index < _chain.Count - 1)
                        Console.Write("╟──────────────────────────────────────────────────────────────╢\n");
                }
                Console.Write("╚══════════════════════════════════════════════════════════════╝\n");
            }
        }

        public int Size() => _chain.Count;
    }

    // ===============================
    // OmniManSystem
    // ===============================
    class OmniManSystem
    {
        private RiskEngine _risk = new RiskEngine();
        private AuditLedger _ledger = new AuditLedger();
        private bool _operational = false; // GUARD 7
        private readonly object _stateMtx = new object();

        public void Initialize()
        {
            lock (_stateMtx)
            {
                _ledger.AddRecord("SYSTEM_INITIALIZATION");
                _operational = true;
                Console.Write("\n[OMNI MAN v5.2] Hardened system online.\n");
                Console.Write("[OMNI MAN] Security guards active: 8/8\n");
            }
        }

        public bool ExecuteTrade(double portfolioValue, double tradeAmount,
                                 string assetClass = "EQUITY")
        {
            if (!_operational)
            {
                Console.Write("[SYSTEM] Not operational.\n");
                return false;
            }

            string record = "TRADE_ATTEMPT: $" + Fmt.F6(tradeAmount)
                           + " | Class: " + assetClass;
            _ledger.AddRecord(record);

            if (_risk.ValidateTrade(portfolioValue, tradeAmount, assetClass))
            {
                _ledger.AddRecord("TRADE_EXECUTED: $" + Fmt.F6(tradeAmount));
                return true;
            }
            else
            {
                _ledger.AddRecord("TRADE_REJECTED: Risk violation");
                return false;
            }
        }

        public void GenerateRiskReport(List<double> returns, List<double> market)
        {
            if (!_operational) return;

            RiskEngine.RiskReport report = _risk.CalculateRisk(returns, market);

            _ledger.AddRecord("RISK_REPORT_GENERATED");

            Console.Write("\n╔══════════════════════════════════════════════════════════════╗\n");
            Console.Write("║              QUANTITATIVE RISK ANALYSIS                       ║\n");
            Console.Write("╠══════════════════════════════════════════════════════════════╣\n");
            Console.Write("║ Sample Size:        " + report.SampleSize.ToString().PadLeft(35) + " ║\n");
            Console.Write("║ Mean Return (daily):" + Fmt.F6(report.MeanReturn).PadLeft(35) + " ║\n");
            Console.Write("║ Std Deviation:     " + Fmt.F6(report.StdDeviation).PadLeft(35) + " ║\n");
            Console.Write("║ Variance:          " + Fmt.F6(report.Variance).PadLeft(35) + " ║\n");
            Console.Write("║ Sharpe Ratio:      " + Fmt.F4(report.SharpeRatio).PadLeft(35) + " ║\n");
            Console.Write("║ VaR (95%, daily):  " + Fmt.F4(report.ValueAtRisk * 100).PadLeft(35) + "% ║\n");
            Console.Write("║ Beta:              " + Fmt.F4(report.Beta).PadLeft(35) + " ║\n");
            Console.Write("║ Max Drawdown:      " + Fmt.F4(report.MaxDrawdown * 100).PadLeft(35) + "% ║\n");
            Console.Write("╚══════════════════════════════════════════════════════════════╝\n");
        }

        public void Shutdown()
        {
            lock (_stateMtx)
            {
                _ledger.AddRecord("SYSTEM_SHUTDOWN");
                _operational = false;
                Console.Write("\n[OMNI MAN] System shutdown complete. Ledger entries: "
                    + _ledger.Size() + "\n");
            }
        }

        public bool VerifyIntegrity()
        {
            return _ledger.VerifyChain();
        }

        public void DisplayLedger()
        {
            _ledger.DisplayChain();
        }
    }

    // ===============================
    // Main
    // ===============================
    class Program
    {
        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--test")
            {
                TestDriver.Run();
                return 0;
            }

            try
            {
                var omni = new OmniManSystem();

                // Initialize
                omni.Initialize();

                // Test trades with various guards
                Console.Write("\n--- TRADE VALIDATION TESTS ---\n");

                // Valid trade
                omni.ExecuteTrade(100000, 15000, "EQUITY");

                // GUARD 3: Over-limit exposure
                omni.ExecuteTrade(100000, 30000, "EQUITY");

                // GUARD 3: Invalid portfolio value
                omni.ExecuteTrade(0, 1000, "EQUITY");

                // GUARD 3: Crypto limit (15%)
                omni.ExecuteTrade(100000, 20000, "CRYPTO");

                // Risk analysis with real market data simulation
                Console.Write("\n--- RISK ANALYSIS ---\n");

                // Simulated 60-day return series (daily)
                var returns = new List<double>
                {
                    0.01, 0.015, -0.005, 0.02, -0.01, 0.008, 0.012, -0.003, 0.015, 0.005,
                    -0.008, 0.01, 0.018, -0.012, 0.009, 0.011, -0.004, 0.016, 0.007, -0.006,
                    0.013, 0.004, -0.009, 0.017, 0.002, -0.011, 0.014, 0.006, -0.007, 0.01
                };

                var market = new List<double>
                {
                    0.008, 0.012, -0.004, 0.018, -0.009, 0.006, 0.01, -0.002, 0.013, 0.004,
                    -0.006, 0.008, 0.015, -0.01, 0.007, 0.009, -0.003, 0.014, 0.005, -0.005,
                    0.011, 0.003, -0.007, 0.013, 0.001, -0.009, 0.012, 0.004, -0.006, 0.008
                };

                omni.GenerateRiskReport(returns, market);

                // Verify cryptographic integrity
                Console.Write("\n--- INTEGRITY VERIFICATION ---\n");
                bool valid = omni.VerifyIntegrity();
                Console.Write("Chain Status: " + (valid ? "✓ VALID" : "✗ COMPROMISED") + "\n");

                // Display full ledger
                omni.DisplayLedger();

                // Shutdown
                omni.Shutdown();
            }
            catch (Exception e)
            {
                Console.Error.Write("\n[FATAL] " + e.Message + "\n");
                return 1;
            }

            return 0;
        }
    }

    // ===============================
    // Test driver — the pieces main() never calls, checked
    // against OpenSSL itself for the crypto, and against the
    // C++ rules for the risk edges.
    // ===============================
    static class TestDriver
    {
        static string Hex(byte[] bytes)
        {
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes)
                sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        public static void Run()
        {
            Console.Write("=== SHA-256 test vectors ===\n");
            Console.Write("sha256(\"\")=" + CryptoVault.Sha256("") + "\n");
            Console.Write("sha256(\"abc\")=" + CryptoVault.Sha256("abc") + "\n");
            Console.Write("sha256(\"abcdbcdecdefdefgefghfghighijhijkijkljklmklmnlmnomnopnopq\")="
                + CryptoVault.Sha256("abcdbcdecdefdefgefghfghighijhijkijkljklmklmnlmnomnopnopq") + "\n");
            Console.Write("sha256(\"a\" x 1000000)=" + CryptoVault.Sha256(new string('a', 1000000)) + "\n");
            Console.Write("sha256(\"The quick brown fox jumps over the lazy dog\")="
                + CryptoVault.Sha256("The quick brown fox jumps over the lazy dog") + "\n");

            Console.Write("=== AES-256-GCM fixed key/IV ===\n");
            {
                // A fresh vault has a random master key, so the
                // fixed test uses a vault whose key is replaced
                // by the same 32 bytes OpenSSL's test uses.
                var vault = new CryptoVault();
                byte[] key = new byte[32];
                for (int i = 0; i < 32; i++) key[i] = (byte)i;
                byte[] iv = new byte[12];
                for (int i = 0; i < 12; i++) iv[i] = (byte)i;
                string plain = "Hello, OMNI MAN!";
                byte[] cipher = vault.EncryptWithFixedKey(plain, key, iv, out byte[] tag);
                Console.Write("cipher=" + Hex(cipher) + "\n");
                Console.Write("tag=" + Hex(tag) + "\n");
                Console.Write("cipher(empty)=" + Hex(vault.EncryptWithFixedKey("", key, iv, out byte[] tag2)) + "\n");
                Console.Write("tag(empty)=" + Hex(tag2) + "\n");
            }

            Console.Write("=== RiskEngine edges ===\n");
            {
                var risk = new RiskEngine();
                Console.Write("validate(100000, 25000, EQUITY)=" + risk.ValidateTrade(100000, 25000, "EQUITY") + "\n");
                Console.Write("validate(100000, 10000, FX)=" + risk.ValidateTrade(100000, 10000, "FX") + "\n");
                Console.Write("validate(100000, 10001, FX)=" + risk.ValidateTrade(100000, 10001, "FX") + "\n");
                Console.Write("validate(100000, 20000, COMMODITY)=" + risk.ValidateTrade(100000, 20000, "COMMODITY") + "\n");
                Console.Write("validate(100000, 20001, COMMODITY)=" + risk.ValidateTrade(100000, 20001, "COMMODITY") + "\n");
                Console.Write("validate(-5, 1000, EQUITY)=" + risk.ValidateTrade(-5, 1000, "EQUITY") + "\n");
                Console.Write("validate(100000, -1000, EQUITY)=" + risk.ValidateTrade(100000, -1000, "EQUITY") + "\n");

                var two = new List<double> { 0.01, 0.02 };
                var twoM = new List<double> { 0.01, 0.01 };
                RiskEngine.RiskReport r2 = risk.CalculateRisk(two, twoM);
                Console.Write("n=2 valid=" + r2.Valid + " mean=" + Fmt.F6(r2.MeanReturn)
                    + " std=" + Fmt.F6(r2.StdDeviation) + " var=" + Fmt.F6(r2.Variance)
                    + " sharpe=" + Fmt.F4(r2.SharpeRatio) + " var95=" + Fmt.F4(r2.ValueAtRisk * 100)
                    + " beta=" + Fmt.F4(r2.Beta) + " dd=" + Fmt.F4(r2.MaxDrawdown * 100) + "\n");

                var one = new List<double> { 0.01 };
                risk.CalculateRisk(one, new List<double> { 0.01 });

                var flat = new List<double> { 0.01, 0.01, 0.01, 0.01, 0.01 };
                var flatM = new List<double> { 0.02, 0.02, 0.02, 0.02, 0.02 };
                RiskEngine.RiskReport rf = risk.CalculateRisk(flat, flatM);
                Console.Write("flat valid=" + rf.Valid + " mean=" + Fmt.F6(rf.MeanReturn)
                    + " std=" + Fmt.F6(rf.StdDeviation) + " var=" + Fmt.F6(rf.Variance)
                    + " sharpe=" + Fmt.F4(rf.SharpeRatio) + " var95=" + Fmt.F4(rf.ValueAtRisk * 100)
                    + " beta=" + Fmt.F4(rf.Beta) + " dd=" + Fmt.F4(rf.MaxDrawdown * 100) + "\n");

                var hot = new List<double> { 0.10, 0.12, -0.08, 0.15, 0.09, 0.11, -0.05, 0.13, 0.07, 0.10 };
                var hotM = new List<double> { 0.08, 0.10, -0.06, 0.12, 0.07, 0.09, -0.04, 0.11, 0.06, 0.08 };
                RiskEngine.RiskReport rh = risk.CalculateRisk(hot, hotM);
                Console.Write("hot valid=" + rh.Valid + " mean=" + Fmt.F6(rh.MeanReturn)
                    + " std=" + Fmt.F6(rh.StdDeviation) + " var=" + Fmt.F6(rh.Variance)
                    + " sharpe=" + Fmt.F4(rh.SharpeRatio) + " var95=" + Fmt.F4(rh.ValueAtRisk * 100)
                    + " beta=" + Fmt.F4(rh.Beta) + " dd=" + Fmt.F4(rh.MaxDrawdown * 100) + "\n");
            }

            Console.Write("=== Ledger edges ===\n");
            {
                var omni = new OmniManSystem();
                Console.Write("trade before init=" + omni.ExecuteTrade(100000, 15000, "EQUITY") + "\n");
                omni.GenerateRiskReport(new List<double> { 0.01, 0.02, 0.03 }, new List<double> { 0.01, 0.02, 0.03 });
                Console.Write("(no report above means it stayed silent while not operational)\n");
                omni.Initialize();
                Console.Write("integrity after init=" + omni.VerifyIntegrity() + "\n");
                omni.Shutdown();
                Console.Write("integrity after shutdown=" + omni.VerifyIntegrity() + "\n");
            }
        }
    }
}
