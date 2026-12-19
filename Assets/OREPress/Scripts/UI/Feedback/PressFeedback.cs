using System;
using System.Collections.Generic;
using UnityEngine;
using OrePress.Domain;
using OrePress.Physics;

namespace OrePress.Presentation
{
    // One batch -> one credited amount per ore and one monophonic sound.
    // Per-ore display records use actual credited money, not a second payment.
    public sealed class PressFeedback : IDisposable
    {
        public const int SampleRate=24000;
        public const float StrikeDuration=.135f;
        public const float CoinAmplitude=.027f;
        public const float PressAmplitude=.55f;
        readonly AudioSource source;
        readonly AudioClip strikeClip, addClip, mergeClip;
        public int LastStrokeId {get;private set;}=-1;
        public int AcceptedStrikes {get;private set;}
        public int StrikePlays {get;private set;}
        public long Total {get;private set;}
        public Vector2 Position {get;private set;}
        public readonly struct OreCredit
        {
            public readonly int Id,Tier;
            public readonly Vector2 Position;
            public readonly long Amount;
            public OreCredit(int id,int tier,Vector2 position,long amount)
            {Id=id;Tier=tier;Position=position;Amount=amount;}
        }
        readonly List<OreCredit> credits=new List<OreCredit>(FactoryPhysics.Capacity);
        public IReadOnlyList<OreCredit> Credits=>credits;
        public AudioClip StrikeClip=>strikeClip;

        public PressFeedback(AudioSource audio)
        {
            source=audio!=null?audio:throw new ArgumentNullException(nameof(audio));
            source.playOnAwake=false;source.loop=false;source.spatialBlend=0;
            strikeClip=CreateClip("ORE Press - thump and quiet coin",true);
            addClip=CreateClip("ORE Press - ore placement",false);
            var samples=BuildMergeSamples();
            mergeClip=AudioClip.Create("ORE Press - merge",samples.Length,1,SampleRate,false);
            mergeClip.SetData(samples,0);
        }
        public bool Apply(FactoryPhysics.PressImpact impact,FactoryModel model)
        {
            if(impact==null||model==null||impact.Hits.Count==0||impact.StrokeId<=LastStrokeId)return false;
            // Commit once before notifying/playing; duplicate event delivery cannot
            // pay or play again. The model still owns each ore's balance calculation.
            LastStrokeId=impact.StrokeId;AcceptedStrikes++;
            long before=model.State.cash;
            credits.Clear();
            foreach(var hit in impact.Hits)
            {
                long credited=model.CreditCrush(hit.Tier);
                credits.Add(new OreCredit(hit.Id,hit.Tier,hit.Position,credited));
            }
            Total=model.State.cash-before;
            Position=impact.Position;
            if(model.State.sound)
            {
                // One exclusive voice, with a slightly lower pitch for a heavier
                // batch. No additional impact/coin clips or per-ore volume boost.
                PlayExclusive(strikeClip,.86f,Mathf.Lerp(1.04f,.93f,
                    Mathf.Clamp01((impact.Hits.Count-1)/8f)));
                StrikePlays++;
            }
            return true;
        }
        public void PlayAdd(bool sound)
        {
            // The press has priority. A successful placement gets a quiet click only
            // if the channel is free; it cannot interrupt a strike or add another voice.
            if(sound&&source!=null&&!source.isPlaying)PlayExclusive(addClip,.48f);
        }
        public void PlayMerge(bool sound)=>TryPlayMerge(sound);
        public bool TryPlayMerge(bool sound)
        {
            if(!sound||source==null)return true;
            if(source.isPlaying)return false;
            PlayExclusive(mergeClip,.42f);return true;
        }
        void PlayExclusive(AudioClip clip,float volume,float pitch=1f)
        {
            if(source==null)return;
            source.Stop();
            source.clip=clip;source.volume=volume;source.pitch=pitch;source.loop=false;
            source.Play();
        }
        public void Stop(){if(source!=null)source.Stop();}
        static AudioClip CreateClip(string name,bool strike)
        {
            float[] samples=BuildSamples(strike);
            var clip=AudioClip.Create(name,samples.Length,1,SampleRate,false);
            clip.SetData(samples,0);return clip;
        }
        // Original synthesis. A weighted falling-frequency knock and a short steel snap
        // dominate. The coin tail is about 21 dB below its former .31 coefficient
        // and is baked in once; no separate overlapping coin AudioSource exists.
        public static float[] BuildSamples(bool strike)
        {
            float duration=strike?StrikeDuration:.052f;
            var samples=new float[Mathf.CeilToInt(SampleRate*duration)];
            var random=new System.Random(strike?819:218);
            float tau=2*Mathf.PI;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)SampleRate;
                float noise=(float)(random.NextDouble()*2-1);
                float fade=Mathf.Clamp01(t/.0015f)*Mathf.Clamp01((duration-t)/.012f);
                float value;
                if(strike)
                {
                    float phase=tau*(66*t+64*(1-Mathf.Exp(-t*45))/45);
                    float thump=PressAmplitude*Mathf.Sin(phase)*Mathf.Exp(-t*42);
                    float steel=.21f*Mathf.Sin(tau*486*t)*Mathf.Exp(-t*70)
                        +.10f*Mathf.Sin(tau*1210*t)*Mathf.Exp(-t*105)
                        +.16f*noise*Mathf.Exp(-t*180);
                    float c=t-.016f;
                    float coin=c>=0?CoinAmplitude*(Mathf.Sin(tau*1510*c)+.48f*Mathf.Sin(tau*2180*c))
                        *Mathf.Clamp01(c/.003f)*Mathf.Exp(-c*47):0;
                    value=thump+steel+coin;
                }
                else
                    value=.22f*Mathf.Sin(tau*230*t)*Mathf.Exp(-t*82)+.07f*noise*Mathf.Exp(-t*155);
                samples[i]=Mathf.Clamp(value*fade,-.96f,.96f);
            }
            return samples;
        }
        public static float[] BuildMergeSamples()
        {
            const float duration=.18f;
            var samples=new float[Mathf.CeilToInt(SampleRate*duration)];
            const float noteDelay=.045f;
            float tau=2*Mathf.PI;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)SampleRate;
                float fade=Mathf.Clamp01(t/.0025f)*Mathf.Clamp01((duration-t)/.015f);
                float snap=.18f*Mathf.Sin(tau*320*t)*Mathf.Exp(-t*90);
                float lower=.24f*Mathf.Sin(tau*523.25f*t)*Mathf.Exp(-t*22);
                float bell=.10f*Mathf.Sin(tau*1312*t)*Mathf.Exp(-t*43);
                float c=t-noteDelay;
                float upper=c>=0?Mathf.Clamp01(c/.003f)*Mathf.Exp(-c*24)*
                    (.24f*Mathf.Sin(tau*783.99f*c)+.09f*Mathf.Sin(tau*1567.98f*c)):0;
                samples[i]=Mathf.Clamp((snap+lower+bell+upper)*fade,-.92f,.92f);
            }
            return samples;
        }
        public void Dispose()
        {
            Stop();if(source!=null&&(source.clip==strikeClip||source.clip==addClip||source.clip==mergeClip))source.clip=null;
            if(strikeClip!=null)UnityEngine.Object.Destroy(strikeClip);
            if(addClip!=null)UnityEngine.Object.Destroy(addClip);
            if(mergeClip!=null)UnityEngine.Object.Destroy(mergeClip);
        }
    }
}
