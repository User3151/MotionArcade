using UnityEngine;

namespace MotionArcade.Games.AirHockey
{
    // בחירת מכה (גיא, 2026-11-28: "הרובוט לא באמת יריב מאתגר"). הרעיון מ-EA Air Hockey (2007): לפני מכה,
    // מחשבים מראש מה כל מכה אפשרית תעשה, ובוחרים את הטובה. אצלנו הפיזיקה (HockeyPhysics) היא קוד נפרד,
    // אז אפשר להריץ אותה בצד: 15 מכות מדומות לוקחות שבריר של אלפית שנייה ולא משנות כלום במשחק.
    // לפני זה הרובוט בחר נקודה אקראית בשער, בלי להתחשב איפה המחבט שלך, ובמדידה מול שוער מדומה
    // הבקיע 0-5 מתוך 60 התקפות.
    // מכה טובה = נכנסת לשער כשהמחבט שלך נשאר במקום, ודורשת ממך לזוז הכי מהר כדי לעצור אותה.
    public static class HockeyShots
    {
        // 0-4: ישר לשער, מהעמוד השמאלי לימני. 5-9: דרך הדופן השמאלית. 10-14: דרך הימנית
        public const int Count = 15;
        public const int Direct = 5;

        public static Vector2 AimPoint(int index, in HockeyRink rink)
        {
            float x = (index % 5 - 2) * 0.35f * rink.GoalHalfWidth;
            float wall = rink.HalfWidth - rink.PuckRadius;
            int kind = index / 5;
            // מכה דרך הדופן = לכוון לתמונת המראה של השער מעבר לדופן
            if (kind == 1) x = -2f * wall - x;
            else if (kind == 2) x = 2f * wall - x;
            return new Vector2(x, -rink.HalfLength);
        }

        public static bool IsBank(int index) => index >= Direct;

        public struct Outcome
        {
            public bool Valid;     // אפשר להיכנס מאחורי הפאק ולהכות כך, והמכה לא חוזרת לשער של הרובוט
            public bool Scores;    // נכנסת לשער כשהמחבט שלך לא זז
            public bool Blocked;   // פוגעת במחבט שלך
            public float Need;     // כמה מהר (מ'/ש') תצטרך לזוז כדי להגיע אליה בקו ההגנה שלך
            public float Score;
            public float CrossX, CrossTime;   // איפה ומתי חוצה את קו ההגנה שלך (CrossTime < 0: לא חוצה, או נחסמה לפני)
        }

        // point: איפה הפאק יהיה ברגע המכה. speed: מהירות הפאק אחרי המכה. player: המחבט שלך, עומד
        public static Outcome Evaluate(Vector2 point, Vector2 aim, float speed, Vector2 player, in HockeyRink rink)
        {
            var outcome = new Outcome();
            Vector2 dir = (aim - point).normalized;
            if (dir.y > -0.35f) return outcome;   // כמעט לרוחב: איטית מדי להגיע אליך
            float contact = rink.MalletRadius + rink.PuckRadius;
            if (BackRoom(point, dir, rink) - contact < 0.03f) return outcome;   // אין מקום להיכנס מאחוריו בזווית הזו
            outcome.Valid = true;

            Vector2 p = point, v = dir * speed, far = new Vector2(0f, 10f);
            float line = -rink.HalfLength + 0.2f, crossTime = -1f, crossX = 0f;
            const float dt = 1f / 60f;
            for (float t = 0f; t < 1.6f; t += dt)
            {
                HockeyStepResult r = HockeyPhysics.Step(ref p, ref v, player, player, far, far, dt, rink);
                if (crossTime < 0f && p.y < line) { crossTime = t + dt; crossX = p.x; }
                if (r.MalletHit == 0) { outcome.Blocked = true; break; }
                if (r.Goal == GoalScored.ByOpponent) { outcome.Scores = true; break; }
                if (r.Goal == GoalScored.ByPlayer) { outcome.Valid = false; return outcome; }   // חוזרת לשער של הרובוט
                if (v.sqrMagnitude < 0.04f) break;
            }
            outcome.CrossX = crossX; outcome.CrossTime = crossTime;
            if (crossTime > 0f) outcome.Need = Mathf.Max(0f, Mathf.Abs(crossX - player.x) - contact) / Mathf.Max(0.05f, crossTime);
            // המרחק ממך שווה משהו רק במכה שנכנסת: מכה שמפספסת את השער רחוק ממך לא מסוכנת בכלל
            // (בגרסה הראשונה היא קיבלה ציון גבוה, ושתי שלישים מהמכות פספסו)
            if (outcome.Scores) outcome.Score = 2f + outcome.Need;
            else outcome.Score = (outcome.Blocked ? -2f : -1f) + 0.1f * outcome.Need - (crossTime < 0f ? 2f : 0f);
            return outcome;
        }

        // אותה מכה עם הטעות שצפויה בביצוע (spread מעלות לכל צד): הציון הוא הממוצע, ו"נכנסת" רק אם נכנסת בשלושתן.
        // בלי זה הוא העדיף מכות לפינה ודרך הדופן, ושתיים מכל שלוש מכות שלו פספסו את השער בגלל 2°-3° של טעות
        public static Outcome EvaluateRobust(Vector2 point, Vector2 aim, float speed, Vector2 player, float spread, in HockeyRink rink)
        {
            Outcome middle = Evaluate(point, aim, speed, player, rink);
            if (!middle.Valid || spread <= 0f) return middle;
            Vector2 dir = aim - point;
            float total = middle.Score;
            bool all = middle.Scores;
            for (int side = -1; side <= 1; side += 2)
            {
                Outcome o = Evaluate(point, point + Rotate(dir, side * spread), speed, player, rink);
                total += o.Valid ? o.Score : -3f;
                all &= o.Valid && o.Scores;
            }
            middle.Score = total / 3f;
            middle.Scores = all;
            return middle;
        }

        public static Vector2 Rotate(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        // כמה המחבט יכול לסגת מהפאק, נגד כיוון המכה, ועדיין להישאר בחצי שלו (מרכז המחבט)
        public static float BackRoom(Vector2 point, Vector2 dir, in HockeyRink rink)
        {
            float r = rink.MalletRadius, best = float.MaxValue;
            Vector2 back = -dir;
            if (back.x > 1e-4f) best = Mathf.Min(best, (rink.HalfWidth - r - point.x) / back.x);
            if (back.x < -1e-4f) best = Mathf.Min(best, (-rink.HalfWidth + r - point.x) / back.x);
            if (back.y > 1e-4f) best = Mathf.Min(best, (rink.HalfLength - r - point.y) / back.y);
            if (back.y < -1e-4f) best = Mathf.Min(best, (r - point.y) / back.y);
            return Mathf.Max(0f, best);
        }

        // מהירות הפאק אחרי מכה ממרחק תנופה windup: המחבט מאיץ מעמידה לאורכו (מכה ישירה בפאק כמעט עומד)
        public static float ShotSpeed(float windup, float strikeSpeed, float strikeAccel, in HockeyRink rink)
        {
            float mallet = Mathf.Min(strikeSpeed, Mathf.Sqrt(2f * strikeAccel * Mathf.Max(0f, windup)));
            return Mathf.Min(rink.MaxSpeed, (1f + rink.MalletRestitution) * mallet);
        }
    }
}
