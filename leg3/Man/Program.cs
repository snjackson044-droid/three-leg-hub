// Man — the C# mimic of MAN, the Management Asset Network
// (Leg 1, C++).
//
// Asset management: register, view, search, update, remove,
// status, financial and category reports, and a binary database
// (MAN_Assets.dat) that loads on start and saves after every
// change. Same architecture as "AI MAN Managment Asset Network.cpp"
// (Saul's spelling): Asset, ManagementAssetNetwork, and the same
// menu (1-10, 0 exit). Only the language changed.
//
// Notes on fidelity:
// - The database file is byte-for-byte the C++ format (signature
//   "MANDATA1", uint64 count, int next ID, then per asset an int
//   ID, seven length-prefixed strings, an int quantity, and two
//   doubles, all little-endian). A database written by the C++
//   opens in the C#, and the other way round.
// - Money prints fixed with 2 decimals, because the C++ switches
//   its shared stream to fixed(2) the first time it displays an
//   asset, and that sticks for the rest of the run.
// - The C++ reads numbers with operator>> (an int or double token),
//   so the port carries a small Cin reader that parses the same
//   longest valid token, including inf/nan and hex floats.
// - The C++ loops forever on empty stdin (a failed read is cleared
//   and the prompt reprints); the port does the same, and the hub
//   feeds it "0\n" as the original does.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ManApp
{
    // Reads stdin the way C++ iostreams do: operator>> skips
    // whitespace and reads one int or double token, getline reads
    // to '\n', get() reads one character. A failed read clears and
    // the caller discards to EOL.
    class Cin
    {
        private readonly TextReader _in;
        private int _peeked = -2; // -2 = nothing buffered

        public Cin(TextReader input)
        {
            _in = input;
        }

        private int ReadChar()
        {
            if (_peeked != -2)
            {
                int c = _peeked;
                _peeked = -2;
                return c;
            }
            return _in.Read();
        }

        // cin.get(): one character, -1 on EOF.
        public int GetChar()
        {
            return ReadChar();
        }

        private void UnreadChar(int c)
        {
            _peeked = c;
        }

        private static bool IsSpace(int c) =>
            c == ' ' || c == '\f' || c == '\n' || c == '\r' || c == '\t' || c == '\v';

        private static bool IsDigit(int c) => c >= '0' && c <= '9';

        private static bool IsHexDigit(int c) =>
            (c >= '0' && c <= '9') ||
            (c >= 'a' && c <= 'f') ||
            (c >= 'A' && c <= 'F');

        private static int HexValue(int c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            return c - 'A' + 10;
        }

        // operator>> for int: false on EOF, a non-number token, or
        // overflow (the C++ extraction fails on overflow too).
        public bool ReadInt(out int value)
        {
            value = 0;
            int c;
            do
            {
                c = ReadChar();
                if (c == -1) return false;
            } while (IsSpace(c));

            int sign = 1;
            if (c == '+' || c == '-')
            {
                if (c == '-') sign = -1;
                c = ReadChar();
                if (c == -1) return false;
            }

            if (!IsDigit(c)) return false;

            long result = 0;
            bool overflow = false;
            while (IsDigit(c))
            {
                result = result * 10 + (c - '0');
                if (result > 2147483648L) overflow = true;
                c = ReadChar();
            }
            if (c != -1) UnreadChar(c);
            if (overflow || (sign > 0 && result > int.MaxValue)) return false;
            value = (int)(sign * result);
            return true;
        }

        // operator>> for double: false on EOF or a non-number token.
        // Parses the longest valid C++ token: optional sign, then a
        // decimal float, a hex float, or inf / infinity / nan.
        public bool ReadDouble(out double value)
        {
            value = 0;
            int c;
            do
            {
                c = ReadChar();
                if (c == -1) return false;
            } while (IsSpace(c));

            int sign = 1;
            if (c == '+' || c == '-')
            {
                if (c == '-') sign = -1;
                c = ReadChar();
                if (c == -1) return false;
            }

            // inf / infinity / nan, case-insensitive.
            if (c == 'i' || c == 'I' || c == 'n' || c == 'N')
            {
                var word = new StringBuilder();
                while (c != -1 && !IsSpace(c) &&
                       ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')))
                {
                    word.Append((char)c);
                    c = ReadChar();
                }
                if (c != -1) UnreadChar(c);
                string w = word.ToString().ToLowerInvariant();
                if (w == "inf" || w == "infinity")
                {
                    value = sign < 0 ? double.NegativeInfinity : double.PositiveInfinity;
                    return true;
                }
                if (w == "nan" || w.StartsWith("nan("))
                {
                    value = double.NaN;
                    return true;
                }
                return false;
            }

            // Hex float: 0x hex-digits [. hex-digits] [p exponent].
            if (c == '0')
            {
                int next = ReadChar();
                if (next == 'x' || next == 'X')
                {
                    return ReadHexDouble(sign, out value);
                }
                UnreadChar(next);
            }

            // Decimal float: digits [. digits] [e exponent].
            var text = new StringBuilder();
            bool anyDigit = false;
            while (IsDigit(c))
            {
                text.Append((char)c);
                anyDigit = true;
                c = ReadChar();
            }
            if (c == '.')
            {
                text.Append((char)c);
                c = ReadChar();
                while (IsDigit(c))
                {
                    text.Append((char)c);
                    anyDigit = true;
                    c = ReadChar();
                }
            }
            if (!anyDigit) return false;
            if (c == 'e' || c == 'E')
            {
                int expSign = 1;
                int e = ReadChar();
                if (e == '+' || e == '-')
                {
                    if (e == '-') expSign = -1;
                    e = ReadChar();
                }
                if (!IsDigit(e))
                {
                    // No exponent digits: the 'e' is not part of
                    // the number; leave it for the next read.
                    UnreadChar(e);
                    if (c != -1) UnreadChar(c);
                    return ParseDecimal(text.ToString(), sign, out value);
                }
                text.Append((char)c);
                if (expSign < 0) text.Append('-');
                while (IsDigit(e))
                {
                    text.Append((char)e);
                    e = ReadChar();
                }
                if (e != -1) UnreadChar(e);
                return ParseDecimal(text.ToString(), sign, out value);
            }
            if (c != -1) UnreadChar(c);
            return ParseDecimal(text.ToString(), sign, out value);
        }

        private bool ReadHexDouble(int sign, out double value)
        {
            value = 0;
            double mantissa = 0;
            int fracDigits = 0;
            bool anyDigit = false;
            bool seenDot = false;
            int c = ReadChar();
            while (true)
            {
                if (IsHexDigit(c))
                {
                    mantissa = mantissa * 16 + HexValue(c);
                    if (seenDot) fracDigits++;
                    anyDigit = true;
                    c = ReadChar();
                }
                else if (c == '.' && !seenDot)
                {
                    seenDot = true;
                    c = ReadChar();
                }
                else break;
            }
            if (!anyDigit) return false;
            double result = mantissa;
            for (int i = 0; i < fracDigits; i++) result /= 16.0;
            if (c == 'p' || c == 'P')
            {
                int expSign = 1;
                int e = ReadChar();
                if (e == '+' || e == '-')
                {
                    if (e == '-') expSign = -1;
                    e = ReadChar();
                }
                if (!IsDigit(e))
                {
                    if (e != -1) UnreadChar(e);
                    if (c != -1) UnreadChar(c);
                    value = sign * result;
                    return true;
                }
                long exp = 0;
                while (IsDigit(e))
                {
                    exp = exp * 10 + (e - '0');
                    if (exp > 100000) exp = 100000;
                    e = ReadChar();
                }
                if (e != -1) UnreadChar(e);
                result *= Math.Pow(2.0, expSign * (double)exp);
            }
            else if (c != -1)
            {
                UnreadChar(c);
            }
            value = sign * result;
            return true;
        }

        private static bool ParseDecimal(string text, int sign, out double value)
        {
            if (double.TryParse(text, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out double parsed))
            {
                value = sign * parsed;
                return true;
            }
            value = 0;
            return false;
        }

        // operator>> for a word is not used here; getline is.
        public string ReadLine()
        {
            var sb = new StringBuilder();
            while (true)
            {
                int c = ReadChar();
                if (c == -1) break;
                if (c == '\n') break;
                sb.Append((char)c);
            }
            return sb.ToString();
        }
    }

    // The shared number format of the C++ output stream: general
    // with 6 significant digits until something switches it to
    // fixed with 2 decimals, which then sticks for the rest of the
    // run. Only money is ever printed as a double, and every money
    // print sets fixed(2) first.
    static class OutputFormat
    {
        private static bool _fixed;
        private static int _precision = 6;

        public static void SetFixed(int precision)
        {
            _fixed = true;
            _precision = precision;
        }

        public static string Format(double value) =>
            _fixed
                ? value.ToString("F" + _precision, CultureInfo.InvariantCulture)
                : value.ToString("G" + _precision, CultureInfo.InvariantCulture);
    }

    static class ManConfig
    {
        public const string AppName = "MAN - Management Asset Network";
        public const string Version = "1.0";
        public const string Database = "MAN_Assets.dat";
    }

    class Asset
    {
        public int Id = 0;
        public string Name = "";
        public string Category = "";
        public string Description = "";
        public string Owner = "";
        public string Location = "";
        public string Status = "";
        public string SerialNumber = "";
        public int Quantity = 1;
        public double PurchaseCost = 0.0;
        public double CurrentValue = 0.0;

        public Asset Clone()
        {
            return new Asset
            {
                Id = Id,
                Name = Name,
                Category = Category,
                Description = Description,
                Owner = Owner,
                Location = Location,
                Status = Status,
                SerialNumber = SerialNumber,
                Quantity = Quantity,
                PurchaseCost = PurchaseCost,
                CurrentValue = CurrentValue
            };
        }
    }

    class ManagementAssetNetwork
    {
        private List<Asset> _assets = new List<Asset>();
        private int _nextID = 1001;
        private readonly Cin _cin;

        public ManagementAssetNetwork(Cin cin)
        {
            _cin = cin;
            Console.WriteLine("\nInitializing MAN...");
            LoadDatabase();
        }

        private string ReadText(string prompt)
        {
            Console.Write(prompt);
            return _cin.ReadLine();
        }

        private int ReadInt(string prompt, int minimum = 0)
        {
            while (true)
            {
                Console.Write(prompt);

                if (_cin.ReadInt(out int value) && value >= minimum)
                {
                    _cin.ReadLine(); // ignore to EOL
                    return value;
                }

                Console.WriteLine("Invalid number. Try again.");
                _cin.ReadLine(); // ignore to EOL
            }
        }

        private double ReadDouble(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);

                if (_cin.ReadDouble(out double value) &&
                    value >= 0 &&
                    value <= double.MaxValue)
                {
                    _cin.ReadLine(); // ignore to EOL
                    return value;
                }

                Console.WriteLine("Invalid amount. Try again.");
                _cin.ReadLine(); // ignore to EOL
            }
        }

        // The C++ lowercases with the C locale: ASCII only.
        private static string ToLower(string value)
        {
            var sb = new StringBuilder(value.Length);
            foreach (char c in value)
            {
                sb.Append((c >= 'A' && c <= 'Z') ? (char)(c + 32) : c);
            }
            return sb.ToString();
        }

        private void Pause()
        {
            Console.Write("\nPress ENTER to continue...");
            _cin.GetChar();
        }

        private void Header()
        {
            Console.WriteLine();
            Console.WriteLine("====================================================");
            Console.WriteLine("       MANAGEMENT ASSET NETWORK - MAN");
            Console.WriteLine("====================================================");
        }

        private static void WriteString(BinaryWriter file, string value)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(value);
            file.Write((ulong)bytes.Length);
            file.Write(bytes);
        }

        private static bool ReadString(BinaryReader file, out string value)
        {
            value = "";
            ulong length;
            try
            {
                length = file.ReadUInt64();
            }
            catch (EndOfStreamException)
            {
                return false;
            }

            if (length > 1024 * 1024)
            {
                return false;
            }

            byte[] bytes;
            try
            {
                bytes = file.ReadBytes((int)length);
            }
            catch (EndOfStreamException)
            {
                return false;
            }

            if ((ulong)bytes.Length != length)
            {
                return false;
            }

            value = Encoding.UTF8.GetString(bytes);
            return true;
        }

        private void SaveDatabase()
        {
            string temporaryFile = ManConfig.Database + ".tmp";

            try
            {
                using (var stream = new FileStream(
                    temporaryFile, FileMode.Create, FileAccess.Write))
                using (var file = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: false))
                {
                    file.Write(Encoding.ASCII.GetBytes("MANDATA1"));
                    file.Write((ulong)_assets.Count);
                    file.Write(_nextID);

                    foreach (Asset a in _assets)
                    {
                        file.Write(a.Id);
                        WriteString(file, a.Name);
                        WriteString(file, a.Category);
                        WriteString(file, a.Description);
                        WriteString(file, a.Owner);
                        WriteString(file, a.Location);
                        WriteString(file, a.Status);
                        WriteString(file, a.SerialNumber);
                        file.Write(a.Quantity);
                        file.Write(a.PurchaseCost);
                        file.Write(a.CurrentValue);
                    }

                    file.Flush();
                }
            }
            catch (Exception)
            {
                Console.WriteLine("\nDatabase save failed.");
                return;
            }

            try
            {
                File.Move(temporaryFile, ManConfig.Database, overwrite: true);
            }
            catch (Exception)
            {
                Console.WriteLine("\nCould not replace database file.");
                Console.WriteLine("Temporary backup: " + temporaryFile);
            }
        }

        private void LoadDatabase()
        {
            if (!File.Exists(ManConfig.Database))
            {
                Console.WriteLine("\nStarting with a new asset database.");
                return;
            }

            List<Asset> loadedAssets;
            int storedNextID;

            try
            {
                using (var stream = new FileStream(
                    ManConfig.Database, FileMode.Open, FileAccess.Read))
                using (var file = new BinaryReader(stream, Encoding.UTF8, leaveOpen: false))
                {
                    byte[] signature = file.ReadBytes(8);
                    if (signature.Length != 8)
                    {
                        Console.WriteLine("\nDatabase header is invalid.");
                        return;
                    }

                    byte[] expected = Encoding.ASCII.GetBytes("MANDATA1");
                    for (int i = 0; i < 8; i++)
                    {
                        if (signature[i] != expected[i])
                        {
                            Console.WriteLine("\nUnrecognized database format.");
                            return;
                        }
                    }

                    ulong count;
                    try
                    {
                        count = file.ReadUInt64();
                        storedNextID = file.ReadInt32();
                    }
                    catch (EndOfStreamException)
                    {
                        Console.WriteLine("\nDatabase metadata is invalid.");
                        return;
                    }

                    if (count > 100000)
                    {
                        Console.WriteLine("\nDatabase metadata is invalid.");
                        return;
                    }

                    loadedAssets = new List<Asset>();

                    for (ulong i = 0; i < count; ++i)
                    {
                        var a = new Asset();

                        try
                        {
                            a.Id = file.ReadInt32();
                        }
                        catch (EndOfStreamException)
                        {
                            Console.WriteLine("\nDatabase record is incomplete.");
                            return;
                        }

                        if (!ReadString(file, out string name) ||
                            !ReadString(file, out string category) ||
                            !ReadString(file, out string description) ||
                            !ReadString(file, out string owner) ||
                            !ReadString(file, out string location) ||
                            !ReadString(file, out string status) ||
                            !ReadString(file, out string serialNumber))
                        {
                            Console.WriteLine("\nDatabase record is incomplete.");
                            return;
                        }

                        a.Name = name;
                        a.Category = category;
                        a.Description = description;
                        a.Owner = owner;
                        a.Location = location;
                        a.Status = status;
                        a.SerialNumber = serialNumber;

                        try
                        {
                            a.Quantity = file.ReadInt32();
                            a.PurchaseCost = file.ReadDouble();
                            a.CurrentValue = file.ReadDouble();
                        }
                        catch (EndOfStreamException)
                        {
                            Console.WriteLine("\nDatabase record is incomplete.");
                            return;
                        }

                        if (a.Id < 1 ||
                            a.Quantity < 0 ||
                            a.PurchaseCost < 0 ||
                            a.CurrentValue < 0 ||
                            a.Name.Length == 0)
                        {
                            Console.WriteLine("\nInvalid asset record detected.");
                            return;
                        }

                        loadedAssets.Add(a);
                    }
                }
            }
            catch (Exception)
            {
                Console.WriteLine("\nDatabase header is invalid.");
                return;
            }

            _assets = loadedAssets;

            _nextID = Math.Max(storedNextID, 1001);

            foreach (Asset a in _assets)
            {
                _nextID = Math.Max(_nextID, a.Id + 1);
            }

            Console.WriteLine("\nDatabase loaded successfully.");
            Console.WriteLine("Assets recovered: " + _assets.Count);
        }

        private Asset? FindAsset(int id)
        {
            foreach (Asset asset in _assets)
            {
                if (asset.Id == id)
                {
                    return asset;
                }
            }

            return null;
        }

        private void DisplayAsset(Asset a)
        {
            Console.WriteLine("\n---------------------------------------------");
            Console.WriteLine("ASSET ID:       " + a.Id);
            Console.WriteLine("NAME:           " + a.Name);
            Console.WriteLine("CATEGORY:       " + a.Category);
            Console.WriteLine("DESCRIPTION:    " + a.Description);
            Console.WriteLine("OWNER:          " + a.Owner);
            Console.WriteLine("LOCATION:       " + a.Location);
            Console.WriteLine("STATUS:         " + a.Status);
            Console.WriteLine("SERIAL NUMBER:  " + a.SerialNumber);
            Console.WriteLine("QUANTITY:       " + a.Quantity);

            OutputFormat.SetFixed(2);

            Console.WriteLine("PURCHASE COST:  $" + OutputFormat.Format(a.PurchaseCost));
            Console.WriteLine("CURRENT VALUE:  $" + OutputFormat.Format(a.CurrentValue));
            Console.WriteLine("TOTAL VALUE:    $" + OutputFormat.Format(a.CurrentValue * a.Quantity));

            Console.WriteLine("---------------------------------------------");
        }

        private void RegisterAsset()
        {
            Header();

            Console.WriteLine("REGISTER NEW ASSET");
            Console.WriteLine();

            var a = new Asset();

            a.Id = _nextID++;

            a.Name = ReadText("Asset name: ");
            a.Category = ReadText("Category: ");
            a.Description = ReadText("Description: ");
            a.Owner = ReadText("Owner: ");
            a.Location = ReadText("Location: ");
            a.SerialNumber = ReadText("Serial number: ");

            a.Quantity = ReadInt("Quantity: ", 1);

            a.PurchaseCost = ReadDouble("Purchase cost: $");

            a.CurrentValue = ReadDouble("Current estimated value: $");

            a.Status = "Active";

            _assets.Add(a);

            SaveDatabase();

            Console.WriteLine("\nAsset successfully registered.");
            Console.WriteLine("Assigned Asset ID: " + a.Id);

            Pause();
        }

        private void ViewInventory()
        {
            Header();

            Console.WriteLine("ASSET INVENTORY");
            Console.WriteLine("Total records: " + _assets.Count);

            if (_assets.Count == 0)
            {
                Console.WriteLine("\nNo assets registered.");
                Pause();
                return;
            }

            foreach (Asset a in _assets)
            {
                DisplayAsset(a);
            }

            Pause();
        }

        private void SearchAssets()
        {
            Header();

            Console.WriteLine("ASSET SEARCH ENGINE");
            Console.WriteLine();

            string query = ToLower(
                ReadText("Enter asset name, category, owner, location, serial number, or ID: ")
            );

            bool found = false;

            foreach (Asset a in _assets)
            {
                string searchable = ToLower(
                    a.Id.ToString() + " " +
                    a.Name + " " +
                    a.Category + " " +
                    a.Description + " " +
                    a.Owner + " " +
                    a.Location + " " +
                    a.SerialNumber + " " +
                    a.Status
                );

                if (searchable.Contains(query))
                {
                    DisplayAsset(a);
                    found = true;
                }
            }

            if (!found)
            {
                Console.WriteLine("\nNo matching assets found.");
            }

            Pause();
        }

        private void UpdateAsset()
        {
            Header();

            Console.WriteLine("UPDATE ASSET RECORD");
            Console.WriteLine();

            int id = ReadInt("Enter Asset ID: ", 1);

            Asset? a = FindAsset(id);

            if (a == null)
            {
                Console.WriteLine("\nAsset not found.");
                Pause();
                return;
            }

            DisplayAsset(a);

            Console.WriteLine("\nEnter replacement information.");
            Console.WriteLine("Leave a text field blank to keep its value.");

            string value;

            value = ReadText("New name: ");
            if (value.Length != 0) a.Name = value;

            value = ReadText("New category: ");
            if (value.Length != 0) a.Category = value;

            value = ReadText("New description: ");
            if (value.Length != 0) a.Description = value;

            value = ReadText("New owner: ");
            if (value.Length != 0) a.Owner = value;

            value = ReadText("New location: ");
            if (value.Length != 0) a.Location = value;

            value = ReadText("New serial number: ");
            if (value.Length != 0) a.SerialNumber = value;

            value = ReadText("New status: ");
            if (value.Length != 0) a.Status = value;

            Console.Write("\nUpdate quantity? (y/n): ");
            value = _cin.ReadLine();

            if (ToLower(value) == "y")
            {
                a.Quantity = ReadInt("New quantity: ", 1);
            }

            Console.Write("Update purchase cost? (y/n): ");
            value = _cin.ReadLine();

            if (ToLower(value) == "y")
            {
                a.PurchaseCost = ReadDouble("New purchase cost: $");
            }

            Console.Write("Update current value? (y/n): ");
            value = _cin.ReadLine();

            if (ToLower(value) == "y")
            {
                a.CurrentValue = ReadDouble("New current value: $");
            }

            SaveDatabase();

            Console.WriteLine("\nAsset record updated.");

            Pause();
        }

        private void DeleteAsset()
        {
            Header();

            Console.WriteLine("REMOVE ASSET RECORD");
            Console.WriteLine();

            int id = ReadInt("Enter Asset ID: ", 1);

            Asset? a = FindAsset(id);

            if (a == null)
            {
                Console.WriteLine("\nAsset not found.");
                Pause();
                return;
            }

            DisplayAsset(a);

            string confirmation =
                ReadText("Permanently remove this record? (yes/no): ");

            if (ToLower(confirmation) == "yes")
            {
                _assets.RemoveAll(asset => asset.Id == id);

                SaveDatabase();

                Console.WriteLine("\nAsset record removed.");
            }
            else
            {
                Console.WriteLine("\nRemoval cancelled.");
            }

            Pause();
        }

        private void ManageStatus()
        {
            Header();

            Console.WriteLine("ASSET STATUS MANAGEMENT");
            Console.WriteLine();

            int id = ReadInt("Enter Asset ID: ", 1);

            Asset? a = FindAsset(id);

            if (a == null)
            {
                Console.WriteLine("\nAsset not found.");
                Pause();
                return;
            }

            Console.WriteLine("\nCurrent status: " + a.Status);

            Console.WriteLine("\nAvailable statuses:");
            Console.WriteLine("1. Active");
            Console.WriteLine("2. Inactive");
            Console.WriteLine("3. Maintenance");
            Console.WriteLine("4. Retired");
            Console.WriteLine("5. Lost");
            Console.WriteLine("6. Damaged");
            Console.WriteLine("7. Custom");

            int choice = ReadInt("\nSelect status: ", 1);

            switch (choice)
            {
                case 1: a.Status = "Active"; break;
                case 2: a.Status = "Inactive"; break;
                case 3: a.Status = "Maintenance"; break;
                case 4: a.Status = "Retired"; break;
                case 5: a.Status = "Lost"; break;
                case 6: a.Status = "Damaged"; break;

                case 7:
                    a.Status = ReadText("Enter custom status: ");
                    if (a.Status.Length == 0)
                    {
                        Console.WriteLine("Empty status rejected.");
                        Pause();
                        return;
                    }
                    break;

                default:
                    Console.WriteLine("\nInvalid selection.");
                    Pause();
                    return;
            }

            SaveDatabase();

            Console.WriteLine("\nStatus successfully changed.");

            Pause();
        }

        private void GenerateReport()
        {
            Header();

            Console.WriteLine("MAN ASSET ANALYTICS REPORT");
            Console.WriteLine();

            double totalPurchase = 0.0;
            double totalCurrent = 0.0;

            int totalQuantity = 0;
            int active = 0;
            int inactive = 0;
            int maintenance = 0;
            int retired = 0;
            int other = 0;

            foreach (Asset a in _assets)
            {
                totalPurchase += a.PurchaseCost * a.Quantity;
                totalCurrent += a.CurrentValue * a.Quantity;
                totalQuantity += a.Quantity;

                string status = ToLower(a.Status);

                if (status == "active") active++;
                else if (status == "inactive") inactive++;
                else if (status == "maintenance") maintenance++;
                else if (status == "retired") retired++;
                else other++;
            }

            OutputFormat.SetFixed(2);

            Console.WriteLine("ASSET RECORDS:       " + _assets.Count);
            Console.WriteLine("TOTAL QUANTITY:      " + totalQuantity);

            Console.WriteLine("\nFINANCIAL OVERVIEW");

            Console.WriteLine("Total purchase cost: $" + OutputFormat.Format(totalPurchase));
            Console.WriteLine("Current asset value: $" + OutputFormat.Format(totalCurrent));
            Console.WriteLine("Value difference:    $" + OutputFormat.Format(totalCurrent - totalPurchase));

            Console.WriteLine("\nASSET STATUS SUMMARY");

            Console.WriteLine("Active:              " + active);
            Console.WriteLine("Inactive:            " + inactive);
            Console.WriteLine("Maintenance:         " + maintenance);
            Console.WriteLine("Retired:             " + retired);
            Console.WriteLine("Other statuses:      " + other);

            Console.WriteLine("\nREPORT COMPLETE");

            Pause();
        }

        private void CategoryReport()
        {
            Header();

            Console.WriteLine("CATEGORY ANALYSIS");
            Console.WriteLine();

            if (_assets.Count == 0)
            {
                Console.WriteLine("No asset records available.");
                Pause();
                return;
            }

            var categories = new List<string>();

            foreach (Asset a in _assets)
            {
                string category = ToLower(a.Category);

                if (!categories.Contains(category))
                {
                    categories.Add(category);
                }
            }

            foreach (string category in categories)
            {
                int records = 0;
                int quantity = 0;
                double value = 0.0;

                foreach (Asset a in _assets)
                {
                    if (ToLower(a.Category) == category)
                    {
                        records++;
                        quantity += a.Quantity;
                        value += a.CurrentValue * a.Quantity;
                    }
                }

                Console.WriteLine("\nCategory: " + category);
                Console.WriteLine("Records: " + records);
                Console.WriteLine("Quantity: " + quantity);

                OutputFormat.SetFixed(2);

                Console.WriteLine("Estimated value: $" + OutputFormat.Format(value));
            }

            Pause();
        }

        private void DatabaseInformation()
        {
            Header();

            Console.WriteLine("MAN DATABASE INFORMATION");
            Console.WriteLine();

            Console.WriteLine("Application: " + ManConfig.AppName);
            Console.WriteLine("Version: " + ManConfig.Version);
            Console.WriteLine("Database file: " + ManConfig.Database);
            Console.WriteLine("Registered assets: " + _assets.Count);
            Console.WriteLine("Next asset ID: " + _nextID);

            Console.WriteLine("\nDatabase storage: Local binary file");
            Console.WriteLine("Persistence: Automatic after changes");

            Pause();
        }

        private void ShowMenu()
        {
            Header();

            Console.WriteLine();
            Console.WriteLine("  1. Register New Asset");
            Console.WriteLine("  2. View Complete Inventory");
            Console.WriteLine("  3. Search Assets");
            Console.WriteLine("  4. Update Asset Information");
            Console.WriteLine("  5. Remove Asset");
            Console.WriteLine("  6. Manage Asset Status");
            Console.WriteLine("  7. Financial Analytics Report");
            Console.WriteLine("  8. Category Analysis");
            Console.WriteLine("  9. Database Information");
            Console.WriteLine(" 10. Save Database");
            Console.WriteLine("  0. Exit MAN");

            Console.WriteLine();
            Console.WriteLine("---------------------------------------------");
        }

        public void Run()
        {
            bool running = true;

            while (running)
            {
                ShowMenu();

                int choice = ReadInt("Select operation: ", 0);

                switch (choice)
                {
                    case 1:
                        RegisterAsset();
                        break;

                    case 2:
                        ViewInventory();
                        break;

                    case 3:
                        SearchAssets();
                        break;

                    case 4:
                        UpdateAsset();
                        break;

                    case 5:
                        DeleteAsset();
                        break;

                    case 6:
                        ManageStatus();
                        break;

                    case 7:
                        GenerateReport();
                        break;

                    case 8:
                        CategoryReport();
                        break;

                    case 9:
                        DatabaseInformation();
                        break;

                    case 10:
                        SaveDatabase();
                        Console.WriteLine("\nDatabase saved.");
                        Pause();
                        break;

                    case 0:
                        SaveDatabase();

                        Console.WriteLine("\nMAN shutting down.");
                        Console.WriteLine("Database saved.");
                        Console.WriteLine("Management Asset Network offline.");

                        running = false;
                        break;

                    default:
                        Console.WriteLine("\nInvalid menu selection.");
                        Pause();
                        break;
                }
            }
        }
    }

    class Program
    {
        static void Main()
        {
            Console.WriteLine();
            Console.WriteLine("*********************************************");
            Console.WriteLine("*                                           *");
            Console.WriteLine("*       MANAGEMENT ASSET NETWORK            *");
            Console.WriteLine("*                  MAN                      *");
            Console.WriteLine("*                                           *");
            Console.WriteLine("*********************************************");

            var application = new ManagementAssetNetwork(new Cin(Console.In));

            application.Run();
        }
    }
}
