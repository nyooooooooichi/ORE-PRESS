using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using OrePress.Domain;
using OrePress.Physics;
using OrePress.Presentation;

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

        [Test] public void IndustrialArtResourcesKeepPixelSamplingAndGlyphCoverage()
        {
            var forgeFont=Resources.Load<Font>("OrePressArt/forge_pixel");
            Assert.That(forgeFont,Is.Not.Null);
            foreach(char c in "ADD ORE · FREE $15 STAGE 1 CLEAR +$1 SHOP · LOCKED Need 2 matching ores •")
                Assert.That(forgeFont.HasCharacter(c),Is.True,"Missing glyph: "+c);
            using(var art=new FactoryArt())
            {
                foreach(string key in new[]{"forgeBackdrop","forgeRail","forgeWall","forgeRam","forgeBed","ore0","belt"})
                    Assert.That(art.Get(key).texture.filterMode,Is.EqualTo(FilterMode.Point),key);
                Assert.That(art.Get("forgeRam").rect.size,Is.EqualTo(new Vector2(158,27)));
                Assert.That(art.Get("forgeBackdrop").rect.size,Is.EqualTo(new Vector2(180,320)));
            }
        }

        [Test] public void MergeVisualReceiptMatchesRealBodiesAndDoesNotPay()
        {
            var line=new FactoryPhysics();
            try
            {
                line.RestoreInventory(new[]{2,0,0,0,0,0,0,0,0,0});
                int hits=0;line.Crushed+=_=>hits++;
                var a=line.Active[0];var b=line.Active[1];
                Vector2 first=a.PositionPixels,second=b.PositionPixels;
                int consumedId=b.Id;
                Assert.That(line.TryMerge(0,out int resultId,out var visual),Is.True);
                Assert.That(resultId,Is.EqualTo(a.Id));
                Assert.That(visual.ConsumedId,Is.EqualTo(consumedId));
                Assert.That(visual.ResultOrigin,Is.EqualTo(first));
                Assert.That(visual.ConsumedOrigin,Is.EqualTo(second));
                Assert.That(visual.SourceTier,Is.Zero);
                Assert.That(line.Active.Count,Is.EqualTo(1));
                Assert.That(line.Active[0],Is.SameAs(a));
                Assert.That(a.Tier,Is.EqualTo(1));
                Assert.That(a.PositionPixels,Is.EqualTo(first));
                Assert.That(hits,Is.Zero);
                Assert.That(line.TryMerge(0,out _,out _),Is.False);
            }
            finally{line.Dispose();}
        }
        [Test] public void MergeGatherConvergesAndBurstFadesAtExactEndpoints()
        {
            Vector2 start=new Vector2(16,60),destination=new Vector2(196,194);
            Assert.That(PressVisuals.MergeSourcePosition(start,destination,0),Is.EqualTo(start));
            Assert.That(PressVisuals.MergeSourcePosition(start,destination,PressVisuals.MergeGatherSeconds),Is.EqualTo(destination));
            float last=0;
            for(int i=0;i<=20;i++)
            {
                float t=PressVisuals.MergeGatherFraction(PressVisuals.MergeGatherSeconds*i/20f);
                Assert.That(t,Is.InRange(last,1f));last=t;
            }
            Assert.That(PressVisuals.MergeFlash(0),Is.Zero);
            Assert.That(PressVisuals.MergeFlash(PressVisuals.MergeGatherSeconds),Is.EqualTo(1f));
            Assert.That(PressVisuals.MergeFlash(PressVisuals.MergeVisualSeconds),Is.Zero);
            Assert.That(PressVisuals.MergeBurstRadius(PressVisuals.MergeVisualSeconds),
                Is.GreaterThan(PressVisuals.MergeBurstRadius(PressVisuals.MergeGatherSeconds)));
            var samples=PressFeedback.BuildMergeSamples();
            Assert.That(samples.Length,Is.EqualTo(Mathf.CeilToInt(PressFeedback.SampleRate*.18f)));
            foreach(float sample in samples)Assert.That(sample,Is.InRange(-.92f,.92f));
        }

        [UnityTest] public IEnumerator OneOreSurvivesAndPaysAgainOnLaterStrokes()
        {
            var model=new FactoryModel();model.AddOre(_=>true);
            var line=new FactoryPhysics();
            var events=new HashSet<(int,int)>();
            OreBody original=null;
            var audioGo=new GameObject("Single ore test audio",typeof(AudioSource));
            var source=audioGo.GetComponent<AudioSource>();
            var feedback=new PressFeedback(source);
            line.Crushed+=batch=>{
                Assert.That(batch.Hits.Count,Is.EqualTo(1));
                var e=batch.Hits[0];
                Assert.That(events.Add((e.Id,e.StrokeId)),Is.True);
                Assert.That(original,Is.Not.Null);
                Assert.That(e.Id,Is.EqualTo(original.Id));
                Assert.That(original.Compression,Is.EqualTo(OreBody.ContactCompression).Within(.001f));
                Assert.That(FactoryPhysics.ContactY(batch.AnchorPosition)-(line.RamY+FactoryPhysics.PressHeight*.5f),
                    Is.InRange(-.001f,FactoryPhysics.Skin+FactoryPhysics.ContactTolerance+.001f));
                Assert.That(feedback.Apply(batch,model),Is.True);
                Assert.That(feedback.Total,Is.EqualTo(1));
                Assert.That(feedback.Credits.Count,Is.EqualTo(1));
                Assert.That(feedback.Credits[0].Id,Is.EqualTo(e.Id));
                Assert.That(feedback.Credits[0].Position,Is.EqualTo(e.Position));
                Assert.That(feedback.Credits[0].Amount,Is.EqualTo(1));
                Assert.That(feedback.Apply(batch,model),Is.False);
                Assert.That(source.clip,Is.SameAs(feedback.StrikeClip));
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
                Assert.That(model.State.cash,Is.EqualTo(events.Count));
                Assert.That(line.Active.Count,Is.EqualTo(1));
                Assert.That(line.Active[0],Is.SameAs(original));
                Assert.That(original.Hits,Is.EqualTo(events.Count));
                Assert.That(feedback.StrikePlays,Is.EqualTo(events.Count));
                Assert.That(feedback.AcceptedStrikes,Is.EqualTo(events.Count));
                Assert.That(original.Arrived,Is.True);
                Assert.That(original.PositionPixels.y,Is.LessThanOrEqualTo(FactoryPhysics.FloorY+1));
                Assert.That(line.MaximumVisibleOverlap,Is.LessThanOrEqualTo(.15f));
            }
            finally{feedback.Dispose();UnityEngine.Object.Destroy(audioGo);line.Dispose();}
            yield return null;
        }

        [UnityTest] public IEnumerator ReboundMovesTheSameOreAndDoesNotPayOnRelease()
        {
            var line=new FactoryPhysics();float cycle=(float)FactoryBalance.CycleSeconds(0);
            try
            {
                line.RestoreInventory(new[]{1,0,0,0,0,0,0,0,0,0});
                var ore=line.Active[0];int hits=0;
                line.Crushed+=batch=>hits++;
                for(int tick=0;tick<360&&hits==0;tick++)
                    line.Advance(FactoryPhysics.FixedStep,cycle);
                Assert.That(hits,Is.EqualTo(1));
                Vector2 impact=ore.PositionPixels;
                float hop=0,roll=0,deepest=1;
                for(int tick=0;tick<180&&hits==1;tick++)
                {
                    line.Advance(FactoryPhysics.FixedStep,cycle);
                    if(hits!=1)break;
                    deepest=Mathf.Min(deepest,ore.Compression);
                    if(ore.Compression<.999f)
                        Assert.That(ore.PositionPixels.y,Is.GreaterThanOrEqualTo(impact.y-2));
                    else
                    {
                        hop=Mathf.Max(hop,impact.y-ore.PositionPixels.y);
                        roll=Mathf.Max(roll,Mathf.Abs(ore.PositionPixels.x-impact.x));
                    }
                    Assert.That(ore.Hits,Is.EqualTo(1));
                    if(tick%30==0)yield return null;
                }
                Assert.That(deepest,Is.EqualTo(OreBody.MinimumCompression).Within(.001f));
                Assert.That(hop,Is.GreaterThan(20f));
                Assert.That(roll,Is.GreaterThan(12f));
                Assert.That(hits,Is.EqualTo(2));
                Assert.That(line.Active.Count,Is.EqualTo(1));
                Assert.That(line.Active[0],Is.SameAs(ore));
                Assert.That(line.MaximumVisibleOverlap,Is.LessThanOrEqualTo(.15f));
            }
            finally{line.Dispose();}
            yield return null;
        }

        [Test] public void ReboundScalesWithDensityAndSpeedAndTurnsAwayFromEdges()
        {
            var slow=FactoryPhysics.PlanRebound(180,1,1,1,1.25f,.075f);
            var fast=FactoryPhysics.PlanRebound(180,1,1,1,.24f,.04f);
            var dense=FactoryPhysics.PlanRebound(180,1,1,20,1.25f,.075f);
            Assert.That(slow.IdealHeight,Is.InRange(30f,35f));
            Assert.That(fast.IdealHeight,Is.GreaterThan(4f));
            Assert.That(fast.IdealHeight,Is.LessThan(slow.IdealHeight));
            Assert.That(dense.IdealHeight,Is.InRange(10f,18f));
            Assert.That(fast.GravityScale,Is.LessThanOrEqualTo(18f));
            Assert.That(FactoryPhysics.ReboundVelocity(180,1,2,1,1.25f,.105f).x,Is.LessThan(0));
            Assert.That(FactoryPhysics.ReboundVelocity(65,1,2,1,1.25f,.105f).x,Is.GreaterThan(0));
            Assert.That(FactoryPhysics.ReboundVelocity(289,1,1,1,1.25f,.105f).x,Is.LessThan(0));
            Assert.That(PressVisuals.ImpactShake(0).magnitude,Is.LessThanOrEqualTo(2f));
            Assert.That(PressVisuals.ImpactShake(.10f),Is.EqualTo(Vector2.zero));
        }

        [UnityTest] public IEnumerator FastestPressStillGivesAVisibleHop()
        {
            var line=new FactoryPhysics();
            try
            {
                line.RestoreInventory(new[]{1,0,0,0,0,0,0,0,0,0});
                var ore=line.Active[0];int hits=0;float hop=0;
                float cycle=(float)FactoryBalance.CycleSeconds(FactoryBalance.MaxSpeed);
                line.Crushed+=batch=>hits++;
                for(int tick=0;tick<360;tick++)
                {
                    line.Advance(FactoryPhysics.FixedStep,cycle);
                    if(hits>0&&ore.Compression>.999f)
                        hop=Mathf.Max(hop,FactoryPhysics.FloorY-FactoryPhysics.Radius-ore.PositionPixels.y);
                    if(tick%60==0)yield return null;
                }
                Assert.That(hop,Is.GreaterThan(3f));
                Assert.That(hits,Is.GreaterThan(5));
                Assert.That(line.Active.Count,Is.EqualTo(1));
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
                int events=0;line.Crushed+=batch=>{foreach(var e in batch.Hits){events++;model.CreditCrush(e.Tier);}};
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
            var audioGo=new GameObject("Rapid press audio",typeof(AudioSource));
            var source=audioGo.GetComponent<AudioSource>();var feedback=new PressFeedback(source);
            int batches=0,audibleBatches=0;
            line.Crushed+=batch=>{
                batches++;if(model.State.sound)audibleBatches++;long expected=0;
                int eligible=0;
                foreach(var ore in line.Active)
                {
                    var p=ore.PositionPixels;
                    if(ore.Arrived&&p.x>=FactoryPhysics.ReceiverStart.x&&p.x<=FactoryPhysics.ReceiverEnd.x&&
                        p.y>=FactoryPhysics.PressHomeY+FactoryPhysics.PressHeight*.5f+FactoryPhysics.Radius&&
                        p.y<=FactoryPhysics.FloorY+1&&!float.IsPositiveInfinity(FactoryPhysics.ContactY(p)))eligible++;
                }
                Assert.That(batch.Hits.Count,Is.EqualTo(eligible));
                foreach(var e in batch.Hits)
                {
                    Assert.That(contacts.Add((e.Id,e.StrokeId)),Is.True);
                    hitIds.Add(e.Id);expected+=FactoryBalance.OreValue(e.Tier);
                }
                Assert.That(feedback.Apply(batch,model),Is.True);
                Assert.That(feedback.Total,Is.EqualTo(expected));
                Assert.That(feedback.StrikePlays,Is.EqualTo(audibleBatches));
                Assert.That(source.clip,Is.SameAs(feedback.StrikeClip));
                Assert.That(source.loop,Is.False);
            };
            try
            {
                line.RestoreInventory(model.State.ores);
                Assert.That(line.Active.Count,Is.EqualTo(20));Assert.That(line.CanAdd,Is.False);
                Assert.That(line.TryAddOre(0),Is.False);
                yield return RunFor(line,12,(float)FactoryBalance.CycleSeconds(FactoryBalance.MaxSpeed));
                int first=contacts.Count;
                Assert.That(first,Is.GreaterThan(20));
                yield return RunFor(line,12,(float)FactoryBalance.CycleSeconds(FactoryBalance.MaxSpeed));
                Assert.That(contacts.Count,Is.GreaterThan(first+20));
                Assert.That(hitIds.Count,Is.EqualTo(20));
                Assert.That(line.Active.Count,Is.EqualTo(20));
                Assert.That(model.State.cash,Is.EqualTo(contacts.Count));
                Assert.That(feedback.AcceptedStrikes,Is.EqualTo(batches));
                Assert.That(feedback.StrikePlays,Is.EqualTo(audibleBatches));
                int played=feedback.StrikePlays;long beforeMute=model.State.cash;
                model.State.sound=false;feedback.Stop();
                yield return RunFor(line,2,(float)FactoryBalance.CycleSeconds(FactoryBalance.MaxSpeed));
                Assert.That(model.State.cash,Is.GreaterThan(beforeMute));
                Assert.That(feedback.StrikePlays,Is.EqualTo(played));
                Assert.That(audioGo.GetComponents<AudioSource>().Length,Is.EqualTo(1));
                Assert.That(line.MaximumVisibleOverlap,Is.LessThanOrEqualTo(.15f));
            }
            finally{feedback.Dispose();UnityEngine.Object.Destroy(audioGo);line.Dispose();}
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
                    restored.Crushed+=batch=>{foreach(var e in batch.Hits)reopened.CreditCrush(e.Tier);};
                    yield return RunFor(restored,6);
                    Assert.That(reopened.State.cash,Is.GreaterThan(1));
                    Assert.That(restored.Active.Count,Is.EqualTo(1));
                }
                finally{restored.Dispose();}
            }
            finally{line.Dispose();if(Directory.Exists(path))Directory.Delete(path,true);}
            yield return null;
        }

        [UnityTest] public IEnumerator StackedMixedTiersPayPerOreAtItsPositionAndOneSound()
        {
            var state=new FactoryState{started=true,ores=new[]{2,1,1,0,0,0,0,0,0,0}};
            var model=new FactoryModel(state);var line=new FactoryPhysics();
            var audioGo=new GameObject("Stacked ore test audio",typeof(AudioSource));
            var source=audioGo.GetComponent<AudioSource>();var feedback=new PressFeedback(source);
            try
            {
                line.RestoreInventory(model.State.ores);
                var low=line.Active[0];var outside=line.Active[1];var top=line.Active[2];var side=line.Active[3];
                float ground=FactoryPhysics.FloorY-FactoryPhysics.Radius-.08f;
                low.Body.position=FactoryPhysics.ToWorld(new Vector2(150,ground));
                top.Body.position=FactoryPhysics.ToWorld(new Vector2(150,ground-FactoryPhysics.OreDiameter-.08f));
                side.Body.position=FactoryPhysics.ToWorld(new Vector2(220,ground));
                // Keep a deliberately stacked column while the real physics solver
                // settles it vertically. The fourth ore is still outside the receiver.
                foreach(var ore in new[]{low,top,side})
                {ore.Body.linearVelocity=Vector2.zero;ore.Body.constraints=RigidbodyConstraints2D.FreezePositionX;}
                outside.Body.position=FactoryPhysics.ToWorld(new Vector2(14,60+FactoryPhysics.InletOffsetY));
                outside.Body.linearVelocity=Vector2.zero;outside.Body.constraints=RigidbodyConstraints2D.FreezeAll;
                int batches=0;
                line.Crushed+=batch=>{
                    batches++;
                    Assert.That(batch.Hits.Count,Is.EqualTo(3));
                    var ids=new HashSet<int>();foreach(var hit in batch.Hits)ids.Add(hit.Id);
                    Assert.That(ids.SetEquals(new[]{low.Id,top.Id,side.Id}),Is.True);
                    // The lower ore is a full circle diameter below the top surface,
                    // so this is a genuine stack batch, not three equal-height touches.
                    Assert.That(low.PositionPixels.y-top.PositionPixels.y,Is.GreaterThan(FactoryPhysics.OreDiameter*.7f));
                    Assert.That(low.Compression,Is.EqualTo(top.Compression).Within(.001f));
                    Assert.That(side.Compression,Is.EqualTo(top.Compression).Within(.001f));
                    Assert.That(feedback.Apply(batch,model),Is.True);
                    Assert.That(feedback.Total,Is.EqualTo(13)); // 1 + 3 + 9; excluded ore gives nothing.
                    Assert.That(feedback.Credits.Count,Is.EqualTo(3));
                    long sum=0;
                    for(int i=0;i<batch.Hits.Count;i++)
                    {
                        var hit=batch.Hits[i];var credit=feedback.Credits[i];
                        Assert.That(credit.Id,Is.EqualTo(hit.Id));
                        Assert.That(credit.Tier,Is.EqualTo(hit.Tier));
                        Assert.That(credit.Position,Is.EqualTo(hit.Position));
                        Assert.That(credit.Amount,Is.EqualTo(FactoryBalance.OreValue(hit.Tier)));
                        sum+=credit.Amount;
                    }
                    Assert.That(sum,Is.EqualTo(feedback.Total));
                    Assert.That(feedback.Apply(batch,model),Is.False);
                    Assert.That(feedback.Credits.Count,Is.EqualTo(3));
                    Assert.That(feedback.StrikePlays,Is.EqualTo(batches));
                };
                // Stop on the first hit so later natural rebound cannot invalidate the
                // deliberately stacked setup used for this assertion.
                for(int step=0;step<360&&batches==0;step++)
                {line.Advance(FactoryPhysics.FixedStep,1.25f);if(step%30==0)yield return null;}
                Assert.That(batches,Is.EqualTo(1));Assert.That(model.State.cash,Is.EqualTo(13));
                Assert.That(line.Active.Count,Is.EqualTo(4));
                Assert.That(outside.Hits,Is.Zero);
                Assert.That(source.clip,Is.SameAs(feedback.StrikeClip));
                Assert.That(feedback.StrikePlays,Is.EqualTo(1));
            }
            finally{feedback.Dispose();UnityEngine.Object.Destroy(audioGo);line.Dispose();}
            yield return null;
        }

        [UnityTest] public IEnumerator EveryPurchasedOreClearsTheLipInBursts()
        {
            foreach(int level in new[]{0,FactoryBalance.MaxSpeed})
            foreach(int stride in new[]{1,4,5,6,15,20,60})
            {
                var line=new FactoryPhysics();
                try
                {
                    var paid=new Dictionary<int,int>();
                    var paidTwice=new HashSet<int>();
                    line.Crushed+=batch=>{
                        foreach(var hit in batch.Hits)
                        {
                            paid.TryGetValue(hit.Id,out int previous);
                            paid[hit.Id]=previous+1;
                            if(previous>=1)paidTwice.Add(hit.Id);
                        }
                    };
                    for(int tick=0;tick<2400+stride*FactoryPhysics.Capacity;tick++)
                    {
                        if(tick%stride==0&&line.Active.Count<FactoryPhysics.Capacity&&line.CanAdd)
                            Assert.That(line.TryAddOre(0),Is.True);
                        line.Advance(FactoryPhysics.FixedStep,(float)FactoryBalance.CycleSeconds(level));
                        if(paidTwice.Count==FactoryPhysics.Capacity)break;
                        if(tick%120==0)yield return null;
                    }
                    Assert.That(line.Active.Count,Is.EqualTo(FactoryPhysics.Capacity));
                    Assert.That(paid.Count,Is.EqualTo(FactoryPhysics.Capacity),"Level "+level+", stride "+stride);
                    Assert.That(paidTwice.Count,Is.EqualTo(FactoryPhysics.Capacity),"Repeated hits: level "+level+", stride "+stride);
                    Assert.That(line.MaximumVisibleOverlap,Is.LessThanOrEqualTo(.15f));
                }
                finally{line.Dispose();}
                yield return null;
            }
        }

        [UnityTest] public IEnumerator EverySpeedLevelReducesTimeBetweenRealContacts()
        {
            int previous=int.MaxValue;
            for(int level=0;level<=FactoryBalance.MaxSpeed;level++)
            {
                var line=new FactoryPhysics();
                try
                {
                    line.RestoreInventory(new[]{1,0,0,0,0,0,0,0,0,0});
                    int first=-1,last=-1,tick=0,hits=0;
                    line.Crushed+=batch=>{if(first<0)first=tick;last=tick;hits++;};
                    for(;tick<1200&&hits<6;tick++)
                        line.Advance(FactoryPhysics.FixedStep,(float)FactoryBalance.CycleSeconds(level));
                    Assert.That(hits,Is.EqualTo(6));
                    Assert.That(last-first,Is.LessThan(previous),"Level "+level);
                    previous=last-first;
                }
                finally{line.Dispose();}
                yield return null;
            }
        }

        [UnityTest] public IEnumerator GradualPurchasesCanFinishStageWithoutMerging()
        {
            var line=new FactoryPhysics();
            var model=new FactoryModel();
            try
            {
                long earned=0,spent=0;
                line.Crushed+=batch=>{
                    foreach(var hit in batch.Hits)earned+=model.CreditCrush(hit.Tier);
                };
                for(int tick=0;tick<120*1800&&!model.State.stageOneCleared;tick++)
                {
                    if(model.CanBuy&&line.CanAdd)
                    {
                        long before=model.State.cash;
                        Assert.That(model.AddOre(s=>s.IsValid()),Is.Not.EqualTo(AddOreResult.Rejected));
                        Assert.That(line.TryAddOre(0),Is.True);
                        spent+=before-model.State.cash;
                    }
                    line.Advance(FactoryPhysics.FixedStep,1.25f);
                    if(tick%600==0)yield return null;
                }
                Assert.That(model.State.stageOneCleared,Is.True);
                Assert.That(model.State.pickaxe,Is.EqualTo(FactoryBalance.StageOnePickaxeReward));
                Assert.That(model.State.cash,Is.EqualTo(earned-spent));
                Assert.That(model.State.stageIncome,Is.EqualTo(earned));
                Assert.That(model.OreCount,Is.EqualTo(line.Active.Count));
                foreach(var ore in line.Active)Assert.That(ore.Hits,Is.GreaterThan(0));
            }
            finally{line.Dispose();}
            yield return null;
        }

        [UnityTest] public IEnumerator SlowFrameStillShowsTheContactAndRecoversTime()
        {
            var line=new FactoryPhysics();
            try
            {
                line.RestoreInventory(new[]{1,0,0,0,0,0,0,0,0,0});
                int strikes=0,flat=0,lastFlat=-1;
                line.Crushed+=batch=>strikes++;
                for(int i=0;i<100;i++)
                {
                    int before=strikes;
                    line.Advance(.1f,(float)FactoryBalance.CycleSeconds(FactoryBalance.MaxSpeed));
                    if(strikes>before)
                    {
                        Assert.That(strikes-before,Is.EqualTo(1));
                        Assert.That(line.Active[0].Compression,Is.LessThanOrEqualTo(OreBody.ContactCompression+.001f));
                    }
                    if(line.Active[0].Compression<=OreBody.MinimumCompression+.001f&&lastFlat!=strikes)
                    {flat++;lastFlat=strikes;}
                    if(i%20==0)yield return null;
                }
                Assert.That(strikes,Is.InRange(24,38));
                Assert.That(flat,Is.GreaterThanOrEqualTo(strikes-1));
            }
            finally{line.Dispose();}
            yield return null;
        }

        [TestCase(0f,8f)][TestCase(260f,158f)][TestCase(520f,308f)]
        public void RewardTracksImpactWithoutClipping(float center,float expected)
        {
            Assert.That(PressVisuals.RewardLeft(center,204,520),Is.EqualTo(expected));
        }

        [Test] public void SingleRewardStartsAboveItsOwnOre()
        {
            var p=new Vector2(200,300);
            var rect=PressVisuals.PlaceReward(p,42,24,520,500,new List<Rect>());
            Assert.That(rect.center.x,Is.EqualTo(p.x).Within(.001f));
            Assert.That(rect.yMax,Is.EqualTo(p.y-4).Within(.001f));
        }

        [TestCase(520,440)][TestCase(520,680)][TestCase(940,340)]
        public void CrowdedRewardLabelsNeverOverlapAndStayInsideViewport(float w,float h)
        {
            var placed=new List<Rect>();
            // Worst-case overlapping origins and mixed-value widths.
            for(int i=0;i<FactoryPhysics.Capacity;i++)
            {
                float width=32+8*(i%9);
                var anchor=new Vector2(w/2+(i%3-1)*2,h*.8f);
                var rect=PressVisuals.PlaceReward(anchor,width,26,w,h,placed);
                Assert.That(rect.xMin,Is.GreaterThanOrEqualTo(5-.001f));
                Assert.That(rect.xMax,Is.LessThanOrEqualTo(w-5+.001f));
                Assert.That(rect.yMin,Is.GreaterThanOrEqualTo(22-.001f));
                Assert.That(rect.yMax,Is.LessThanOrEqualTo(h-5+.001f));
                foreach(var other in placed)Assert.That(rect.Overlaps(other),Is.False);
                placed.Add(rect);
            }
            Assert.That(placed.Count,Is.EqualTo(FactoryPhysics.Capacity));
        }

        [Test] public void StrikeTimingAndWaveformRemainBrief()
        {
            Assert.That(FactoryPhysics.BraceSeconds(.32f),Is.InRange(.025f,.047f));
            Assert.That(FactoryPhysics.BraceSeconds(1.25f),Is.InRange(.025f,.047f));
            Assert.That(OreBody.SqueezeAt(0,.039f),Is.EqualTo(OreBody.ContactCompression).Within(.001f));
            Assert.That(OreBody.SqueezeAt(.02f,.039f),Is.InRange(OreBody.MinimumCompression,OreBody.ContactCompression));
            Assert.That(OreBody.SqueezeAt(.039f,.039f),Is.EqualTo(OreBody.MinimumCompression).Within(.001f));
            Assert.That(OreBody.CompressionAt(0),Is.EqualTo(OreBody.MinimumCompression).Within(.001f));
            Assert.That(OreBody.CompressionAt(.03f),Is.EqualTo(OreBody.MinimumCompression).Within(.001f));
            Assert.That(OreBody.CompressionAt(.09f),Is.InRange(OreBody.MinimumCompression,1f));
            Assert.That(OreBody.CompressionAt(.18f),Is.EqualTo(1f).Within(.001f));
            Assert.That(PressFeedback.StrikeDuration,Is.LessThan(.15f));
            Assert.That(PressFeedback.PressAmplitude,Is.LessThan(.64f));
            Assert.That(PressFeedback.CoinAmplitude,Is.LessThan(.035f));
            Assert.That(PressFeedback.CoinAmplitude,Is.LessThan(PressFeedback.PressAmplitude*.06f));
            var samples=PressFeedback.BuildSamples(true);
            Assert.That(samples.Length/(float)PressFeedback.SampleRate,Is.LessThan(.32f));
            float peak=0;foreach(float s in samples){Assert.That(float.IsNaN(s),Is.False);peak=Mathf.Max(peak,Mathf.Abs(s));}
            Assert.That(peak,Is.InRange(.25f,.961f));
            Assert.That(Mathf.Abs(samples[0]),Is.LessThan(.001f));
            Assert.That(Mathf.Abs(samples[samples.Length-1]),Is.LessThan(.001f));
        }

        [Test] public void GeometryLeavesRoomForAllOwnedOresAndStopsAtCircleSurface()
        {
            Assert.That(Vector2.Distance(FactoryPhysics.FeedStart,FactoryPhysics.FeedEnd),Is.LessThan(32));
            Assert.That(FactoryPhysics.PressLeft-FactoryPhysics.FeedEnd.x,Is.GreaterThanOrEqualTo(30));
            Assert.That(FactoryPhysics.PressHeight,Is.EqualTo(24));
            Assert.That(FactoryPhysics.OreDiameter,Is.EqualTo(20));
            Assert.That(FactoryPhysics.FrameHeight,Is.EqualTo(224));
            Assert.That(FactoryPhysics.FloorY-FactoryPhysics.FeedEnd.y,Is.EqualTo(59));
            Assert.That(FactoryPhysics.ShieldEnd.y-FactoryPhysics.FeedEnd.y,Is.EqualTo(-18));
            Assert.That(FactoryPhysics.GuideEnd,Is.EqualTo(FactoryPhysics.ReceiverStart));
            Assert.That(FactoryPhysics.BedRowCapacity,Is.LessThan(FactoryPhysics.Capacity));
            for(int count=1;count<=FactoryPhysics.Capacity;count++)
                for(int i=0;i<count;i++)
                {
                    var pos=FactoryPhysics.RestorePosition(i,count);
                    Assert.That(pos.x-FactoryPhysics.Radius,Is.GreaterThanOrEqualTo(FactoryPhysics.ReceiverStart.x));
                    Assert.That(pos.x+FactoryPhysics.Radius,Is.LessThanOrEqualTo(FactoryPhysics.ReceiverEnd.x));
                    Assert.That(pos.y+FactoryPhysics.Radius,Is.LessThanOrEqualTo(FactoryPhysics.FloorY));
                    for(int j=0;j<i;j++)
                        Assert.That(Vector2.Distance(pos,FactoryPhysics.RestorePosition(j,count)),Is.GreaterThan(FactoryPhysics.OreDiameter));
                }
            Assert.That(FactoryPhysics.RestorePosition(FactoryPhysics.Capacity-1,FactoryPhysics.Capacity).y,
                Is.LessThan(FactoryPhysics.RestorePosition(0,FactoryPhysics.Capacity).y));
            var p=new Vector2(FactoryPhysics.PressLeft-FactoryPhysics.Radius*.5f,140);
            Assert.That(FactoryPhysics.ContactY(p),Is.EqualTo(140-Mathf.Sqrt(FactoryPhysics.Radius*FactoryPhysics.Radius*.75f)).Within(.001f));
            Assert.That(FactoryPhysics.ContactY(new Vector2(FactoryPhysics.PressCenterX,140)),Is.EqualTo(140-FactoryPhysics.Radius));
        }
        [UnityTest] public IEnumerator MutedSingleOreTraversesBeltAndShowsGroundedCrush()
        {
            var model=new FactoryModel();model.AddOre(_=>true);model.State.sound=false;
            var line=new FactoryPhysics();
            var audioGo=new GameObject("Muted ore test audio",typeof(AudioSource));
            var feedback=new PressFeedback(audioGo.GetComponent<AudioSource>());
            try
            {
                Assert.That(line.TryAddOre(0),Is.True);
                var ore=line.Active[0];
                int hits=0;
                line.Crushed+=batch=>{
                    hits++;
                    Assert.That(batch.Hits.Count,Is.EqualTo(1));
                    Assert.That(ore.Arrived,Is.True);
                    var pose=PressVisuals.Pose(ore.PositionPixels,ore.Compression);
                    Assert.That(pose.Height,Is.EqualTo(OreBody.ContactCompression).Within(.001f));
                    Assert.That(pose.Width,Is.GreaterThan(1.08f));
                    Assert.That(pose.Bottom,Is.EqualTo(FactoryPhysics.FloorY).Within(1.5f));
                    float face=PressVisuals.HeadY(line.RamY,new[]{pose})+FactoryPhysics.PressHeight*.5f;
                    Assert.That(PressVisuals.SurfaceY(pose)-face,Is.InRange(-.001f,1.5f));
                    Assert.That(feedback.Apply(batch,model),Is.True);
                    Assert.That(feedback.StrikePlays,Is.Zero);
                };
                for(int step=0;step<720&&hits==0;step++)
                {line.Advance(FactoryPhysics.FixedStep,1.25f);if(step%30==0)yield return null;}
                Assert.That(hits,Is.EqualTo(1));
                Assert.That(model.State.cash,Is.EqualTo(1));
                float deepest=ore.Compression;
                for(int step=0;step<120&&ore.Compression<.999f;step++)
                {
                    line.Advance(FactoryPhysics.FixedStep,1.25f);
                    var pose=PressVisuals.Pose(ore.PositionPixels,ore.Compression);
                    deepest=Mathf.Min(deepest,pose.Height);
                    if(pose.Height<.999f)
                    {
                        Assert.That(pose.Bottom,Is.EqualTo(FactoryPhysics.FloorY).Within(1.5f));
                        float face=PressVisuals.HeadY(line.RamY,new[]{pose})+FactoryPhysics.PressHeight*.5f;
                        Assert.That(face,Is.LessThanOrEqualTo(PressVisuals.SurfaceY(pose)+.001f));
                    }
                    if(step%30==0)yield return null;
                }
                Assert.That(deepest,Is.EqualTo(OreBody.MinimumCompression).Within(.001f));
                Assert.That(ore.Compression,Is.EqualTo(1).Within(.001f));
                Assert.That(line.Active.Count,Is.EqualTo(1));
                Assert.That(line.Active[0],Is.SameAs(ore));
                Assert.That(hits,Is.EqualTo(1));
            }
            finally{feedback.Dispose();UnityEngine.Object.Destroy(audioGo);line.Dispose();}
            yield return null;
        }

        [Test] public void VisualSquashKeepsFloorAndStackTogetherAndHeadClear()
        {
            float r=FactoryPhysics.Radius,floor=FactoryPhysics.FloorY;
            var ground=new Vector2(150,floor-r);
            var upper=new Vector2(150,floor-r-FactoryPhysics.OreDiameter);
            var low=PressVisuals.Pose(ground,OreBody.MinimumCompression);
            var top=PressVisuals.Pose(upper,OreBody.MinimumCompression);
            Assert.That(low.Bottom,Is.EqualTo(floor).Within(.001f));
            Assert.That(top.Bottom,Is.EqualTo(low.Center.y-r*low.Height).Within(.001f));
            Assert.That(low.Width,Is.GreaterThan(1.25f));
            float ram=FactoryPhysics.ContactY(upper)-FactoryPhysics.PressHeight*.5f-FactoryPhysics.Skin;
            float face=PressVisuals.HeadY(ram,new[]{low,top})+FactoryPhysics.PressHeight*.5f;
            Assert.That(face,Is.GreaterThan(ram+FactoryPhysics.PressHeight*.5f+3f));
            Assert.That(PressVisuals.SurfaceY(top)-face,Is.InRange(0,.5f));
            var nearby=PressVisuals.Pose(new Vector2(220,floor-3*r),1);
            face=PressVisuals.HeadY(ram,new[]{low,top,nearby})+FactoryPhysics.PressHeight*.5f;
            Assert.That(face,Is.LessThanOrEqualTo(PressVisuals.SurfaceY(nearby)));
            Assert.That(PressVisuals.Pose(ground,1).Center,Is.EqualTo(ground));
        }

        [TestCase(540,840)][TestCase(540,960)][TestCase(540,1170)][TestCase(960,620)]
        public void CompactLayoutReservesLargeFactoryAndLargeAddTarget(float w,float h)
        {
            var layout=new CompactFactoryLayout(w,h);
            Assert.That(layout.FactoryY,Is.GreaterThanOrEqualTo(CompactFactoryLayout.HeaderHeight));
            Assert.That(layout.FactoryHeight,Is.GreaterThan(h*.60f));
            Assert.That(layout.FactoryY+layout.FactoryHeight,Is.LessThan(layout.AddY));
            Assert.That(layout.AddY+CompactFactoryLayout.AddHeight,Is.LessThan(layout.UpgradeY));
            Assert.That(layout.UpgradeY+CompactFactoryLayout.UpgradeHeight,Is.LessThan(layout.NavY));
            Assert.That(layout.NavY+CompactFactoryLayout.NavHeight,Is.LessThan(h));
            Assert.That(CompactFactoryLayout.AddHeight,Is.GreaterThan(CompactFactoryLayout.UpgradeHeight));
            Assert.That(layout.UpgradeWidth*2+CompactFactoryLayout.Gap,Is.EqualTo(layout.FactoryWidth).Within(.001f));
        }

    }
}
