using NUnit.Framework;

namespace SaveEnergyEG.Editor
{
    public class Phase9MissionRulesTests
    {
        public static void VerifyAll()
        {
            var tests = new Phase9MissionRulesTests();
            foreach (var method in typeof(Phase9MissionRulesTests).GetMethods())
            {
                if (!System.Attribute.IsDefined(method, typeof(TestAttribute))) continue;
                try { method.Invoke(tests, null); }
                catch (System.Reflection.TargetInvocationException error)
                {
                    throw new System.Exception("Mission rule test failed: " + method.Name, error.InnerException);
                }
            }
            UnityEngine.Debug.Log("[Phase9] Mission rule verification passed.");
        }

        [Test]
        public void LivingRoomRequiresAllFourDevicesOffInAnyOrder()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(0, 0));
            run.Toggle(3, 1); run.Toggle(0, 2);
            Assert.That(run.CanFinish, Is.False);
            run.Toggle(2, 3); run.Toggle(1, 4);
            Assert.That(run.CanFinish, Is.True);
            Assert.That(run.Ended, Is.False);
            Assert.That(run.TryFinish(), Is.True);
            Assert.That(run.CurrentLoad, Is.Zero);
            Assert.That(run.TargetCount, Is.EqualTo(4));
            Assert.That(run.BonusAComplete, Is.True);
            Assert.That(run.Stars, Is.EqualTo(5));
        }

        [Test]
        public void ReversalCannotFarmBaseOrCombo()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(0, 1));
            run.Toggle(0, 1); run.Toggle(1, 2);
            int earned = run.ComboPoints;
            run.Toggle(1, 3); run.Toggle(1, 4);
            Assert.That(run.ComboPoints, Is.EqualTo(earned));
            Assert.That(run.ActiveBasePoints, Is.EqualTo(100));
            Assert.That(run.Mistakes, Is.EqualTo(1));
        }

        [Test]
        public void ComboIsBasedOnCorrectSequenceWithoutCountdown()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(2, 0));
            run.Toggle(2, 1);
            run.Toggle(3, 900);
            Assert.That(run.Combo, Is.EqualTo(2));
            Assert.That(run.ComboPoints, Is.EqualTo(15));
            run.Toggle(4, 1700);
            Assert.That(run.Combo, Is.EqualTo(3));
            Assert.That(run.ComboPoints, Is.EqualTo(40));
        }

        [Test]
        public void KitchenFridgeMustBeRestoredWithoutADeadline()
        {
            var safe = new Phase9MissionRules(Phase9MissionCatalog.Get(1, 0));
            safe.Toggle(4, 1);
            safe.Tick(7.9f);
            Assert.That(safe.Ended, Is.False);
            safe.Toggle(4, 9);
            Assert.That(safe.Ended, Is.False);
            Assert.That(safe.Mistakes, Is.EqualTo(1));
            Assert.That(safe.BonusAComplete, Is.False);

            var delayed = new Phase9MissionRules(Phase9MissionCatalog.Get(1, 0));
            delayed.Toggle(4, 1); delayed.Tick(800f);
            Assert.That(delayed.Ended, Is.False);
            Assert.That(delayed.CanFinish, Is.False);
            delayed.Toggle(4, 801);
            Assert.That(delayed.Ended, Is.False);
        }

        [Test]
        public void CampaignAllowsAnyDeviceOrderWithoutAClock()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(2, 0));
            run.Toggle(1, 1);
            Assert.That(run.CompletedCount, Is.EqualTo(1));
            run.Toggle(2, 2); run.Toggle(3, 3); run.Toggle(4, 4); run.Toggle(0, 5);
            run.Toggle(6, 6); run.Toggle(7, 7);
            Assert.That(run.CanFinish, Is.True);
            Assert.That(run.Remaining, Is.Zero);
            Assert.That(run.Mistakes, Is.Zero);
            Assert.That(run.CurrentLoad, Is.EqualTo(8)); // Only the aquarium pump remains on.
            Assert.That(run.TryFinish(), Is.True);
        }

        [Test]
        public void BedroomReplayAllowsBedsideLampFirst()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(2, 2));
            run.Toggle(1, 1);
            run.Toggle(0, 2); run.Toggle(2, 3); run.Toggle(3, 4); run.Toggle(4, 5);
            run.Toggle(6, 6); run.Toggle(7, 7);
            Assert.That(run.CanFinish, Is.True);
            Assert.That(run.TryFinish(), Is.True);
            Assert.That(run.Mistakes, Is.Zero);
        }

        [Test]
        public void BedroomObjectivesDoNotRequireScreenOrder()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(2, 1));
            run.Toggle(4, 1); run.Toggle(0, 2); run.Toggle(3, 3); run.Toggle(2, 4);
            run.Toggle(6, 5); run.Toggle(7, 6);
            Assert.That(run.CanFinish, Is.True);
            Assert.That(run.Mistakes, Is.Zero);
            Assert.That(run.IsOn(1), Is.True);
            Assert.That(run.IsOn(5), Is.True);
        }

        [Test]
        public void AquariumPumpIsARequiredOnDecoy()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(2, 0));
            run.Toggle(5, 1);
            Assert.That(run.EssentialAtRisk, Is.True);
            Assert.That(run.Mistakes, Is.EqualTo(1));
            run.Toggle(0, 2); run.Toggle(1, 3); run.Toggle(2, 4); run.Toggle(3, 5); run.Toggle(4, 6);
            run.Toggle(6, 7); run.Toggle(7, 8);
            Assert.That(run.CanFinish, Is.False);
            run.Toggle(5, 7);
            Assert.That(run.CanFinish, Is.True);
            Assert.That(run.CurrentLoad, Is.EqualTo(8));
        }

        [Test]
        public void MissionsDoNotTimeOut()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(0, 1));
            run.Tick(0f);
            run.Tick(400f);
            Assert.That(run.IsTimed, Is.False);
            Assert.That(run.Ended, Is.False);
        }

        [Test]
        public void AllRoomsAndChallengesHaveNoCountdown()
        {
            for (int room = 0; room < 3; room++)
            for (int variant = 0; variant < 3; variant++)
            {
                var run = new Phase9MissionRules(Phase9MissionCatalog.Get(room, variant));
                Assert.That(run.IsTimed, Is.False);
                Assert.That(run.Spec.Seconds, Is.Zero);
                run.Tick(600f);
                Assert.That(run.Ended, Is.False);
            }
        }

        [Test]
        public void SpeedBonusCanExpireWithoutFailingMission()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(1, 0));
            run.Tick(111f);
            run.Toggle(3, 111); run.Toggle(2, 112); run.Toggle(0, 113); run.Toggle(1, 114);
            Assert.That(run.BonusBComplete, Is.False);
            Assert.That(run.CanFinish, Is.True);
            Assert.That(run.TryFinish(), Is.True);
            Assert.That(run.Stars, Is.EqualTo(3));
            Assert.That(run.TimeBonus, Is.GreaterThan(0));
        }

        [Test]
        public void FasterFinishEarnsMorePointsAndStars()
        {
            var fast = new Phase9MissionRules(Phase9MissionCatalog.Get(0, 0));
            var slow = new Phase9MissionRules(Phase9MissionCatalog.Get(0, 0));
            fast.Tick(60f);
            slow.Tick(260f);
            for (int device = 0; device < 4; device++)
            {
                fast.Toggle(device, fast.Elapsed);
                slow.Toggle(device, slow.Elapsed);
            }
            Assert.That(fast.TryFinish(), Is.True);
            Assert.That(slow.TryFinish(), Is.True);
            Assert.That(fast.Stars, Is.EqualTo(5));
            Assert.That(slow.Stars, Is.EqualTo(3));
            Assert.That(fast.TimeBonus, Is.GreaterThan(slow.TimeBonus));
            Assert.That(fast.Score, Is.GreaterThan(slow.Score));
        }

        [Test]
        public void AllNineMissionPresetsHaveAReachableSafeFinish()
        {
            for (int room = 0; room < 3; room++)
            for (int variant = 0; variant < 3; variant++)
            {
                var run = new Phase9MissionRules(Phase9MissionCatalog.Get(room, variant));
                int[] order = room == 2 ? new[] { 2, 3, 4, 0, 1, 6, 7 } : room == 1 ? new[] { 1, 0, 3, 2 } : new[] { 3, 0, 1, 2 };
                float at = 1;
                foreach (int device in order)
                    if ((run.Spec.OffMask & (1 << device)) != 0) run.Toggle(device, at++);
                Assert.That(run.CanFinish, Is.True, run.Spec.Id);
                Assert.That(run.TryFinish(), Is.True, run.Spec.Id);
            }
        }

        [Test]
        public void ComboAwardStopsAtSeventyFivePoints()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(2, 0));
            run.Toggle(2, 1); run.Toggle(3, 2); run.Toggle(4, 3); run.Toggle(0, 4); run.Toggle(1, 5);
            Assert.That(run.ComboPoints, Is.EqualTo(75));
            Assert.That(run.Score, Is.EqualTo(325));
        }

        [Test]
        public void XpHighWaterOnlyAwardsImprovement()
        {
            Assert.That(Phase9Progress.AdditionalXp(60, 50), Is.Zero);
            Assert.That(Phase9Progress.AdditionalXp(60, 60), Is.Zero);
            Assert.That(Phase9Progress.AdditionalXp(45, 60), Is.EqualTo(15));
        }

        [Test]
        public void KitchenAllowsLightBeforeOven()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(1, 0));
            run.Toggle(2, 1);
            run.Toggle(0, 2);
            run.Toggle(3, 3);
            run.Toggle(1, 4);
            Assert.That(run.CanFinish, Is.True);
            Assert.That(run.Mistakes, Is.Zero);
        }
    }
}
