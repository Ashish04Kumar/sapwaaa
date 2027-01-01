using System;
using System.Collections.Generic;

namespace Sapuwa
{
    /// <summary>
    /// The rules of Ludo for two players at opposite corners, without any picture or sound.
    /// A piece is at -1 in its yard, 0 to 50 on the round track counted from its own start, 51 to 55 in its own lane,
    /// and 56 at home. Six brings a piece out and gives another roll; so do a capture and a piece that gets home. Three
    /// sixes in a row lose the turn. Pieces are safe on the starts and stars. Home needs the exact number.
    /// </summary>
    public class LudoRules
    {
        public const int Yard = -1, Last = 50, Home = 56, Around = 52;      // Last: last place on the round track
        const int No = -2;
        static readonly int[] StartAt = { 0, 26 };                          // where each player enters the track
        static readonly HashSet<int> Safe = new() { 0, 8, 13, 21, 26, 34, 39, 47 };

        public struct RollResult { public int player, value; public bool lost; public List<int> moves; }
        public struct MoveResult { public int player, piece; public List<int> path, cut; public bool home, again; }

        public readonly int[][] pieces;           // pieces[player][n]
        public int turn, sixes, rolled;           // rolled: 0 = this player still has to roll
        public int winner = -1;
        public Random dice;                       // the same honest dice for both

        public LudoRules(int perPlayer = 2, bool firstOut = true, int? seed = null)
        {
            dice = seed is int s ? new Random(s) : new Random();
            pieces = new[] { new int[perPlayer], new int[perPlayer] };
            for (int p = 0; p < 2; p++) for (int n = 0; n < perPlayer; n++) pieces[p][n] = firstOut && n == 0 ? 0 : Yard;
        }

        /// the place on the common track, -1 when it is not on it
        public static int Track(int player, int at) => at >= 0 && at <= Last ? (StartAt[player] + at) % Around : -1;

        /// Rolls. "lost" = third six in a row, the turn goes over at once. "moves" = pieces that can move.
        public RollResult Roll(int force = 0)
        {
            if (rolled != 0 || winner >= 0) throw new InvalidOperationException("not time to roll");
            rolled = force > 0 ? force : dice.Next(1, 7);
            sixes = rolled == 6 ? sixes + 1 : 0;
            var r = new RollResult { player = turn, value = rolled, lost = sixes == 3, moves = new List<int>() };
            if (!r.lost) r.moves = Moves();
            if (r.lost || r.moves.Count == 0) Next(rolled == 6 && !r.lost);
            return r;
        }

        public List<int> Moves()
        {
            var can = new List<int>();
            for (int n = 0; n < pieces[turn].Length; n++) if (Goal(turn, n, rolled) != No) can.Add(n);
            return can;
        }

        /// where this piece would go, -2 if it cannot
        public int Goal(int player, int n, int value)
        {
            int at = pieces[player][n];
            if (at == Home) return No;
            if (at == Yard) return value == 6 ? 0 : No;
            return at + value <= Home ? at + value : No;
        }

        /// Moves a piece. "path" = every place it touches, "cut" = numbers of the other player's pieces sent back.
        public MoveResult Move(int n)
        {
            int me = turn, to = Goal(me, n, rolled);
            if (to == No || rolled <= 0) throw new InvalidOperationException("this piece cannot move");
            var r = new MoveResult { player = me, piece = n, path = new List<int>(), cut = new List<int>(), home = to == Home };
            for (int k = Math.Max(pieces[me][n] + 1, 0); k <= to; k++) r.path.Add(k);
            pieces[me][n] = to;
            int here = Track(me, to);
            if (here >= 0 && !Safe.Contains(here))
                for (int k = 0; k < pieces[1 - me].Length; k++)
                    if (Track(1 - me, pieces[1 - me][k]) == here) { pieces[1 - me][k] = Yard; r.cut.Add(k); }
            if (Array.TrueForAll(pieces[me], at => at == Home)) winner = me;
            r.again = winner < 0 && (rolled == 6 || r.home || r.cut.Count > 0);
            if (winner < 0) Next(r.again);
            return r;
        }

        void Next(bool again)
        {
            rolled = 0;
            if (again) return;
            turn = 1 - turn;
            sixes = 0;
        }

        /// Bholu's choice: mostly sensible, now and then just any piece, so that a careful player wins more often than not
        public int Choose(float careful = 0.6f)
        {
            var can = Moves();
            if (dice.NextDouble() > careful) return can[dice.Next(can.Count)];
            int best = can[0];
            float most = float.NegativeInfinity;
            foreach (int n in can)
            {
                float v = ValueOf(n);
                if (v > most) { most = v; best = n; }
            }
            return best;
        }

        /// how good it is to move this piece now
        float ValueOf(int n)
        {
            int from = pieces[turn][n], to = Goal(turn, n, rolled), here = Track(turn, to);
            float v = to * 0.05f;
            if (to == Home) v += 6f;
            else if (here < 0) v += from <= Last ? 3f : 0.5f;
            else if (Safe.Contains(here)) v += 2f;
            else
            {
                foreach (int at in pieces[1 - turn]) if (Track(1 - turn, at) == here) v += 8f;
                v -= Danger(turn, to);
            }
            if (from == Yard) v += 4f;
            else if (from <= Last) v += Safe.Contains(Track(turn, from)) ? -1f : Danger(turn, from);
            return v;
        }

        /// 1.5 for every piece of the other player that stands one to six places behind
        public float Danger(int player, int at)
        {
            float d = 0f;
            foreach (int o in pieces[1 - player])
            {
                int t = Track(1 - player, o);
                if (t < 0 || at > Last) continue;
                int behind = ((Track(player, at) - t) % Around + Around) % Around;
                if (behind is >= 1 and <= 6 && o + behind <= Last) d += 1.5f;
            }
            return d;
        }
    }
}
