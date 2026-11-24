using System.Text;
using Atlas.Core.Puzzles;
using Atlas.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Atlas.Puzzles
{
    /// <summary>
    /// Line A: add up the Scribe's deliveries and write the total in sexagesimal, one vertical
    /// wedge at a time.
    /// <para>
    /// It is a screen surface and not marks on the desk mesh because the camera is a third-person
    /// orbit: a running total has to be readable, and from that camera a desk is not. The walk is
    /// a separate node — the water jar from the market well — so the route is still the content and
    /// this is the twenty seconds at the end of it.
    /// </para>
    /// </summary>
    public sealed class ScribeReceiptPuzzle : ModalPuzzle
    {
        private int[] tens, units;
        private int column;
        private string critique = string.Empty;

        protected override string KeysLegend =>
            "<color=" + HoloStyle.DimHex + ">1</color> prego   " +
            "<color=" + HoloStyle.DimHex + ">2</color> cunha deitada   " +
            "<color=" + HoloStyle.DimHex + ">Backspace</color> apagar   " +
            "<color=" + HoloStyle.DimHex + ">Tab</color> trocar de coluna   " +
            "<color=" + HoloStyle.DimHex + ">Enter</color> entregar   " +
            "<color=" + HoloStyle.DimHex + ">Esc</color> sair";

        protected override void OnSurfaceOpened()
        {
            // As marcas vivem no componente, não aqui: sair e voltar devolve a argila como estava,
            // junto com a contagem de tentativas, para a ajuda continuar de onde parou.
            int columns = Mathf.Max(1, definition.maxColumns);
            if (tens == null || tens.Length != columns)
            {
                tens = new int[columns];
                units = new int[columns];
                column = columns - 1; // começa nas unidades, que é onde se escreve primeiro
            }
        }

        protected override void ReadInput()
        {
            var keys = Keyboard.current;
            var pad = Gamepad.current;

            bool addUnit = keys?.digit1Key.wasPressedThisFrame == true ||
                           keys?.numpad1Key.wasPressedThisFrame == true ||
                           pad?.buttonWest.wasPressedThisFrame == true;
            bool addTen = keys?.digit2Key.wasPressedThisFrame == true ||
                          keys?.numpad2Key.wasPressedThisFrame == true ||
                          pad?.buttonNorth.wasPressedThisFrame == true;
            bool erase = keys?.backspaceKey.wasPressedThisFrame == true ||
                         pad?.leftShoulder.wasPressedThisFrame == true;
            bool nextColumn = keys?.tabKey.wasPressedThisFrame == true ||
                              pad?.rightShoulder.wasPressedThisFrame == true;
            bool submit = keys?.enterKey.wasPressedThisFrame == true ||
                          keys?.numpadEnterKey.wasPressedThisFrame == true ||
                          pad?.buttonSouth.wasPressedThisFrame == true;

            if (addUnit) { units[column]++; Changed(); }
            else if (addTen) { tens[column]++; Changed(); }
            else if (erase) { Erase(); }
            else if (nextColumn) { column = (column + tens.Length - 1) % tens.Length; Changed(); }
            else if (submit) { Check(); }
        }

        private void Changed()
        {
            critique = string.Empty;
            Announce();
            Redraw();
        }

        private void Erase()
        {
            // Apaga o último sinal da coluna: prego primeiro, que é a ordem em que se escreve.
            if (units[column] > 0) units[column]--;
            else if (tens[column] > 0) tens[column]--;
            else return;
            Changed();
        }

        private void Check()
        {
            var verdict = SexagesimalReceipt.Check(definition.lines, tens, units,
                out int entered, out int target);
            if (verdict == SexagesimalVerdict.Correct)
            {
                SolveAndHold();
                return;
            }

            // Submit(false) conta a tentativa primeiro, então a crítica já sai no nível certo.
            Submit(false);
            critique = SexagesimalReceipt.Critique(verdict, entered, target, Attempts);
            Announce();
            Redraw();
        }

        protected override void OnWrong(int attempts)
        {
            // Terceiro erro: o Escriba escreve com o jogador. A fala vem do Critique; aqui a
            // argila recebe o número certo, e entregar passa a ser só confirmar.
            if (attempts < 3) return;
            int target = definition.ReceiptTotal();
            int[] columns = Sexagesimal.Columns(target);
            for (int i = 0; i < tens.Length; i++)
            {
                int digit = i < tens.Length - columns.Length ? 0 : columns[i - (tens.Length - columns.Length)];
                tens[i] = digit / 10;
                units[i] = digit % 10;
            }
        }

        protected override void Redraw()
        {
            if (Surface == null) return;
            Surface.SetPrompt(Prompt());
            Surface.SetBoard(Board());
            Surface.SetFooter(string.IsNullOrEmpty(critique)
                ? $"<color={HoloStyle.DimHex}>Soma na argila: {Sexagesimal.Value(tens, units)}</color>"
                : $"<color={HoloStyle.AccentHex}>{critique}</color>");
        }

        private string Prompt()
        {
            var text = new StringBuilder();
            if (!string.IsNullOrEmpty(definition.prompt))
                text.Append($"<color={HoloStyle.AccentHex}>{definition.prompt}</color>\n");
            if (definition.lines != null)
                foreach (var line in definition.lines)
                    if (line != null)
                        text.Append($"<color={HoloStyle.DimHex}>{line.label}: {line.quantity}</color>   ");
            return text.ToString();
        }

        private string Board()
        {
            var text = new StringBuilder();
            for (int i = 0; i < tens.Length; i++)
            {
                string label = definition.columnNames != null && i < definition.columnNames.Length
                    ? definition.columnNames[i]
                    : $"coluna {i + 1}";
                string marks = Sexagesimal.Describe(tens[i], units[i]);
                string hex = i == column ? HoloStyle.AccentHex : HoloStyle.LockedHex;
                text.Append($"<color={hex}>[ {label} ]  {marks}</color>");
                if (i < tens.Length - 1) text.Append('\n');
            }
            return text.ToString();
        }
    }
}
