using System;
using UnityEngine;

namespace Atlas.Core.Puzzles
{
    /// <summary>
    /// One sluice on the canal. <see cref="order"/> is what makes it part of the solution:
    /// zero means the gate is optional scenery the player may work for their own reasons
    /// (the reed village's gate exists so the decision has something to be about), and
    /// <see cref="openWhenSolved"/> is then unused.
    /// </summary>
    [Serializable]
    public sealed class SluiceDefinition
    {
        [Tooltip("Id estável, ex. sluice.head — o SluiceGate da cena guarda este mesmo id.")]
        public string id;
        [Tooltip("Nome PT-BR usado nas falas da própria comporta.")]
        public string displayName;
        [Tooltip("Estado que a comporta precisa ter no fim. Ignorado quando order = 0.")]
        public bool openWhenSolved = true;
        [Tooltip("1..n, a ordem em que o canal aceita ser mexido. 0 = opcional, fora da solução.")]
        [Min(0)] public int order;
    }

    public enum SluiceResult
    {
        /// <summary>The change happened and the puzzle is still open.</summary>
        Ok,
        /// <summary>The change happened and finished the puzzle.</summary>
        Solved,
        /// <summary>There is no water on this side yet: an earlier step is missing.</summary>
        OutOfOrder,
        /// <summary>Nothing to do — already in that state, or the puzzle is over.</summary>
        AlreadyThere,
        /// <summary>The shaduf has nothing to lift because the canal upstream is shut.</summary>
        NoWaterYet,
        /// <summary>No gate carries that id.</summary>
        Unknown,
    }

    /// <summary>
    /// The water of line B: open the head gate, raise the shaduf, open the field gate — in that
    /// order, because each step is what gives the next one water to move.
    /// <para>
    /// Working out of order never resets anything and never locks the canal; it refuses, counts a
    /// mistake, and lets the player try again. A puzzle whose failure state is "walk back" is a
    /// puzzle that can strand someone, and no node in this level may become unreachable.
    /// </para>
    /// </summary>
    public sealed class SluiceNetwork
    {
        private readonly SluiceDefinition[] gates;
        private readonly bool[] open;
        private readonly int shadufOrder;

        /// <param name="shadufOrder">Where raising the shaduf falls in the order.
        /// Zero leaves the shaduf out of the puzzle entirely.</param>
        public SluiceNetwork(SluiceDefinition[] gates, int shadufOrder = 0)
        {
            this.gates = gates ?? Array.Empty<SluiceDefinition>();
            this.shadufOrder = shadufOrder;
            open = new bool[this.gates.Length];
        }

        public bool ShadufRaised { get; private set; }
        public bool Solved { get; private set; }
        public int Mistakes { get; private set; }

        public bool IsOpen(string id)
        {
            int index = IndexOf(id);
            return index >= 0 && open[index];
        }

        public SluiceResult Set(string id, bool shouldOpen)
        {
            if (Solved) return SluiceResult.AlreadyThere;

            int index = IndexOf(id);
            if (index < 0) return SluiceResult.Unknown;
            if (open[index] == shouldOpen) return SluiceResult.AlreadyThere;

            int order = gates[index].order;
            if (order > 0 && order > NextStepOrder())
            {
                Mistakes++;
                return SluiceResult.OutOfOrder;
            }

            open[index] = shouldOpen;
            return Settle();
        }

        public SluiceResult RaiseShaduf()
        {
            if (Solved) return SluiceResult.AlreadyThere;
            if (ShadufRaised) return SluiceResult.AlreadyThere;

            if (shadufOrder > 0 && shadufOrder > NextStepOrder())
            {
                Mistakes++;
                return SluiceResult.NoWaterYet;
            }

            ShadufRaised = true;
            return Settle();
        }

        /// <summary>The canal spills and everything shuts. A solved network is final and ignores it.</summary>
        public void Reset()
        {
            if (Solved) return;
            Array.Clear(open, 0, open.Length);
            ShadufRaised = false;
        }

        private SluiceResult Settle()
        {
            if (!IsAtTarget()) return SluiceResult.Ok;
            Solved = true;
            return SluiceResult.Solved;
        }

        private bool IsAtTarget()
        {
            if (shadufOrder > 0 && !ShadufRaised) return false;
            for (int i = 0; i < gates.Length; i++)
            {
                var gate = gates[i];
                if (gate == null || gate.order <= 0) continue; // optional gates never block the solve
                if (open[i] != gate.openWhenSolved) return false;
            }
            return true;
        }

        /// <summary>
        /// The order of the earliest step still missing, or <see cref="int.MaxValue"/> when the
        /// configuration is already the target. A step whose order is larger than this is early.
        /// </summary>
        private int NextStepOrder()
        {
            int next = int.MaxValue;
            if (shadufOrder > 0 && !ShadufRaised) next = shadufOrder;
            for (int i = 0; i < gates.Length; i++)
            {
                var gate = gates[i];
                if (gate == null || gate.order <= 0) continue;
                if (open[i] == gate.openWhenSolved) continue;
                if (gate.order < next) next = gate.order;
            }
            return next;
        }

        private int IndexOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (int i = 0; i < gates.Length; i++)
                if (gates[i] != null && gates[i].id == id) return i;
            return -1;
        }
    }
}
