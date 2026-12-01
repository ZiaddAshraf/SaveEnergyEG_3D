"""Create the original, seamless 32-second room music loop."""

import math
import struct
import wave
from pathlib import Path

SAMPLE_RATE = 22050
BEAT = 0.5
DURATION = 32
OUT = Path(__file__).resolve().parents[1] / "Assets/Resources/Audio/CalmRoomLoop.wav"

# A quiet four-chord progression, with sparse, rounded notes over a soft pad.
CHORDS = [
    (130.81, 164.81, 196.00),  # C
    (110.00, 130.81, 164.81),  # Am
    (87.31, 130.81, 174.61),   # F
    (98.00, 146.83, 196.00),   # G
]
MELODY = [
    392.00, 329.63, 261.63, 329.63,
    349.23, 329.63, 261.63, 220.00,
    261.63, 349.23, 392.00, 349.23,
    293.66, 329.63, 392.00, 329.63,
]


def pluck(freq: float, age: float) -> float:
    if age < 0 or age > 1.35:
        return 0.0
    attack = min(1.0, age / 0.025)
    fade = math.exp(-age * 2.9)
    phase = 2 * math.pi * freq * age
    return attack * fade * (math.sin(phase) + 0.16 * math.sin(2 * phase))


def sample(t: float) -> float:
    chord = CHORDS[int(t // 8) % 4]
    pad = sum(math.sin(2 * math.pi * f * t) for f in chord) / 3
    pad *= 0.055 * (0.65 + 0.35 * math.sin(math.pi * (t % 8) / 8) ** 2)

    step = int(t // BEAT)
    bell = 0.0
    for s in (step, step - 1, step - 2):
        if s < 0 or s % 4 != 0:
            continue
        freq = MELODY[(s // 4) % len(MELODY)]
        bell += 0.15 * pluck(freq, t - s * BEAT)

    bass_step = int(t // 2)
    bass_age = t - bass_step * 2
    bass = 0.05 * pluck(chord[0], bass_age)
    # A tiny edge fade avoids a click at the looping seam.
    edge = min(1.0, t / 0.08, (DURATION - t) / 0.08)
    return max(-1.0, min(1.0, (pad + bell + bass) * edge))


def main() -> None:
    OUT.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(OUT), "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(SAMPLE_RATE)
        for i in range(DURATION * SAMPLE_RATE):
            wav.writeframesraw(struct.pack("<h", round(sample(i / SAMPLE_RATE) * 32767)))
    print(OUT)


if __name__ == "__main__":
    main()
