using NUnit.Framework;
using OrePress.Domain;

namespace OrePress.Tests
{
    public sealed class FactoryModelTests
    {
        static void Cycle(FactoryModel model)
        {
            for (int i = 0; i < 5; i++) model.Advance(.25);
        }

        [Test] public void StarterIsFreeAndGrantedOnce()
        {
            var model = new FactoryModel();
            Assert.That(model.OreCount, Is.Zero);
            Assert.That(model.Advance(10), Is.Zero);
            Assert.That(model.Start(), Is.True);
            Assert.That(model.Start(), Is.False);
            Assert.That(model.OreCount, Is.EqualTo(1));
            Assert.That(model.State.cash, Is.Zero);
        }

        [Test] public void PayExactlyOncePerCompletedCycle()
        {
            var model = new FactoryModel();
            model.Start();
            for (int i=0;i<4;i++) Assert.That(model.Advance(.25), Is.Zero);
            Assert.That(model.Advance(.25), Is.EqualTo(10));
            Assert.That(model.State.cash, Is.EqualTo(10));
            Assert.That(model.State.stageIncome, Is.EqualTo(10));
            Assert.That(model.Advance(0), Is.Zero);
        }

        [Test] public void InvalidElapsedTimeDoesNotAwardCash()
        {
            var model = new FactoryModel();
            model.Start();
            Assert.That(model.Advance(-5), Is.Zero);
            Assert.That(model.Advance(double.NaN), Is.Zero);
            Assert.That(model.Advance(double.PositiveInfinity), Is.Zero);
            Assert.That(model.Advance(86400), Is.Zero);
            Assert.That(model.State.cash, Is.Zero);
        }

        [Test] public void BuyingAndMergingSpendCashWithoutReducingEarnedProgress()
        {
            var model = new FactoryModel();
            model.Start();
            Assert.That(model.Buy(), Is.False);
            for (int i=0;i<15;i++) Cycle(model);
            Assert.That(model.State.cash, Is.EqualTo(150));
            Assert.That(model.Buy(), Is.True);
            Assert.That(model.OreCount, Is.EqualTo(2));
            Assert.That(model.Merge(), Is.True);
            Assert.That(model.OreCount, Is.EqualTo(1));
            Assert.That(model.PressValue, Is.EqualTo(30));
            Assert.That(model.State.cash, Is.EqualTo(15));
            Assert.That(model.State.stageIncome, Is.EqualTo(150));
        }

        [Test] public void UpgradeSpeedsUpCycle()
        {
            var state = new FactoryState { started = true, cash = 400 };
            state.ores[0] = 1;
            var model = new FactoryModel(state);
            Assert.That(model.UpgradeSpeed(), Is.True);
            Assert.That(model.State.cash, Is.Zero);
            Assert.That(model.State.speed, Is.EqualTo(1));
            Assert.That(FactoryBalance.CycleSeconds(1), Is.LessThan(FactoryBalance.CycleSeconds(0)));
        }

        [Test] public void StageOneAwardsPickaxeOnlyOnce()
        {
            var state = new FactoryState { started = true, stageIncome = 14990 };
            state.ores[0] = 1;
            var model = new FactoryModel(state);
            Cycle(model);
            Assert.That(state.stageOneCleared, Is.True);
            Assert.That(state.pickaxe, Is.EqualTo(FactoryBalance.StageOnePickaxeReward));
            Cycle(model);
            Assert.That(state.pickaxe, Is.EqualTo(FactoryBalance.StageOnePickaxeReward));
            Assert.That(state.IsValid(), Is.True);
        }

        [Test] public void StageTargetsAreIncreasing()
        {
            Assert.That(FactoryBalance.Target(1), Is.EqualTo(15000L));
            Assert.That(FactoryBalance.Target(2), Is.EqualTo(200000L));
            Assert.That(FactoryBalance.Target(3), Is.EqualTo(202000L));
            Assert.That(FactoryBalance.Target(1000), Is.EqualTo(4109235494L));
            for (int i = 2; i <= 1000; i++) Assert.That(FactoryBalance.Target(i), Is.GreaterThan(FactoryBalance.Target(i - 1)));
        }

        [TestCase(999L,"999")]
        [TestCase(1000L,"1K")]
        [TestCase(15000L,"15K")]
        [TestCase(200000L,"200K")]
        [TestCase(999999L,"1M")]
        [TestCase(1000000000L,"1B")]
        public void DisplayUsesShortNumbers(long n,string expected) => Assert.That(FactoryBalance.Format(n), Is.EqualTo(expected));

        [Test] public void RejectInvalidState()
        {
            var state = new FactoryState { started = true, cash = -1 };
            state.ores[0] = 1;
            Assert.That(state.IsValid(), Is.False);
            Assert.That(new FactoryModel(state).State.started, Is.False);
        }
    }
}
