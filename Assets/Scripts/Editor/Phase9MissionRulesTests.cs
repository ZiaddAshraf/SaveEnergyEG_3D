using NUnit.Framework;

namespace SaveEnergyEG.Editor
{
    public class Phase9MissionRulesTests
    {
        [Test]
        public void LivingRoomRequiresFanAndWaitsForFinish()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(0, 0));
            run.Toggle(0, 1); run.Toggle(3, 2);
            Assert.That(run.CanFinish, Is.True);
            Assert.That(run.Ended, Is.False);
            run.Toggle(1, 3); // Optional bonus before submitting.
            Assert.That(run.TryFinish(), Is.True);
            Assert.That(run.CurrentLoad, Is.EqualTo(15));
            Assert.That(run.BonusAComplete, Is.True);
            Assert.That(run.Stars, Is.EqualTo(3));
        }

        [Test]
        public void ReversalCannotFarmBaseOrCombo()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(0, 1));
            run.Toggle(0, 1); run.Toggle(1, 2);
            int earned = run.ComboPoints;
            run.Toggle(1, 3); run.Toggle(1, 4);
            Assert.That(run.ComboPoints, Is.EqualTo(earned));
            Assert.That(run.ActiveBasePoints, Is.EqualTo(60));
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
        public void CampaignEarlyLampNeedsCorrectionWithoutAClock()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(2, 0));
            run.Toggle(1, 1);
            Assert.That(run.CompletedCount, Is.Zero);
            run.Toggle(2, 2); run.Toggle(3, 3); run.Toggle(4, 4); run.Toggle(0, 5);
            Assert.That(run.CanFinish, Is.False);
            run.Toggle(1, 6); // Restore the early lamp.
            run.Toggle(1, 7); // Turn it off last.
            Assert.That(run.CanFinish, Is.True);
            Assert.That(run.Remaining, Is.Zero);
            Assert.That(run.Mistakes, Is.EqualTo(1));
            Assert.That(run.CurrentLoad, Is.Zero);
            Assert.That(run.TryFinish(), Is.True);
        }

        [Test]
        public void BedroomReplayEarlyLampNeedsRepairBeforeFinish()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(2, 2));
            run.Toggle(1, 1); // Too early.
            run.Toggle(0, 2); run.Toggle(2, 3); run.Toggle(3, 4); run.Toggle(4, 5);
            Assert.That(run.CanFinish, Is.False);
            run.Toggle(1, 6); // Restore.
            run.Toggle(1, 7); // Last device action.
            Assert.That(run.CanFinish, Is.True);
            Assert.That(run.TryFinish(), Is.True);
            Assert.That(run.Mistakes, Is.EqualTo(1));
        }

        [Test]
        public void BedroomNextStepRespectsScreenOrder()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(2, 1));
            Assert.That(run.UnmetDescription, Does.Contain("Computer"));
            run.Toggle(2, 1);
            Assert.That(run.UnmetDescription, Does.Contain("Television"));
            run.Toggle(3, 2);
            Assert.That(run.UnmetDescription, Does.Contain("Phone Charger"));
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
        public void AllNineMissionPresetsHaveAReachableSafeFinish()
        {
            for (int room = 0; room < 3; room++)
            for (int variant = 0; variant < 3; variant++)
            {
                var run = new Phase9MissionRules(Phase9MissionCatalog.Get(room, variant));
                int[] order = room == 2 ? new[] { 2, 3, 4, 0, 1 } : room == 1 ? new[] { 1, 0, 3, 2 } : new[] { 3, 0, 1, 2 };
                float at = 1;
                foreach (int device in order)
                    if ((run.Spec.OffMask & (1 << device)) != 0) run.Toggle(device, at++);
                Assert.That(run.CanFinish, Is.True, run.Spec.Id);
                Assert.That(run.TryFinish(), Is.True, run.Spec.Id);
            }
        }

        [Test]
        public void ComboAwardStopsAtThirtyPoints()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(2, 0));
            run.Toggle(2, 1); run.Toggle(3, 2); run.Toggle(4, 3); run.Toggle(0, 4); run.Toggle(1, 5);
            Assert.That(run.ComboPoints, Is.EqualTo(75));
            Assert.That(run.Score, Is.EqualTo(225));
        }

        [Test]
        public void XpHighWaterOnlyAwardsImprovement()
        {
            Assert.That(Phase9Progress.AdditionalXp(60, 50), Is.Zero);
            Assert.That(Phase9Progress.AdditionalXp(60, 60), Is.Zero);
            Assert.That(Phase9Progress.AdditionalXp(45, 60), Is.EqualTo(15));
        }

        [Test]
        public void PriorityBonusUsesFirstOffActionsEvenAfterReversal()
        {
            var run = new Phase9MissionRules(Phase9MissionCatalog.Get(1, 0));
            run.Toggle(2, 1); // Light before oven loses the priority bonus.
            run.Toggle(2, 2);
            run.Toggle(1, 3);
            run.Toggle(2, 4);
            Assert.That(run.BonusBComplete, Is.False);
        }
    }
}
