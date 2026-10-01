"""Turn the downloaded field recordings into seamless, level-matched loops.

Sources (see Documentation/ASSETS.md):
  Downloads/Audio/rain_leaves.wav        "Rain on leaves (Gravity Sound)", Wikimedia Commons, CC BY 4.0
  Downloads/Audio/fountain_toulouse.ogg  "Fountain in toulouse", Wikimedia Commons, public domain
Requires ffmpeg and numpy. Run from the project root: python3 Tools/prepare_audio.py
"""
import subprocess
import numpy as np
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RATE = 44100


def decode(path, channels, filters):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', str(path), '-af', filters, '-ac', str(channels), '-ar', str(RATE),
                          '-f', 'f32le', '-'], check=True, capture_output=True).stdout
    return np.frombuffer(raw, dtype=np.float32).reshape(-1, channels)


def seamless(audio, start, length, fade):
    """Loop of `length` seconds whose end flows into its start through an equal-power crossfade."""
    s, n, x = int(start * RATE), int(length * RATE), int(fade * RATE)
    segment = audio[s:s + n + x]
    t = np.linspace(0, np.pi / 2, x)[:, None]
    blended = segment[n:n + x] * np.cos(t) + segment[:x] * np.sin(t)
    return np.concatenate([blended, segment[x:n]])


def encode(audio, path, peak_db):
    audio = audio * (10 ** (peak_db / 20) / np.abs(audio).max())
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(RATE), '-ac', str(audio.shape[1]), '-i', '-',
                    '-c:a', 'libvorbis', '-q:a', '5', str(path)], input=audio.astype(np.float32).tobytes(), check=True)
    print('WROTE', path, round(len(audio) / RATE, 1), 's')


out = ROOT / 'Assets/CasaPatio/Audio'
# Rain: stereo bed, high frequencies softened so it reads as gentle rain rather than hiss.
rain = decode(ROOT / 'Downloads/Audio/rain_leaves.wav', 2, 'highpass=f=90,lowpass=f=9000,treble=g=-4:f=5000')
encode(seamless(rain, 6, 60, 4), out / 'rain_ambience.ogg', -4)
# Fountain: mono source for 3D spatialisation.
fountain = decode(ROOT / 'Downloads/Audio/fountain_toulouse.ogg', 1, 'highpass=f=120,lowpass=f=11000')
encode(seamless(fountain, 5, 24, 3), out / 'fountain_water.ogg', -3)
