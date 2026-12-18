using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using OrePress.Domain;
using OrePress.Physics;

namespace OrePress.Tests
{
    public sealed class FactoryPhysicsTests
    {
        static IEnumerator RunFor(FactoryPhysics line,float seconds)
        {
            for(int i=0;i<Mathf.CeilToInt(seconds*60);i++)
            {
                line.Advance(1f/60f,1.25f);
                if(i%30==0)yield return null;
            }
        }

        [UnityTest] public IEnumerator IdleAndFeedPayOnlyDuringSquashAndRetainBody()
        {
            var model=new FactoryModel();model.AddOre(_=>true);
            var line=new FactoryPhysics();
            var ids=new HashSet<int>();
            OreBody original=null;
            line.Crushed+=e=>{
                Assert.That(ids.Add(e.FeedId),Is.True);
                Assert.That(original,Is.Not.Null);
                Assert.That(original.Id,Is.EqualTo(e.Id));
                Assert.That(original.Compression,Is.LessThan(1));
                Assert.That(original.Phase,Is.EqualTo(OrePhase.Squeezing));
                Assert.That(e.Position.y,Is.GreaterThan(FactoryPhysics.FloorY-FactoryPhysics.OreDiameter*2.25f));
                model.CreditCrush(e.Tier);
            };
            try
            {
                yield return RunFor(line,3);
                Assert.That(line.Active.Count,Is.Zero);Assert.That(model.State.cash,Is.Zero);
                Assert.That(line.TryFeed(model.NextOreTier),Is.True);
                Assert.That(line.Active.Count,Is.EqualTo(1));Assert.That(model.State.cash,Is.Zero);
                original=line.Active[0];
                Vector2 initial=original.PositionPixels;
                yield return RunFor(line,.16f);
                Assert.That(line.Active[0],Is.SameAs(original));Assert.That(model.State.cash,Is.Zero);
                Assert.That(Vector2.Distance(initial,original.PositionPixels),Is.GreaterThan(.1f));
                yield return RunFor(line,15);
                Assert.That(ids.Count,Is.EqualTo(1));Assert.That(model.State.cash,Is.EqualTo(10));
                Assert.That(line.Active.Count,Is.EqualTo(1));Assert.That(line.Active[0],Is.SameAs(original));
                Assert.That(line.StoredCount,Is.EqualTo(1));Assert.That(line.InLine,Is.Zero);
                Assert.That(original.Compression,Is.EqualTo(1));
                Assert.That(line.MaximumVisibleOverlap,Is.LessThanOrEqualTo(.5f));
                yield return RunFor(line,4);
                Assert.That(model.State.cash,Is.EqualTo(10));
            }
            finally{line.Dispose();}
            yield return null;
        }

        [UnityTest] public IEnumerator RapidTapsProduceAndRetainDistinctBodiesWithoutJamming()
        {
            var model=new FactoryModel();model.AddOre(_=>true);var line=new FactoryPhysics();
            var ids=new HashSet<int>();
            line.Crushed+=e=>{Assert.That(ids.Add(e.FeedId),Is.True);model.CreditCrush(e.Tier);};
            try
            {
                for(int i=0;i<6;i++)Assert.That(line.TryFeed(0),Is.True);
                Assert.That(line.Active.Count,Is.EqualTo(6));Assert.That(model.State.cash,Is.Zero);
                yield return RunFor(line,35);
                Assert.That(ids.Count,Is.EqualTo(6));
                Assert.That(line.Active.Count,Is.EqualTo(6));
                Assert.That(line.StoredCount,Is.EqualTo(6));Assert.That(line.InLine+line.Queued,Is.Zero);
                Assert.That(model.State.cash,Is.EqualTo(60));
                Assert.That(line.OreContacts,Is.GreaterThan(0));
                Assert.That(line.MaximumVisibleOverlap,Is.LessThanOrEqualTo(.5f));
                yield return RunFor(line,3);
                Assert.That(model.State.cash,Is.EqualTo(60));
            }
            finally{line.Dispose();}
            yield return null;
        }

        [UnityTest] public IEnumerator StarterBurstAndDiskReloadNeverGrantTwice()
        {
            string path=Path.Combine(Application.temporaryCachePath,"ore-test-"+Guid.NewGuid().ToString("N"));
            var line=new FactoryPhysics();
            try
            {
                var save=new FactorySave(path);
                var model=new FactoryModel(save.Load());
                Assert.That(model.CanBuy,Is.True);
                var result=model.AddOre(save.Save);
                Assert.That(result,Is.EqualTo(AddOreResult.FreeGranted));
                Assert.That(line.TryFeed(model.NextOreTier),Is.True);
                for(int i=0;i<20;i++)Assert.That(model.AddOre(save.Save),Is.EqualTo(AddOreResult.Rejected));
                Assert.That(line.Active.Count,Is.EqualTo(1));
                var reopenedSave=new FactorySave(path);
                var reopened=new FactoryModel(reopenedSave.Load());
                Assert.That(reopened.State.started,Is.True);
                Assert.That(reopened.OreCount,Is.EqualTo(1));
                Assert.That(reopened.AddOre(reopenedSave.Save),Is.EqualTo(AddOreResult.Rejected));
                Assert.That(reopened.State.cash,Is.Zero);
                Assert.That(reopened.BuyPrice,Is.EqualTo(35));
                line.Crushed+=e=>model.CreditCrush(e.Tier);
                yield return RunFor(line,15);
                Assert.That(line.StoredCount,Is.EqualTo(1));
                Assert.That(model.State.cash,Is.EqualTo(10));
            }
            finally{line.Dispose();if(Directory.Exists(path))Directory.Delete(path,true);}
            yield return null;
        }

        [Test] public void ConveyorIsShortAndClearlySeparatedFromPress()
        {
            Assert.That(Vector2.Distance(FactoryPhysics.FeedStart,FactoryPhysics.FeedEnd),Is.LessThan(60));
            Assert.That(FactoryPhysics.PressCenterX-FactoryPhysics.PressWidth/2-FactoryPhysics.FeedEnd.x,Is.GreaterThan(40));
            Assert.That(FactoryPhysics.GuideEnd,Is.EqualTo(FactoryPhysics.ReceiverStart));
            Assert.That(FactoryPhysics.ReceiverEnd.x,Is.GreaterThan(FactoryPhysics.PressCenterX+FactoryPhysics.PressWidth/2));
        }
    }
}
