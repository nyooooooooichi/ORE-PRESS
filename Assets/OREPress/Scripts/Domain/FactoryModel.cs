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
            return (long)(Math.Pow(3, tierIndex));
        }
        // The free starter does not increment bought. The first paid ore is $15.
        // Keep early growth and then soften lifetime cost; the old exponential
        // curve made the hundreds of purchases needed by higher tiers infeasible.
        public const long FirstPaidOrePrice=15;
        public static long BuyCost(int bought)
        {
            int n=Math.Max(0,bought);
            const int knee=12;
            double early=FirstPaidOrePrice*Math.Pow(1.22,Math.Min(n,knee));
            double tail=Math.Pow(1+Math.Max(0,n-knee)/(double)knee,2.25);
            return (long)Math.Min(MaxMoney,Math.Ceiling(early*tail));
        }
        // Merge gain triples each tier, so its cost scales with it rather than
        // becoming dramatically cheaper relative to production at high tiers.
        public static long MergeCost(int tierIndex) => Cost(30, 2.75, tierIndex);
        // Remain a premium early upgrade (8x the first paid ore), but become
        // a viable choice as the chamber's combined earnings grow.
        public static long SpeedCost(int level) => Cost(120, 1.7, level);
        // Keep the original early curve. The old 320 ms clamp sold levels
        // with identical motion. Late grades shorten the motion in 10 ms steps.
        public static double CycleSeconds(int level) =>
            level <= 12 ? 1.25 / Math.Pow(1.12, Math.Max(level, 0)) : .32 - .01 * (Math.Min(level, MaxSpeed) - 12);
        static long Cost(double initial, double growth, int level) =>
            (long)Math.Min(MaxMoney, Math.Ceiling(initial * Math.Pow(growth, Math.Max(0, level))));
        public static long SafeAdd(long a, long b) => Math.Min(MaxMoney, a + b);

        static readonly string[] units = { "", "K", "M", "B", "T", "Q" };
        public static string Format(long amount)
        {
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

    public enum AddOreResult { Rejected, FreeGranted, Purchased }

    public sealed class FactoryModel
    {
        public FactoryState State { get; }
        public FactoryModel(FactoryState state = null)
        {
            State = state != null && state.IsValid() ? state : new FactoryState();
        }
        public int OreCount { get { int count = 0; foreach (int n in State.ores) count += n; return count; } }
        // Each inventory entry corresponds to one permanent physical ore. The highest
        // tier is used for display only, never to manufacture unlimited bodies.
        public int NextOreTier
        {
            get { for (int i=State.ores.Length-1;i>=0;i--) if(State.ores[i]>0) return i; return -1; }
        }
        public long NextOreValue => NextOreTier >= 0 ? FactoryBalance.OreValue(NextOreTier) : 0;
        public long BuyPrice => FactoryBalance.BuyCost(State.bought);
        public long SpeedPrice => FactoryBalance.SpeedCost(State.speed);
        public int MergeTier
        {
            get { for (int i=0;i<State.ores.Length-1;i++) if (State.ores[i] >= 2) return i; return -1; }
        }
        // Value of the selected pair only. No projected income is ever credited.
        public long MergeGain
        {
            get
            {
                int tier=MergeTier;
                return tier<0 ? 0 : FactoryBalance.OreValue(tier+1)-2*FactoryBalance.OreValue(tier);
            }
        }
        public long MergePrice => MergeTier >= 0 ? FactoryBalance.MergeCost(MergeTier) : 0;
        public bool CanBuy => !State.started || (OreCount < FactoryBalance.MaxOre && State.bought < 100000 && State.cash >= BuyPrice);
        public bool CanMerge => State.started && MergeTier >= 0 && State.cash >= MergePrice;
        public bool CanSpeed => State.started && State.speed < FactoryBalance.MaxSpeed && State.cash >= SpeedPrice;
        // Both free and paid ADD ORE commit inventory/cash before the body is created.
        // The free entitlement is durable; failed writes roll back the transaction.
        public AddOreResult AddOre(Func<FactoryState,bool> persist)
        {
            if(!CanBuy)return AddOreResult.Rejected;
            if(!State.started)
            {
                State.started=true;State.ores[0]=1;
                bool saved=false;
                try{saved=persist!=null&&persist(State);}catch{saved=false;}
                if(!saved){State.started=false;State.ores[0]=0;return AddOreResult.Rejected;}
                return AddOreResult.FreeGranted;
            }
            long price=BuyPrice;
            State.cash-=price;State.bought++;State.ores[0]++;
            bool paidSaved=false;
            try{paidSaved=persist!=null&&persist(State);}catch{paidSaved=false;}
            if(!paidSaved){State.cash+=price;State.bought--;State.ores[0]--;return AddOreResult.Rejected;}
            return AddOreResult.Purchased;
        }
        public bool Buy()=>State.started&&AddOre(_=>true)==AddOreResult.Purchased;
        public bool Merge(Func<FactoryState,bool> persist=null)
        {
            if (!CanMerge) return false;
            int tier = MergeTier;
            long price=FactoryBalance.MergeCost(tier);
            State.cash -= price;
            State.ores[tier] -= 2; State.ores[tier + 1]++;
            if(persist!=null)
            {
                bool saved=false;try{saved=persist(State);}catch{saved=false;}
                if(!saved){State.cash+=price;State.ores[tier]+=2;State.ores[tier+1]--;return false;}
            }
            return true;
        }
        public bool UpgradeSpeed(Func<FactoryState,bool> persist=null)
        {
            if (!CanSpeed) return false;
            long price=SpeedPrice;
            State.cash-=price;
            State.speed++;
            if(persist!=null)
            {
                bool saved=false;
                try { saved=persist(State); } catch { saved=false; }
                if(!saved){State.speed--;State.cash+=price;return false;}
            }
            return true;
        }
        // The physics adapter calls this once per actual ore/press-stroke contact.
        // The same permanent ore can earn again on a later stroke; no timer payout.
        public long CreditCrush(int spawnedTier)
        {
            if (!State.started || spawnedTier < 0 || spawnedTier >= FactoryBalance.MaxTier) return 0;
            long value=FactoryBalance.OreValue(spawnedTier);
            long before=State.cash;
            State.cash=FactoryBalance.SafeAdd(State.cash,value);
            State.stageIncome=FactoryBalance.SafeAdd(State.stageIncome,value);
            if(!State.stageOneCleared && State.stageIncome >= FactoryBalance.Target(1))
            {
                State.stageOneCleared=true;
                State.pickaxe+=FactoryBalance.StageOnePickaxeReward;
            }
            return State.cash-before;
        }
    }
}
