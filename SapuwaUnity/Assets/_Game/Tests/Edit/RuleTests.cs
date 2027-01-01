using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Sapuwa.Tests
{
    /// <summary>The rules of Ludo, without a picture.</summary>
    public class RuleTests
    {
        static void Put(LudoRules g, int a, int b, int c, int d, int turn = 0) { g.pieces[0][0] = a; g.pieces[0][1] = b; g.pieces[1][0] = c; g.pieces[1][1] = d; g.turn = turn; g.rolled = 0; g.sixes = 0; }

        [Test] public void OnlyASixOpens()
        {
            var g = new LudoRules(2, false, 1);
            Assert.IsEmpty(g.Roll(5).moves);
            Assert.AreEqual(1, g.turn);
            CollectionAssert.AreEqual(new[] { 0, 1 }, g.Roll(6).moves);
            Assert.IsTrue(g.Move(0).again);
            Assert.AreEqual(0, g.pieces[1][0]);
            Assert.AreEqual(1, g.turn);
        }

        [Test] public void ThreeSixesLoseTheTurn()
        {
            var g = new LudoRules(2, false, 1);
            g.Roll(6); g.Move(0); g.Roll(6); g.Move(0);
            Assert.IsTrue(g.Roll(6).lost);
            Assert.AreEqual(1, g.turn);
            Assert.AreEqual(6, g.pieces[0][0]);
        }

        [Test] public void ACaptureSendsBackAndRollsAgain()
        {
            var g = new LudoRules(2, true, 1);
            Put(g, 20, -1, 43, -1, 1);                   // tracks 20 and 17
            g.Roll(3);
            CollectionAssert.AreEqual(new[] { 0 }, g.Move(0).cut);
            Assert.AreEqual(LudoRules.Yard, g.pieces[0][0]);
            Assert.AreEqual(1, g.turn);
        }

        [Test] public void SafeOnAStar()
        {
            var g = new LudoRules(2, true, 1);
            Put(g, 18, -1, 47, -1);                      // the other stands on 21, a star
            g.Roll(3);
            Assert.IsEmpty(g.Move(0).cut);
            Assert.AreEqual(47, g.pieces[1][0]);
        }

        [Test] public void HomeNeedsTheExactNumberAndTheLastPieceWins()
        {
            var g = new LudoRules(2, true, 1);
            Put(g, 53, 56, 3, -1);
            Assert.IsEmpty(g.Roll(4).moves);
            Put(g, 53, 56, 3, -1);
            g.Roll(3);
            Assert.IsTrue(g.Move(0).home);
            Assert.AreEqual(0, g.winner);
        }

        /// 1500 whole games each: rules hold after every move, dice are honest, a careful player wins more often than not
        [TestCase(2, true, 0.9f, 50, 75)]
        [TestCase(2, true, 0f, 25, 50)]
        [TestCase(2, false, 0.9f, 50, 75)]
        [TestCase(4, true, 0.9f, 50, 80)]
        public void WholeGames(int pieces, bool firstOut, float care, float least, float most)
        {
            const int Games = 1500;
            var faces = new int[7];
            int wins = 0; var rolls = new List<int>();
            for (int k = 0; k < Games; k++)
            {
                var g = new LudoRules(pieces, firstOut, k * 7919 + 13) { turn = k % 2 };
                int n = 0;
                while (g.winner < 0 && n++ < 3000)
                {
                    int me = g.turn;
                    var was = g.pieces.Select(a => a.ToArray()).ToArray();
                    var r = g.Roll();
                    faces[r.value]++;
                    if (r.moves.Count == 0) continue;
                    var m = g.Move(g.Choose(me == 0 ? care : 0.6f));
                    int changed = 0;
                    for (int p = 0; p < 2; p++) for (int i = 0; i < pieces; i++) if (g.pieces[p][i] != was[p][i]) changed++;
                    Assert.AreEqual(1 + m.cut.Count, changed);
                    Assert.LessOrEqual(g.pieces[me][m.piece], LudoRules.Home);
                }
                Assert.GreaterOrEqual(g.winner, 0, "a game without an end");
                if (g.winner == 0) wins++;
                rolls.Add(n);
            }
            float win = wins * 100f / Games, six = faces[6] / (float)faces.Sum();
            rolls.Sort();
            Debug.Log($"{pieces} pieces, care {care}: wins {win:0} %, rolls {rolls[Games / 2]}, sixes {six:0.000}");
            Assert.That(win, Is.InRange(least, most));
            Assert.That(six, Is.InRange(0.160f, 0.174f));
        }
    }
}
