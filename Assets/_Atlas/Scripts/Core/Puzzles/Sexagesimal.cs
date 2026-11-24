using System;
using System.Text;

namespace Atlas.Core.Puzzles
{
    /// <summary>Why a set of marks cannot be read as a number at all.</summary>
    public enum SignError
    {
        None,
        /// <summary>Not a single mark: the clay is still smooth.</summary>
        Empty,
        /// <summary>Ten vertical wedges in one column are one horizontal wedge.</summary>
        TooManyUnits,
        /// <summary>Six horizontal wedges in one column are one of the next column.</summary>
        TooManyTens,
        /// <summary>Null arrays, or one mark array longer than the other: an authoring mistake.</summary>
        Malformed,
    }

    /// <summary>The outcome of checking a receipt against what the player wrote.</summary>
    public enum SexagesimalVerdict
    {
        Correct,
        /// <summary>Readable, but it is not the quantity the receipt asks for.</summary>
        WrongTotal,
        /// <summary>The right quantity written the wrong way, or simply unreadable.</summary>
        OverflowColumn,
        /// <summary>No marks at all.</summary>
        Empty,
    }

    /// <summary>
    /// Mesopotamian numerals as the level teaches them: a vertical wedge ("prego") is 1, a
    /// horizontal wedge ("cunha deitada") is 10, and columns are powers of sixty.
    /// <para>
    /// Column 0 is the MOST significant one, so the array reads in the order a person writes it.
    /// Ten units are one ten and six tens are one column, which is why a column holds at most
    /// nine units and five tens — writing sixty as six horizontal wedges is the mistake the
    /// puzzle exists to catch.
    /// </para>
    /// </summary>
    public static class Sexagesimal
    {
        public const int Radix = 60;
        public const int MaxUnitsPerColumn = 9;
        public const int MaxTensPerColumn = 5;

        /// <summary>Reads the marks without judging them. Malformed input is worth zero.</summary>
        public static int Value(int[] tens, int[] units)
        {
            if (tens == null || units == null || tens.Length != units.Length) return 0;
            int value = 0;
            for (int i = 0; i < tens.Length; i++)
                value = value * Radix + tens[i] * 10 + units[i];
            return value;
        }

        /// <summary>Reads the marks and says why they cannot be read, when they cannot.</summary>
        public static bool TryValue(int[] tens, int[] units, out int value, out SignError error)
        {
            value = 0;
            if (tens == null || units == null || tens.Length != units.Length || tens.Length == 0)
            {
                error = SignError.Malformed;
                return false;
            }

            bool anyMark = false;
            for (int i = 0; i < tens.Length; i++)
            {
                if (tens[i] < 0 || units[i] < 0)
                {
                    error = SignError.Malformed;
                    return false;
                }
                if (units[i] > MaxUnitsPerColumn)
                {
                    error = SignError.TooManyUnits;
                    return false;
                }
                if (tens[i] > MaxTensPerColumn)
                {
                    error = SignError.TooManyTens;
                    return false;
                }
                if (tens[i] > 0 || units[i] > 0) anyMark = true;
            }

            if (!anyMark)
            {
                error = SignError.Empty;
                return false;
            }

            value = Value(tens, units);
            error = SignError.None;
            return true;
        }

        /// <summary>
        /// The sexagesimal digits of a value, most significant first: 3661 becomes {1, 1, 1}.
        /// Zero is one column holding nothing.
        /// </summary>
        public static int[] Columns(int value)
        {
            if (value <= 0) return new[] { 0 };
            int count = ColumnCount(value);
            var columns = new int[count];
            for (int i = count - 1; i >= 0; i--)
            {
                columns[i] = value % Radix;
                value /= Radix;
            }
            return columns;
        }

        /// <summary>How many sexagesimal columns a value needs. Zero still needs one.</summary>
        public static int ColumnCount(int value)
        {
            if (value <= 0) return 1;
            int count = 0;
            while (value > 0)
            {
                count++;
                value /= Radix;
            }
            return count;
        }

        /// <summary>One column in words, PT-BR, for the critique and the panel caption.</summary>
        public static string Describe(int tens, int units)
        {
            if (tens <= 0 && units <= 0) return "nada";
            var text = new StringBuilder();
            if (tens > 0) text.Append(tens).Append(tens == 1 ? " cunha deitada" : " cunhas deitadas");
            if (tens > 0 && units > 0) text.Append(" e ");
            if (units > 0) text.Append(units).Append(units == 1 ? " prego" : " pregos");
            return text.ToString();
        }
    }

    /// <summary>One delivery the Scribe reads out loud, to be added up and written down.</summary>
    [Serializable]
    public sealed class ReceiptLine
    {
        public string label;
        public int quantity;
    }

    /// <summary>
    /// The barley receipt of line A: add the deliveries, then write the total in sexagesimal.
    /// The rules live here, away from Unity, so the lesson is EditMode-testable.
    /// </summary>
    public static class SexagesimalReceipt
    {
        /// <summary>The quantity the receipt asks for. A null or empty receipt asks for nothing.</summary>
        public static int Total(ReceiptLine[] lines)
        {
            if (lines == null) return 0;
            int sum = 0;
            foreach (var line in lines)
                if (line != null) sum += line.quantity;
            return sum;
        }

        public static SexagesimalVerdict Check(ReceiptLine[] lines, int[] tens, int[] units,
            out int entered, out int target)
        {
            target = Total(lines);
            if (!Sexagesimal.TryValue(tens, units, out entered, out SignError error))
            {
                // An unreadable set of marks may still add up to the right number — writing sixty
                // as six horizontal wedges is exactly that — so the total is reported anyway.
                entered = Sexagesimal.Value(tens, units);
                return error == SignError.Empty ? SexagesimalVerdict.Empty
                                                : SexagesimalVerdict.OverflowColumn;
            }
            return entered == target ? SexagesimalVerdict.Correct : SexagesimalVerdict.WrongTotal;
        }

        /// <summary>
        /// What the Scribe says about a wrong answer, PT-BR. It names the direction, then the rule
        /// that was broken, and it never states the number: the point is to learn the notation.
        /// <paramref name="attempt"/> is 1 for the first wrong answer and grows from there.
        /// </summary>
        public static string Critique(SexagesimalVerdict verdict, int entered, int target, int attempt)
        {
            switch (verdict)
            {
                case SexagesimalVerdict.Correct:
                    return string.Empty;

                case SexagesimalVerdict.Empty:
                    return "A argila continua lisa. Marque os sinais: o prego de pé vale um, " +
                           "a cunha deitada vale dez.";

                case SexagesimalVerdict.OverflowColumn:
                    return attempt <= 1
                        ? "Os sinais não se leem assim. Olhe as colunas: alguma recebeu mais " +
                          "sinais do que cabe."
                        : "Dez pregos viram uma cunha deitada, e seis cunhas deitadas viram " +
                          "um sinal da coluna seguinte. Nenhuma coluna guarda mais que isso.";

                case SexagesimalVerdict.WrongTotal:
                    bool over = entered > target;
                    if (attempt <= 1)
                        return over
                            ? "Sobrou cevada nessa conta. Some as entregas outra vez."
                            : "Faltou cevada nessa conta. Some as entregas outra vez.";
                    if (attempt == 2)
                        return over
                            ? "Confira se não contou a mesma entrega duas vezes — e lembre que " +
                              "a coluna da esquerda já vale sessenta cada sinal."
                            : "Confira se não esqueceu uma entrega — e lembre que, passando de " +
                              "cinquenta e nove, um sinal sobe para a coluna da esquerda.";
                    return "Venha, escrevemos juntos: eu digo os sinais e você marca a argila.";

                default:
                    return string.Empty;
            }
        }
    }
}
