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
        public const int TwoDeckSize = 108;

        private static readonly string[] SuitAtlasNames = { "spades", "hearts", "clubs", "diamonds" };
        private static readonly string[] RankAtlasNames = { "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K", "A", "2" };
        private static readonly string[] SuitSymbols = { "♠", "♥", "♣", "♦" };
        public static readonly string[] CounterRankLabels = { "大王", "小王", "2", "A", "K", "Q", "J", "10", "9", "8", "7", "6", "5", "4", "3" };

        public static int Rank(uint card)
        {
            uint c = card % DeckSize;
            if (c == SmallJoker) return 13;
            if (c == BigJoker) return 14;
            return (int)(c / 4);
        }

        public static int Suit(uint card)
        {
            uint c = card % DeckSize;
            return c >= SmallJoker ? 4 : (int)(c % 4);
        }

        /// <summary>
        /// Maps canonical card ID (0..53 single deck, or 0..107 two-deck where Deck 2 = card+54)
        /// to the exact sprite ID inside art/assets/game/atlas.json.
        /// </summary>
        public static string CardAtlasId(uint card)
        {
            uint c = card % DeckSize;
            if (c == SmallJoker) return "ui.cards.joker-small.png";
            if (c == BigJoker) return "ui.cards.joker-big.png";
            int r = (int)(c / 4);
            int s = (int)(c % 4);
            if (r < 0 || r >= RankAtlasNames.Length || s < 0 || s >= SuitAtlasNames.Length)
                return "ui.cards-source.back-jade.png";
            return $"ui.cards.{SuitAtlasNames[s]}-{RankAtlasNames[r]}.png";
        }

        public static string CardLabel(uint card)
        {
            uint c = card % DeckSize;
            if (c == SmallJoker) return "小王";
            if (c == BigJoker) return "大王";
            int r = Rank(c);
            int s = Suit(c);
            if (r < 0 || r >= RankAtlasNames.Length || s < 0 || s >= SuitSymbols.Length) return "?";
            return SuitSymbols[s] + RankAtlasNames[r];
        }

        public static string RankLabel(int rank)
        {
            if (rank == 13) return "小王";
            if (rank == 14) return "大王";
            if (rank < 0 || rank >= RankAtlasNames.Length) return "?";
            return RankAtlasNames[rank];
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
                case HandType.HandSoftBomb: return "软炸弹！";
                case HandType.HandBomb: return "硬炸弹！";
                case HandType.HandPureLaiziBomb: return "纯癞子炸！！";
                case HandType.HandRocket: return "王炸！！";
                case HandType.HandBomb5: return "五炸！";
                case HandType.HandBomb6: return "六炸！！";
                case HandType.HandBomb7: return "七炸！！";
                case HandType.HandBomb8: return "八炸核爆！！！";
                case HandType.HandHeavenRocket: return "四王天王炸！！！";
                case HandType.HandPass: return "不出";
                default: return string.Empty;
            }
        }

        public static bool IsLaiziCard(uint card, IReadOnlyList<int> laiziRanks)
        {
            uint c = card % DeckSize;
            if (c >= SmallJoker || laiziRanks == null || laiziRanks.Count == 0) return false;
            int r = Rank(c);
            for (int i = 0; i < laiziRanks.Count; i++)
                if (laiziRanks[i] >= 0 && laiziRanks[i] <= 12 && laiziRanks[i] == r) return true;
            return false;
        }

        public static int BombPowerTier(HandType type)
        {
            switch (type)
            {
                case HandType.HandSoftBomb: return 1;
                case HandType.HandBomb: return 2;
                case HandType.HandPureLaiziBomb: return 3;
                case HandType.HandRocket: return 4;
                default: return 0;
            }
        }

        public static bool CanBeatWithLaizi(CardEvaluation prev, CardEvaluation next)
        {
            if (next.Type == HandType.HandInvalid || next.Type == HandType.HandPass) return false;
            if (prev.Type == HandType.HandInvalid || prev.Type == HandType.HandPass) return true;
            int pTier = BombPowerTier(prev.Type);
            int nTier = BombPowerTier(next.Type);
            if (nTier > 0 || pTier > 0)
            {
                if (nTier != pTier) return nTier > pTier;
                return next.MainRank > prev.MainRank;
            }
            return next.Type == prev.Type && next.Count == prev.Count && next.SeqLen == prev.SeqLen && next.MainRank > prev.MainRank;
        }

        public static CardEvaluation ClassifyWithLaizi(IReadOnlyList<uint> cards, IReadOnlyList<int> laiziRanks)
        {
            var all = ClassifyAllWithLaizi(cards, laiziRanks);
            return all.Count > 0 ? all[0] : new CardEvaluation(HandType.HandInvalid);
        }

        public static CardEvaluation ClassifyForBeatWithLaizi(IReadOnlyList<uint> cards, CardEvaluation prev, IReadOnlyList<int> laiziRanks)
        {
            var all = ClassifyAllWithLaizi(cards, laiziRanks);
            if (all.Count == 0) return new CardEvaluation(HandType.HandInvalid);
            if (prev.Type == HandType.HandInvalid || prev.Type == HandType.HandPass) return all[0];
            for (int i = 0; i < all.Count; i++)
                if (CanBeatWithLaizi(prev, all[i])) return all[i];
            return new CardEvaluation(HandType.HandInvalid);
        }

        public static List<CardEvaluation> ClassifyAllWithLaizi(IReadOnlyList<uint> cards, IReadOnlyList<int> laiziRanks)
        {
            var results = new List<CardEvaluation>();
            int n = cards == null ? 0 : cards.Count;
            if (n == 0) return results;

            int[] natCounts = new int[15];
            var seen = new HashSet<uint>();
            int natTotal = 0;
            int wildCount = 0;
            int maxWildRank = -1;
            bool hasJoker = false;

            for (int i = 0; i < n; i++)
            {
                uint c = cards[i];
                if (c >= DeckSize || !seen.Add(c)) return results;
                if (IsLaiziCard(c, laiziRanks))
                {
                    wildCount++;
                    int r = Rank(c);
                    if (r > maxWildRank) maxWildRank = r;
                }
                else
                {
                    int r = Rank(c);
                    natCounts[r]++;
                    natTotal++;
                    if (r >= 13) hasJoker = true;
                }
            }

            if (wildCount == 0)
            {
                var nat = Classify(cards);
                if (nat.Type != HandType.HandInvalid) results.Add(nat);
                return results;
            }

            void AddUnique(CardEvaluation ev)
            {
                for (int i = 0; i < results.Count; i++)
                    if (results[i].Type == ev.Type && results[i].MainRank == ev.MainRank && results[i].SeqLen == ev.SeqLen && results[i].Count == ev.Count)
                        return;
                results.Add(ev);
            }

            if (n == 1)
            {
                AddUnique(new CardEvaluation(HandType.HandSingle, maxWildRank, 1, 1));
                return results;
            }

            int distinctNat = 0;
            int singleNatRank = -1;
            for (int r = 0; r < 15; r++)
            {
                if (natCounts[r] > 0) { distinctNat++; singleNatRank = r; }
            }

            if (n == 4 && !hasJoker)
            {
                if (wildCount == 4)
                    AddUnique(new CardEvaluation(HandType.HandPureLaiziBomb, maxWildRank, 1, 4));
                else if (distinctNat == 1)
                    AddUnique(new CardEvaluation(HandType.HandSoftBomb, singleNatRank, 1, 4));
            }

            if (n == 2 && !hasJoker)
            {
                if (natTotal == 0) AddUnique(new CardEvaluation(HandType.HandPair, maxWildRank, 1, 2));
                else if (distinctNat == 1) AddUnique(new CardEvaluation(HandType.HandPair, singleNatRank, 1, 2));
            }

            if (n == 3 && !hasJoker)
            {
                if (natTotal == 0) AddUnique(new CardEvaluation(HandType.HandTriple, maxWildRank, 1, 3));
                else if (distinctNat == 1) AddUnique(new CardEvaluation(HandType.HandTriple, singleNatRank, 1, 3));
            }

            if (n == 4)
            {
                for (int r = 12; r >= 0; r--)
                {
                    int need = 3 - natCounts[r];
                    if (need >= 0 && need <= wildCount && (natTotal - natCounts[r]) + (wildCount - need) == 1)
                        AddUnique(new CardEvaluation(HandType.HandTripleSingle, r, 1, 4));
                }
            }

            if (n == 5 && !hasJoker)
            {
                for (int r = 12; r >= 0; r--)
                {
                    int need = 3 - natCounts[r];
                    if (need >= 0 && need <= wildCount && CanFormPairsExcluding(natCounts, r, 1, wildCount - need))
                        AddUnique(new CardEvaluation(HandType.HandTriplePair, r, 1, 5));
                }
            }

            if (n >= 5 && n <= 12 && !hasJoker && natCounts[12] == 0)
            {
                for (int start = 12 - n; start >= 0; start--)
                    if (CanFillWindow(natCounts, start, n, 1, wildCount))
                        AddUnique(new CardEvaluation(HandType.HandStraight, start, n, n));
            }

            if (n >= 6 && n % 2 == 0 && !hasJoker && natCounts[12] == 0)
            {
                int seqLen = n / 2;
                if (seqLen <= 12)
                    for (int start = 12 - seqLen; start >= 0; start--)
                        if (CanFillWindow(natCounts, start, seqLen, 2, wildCount))
                            AddUnique(new CardEvaluation(HandType.HandDoubleStraight, start, seqLen, n));
            }

            if (n == 6)
            {
                for (int r = 12; r >= 0; r--)
                {
                    int need = 4 - natCounts[r];
                    if (need >= 0 && need <= wildCount)
                        AddUnique(new CardEvaluation(HandType.HandFourTwoSingles, r, 1, 6));
                }
            }

            if (n == 8 && !hasJoker)
            {
                for (int r = 12; r >= 0; r--)
                {
                    int need = 4 - natCounts[r];
                    if (need >= 0 && need <= wildCount && CanFormPairsExcluding(natCounts, r, 2, wildCount - need))
                        AddUnique(new CardEvaluation(HandType.HandFourTwoPairs, r, 1, 8));
                }
            }

            if (n >= 6)
            {
                if (n % 3 == 0 && !hasJoker && natCounts[12] == 0)
                {
                    int k = n / 3;
                    if (k >= 2 && k <= 12)
                        for (int start = 12 - k; start >= 0; start--)
                            if (CanFillWindow(natCounts, start, k, 3, wildCount))
                                AddUnique(new CardEvaluation(HandType.HandAirplane, start, k, n));
                }
                if (n % 4 == 0)
                {
                    int k = n / 4;
                    if (k >= 2 && k <= 12)
                        for (int start = 12 - k; start >= 0; start--)
                        {
                            int need = 0;
                            for (int r = start; r < start + k; r++)
                                if (natCounts[r] < 3) need += 3 - natCounts[r];
                            if (need <= wildCount)
                                AddUnique(new CardEvaluation(HandType.HandAirplaneSingles, start, k, n));
                        }
                }
                if (n % 5 == 0 && !hasJoker)
                {
                    int k = n / 5;
                    if (k >= 2 && k <= 12)
                        for (int start = 12 - k; start >= 0; start--)
                        {
                            int[] rem = (int[])natCounts.Clone();
                            int need = 0;
                            for (int r = start; r < start + k; r++)
                            {
                                if (rem[r] >= 3) rem[r] -= 3;
                                else { need += 3 - rem[r]; rem[r] = 0; }
                            }
                            if (need <= wildCount && CanPartitionIntoPairs(rem, k, wildCount - need))
                                AddUnique(new CardEvaluation(HandType.HandAirplanePairs, start, k, n));
                        }
                }
            }

            results.Sort((a, b) =>
            {
                int ta = BombPowerTier(a.Type), tb = BombPowerTier(b.Type);
                if (ta != tb) return tb.CompareTo(ta);
                if (a.MainRank != b.MainRank) return b.MainRank.CompareTo(a.MainRank);
                return ((int)b.Type).CompareTo((int)a.Type);
            });
            return results;
        }

        private static bool CanFillWindow(int[] natCounts, int start, int length, int targetPerRank, int wildCount)
        {
            int need = 0;
            for (int r = 0; r < 15; r++)
            {
                bool inWin = r >= start && r < start + length;
                if (!inWin) { if (natCounts[r] > 0) return false; }
                else
                {
                    if (natCounts[r] > targetPerRank) return false;
                    need += targetPerRank - natCounts[r];
                }
            }
            return need <= wildCount;
        }

        private static bool CanFormPairsExcluding(int[] natCounts, int excludeRank, int pairsNeeded, int remWild)
        {
            int[] rem = (int[])natCounts.Clone();
            rem[excludeRank] = 0;
            return CanPartitionIntoPairs(rem, pairsNeeded, remWild);
        }

        private static bool CanPartitionIntoPairs(int[] rem, int pairsNeeded, int remWild)
        {
            if (rem[13] > 0 || rem[14] > 0) return false;
            int needWild = 0, pairs = 0;
            for (int r = 0; r < 13; r++)
            {
                int c = rem[r];
                if (c == 0) continue;
                if (c % 2 == 1) { needWild++; pairs += (c + 1) / 2; }
                else pairs += c / 2;
            }
            if (needWild > remWild) return false;
            int left = remWild - needWild;
            if (left % 2 != 0) return false;
            return pairs + left / 2 == pairsNeeded;
        }

        public static List<List<uint>> FindHintsWithLaizi(IReadOnlyList<uint> hand, CardEvaluation prev, IReadOnlyList<int> laiziRanks)
        {
            if (laiziRanks == null || laiziRanks.Count == 0) return FindHints(hand, prev);
            var naturals = new List<uint>();
            var wilds = new List<uint>();
            for (int i = 0; i < hand.Count; i++)
            {
                if (IsLaiziCard(hand[i], laiziRanks)) wilds.Add(hand[i]);
                else naturals.Add(hand[i]);
            }
            if (wilds.Count == 0) return FindHints(hand, prev);

            var hints = new List<List<uint>>();
            var seen = new HashSet<string>();
            void AddHint(List<uint> cand)
            {
                if (cand == null || cand.Count == 0) return;
                if (ClassifyForBeatWithLaizi(cand, prev, laiziRanks).Type == HandType.HandInvalid) return;
                var cp = new List<uint>(cand);
                SortCardsDesc(cp);
                string key = string.Join(",", cp);
                if (seen.Add(key)) hints.Add(cp);
            }

            foreach (var h in FindHints(naturals, prev)) AddHint(h);

            var byRank = new List<uint>[15];
            for (int r = 0; r < 15; r++) byRank[r] = new List<uint>(4);
            for (int i = 0; i < naturals.Count; i++) byRank[Rank(naturals[i])].Add(naturals[i]);

            if (prev.Type == HandType.HandInvalid || prev.Type == HandType.HandSingle)
            {
                for (int i = wilds.Count - 1; i >= 0; i--)
                    AddHint(new List<uint> { wilds[i] });
            }

            if (prev.Type == HandType.HandInvalid || prev.Type == HandType.HandPair)
            {
                for (int r = 0; r < 13; r++)
                    if (byRank[r].Count >= 1) AddHint(new List<uint> { byRank[r][0], wilds[0] });
                if (wilds.Count >= 2) AddHint(new List<uint> { wilds[0], wilds[1] });
            }

            if (prev.Type == HandType.HandInvalid || prev.Type == HandType.HandTriple)
            {
                for (int r = 0; r < 13; r++)
                {
                    if (byRank[r].Count == 2) AddHint(new List<uint> { byRank[r][0], byRank[r][1], wilds[0] });
                    else if (byRank[r].Count == 1 && wilds.Count >= 2) AddHint(new List<uint> { byRank[r][0], wilds[0], wilds[1] });
                }
            }

            if (prev.Type == HandType.HandStraight && prev.SeqLen >= 5)
            {
                for (int start = prev.MainRank + 1; start <= 12 - prev.SeqLen; start++)
                {
                    var cand = new List<uint>(prev.SeqLen);
                    int wIdx = 0;
                    bool ok = true;
                    for (int r = start; r < start + prev.SeqLen; r++)
                    {
                        if (byRank[r].Count > 0) cand.Add(byRank[r][0]);
                        else if (wIdx < wilds.Count) cand.Add(wilds[wIdx++]);
                        else { ok = false; break; }
                    }
                    if (ok) AddHint(cand);
                }
            }

            for (int r = 0; r < 13; r++)
            {
                int cnt = byRank[r].Count;
                if (cnt >= 1 && cnt <= 3 && cnt + wilds.Count >= 4)
                {
                    var cand = new List<uint>(4);
                    for (int k = 0; k < cnt; k++) cand.Add(byRank[r][k]);
                    for (int k = 0; k < 4 - cnt; k++) cand.Add(wilds[k]);
                    AddHint(cand);
                }
            }
            if (wilds.Count >= 4) AddHint(new List<uint> { wilds[0], wilds[1], wilds[2], wilds[3] });
            if (byRank[13].Count == 1 && byRank[14].Count == 1) AddHint(new List<uint> { SmallJoker, BigJoker });
            return hints;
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
            bool hasRocket = (cnt[13] == 1 && cnt[14] == 1) || (cnt[13] == 2 && cnt[14] == 2);

            int GroupPriority(uint c)
            {
                int r = Rank(c);
                if (hasRocket && (r == 13 || r == 14)) return 10;
                if (cnt[r] >= 4) return 4 + (cnt[r] - 4); // 4-bomb..8-bomb sorted biggest first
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
                case HandType.HandAirplaneSingles:
                {
                    int k = prev.SeqLen;
                    for (int start = prev.MainRank + 1; start + k - 1 <= 11; start++)
                    {
                        var cand = new List<uint>(k * 4);
                        bool ok = true;
                        for (int r = start; r < start + k; r++)
                        {
                            if (byRank[r].Count < 3) { ok = false; break; }
                            cand.Add(byRank[r][0]);
                            cand.Add(byRank[r][1]);
                            cand.Add(byRank[r][2]);
                        }
                        if (!ok) continue;
                        var ks = PickHintSingles(byRank, start, start + k - 1, k, 13);
                        if (ks != null) { cand.AddRange(ks); hints.Add(cand); }
                    }
                    break;
                }
                case HandType.HandAirplanePairs:
                {
                    int k = prev.SeqLen;
                    for (int start = prev.MainRank + 1; start + k - 1 <= 11; start++)
                    {
                        var cand = new List<uint>(k * 5);
                        bool ok = true;
                        for (int r = start; r < start + k; r++)
                        {
                            if (byRank[r].Count < 3) { ok = false; break; }
                            cand.Add(byRank[r][0]);
                            cand.Add(byRank[r][1]);
                            cand.Add(byRank[r][2]);
                        }
                        if (!ok) continue;
                        var kp = PickHintPairs(byRank, start, start + k - 1, k, 13);
                        if (kp != null) { cand.AddRange(kp); hints.Add(cand); }
                    }
                    break;
                }
                case HandType.HandFourTwoSingles:
                    for (int r = prev.MainRank + 1; r < 13; r++)
                    {
                        if (byRank[r].Count < 4) continue;
                        var ks = PickHintSingles(byRank, r, r, 2, 13);
                        if (ks != null) hints.Add(new List<uint> { byRank[r][0], byRank[r][1], byRank[r][2], byRank[r][3], ks[0], ks[1] });
                    }
                    break;
                case HandType.HandFourTwoPairs:
                    for (int r = prev.MainRank + 1; r < 13; r++)
                    {
                        if (byRank[r].Count < 4) continue;
                        var kp = PickHintPairs(byRank, r, r, 2, 13);
                        if (kp != null) hints.Add(new List<uint> { byRank[r][0], byRank[r][1], byRank[r][2], byRank[r][3], kp[0], kp[1], kp[2], kp[3] });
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

        public static int TwoDeckBombTier(HandType type)
        {
            switch (type)
            {
                case HandType.HandBomb: return 1;
                case HandType.HandBomb5: return 2;
                case HandType.HandBomb6: return 3;
                case HandType.HandBomb7: return 4;
                case HandType.HandBomb8: return 5;
                case HandType.HandHeavenRocket: return 6;
                default: return 0;
            }
        }

        public static CardEvaluation ClassifyTwoDeck(IReadOnlyList<uint> cards)
        {
            int n = cards == null ? 0 : cards.Count;
            if (n == 0) return new CardEvaluation(HandType.HandInvalid);
            int[] counts = new int[15];
            var seen = new HashSet<uint>();
            for (int i = 0; i < n; i++)
            {
                uint c = cards[i];
                if (c >= TwoDeckSize || !seen.Add(c)) return new CardEvaluation(HandType.HandInvalid);
                counts[Rank(c)]++;
            }

            if (n == 4 && counts[13] == 2 && counts[14] == 2)
                return new CardEvaluation(HandType.HandHeavenRocket, 14, 1, 4);

            int distinct = 0, onlyRank = -1;
            for (int r = 0; r < 15; r++)
            {
                if (counts[r] > 0) { distinct++; onlyRank = r; }
            }
            if (distinct == 1)
            {
                switch (n)
                {
                    case 1: return new CardEvaluation(HandType.HandSingle, onlyRank, 1, 1);
                    case 2: return new CardEvaluation(HandType.HandPair, onlyRank, 1, 2);
                    case 3: if (onlyRank < 13) return new CardEvaluation(HandType.HandTriple, onlyRank, 1, 3); break;
                    case 4: if (onlyRank < 13) return new CardEvaluation(HandType.HandBomb, onlyRank, 1, 4); break;
                    case 5: if (onlyRank < 13) return new CardEvaluation(HandType.HandBomb5, onlyRank, 1, 5); break;
                    case 6: if (onlyRank < 13) return new CardEvaluation(HandType.HandBomb6, onlyRank, 1, 6); break;
                    case 7: if (onlyRank < 13) return new CardEvaluation(HandType.HandBomb7, onlyRank, 1, 7); break;
                    case 8: if (onlyRank < 13) return new CardEvaluation(HandType.HandBomb8, onlyRank, 1, 8); break;
                }
                return new CardEvaluation(HandType.HandInvalid);
            }

            if (n == 4)
            {
                for (int r = 12; r >= 0; r--)
                    if (counts[r] == 3) return new CardEvaluation(HandType.HandTripleSingle, r, 1, 4);
            }
            if (n == 5)
            {
                int tr = -1, pr = -1;
                for (int r = 0; r < 15; r++)
                {
                    if (counts[r] == 3 && r < 13) tr = r;
                    else if (counts[r] == 2) pr = r;
                }
                if (tr >= 0 && pr >= 0) return new CardEvaluation(HandType.HandTriplePair, tr, 1, 5);
            }

            if (n >= 5 && n <= 12 && counts[12] == 0 && counts[13] == 0 && counts[14] == 0)
            {
                var seq = new List<int>(n);
                bool allOne = true;
                for (int r = 0; r <= 11; r++)
                {
                    if (counts[r] == 1) seq.Add(r);
                    else if (counts[r] > 1) { allOne = false; break; }
                }
                if (allOne && seq.Count == n && IsConsecutive(seq))
                    return new CardEvaluation(HandType.HandStraight, seq[0], n, n);
            }

            if (n >= 6 && n % 2 == 0 && counts[12] == 0 && counts[13] == 0 && counts[14] == 0)
            {
                var seq = new List<int>(n / 2);
                bool allTwo = true;
                for (int r = 0; r <= 11; r++)
                {
                    if (counts[r] == 2) seq.Add(r);
                    else if (counts[r] != 0) { allTwo = false; break; }
                }
                if (allTwo && seq.Count == n / 2 && IsConsecutive(seq))
                    return new CardEvaluation(HandType.HandDoubleStraight, seq[0], seq.Count, n);
            }

            if (n >= 6 && n % 3 == 0 && counts[12] == 0 && counts[13] == 0 && counts[14] == 0)
            {
                var seq = new List<int>(n / 3);
                bool allThree = true;
                for (int r = 0; r <= 11; r++)
                {
                    if (counts[r] == 3) seq.Add(r);
                    else if (counts[r] != 0) { allThree = false; break; }
                }
                if (allThree && seq.Count == n / 3 && IsConsecutive(seq))
                    return new CardEvaluation(HandType.HandAirplane, seq[0], seq.Count, n);
            }

            if (n >= 8 && n % 4 == 0 && TryFindHighestTripleRun(counts, n / 4, out int airSingleStart))
                return new CardEvaluation(HandType.HandAirplaneSingles, airSingleStart, n / 4, n);

            if (n >= 10 && n % 5 == 0 && TryFindHighestTripleRunWithPairsTwoDeck(counts, n / 5, out int airPairStart))
                return new CardEvaluation(HandType.HandAirplanePairs, airPairStart, n / 5, n);

            if (n == 6)
            {
                for (int r = 12; r >= 0; r--)
                    if (counts[r] == 4) return new CardEvaluation(HandType.HandFourTwoSingles, r, 1, 6);
            }
            if (n == 8)
            {
                for (int r = 12; r >= 0; r--)
                {
                    if (counts[r] < 4) continue;
                    int remPairs = 0;
                    bool ok = true;
                    for (int kr = 0; kr < 15; kr++)
                    {
                        int rem = counts[kr] - (kr == r ? 4 : 0);
                        if (rem == 0) continue;
                        if (rem % 2 != 0) { ok = false; break; }
                        remPairs += rem / 2;
                    }
                    if (ok && remPairs == 2) return new CardEvaluation(HandType.HandFourTwoPairs, r, 1, 8);
                }
            }

            return new CardEvaluation(HandType.HandInvalid);
        }

        private static bool TryFindHighestTripleRunWithPairsTwoDeck(int[] counts, int k, out int startRank)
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
                    if (rem % 2 != 0) { valid = false; break; }
                    remPairs += rem / 2;
                }
                if (valid && remPairs == k) { startRank = start; return true; }
            }
            startRank = 0;
            return false;
        }

        public static bool CanBeatTwoDeck(CardEvaluation prev, CardEvaluation next)
        {
            if (next.Type == HandType.HandInvalid || next.Type == HandType.HandPass) return false;
            if (prev.Type == HandType.HandInvalid || prev.Type == HandType.HandPass) return true;
            int pTier = TwoDeckBombTier(prev.Type);
            int nTier = TwoDeckBombTier(next.Type);
            if (nTier > 0 || pTier > 0)
            {
                if (nTier != pTier) return nTier > pTier;
                return next.MainRank > prev.MainRank;
            }
            return next.Type == prev.Type && next.Count == prev.Count && next.SeqLen == prev.SeqLen && next.MainRank > prev.MainRank;
        }

        public static List<List<uint>> FindHintsTwoDeck(IReadOnlyList<uint> hand, CardEvaluation prev)
        {
            var hints = new List<List<uint>>();
            if (hand == null || hand.Count == 0) return hints;
            var sorted = new List<uint>(hand);
            sorted.Sort((a, b) =>
            {
                int ra = Rank(a), rb = Rank(b);
                return ra != rb ? ra.CompareTo(rb) : a.CompareTo(b);
            });
            var byRank = new List<uint>[15];
            for (int r = 0; r < 15; r++) byRank[r] = new List<uint>(8);
            for (int i = 0; i < sorted.Count; i++) byRank[Rank(sorted[i])].Add(sorted[i]);

            if (prev.Type == HandType.HandInvalid || prev.Type == HandType.HandPass)
            {
                if (ClassifyTwoDeck(sorted).Type != HandType.HandInvalid)
                    hints.Add(new List<uint>(sorted));
                for (int r = 0; r < 13; r++)
                {
                    if (byRank[r].Count == 3)
                    {
                        for (int pr = 0; pr < 15; pr++)
                        {
                            if (pr != r && byRank[pr].Count == 2)
                            {
                                hints.Add(new List<uint> { byRank[r][0], byRank[r][1], byRank[r][2], byRank[pr][0], byRank[pr][1] });
                                break;
                            }
                        }
                        hints.Add(new List<uint> { byRank[r][0], byRank[r][1], byRank[r][2] });
                        break;
                    }
                }
                for (int r = 0; r < 15; r++)
                    if (byRank[r].Count == 2) { hints.Add(new List<uint> { byRank[r][0], byRank[r][1] }); break; }
                hints.Add(new List<uint> { sorted[0] });
                return hints;
            }

            if (prev.Type == HandType.HandHeavenRocket) return hints;

            int pBomb = TwoDeckBombTier(prev.Type);
            if (pBomb == 0)
            {
                switch (prev.Type)
                {
                    case HandType.HandSingle:
                        for (int r = prev.MainRank + 1; r < 15; r++)
                            if (byRank[r].Count >= 1) hints.Add(new List<uint> { byRank[r][0] });
                        break;
                    case HandType.HandPair:
                        for (int r = prev.MainRank + 1; r < 15; r++)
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
                                if (kr != r && byRank[kr].Count >= 1) { hints.Add(new List<uint> { byRank[r][0], byRank[r][1], byRank[r][2], byRank[kr][0] }); break; }
                        }
                        break;
                    case HandType.HandTriplePair:
                        for (int r = prev.MainRank + 1; r < 13; r++)
                        {
                            if (byRank[r].Count < 3) continue;
                            for (int kr = 0; kr < 15; kr++)
                                if (kr != r && byRank[kr].Count >= 2) { hints.Add(new List<uint> { byRank[r][0], byRank[r][1], byRank[r][2], byRank[kr][0], byRank[kr][1] }); break; }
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
                    case HandType.HandAirplaneSingles:
                    {
                        int k = prev.SeqLen;
                        for (int start = prev.MainRank + 1; start + k - 1 <= 11; start++)
                        {
                            var cand = new List<uint>(k * 4);
                            bool ok = true;
                            for (int r = start; r < start + k; r++)
                            {
                                if (byRank[r].Count < 3) { ok = false; break; }
                                cand.Add(byRank[r][0]);
                                cand.Add(byRank[r][1]);
                                cand.Add(byRank[r][2]);
                            }
                            if (!ok) continue;
                            var ks = PickHintSingles(byRank, start, start + k - 1, k, 15);
                            if (ks != null) { cand.AddRange(ks); hints.Add(cand); }
                        }
                        break;
                    }
                    case HandType.HandAirplanePairs:
                    {
                        int k = prev.SeqLen;
                        for (int start = prev.MainRank + 1; start + k - 1 <= 11; start++)
                        {
                            var cand = new List<uint>(k * 5);
                            bool ok = true;
                            for (int r = start; r < start + k; r++)
                            {
                                if (byRank[r].Count < 3) { ok = false; break; }
                                cand.Add(byRank[r][0]);
                                cand.Add(byRank[r][1]);
                                cand.Add(byRank[r][2]);
                            }
                            if (!ok) continue;
                            var kp = PickHintPairs(byRank, start, start + k - 1, k, 15);
                            if (kp != null) { cand.AddRange(kp); hints.Add(cand); }
                        }
                        break;
                    }
                    case HandType.HandFourTwoSingles:
                        for (int r = prev.MainRank + 1; r < 13; r++)
                        {
                            if (byRank[r].Count < 4) continue;
                            var ks = PickHintSingles(byRank, r, r, 2, 15);
                            if (ks != null) hints.Add(new List<uint> { byRank[r][0], byRank[r][1], byRank[r][2], byRank[r][3], ks[0], ks[1] });
                        }
                        break;
                    case HandType.HandFourTwoPairs:
                        for (int r = prev.MainRank + 1; r < 13; r++)
                        {
                            if (byRank[r].Count < 4) continue;
                            var kp = PickHintPairs(byRank, r, r, 2, 15);
                            if (kp != null) hints.Add(new List<uint> { byRank[r][0], byRank[r][1], byRank[r][2], byRank[r][3], kp[0], kp[1], kp[2], kp[3] });
                        }
                        break;
                }
            }

            for (int bombLen = 4; bombLen <= 8; bombLen++)
            {
                int tier = bombLen - 3;
                if (tier < pBomb) continue;
                int minRank = tier == pBomb ? prev.MainRank + 1 : 0;
                for (int r = minRank; r < 13; r++)
                {
                    if (byRank[r].Count >= bombLen)
                    {
                        var b = new List<uint>(bombLen);
                        for (int k = 0; k < bombLen; k++) b.Add(byRank[r][k]);
                        hints.Add(b);
                    }
                }
            }

            if (byRank[13].Count == 2 && byRank[14].Count == 2)
                hints.Add(new List<uint> { byRank[13][0], byRank[13][1], byRank[14][0], byRank[14][1] });

            return hints;
        }

        /// <summary>
        /// Computes remaining outside cards per rank (index 0 = BigJoker, ..., 14 = 3) for the live card counter (记牌器).
        /// When exclude34 is true (2-player 46-card deck), ranks 3 & 4 show 0.
        /// When twoDecks is true (4-player 108-card deck), starts from 8 per rank and 2 per Joker!
        /// </summary>
        public static int[] ComputeRemainingCounter(IReadOnlyList<uint> myHand, IReadOnlyList<uint> playedHistory, bool exclude34 = false, bool twoDecks = false)
        {
            int[] remByRank = new int[15];
            int perRank = twoDecks ? 8 : 4;
            int maxCardId = twoDecks ? TwoDeckSize : DeckSize;
            for (int r = exclude34 ? 2 : 0; r < 13; r++) remByRank[r] = perRank;
            remByRank[13] = twoDecks ? 2 : 1;
            remByRank[14] = twoDecks ? 2 : 1;

            var seen = new HashSet<uint>();
            if (myHand != null)
            {
                for (int i = 0; i < myHand.Count; i++)
                    if (myHand[i] < maxCardId && seen.Add(myHand[i])) remByRank[Rank(myHand[i])]--;
            }
            if (playedHistory != null)
            {
                for (int i = 0; i < playedHistory.Count; i++)
                    if (playedHistory[i] < maxCardId && seen.Add(playedHistory[i])) remByRank[Rank(playedHistory[i])]--;
            }

            int[] displayOrder = new int[15];
            for (int i = 0; i < 15; i++)
            {
                int r = 14 - i;
                displayOrder[i] = Math.Max(0, remByRank[r]);
            }
            return displayOrder;
        }

        /// <summary>
        /// Tencent Huanle Doudizhu smart drag-select helper ("智能拖选成顺 / 成连对"):
        /// When the player swipes across 5+ cards and the raw selection isn't already a valid play,
        /// extracts the best legal Straight (>=5 consecutive ranks 3..A) or Double-Straight (>=3 consecutive pairs 3..A)
        /// contained inside the swiped cards (prioritizing subsets that beat prev!).
        /// </summary>
        public static bool TryExtractSmartRun(IReadOnlyList<uint> swipedCards, CardEvaluation prev, bool isTwoDeck, IReadOnlyList<int> laiziRanks, out List<uint> bestRun, out string runLabel)
        {
            bestRun = null;
            runLabel = string.Empty;
            if (swipedCards == null || swipedCards.Count < 5) return false;

            // If the raw swiped cards ALREADY form a valid (and beating, if following) play, keep them as-is!
            var rawEval = isTwoDeck
                ? ClassifyTwoDeck(swipedCards)
                : ClassifyForBeatWithLaizi(swipedCards, prev, laiziRanks);
            bool rawValid = rawEval.Type != HandType.HandInvalid &&
                (prev.Type == HandType.HandInvalid || prev.Type == HandType.HandPass ||
                 (isTwoDeck ? CanBeatTwoDeck(prev, rawEval) : CanBeatWithLaizi(prev, rawEval)));
            if (rawValid) return false;

            var byRank = new List<uint>[15];
            for (int r = 0; r < 15; r++) byRank[r] = new List<uint>(4);
            for (int i = 0; i < swipedCards.Count; i++)
            {
                int r = Rank(swipedCards[i]);
                if (r >= 0 && r <= 11) byRank[r].Add(swipedCards[i]); // 3..A only for runs
            }

            // 1. If following a DoubleStraight, try matching DoubleStraight first; else check DoubleStraight >= 3 pairs
            List<uint> bestDouble = null;
            int curStart = -1;
            for (int r = 0; r <= 12; r++)
            {
                if (r <= 11 && byRank[r].Count >= 2)
                {
                    if (curStart < 0) curStart = r;
                }
                else
                {
                    if (curStart >= 0)
                    {
                        int len = r - curStart;
                        if (len >= 3)
                        {
                            if (prev.Type == HandType.HandDoubleStraight && len >= prev.SeqLen)
                            {
                                for (int s = curStart; s + prev.SeqLen <= r; s++)
                                {
                                    if (s > prev.MainRank)
                                    {
                                        var cand = new List<uint>(prev.SeqLen * 2);
                                        for (int k = s; k < s + prev.SeqLen; k++) { cand.Add(byRank[k][0]); cand.Add(byRank[k][1]); }
                                        bestRun = cand;
                                        runLabel = $"智能连对：{RankLabel(s)}-{RankLabel(s + prev.SeqLen - 1)}";
                                        return true;
                                    }
                                }
                            }
                            if (bestDouble == null || len * 2 > bestDouble.Count)
                            {
                                bestDouble = new List<uint>(len * 2);
                                for (int k = curStart; k < r; k++) { bestDouble.Add(byRank[k][0]); bestDouble.Add(byRank[k][1]); }
                            }
                        }
                        curStart = -1;
                    }
                }
            }

            // 2. Check Straight >= 5 consecutive single ranks (3..A)
            List<uint> bestStraight = null;
            curStart = -1;
            for (int r = 0; r <= 12; r++)
            {
                if (r <= 11 && byRank[r].Count >= 1)
                {
                    if (curStart < 0) curStart = r;
                }
                else
                {
                    if (curStart >= 0)
                    {
                        int len = r - curStart;
                        if (len >= 5)
                        {
                            if (prev.Type == HandType.HandStraight && len >= prev.SeqLen)
                            {
                                for (int s = curStart; s + prev.SeqLen <= r; s++)
                                {
                                    if (s > prev.MainRank)
                                    {
                                        var cand = new List<uint>(prev.SeqLen);
                                        for (int k = s; k < s + prev.SeqLen; k++) cand.Add(byRank[k][0]);
                                        bestRun = cand;
                                        runLabel = $"智能成顺：{RankLabel(s)}-{RankLabel(s + prev.SeqLen - 1)}";
                                        return true;
                                    }
                                }
                            }
                            if (bestStraight == null || len > bestStraight.Count)
                            {
                                bestStraight = new List<uint>(len);
                                for (int k = curStart; k < r; k++) bestStraight.Add(byRank[k][0]);
                            }
                        }
                        curStart = -1;
                    }
                }
            }

            // Free lead (or non-run prev): pick the longest extracted run (prefer DoubleStraight if >= 6 cards & longer)
            if (prev.Type == HandType.HandInvalid || prev.Type == HandType.HandPass)
            {
                if (bestDouble != null && (bestStraight == null || bestDouble.Count >= bestStraight.Count))
                {
                    bestRun = bestDouble;
                    runLabel = $"智能连对：{RankLabel(Rank(bestDouble[0]))}-{RankLabel(Rank(bestDouble[bestDouble.Count - 1]))}";
                    return true;
                }
                if (bestStraight != null)
                {
                    bestRun = bestStraight;
                    runLabel = $"智能成顺：{RankLabel(Rank(bestStraight[0]))}-{RankLabel(Rank(bestStraight[bestStraight.Count - 1]))}";
                    return true;
                }
            }
            return false;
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

        private static List<uint> PickHintSingles(List<uint>[] byRank, int exLo, int exHi, int k, int maxJokerLimit)
        {
            var outList = new List<uint>(k);
            var used = new int[byRank.Length];
            for (int pass = 0; pass < 2 && outList.Count < k; pass++)
            {
                for (int r = 0; r < byRank.Length && outList.Count < k; r++)
                {
                    if (r >= exLo && r <= exHi) continue;
                    if (byRank[r].Count == 0 || (r >= maxJokerLimit && pass == 0)) continue;
                    if (pass == 0 && byRank[r].Count >= 4) continue;
                    while (used[r] < byRank[r].Count && outList.Count < k)
                    {
                        if (pass == 0 && byRank[r].Count >= 2 && used[r] > 0) break;
                        outList.Add(byRank[r][used[r]++]);
                    }
                }
            }
            return outList.Count == k ? outList : null;
        }

        private static List<uint> PickHintPairs(List<uint>[] byRank, int exLo, int exHi, int k, int maxRankLimit)
        {
            var outList = new List<uint>(k * 2);
            var usedPairs = new int[byRank.Length];
            for (int pass = 0; pass < 2 && outList.Count < k * 2; pass++)
            {
                for (int r = 0; r < maxRankLimit && outList.Count < k * 2; r++)
                {
                    if (r >= exLo && r <= exHi) continue;
                    if (byRank[r].Count < 2) continue;
                    if (pass == 0 && byRank[r].Count >= 4) continue;
                    while (usedPairs[r] * 2 + 1 < byRank[r].Count && outList.Count < k * 2)
                    {
                        if (pass == 0 && usedPairs[r] > 0) break;
                        int idx = usedPairs[r] * 2;
                        outList.Add(byRank[r][idx]);
                        outList.Add(byRank[r][idx + 1]);
                        usedPairs[r]++;
                    }
                }
            }
            return outList.Count == k * 2 ? outList : null;
        }
    }
}
