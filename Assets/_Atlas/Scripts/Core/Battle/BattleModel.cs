using System;
using System.Collections.Generic;

namespace Atlas.Core
{
    public enum BattleOutcome { Ongoing, Victory, Defeat }
    public enum QuizKind { None, PhaseChange, Final }

    /// <summary>What a player action did, so the scene can show it.</summary>
    public struct BattleHit
    {
        public int damage;        // taken from the boss bar
        public int blocked;       // absorbed by the boss guard
        public int assistDamage;  // second hit (MemoryBonus.Assist)
        public int heal;          // restored to the player
        public int counterDamage; // the boss hits back (memory flag false)
        public bool boosted;      // a Boost item was spent on this hit
        public bool weak;         // memory flag false
        public bool strong;       // memory flag true
        public bool shieldRaised; // Shield item
        public int boostAdded;    // Boost item
    }

    public struct BossTurn
    {
        public BossMove move;
        public int damage;
        public bool shielded; // a Shield item absorbed the hit
    }

    public struct AnswerResult
    {
        public bool correct;
        public int damage;
        public int heal;
        public bool decisive; // final question answered right: the fight is won
        public int recovered; // final question answered wrong: boss bar restored
    }

    /// <summary>
    /// Rules of the turn-based memory duel, free of scene code. One instance per fight.
    /// The boss cannot skip a phase: damage stops at 1 until the next phase's questions are answered,
    /// and an empty bar asks the final question when the definition has one.
    /// </summary>
    public sealed class BattleModel
    {
        private static readonly BossMove FallbackMove = new BossMove { name = "Golpe", minDamage = 6, maxDamage = 10 };

        private readonly BattleDefinition def;
        private readonly Random rng;
        private readonly HashSet<string> owned;
        private readonly Func<string, bool?> flagLookup;
        private readonly HashSet<string> visitedPois;
        private readonly HashSet<BattleMemory> usedMemories = new HashSet<BattleMemory>();
        private readonly HashSet<BattleItem> usedItems = new HashSet<BattleItem>();
        private readonly HashSet<BattleQuestion> asked = new HashSet<BattleQuestion>();
        private BossMove lastMove;

        public BattleDefinition Definition => def;
        public int Boss { get; private set; }
        public int BossMax => def.bossMax;
        public int Player { get; private set; }
        public int PlayerMax => def.playerMax;
        public int PhaseIndex { get; private set; }
        public BossPhase Phase => def.phases != null && def.phases.Length > 0 ? def.phases[PhaseIndex] : null;
        public QuizKind PendingQuiz { get; private set; }
        /// <summary>Questions left in the pending quiz.</summary>
        public int PendingQuestions { get; private set; }
        /// <summary>Questions in the pending quiz when it started.</summary>
        public int QuizLength { get; private set; }
        public BattleOutcome Outcome { get; private set; }
        /// <summary>Share of the player's next hit the boss blocks.</summary>
        public int GuardPercent { get; private set; }
        /// <summary>The next boss hit is absorbed.</summary>
        public bool Shielded { get; private set; }
        /// <summary>Power added to the next Lembrar.</summary>
        public int Boost { get; private set; }
        public int QuestionsAsked { get; private set; }
        public int CorrectAnswers { get; private set; }

        private readonly Func<string, bool> nodeReached;

        /// <summary>Consumables spent in this fight (the controller takes them from the bag on victory).</summary>
        public IEnumerable<BattleItem> UsedItems => usedItems;

        public BattleModel(BattleDefinition definition, int seed, IEnumerable<string> ownedItems,
            Func<string, bool?> flags = null, IEnumerable<string> visitedPoiIds = null,
            Func<string, bool> nodeReached = null)
        {
            this.nodeReached = nodeReached ?? (_ => true);
            def = definition ?? throw new ArgumentNullException(nameof(definition));
            rng = new Random(seed);
            owned = new HashSet<string>(ownedItems ?? Array.Empty<string>());
            flagLookup = flags ?? (_ => null);
            visitedPois = new HashSet<string>(visitedPoiIds ?? Array.Empty<string>());
            Boss = def.bossMax;
            Player = def.playerMax;
        }

        // ---------- what the player can use ----------

        public List<BattleMemory> OwnedMemories()
        {
            var list = new List<BattleMemory>();
            foreach (var m in def.memories ?? Array.Empty<BattleMemory>())
                if (m != null && owned.Contains(m.itemId)) list.Add(m);
            return list;
        }

        public List<BattleItem> OwnedItems()
        {
            var list = new List<BattleItem>();
            foreach (var i in def.items ?? Array.Empty<BattleItem>())
                if (i != null && owned.Contains(i.itemId)) list.Add(i);
            return list;
        }

        public bool IsUsed(BattleMemory memory) => usedMemories.Contains(memory);
        public bool IsUsed(BattleItem item) => usedItems.Contains(item);
        public bool CanRemember => OwnedMemories().Exists(m => !IsUsed(m));
        public bool CanUseItem => OwnedItems().Exists(i => !IsUsed(i));

        /// <summary>Bar shares where a later phase starts (for markers on the boss bar).</summary>
        public List<float> PhaseMarks()
        {
            var marks = new List<float>();
            for (int i = 1; i < (def.phases?.Length ?? 0); i++) marks.Add(def.phases[i].startsAt);
            return marks;
        }

        public bool? FlagOf(BattleMemory memory) => string.IsNullOrEmpty(memory.flag) ? null : flagLookup(memory.flag);

        // ---------- player actions ----------

        public BattleHit Attack()
        {
            var hit = new BattleHit();
            HitBoss(rng.Next(def.attackMin, Math.Max(def.attackMin, def.attackMax) + 1), ref hit);
            CheckThresholds();
            return hit;
        }

        public BattleHit Remember(BattleMemory memory)
        {
            var hit = new BattleHit();
            if (memory == null || IsUsed(memory) || !owned.Contains(memory.itemId)) return hit;
            usedMemories.Add(memory);

            bool? flag = FlagOf(memory);
            int power = flag == false ? memory.powerIfFlagFalse : memory.power;
            hit.weak = flag == false;
            if (flag == true && memory.bonusIfFlagTrue != MemoryBonus.None)
            {
                hit.strong = true;
                switch (memory.bonusIfFlagTrue)
                {
                    case MemoryBonus.ExtraPower: power += memory.bonusAmount; break;
                    case MemoryBonus.Heal: hit.heal = memory.bonusAmount; break;
                    case MemoryBonus.Assist: hit.assistDamage = memory.bonusAmount; break;
                    case MemoryBonus.Guard: Shielded = hit.shieldRaised = true; break;
                }
            }
            if (Boost > 0)
            {
                power += Boost;
                Boost = 0;
                hit.boosted = true;
            }

            HitBoss(power, ref hit);
            if (hit.assistDamage > 0) hit.assistDamage = DamageBoss(hit.assistDamage);
            if (hit.heal > 0) hit.heal = HealPlayer(hit.heal);
            if (flag == false && memory.counterDamageIfFlagFalse > 0)
                hit.counterDamage = DamagePlayer(memory.counterDamageIfFlagFalse);
            CheckThresholds();
            return hit;
        }

        public BattleHit UseItem(BattleItem item)
        {
            var hit = new BattleHit();
            if (item == null || IsUsed(item) || !owned.Contains(item.itemId)) return hit;
            usedItems.Add(item);
            switch (item.effect)
            {
                case BattleItemEffect.Heal: hit.heal = HealPlayer(item.amount); break;
                case BattleItemEffect.Shield: Shielded = hit.shieldRaised = true; break;
                case BattleItemEffect.Boost: Boost += item.amount; hit.boostAdded = item.amount; break;
            }
            return hit;
        }

        // ---------- boss ----------

        public BossTurn BossAct()
        {
            var turn = new BossTurn { move = ChooseMove() };
            int damage = rng.Next(turn.move.minDamage, Math.Max(turn.move.minDamage, turn.move.maxDamage) + 1);
            if (Shielded)
            {
                Shielded = false;
                turn.shielded = true;
                damage = 0;
            }
            turn.damage = DamagePlayer(damage);
            if (turn.move.guardPercent > 0) GuardPercent = turn.move.guardPercent;
            lastMove = turn.move;
            return turn;
        }

        private BossMove ChooseMove()
        {
            var moves = Phase?.moves;
            if (moves == null || moves.Length == 0) return FallbackMove;
            float total = 0f;
            foreach (var m in moves) total += Weight(m);
            if (total <= 0f) return moves[0];
            double roll = rng.NextDouble() * total;
            foreach (var m in moves)
            {
                roll -= Weight(m);
                if (roll <= 0) return m;
            }
            return moves[moves.Length - 1];
        }

        // The same move twice in a row is less likely, so the boss feels less repetitive.
        private float Weight(BossMove m) => m == null ? 0f : Math.Max(0f, m.weight) * (m == lastMove && Phase.moves.Length > 1 ? 0.35f : 1f);

        // ---------- quiz ----------

        public bool HasQuestions
        {
            get
            {
                foreach (var q in def.questions ?? Array.Empty<BattleQuestion>())
                    if (q != null && q.IsValid) return true;
                return false;
            }
        }

        /// <summary>Picks an unasked question, preferring places the player visited (general ones count as visited).</summary>
        public BattleQuestion NextQuestion()
        {
            var valid = new List<BattleQuestion>();
            foreach (var q in def.questions ?? Array.Empty<BattleQuestion>())
                if (q != null && q.IsValid) valid.Add(q);
            if (valid.Count == 0) return null;

            // Only taught questions are drawn (teaching node reached, or none set). Untaught ones come in only when
            // nothing at all is taught, so a fight never runs dry. Recycling happens inside the taught set first.
            bool Taught(BattleQuestion q) => string.IsNullOrEmpty(q.teachingNode) || nodeReached(q.teachingNode);
            var candidates = valid.FindAll(Taught);
            if (candidates.Count == 0) candidates = valid;

            var fresh = candidates.FindAll(q => !asked.Contains(q));
            if (fresh.Count == 0)
            {
                asked.RemoveWhere(candidates.Contains);
                fresh = candidates;
            }
            // Among them, prefer places the player visited (general ones count as visited).
            var known = fresh.FindAll(q => string.IsNullOrEmpty(q.poiId) || visitedPois.Contains(q.poiId));
            var pool = known.Count > 0 ? known : fresh;
            var pick = pool[rng.Next(pool.Count)];
            asked.Add(pick);
            return pick;
        }

        /// <summary>Display order for the answers, so the right one is not always in the same place.</summary>
        public int[] AnswerOrder(BattleQuestion question)
        {
            int n = question.answers.Length;
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            for (int i = n - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            return order;
        }

        /// <param name="answerIndex">Index into question.answers (not the display position).</param>
        public AnswerResult Answer(BattleQuestion question, int answerIndex)
        {
            var result = new AnswerResult { correct = question != null && answerIndex == question.correctIndex };
            if (PendingQuiz == QuizKind.None || Outcome != BattleOutcome.Ongoing) return result;
            QuestionsAsked++;
            if (result.correct) CorrectAnswers++;
            PendingQuestions--;

            if (PendingQuiz == QuizKind.Final)
            {
                PendingQuiz = QuizKind.None;
                if (result.correct)
                {
                    result.decisive = true;
                    Boss = 0;
                    Outcome = BattleOutcome.Victory;
                }
                else
                {
                    int recovered = Math.Max(1, (int)Math.Round(def.wrongFinalRecovery * def.bossMax));
                    Boss = Math.Min(def.bossMax, recovered);
                    result.recovered = Boss;
                }
                return result;
            }

            if (result.correct)
            {
                result.damage = DamageBoss(def.correctAnswerDamage);
                result.heal = HealPlayer(def.correctAnswerHeal);
            }
            if (PendingQuestions <= 0)
            {
                PendingQuiz = QuizKind.None;
                PhaseIndex++;
                CheckThresholds(); // right answers may already reach the next phase
            }
            return result;
        }

        // ---------- bars ----------

        private bool HasNextPhase => def.phases != null && PhaseIndex + 1 < def.phases.Length;
        private int Threshold(int phase) => (int)Math.Ceiling(def.phases[phase].startsAt * def.bossMax);

        private void HitBoss(int amount, ref BattleHit hit)
        {
            if (GuardPercent > 0)
            {
                hit.blocked = amount * GuardPercent / 100;
                amount -= hit.blocked;
                GuardPercent = 0;
            }
            hit.damage = DamageBoss(amount);
        }

        /// <returns>Damage actually taken. The bar stops at 1 while a phase is still ahead.</returns>
        private int DamageBoss(int amount)
        {
            int floor = HasNextPhase || PendingQuiz == QuizKind.PhaseChange ? 1 : 0;
            int before = Boss;
            Boss = Math.Max(floor, Boss - Math.Max(0, amount));
            return before - Boss;
        }

        private int DamagePlayer(int amount)
        {
            int before = Player;
            Player = Math.Max(0, Player - Math.Max(0, amount));
            if (Player <= 0 && Outcome == BattleOutcome.Ongoing) Outcome = BattleOutcome.Defeat;
            return before - Player;
        }

        private int HealPlayer(int amount)
        {
            int before = Player;
            Player = Math.Min(def.playerMax, Player + Math.Max(0, amount));
            return Player - before;
        }

        private void CheckThresholds()
        {
            if (Outcome != BattleOutcome.Ongoing || PendingQuiz != QuizKind.None) return;
            if (HasNextPhase && Boss <= Threshold(PhaseIndex + 1))
            {
                var next = def.phases[PhaseIndex + 1];
                if (next.questionCount > 0 && HasQuestions)
                {
                    PendingQuiz = QuizKind.PhaseChange;
                    PendingQuestions = QuizLength = next.questionCount;
                    return;
                }
                PhaseIndex++;
                CheckThresholds();
                return;
            }
            if (Boss > 0) return;
            if (def.finalQuestion && HasQuestions)
            {
                PendingQuiz = QuizKind.Final;
                PendingQuestions = QuizLength = 1;
            }
            else Outcome = BattleOutcome.Victory;
        }
    }
}
