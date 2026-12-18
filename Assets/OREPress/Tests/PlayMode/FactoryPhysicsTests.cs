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

        [UnityTest] public IEnumerator IdleAndFeedDoNotPayUntilRealPressContact()
        {
            var model=new FactoryModel();model.Start();
            var line=new FactoryPhysics();
            var ids=new HashSet<int>();
            line.Crushed+=e=>{Assert.That(ids.Add(e.Id),Is.True);model.CreditCrush(e.Tier);};
            try
            {
                yield return RunFor(line,3);
                Assert.That(line.Active.Count,Is.Zero);Assert.That(model.State.cash,Is.Zero);
                Assert.That(line.TryFeed(model.NextOreTier),Is.True);
                Assert.That(line.Active.Count,Is.EqualTo(1));Assert.That(model.State.cash,Is.Zero);
                Vector2 initial=line.Active[0].PositionPixels;
                yield return RunFor(line,.16f);
                Assert.That(line.Active.Count,Is.EqualTo(1));Assert.That(model.State.cash,Is.Zero);
                Assert.That(Vector2.Distance(initial,line.Active[0].PositionPixels),Is.GreaterThan(.1f));
                yield return RunFor(line,12);
                Assert.That(ids.Count,Is.EqualTo(1));Assert.That(model.State.cash,Is.EqualTo(10));
                Assert.That(line.Active.Count,Is.Zero);
                yield return RunFor(line,4);
                Assert.That(model.State.cash,Is.EqualTo(10));
            }
            finally{line.Dispose();}
            yield return null;
        }

        [UnityTest] public IEnumerator RapidTapsCreateDistinctBodiesAndEachPaysAtMostOnce()
        {
            var model=new FactoryModel();model.Start();var line=new FactoryPhysics();
            var ids=new HashSet<int>();
            line.Crushed+=e=>{Assert.That(ids.Add(e.Id),Is.True);model.CreditCrush(e.Tier);};
            try
            {
                for(int i=0;i<3;i++)Assert.That(line.TryFeed(0),Is.True);
                Assert.That(line.Active.Count,Is.EqualTo(3));Assert.That(model.State.cash,Is.Zero);
                yield return RunFor(line,20);
                Assert.That(ids.Count,Is.EqualTo(3));
                Assert.That(line.Active.Count,Is.Zero);
                Assert.That(model.State.cash,Is.EqualTo(30));
            }
            finally{line.Dispose();}
            yield return null;
        }

        [UnityTest] public IEnumerator DynamicOresGenerateOreToOreCollisionContacts()
        {
            var line=new FactoryPhysics();
            try
            {
                Assert.That(line.TryFeed(0),Is.True);
                Assert.That(line.TryFeed(0),Is.True);
                // Intentionally opposing velocities in an isolated test to guarantee physical contact.
                var first=line.Active[0].Body;var second=line.Active[1].Body;
                first.position=FactoryPhysics.ToWorld(new Vector2(25,70));
                second.position=FactoryPhysics.ToWorld(new Vector2(45,70));
                first.linearVelocity=Vector2.right*2;
                second.linearVelocity=Vector2.left*2;
                yield return RunFor(line,.12f);
                Assert.That(line.OreContacts,Is.GreaterThan(0));
            }
            finally{line.Dispose();}
            yield return null;
        }
    }
}
