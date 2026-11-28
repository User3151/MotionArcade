using MotionArcade.Games.AirHockey;
using NUnit.Framework;
using UnityEngine;

namespace MotionArcade.Tests
{
    // בחירת המכה של הרובוט (גיא, 2026-11-28: "לא יריב מאתגר"). לפני השינוי, מול שוער מדומה, 21 מכל 55 מכות
    // שלו ב-Hard היו בכלל לכיוון השער, ורק 3 דרשו לזוז מהר כדי לעצור אותן.
    public class HockeyShotsTests
    {
        private static readonly HockeyRink Rink = HockeyRink.Standard;
        private const float Dt = 1f / 90f;
        private static readonly Vector2 Nobody = new Vector2(0f, -5f);

        [Test]
        public void AShotIntoTheOpenSide_Scores_AndOneIntoTheMallet_IsBlocked()
        {
            var point = new Vector2(0f, 0.4f);
            var player = new Vector2(-0.1f, -0.8f);   // עומד מול הצד השמאלי של השער
            var open = HockeyShots.Evaluate(point, HockeyShots.AimPoint(4, Rink), 4f, player, Rink);
            var into = HockeyShots.Evaluate(point, HockeyShots.AimPoint(0, Rink), 4f, player, Rink);
            Assert.That(open.Valid && open.Scores, Is.True, "right side, away from the mallet");
            Assert.That(into.Blocked, Is.True, "left side, into the mallet");
            Assert.That(open.Score, Is.GreaterThan(into.Score));
        }

        [Test]
        public void AShotItCannotGetBehind_IsNotValid()
        {
            // הפאק צמוד לדופן האחורית שלו: אין מקום למחבט מאחוריו בשביל מכה ישר קדימה
            var point = new Vector2(0.3f, Rink.HalfLength - Rink.PuckRadius - 0.005f);
            var o = HockeyShots.Evaluate(point, new Vector2(0.3f, -Rink.HalfLength), 4f, new Vector2(0f, -0.8f), Rink);
            Assert.That(o.Valid, Is.False);
        }

        [Test]
        public void ABankShot_ComesOffTheWallIntoTheGoal()
        {
            // הדופן בולעת חלק מהמהירות, אז לא כל זווית דרך הדופן נכנסת מכל מקום (בשביל זה הרובוט מדמה כל מכה)
            var point = new Vector2(0f, 0.4f);
            for (int wall = 0; wall < 2; wall++)
            {
                int scores = 0;
                for (int k = 0; k < 5; k++)
                    if (HockeyShots.Evaluate(point, HockeyShots.AimPoint(HockeyShots.Direct + wall * 5 + k, Rink), 4f, Nobody, Rink).Scores) scores++;
                Assert.That(scores, Is.GreaterThanOrEqualTo(2), (wall == 0 ? "left" : "right") + " wall");
            }
        }

        // הרובוט תוקף פאק עומד; מחזיר את מהירות הפאק אחרי המכה הראשונה שלו לכיוונך
        private static Vector2 FirstShot(HockeyAI ai, Vector2 puck, Vector2 player)
        {
            ai.Reset();
            var mallet = new Vector2(0f, Rink.HalfLength - ai.Level.DefenseDepth);
            var v = Vector2.zero;
            for (float t = 0f; t < 3f; t += Dt)
            {
                var next = ai.Step(mallet, puck, v, true, Dt, Rink, player);
                var r = HockeyPhysics.Step(ref puck, ref v, Nobody, Nobody, mallet, next, Dt, Rink);
                mallet = next;
                if (r.MalletHit == 1 && v.y < -0.3f && v.magnitude > 1.5f) return v;
            }
            return Vector2.zero;
        }

        [Test]
        public void Hard_ShootsAwayFromWhereYouStand()
        {
            var start = new Vector2(0f, 0.4f);
            foreach (float side in new[] { -1f, 1f })
            {
                var player = new Vector2(side * 0.12f, -0.8f);
                var shot = FirstShot(new HockeyAI(HockeyDifficulty.Hard, seed: 5), start, player);
                Assert.That(shot, Is.Not.EqualTo(Vector2.zero), "it shoots");
                // איפה המכה חוצה את קו ההגנה שלך: בצד השני ממך
                float x = HockeyPhysics.PredictX(start, shot, -0.8f, Rink);
                Assert.That(Mathf.Abs(x - player.x), Is.GreaterThan(0.12f), $"you stand at {player.x:0.00}, the shot crosses at {x:0.00}");
            }
        }

        [Test]
        public void Hard_HitsTheGoalMoreOften_AndHarderToStop_ThanEasy()
        {
            int OnTarget(HockeyDifficulty level, out int hard)
            {
                var rnd = new System.Random(21);
                var ai = new HockeyAI(level, seed: 13);
                int on = 0; hard = 0;
                for (int i = 0; i < 24; i++)
                {
                    var puck = new Vector2((float)(rnd.NextDouble() - 0.5) * 0.7f, 0.15f + (float)rnd.NextDouble() * 0.55f);
                    var player = new Vector2((float)(rnd.NextDouble() - 0.5) * 0.6f, -0.8f);
                    var shot = FirstShot(ai, puck, player);
                    if (shot == Vector2.zero) continue;
                    var o = HockeyShots.Evaluate(puck, puck + shot, shot.magnitude, Nobody, Rink);
                    // נכנסת לשער ריק? (הנקודה של המכה בקירוב: איפה הפאק עמד)
                    if (!o.Scores) continue;
                    on++;
                    // כמה מהר תצטרך לזוז (עם תגובה של רבע שנייה) כדי להגיע אליה בקו ההגנה שלך
                    float need = (Mathf.Abs(o.CrossX - player.x) - 0.09f) / Mathf.Max(0.05f, o.CrossTime - 0.25f);
                    if (o.CrossTime > 0f && need > 1.5f) hard++;
                }
                return on;
            }
            int easy = OnTarget(HockeyDifficulty.Easy, out int easyHard);
            int hardOn = OnTarget(HockeyDifficulty.Hard, out int hardHard);
            Assert.That(hardOn, Is.GreaterThanOrEqualTo(16), $"Hard: {hardOn} of 24 shots on target");
            Assert.That(hardOn, Is.GreaterThan(easy), $"Easy {easy}, Hard {hardOn}");
            Assert.That(hardHard, Is.GreaterThan(easyHard), $"hard to stop: Easy {easyHard}, Hard {hardHard}");
        }
    }
}
