using NUnit.Framework;
using OrePress.Domain;

namespace OrePress.Tests
{
    public sealed class FactoryModelTests
    {
        [Test] public void StarterIsFreeAndGrantedOnce()
        {
            var model = new FactoryModel();
            Assert.That(model.OreCount, Is.Zero);
            Assert.That(model.CreditCrush(0), Is.Zero);
            Assert.That(model.AddOre(_=>true), Is.EqualTo(AddOreResult.FreeGranted));
            Assert.That(model.AddOre(_=>true), Is.EqualTo(AddOreResult.Rejected));
            Assert.That(model.OreCount, Is.EqualTo(1));
            Assert.That(model.State.cash, Is.Zero);
            Assert.That(model.NextOreTier,Is.EqualTo(0));
        }

        [Test] public void FailedStarterSaveDoesNotGrantOre()
        {
            var model=new FactoryModel();
            Assert.That(model.AddOre(_=>false),Is.EqualTo(AddOreResult.Rejected));
            Assert.That(model.State.started,Is.False);
            Assert.That(model.OreCount,Is.Zero);
            Assert.That(model.AddOre(_=>true),Is.EqualTo(AddOreResult.FreeGranted));
        }

        [Test] public void PaidAddRollsBackIfSaveFails()
        {
            var state=new FactoryState{started=true,cash=100};state.ores[0]=1;
            var model=new FactoryModel(state);
            Assert.That(model.AddOre(_=>false),Is.EqualTo(AddOreResult.Rejected));
            Assert.That(model.OreCount,Is.EqualTo(1));
            Assert.That(state.cash,Is.EqualTo(100));
            Assert.That(state.bought,Is.Zero);
            Assert.That(model.AddOre(_=>true),Is.EqualTo(AddOreResult.Purchased));
            Assert.That(model.OreCount,Is.EqualTo(2));
            Assert.That(state.cash,Is.EqualTo(85));
        }

        [Test] public void OreIncomeStartsAtOneAndTriplesAcrossAllTenTiers()
        {
            long[] expected={1,3,9,27,81,243,729,2187,6561,19683};
            for(int tier=0;tier<expected.Length;tier++)
                Assert.That(FactoryBalance.OreValue(tier),Is.EqualTo(expected[tier]));
        }

        [Test] public void FirstPaidOreRequiresExactlyFifteenStarterHits()
        {
            var model=new FactoryModel();
            Assert.That(model.AddOre(_=>true),Is.EqualTo(AddOreResult.FreeGranted));
            Assert.That(model.BuyPrice,Is.EqualTo(15));
            for(int i=0;i<14;i++)model.CreditCrush(0);
            Assert.That(model.CanBuy,Is.False);
            model.CreditCrush(0);
            Assert.That(model.CanBuy,Is.True);
            Assert.That(model.AddOre(_=>true),Is.EqualTo(AddOreResult.Purchased));
            Assert.That(model.State.cash,Is.Zero);
            Assert.That(model.NextOreValue,Is.EqualTo(1));
            Assert.That(model.BuyPrice,Is.EqualTo(19));
        }

        [Test] public void ProvisionalPricesRemainReachableAndMonotone()
        {
            Assert.That(FactoryBalance.BuyCost(0),Is.EqualTo(15));
            Assert.That(FactoryBalance.MergeCost(0),Is.EqualTo(30));
            Assert.That(FactoryBalance.SpeedCost(0),Is.EqualTo(120));
            long previous=0;
            for(int n=0;n<=512;n++)
            {
                long price=FactoryBalance.BuyCost(n);
                Assert.That(price,Is.GreaterThan(previous));
                Assert.That(price,Is.LessThan(1000000L));
                previous=price;
            }
            for(int n=1;n<FactoryBalance.MaxTier-1;n++)
                Assert.That(FactoryBalance.MergeCost(n),Is.GreaterThan(FactoryBalance.MergeCost(n-1)));
            for(int n=1;n<FactoryBalance.MaxSpeed;n++)
                Assert.That(FactoryBalance.SpeedCost(n),Is.GreaterThan(FactoryBalance.SpeedCost(n-1)));
            Assert.That(FactoryBalance.BuyCost(100000),Is.InRange(previous,FactoryBalance.MaxMoney));
        }

        [Test] public void CrushReturnsOnlyAmountActuallyCreditedAtCashCap()
        {
            var state=new FactoryState{started=true,cash=FactoryBalance.MaxMoney-2};
            state.ores[1]=1;
            var model=new FactoryModel(state);
            Assert.That(model.CreditCrush(1),Is.EqualTo(2));
            Assert.That(model.CreditCrush(1),Is.Zero);
            Assert.That(state.cash,Is.EqualTo(FactoryBalance.MaxMoney));
            Assert.That(state.stageIncome,Is.EqualTo(6));
        }

        [Test] public void OnlyExplicitCrushCreditsSingleOre()
        {
            var model = new FactoryModel();
            model.AddOre(_=>true);
            Assert.That(model.State.cash,Is.Zero);
            Assert.That(model.CreditCrush(-1),Is.Zero);
            Assert.That(model.CreditCrush(10),Is.Zero);
            Assert.That(model.CreditCrush(0),Is.EqualTo(1));
            Assert.That(model.State.cash,Is.EqualTo(1));
            Assert.That(model.State.stageIncome,Is.EqualTo(1));
        }

        [Test] public void BuyingAndMergingSpendCashWithoutReducingEarnedProgress()
        {
            var model = new FactoryModel();
            model.AddOre(_=>true);
            Assert.That(model.Buy(), Is.False);
            for(int i=0;i<45;i++)model.CreditCrush(0);
            Assert.That(model.State.cash, Is.EqualTo(45));
            Assert.That(model.Buy(), Is.True);
            Assert.That(model.OreCount, Is.EqualTo(2));
            Assert.That(model.Merge(), Is.True);
            Assert.That(model.OreCount, Is.EqualTo(1));
            Assert.That(model.NextOreValue, Is.EqualTo(3));
            Assert.That(model.State.cash, Is.Zero);
            Assert.That(model.State.stageIncome, Is.EqualTo(45));
        }

        [Test] public void MergeDoesNotChangeTheValueOfOtherOreTiers()
        {
            var state=new FactoryState{started=true,cash=100};state.ores[0]=3;
            var model=new FactoryModel(state);
            Assert.That(model.Merge(),Is.True);
            Assert.That(model.State.ores[0],Is.EqualTo(1));
            Assert.That(model.State.ores[1],Is.EqualTo(1));
            Assert.That(model.CreditCrush(0),Is.EqualTo(1));
            Assert.That(model.CreditCrush(1),Is.EqualTo(3));
        }

        [Test] public void UpgradeSpeedsUpCycle()
        {
            var state = new FactoryState { started = true, cash = 120 };
            state.ores[0] = 1;
            var model = new FactoryModel(state);
            Assert.That(model.UpgradeSpeed(), Is.True);
            Assert.That(model.State.cash, Is.Zero);
            Assert.That(model.State.speed, Is.EqualTo(1));
            Assert.That(FactoryBalance.CycleSeconds(1), Is.LessThan(FactoryBalance.CycleSeconds(0)));
        }

        [Test] public void SpeedPurchasesRollBackOnWriteFailureAndStopAtMax()
        {
            var state=new FactoryState{started=true,cash=500000000};
            state.ores[0]=1;
            var model=new FactoryModel(state);
            long initial=state.cash;
            Assert.That(model.UpgradeSpeed(_=>false),Is.False);
            Assert.That(model.UpgradeSpeed(_=>throw new System.IO.IOException()),Is.False);
            Assert.That(state.cash,Is.EqualTo(initial));
            Assert.That(state.speed,Is.Zero);
            for(int i=0;i<FactoryBalance.MaxSpeed;i++)
            {
                double before=FactoryBalance.CycleSeconds(i);
                long expected=state.cash-model.SpeedPrice;
                Assert.That(model.UpgradeSpeed(s=>s.IsValid()&&s.speed==i+1&&s.cash==expected),Is.True);
                Assert.That(FactoryBalance.CycleSeconds(state.speed),Is.LessThan(before));
            }
            long final=state.cash;
            Assert.That(model.UpgradeSpeed(),Is.False);
            Assert.That(state.cash,Is.EqualTo(final));
        }

        [Test] public void MergePreviewMatchesActualNetGainForEveryTier()
        {
            for(int tier=0;tier<FactoryBalance.MaxTier-1;tier++)
            {
                var state=new FactoryState{started=true,cash=1000000};
                state.ores[tier]=2;
                var model=new FactoryModel(state);
                long gain=model.MergeGain;
                Assert.That(gain,Is.GreaterThan(0));
                Assert.That(model.Merge(_=>true),Is.True);
                Assert.That(model.MergeGain,Is.Zero);
                Assert.That(state.stageIncome,Is.Zero);
                Assert.That(model.CreditCrush(tier+1)-2*FactoryBalance.OreValue(tier),Is.EqualTo(gain));
            }
        }

        [Test] public void StageOneAwardsPickaxeOnlyOnce()
        {
            var state = new FactoryState { started = true, stageIncome = 14999 };
            state.ores[0] = 1;
            var model = new FactoryModel(state);
            model.CreditCrush(0);
            Assert.That(state.stageOneCleared, Is.True);
            Assert.That(state.pickaxe, Is.EqualTo(FactoryBalance.StageOnePickaxeReward));
            model.CreditCrush(0);
            Assert.That(state.pickaxe, Is.EqualTo(FactoryBalance.StageOnePickaxeReward));
            Assert.That(state.IsValid(), Is.True);
        }

        [Test] public void StageTargetsAreIncreasing()
        {
            Assert.That(FactoryBalance.Target(1), Is.EqualTo(15000L));
            Assert.That(FactoryBalance.Target(2), Is.EqualTo(200000L));
            Assert.That(FactoryBalance.Target(3), Is.EqualTo(202000L));
            Assert.That(FactoryBalance.Target(1000), Is.EqualTo(4109235494L));
            for(int i=2;i<=1000;i++)Assert.That(FactoryBalance.Target(i),Is.GreaterThan(FactoryBalance.Target(i-1)));
        }

        [TestCase(999L,"999")]
        [TestCase(1000L,"1K")]
        [TestCase(15000L,"15K")]
        [TestCase(200000L,"200K")]
        [TestCase(999999L,"1M")]
        [TestCase(1000000000L,"1B")]
        public void DisplayUsesShortNumbers(long n,string expected)=>Assert.That(FactoryBalance.Format(n),Is.EqualTo(expected));

        [Test] public void RejectInvalidState()
        {
            var state = new FactoryState { started = true, cash = -1 };
            state.ores[0] = 1;
            Assert.That(state.IsValid(), Is.False);
            Assert.That(new FactoryModel(state).State.started, Is.False);
        }
    }
}
