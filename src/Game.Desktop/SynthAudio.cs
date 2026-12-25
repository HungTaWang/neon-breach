using System.Text;
using Game.Core;
using Raylib_cs;

namespace Game.Desktop;

/// <summary>Generates procedural cyberpunk SFX PCM waves at startup with zero external audio assets.</summary>
internal sealed class SynthAudio : IDisposable
{
  private const int SampleRate = 22050;
  private readonly Dictionary<GameEventType, Sound> _sounds = [];
  private readonly bool _audioReady;

  public SynthAudio()
  {
    try
    {
      Raylib.InitAudioDevice();
      _audioReady = Raylib.IsAudioDeviceReady();
      if (!_audioReady) return;

      _sounds[GameEventType.Jump] = CreateTone(260f, 520f, 0.11f, 0.22f, false);
      _sounds[GameEventType.Dash] = CreateTone(540f, 180f, 0.14f, 0.24f, true);
      _sounds[GameEventType.IaijutsuDash] = CreateTone(1560f, 320f, 0.20f, 0.34f, true);
      _sounds[GameEventType.Slash] = CreateTone(720f, 220f, 0.09f, 0.26f, true);
      _sounds[GameEventType.Parry] = CreateTone(1180f, 1760f, 0.18f, 0.35f, false);
      _sounds[GameEventType.EnemyFired] = CreateTone(640f, 240f, 0.08f, 0.18f, true);
      _sounds[GameEventType.EnemyMeleeStrike] = CreateTone(920f, 260f, 0.11f, 0.25f, true);
      _sounds[GameEventType.EnemyHit] = CreateTone(520f, 190f, 0.09f, 0.24f, true);
      _sounds[GameEventType.EnemyDown] = CreateTone(310f, 95f, 0.20f, 0.30f, true);
      _sounds[GameEventType.NeuralHeatSurge] = CreateTone(190f, 780f, 0.24f, 0.34f, true);
      _sounds[GameEventType.QuickhackShortCircuit] = CreateTone(880f, 440f, 0.16f, 0.28f, false);
      _sounds[GameEventType.QuickhackOverload] = CreateTone(180f, 55f, 0.32f, 0.38f, true);
      _sounds[GameEventType.PlayerHit] = CreateTone(150f, 70f, 0.22f, 0.36f, true);
      _sounds[GameEventType.Victory] = CreateTone(523.25f, 1046.5f, 0.35f, 0.30f, false);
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

  private static Sound CreateTone(float startFreq, float endFreq, float durationSec, float volume, bool addNoise)
  {
    int sampleCount = (int)(SampleRate * durationSec);
    int dataBytes = sampleCount * sizeof(short);
    using var ms = new MemoryStream(44 + dataBytes);
    using var bw = new BinaryWriter(ms, Encoding.ASCII);

    bw.Write(Encoding.ASCII.GetBytes("RIFF"));
    bw.Write(36 + dataBytes);
    bw.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
    bw.Write(16);
    bw.Write((short)1);
    bw.Write((short)1);
    bw.Write(SampleRate);
    bw.Write(SampleRate * sizeof(short));
    bw.Write((short)sizeof(short));
    bw.Write((short)16);
    bw.Write(Encoding.ASCII.GetBytes("data"));
    bw.Write(dataBytes);

    var rng = new Random((int)(startFreq * 17f));
    float phase = 0f;
    for (int i = 0; i < sampleCount; i++)
    {
      float t = i / (float)sampleCount;
      float freq = startFreq + ((endFreq - startFreq) * t);
      phase += 2f * MathF.PI * freq / SampleRate;
      float env = MathF.Pow(1f - t, 1.4f);
      float wave = MathF.Sign(MathF.Sin(phase)) * 0.55f + (MathF.Sin(phase) * 0.45f);
      if (addNoise)
      {
        float noise = (float)((rng.NextDouble() * 2.0) - 1.0);
        wave = (wave * 0.6f) + (noise * 0.4f);
      }

      short sample = (short)Math.Clamp(wave * env * volume * short.MaxValue, short.MinValue, short.MaxValue);
      bw.Write(sample);
    }

    var waveObj = Raylib.LoadWaveFromMemory(".wav", ms.ToArray());
    var sound = Raylib.LoadSoundFromWave(waveObj);
    Raylib.UnloadWave(waveObj);
    return sound;
  }

  public void Dispose()
  {
    if (!_audioReady) return;
    foreach (var sound in _sounds.Values)
    {
      Raylib.UnloadSound(sound);
    }
    _sounds.Clear();
    Raylib.CloseAudioDevice();
  }
}
