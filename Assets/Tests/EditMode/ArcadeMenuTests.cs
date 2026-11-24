using MotionArcade.UI;
using NUnit.Framework;
using UnityEngine;

namespace MotionArcade.Tests
{
    // "התפריט מופיע בצד במקום מולי" (גיא, 2026-11-24): מסך הפתיחה עוקב אחרי המבט
    public class ArcadeMenuTests
    {
        [Test]
        public void TheTitle_StaysPut_WhileThePlayerLooksAtIt()
        {
            float away = 0f;
            for (int i = 0; i < 200; i++)
                Assert.That(ArcadeMenu.NeedsToFollow(new Vector3(0.2f, -0.3f, 1f), new Vector3(0f, 0f, 1.5f), 1.5f, away, out away, 0.02f), Is.False);
        }

        [Test]
        public void TheTitle_Follows_AfterHalfASecondLookingAway()
        {
            float away = 0f;
            Vector3 gaze = Quaternion.Euler(0f, 60f, 0f) * Vector3.forward;
            bool follows = false;
            int frames = 0;
            while (!follows && frames < 100) { follows = ArcadeMenu.NeedsToFollow(gaze, new Vector3(0f, 0f, 1.5f), 1.5f, away, out away, 0.02f); frames++; }
            Assert.That(follows, Is.True);
            Assert.That(frames * 0.02f, Is.EqualTo(0.5f).Within(0.05f), "not on a quick glance");
            // מבט חוזר אל המסך לפני חצי שנייה: מתחילים לספור מחדש
            ArcadeMenu.NeedsToFollow(Vector3.forward, new Vector3(0f, 0f, 1.5f), 1.5f, 0.4f, out away, 0.02f);
            Assert.That(away, Is.EqualTo(0f));
        }

        [Test]
        public void TheTitle_Follows_WhenThePlayerWalkedAwayFromIt()
        {
            ArcadeMenu.NeedsToFollow(Vector3.forward, new Vector3(0f, 0f, 2.4f), 1.5f, 0.49f, out float away, 0.02f);
            Assert.That(away, Is.GreaterThan(0.5f));
        }
    }
}
