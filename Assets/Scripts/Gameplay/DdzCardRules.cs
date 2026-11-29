using System;
using System.Collections.Generic;
using Doudizhu.Proto;

namespace Doudizhu.Gameplay
{
    public readonly struct CardEvaluation
    {
        public readonly HandType Type;
        public readonly int MainRank;
        public readonly int SeqLen;
        public readonly int Count;

        public CardEvaluation(HandType type, int mainRank = 0, int seqLen = 0, int count = 0)
        {
            Type = type;
            MainRank = mainRank;
            SeqLen = seqLen;
            Count = count;
        }
    }

    /// <summary>
    /// Client-side mirror of server-ddz/internal/rules/cards.go for instant card selection
    /// validation, legal play hints ("提示"), and live card counter ("记牌器").
    /// </summary>
    public static class DdzCardRules
    {
        public const uint SmallJoker = 52;
        public const uint BigJoker = 53;
        public const int DeckSize = 54;

        private static readonly string[] SuitAtlasNames = { "spades", "hearts", "clubs", "diamonds" };
        private static readonly string[] RankAtlasNames = { "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K", "A", "2" };
        private static readonly string[] SuitSymbols = { "♠", "♥", "♣", "♦" };
        public static readonly string[] CounterRankLabels = { "大王", "小王", "2", "A", "K", "Q", "J", "10", "9", "8", "7", "6", "5", "4", "3" };

        public static int Rank(uint card)
        {
            if (card == SmallJoker) return 13;
            if (card == BigJoker) return 14;
            return (int)(card / 4);
        }

        public static int Suit(uint card) => card >= SmallJoker ? 4 : (int)(card % 4);

        /// <summary>
        /// Maps canonical card ID (0..53) to the exact sprite ID inside art/assets/game/atlas.json.
        /// </summary>
        public static string CardAtlasId(uint card)
        {
            if (card == SmallJoker) return "ui.cards.joker-small.png";
            if (card == BigJoker) return "ui.cards.joker-big.png";
            int r = (int)(card / 4);
            int s = (int)(card % 4);
            if (r < 0 || r >= RankAtlasNames.Length || s < 0 || s >= SuitAtlasNames.Length)
                return "ui.cards-source.back-jade.png";
            return $"ui.cards.{SuitAtlasNames[s]}-{RankAtlasNames[r]}.png";
        }

        public static string CardLabel(uint card)
        {
            if (card == SmallJoker) return "小王";
            if (card == BigJoker) return "大王";
            int r = Rank(card);
            int s = Suit(card);
            if (r < 0 || r >= RankAtlasNames.Length || s < 0 || s >= SuitSymbols.Length) return "?";
            return SuitSymbols[s] + RankAtlasNames[r];
        }

        public static string HandTypeDisplayName(HandType type)
        {
            switch (type)
            {
                case HandType.HandSingle: return "单张";
                case HandType.HandPair: return "对子";
                case HandType.HandTriple: return "三张";
                case HandType.HandTripleSingle: return "三带一";
                case HandType.HandTriplePair: return "三带二";
                case HandType.HandStraight: return "顺子";
                case HandType.HandDoubleStraight: return "连对";
                case HandType.HandAirplane: return "飞机";
                case HandType.HandAirplaneSingles: return "飞机带单";
                case HandType.HandAirplanePairs: return "飞机带对";
                case HandType.HandFourTwoSingles: return "四带二";
                case HandType.HandFourTwoPairs: return "四带两对";
                case HandType.HandBomb: return "炸弹！";
                case HandType.HandRocket: return "王炸！！";
                case HandType.HandPass: return "不出";
                default: return string.Empty;
            }
        }

        public static void SortCardsDesc(List<uint> cards)
        {
            cards.Sort((a, b) =>
            {
                int ra = Rank(a);
                int rb = Rank(b);
                if (ra != rb) return rb.CompareTo(ra);
                return a.CompareTo(b);
            });
        }

        /// <summary>
        /// Smart combo sort ("理牌: 炸弹置顶"): places Rocket & Bombs first, then Triples,
        /// Pairs, and Singles (each group ordered by rank descending).
        /// </summary>
        public static void SortCardsByCombo(List<uint> cards)
        {
            if (cards == null || cards.Count <= 1) return;
            int[] cnt = new int[15];
            for (int i = 0; i < cards.Count; i++) cnt[Rank(cards[i])]++;
            bool hasRocket = cnt[13] == 1 && cnt[14] == 1;

            int GroupPriority(uint c)
            {
                int r = Rank(c);
                if (hasRocket && (r == 13 || r == 14)) return 5;
                if (cnt[r] == 4) return 4;
                if (cnt[r] == 3) return 3;
                if (cnt[r] == 2) return 2;
                return 1;
            }

            cards.Sort((a, b) =>
            {
                int ga = GroupPriority(a);
                int gb = GroupPriority(b);
                if (ga != gb) return gb.CompareTo(ga);
                int ra = Rank(a);
                int rb = Rank(b);
                if (ra != rb) return rb.CompareTo(ra);
                return a.CompareTo(b);
            });
        }

        public static CardEvaluation Classify(IReadOnlyList<uint> cards)
        {
            int n = cards == null ? 0 : cards.Count;
            if (n == 0) return new CardEvaluation(HandType.HandInvalid);

            int[] counts = new int[15];
            var seen = new HashSet<uint>();
            for (int i = 0; i < n; i++)
            {
                uint c = cards[i];
                if (c >= DeckSize || !seen.Add(c))
                    return new CardEvaluation(HandType.HandInvalid);
                counts[Rank(c)]++;
            }

            if (n == 2 && counts[13] == 1 && counts[14] == 1)
                return new CardEvaluation(HandType.HandRocket, 14, 1, 2);

            var singles = new List<int>();
            var pairs = new List<int>();
            var triples = new List<int>();
            var quads = new List<int>();
            for (int r = 0; r < 15; r++)
            {
                switch (counts[r])
                {
                    case 1: singles.Add(r); break;
                    case 2: pairs.Add(r); break;
                    case 3: triples.Add(r); break;
                    case 4: quads.Add(r); break;
                }
            }

            switch (n)
            {
                case 1:
                    return new CardEvaluation(HandType.HandSingle, singles[0], 1, 1);
                case 2:
                    return pairs.Count == 1
                        ? new CardEvaluation(HandType.HandPair, pairs[0], 1, 2)
                        : new CardEvaluation(HandType.HandInvalid);
                case 3:
                    return triples.Count == 1
                        ? new CardEvaluation(HandType.HandTriple, triples[0], 1, 3)
                        : new CardEvaluation(HandType.HandInvalid);
                case 4:
                    if (quads.Count == 1) return new CardEvaluation(HandType.HandBomb, quads[0], 1, 4);
                    if (triples.Count == 1 && singles.Count == 1)
                        return new CardEvaluation(HandType.HandTripleSingle, triples[0], 1, 4);
                    return new CardEvaluation(HandType.HandInvalid);
                case 5:
                    if (triples.Count == 1 && pairs.Count == 1)
                        return new CardEvaluation(HandType.HandTriplePair, triples[0], 1, 5);
                    break;
            }

            if (n >= 5 && singles.Count == n && singles[singles.Count - 1] <= 11 && IsConsecutive(singles))
                return new CardEvaluation(HandType.HandStraight, singles[0], n, n);

            if (n >= 6 && n % 2 == 0 && pairs.Count == n / 2 && pairs[pairs.Count - 1] <= 11 && IsConsecutive(pairs))
                return new CardEvaluation(HandType.HandDoubleStraight, pairs[0], pairs.Count, n);

            if (n >= 6 && n % 3 == 0 && triples.Count == n / 3 && triples[triples.Count - 1] <= 11 && IsConsecutive(triples))
                return new CardEvaluation(HandType.HandAirplane, triples[0], triples.Count, n);

            if (n >= 8 && n % 4 == 0 && TryFindHighestTripleRun(counts, n / 4, out int airSingleStart))
                return new CardEvaluation(HandType.HandAirplaneSingles, airSingleStart, n / 4, n);

            if (n >= 10 && n % 5 == 0 && TryFindHighestTripleRunWithPairs(counts, n / 5, out int airPairStart))
                return new CardEvaluation(HandType.HandAirplanePairs, airPairStart, n / 5, n);

            if (n == 6 && quads.Count == 1)
                return new CardEvaluation(HandType.HandFourTwoSingles, quads[0], 1, 6);

            if (n == 8 && quads.Count >= 1 && singles.Count == 0 && triples.Count == 0)
            {
                if (quads.Count == 2 || (quads.Count == 1 && pairs.Count == 2))
                    return new CardEvaluation(HandType.HandFourTwoPairs, quads[quads.Count - 1], 1, 8);
            }

            return new CardEvaluation(HandType.HandInvalid);
        }

        public static bool CanBeat(CardEvaluation prev, CardEvaluation next)
        {
            if (next.Type == HandType.HandInvalid || next.Type == HandType.HandPass) return false;
            if (prev.Type == HandType.HandInvalid || prev.Type == HandType.HandPass) return true;
            if (prev.Type == HandType.HandRocket) return false;
            if (next.Type == HandType.HandRocket) return true;
            if (next.Type == HandType.HandBomb)
                return prev.Type != HandType.HandBomb || next.MainRank > prev.MainRank;
            if (prev.Type == HandType.HandBomb) return false;
            return next.Type == prev.Type && next.SeqLen == prev.SeqLen && next.MainRank > prev.MainRank;
        }

        public static List<List<uint>> FindHints(IReadOnlyList<uint> hand, CardEvaluation prev)
        {
            var hints = new List<List<uint>>();
            if (hand == null || hand.Count == 0) return hints;

            var sorted = new List<uint>(hand);
            sorted.Sort((a, b) =>
            {
                int ra = Rank(a);
                int rb = Rank(b);
                return ra != rb ? ra.CompareTo(rb) : a.CompareTo(b);
            });

            var byRank = new List<uint>[15];
            for (int r = 0; r < 15; r++) byRank[r] = new List<uint>(4);
            for (int i = 0; i < sorted.Count; i++) byRank[Rank(sorted[i])].Add(sorted[i]);

            if (prev.Type == HandType.HandInvalid || prev.Type == HandType.HandPass)
            {
                if (Classify(sorted).Type != HandType.HandInvalid)
                    hints.Add(new List<uint>(sorted));
                for (int start = 0; start <= 7; start++)
                {
                    var run = new List<uint>();
                    for (int r = start; r <= 11 && byRank[r].Count >= 1; r++) run.Add(byRank[r][0]);
                    if (run.Count >= 5) { hints.Add(run); break; }
                }
                for (int r = 0; r < 13; r++)
                {
                    if (byRank[r].Count == 2) { hints.Add(new List<uint> { byRank[r][0], byRank[r][1] }); break; }
                }
                hints.Add(new List<uint> { sorted[0] });
                return hints;
            }

            if (prev.Type == HandType.HandRocket) return hints;

            switch (prev.Type)
            {
                case HandType.HandSingle:
                    for (int r = prev.MainRank + 1; r < 15; r++)
                        if (byRank[r].Count >= 1) hints.Add(new List<uint> { byRank[r][0] });
                    break;
                case HandType.HandPair:
                    for (int r = prev.MainRank + 1; r < 13; r++)
                        if (byRank[r].Count >= 2) hints.Add(new List<uint> { byRank[r][0], byRank[r][1] });
                    break;
                case HandType.HandTriple:
                    for (int r = prev.MainRank + 1; r < 13; r++)
                        if (byRank[r].Count >= 3) hints.Add(new List<uint> { byRank[r][0], byRank[r][1], byRank[r][2] });
                    break;
                case HandType.HandTripleSingle:
                    for (int r = prev.MainRank + 1; r < 13; r++)
                    {
                        if (byRank[r].Count < 3) continue;
                        for (int kr = 0; kr < 15; kr++)
                        {
                            if (kr != r && byRank[kr].Count >= 1)
                            {
                                hints.Add(new List<uint> { byRank[r][0], byRank[r][1], byRank[r][2], byRank[kr][0] });
                                break;
                            }
                        }
                    }
                    break;
                case HandType.HandTriplePair:
                    for (int r = prev.MainRank + 1; r < 13; r++)
                    {
                        if (byRank[r].Count < 3) continue;
                        for (int kr = 0; kr < 13; kr++)
                        {
                            if (kr != r && byRank[kr].Count >= 2)
                            {
                                hints.Add(new List<uint> { byRank[r][0], byRank[r][1], byRank[r][2], byRank[kr][0], byRank[kr][1] });
                                break;
                            }
                        }
                    }
                    break;
                case HandType.HandStraight:
                    for (int start = prev.MainRank + 1; start + prev.SeqLen - 1 <= 11; start++)
                    {
                        var cand = new List<uint>(prev.SeqLen);
                        bool ok = true;
                        for (int r = start; r < start + prev.SeqLen; r++)
                        {
                            if (byRank[r].Count < 1) { ok = false; break; }
                            cand.Add(byRank[r][0]);
                        }
                        if (ok) hints.Add(cand);
                    }
                    break;
                case HandType.HandDoubleStraight:
                    for (int start = prev.MainRank + 1; start + prev.SeqLen - 1 <= 11; start++)
                    {
                        var cand = new List<uint>(prev.SeqLen * 2);
                        bool ok = true;
                        for (int r = start; r < start + prev.SeqLen; r++)
                        {
                            if (byRank[r].Count < 2) { ok = false; break; }
                            cand.Add(byRank[r][0]);
                            cand.Add(byRank[r][1]);
                        }
                        if (ok) hints.Add(cand);
                    }
                    break;
                case HandType.HandAirplane:
                    for (int start = prev.MainRank + 1; start + prev.SeqLen - 1 <= 11; start++)
                    {
                        var cand = new List<uint>(prev.SeqLen * 3);
                        bool ok = true;
                        for (int r = start; r < start + prev.SeqLen; r++)
                        {
                            if (byRank[r].Count < 3) { ok = false; break; }
                            cand.Add(byRank[r][0]);
                            cand.Add(byRank[r][1]);
                            cand.Add(byRank[r][2]);
                        }
                        if (ok) hints.Add(cand);
                    }
                    break;
            }

            int minBomb = prev.Type == HandType.HandBomb ? prev.MainRank + 1 : 0;
            for (int r = minBomb; r < 13; r++)
                if (byRank[r].Count == 4)
                    hints.Add(new List<uint> { byRank[r][0], byRank[r][1], byRank[r][2], byRank[r][3] });

            if (byRank[13].Count == 1 && byRank[14].Count == 1)
                hints.Add(new List<uint> { SmallJoker, BigJoker });

            return hints;
        }

        /// <summary>
        /// Computes remaining outside cards per rank (index 0 = BigJoker, ..., 14 = 3) for the live card counter (记牌器).
        /// </summary>
        public static int[] ComputeRemainingCounter(IReadOnlyList<uint> myHand, IReadOnlyList<uint> playedHistory)
        {
            int[] remByRank = new int[15];
            for (int r = 0; r < 13; r++) remByRank[r] = 4;
            remByRank[13] = 1;
            remByRank[14] = 1;

            var seen = new HashSet<uint>();
            if (myHand != null)
            {
                for (int i = 0; i < myHand.Count; i++)
                    if (myHand[i] < DeckSize && seen.Add(myHand[i])) remByRank[Rank(myHand[i])]--;
            }
            if (playedHistory != null)
            {
                for (int i = 0; i < playedHistory.Count; i++)
                    if (playedHistory[i] < DeckSize && seen.Add(playedHistory[i])) remByRank[Rank(playedHistory[i])]--;
            }

            int[] displayOrder = new int[15];
            for (int i = 0; i < 15; i++)
            {
                int r = 14 - i;
                displayOrder[i] = Math.Max(0, remByRank[r]);
            }
            return displayOrder;
        }

        private static bool IsConsecutive(List<int> ranks)
        {
            for (int i = 1; i < ranks.Count; i++)
                if (ranks[i] != ranks[i - 1] + 1) return false;
            return true;
        }

        private static bool TryFindHighestTripleRun(int[] counts, int k, out int startRank)
        {
            for (int start = 11 - k + 1; start >= 0; start--)
            {
                bool ok = true;
                for (int r = start; r < start + k; r++)
                    if (counts[r] < 3) { ok = false; break; }
                if (ok) { startRank = start; return true; }
            }
            startRank = 0;
            return false;
        }

        private static bool TryFindHighestTripleRunWithPairs(int[] counts, int k, out int startRank)
        {
            for (int start = 11 - k + 1; start >= 0; start--)
            {
                bool ok = true;
                for (int r = start; r < start + k; r++)
                    if (counts[r] < 3) { ok = false; break; }
                if (!ok) continue;

                int remPairs = 0;
                bool valid = true;
                for (int r = 0; r < 15; r++)
                {
                    int rem = counts[r] - (r >= start && r < start + k ? 3 : 0);
                    if (rem == 0) continue;
                    if (rem % 2 != 0 || r >= 13) { valid = false; break; }
                    remPairs += rem / 2;
                }
                if (valid && remPairs == k) { startRank = start; return true; }
            }
            startRank = 0;
            return false;
        }
    }
}
