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
        static IEnumerator RunFor(FactoryPhysics line,float seconds,float cycle=1.25f)
        {
            for(int i=0;i<Mathf.CeilToInt(seconds*60);i++)
            {
                line.Advance(1f/60f,cycle);
                if(i%30==0)yield return null;
            }
        }

        [UnityTest] public IEnumerator OneOreSurvivesAndPaysAgainOnLaterStrokes()
        {
            var model=new FactoryModel();model.AddOre(_=>true);
            var line=new FactoryPhysics();
            var events=new HashSet<(int,int)>();
            OreBody original=null;
            line.Crushed+=e=>{
                Assert.That(events.Add((e.Id,e.StrokeId)),Is.True);
                Assert.That(original,Is.Not.Null);
                Assert.That(e.Id,Is.EqualTo(original.Id));
                Assert.That(original.Compression,Is.LessThan(1));
                Assert.That(FactoryPhysics.ContactY(e.Position)-(line.RamY+FactoryPhysics.PressHeight*.5f),
                    Is.InRange(-.001f,FactoryPhysics.Skin+FactoryPhysics.ContactTolerance+.001f));
                model.CreditCrush(e.Tier);
            };
            try
            {
                yield return RunFor(line,2);
                Assert.That(line.Active.Count,Is.Zero);Assert.That(model.State.cash,Is.Zero);
                Assert.That(line.TryAddOre(0),Is.True);
                original=line.Active[0];
                Vector2 initial=original.PositionPixels;
                yield return RunFor(line,.16f);
                Assert.That(model.State.cash,Is.Zero);
                Assert.That(Vector2.Distance(initial,original.PositionPixels),Is.GreaterThan(.1f));
                yield return RunFor(line,10);
                Assert.That(events.Count,Is.GreaterThanOrEqualTo(3));
                Assert.That(model.State.cash,Is.EqualTo(events.Count*10));
                Assert.That(line.Active.Count,Is.EqualTo(1));
                Assert.That(line.Active[0],Is.SameAs(original));
                Assert.That(original.Hits,Is.EqualTo(events.Count));
                Assert.That(original.Arrived,Is.True);
                Assert.That(original.PositionPixels.y,Is.LessThanOrEqualTo(FactoryPhysics.FloorY+1));
                Assert.That(line.MaximumVisibleOverlap,Is.LessThanOrEqualTo(.15f));
            }
            finally{line.Dispose();}
            yield return null;
        }

        [UnityTest] public IEnumerator RapidPaidAddsOnlyCreateOwnedOresAndMergeUpdatesBodyCount()
        {
            var state=new FactoryState{started=true,cash=10000};
            state.ores[0]=1;
            var model=new FactoryModel(state);var line=new FactoryPhysics();
            try
            {
                line.RestoreInventory(state.ores);
                for(int i=0;i<6;i++)
                {
                    Assert.That(line.CanAdd,Is.True);
                    Assert.That(model.AddOre(_=>true),Is.EqualTo(AddOreResult.Purchased));
                    Assert.That(line.TryAddOre(0),Is.True);
                    Assert.That(line.Active.Count,Is.EqualTo(model.OreCount));
                }
                var originals=new HashSet<int>();foreach(var ore in line.Active)originals.Add(ore.Id);
                int events=0;line.Crushed+=e=>{events++;model.CreditCrush(e.Tier);};
                yield return RunFor(line,18);
                Assert.That(events,Is.GreaterThan(6));
                Assert.That(line.Active.Count,Is.EqualTo(7));
                foreach(var ore in line.Active)Assert.That(originals.Contains(ore.Id),Is.True);
                Assert.That(line.OreContacts,Is.GreaterThan(0));
                Assert.That(model.Merge(),Is.True);Assert.That(line.TryMerge(0),Is.True);
                Assert.That(line.Active.Count,Is.EqualTo(model.OreCount));
                int tierOne=0;foreach(var ore in line.Active)if(ore.Tier==1)tierOne++;
                Assert.That(tierOne,Is.EqualTo(1));
            }
            finally{line.Dispose();}
            yield return null;
        }

        [UnityTest] public IEnumerator FullChamberAtFastestSpeedKeepsWorkingWithoutJamOrDuplication()
        {
            var model=new FactoryModel(new FactoryState{started=true,ores=new[]{20,0,0,0,0,0,0,0,0,0}});
            var line=new FactoryPhysics();
            var contacts=new HashSet<(int,int)>();var hitIds=new HashSet<int>();
            line.Crushed+=e=>{Assert.That(contacts.Add((e.Id,e.StrokeId)),Is.True);hitIds.Add(e.Id);model.CreditCrush(e.Tier);};
            try
            {
                line.RestoreInventory(model.State.ores);
                Assert.That(line.Active.Count,Is.EqualTo(20));Assert.That(line.CanAdd,Is.False);
                Assert.That(line.TryAddOre(0),Is.False);
                yield return RunFor(line,12,.32f);
                int first=contacts.Count;
                Assert.That(first,Is.GreaterThan(20));
                yield return RunFor(line,12,.32f);
                Assert.That(contacts.Count,Is.GreaterThan(first+20));
                Assert.That(hitIds.Count,Is.EqualTo(20));
                Assert.That(line.Active.Count,Is.EqualTo(20));
                Assert.That(model.State.cash,Is.EqualTo(contacts.Count*10));
                Assert.That(line.MaximumVisibleOverlap,Is.LessThanOrEqualTo(.15f));
            }
            finally{line.Dispose();}
            yield return null;
        }

        [UnityTest] public IEnumerator RestartsRestoreOnlyOwnedOresAndDoNotGrantStarterAgain()
        {
            string path=Path.Combine(Application.temporaryCachePath,"ore-test-"+Guid.NewGuid().ToString("N"));
            var line=new FactoryPhysics();
            try
            {
                var save=new FactorySave(path);var model=new FactoryModel(save.Load());
                Assert.That(model.AddOre(save.Save),Is.EqualTo(AddOreResult.FreeGranted));
                Assert.That(line.TryAddOre(0),Is.True);
                for(int i=0;i<20;i++)Assert.That(model.AddOre(save.Save),Is.EqualTo(AddOreResult.Rejected));
                Assert.That(line.Active.Count,Is.EqualTo(1));
                // Reopen using the actual persisted data before any press occurs.
                var reopenedSave=new FactorySave(path);var reopened=new FactoryModel(reopenedSave.Load());
                Assert.That(reopened.State.started,Is.True);
                Assert.That(reopened.OreCount,Is.EqualTo(1));
                Assert.That(reopened.AddOre(reopenedSave.Save),Is.EqualTo(AddOreResult.Rejected));
                Assert.That(reopened.State.cash,Is.Zero);
                var restored=new FactoryPhysics();
                try
                {
                    restored.RestoreInventory(reopened.State.ores);
                    Assert.That(restored.Active.Count,Is.EqualTo(1));Assert.That(reopened.State.cash,Is.Zero);
                    restored.Crushed+=e=>reopened.CreditCrush(e.Tier);
                    yield return RunFor(restored,6);
                    Assert.That(reopened.State.cash,Is.GreaterThan(10));
                    Assert.That(restored.Active.Count,Is.EqualTo(1));
                }
                finally{restored.Dispose();}
            }
            finally{line.Dispose();if(Directory.Exists(path))Directory.Delete(path,true);}
            yield return null;
        }

        [Test] public void GeometryLeavesRoomForAllOwnedOresAndStopsAtCircleSurface()
        {
            Assert.That(Vector2.Distance(FactoryPhysics.FeedStart,FactoryPhysics.FeedEnd),Is.LessThan(32));
            Assert.That(FactoryPhysics.PressLeft-FactoryPhysics.FeedEnd.x,Is.GreaterThanOrEqualTo(30));
            Assert.That(FactoryPhysics.GuideEnd,Is.EqualTo(FactoryPhysics.ReceiverStart));
            for(int i=1;i<FactoryPhysics.Capacity;i++)
                Assert.That(FactoryPhysics.TargetX(i,FactoryPhysics.Capacity)-FactoryPhysics.TargetX(i-1,FactoryPhysics.Capacity),Is.GreaterThan(FactoryPhysics.OreDiameter));
            var p=new Vector2(FactoryPhysics.PressLeft-FactoryPhysics.Radius*.5f,140);
            Assert.That(FactoryPhysics.ContactY(p),Is.EqualTo(140-Mathf.Sqrt(FactoryPhysics.Radius*FactoryPhysics.Radius*.75f)).Within(.001f));
            Assert.That(FactoryPhysics.ContactY(new Vector2(FactoryPhysics.PressCenterX,140)),Is.EqualTo(140-FactoryPhysics.Radius));
        }
    }
}
