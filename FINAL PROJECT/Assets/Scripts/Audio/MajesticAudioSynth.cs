using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Grafkom.SpaceShooter.Audio
{
    public enum MajesticSoundId
    {
        BoostIgnition,
        BoostLoop,
        EngineCruise,
        BrakeEngage,
        MissileLaunch,
        ExplosionSubBoom,
        LockProgress,
        LockComplete,
        ReloadStart,
        ReloadReady,
        WeaponSwitch,
        HitConfirm,
        HullImpact,
        EnemyLaser,
        CrystalResonance,
        DoorHydraulic,
        PowerRelay,
        ShipLaunch,
        FootstepMetal,
        UiClick,
        WarningPulse
    }

    /// <summary>
    /// Studio-grade procedural stereo synthesizer for majestic sci-fi starfighter SFX.
    /// Powers instant runtime fallbacks in SoundManager and WAV asset export in the Editor.
    /// </summary>
    public static class MajesticAudioSynth
    {
        public const int SampleRate = 44100;
        public const int Channels = 2;
        private const float TwoPi = Mathf.PI * 2f;

        public static AudioClip CreateClip(MajesticSoundId id)
        {
            float[] stereo = Synthesize(id, out int frames);
            var clip = AudioClip.Create($"SFX_{id}", frames, Channels, SampleRate, false);
            clip.SetData(stereo, 0);
            return clip;
        }

        public static string GetRecommendedFileName(MajesticSoundId id)
        {
            switch (id)
            {
                case MajesticSoundId.BoostIgnition: return "Boost_Ignition.wav";
                case MajesticSoundId.BoostLoop: return "Boost_Loop.wav";
                case MajesticSoundId.EngineCruise: return "Engine_Cruise.wav";
                case MajesticSoundId.BrakeEngage: return "Brake_Engage.wav";
                case MajesticSoundId.MissileLaunch: return "Missile_Launch.wav";
                case MajesticSoundId.ExplosionSubBoom: return "Explosion_SubBoom.wav";
                case MajesticSoundId.LockProgress: return "Lock_Progress.wav";
                case MajesticSoundId.LockComplete: return "Lock_Complete.wav";
                case MajesticSoundId.ReloadStart: return "Reload_Start.wav";
                case MajesticSoundId.ReloadReady: return "Reload_Ready.wav";
                case MajesticSoundId.WeaponSwitch: return "Weapon_Switch.wav";
                case MajesticSoundId.HitConfirm: return "Hit_Confirm.wav";
                case MajesticSoundId.HullImpact: return "Hull_Impact.wav";
                case MajesticSoundId.EnemyLaser: return "Enemy_Laser.wav";
                case MajesticSoundId.CrystalResonance: return "Crystal_Resonance.wav";
                case MajesticSoundId.DoorHydraulic: return "Door_Hydraulic.wav";
                case MajesticSoundId.PowerRelay: return "Power_Relay.wav";
                case MajesticSoundId.ShipLaunch: return "Ship_Launch.wav";
                case MajesticSoundId.FootstepMetal: return "Footstep_Metal.wav";
                case MajesticSoundId.UiClick: return "UI_Click.wav";
                case MajesticSoundId.WarningPulse: return "Warning_Pulse.wav";
                default: return $"{id}.wav";
            }
        }

        public static bool IsLoopingSound(MajesticSoundId id)
        {
            return id == MajesticSoundId.BoostLoop || id == MajesticSoundId.EngineCruise;
        }

        public static float[] Synthesize(MajesticSoundId id, out int frames)
        {
            switch (id)
            {
                case MajesticSoundId.BoostIgnition: return BuildBoostIgnition(out frames);
                case MajesticSoundId.BoostLoop: return BuildBoostLoop(out frames);
                case MajesticSoundId.EngineCruise: return BuildEngineCruise(out frames);
                case MajesticSoundId.BrakeEngage: return BuildBrakeEngage(out frames);
                case MajesticSoundId.MissileLaunch: return BuildMissileLaunch(out frames);
                case MajesticSoundId.ExplosionSubBoom: return BuildExplosionSubBoom(out frames);
                case MajesticSoundId.LockProgress: return BuildLockProgress(out frames);
                case MajesticSoundId.LockComplete: return BuildLockComplete(out frames);
                case MajesticSoundId.ReloadStart: return BuildReloadStart(out frames);
                case MajesticSoundId.ReloadReady: return BuildReloadReady(out frames);
                case MajesticSoundId.WeaponSwitch: return BuildWeaponSwitch(out frames);
                case MajesticSoundId.HitConfirm: return BuildHitConfirm(out frames);
                case MajesticSoundId.HullImpact: return BuildHullImpact(out frames);
                case MajesticSoundId.EnemyLaser: return BuildEnemyLaser(out frames);
                case MajesticSoundId.CrystalResonance: return BuildCrystalResonance(out frames);
                case MajesticSoundId.DoorHydraulic: return BuildDoorHydraulic(out frames);
                case MajesticSoundId.PowerRelay: return BuildPowerRelay(out frames);
                case MajesticSoundId.ShipLaunch: return BuildShipLaunch(out frames);
                case MajesticSoundId.FootstepMetal: return BuildFootstepMetal(out frames);
                case MajesticSoundId.UiClick: return BuildUiClick(out frames);
                case MajesticSoundId.WarningPulse: return BuildWarningPulse(out frames);
                default:
                    frames = SampleRate / 10;
                    return new float[frames * Channels];
            }
        }

        public static byte[] EncodeWavPcm16(float[] interleavedStereo)
        {
            int sampleCount = interleavedStereo.Length;
            int dataBytes = sampleCount * 2;
            using (var ms = new MemoryStream(44 + dataBytes))
            using (var bw = new BinaryWriter(ms, Encoding.ASCII))
            {
                bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataBytes);
                bw.Write(Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16); // PCM chunk size
                bw.Write((short)1); // PCM format
                bw.Write((short)Channels);
                bw.Write(SampleRate);
                bw.Write(SampleRate * Channels * 2);
                bw.Write((short)(Channels * 2));
                bw.Write((short)16);
                bw.Write(Encoding.ASCII.GetBytes("data"));
                bw.Write(dataBytes);

                for (int i = 0; i < sampleCount; i++)
                {
                    float clamped = Mathf.Clamp(interleavedStereo[i], -1f, 1f);
                    short pcm = (short)Mathf.RoundToInt(clamped * 32767f);
                    bw.Write(pcm);
                }

                return ms.ToArray();
            }
        }

        // 1. Majestic Afterburner Boost Ignition: sub-bass drop + rising fifth harmonic choir + sweeping plasma jet
        private static float[] BuildBoostIgnition(out int frames)
        {
            const float duration = 2.25f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            var rng = new FastRng(104729u);
            var noiseLpL = new StateVariableFilter();
            var noiseLpR = new StateVariableFilter();
            var choirLpL = new StateVariableFilter();
            var choirLpR = new StateVariableFilter();

            // D2, A2, D3, E3, A3 — heroic sci-fi open fifth + sus2 harmonic stack
            float[] chordFreqs = { 73.42f, 110.00f, 146.83f, 164.81f, 220.00f, 293.66f };
            float[] chordAmps = { 0.42f, 0.34f, 0.30f, 0.22f, 0.20f, 0.12f };
            double[] phasesL = new double[chordFreqs.Length];
            double[] phasesR = new double[chordFreqs.Length];
            double subPhase = 0.0;

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / duration;

                // Punchy bass kick drop in first 0.45s
                float subFreq = 36f + 104f * Mathf.Exp(-t * 11.5f);
                subPhase += TwoPi * subFreq / SampleRate;
                float subEnv = SmoothAttack(t, 0.006f) * Mathf.Exp(-t * 3.1f);
                float sub = Mathf.Sin((float)subPhase) * subEnv * 0.65f;

                // Initial plasma snap transient
                float snapEnv = Mathf.Exp(-t * 48f);
                float snap = rng.NextSigned() * snapEnv * 0.42f;

                // Rising majestic harmonic choir swell with subtle upward pitch bend
                float glide = 1f - 0.16f * Mathf.Exp(-t * 6.5f);
                float choirEnv = SmoothAttack(t, 0.055f) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Max(0f, t - 0.55f) / 1.70f), 1.6f);
                float choirCutoff = Mathf.Lerp(210f, 3900f, SmoothAttack(t, 0.38f)) * Mathf.Lerp(1f, 0.28f, Mathf.Clamp01((t - 0.65f) / 1.5f));

                float sumL = 0f;
                float sumR = 0f;
                for (int c = 0; c < chordFreqs.Length; c++)
                {
                    float detune = 1f + (c % 2 == 0 ? -0.0045f : 0.0052f);
                    float fL = chordFreqs[c] * glide * (1f - 0.0035f * detune);
                    float fR = chordFreqs[c] * glide * (1f + 0.0035f * detune);
                    phasesL[c] += TwoPi * fL / SampleRate;
                    phasesR[c] += TwoPi * fR / SampleRate;

                    float oscL = SoftSaw((float)phasesL[c]) * 0.65f + Mathf.Sin((float)phasesL[c]) * 0.35f;
                    float oscR = SoftSaw((float)phasesR[c]) * 0.65f + Mathf.Sin((float)phasesR[c]) * 0.35f;
                    sumL += oscL * chordAmps[c];
                    sumR += oscR * chordAmps[c];
                }

                float choirL = choirLpL.ProcessLP(sumL, choirCutoff, 0.32f) * choirEnv * 0.58f;
                float choirR = choirLpR.ProcessLP(sumR, choirCutoff, 0.32f) * choirEnv * 0.58f;

                // Sweeping jet thruster plasma roar
                float jetEnv = SmoothAttack(t, 0.03f) * Mathf.Pow(1f - u, 1.35f);
                float jetCutoff = 320f + 3400f * SmoothAttack(t, 0.24f) * (1f - u * 0.72f);
                float rawL = rng.NextSigned();
                float rawR = rng.NextSigned();
                float jetL = (noiseLpL.ProcessBP(rawL, jetCutoff, 0.45f) * 0.55f + noiseLpL.Low * 0.45f) * jetEnv * 0.52f;
                float jetR = (noiseLpR.ProcessBP(rawR, jetCutoff * 1.03f, 0.45f) * 0.55f + noiseLpR.Low * 0.45f) * jetEnv * 0.52f;

                buf[i * 2] = sub + snap + choirL + jetL;
                buf[i * 2 + 1] = sub + snap + choirR + jetR;
            }

            AddStereoHall(buf, frames, wet: 0.28f, feedback: 0.44f);
            FinalizeOneShot(buf, frames, ceiling: 0.88f, fadeOutSeconds: 0.08f);
            return buf;
        }

        // 2. Seamless 2.0s Sustained Afterburner Roar Loop
        private static float[] BuildBoostLoop(out int frames)
        {
            const float duration = 2.0f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            // Periodic harmonics (exact integer cycles over 2.0s => 0.5 Hz grid)
            float[] freqs = { 55.0f, 82.5f, 110.0f, 165.0f, 220.0f };
            float[] amps = { 0.34f, 0.24f, 0.22f, 0.14f, 0.08f };

            float[] noiseL = CreateSeamlessFilteredNoise(frames, 480f, 0.42f, 8821u);
            float[] noiseR = CreateSeamlessFilteredNoise(frames, 520f, 0.42f, 9949u);
            float[] rumbleL = CreateSeamlessFilteredNoise(frames, 145f, 0.25f, 4421u);
            float[] rumbleR = CreateSeamlessFilteredNoise(frames, 152f, 0.25f, 5501u);

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float pulse = 0.88f + 0.12f * Mathf.Sin(TwoPi * 1.5f * t);
                float flutter = 0.92f + 0.08f * Mathf.Sin(TwoPi * 6.0f * t);

                float harmL = 0f;
                float harmR = 0f;
                for (int h = 0; h < freqs.Length; h++)
                {
                    float phase = TwoPi * freqs[h] * t;
                    float stereoShift = h * 0.35f;
                    harmL += Mathf.Sin(phase) * amps[h];
                    harmR += Mathf.Sin(phase + stereoShift) * amps[h];
                }

                float l = harmL * 0.45f * pulse + noiseL[i] * 0.46f * flutter + rumbleL[i] * 0.55f;
                float r = harmR * 0.45f * pulse + noiseR[i] * 0.46f * flutter + rumbleR[i] * 0.55f;

                buf[i * 2] = l;
                buf[i * 2 + 1] = r;
            }

            SoftLimitBuffer(buf, 0.82f);
            return buf;
        }

        // 3. Seamless 2.0s Cruise Ion-Drive Hum Loop
        private static float[] BuildEngineCruise(out int frames)
        {
            const float duration = 2.0f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            float[] airL = CreateSeamlessFilteredNoise(frames, 240f, 0.2f, 1201u);
            float[] airR = CreateSeamlessFilteredNoise(frames, 255f, 0.2f, 2203u);

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float breath = 0.86f + 0.14f * Mathf.Sin(TwoPi * 0.5f * t);
                float turbine = 0.94f + 0.06f * Mathf.Sin(TwoPi * 3.0f * t);

                float f55 = Mathf.Sin(TwoPi * 55.0f * t) * 0.44f;
                float f82 = Mathf.Sin(TwoPi * 82.5f * t + 0.2f) * 0.22f;
                float f110L = Mathf.Sin(TwoPi * 110.0f * t) * 0.18f;
                float f110R = Mathf.Sin(TwoPi * 110.0f * t + 0.45f) * 0.18f;
                float f220 = Mathf.Sin(TwoPi * 220.0f * t) * 0.06f;

                buf[i * 2] = (f55 + f82 + f110L + f220) * breath * turbine * 0.52f + airL[i] * 0.22f;
                buf[i * 2 + 1] = (f55 + f82 + f110R + f220) * breath * turbine * 0.52f + airR[i] * 0.22f;
            }

            SoftLimitBuffer(buf, 0.72f);
            return buf;
        }

        // 4. Reverse Thruster / Airbrake Engage
        private static float[] BuildBrakeEngage(out int frames)
        {
            const float duration = 0.85f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            var rng = new FastRng(31415u);
            var bpL = new StateVariableFilter();
            var bpR = new StateVariableFilter();
            double phase = 0.0;

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float env = SmoothAttack(t, 0.015f) * Mathf.Exp(-t * 3.8f);
                float freq = 58f + 195f * Mathf.Exp(-t * 5.2f);
                phase += TwoPi * freq / SampleRate;
                float turbine = (Mathf.Sin((float)phase) * 0.7f + Mathf.Sin((float)(phase * 1.5)) * 0.3f) * env * 0.38f;

                float cutoff = Mathf.Lerp(2600f, 380f, t / duration);
                float hissL = bpL.ProcessBP(rng.NextSigned(), cutoff, 0.4f) * env * 0.48f;
                float hissR = bpR.ProcessBP(rng.NextSigned(), cutoff * 1.07f, 0.4f) * env * 0.48f;

                buf[i * 2] = turbine + hissL;
                buf[i * 2 + 1] = turbine + hissR;
            }

            FinalizeOneShot(buf, frames, 0.80f, 0.06f);
            return buf;
        }

        // 5. Cinematic Homing Missile Launch
        private static float[] BuildMissileLaunch(out int frames)
        {
            const float duration = 1.35f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            var rng = new FastRng(7717u);
            var svfL = new StateVariableFilter();
            var svfR = new StateVariableFilter();
            double thumpPhase = 0.0;

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / duration;

                // Bay rail mechanical clack at start
                float rail = t < 0.045f ? Mathf.Sin(TwoPi * 720f * t) * Mathf.Exp(-t * 95f) * 0.38f : 0f;

                // Rocket motor ignition punch
                float thumpFreq = 40f + 95f * Mathf.Exp(-t * 14f);
                thumpPhase += TwoPi * thumpFreq / SampleRate;
                float thump = Mathf.Sin((float)thumpPhase) * Mathf.Exp(-t * 5.5f) * 0.6f;

                // Sweeping Doppler rocket exhaust roar
                float rocketEnv = SmoothAttack(t, 0.02f) * Mathf.Pow(1f - u, 1.55f);
                float cutoff = Mathf.Lerp(3300f, 460f, Mathf.Pow(u, 0.65f));
                float nL = svfL.ProcessBP(rng.NextSigned(), cutoff, 0.38f) * 0.6f + svfL.Low * 0.4f;
                float nR = svfR.ProcessBP(rng.NextSigned(), cutoff * 1.06f, 0.38f) * 0.6f + svfR.Low * 0.4f;

                buf[i * 2] = rail + thump + nL * rocketEnv * 0.68f;
                buf[i * 2 + 1] = rail + thump + nR * rocketEnv * 0.68f;
            }

            AddStereoHall(buf, frames, wet: 0.22f, feedback: 0.35f);
            FinalizeOneShot(buf, frames, 0.88f, 0.07f);
            return buf;
        }

        // 6. Deep Cosmic Explosion Sub-Shockwave
        private static float[] BuildExplosionSubBoom(out int frames)
        {
            const float duration = 1.90f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            var rng = new FastRng(918273u);
            var lpL = new StateVariableFilter();
            var lpR = new StateVariableFilter();
            double subPhase = 0.0;

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / duration;

                float subFreq = 22f + 78f * Mathf.Exp(-t * 9f);
                subPhase += TwoPi * subFreq / SampleRate;
                float sub = Mathf.Sin((float)subPhase) * SmoothAttack(t, 0.005f) * Mathf.Exp(-t * 2.2f) * 0.78f;

                float blastEnv = SmoothAttack(t, 0.008f) * Mathf.Pow(1f - u, 1.9f);
                float cutoff = Mathf.Lerp(1600f, 110f, Mathf.Pow(u, 0.5f));
                float crackle = 0.78f + 0.22f * Mathf.Sin(TwoPi * 19f * t);

                float rumbleL = lpL.ProcessLP(rng.NextSigned(), cutoff, 0.35f) * blastEnv * crackle * 0.62f;
                float rumbleR = lpR.ProcessLP(rng.NextSigned(), cutoff * 0.96f, 0.35f) * blastEnv * crackle * 0.62f;

                buf[i * 2] = sub + rumbleL;
                buf[i * 2 + 1] = sub + rumbleR;
            }

            AddStereoHall(buf, frames, wet: 0.30f, feedback: 0.45f);
            FinalizeOneShot(buf, frames, 0.90f, 0.10f);
            return buf;
        }

        // 7. Tactical Radar Lock-In-Progress Chirp
        private static float[] BuildLockProgress(out int frames)
        {
            const float duration = 0.085f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float env = SmoothAttack(t, 0.004f) * Mathf.Exp(-t * 34f);
                float tone = Mathf.Sin(TwoPi * 987.77f * t) * 0.75f + Mathf.Sin(TwoPi * 1975.53f * t) * 0.22f;
                float sample = tone * env * 0.55f;
                buf[i * 2] = sample;
                buf[i * 2 + 1] = sample;
            }

            FinalizeOneShot(buf, frames, 0.75f, 0.01f);
            return buf;
        }

        // 8. Majestic Target-Locked Confirmation Chime (Ascending D6 -> A6 fifth + shimmer)
        private static float[] BuildLockComplete(out int frames)
        {
            const float duration = 0.58f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;

                float note1 = (Mathf.Sin(TwoPi * 1174.66f * t) * 0.7f + Mathf.Sin(TwoPi * 2349.32f * t) * 0.2f)
                              * SmoothAttack(t, 0.004f) * Mathf.Exp(-t * 14f);

                float t2 = Mathf.Max(0f, t - 0.07f);
                float note2 = t >= 0.07f
                    ? (Mathf.Sin(TwoPi * 1760.0f * t2) * 0.72f + Mathf.Sin(TwoPi * 880.0f * t2) * 0.3f + Mathf.Sin(TwoPi * 2637.02f * t2) * 0.15f)
                      * SmoothAttack(t2, 0.004f) * Mathf.Exp(-t2 * 6.5f)
                    : 0f;

                buf[i * 2] = (note1 + note2 * 1.05f) * 0.46f;
                buf[i * 2 + 1] = (note1 * 0.96f + note2) * 0.46f;
            }

            AddStereoHall(buf, frames, wet: 0.26f, feedback: 0.38f);
            FinalizeOneShot(buf, frames, 0.82f, 0.04f);
            return buf;
        }

        // 9. Weapon Reload Start (Capacitor discharge / bay latch)
        private static float[] BuildReloadStart(out int frames)
        {
            const float duration = 0.42f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            var rng = new FastRng(54321u);
            var bp = new StateVariableFilter();
            double phase = 0.0;

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float latch = Mathf.Sin(TwoPi * 360f * t) * Mathf.Exp(-t * 65f) * 0.35f;
                float freq = 210f + 670f * Mathf.Exp(-t * 9f);
                phase += TwoPi * freq / SampleRate;
                float sweep = Mathf.Sin((float)phase) * SmoothAttack(t, 0.008f) * Mathf.Exp(-t * 6.5f) * 0.34f;
                float vent = bp.ProcessBP(rng.NextSigned(), 1600f, 0.4f) * Mathf.Exp(-t * 10f) * 0.24f;

                float s = latch + sweep + vent;
                buf[i * 2] = s;
                buf[i * 2 + 1] = s * 0.95f;
            }

            FinalizeOneShot(buf, frames, 0.78f, 0.02f);
            return buf;
        }

        // 10. Weapon Reload Ready Chime
        private static float[] BuildReloadReady(out int frames)
        {
            const float duration = 0.45f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float n1 = Mathf.Sin(TwoPi * 587.33f * t) * SmoothAttack(t, 0.004f) * Mathf.Exp(-t * 13f);
                float t2 = Mathf.Max(0f, t - 0.08f);
                float n2 = t >= 0.08f
                    ? (Mathf.Sin(TwoPi * 880.0f * t2) * 0.75f + Mathf.Sin(TwoPi * 1760.0f * t2) * 0.22f)
                      * SmoothAttack(t2, 0.004f) * Mathf.Exp(-t2 * 8f)
                    : 0f;

                buf[i * 2] = (n1 + n2) * 0.45f;
                buf[i * 2 + 1] = (n1 * 0.94f + n2 * 1.04f) * 0.45f;
            }

            AddStereoHall(buf, frames, wet: 0.20f, feedback: 0.30f);
            FinalizeOneShot(buf, frames, 0.78f, 0.03f);
            return buf;
        }

        // 11. Weapon Switch Tactile Chirp
        private static float[] BuildWeaponSwitch(out int frames)
        {
            const float duration = 0.11f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            double phase = 0.0;
            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float freq = Mathf.Lerp(640f, 1080f, Mathf.Clamp01(t / 0.06f));
                phase += TwoPi * freq / SampleRate;
                float env = SmoothAttack(t, 0.003f) * Mathf.Exp(-t * 36f);
                float s = (Mathf.Sin((float)phase) * 0.8f + Mathf.Sin((float)(phase * 2.0)) * 0.2f) * env * 0.45f;
                buf[i * 2] = s;
                buf[i * 2 + 1] = s;
            }

            FinalizeOneShot(buf, frames, 0.72f, 0.01f);
            return buf;
        }

        // 12. Enemy Hit Confirmation Spark
        private static float[] BuildHitConfirm(out int frames)
        {
            const float duration = 0.095f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            var rng = new FastRng(223344u);
            var bp = new StateVariableFilter();
            double phase = 0.0;

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float freq = 780f + 920f * Mathf.Exp(-t * 45f);
                phase += TwoPi * freq / SampleRate;
                float env = SmoothAttack(t, 0.002f) * Mathf.Exp(-t * 38f);
                float spark = bp.ProcessBP(rng.NextSigned(), 2200f, 0.35f) * 0.45f;
                float s = (Mathf.Sin((float)phase) * 0.65f + spark) * env * 0.55f;
                buf[i * 2] = s;
                buf[i * 2 + 1] = s;
            }

            FinalizeOneShot(buf, frames, 0.78f, 0.01f);
            return buf;
        }

        // 13. Player Hull Impact / Collision Crunch
        private static float[] BuildHullImpact(out int frames)
        {
            const float duration = 0.58f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            var rng = new FastRng(665544u);
            var lp = new StateVariableFilter();
            double subPhase = 0.0;

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float subFreq = 34f + 96f * Mathf.Exp(-t * 16f);
                subPhase += TwoPi * subFreq / SampleRate;
                float thud = Mathf.Sin((float)subPhase) * Mathf.Exp(-t * 7.5f) * 0.72f;

                float clang = (Mathf.Sin(TwoPi * 214f * t) * 0.4f
                             + Mathf.Sin(TwoPi * 349f * t) * 0.3f
                             + Mathf.Sin(TwoPi * 527f * t) * 0.2f) * Mathf.Exp(-t * 11f) * 0.38f;
                float crunch = lp.ProcessLP(rng.NextSigned(), 1400f * Mathf.Exp(-t * 4f) + 180f, 0.4f) * Mathf.Exp(-t * 9f) * 0.55f;

                buf[i * 2] = thud + clang + crunch;
                buf[i * 2 + 1] = thud + clang * 0.92f + crunch;
            }

            AddStereoHall(buf, frames, wet: 0.18f, feedback: 0.30f);
            FinalizeOneShot(buf, frames, 0.88f, 0.03f);
            return buf;
        }

        // 14. Enemy Plasma Laser (Darker, lower-pitched zap)
        private static float[] BuildEnemyLaser(out int frames)
        {
            const float duration = 0.19f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            double phase = 0.0;
            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float freq = 125f + 460f * Mathf.Exp(-t * 22f);
                phase += TwoPi * freq / SampleRate;
                float env = SmoothAttack(t, 0.003f) * Mathf.Exp(-t * 15f);
                float s = (SoftSaw((float)phase) * 0.6f + Mathf.Sin((float)phase) * 0.4f) * env * 0.52f;
                buf[i * 2] = s;
                buf[i * 2 + 1] = s;
            }

            FinalizeOneShot(buf, frames, 0.72f, 0.015f);
            return buf;
        }

        // 15. Ultra-Majestic Aether Crystal Resonance Chord (Lydian Maj9 bloom)
        private static float[] BuildCrystalResonance(out int frames)
        {
            const float duration = 2.20f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            // D4, A4, E5, F#5, A5, D6
            float[] notes = { 293.66f, 440.00f, 659.25f, 739.99f, 880.00f, 1174.66f };
            float[] weights = { 0.30f, 0.28f, 0.22f, 0.18f, 0.16f, 0.12f };
            float[] offsets = { 0.00f, 0.04f, 0.09f, 0.14f, 0.18f, 0.23f };

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float sumL = 0f;
                float sumR = 0f;

                for (int n = 0; n < notes.Length; n++)
                {
                    float nt = t - offsets[n];
                    if (nt <= 0f) continue;

                    float env = SmoothAttack(nt, 0.035f) * Mathf.Exp(-nt * (1.35f + n * 0.18f));
                    float shimmer = 1f + 0.0025f * Mathf.Sin(TwoPi * (3.5f + n * 0.4f) * nt);
                    float fL = notes[n] * (1f - 0.0022f) * shimmer;
                    float fR = notes[n] * (1f + 0.0022f) / shimmer;

                    float oscL = Mathf.Sin(TwoPi * fL * nt) * 0.78f + Mathf.Sin(TwoPi * fL * 2f * nt) * 0.22f;
                    float oscR = Mathf.Sin(TwoPi * fR * nt) * 0.78f + Mathf.Sin(TwoPi * fR * 2f * nt) * 0.22f;

                    sumL += oscL * env * weights[n];
                    sumR += oscR * env * weights[n];
                }

                buf[i * 2] = sumL * 0.75f;
                buf[i * 2 + 1] = sumR * 0.75f;
            }

            AddStereoHall(buf, frames, wet: 0.42f, feedback: 0.56f);
            FinalizeOneShot(buf, frames, 0.85f, 0.12f);
            return buf;
        }

        // 16. Heavy Hangar Blast Door Hydraulic Slide
        private static float[] BuildDoorHydraulic(out int frames)
        {
            const float duration = 1.55f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            var rng = new FastRng(808080u);
            var lp = new StateVariableFilter();
            var hp = new StateVariableFilter();

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / duration;

                // Initial pneumatic hiss
                float hiss = hp.ProcessBP(rng.NextSigned(), 2400f, 0.4f) * SmoothAttack(t, 0.01f) * Mathf.Exp(-t * 5.5f) * 0.42f;

                // Heavy industrial slide motor
                float slideEnv = SmoothAttack(t, 0.08f) * Mathf.Clamp01((1f - u) / 0.18f);
                float motor = (Mathf.Sin(TwoPi * 48f * t) * 0.55f + Mathf.Sin(TwoPi * 96f * t) * 0.30f + Mathf.Sin(TwoPi * 144f * t) * 0.15f) * slideEnv * 0.38f;
                float rumble = lp.ProcessLP(rng.NextSigned(), 220f, 0.35f) * slideEnv * 0.45f;

                // End-stop heavy mechanical lock thump at 1.25s
                float lockT = t - 1.22f;
                float lockThump = lockT > 0f ? Mathf.Sin(TwoPi * 52f * lockT) * Mathf.Exp(-lockT * 14f) * 0.55f : 0f;

                float s = hiss + motor + rumble + lockThump;
                buf[i * 2] = s;
                buf[i * 2 + 1] = s * 0.96f;
            }

            AddStereoHall(buf, frames, wet: 0.24f, feedback: 0.36f);
            FinalizeOneShot(buf, frames, 0.86f, 0.06f);
            return buf;
        }

        // 17. Industrial Floodlight Power Relay + Ballast Hum
        private static float[] BuildPowerRelay(out int frames)
        {
            const float duration = 0.65f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            var rng = new FastRng(332211u);
            double humPhase = 0.0;

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float clack = (Mathf.Sin(TwoPi * 190f * t) * 0.6f + rng.NextSigned() * 0.4f) * Mathf.Exp(-t * 55f) * 0.65f;

                float humFreq = Mathf.Lerp(85f, 180f, SmoothAttack(t, 0.25f));
                humPhase += TwoPi * humFreq / SampleRate;
                float humEnv = SmoothAttack(t, 0.02f) * Mathf.Exp(-t * 4.5f);
                float hum = (Mathf.Sin((float)humPhase) * 0.65f + Mathf.Sin((float)(humPhase * 2.0)) * 0.35f) * humEnv * 0.38f;

                float s = clack + hum;
                buf[i * 2] = s;
                buf[i * 2 + 1] = s;
            }

            AddStereoHall(buf, frames, wet: 0.22f, feedback: 0.32f);
            FinalizeOneShot(buf, frames, 0.82f, 0.04f);
            return buf;
        }

        // 18. Majestic Starfighter Boarding & Reactor Launch Chord
        private static float[] BuildShipLaunch(out int frames)
        {
            const float duration = 1.65f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            var rng = new FastRng(456789u);
            var lpL = new StateVariableFilter();
            var lpR = new StateVariableFilter();
            double turbinePhase = 0.0;

            // Heroic D2 + A2 + D3 + F#3 + A3
            float[] chord = { 73.42f, 110.00f, 146.83f, 185.00f, 220.00f };
            float[] amps = { 0.40f, 0.32f, 0.26f, 0.16f, 0.20f };

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / duration;

                float canopySeal = Mathf.Sin(TwoPi * 140f * t) * Mathf.Exp(-t * 32f) * 0.45f;

                float turbFreq = Mathf.Lerp(75f, 380f, Mathf.Pow(u, 0.8f));
                turbinePhase += TwoPi * turbFreq / SampleRate;
                float turbEnv = SmoothAttack(t, 0.08f) * Mathf.Pow(1f - u, 0.85f);
                float turb = Mathf.Sin((float)turbinePhase) * turbEnv * 0.28f;

                float chordEnv = SmoothAttack(t, 0.12f) * Mathf.Pow(1f - u, 1.15f);
                float sumL = 0f;
                float sumR = 0f;
                for (int c = 0; c < chord.Length; c++)
                {
                    sumL += SoftSaw(TwoPi * chord[c] * 0.996f * t) * amps[c];
                    sumR += SoftSaw(TwoPi * chord[c] * 1.004f * t) * amps[c];
                }

                float cutoff = Mathf.Lerp(260f, 3200f, SmoothAttack(t, 0.45f));
                float padL = lpL.ProcessLP(sumL, cutoff, 0.28f) * chordEnv * 0.62f;
                float padR = lpR.ProcessLP(sumR, cutoff, 0.28f) * chordEnv * 0.62f;
                float air = rng.NextSigned() * turbEnv * 0.08f;

                buf[i * 2] = canopySeal + turb + padL + air;
                buf[i * 2 + 1] = canopySeal + turb + padR + air;
            }

            AddStereoHall(buf, frames, wet: 0.34f, feedback: 0.48f);
            FinalizeOneShot(buf, frames, 0.88f, 0.08f);
            return buf;
        }

        // 19. Subtle Titanium Deck Boot Footstep
        private static float[] BuildFootstepMetal(out int frames)
        {
            const float duration = 0.12f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            var rng = new FastRng(119911u);
            var lp = new StateVariableFilter();
            double phase = 0.0;

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float freq = 46f + 58f * Mathf.Exp(-t * 36f);
                phase += TwoPi * freq / SampleRate;
                float thud = Mathf.Sin((float)phase) * Mathf.Exp(-t * 28f) * 0.65f;
                float deck = (Mathf.Sin(TwoPi * 395f * t) * 0.25f + Mathf.Sin(TwoPi * 790f * t) * 0.15f) * Mathf.Exp(-t * 42f);
                float scuff = lp.ProcessLP(rng.NextSigned(), 900f, 0.25f) * Mathf.Exp(-t * 48f) * 0.22f;

                float s = thud + deck + scuff;
                buf[i * 2] = s;
                buf[i * 2 + 1] = s;
            }

            FinalizeOneShot(buf, frames, 0.68f, 0.015f);
            return buf;
        }

        // 20. Clean Futuristic Glass UI Click
        private static float[] BuildUiClick(out int frames)
        {
            const float duration = 0.085f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float env = SmoothAttack(t, 0.002f) * Mathf.Exp(-t * 52f);
                float s = (Mathf.Sin(TwoPi * 1046.5f * t) * 0.65f + Mathf.Sin(TwoPi * 1567.98f * t) * 0.35f) * env * 0.5f;
                buf[i * 2] = s;
                buf[i * 2 + 1] = s;
            }

            FinalizeOneShot(buf, frames, 0.72f, 0.01f);
            return buf;
        }

        // 21. Smooth Cockpit Boundary / Hull Warning Pulse
        private static float[] BuildWarningPulse(out int frames)
        {
            const float duration = 0.38f;
            frames = Mathf.RoundToInt(SampleRate * duration);
            float[] buf = new float[frames * Channels];

            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)SampleRate;
                float env = SmoothAttack(t, 0.012f) * Mathf.Clamp01((duration - t) / 0.06f);
                float pulse = 0.75f + 0.25f * Mathf.Sin(TwoPi * 10f * t);
                float tone = (Mathf.Sin(TwoPi * 622.25f * t) * 0.6f + Mathf.Sin(TwoPi * 466.16f * t) * 0.4f) * env * pulse * 0.42f;
                buf[i * 2] = tone;
                buf[i * 2 + 1] = tone;
            }

            AddStereoHall(buf, frames, wet: 0.18f, feedback: 0.26f);
            FinalizeOneShot(buf, frames, 0.78f, 0.03f);
            return buf;
        }

        // --- Shared DSP Helpers ---

        private static float[] CreateSeamlessFilteredNoise(int frames, float cutoffHz, float resonance, uint seed)
        {
            const int xf = 22050; // 0.5s equal-power circular crossfade
            int total = frames + xf;
            float[] raw = new float[total];
            var rng = new FastRng(seed);
            var svf = new StateVariableFilter();

            for (int i = 0; i < total; i++)
            {
                raw[i] = svf.ProcessLP(rng.NextSigned(), cutoffHz, resonance);
            }

            float[] output = new float[frames];
            Array.Copy(raw, output, frames);

            int blendCount = Mathf.Min(xf, frames);
            for (int i = 0; i < blendCount; i++)
            {
                float u = i / (float)blendCount;
                float a = Mathf.Cos(u * Mathf.PI * 0.5f);
                float b = Mathf.Sin(u * Mathf.PI * 0.5f);
                output[i] = raw[frames + i] * a + raw[i] * b;
            }

            return output;
        }

        private static void AddStereoHall(float[] buf, int frames, float wet, float feedback)
        {
            int[] delaysL = { 1031, 1699, 2543, 3581 };
            int[] delaysR = { 1217, 1933, 2857, 3917 };
            float[][] linesL = new float[delaysL.Length][];
            float[][] linesR = new float[delaysR.Length][];
            for (int d = 0; d < delaysL.Length; d++)
            {
                linesL[d] = new float[delaysL[d]];
                linesR[d] = new float[delaysR[d]];
            }

            int[] idxL = new int[delaysL.Length];
            int[] idxR = new int[delaysR.Length];

            for (int i = 0; i < frames; i++)
            {
                float inL = buf[i * 2];
                float inR = buf[i * 2 + 1];
                float revL = 0f;
                float revR = 0f;

                for (int d = 0; d < delaysL.Length; d++)
                {
                    float tapL = linesL[d][idxL[d]];
                    float tapR = linesR[d][idxR[d]];
                    revL += tapL;
                    revR += tapR;

                    // Cross-feedback adds lush stereo width
                    linesL[d][idxL[d]] = inL + tapR * feedback * 0.72f;
                    linesR[d][idxR[d]] = inR + tapL * feedback * 0.72f;

                    idxL[d] = (idxL[d] + 1) % delaysL[d];
                    idxR[d] = (idxR[d] + 1) % delaysR[d];
                }

                revL *= 0.25f;
                revR *= 0.25f;

                buf[i * 2] = inL * (1f - wet * 0.35f) + revL * wet;
                buf[i * 2 + 1] = inR * (1f - wet * 0.35f) + revR * wet;
            }
        }

        private static void FinalizeOneShot(float[] buf, int frames, float ceiling, float fadeOutSeconds)
        {
            int fadeOutFrames = Mathf.Min(frames / 2, Mathf.Max(64, Mathf.RoundToInt(fadeOutSeconds * SampleRate)));
            int fadeStart = frames - fadeOutFrames;
            for (int i = fadeStart; i < frames; i++)
            {
                float gain = 1f - (i - fadeStart) / (float)fadeOutFrames;
                buf[i * 2] *= gain;
                buf[i * 2 + 1] *= gain;
            }

            SoftLimitBuffer(buf, ceiling);
        }

        private static void SoftLimitBuffer(float[] buf, float ceiling)
        {
            double meanL = 0.0;
            double meanR = 0.0;
            int frames = buf.Length / 2;
            for (int i = 0; i < frames; i++)
            {
                meanL += buf[i * 2];
                meanR += buf[i * 2 + 1];
            }
            float dcL = (float)(meanL / Mathf.Max(1, frames));
            float dcR = (float)(meanR / Mathf.Max(1, frames));

            float peak = 0.0001f;
            for (int i = 0; i < frames; i++)
            {
                float l = buf[i * 2] - dcL;
                float r = buf[i * 2 + 1] - dcR;
                l = (float)Math.Tanh(l * 1.15);
                r = (float)Math.Tanh(r * 1.15);
                buf[i * 2] = l;
                buf[i * 2 + 1] = r;

                float absL = Mathf.Abs(l);
                float absR = Mathf.Abs(r);
                if (absL > peak) peak = absL;
                if (absR > peak) peak = absR;
            }

            if (peak > ceiling)
            {
                float scale = ceiling / peak;
                for (int i = 0; i < buf.Length; i++)
                {
                    buf[i] *= scale;
                }
            }
        }

        private static float SmoothAttack(float t, float attackSeconds)
        {
            if (attackSeconds <= 0f) return 1f;
            float u = Mathf.Clamp01(t / attackSeconds);
            return u * u * (3f - 2f * u);
        }

        private static float SoftSaw(float phaseRad)
        {
            // Band-limited additive sawtooth (first 5 harmonics) for warm analog synth texture
            return Mathf.Sin(phaseRad)
                 + Mathf.Sin(phaseRad * 2f) * 0.45f
                 + Mathf.Sin(phaseRad * 3f) * 0.25f
                 + Mathf.Sin(phaseRad * 4f) * 0.14f
                 + Mathf.Sin(phaseRad * 5f) * 0.07f;
        }

        private struct FastRng
        {
            private uint _state;
            public FastRng(uint seed) { _state = seed == 0 ? 1u : seed; }

            public float NextSigned()
            {
                _state ^= _state << 13;
                _state ^= _state >> 17;
                _state ^= _state << 5;
                return (_state & 0x00FFFFFF) / 8388608f - 1f;
            }
        }

        private struct StateVariableFilter
        {
            public float Low;
            public float Band;

            public float ProcessLP(float input, float cutoffHz, float resonance)
            {
                Step(input, cutoffHz, resonance);
                return Low;
            }

            public float ProcessBP(float input, float cutoffHz, float resonance)
            {
                Step(input, cutoffHz, resonance);
                return Band;
            }

            private void Step(float input, float cutoffHz, float resonance)
            {
                float f = Mathf.Min(2f * Mathf.Sin(Mathf.PI * Mathf.Clamp(cutoffHz, 20f, 16000f) / SampleRate), 0.85f);
                float q = Mathf.Clamp(1f - resonance * 0.85f, 0.12f, 1f);
                float high = input - Low - q * Band;
                Band = Mathf.Clamp(Band + f * high, -4f, 4f);
                Low = Mathf.Clamp(Low + f * Band, -4f, 4f);
            }
        }
    }
}
