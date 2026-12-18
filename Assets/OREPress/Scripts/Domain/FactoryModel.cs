using System;
using System.Globalization;

namespace OrePress.Domain
{
    // Prototype-only balance. No approved tuning values are silently baked into future content.
    public static class FactoryBalance
    {
        public const int MaxOre = 20;
        public const int MaxTier = 10;
        public const int MaxSpeed = 20;
        public const long MaxMoney = 9_000_000_000_000_000L;
        public const int StageOnePickaxeReward = 1; // provisional
        public static long Target(int stage)
        {
            if (stage < 1 || stage > 1000) throw new ArgumentOutOfRangeException(nameof(stage));
            if (stage == 1) return 15000;
            return (long)Math.Round(200000 * Math.Pow(1.01, stage - 2), MidpointRounding.AwayFromZero);
        }
        public static long OreValue(int tierIndex)
        {
            if (tierIndex < 0 || tierIndex >= MaxTier) throw new ArgumentOutOfRangeException(nameof(tierIndex));
            return (long)(10 * Math.Pow(3, tierIndex));
        }
        public static long BuyCost(int bought) => Cost(35, 1.22, bought);
        public static long MergeCost(int tierIndex) => Cost(100, 1.9, tierIndex);
        public static long SpeedCost(int level) => Cost(400, 1.8, level);
        public static double CycleSeconds(int level) => Math.Max(0.32, 1.25 / Math.Pow(1.12, level));
        static long Cost(double initial, double growth, int level) =>
            (long)Math.Min(MaxMoney, Math.Ceiling(initial * Math.Pow(growth, Math.Max(0, level))));
        public static long SafeAdd(long a, long b) => Math.Min(MaxMoney, a + b);

        public static string Format(long amount)
        {
            var units = new[] { "", "K", "M", "B", "T", "Q" };
            decimal number = amount;
            int index = 0;
            while (Math.Abs(number) >= 1000 && index < units.Length - 1) { number /= 1000; index++; }
            number = Math.Round(number, 2, MidpointRounding.AwayFromZero);
            if (Math.Abs(number) >= 1000 && index < units.Length - 1) { number /= 1000; index++; }
            return number.ToString("0.##", CultureInfo.InvariantCulture) + units[index];
        }
    }

    [Serializable]
    public sealed class FactoryState
    {
        public int schemaVersion = 1;
        public bool started;
        public long cash;
        public long stageIncome;
        public int stage = 1;
        public bool stageOneCleared;
        public int pickaxe;
        public int keys;
        public int bought;
        public int speed;
        public int[] ores = new int[FactoryBalance.MaxTier];
        public bool sound = true;
        public bool vibration = true;

        public bool IsValid()
        {
            if (schemaVersion != 1 || stage != 1 || ores == null || ores.Length != FactoryBalance.MaxTier ||
                cash < 0 || cash > FactoryBalance.MaxMoney || stageIncome < 0 || stageIncome > FactoryBalance.MaxMoney ||
                bought < 0 || bought > 100000 || speed < 0 || speed > FactoryBalance.MaxSpeed || pickaxe < 0 || keys < 0) return false;
            long total = 0;
            foreach (int count in ores) { if (count < 0) return false; total += count; }
            if (total > FactoryBalance.MaxOre || (started ? total < 1 : total != 0)) return false;
            if (!started && (cash != 0 || stageIncome != 0 || bought != 0 || speed != 0 || stageOneCleared)) return false;
            return stageOneCleared == (stageIncome >= FactoryBalance.Target(1)) &&
                (!stageOneCleared || pickaxe >= FactoryBalance.StageOnePickaxeReward);
        }
    }

    public sealed class FactoryModel
    {
        public FactoryState State { get; }
        public double CycleProgress { get; private set; }
        public FactoryModel(FactoryState state = null)
        {
            State = state != null && state.IsValid() ? state : new FactoryState();
        }
        public int OreCount { get { int count = 0; foreach (int n in State.ores) count += n; return count; } }
        public long PressValue { get { long value = 0; for (int i=0;i<State.ores.Length;i++) value += State.ores[i] * FactoryBalance.OreValue(i); return value; } }
        public long BuyPrice => FactoryBalance.BuyCost(State.bought);
        public long SpeedPrice => FactoryBalance.SpeedCost(State.speed);
        public int MergeTier
        {
            get { for (int i=0;i<State.ores.Length-1;i++) if (State.ores[i] >= 2) return i; return -1; }
        }
        public long MergePrice => MergeTier >= 0 ? FactoryBalance.MergeCost(MergeTier) : 0;
        public bool CanBuy => State.started && OreCount < FactoryBalance.MaxOre && State.bought < 100000 && State.cash >= BuyPrice;
        public bool CanMerge => State.started && MergeTier >= 0 && State.cash >= MergePrice;
        public bool CanSpeed => State.started && State.speed < FactoryBalance.MaxSpeed && State.cash >= SpeedPrice;
        public bool Start()
        {
            if (State.started) return false;
            State.started = true;
            State.ores[0] = 1;
            return true;
        }
        public bool Buy()
        {
            if (!CanBuy) return false;
            State.cash -= BuyPrice; State.bought++; State.ores[0]++;
            return true;
        }
        public bool Merge()
        {
            if (!CanMerge) return false;
            int tier = MergeTier;
            State.cash -= FactoryBalance.MergeCost(tier);
            State.ores[tier] -= 2; State.ores[tier + 1]++;
            return true;
        }
        public bool UpgradeSpeed()
        {
            if (!CanSpeed) return false;
            State.cash -= SpeedPrice; State.speed++;
            return true;
        }
        // Only explicit active-play time is accepted. No clock or closed-app time is involved.
        // One payout event credits all owned ores, once per completed press cycle.
        public long Advance(double activeSeconds)
        {
            if (!State.started || double.IsNaN(activeSeconds) || double.IsInfinity(activeSeconds) || activeSeconds <= 0) return 0;
            activeSeconds = Math.Min(0.25, activeSeconds);
            CycleProgress += activeSeconds / FactoryBalance.CycleSeconds(State.speed);
            long earned = 0;
            while (CycleProgress >= 1)
            {
                CycleProgress -= 1;
                long before = State.cash;
                State.cash = FactoryBalance.SafeAdd(State.cash, PressValue);
                State.stageIncome = FactoryBalance.SafeAdd(State.stageIncome, PressValue);
                earned += State.cash - before;
                if (!State.stageOneCleared && State.stageIncome >= FactoryBalance.Target(1))
                {
                    State.stageOneCleared = true;
                    State.pickaxe += FactoryBalance.StageOnePickaxeReward;
                }
            }
            return earned;
        }
    }
}
