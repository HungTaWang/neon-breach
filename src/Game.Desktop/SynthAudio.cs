using System.Runtime.InteropServices;
using System.Text;
using Game.Core;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Synthesizes a reactive darksynth cyberpunk OST and multi-layered electronic SFX with zero external audio files.</summary>
internal sealed class SynthAudio : IDisposable
{
  private const int SampleRate = 44100;

  private readonly Dictionary<GameEventType, Sound> _sounds = [];
  private readonly bool _audioReady;
  private Music _bgm;
  private byte[]? _bgmWavBytes;
  private GCHandle _bgmPin;
  private bool _bgmLoaded;
  private float _currentPitch = 1f;
  private float _currentVolume = 0.45f;

  public SynthAudio()
  {
    try
    {
      Raylib.InitAudioDevice();
      _audioReady = Raylib.IsAudioDeviceReady();
      if (!_audioReady) return;

      _sounds[GameEventType.Jump] = CreateJumpSfx();
      _sounds[GameEventType.Dash] = CreateDashSfx();
      _sounds[GameEventType.IaijutsuDash] = CreateIaijutsuSfx();
      _sounds[GameEventType.Slash] = CreateSlashSfx();
      _sounds[GameEventType.Parry] = CreateParrySfx();
      _sounds[GameEventType.EnemyFired] = CreateLaserShotSfx();
      _sounds[GameEventType.EnemyMeleeStrike] = CreateEnemySlashSfx();
      _sounds[GameEventType.EnemyHit] = CreateArmorSparkSfx();
      _sounds[GameEventType.EnemyDown] = CreateCyberShutdownSfx();
      _sounds[GameEventType.NeuralHeatSurge] = CreateNeuralHeatSurgeSfx();
      _sounds[GameEventType.QuickhackShortCircuit] = CreateQuickhackZapSfx();
      _sounds[GameEventType.QuickhackOverload] = CreateOverloadEmpSfx();
      _sounds[GameEventType.PlayerHit] = CreatePlayerGlitchHitSfx();
      _sounds[GameEventType.Victory] = CreateVictoryArpSfx();

      _bgmWavBytes = BuildDarkSynthBgmWav();
      _bgmPin = GCHandle.Alloc(_bgmWavBytes, GCHandleType.Pinned);
      _bgm = Raylib.LoadMusicStreamFromMemory(".wav", _bgmWavBytes);
      _bgm.Looping = true;
      _bgmLoaded = true;
      Raylib.SetMusicVolume(_bgm, _currentVolume);
      Raylib.PlayMusicStream(_bgm);
    }
    catch
    {
      _audioReady = false;
    }
  }

  public void PlayEvents(IReadOnlyList<GameEventType> events)
  {
    if (!_audioReady) return;
    foreach (var evt in events)
    {
      if (_sounds.TryGetValue(evt, out var sound))
      {
        Raylib.PlaySound(sound);
      }
    }
  }

  public void Update(float dt, GameWorld world, bool isPaused = false)
  {
    if (!_audioReady || !_bgmLoaded) return;

    float targetPitch = 1f;
    float targetVol = 0.45f;

    if (isPaused)
    {
      targetPitch = 0.92f;
      targetVol = 0.18f;
    }
    else if (world.Status != RunStatus.Playing)
    {
      targetPitch = world.Status == RunStatus.Defeated ? 0.68f : 1.0f;
      targetVol = 0.22f;
    }
    else if (world.Player.BreachActive)
    {
      targetPitch = 0.72f;
      targetVol = 0.34f;
    }
    else if (world.Player.IsNeuralHeatActive)
    {
      targetPitch = 1.05f + (world.Player.NeuralHeatTier * 0.03f);
      targetVol = 0.52f;
    }

    float lerp = Math.Clamp(dt * 7.5f, 0f, 1f);
    _currentPitch += (targetPitch - _currentPitch) * lerp;
    _currentVolume += (targetVol - _currentVolume) * lerp;

    Raylib.SetMusicPitch(_bgm, _currentPitch);
    Raylib.SetMusicVolume(_bgm, _currentVolume);
    Raylib.UpdateMusicStream(_bgm);

    if (!Raylib.IsMusicStreamPlaying(_bgm))
    {
      Raylib.PlayMusicStream(_bgm);
    }
  }

  private static byte[] BuildDarkSynthBgmWav()
  {
    // 124 BPM, 8 bars (128 sixteenth-note steps) in D Minor darksynth
    const double bpm = 124.0;
    const double stepSec = 60.0 / bpm / 4.0;
    const int totalSteps = 128;
    int totalSamples = (int)(totalSteps * stepSec * SampleRate);
    float[] mixBuffer = new float[totalSamples];

    // Progression: Dm (bars 1-2) -> Bb (bars 3-4) -> C (bars 5-6) -> A (bars 7-8)
    float[] chordRoots = [73.42f, 58.27f, 65.41f, 55.00f];
    float[,] chordNotes =
    {
      { 293.66f, 440.00f, 349.23f, 587.33f, 523.25f, 440.00f, 349.23f, 659.25f }, // Dm9 arp
      { 233.08f, 349.23f, 293.66f, 466.16f, 392.00f, 349.23f, 293.66f, 523.25f }, // Bbmaj9 arp
      { 261.63f, 392.00f, 329.63f, 523.25f, 440.00f, 392.00f, 329.63f, 587.33f }, // Cadd9 arp
      { 220.00f, 329.63f, 277.18f, 440.00f, 392.00f, 329.63f, 277.18f, 493.88f }, // A7 tension arp
    };

    var rng = new Random(2077);
    double bassPhase = 0.0;
    double bassOctPhase = 0.0;
    double arpPhaseA = 0.0;
    double arpPhaseB = 0.0;
    double padPhase1 = 0.0;
    double padPhase2 = 0.0;
    double padPhase3 = 0.0;
    double kickPhase = 0.0;
    double snarePhase = 0.0;

    float prevBassLp = 0f;
    float prevPadLp = 0f;
    float prevNoise = 0f;

    for (int i = 0; i < totalSamples; i++)
    {
      double t = i / (double)SampleRate;
      double stepPos = t / stepSec;
      int step = ((int)stepPos) % totalSteps;
      double stepFrac = stepPos - Math.Floor(stepPos);
      double tInStep = stepFrac * stepSec;

      int chordIdx = (step / 32) % 4;
      float rootHz = chordRoots[chordIdx];

      // 1. Rolling 16th-note analog synth bassline (octave bounce on off-16ths)
      bool octaveUp = (step % 4) == 2 || (step % 8) == 7;
      float bassHz = octaveUp ? rootHz * 2f : rootHz;
      bassPhase = Wrap01(bassPhase + (bassHz / SampleRate));
      bassOctPhase = Wrap01(bassOctPhase + ((bassHz * 0.5f) / SampleRate));
      float rawSaw = (float)((bassPhase * 2.0) - 1.0);
      float subSine = MathF.Sin((float)(bassOctPhase * 2.0 * Math.PI));
      float bassEnv = MathF.Exp((float)(-tInStep * 9.5));
      float cutoff = 0.14f + (0.28f * bassEnv);
      prevBassLp += cutoff * (rawSaw - prevBassLp);
      float bass = ((prevBassLp * 0.68f) + (subSine * 0.52f)) * (0.45f + (0.55f * bassEnv));

      // 2. Dark minor arpeggio lead (dual slightly detuned saws with crisp 16th gate)
      float arpHz = chordNotes[chordIdx, step % 8];
      arpPhaseA = Wrap01(arpPhaseA + (arpHz / SampleRate));
      arpPhaseB = Wrap01(arpPhaseB + ((arpHz * 1.0045f) / SampleRate));
      float arpWave = (((float)((arpPhaseA * 2.0) - 1.0)) + ((float)((arpPhaseB * 2.0) - 1.0))) * 0.5f;
      float arpEnv = MathF.Exp((float)(-tInStep * 13.0));
      float arp = arpWave * arpEnv * 0.22f;

      // 3. Atmospheric minor synth pad
      float p1 = chordNotes[chordIdx, 0] * 0.5f;
      float p2 = chordNotes[chordIdx, 2] * 0.5f;
      float p3 = chordNotes[chordIdx, 1] * 0.5f;
      padPhase1 = Wrap01(padPhase1 + (p1 / SampleRate));
      padPhase2 = Wrap01(padPhase2 + (p2 / SampleRate));
      padPhase3 = Wrap01(padPhase3 + (p3 / SampleRate));
      float rawPad = ((Triangle(padPhase1) + Triangle(padPhase2) + Triangle(padPhase3)) * 0.33f);
      prevPadLp += 0.04f * (rawPad - prevPadLp);
      float pad = prevPadLp * 0.26f;

      // 4. Driving 4-on-the-floor kick drum + fill kick on step 14 of bars 4 & 8
      int barStep = step % 16;
      bool isKick = (barStep % 4) == 0 || ((step % 64) == 62);
      float kick = 0f;
      if (isKick)
      {
        double kt = tInStep;
        float kFreq = 44f + (108f * MathF.Exp((float)(-kt * 36.0)));
        kickPhase = Wrap01(kickPhase + (kFreq / SampleRate));
        float kEnv = MathF.Exp((float)(-kt * 13.5));
        kick = MathF.Sin((float)(kickPhase * 2.0 * Math.PI)) * kEnv * 0.72f;
      }
      else
      {
        kickPhase = 0.0;
      }

      // 5. Gated 80s snare on beats 2 & 4 + crisp 16th hi-hats
      float noise = (float)((rng.NextDouble() * 2.0) - 1.0);
      float hiNoise = noise - prevNoise;
      prevNoise = noise;

      float snare = 0f;
      if (barStep == 4 || barStep == 12)
      {
        double st = tInStep;
        float sFreq = 128f + (78f * MathF.Exp((float)(-st * 30.0)));
        snarePhase = Wrap01(snarePhase + (sFreq / SampleRate));
        float sBody = MathF.Sin((float)(snarePhase * 2.0 * Math.PI)) * MathF.Exp((float)(-st * 22.0));
        float sBurst = noise * MathF.Exp((float)(-st * 14.0));
        snare = ((sBody * 0.40f) + (sBurst * 0.45f)) * 0.56f;
      }
      else
      {
        snarePhase = 0.0;
      }

      float hatAccent = (step % 4) == 2 ? 1.0f : ((step % 2) == 1 ? 0.55f : 0.25f);
      float hat = hiNoise * MathF.Exp((float)(-tInStep * 42.0)) * hatAccent * 0.14f;

      float rawMix = (bass * 0.46f) + arp + pad + kick + snare + hat;
      mixBuffer[i] = rawMix;
    }

    // Subtle arpeggio-style feedback echo + soft analog saturation + seamless edge crossfade
    int delaySamples = (int)(SampleRate * stepSec * 3.0);
    int fadeSamples = (int)(SampleRate * 0.015);
    short[] pcm = new short[totalSamples];
    for (int i = 0; i < totalSamples; i++)
    {
      int delayedIdx = (i - delaySamples + totalSamples) % totalSamples;
      float s = mixBuffer[i] + (mixBuffer[delayedIdx] * 0.18f);

      if (i < fadeSamples)
      {
        s *= i / (float)fadeSamples;
      }
      else if (i > totalSamples - fadeSamples)
      {
        s *= (totalSamples - i) / (float)fadeSamples;
      }

      float saturated = MathF.Tanh(s * 1.15f) * 0.62f;
      pcm[i] = (short)Math.Clamp(saturated * short.MaxValue, short.MinValue, short.MaxValue);
    }

    return EncodePcm16Wav(pcm, SampleRate);
  }

  private static Sound CreateJumpSfx() => BuildSfx(0.13f, (t, dt, rng, state) =>
  {
    float freq = 220f + (520f * MathF.Pow(t, 0.72f));
    state.P0 = Wrap01(state.P0 + (freq * dt));
    state.P1 = Wrap01(state.P1 + ((freq * 1.5f) * dt));
    float env = MathF.Pow(1f - t, 1.8f);
    float noise = (float)((rng.NextDouble() * 2.0) - 1.0) * 0.12f;
    float wave = (Triangle(state.P0) * 0.65f) + (MathF.Sin((float)(state.P1 * Math.PI * 2.0)) * 0.25f) + noise;
    return wave * env * 0.28f;
  });

  private static Sound CreateDashSfx() => BuildSfx(0.16f, (t, dt, rng, state) =>
  {
    float freq = 760f * MathF.Exp(-t * 6.5f) + 120f;
    state.P0 = Wrap01(state.P0 + (freq * dt));
    float air = (float)((rng.NextDouble() * 2.0) - 1.0);
    float env = MathF.Pow(1f - t, 1.3f);
    return ((Saw(state.P0) * 0.35f) + (air * 0.55f)) * env * 0.30f;
  });

  private static Sound CreateIaijutsuSfx() => BuildSfx(0.24f, (t, dt, rng, state) =>
  {
    // Supersonic cyber-katana draw chime + sub impact + sharp air cut
    float subFreq = 260f * MathF.Exp(-t * 14f) + 52f;
    state.P0 = Wrap01(state.P0 + (1920f * dt));
    state.P1 = Wrap01(state.P1 + (2880f * dt));
    state.P2 = Wrap01(state.P2 + (subFreq * dt));
    float chimeEnv = MathF.Exp(-t * 11f);
    float subEnv = MathF.Exp(-t * 8f);
    float air = (float)((rng.NextDouble() * 2.0) - 1.0) * MathF.Exp(-t * 16f);
    float ring = (MathF.Sin((float)(state.P0 * Math.PI * 2.0)) * 0.55f) + (MathF.Sin((float)(state.P1 * Math.PI * 2.0)) * 0.45f);
    float sub = MathF.Sin((float)(state.P2 * Math.PI * 2.0));
    return ((ring * chimeEnv * 0.52f) + (sub * subEnv * 0.55f) + (air * 0.35f)) * 0.44f;
  });

  private static Sound CreateSlashSfx() => BuildSfx(0.12f, (t, dt, rng, state) =>
  {
    float carrierHz = 1220f * MathF.Exp(-t * 9f) + 210f;
    float modHz = 410f;
    state.P0 = Wrap01(state.P0 + (modHz * dt));
    float fmMod = MathF.Sin((float)(state.P0 * Math.PI * 2.0)) * 220f * (1f - t);
    state.P1 = Wrap01(state.P1 + ((carrierHz + fmMod) * dt));
    float env = MathF.Pow(1f - t, 1.5f);
    float air = (float)((rng.NextDouble() * 2.0) - 1.0) * 0.42f;
    return ((MathF.Sin((float)(state.P1 * Math.PI * 2.0)) * 0.58f) + air) * env * 0.34f;
  });

  private static Sound CreateParrySfx() => BuildSfx(0.24f, (t, dt, rng, state) =>
  {
    // Inharmonic steel cyber-blade clash resonance
    state.P0 = Wrap01(state.P0 + (1340f * dt));
    state.P1 = Wrap01(state.P1 + (1895f * dt));
    state.P2 = Wrap01(state.P2 + (2920f * dt));
    float env = MathF.Exp(-t * 10f);
    float steel = (MathF.Sin((float)(state.P0 * Math.PI * 2.0)) * 0.45f)
        + (MathF.Sin((float)(state.P1 * Math.PI * 2.0)) * 0.35f)
        + (MathF.Sin((float)(state.P2 * Math.PI * 2.0)) * 0.25f);
    float spark = (float)((rng.NextDouble() * 2.0) - 1.0) * MathF.Exp(-t * 36f) * 0.35f;
    return ((steel * env) + spark) * 0.42f;
  });

  private static Sound CreateLaserShotSfx() => BuildSfx(0.10f, (t, dt, rng, state) =>
  {
    float freq = 1650f * MathF.Exp(-t * 24f) + 175f;
    state.P0 = Wrap01(state.P0 + (freq * dt));
    float click = (float)((rng.NextDouble() * 2.0) - 1.0) * MathF.Exp(-t * 45f) * 0.35f;
    float env = MathF.Exp(-t * 11f);
    return ((Saw(state.P0) * 0.65f * env) + click) * 0.26f;
  });

  private static Sound CreateEnemySlashSfx() => BuildSfx(0.13f, (t, dt, rng, state) =>
  {
    float freq = 720f * MathF.Exp(-t * 11f) + 135f;
    state.P0 = Wrap01(state.P0 + (freq * dt));
    float air = (float)((rng.NextDouble() * 2.0) - 1.0) * 0.35f;
    float env = MathF.Pow(1f - t, 1.4f);
    return ((MathF.Tanh(Saw(state.P0) * 1.6f) * 0.62f) + air) * env * 0.30f;
  });

  private static Sound CreateArmorSparkSfx() => BuildSfx(0.10f, (t, dt, rng, state) =>
  {
    float freq = 480f * MathF.Exp(-t * 15f) + 140f;
    state.P0 = Wrap01(state.P0 + (freq * dt));
    float noise = (float)((rng.NextDouble() * 2.0) - 1.0) * 0.45f;
    float env = MathF.Exp(-t * 14f);
    return ((Square(state.P0) * 0.5f) + noise) * env * 0.28f;
  });

  private static Sound CreateCyberShutdownSfx() => BuildSfx(0.26f, (t, dt, rng, state) =>
  {
    float sub = 155f * MathF.Exp(-t * 10f) + 32f;
    state.P0 = Wrap01(state.P0 + (sub * dt));
    float glitchFreq = 680f * (1f - MathF.Floor(t * 12f) / 12f) + 90f;
    state.P1 = Wrap01(state.P1 + (glitchFreq * dt));
    float boom = MathF.Sin((float)(state.P0 * Math.PI * 2.0)) * MathF.Exp(-t * 7.5f);
    float bitCrash = (Square(state.P1) * 0.35f + (float)((rng.NextDouble() * 2.0) - 1.0) * 0.45f) * MathF.Exp(-t * 9f);
    return ((boom * 0.65f) + (bitCrash * 0.45f)) * 0.40f;
  });

  private static Sound CreateNeuralHeatSurgeSfx() => BuildSfx(0.28f, (t, dt, rng, state) =>
  {
    float siren = 210f + (720f * MathF.Pow(t, 0.85f));
    state.P0 = Wrap01(state.P0 + (siren * dt));
    state.P1 = Wrap01(state.P1 + (78f * dt));
    float env = MathF.Sin(t * MathF.PI);
    float crackle = (float)((rng.NextDouble() * 2.0) - 1.0) * 0.28f;
    float growl = MathF.Tanh((Saw(state.P0) * 0.8f) + (MathF.Sin((float)(state.P1 * Math.PI * 2.0)) * 0.6f));
    return (growl + crackle) * env * 0.38f;
  });

  private static Sound CreateQuickhackZapSfx() => BuildSfx(0.18f, (t, dt, _, state) =>
  {
    float freq = t < 0.33f ? 880f : (t < 0.66f ? 1318.5f : 659.25f);
    state.P0 = Wrap01(state.P0 + (freq * dt));
    float env = MathF.Pow(1f - t, 1.2f);
    return Triangle(state.P0) * env * 0.34f;
  });

  private static Sound CreateOverloadEmpSfx() => BuildSfx(0.36f, (t, dt, rng, state) =>
  {
    float sub = 130f * MathF.Exp(-t * 7f) + 28f;
    state.P0 = Wrap01(state.P0 + (sub * dt));
    state.P1 = Wrap01(state.P1 + (110f * dt));
    float shock = MathF.Sin((float)(state.P0 * Math.PI * 2.0)) * MathF.Exp(-t * 5.5f);
    float arc = (Square(state.P1) * 0.35f + (float)((rng.NextDouble() * 2.0) - 1.0) * 0.55f) * MathF.Exp(-t * 8f);
    return ((shock * 0.72f) + (arc * 0.45f)) * 0.46f;
  });

  private static Sound CreatePlayerGlitchHitSfx() => BuildSfx(0.24f, (t, dt, rng, state) =>
  {
    float thud = 145f * MathF.Exp(-t * 14f) + 42f;
    state.P0 = Wrap01(state.P0 + (thud * dt));
    float staticTear = (float)((rng.NextDouble() * 2.0) - 1.0) * MathF.Exp(-t * 11f);
    return MathF.Tanh((MathF.Sin((float)(state.P0 * Math.PI * 2.0)) * 0.85f) + (staticTear * 0.55f)) * 0.42f;
  });

  private static Sound CreateVictoryArpSfx() => BuildSfx(0.55f, (t, dt, _, state) =>
  {
    float note = t switch
    {
      < 0.18f => 293.66f, // D4
      < 0.36f => 349.23f, // F4
      < 0.54f => 440.00f, // A4
      _ => 587.33f,       // D5
    };
    state.P0 = Wrap01(state.P0 + (note * dt));
    state.P1 = Wrap01(state.P1 + ((note * 1.005f) * dt));
    float env = MathF.Pow(1f - t, 1.35f);
    return ((Saw(state.P0) + Saw(state.P1)) * 0.5f) * env * 0.32f;
  });

  private sealed class OscillatorState
  {
    public double P0;
    public double P1;
    public double P2;
  }

  private static Sound BuildSfx(float durationSec, Func<float, float, Random, OscillatorState, float> generator)
  {
    int sampleCount = Math.Max(1, (int)(SampleRate * durationSec));
    short[] pcm = new short[sampleCount];
    float dt = 1f / SampleRate;
    var rng = new Random(sampleCount * 31);
    var state = new OscillatorState();

    for (int i = 0; i < sampleCount; i++)
    {
      float t = i / (float)sampleCount;
      float s = generator(t, dt, rng, state);
      pcm[i] = (short)Math.Clamp(s * short.MaxValue, short.MinValue, short.MaxValue);
    }

    byte[] wavBytes = EncodePcm16Wav(pcm, SampleRate);
    var waveObj = Raylib.LoadWaveFromMemory(".wav", wavBytes);
    var sound = Raylib.LoadSoundFromWave(waveObj);
    Raylib.UnloadWave(waveObj);
    return sound;
  }

  private static byte[] EncodePcm16Wav(short[] samples, int sampleRate)
  {
    int dataBytes = samples.Length * sizeof(short);
    using var ms = new MemoryStream(44 + dataBytes);
    using var bw = new BinaryWriter(ms, Encoding.ASCII);

    bw.Write(Encoding.ASCII.GetBytes("RIFF"));
    bw.Write(36 + dataBytes);
    bw.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
    bw.Write(16);
    bw.Write((short)1);
    bw.Write((short)1);
    bw.Write(sampleRate);
    bw.Write(sampleRate * sizeof(short));
    bw.Write((short)sizeof(short));
    bw.Write((short)16);
    bw.Write(Encoding.ASCII.GetBytes("data"));
    bw.Write(dataBytes);

    for (int i = 0; i < samples.Length; i++)
    {
      bw.Write(samples[i]);
    }

    return ms.ToArray();
  }

  private static double Wrap01(double phase) => phase - Math.Floor(phase);

  private static float Saw(double phase) => (float)((phase * 2.0) - 1.0);

  private static float Triangle(double phase) => (float)(1.0 - (4.0 * Math.Abs(phase - 0.5)));

  private static float Square(double phase) => phase < 0.5 ? 1f : -1f;

  public void Dispose()
  {
    if (!_audioReady) return;
    if (_bgmLoaded)
    {
      Raylib.StopMusicStream(_bgm);
      Raylib.UnloadMusicStream(_bgm);
      _bgmLoaded = false;
    }
    if (_bgmPin.IsAllocated)
    {
      _bgmPin.Free();
    }
    _bgmWavBytes = null;

    foreach (var sound in _sounds.Values)
    {
      Raylib.UnloadSound(sound);
    }
    _sounds.Clear();
    Raylib.CloseAudioDevice();
  }
}
