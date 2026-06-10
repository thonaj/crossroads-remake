using Godot;
using System;

/// <summary>
/// Manages sound effects by generating simple audio procedurally.
/// No external audio files needed - sounds are created as simple waveforms.
/// </summary>
public partial class AudioManager : Node
{
	private AudioStreamPlayer _shootPlayer;
	private AudioStreamPlayer _killPlayer;
	private AudioStreamPlayer _hitPlayer;
	private AudioStreamPlayer _itemPlayer;
	private AudioStreamPlayer _ricochetPlayer;
	
	private float _volume = -6.0f; // dB

	public override void _Ready()
	{
		// Create audio players for each sound type
		_shootPlayer = CreateAudioPlayer("ShootPlayer");
		_killPlayer = CreateAudioPlayer("KillPlayer");
		_hitPlayer = CreateAudioPlayer("HitPlayer");
		_itemPlayer = CreateAudioPlayer("ItemPlayer");
		_ricochetPlayer = CreateAudioPlayer("RicochetPlayer", -6f); // Quieter than other sounds
		
		// Generate sound streams
		_shootPlayer.Stream = GenerateShootSound();
		_killPlayer.Stream = GenerateKillSound();
		_hitPlayer.Stream = GenerateHitSound();
		_itemPlayer.Stream = GenerateItemSound();
		_ricochetPlayer.Stream = GenerateRicochetSound();
	}

	private AudioStreamPlayer CreateAudioPlayer(string name, float volumeOffset = 0f)
	{
		var player = new AudioStreamPlayer();
		player.Name = name;
		player.VolumeDb = _volume + volumeOffset;
		AddChild(player);
		return player;
	}


	/// <summary>
	/// Generates a simple PCM WAV audio stream with a given waveform.
	/// </summary>
	private AudioStreamWav GenerateWav(float frequency, float duration, float volume = 0.5f, string waveform = "square")
	{
		int sampleRate = 22050;
		int numSamples = (int)(sampleRate * duration);
		
		// Use 8-bit samples for simplicity
		byte[] data = new byte[numSamples];
		
		for (int i = 0; i < numSamples; i++)
		{
			float t = (float)i / sampleRate;
			float value = 0;
			
			switch (waveform)
			{
				case "square":
					value = Mathf.Sin(2 * Mathf.Pi * frequency * t) >= 0 ? 1.0f : -1.0f;
					break;
				case "sawtooth":
					value = 2.0f * (t * frequency - Mathf.Floor(t * frequency + 0.5f));
					break;
				case "noise":
					value = (float)(GD.Randi() % 2000 - 1000) / 1000.0f;
					break;
				case "sine":
				default:
					value = Mathf.Sin(2 * Mathf.Pi * frequency * t);
					break;
			}
			
			// Apply envelope (fade in/out to avoid clicks)
			float envelope = 1.0f;
			float fadeTime = 0.005f;
			if (t < fadeTime)
				envelope = t / fadeTime;
			else if (t > duration - fadeTime)
				envelope = (duration - t) / fadeTime;
			
			// Convert to 8-bit unsigned
			data[i] = (byte)(Mathf.Clamp((value * envelope * volume + 1.0f) * 127.5f, 0, 255));
		}
		
		AudioStreamWav wav = new AudioStreamWav();
		wav.Data = data;
		wav.MixRate = sampleRate;
		wav.Format = AudioStreamWav.FormatEnum.Format8Bits;
		wav.Stereo = false;
		
		return wav;
	}

	private AudioStreamWav GenerateShootSound()
	{
		// Short sharp laser-like sound - descending pitch
		int sampleRate = 22050;
		float duration = 0.15f;
		int numSamples = (int)(sampleRate * duration);
		byte[] data = new byte[numSamples];
		
		for (int i = 0; i < numSamples; i++)
		{
			float t = (float)i / sampleRate;
			// Descending frequency from 800Hz to 200Hz
			float freq = 800.0f - (t / duration) * 600.0f;
			float value = Mathf.Sin(2 * Mathf.Pi * freq * t);
			
			// Envelope
			float envelope = 1.0f - (t / duration) * 0.8f;
			
			data[i] = (byte)(Mathf.Clamp((value * envelope * 0.4f + 1.0f) * 127.5f, 0, 255));
		}
		
		return new AudioStreamWav
		{
			Data = data,
			MixRate = sampleRate,
			Format = AudioStreamWav.FormatEnum.Format8Bits,
			Stereo = false
		};
	}

	private AudioStreamWav GenerateKillSound()
	{
		// Explosion-like sound - short noise burst
		int sampleRate = 22050;
		float duration = 0.3f;
		int numSamples = (int)(sampleRate * duration);
		byte[] data = new byte[numSamples];
		
		for (int i = 0; i < numSamples; i++)
		{
			float t = (float)i / sampleRate;
			// Mix noise with a low tone
			float noise = (float)(GD.Randi() % 2000 - 1000) / 1000.0f;
			float tone = Mathf.Sin(2 * Mathf.Pi * 100 * t);
			float value = noise * 0.6f + tone * 0.4f;
			
			// Envelope - quick attack, medium decay
			float envelope = Mathf.Exp(-t * 8.0f);
			
			data[i] = (byte)(Mathf.Clamp((value * envelope * 0.5f + 1.0f) * 127.5f, 0, 255));
		}
		
		return new AudioStreamWav
		{
			Data = data,
			MixRate = sampleRate,
			Format = AudioStreamWav.FormatEnum.Format8Bits,
			Stereo = false
		};
	}

	private AudioStreamWav GenerateHitSound()
	{
		// Short thud - low frequency
		int sampleRate = 22050;
		float duration = 0.2f;
		int numSamples = (int)(sampleRate * duration);
		byte[] data = new byte[numSamples];
		
		for (int i = 0; i < numSamples; i++)
		{
			float t = (float)i / sampleRate;
			float value = Mathf.Sin(2 * Mathf.Pi * 80 * t);
			float envelope = Mathf.Exp(-t * 15.0f);
			
			data[i] = (byte)(Mathf.Clamp((value * envelope * 0.5f + 1.0f) * 127.5f, 0, 255));
		}
		
		return new AudioStreamWav
		{
			Data = data,
			MixRate = sampleRate,
			Format = AudioStreamWav.FormatEnum.Format8Bits,
			Stereo = false
		};
	}

	private AudioStreamWav GenerateItemSound()
	{
		// Pleasant chime - two ascending tones
		int sampleRate = 22050;
		float duration = 0.3f;
		int numSamples = (int)(sampleRate * duration);
		byte[] data = new byte[numSamples];
		
		for (int i = 0; i < numSamples; i++)
		{
			float t = (float)i / sampleRate;
			float freq1 = 523.0f; // C5
			float freq2 = 659.0f; // E5
			
			// First half plays C, second half plays E
			float freq = t < duration / 2 ? freq1 : freq2;
			float value = Mathf.Sin(2 * Mathf.Pi * freq * t);
			
			// Envelope
			float envelope = 1.0f;
			if (t < 0.01f) envelope = t / 0.01f;
			else if (t > duration - 0.05f) envelope = (duration - t) / 0.05f;
			
			data[i] = (byte)(Mathf.Clamp((value * envelope * 0.4f + 1.0f) * 127.5f, 0, 255));
		}
		
		return new AudioStreamWav
		{
			Data = data,
			MixRate = sampleRate,
			Format = AudioStreamWav.FormatEnum.Format8Bits,
			Stereo = false
		};
	}

	private AudioStreamWav GenerateRicochetSound()
	{
		// Quick metallic ping
		int sampleRate = 22050;
		float duration = 0.1f;
		int numSamples = (int)(sampleRate * duration);
		byte[] data = new byte[numSamples];
		
		for (int i = 0; i < numSamples; i++)
		{
			float t = (float)i / sampleRate;
			// High frequency with quick decay
			float value = Mathf.Sin(2 * Mathf.Pi * 1200 * t) * 0.5f
						+ Mathf.Sin(2 * Mathf.Pi * 1800 * t) * 0.3f;
			float envelope = Mathf.Exp(-t * 30.0f);
			
			data[i] = (byte)(Mathf.Clamp((value * envelope * 0.5f + 1.0f) * 127.5f, 0, 255));
		}
		
		return new AudioStreamWav
		{
			Data = data,
			MixRate = sampleRate,
			Format = AudioStreamWav.FormatEnum.Format8Bits,
			Stereo = false
		};
	}

	// Public methods to play sounds
	
	public void PlayShoot()
	{
		_shootPlayer?.Play();
	}

	public void PlayKill()
	{
		_killPlayer?.Play();
	}

	public void PlayHit()
	{
		_hitPlayer?.Play();
	}

	public void PlayItem()
	{
		_itemPlayer?.Play();
	}

	public void PlayRicochet()
	{
		_ricochetPlayer?.Play();
	}
}
