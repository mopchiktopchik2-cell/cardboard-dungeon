# -*- coding: utf-8 -*-
"""Процедурный звук для «Картонного подземелья»: SFX и музыкальные лупы."""
import math
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets" / "Resources" / "Audio"
OUT.mkdir(parents=True, exist_ok=True)
SR = 44100


def t_arr(dur):
    return np.arange(int(SR * dur)) / SR


def sine(freq, dur, phase=0.0):
    t = t_arr(dur)
    if np.isscalar(freq):
        return np.sin(2 * np.pi * freq * t + phase)
    freq = np.asarray(freq)
    return np.sin(2 * np.pi * np.cumsum(freq) / SR + phase)


def sine_n(freq, n, phase=0.0):
    t = np.arange(n) / SR
    return np.sin(2 * np.pi * freq * t + phase)


def saw(freq, dur):
    t = t_arr(dur)
    return 2 * ((t * freq) % 1.0) - 1


def noise(dur, seed=1):
    rng = np.random.default_rng(seed)
    return rng.uniform(-1, 1, int(SR * dur))


def env_ad(n, attack=0.005, decay=0.2, power=2.0):
    a = max(1, int(SR * attack))
    d = max(1, n - a)
    e = np.ones(n)
    e[:a] = np.linspace(0, 1, a) ** 0.5
    e[a:] = np.exp(-np.linspace(0, power * 4, d))
    return e


def env_exp(n, rate=8.0):
    return np.exp(-np.linspace(0, rate, n)) * (1 - np.exp(-np.linspace(0, 200, n)))


def lowpass(x, cutoff):
    a = 1 - math.exp(-2 * math.pi * cutoff / SR)
    y = np.zeros_like(x)
    acc = 0.0
    for i in range(len(x)):
        acc += a * (x[i] - acc)
        y[i] = acc
    return y


def highpass(x, cutoff):
    return x - lowpass(x, cutoff)


def delay(x, time, gain, repeats=3):
    out = x.copy()
    d = int(SR * time)
    for i in range(1, repeats + 1):
        g = gain ** i
        if d * i >= len(x):
            break
        out[d * i:] += x[:-d * i] * g
    return out


def add_at(dst, start, src, gain=1.0):
    if start < 0 or start >= len(dst) or len(src) == 0:
        return
    n = min(len(src), len(dst) - start)
    dst[start:start + n] += src[:n] * gain


def soft(x, drive=1.0):
    x = x * drive
    return np.tanh(x * 1.4) / np.tanh(1.4)


def norm(x, peak=0.8):
    m = np.max(np.abs(x)) + 1e-9
    return x / m * peak


def save(name, x, peak=0.8):
    x = np.asarray(x, dtype=np.float64)
    x = norm(soft(x), peak)
    pcm = (x * 32767).astype(np.int16)
    import wave
    with wave.open(str(OUT / (name + ".wav")), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


def click(name="ui_click", f0=1250, f1=760, dur=0.07, vol=0.35):
    n = int(SR * dur)
    freqs = np.linspace(f0, f1, n)
    x = sine(freqs, dur) * env_exp(n, 22) * vol
    x += noise(dur, 3) * env_exp(n, 60) * 0.08
    save(name, x, 0.55)


def thump(dur=0.18, f0=140, f1=55, vol=0.8):
    n = int(SR * dur)
    f = np.linspace(f0, f1, n)
    x = sine(f, dur) * env_exp(n, 18) * vol
    x += lowpass(noise(dur, 5), 900) * env_exp(n, 45) * 0.4
    return x


def sfx():
    click()
    click("ui_hover", 900, 700, 0.05, 0.20)

    # выстрел мага
    dur = 0.14
    n = int(SR * dur)
    x = sine(np.linspace(1100, 420, n), dur) * env_exp(n, 30) * 0.45
    x += highpass(noise(dur, 7), 1800) * env_exp(n, 60) * 0.25
    save("sfx_shoot", x, 0.55)

    # попадание
    x = thump(0.14, 190, 70, 0.7) + highpass(noise(0.14, 9), 900) * env_exp(int(SR * 0.14), 45) * 0.35
    save("sfx_hit", x, 0.7)

    x = thump(0.18, 110, 48, 0.8) + lowpass(noise(0.18, 11), 1400) * env_exp(int(SR * 0.18), 30) * 0.4
    save("sfx_enemy_hit", x, 0.65)

    # взрыв
    dur = 0.75
    n = int(SR * dur)
    nz = noise(dur, 13)
    low = lowpass(nz, 900) * env_exp(n, 7) * 0.9
    sub = sine(np.linspace(90, 35, n), dur) * env_exp(n, 9) * 0.8
    crack = highpass(nz, 3000) * env_exp(n, 40) * 0.25
    save("sfx_explosion", low + sub + crack, 0.95)

    # фаербол
    dur = 0.45
    n = int(SR * dur)
    nz = lowpass(noise(dur, 17), 1600) * env_exp(n, 8) * 0.6
    x = sine(np.linspace(300, 120, n), dur) * env_exp(n, 12) * 0.3 + nz
    save("sfx_fireball", x, 0.75)

    # лёд
    dur = 0.4
    n = int(SR * dur)
    parts = [sine(f, dur) * env_exp(n, 9 + i * 2) for i, f in enumerate((1760, 2217, 2637))]
    save("sfx_ice", sum(parts) / 3 + highpass(noise(dur, 19), 4000) * env_exp(n, 30) * 0.15, 0.55)

    # молния
    dur = 0.35
    n = int(SR * dur)
    x = highpass(noise(dur, 23), 2200) * env_exp(n, 18) * 0.7
    x += sine(np.linspace(900, 180, n), dur) * env_exp(n, 22) * 0.25
    save("sfx_lightning", x, 0.75)

    # лечение
    dur = 0.7
    n = int(SR * dur)
    x = np.zeros(n)
    for i, f in enumerate((523.25, 659.25, 783.99, 1046.5)):
        start = int(SR * i * 0.09)
        seg = sine_n(f, len(x) - start) * env_exp(len(x) - start, 15) * 0.22
        x[start:] += seg
    save("sfx_heal", x, 0.5)

    # щит
    dur = 0.5
    n = int(SR * dur)
    x = sine(np.linspace(180, 640, n), dur) * env_exp(n, 10) * 0.25
    x += highpass(noise(dur, 29), 2200) * env_exp(n, 18) * 0.2
    save("sfx_shield", x, 0.55)

    # рывок
    dur = 0.22
    n = int(SR * dur)
    x = lowpass(noise(dur, 31), 1800) * env_exp(n, 16) * 0.5
    x += sine(np.linspace(300, 120, n), dur) * env_exp(n, 20) * 0.15
    save("sfx_dash", x, 0.5)

    # смерть врага
    dur = 0.55
    n = int(SR * dur)
    x = sine(np.linspace(280, 60, n), dur) * env_exp(n, 8) * 0.5
    x += lowpass(noise(dur, 37), 700) * env_exp(n, 14) * 0.25
    save("sfx_death", x, 0.6)

    # спавн
    x = thump(0.4, 100, 38, 0.7) + lowpass(noise(0.4, 41), 600) * env_exp(int(SR * 0.4), 10) * 0.4
    save("sfx_spawn", x, 0.8)

    # дверь
    dur = 0.9
    n = int(SR * dur)
    creak = lowpass(noise(dur, 43), 380) * env_exp(n, 5) * 0.6
    creak *= (0.6 + 0.4 * np.sin(2 * np.pi * 9 * t_arr(dur)))
    knock = np.zeros(n)
    k = thump(0.2, 120, 50, 0.7)
    knock[:len(k)] += k
    save("sfx_door", creak + knock, 0.7)

    # подбор/перк
    dur = 0.5
    n = int(SR * dur)
    x = np.zeros(n)
    for i, f in enumerate((659.25, 880, 1318.5)):
        start = int(SR * i * 0.07)
        x[start:] += sine(f, dur - i * 0.07) * env_exp(len(x) - start, 12) * 0.22
    save("sfx_pickup", x, 0.5)

    # волна
    dur = 0.9
    n = int(SR * dur)
    x = (sine(110, dur) + 0.5 * sine(165, dur) + 0.3 * sine(220, dur)) * env_exp(n, 4) * 0.3
    save("sfx_wave", x, 0.65)

    # рёв босса
    dur = 1.3
    n = int(SR * dur)
    f = np.linspace(70, 42, n) * (1 + 0.06 * np.sin(2 * np.pi * 7 * t_arr(dur)))
    x = saw(1, dur) * 0
    ph = np.cumsum(f) / SR
    x = (np.sin(2 * np.pi * ph) + 0.4 * np.sin(4 * np.pi * ph) + 0.2 * np.sin(6 * np.pi * ph))
    x *= env_exp(n, 2.6) * 0.6
    x += lowpass(noise(dur, 47), 500) * env_exp(n, 4) * 0.35
    save("sfx_boss_roar", x, 0.85)

    # взрыв бомбера
    x = thump(0.6, 80, 28, 1.0) + lowpass(noise(0.6, 53), 700) * env_exp(int(SR * 0.6), 6) * 0.8
    save("sfx_bomb", x, 1.0)

    # яд
    dur = 0.45
    n = int(SR * dur)
    x = lowpass(noise(dur, 59), 500) * env_exp(n, 8) * 0.4
    for i in range(5):
        st = int(SR * (0.03 + i * 0.07))
        f = 200 + i * 45
        seg = sine(f, 0.08) * env_exp(int(SR * 0.08), 20) * 0.15
        if st + len(seg) < n:
            x[st:st + len(seg)] += seg
    save("sfx_poison", x, 0.55)

    # победа
    dur = 2.4
    n = int(SR * dur)
    x = np.zeros(n)
    notes = (392, 493.88, 587.33, 783.99, 987.77)
    for i, f in enumerate(notes):
        st = int(SR * i * 0.16)
        n2 = len(x) - st
        seg = (sine_n(f, n2) * 0.6 + sine_n(f * 2, n2) * 0.2)
        x[st:] += seg * env_exp(n2, 2.6) * 0.2
    save("sfx_victory", x, 0.7)

    # поражение
    dur = 2.2
    n = int(SR * dur)
    x = np.zeros(n)
    for i, f in enumerate((293.66, 261.63, 220, 146.83)):
        st = int(SR * i * 0.35)
        n2 = len(x) - st
        x[st:] += sine_n(f, n2) * env_exp(n2, 3) * 0.28
    save("sfx_defeat", x, 0.65)

    # шаг
    dur = 0.09
    x = lowpass(noise(dur, 61), 500) * env_exp(int(SR * dur), 40) * 0.3
    save("sfx_step", x, 0.3)

    # каст
    dur = 0.35
    n = int(SR * dur)
    x = sine(np.linspace(220, 880, n), dur) * env_exp(n, 9) * 0.3
    x += highpass(noise(dur, 67), 1500) * env_exp(n, 20) * 0.15
    save("sfx_cast", x, 0.55)


CACHE = {}
PERC = {}
MIX_GAIN = {
    "kick": 0.30,
    "taiko": 0.27,
    "bass": 0.36,
    "timpani": 0.30,
    "string": 2.1,
    "brass": 2.2,
    "choir": 3.2,
    "lead": 2.7,
    "harp": 1.9,
    "bell": 2.4,
    "snare": 1.0,
    "snare2": 1.0,
    "hat": 2.0,
    "hat2": 2.0,
    "crash": 2.0,
}


def mtof(note):
    return 440.0 * (2.0 ** ((note - 69) / 12.0))



def fft_filter(x, low=20.0, high=18000.0):
    x = np.asarray(x, dtype=np.float64)
    n = len(x)
    if n == 0:
        return x
    spec = np.fft.rfft(x)
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    mask = np.ones_like(freqs)
    if high is not None:
        mask *= 1.0 / (1.0 + (freqs / high) ** 4)
    if low is not None:
        mask *= 1.0 / (1.0 + (low / np.maximum(freqs, 1e-6)) ** 4)
    return np.fft.irfft(spec * mask, n)


def env_adsr(n, attack=0.01, decay=0.1, sustain=0.7, release=0.2):
    e = np.full(n, sustain, dtype=np.float64)
    a = min(n, max(1, int(attack * SR)))
    e[:a] = np.linspace(0.0, 1.0, a)
    d = min(n - a, max(0, int(decay * SR)))
    if d > 0:
        e[a:a + d] = np.linspace(1.0, sustain, d)
    r = min(n, max(1, int(release * SR)))
    e[-r:] *= np.linspace(1.0, 0.0, r)
    return e


def additive(freq, dur, amps, detunes=(0.0,), vib_hz=0.0, vib_depth=0.0,
             max_freq=8000.0, phases=None, seed=1):
    n = int(SR * dur)
    if n <= 0:
        return np.zeros(0)
    t = np.arange(n) / SR
    x = np.zeros(n)
    rng = np.random.default_rng(seed)
    if phases is None:
        phases = rng.uniform(0.0, 2.0 * np.pi, len(amps))
    for det in detunes:
        f = freq * (2.0 ** (det / 1200.0))
        if vib_hz > 0.0:
            phase = 2.0 * np.pi * f * (
                t + vib_depth / (2.0 * np.pi * vib_hz) *
                (1.0 - np.cos(2.0 * np.pi * vib_hz * t))
            )
        else:
            phase = 2.0 * np.pi * f * t
        for k, amp in enumerate(amps, 1):
            if f * k > max_freq:
                break
            x += amp * np.sin(k * phase + phases[k - 1])
    x /= (len(detunes) * (sum(amps) + 1e-9))
    return x



def string_voice(freq, dur, bright=0.5, attack=0.12, release=0.35):
    count = 12 if bright > 0.65 else 9
    amps = [1.0 / (k ** 1.12) for k in range(1, count + 1)]
    x = additive(freq, dur, amps, detunes=(-7.0, 0.0, 7.0), vib_hz=4.3,
                 vib_depth=0.0035, max_freq=4200.0 if bright < 0.6 else 6500.0,
                 seed=int(freq * 7) % 10000)
    return x * env_adsr(len(x), attack, 0.2, 0.78, release)


def brass_voice(freq, dur, attack=0.025, release=0.16, bright=1.0):
    count = 15 if bright > 0.7 else 11
    amps = [1.0 / (k ** 0.82) for k in range(1, count + 1)]
    x = additive(freq, dur, amps, detunes=(-3.0, 3.0), vib_hz=5.2,
                 vib_depth=0.004, max_freq=9000.0, seed=int(freq * 13) % 10000)
    x = soft(x * 1.25, 1.0)
    return x * env_adsr(len(x), attack, 0.12, 0.76, release)


def choir_voice(freq, dur, attack=0.35, release=0.8, dark=0.0):
    formants = ((700.0, 1.0, 260.0), (1120.0, 0.7, 320.0), (2650.0, 0.35, 520.0))
    if dark > 0.5:
        formants = ((430.0, 1.0, 220.0), (820.0, 0.6, 260.0), (2400.0, 0.22, 450.0))
    amps = []
    for k in range(1, 13):
        f = freq * k
        a = 0.10
        for fc, gain, bw in formants:
            a += gain * math.exp(-((f - fc) / bw) ** 2)
        amps.append(a / (k ** 0.25))
    x = additive(freq, dur, amps, detunes=(-8.0, 0.0, 8.0), vib_hz=4.6,
                 vib_depth=0.006, max_freq=5200.0, seed=int(freq * 19) % 10000)
    n = len(x)
    breath = fft_filter(noise(dur, int(freq * 23) % 10000), low=1200.0, high=6000.0)[:n]
    breath *= env_adsr(n, attack, 0.2, 0.6, release) * 0.012
    return x * env_adsr(n, attack, 0.2, 0.72, release) + breath


def harp_voice(freq, dur):
    n = int(SR * dur)
    t = np.arange(n) / SR
    x = np.zeros(n)
    for k in range(1, 9):
        x += (1.0 / (k ** 1.35)) * np.sin(2.0 * np.pi * freq * k * t) * np.exp(-t * (2.8 + 1.1 * k))
    x *= (1.0 - np.exp(-t * 260.0))
    click = fft_filter(noise(dur, int(freq * 31) % 10000), low=3000.0, high=12000.0)[:n]
    return x + click * np.exp(-t * 80.0) * 0.06


def bass_voice(freq, dur, drive=1.0):
    amps = (1.0, 0.5, 0.3, 0.18, 0.1, 0.06)
    x = additive(freq, dur, amps, detunes=(0.0,), max_freq=1400.0,
                 seed=int(freq * 37) % 10000)
    n = len(x)
    t = np.arange(n) / SR
    sub = np.sin(2.0 * np.pi * (freq * 0.5) * t) * 0.35
    x = (x + sub) * env_adsr(n, 0.006, 0.09, 0.65, 0.12)
    return soft(x * drive, 1.0)


def bell_voice(freq, dur=2.6):
    n = int(SR * dur)
    t = np.arange(n) / SR
    partials = ((1.0, 1.0, 1.2), (2.01, 0.5, 1.8), (2.76, 0.35, 2.2),
                (4.07, 0.2, 2.8), (5.43, 0.12, 3.2), (8.9, 0.08, 3.8))
    x = np.zeros(n)
    for ratio, amp, decay in partials:
        x += amp * np.sin(2.0 * np.pi * freq * ratio * t) * np.exp(-t * decay)
    return x * 0.7


def lead_voice(freq, dur, power=1.0):
    a = string_voice(freq, dur, bright=0.9, attack=0.045, release=0.16)
    b = brass_voice(freq, dur, attack=0.02, release=0.12, bright=0.9)
    return (a * 0.72 + b * 0.48) * power


def perc(name, fn):
    if name not in PERC:
        PERC[name] = fn()
    return PERC[name]


def kick_voice():
    dur = 0.38
    n = int(SR * dur)
    t = np.arange(n) / SR
    f = 48.0 + 100.0 * np.exp(-t * 28.0)
    body = np.sin(2.0 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 7.0) * 0.95
    click = fft_filter(noise(dur, 3), low=1800.0, high=11000.0)[:n] * np.exp(-t * 70.0) * 0.25
    return soft(body + click, 1.0)


def taiko_voice():
    dur = 0.6
    n = int(SR * dur)
    t = np.arange(n) / SR
    f = 58.0 + 48.0 * np.exp(-t * 10.0)
    body = np.sin(2.0 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 4.5) * 0.9
    skin = fft_filter(noise(dur, 5), low=80.0, high=900.0)[:n] * np.exp(-t * 9.0) * 0.3
    return soft(body + skin, 1.0)


def timpani_voice(freq):
    dur = 1.6
    n = int(SR * dur)
    t = np.arange(n) / SR
    f = freq * (1.0 + 0.22 * np.exp(-t * 12.0))
    body = np.sin(2.0 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 2.6) * 0.85
    skin = fft_filter(noise(dur, int(freq) % 1000 + 7), low=70.0, high=1200.0)[:n] * np.exp(-t * 5.0) * 0.25
    return soft(body + skin, 1.0)


def snare_voice(seed=1):
    dur = 0.24
    n = int(SR * dur)
    t = np.arange(n) / SR
    body = np.sin(2.0 * np.pi * 185.0 * t) * np.exp(-t * 24.0) * 0.24
    sn = fft_filter(noise(dur, seed), low=1200.0, high=9500.0)[:n] * np.exp(-t * 17.0) * 0.65
    return body + sn


def hat_voice(seed=1, length=0.055, gain=1.0):
    dur = length
    n = int(SR * dur)
    t = np.arange(n) / SR
    return fft_filter(noise(dur, seed), low=7200.0, high=17000.0)[:n] * np.exp(-t * 55.0) * 0.22 * gain


def crash_voice(seed=1):
    dur = 2.0
    n = int(SR * dur)
    t = np.arange(n) / SR
    noise_part = fft_filter(noise(dur, seed), low=3000.0, high=17000.0)[:n]
    metal = (np.sin(2.0 * np.pi * 3720.0 * t) + 0.6 * np.sin(2.0 * np.pi * 5180.0 * t))
    return (noise_part * 0.34 + metal * 0.035) * np.exp(-t * 2.8)


def riser_voice(dur=2.0, f0=180.0, f1=1800.0):
    n = int(SR * dur)
    t = np.arange(n) / SR
    f = f0 + (f1 - f0) * (t / dur) ** 2
    tone = np.sin(2.0 * np.pi * np.cumsum(f) / SR) * 0.3
    air = fft_filter(noise(dur, 77), low=500.0, high=9000.0)[:n] * 0.35
    env = (t / dur) ** 2.2
    return (tone + air) * env


def get_note(kind, midi, dur, **kwargs):
    key = (kind, round(float(midi), 3), round(float(dur), 4),
           tuple(sorted((k, round(v, 4) if isinstance(v, float) else v) for k, v in kwargs.items())))
    if key not in CACHE:
        funcs = {
            "string": string_voice,
            "brass": brass_voice,
            "choir": choir_voice,
            "harp": harp_voice,
            "bass": bass_voice,
            "bell": bell_voice,
            "lead": lead_voice,
        }
        CACHE[key] = funcs[kind](mtof(midi), dur, **kwargs)
    return CACHE[key]


class Mix:
    def __init__(self, n):
        self.n = n
        self.L = np.zeros(n)
        self.R = np.zeros(n)

    def add(self, start, src, gain=1.0, pan=0.0):
        start = int(start)
        if start >= self.n or len(src) == 0:
            return
        n = min(len(src), self.n - start)
        if n <= 0:
            return
        angle = (pan + 1.0) * math.pi * 0.25
        self.L[start:start + n] += src[:n] * (gain * math.cos(angle))
        self.R[start:start + n] += src[:n] * (gain * math.sin(angle))


def add_note(mix, start_sec, dur_sec, midi, kind, gain=1.0, pan=0.0, **kwargs):
    gain *= MIX_GAIN.get(kind, 1.0)
    mix.add(int(SR * start_sec), get_note(kind, midi, dur_sec, **kwargs), gain, pan)


def add_perc(mix, start_sec, name, gain=1.0, pan=0.0):
    funcs = {
        "kick": lambda: perc("kick", kick_voice),
        "taiko": lambda: perc("taiko", taiko_voice),
        "snare": lambda: perc("snare", lambda: snare_voice(11)),
        "snare2": lambda: perc("snare2", lambda: snare_voice(23)),
        "hat": lambda: perc("hat", lambda: hat_voice(31)),
        "hat2": lambda: perc("hat2", lambda: hat_voice(47, 0.035, 0.7)),
        "crash": lambda: perc("crash", lambda: crash_voice(59)),
    }
    gain *= MIX_GAIN.get(name, 1.0)
    mix.add(int(SR * start_sec), funcs[name](), gain, pan)


def add_timpani(mix, start_sec, midi, gain=1.0, pan=0.0):
    gain *= MIX_GAIN.get("timpani", 1.0)
    key = ("timpani", midi)
    if key not in PERC:
        PERC[key] = timpani_voice(mtof(midi))
    mix.add(int(SR * start_sec), PERC[key], gain, pan)


def play_chord(mix, start_sec, dur_sec, notes, kind, gain=1.0, spread=0.5, **kwargs):
    if len(notes) == 1:
        add_note(mix, start_sec, dur_sec, notes[0], kind, gain, 0.0, **kwargs)
        return
    for i, midi in enumerate(notes):
        pan = ((i / (len(notes) - 1)) * 2.0 - 1.0) * spread
        add_note(mix, start_sec, dur_sec, midi, kind, gain, pan, **kwargs)


def play_notes(mix, start_sec, beat, notes, kind, gain=1.0, pan=0.0,
               transpose=0, **kwargs):
    for off, dur, midi, vel in notes:
        add_note(mix, start_sec + off * beat, dur * beat, midi + transpose,
                 kind, gain * vel, pan, **kwargs)


CHORDS = {
    "Dm": (50, 53, 57),
    "Bb": (46, 50, 53),
    "F": (53, 57, 60),
    "C": (48, 52, 55),
    "Gm": (43, 46, 50),
    "A": (45, 49, 52),
    "Eb": (51, 55, 58),
}
ROOTS = {"Dm": 38, "Bb": 34, "F": 41, "C": 36, "Gm": 43, "A": 45, "Eb": 39}


def make_ir(seed, dur=2.4, decay=2.8):
    n = int(SR * dur)
    t = np.arange(n) / SR
    rng = np.random.default_rng(seed)
    ir = rng.standard_normal(n) * np.exp(-t * decay)
    ir = fft_filter(ir, low=55.0, high=7200.0)
    for delay, gain in ((0.011, 0.55), (0.019, 0.4), (0.031, 0.28),
                        (0.047, 0.2), (0.071, 0.14)):
        idx = int(SR * delay)
        if idx < n:
            ir[idx] += gain
    ir /= (np.sqrt(np.sum(ir * ir)) + 1e-9)
    return ir


def convolve_fft(x, ir):
    n = len(x) + len(ir) - 1
    size = 1 << (n - 1).bit_length()
    spec = np.fft.rfft(x, size) * np.fft.rfft(ir, size)
    return np.fft.irfft(spec, size)[:len(x)]


def reverb(L, R, amount=0.28):
    irL = make_ir(101)
    irR = make_ir(202)
    wetL = convolve_fft(L, irL)
    wetR = convolve_fft(R, irR)
    wetL, wetR = wetL * 0.9 + wetR * 0.1, wetR * 0.9 + wetL * 0.1
    return L + wetL * amount, R + wetR * amount


def finish(name, mix, loop_sec, tail_sec=3.0, reverb_amount=0.28, peak=0.9):
    n = int(SR * loop_sec)
    tail = int(SR * tail_sec)
    L, R = reverb(mix.L, mix.R, reverb_amount)
    L[:tail] += L[n:n + tail]
    R[:tail] += R[n:n + tail]
    L, R = L[:n], R[:n]
    L = fft_filter(L, low=38.0, high=18000.0)
    R = fft_filter(R, low=38.0, high=18000.0)
    L = soft(L * 1.12, 1.0)
    R = soft(R * 1.12, 1.0)
    m = max(np.max(np.abs(L)), np.max(np.abs(R))) + 1e-9
    L = L / m * peak
    R = R / m * peak
    # Crossfade the last 20 ms into the beginning and shorten the clip by
    # that amount.  This makes the loop point continuous.
    f = int(SR * 0.02)
    if f < len(L):
        fade = np.linspace(0.0, 1.0, f)
        head_l = L[:f].copy()
        head_r = R[:f].copy()
        tail_l = L[-f:].copy()
        tail_r = R[-f:].copy()
        L = L[:-f].copy()
        R = R[:-f].copy()
        L[:f] = tail_l * (1.0 - fade) + head_l * fade
        R[:f] = tail_r * (1.0 - fade) + head_r * fade
    save_stereo(name, L, R)


def save_stereo(name, L, R):
    L = np.clip(L, -1.0, 1.0)
    R = np.clip(R, -1.0, 1.0)
    pcm = np.empty(len(L) * 2, dtype=np.int16)
    pcm[0::2] = np.round(L * 32767.0).astype(np.int16)
    pcm[1::2] = np.round(R * 32767.0).astype(np.int16)
    import wave
    with wave.open(str(OUT / (name + ".wav")), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


# ---------------------------------------------------------------------------
# Tracks
# ---------------------------------------------------------------------------

def music_dungeon():
    bpm = 76
    beat = 60.0 / bpm
    bars = 16
    loop = bars * 4 * beat
    mix = Mix(int(SR * (loop + 3.0)))
    prog = ["Dm", "Bb", "F", "C"] * 4

    # Low drone and distant heartbeat.
    drone = additive(mtof(38), loop, (1.0, 0.45, 0.22, 0.1), detunes=(-5.0, 5.0),
                     vib_hz=0.09, vib_depth=0.002, max_freq=700.0, seed=7)
    mix.add(0, drone * 0.35, 0.45, 0.0)

    for bar in range(bars):
        chord = prog[bar]
        root = ROOTS[chord]
        notes = CHORDS[chord]
        st = bar * 4 * beat
        intensity = min(1.0, 0.25 + bar / 12.0)

        # Low strings, half notes.
        for b, off in ((0, 0), (2, 7)):
            add_note(mix, st + b * beat, 2.0 * beat, root + off, "string", 0.19 * intensity,
                     -0.18, bright=0.25, attack=0.18, release=0.4)
        # Choir enters after the first phrase.
        if bar >= 4:
            play_chord(mix, st, 4.0 * beat, [n + 12 for n in notes], "choir",
                       0.12 * intensity, spread=0.65, attack=0.5, release=0.9)
        # High strings pad in the middle section.
        if bar >= 8:
            play_chord(mix, st, 4.0 * beat, [n + 24 for n in notes], "string",
                       0.085 * intensity, spread=0.7, bright=0.75, attack=0.3, release=0.7)
        # Timpani on the first beat of every second bar.
        if bar % 2 == 0:
            add_timpani(mix, st, root, 0.42 * intensity, -0.1)
        # Heartbeat.
        for b in (0, 2):
            add_perc(mix, st + b * beat, "kick", 0.15 + 0.08 * intensity, 0.0)
        # Harp arpeggios after the first phrase.
        if bar >= 4:
            arp = [notes[0] + 12, notes[1] + 12, notes[2] + 12, notes[1] + 24,
                   notes[2] + 12, notes[1] + 12, notes[0] + 12, notes[1] + 12]
            for i, midi in enumerate(arp):
                add_note(mix, st + i * beat * 0.5, 0.9 * beat, midi, "harp",
                         0.045 * intensity, -0.55 if i % 2 == 0 else 0.55)
        # Bell at phrase boundaries.
        if bar % 4 == 0:
            add_note(mix, st, 2.5, notes[2] + 24, "bell", 0.08, 0.45)
            add_note(mix, st, 2.5, notes[0] + 24, "bell", 0.06, -0.45)

    melody = [
        (0, 2.0, 74, 1.0), (2, 2.0, 77, 0.9), (4, 3.0, 81, 1.0), (7, 1.0, 79, 0.8),
        (8, 2.0, 77, 0.95), (10, 2.0, 76, 0.85), (12, 4.0, 74, 1.0),
        (16, 2.0, 70, 0.9), (18, 2.0, 74, 0.9), (20, 2.0, 77, 0.95), (22, 2.0, 76, 0.8),
        (24, 2.0, 72, 0.85), (26, 2.0, 74, 0.9), (28, 4.0, 69, 1.0),
        (32, 2.0, 74, 1.0), (34, 2.0, 77, 0.9), (36, 3.0, 81, 1.0), (39, 1.0, 84, 0.85),
        (40, 2.0, 82, 0.95), (42, 2.0, 81, 0.9), (44, 4.0, 79, 1.0),
        (48, 2.0, 77, 0.95), (50, 2.0, 76, 0.85), (52, 2.0, 74, 0.9), (54, 2.0, 72, 0.8),
        (56, 2.0, 74, 0.9), (58, 2.0, 69, 0.8), (60, 4.0, 74, 1.0),
    ]
    play_notes(mix, 0, beat, melody, "lead", 0.21, 0.0, transpose=0)

    # Riser into the middle and the loop point.
    for t in (7.5 * 4 * beat, 15.5 * 4 * beat):
        mix.add(int(SR * t), riser_voice(2.0, 140.0, 900.0), 0.14, 0.0)
    finish("music_dungeon", mix, loop, 3.0, 0.42, 0.88)


def music_combat():
    bpm = 132
    beat = 60.0 / bpm
    bars = 24
    loop = bars * 4 * beat
    mix = Mix(int(SR * (loop + 3.0)))
    prog = ["Dm", "Bb", "F", "C", "Dm", "Bb", "F", "C",
            "Bb", "F", "Gm", "A", "Bb", "F", "C", "Dm",
            "Dm", "Bb", "F", "C", "Gm", "A", "Dm", "Dm"]

    melody_a = [
        (0, 1.5, 74, 1.0), (1.5, 0.5, 77, 0.9), (2, 1.0, 81, 1.0), (3, 1.0, 79, 0.85),
        (4, 1.0, 77, 0.95), (5, 1.0, 76, 0.85), (6, 2.0, 74, 1.0),
        (8, 1.0, 70, 0.9), (9, 1.0, 74, 0.9), (10, 1.0, 77, 0.95), (11, 1.0, 76, 0.8),
        (12, 1.0, 72, 0.85), (13, 1.0, 74, 0.9), (14, 2.0, 69, 1.0),
        (16, 1.0, 74, 1.0), (17, 1.0, 77, 0.9), (18, 1.0, 81, 1.0), (19, 1.0, 84, 0.9),
        (20, 1.0, 82, 0.95), (21, 1.0, 81, 0.9), (22, 2.0, 79, 1.0),
        (24, 1.0, 77, 0.95), (25, 1.0, 76, 0.85), (26, 1.0, 74, 0.9), (27, 1.0, 73, 0.85),
        (28, 1.0, 74, 0.95), (29, 1.0, 69, 0.8), (30, 2.0, 74, 1.0),
    ]
    melody_b = [
        (0, 0.5, 82, 1.0), (0.5, 0.5, 81, 0.9), (1, 1.0, 79, 0.95), (2, 0.5, 77, 0.9),
        (2.5, 0.5, 76, 0.85), (3, 1.0, 74, 0.95), (4, 0.5, 73, 0.9), (4.5, 0.5, 74, 0.9),
        (5, 1.0, 77, 0.95), (6, 2.0, 81, 1.0),
        (8, 0.5, 84, 1.0), (8.5, 0.5, 82, 0.9), (9, 1.0, 81, 0.95), (10, 0.5, 79, 0.9),
        (10.5, 0.5, 77, 0.85), (11, 1.0, 76, 0.95), (12, 0.5, 74, 0.9), (12.5, 0.5, 73, 0.9),
        (13, 1.0, 74, 0.95), (14, 2.0, 79, 1.0),
        (16, 0.5, 86, 1.0), (16.5, 0.5, 84, 0.9), (17, 1.0, 82, 0.95), (18, 0.5, 81, 0.9),
        (18.5, 0.5, 79, 0.85), (19, 1.0, 77, 0.95), (20, 0.5, 76, 0.9), (20.5, 0.5, 74, 0.9),
        (21, 1.0, 73, 0.95), (22, 2.0, 74, 1.0),
    ]

    for bar in range(bars):
        chord = prog[bar]
        root = ROOTS[chord]
        notes = CHORDS[chord]
        st = bar * 4 * beat
        intro = bar < 4
        b_section = 8 <= bar < 16
        breakdown = 12 <= bar < 16
        climax = bar >= 16

        # Drums: sparse intro, full main section, stripped build, huge climax.
        if intro or breakdown:
            for b in (0, 2):
                add_perc(mix, st + b * beat, "kick", 0.72, 0.0)
        else:
            for b in range(4):
                add_perc(mix, st + b * beat, "kick", 0.78, 0.0)
        if climax:
            for b in (1.0, 1.25, 1.5, 1.75, 3.0, 3.25, 3.5, 3.75):
                add_perc(mix, st + b * beat, "kick", 0.22, 0.0)
        elif b_section and not breakdown:
            for b in (3.0, 3.25, 3.5, 3.75):
                add_perc(mix, st + b * beat, "kick", 0.28, 0.0)
        if not intro and not breakdown:
            for b in (1, 3):
                add_perc(mix, st + b * beat, "snare", 0.58, 0.05)
            for b in (0.75, 1.75, 2.75, 3.75):
                add_perc(mix, st + b * beat, "snare2", 0.12, -0.1)
        if breakdown:
            for i in range(8):
                add_perc(mix, st + (2.0 + i * 0.25) * beat, "snare2", 0.08 + i * 0.02, 0.0)
                add_perc(mix, st + (2.0 + i * 0.25) * beat, "taiko", 0.10 + i * 0.015, 0.0)
        for b in range(8):
            add_perc(mix, st + b * beat * 0.5, "hat", 0.55 if intro else 0.9, 0.25)
        if (b_section and not breakdown) or climax:
            for b in range(16):
                add_perc(mix, st + b * beat * 0.25, "hat2", 0.45, -0.25)
        if bar % 4 == 0:
            add_perc(mix, st, "crash", 0.75, -0.15)
            add_timpani(mix, st, root, 0.55, -0.2)
        if bar % 4 == 2 and not breakdown:
            add_perc(mix, st + 2.0 * beat, "taiko", 0.35, -0.2)
            add_perc(mix, st + 3.5 * beat, "taiko", 0.28, 0.2)
        if bar % 8 == 7 or bar == 15:
            for i in range(6):
                add_perc(mix, st + (3.0 + i * 0.16) * beat, "snare", 0.25 + i * 0.05, 0.0)

        # Bass ostinato.
        offsets = (0, 0, 7, 0, 0, 12, 7, 0)
        bass_gain = 0.34 if breakdown else (0.50 if climax else 0.42)
        for i, off in enumerate(offsets):
            add_note(mix, st + i * beat * 0.5, 0.42 * beat, root + off, "bass",
                     bass_gain, 0.0, drive=1.1)
        if b_section and not breakdown:
            for i in range(8):
                add_note(mix, st + (3.0 + i * 0.125) * beat, 0.2 * beat, root, "bass",
                         0.3, 0.0, drive=1.2)

        # Low strings and a bright high-string ostinato.
        for b, off in ((0, 0), (2, 7)):
            add_note(mix, st + b * beat, 2.0 * beat, root + off, "string",
                     0.12, -0.25, bright=0.3, attack=0.08, release=0.25)
        if b_section and not breakdown:
            for b in range(8):
                add_note(mix, st + b * beat * 0.5, 0.4 * beat, root + (0 if b % 2 == 0 else 7),
                         "string", 0.08, 0.3, bright=0.35, attack=0.02, release=0.1)
        if bar >= 8 and not breakdown:
            for b in range(8):
                midi = notes[b % 3] + 24
                add_note(mix, st + b * beat * 0.5, 0.36 * beat, midi, "string",
                         0.06, -0.55 if b % 2 == 0 else 0.55, bright=0.9,
                         attack=0.015, release=0.08)
        # High strings chord pad.
        if bar >= 4:
            play_chord(mix, st, 4.0 * beat, [n + 12 for n in notes], "string",
                       0.12, spread=0.75, bright=0.8, attack=0.15, release=0.35)
        # Choir.
        if bar >= 4:
            play_chord(mix, st, 4.0 * beat, [n + 12 for n in notes], "choir",
                       0.12 if not climax else 0.15, spread=0.8, attack=0.35, release=0.7)
        # Brass stabs.
        for b in (0.0, 1.5, 2.5):
            play_chord(mix, st + b * beat, 0.38 * beat, [n + 12 for n in notes],
                       "brass", 0.15, spread=0.45, attack=0.02, release=0.1)
        if bar % 4 == 0:
            play_chord(mix, st, 1.2 * beat, [n + 12 for n in notes], "brass",
                       0.20, spread=0.35, attack=0.02, release=0.2)
        # Harp arpeggio and high bell sparkle.
        arp = [notes[0] + 24, notes[1] + 24, notes[2] + 24, notes[1] + 36,
               notes[2] + 24, notes[1] + 24, notes[0] + 24, notes[2] + 24]
        for i, midi in enumerate(arp):
            add_note(mix, st + i * beat * 0.5, 0.42 * beat, midi, "harp",
                     0.05, -0.5 if i % 2 == 0 else 0.5)
        if bar % 2 == 0:
            add_note(mix, st, 1.4, notes[2] + 36, "bell", 0.04,
                     0.5 if bar % 4 == 0 else -0.5)

    # Melody: A, B, climax.
    play_notes(mix, 0, beat, melody_a, "lead", 0.30, 0.0)
    play_notes(mix, 8 * 4 * beat, beat, melody_b, "lead", 0.32, 0.0)
    play_notes(mix, 16 * 4 * beat, beat, melody_a, "lead", 0.36, 0.0, transpose=12)
    # Low octave doubles for weight.
    play_notes(mix, 0, beat, melody_a, "string", 0.11, -0.15, transpose=-12,
               bright=0.35, attack=0.06, release=0.2)
    play_notes(mix, 16 * 4 * beat, beat, melody_a, "string", 0.13, -0.15,
               bright=0.35, attack=0.06, release=0.2)

    # Risers into section changes.
    for bar in (7, 15, 23):
        mix.add(int(SR * (bar * 4 * beat + 2.5 * beat)), riser_voice(2.0, 180.0, 1600.0), 0.12, 0.0)
    finish("music_combat", mix, loop, 3.0, 0.28, 0.9)


def music_boss():
    bpm = 148
    beat = 60.0 / bpm
    bars = 24
    loop = bars * 4 * beat
    mix = Mix(int(SR * (loop + 3.0)))
    prog = ["Dm", "Bb", "Gm", "A", "Dm", "Bb", "Gm", "A",
            "Bb", "Gm", "Dm", "A", "Bb", "Eb", "Dm", "A",
            "Dm", "Bb", "Gm", "A", "Bb", "A", "Dm", "Dm"]

    motif = [
        (0, 0.5, 74, 1.0), (0.5, 0.5, 77, 0.9), (1, 0.5, 76, 0.9), (1.5, 0.5, 74, 0.85),
        (2, 0.5, 73, 0.95), (2.5, 0.5, 74, 0.9), (3, 0.5, 69, 0.85), (3.5, 0.5, 74, 0.9),
        (4, 0.5, 77, 0.95), (4.5, 0.5, 79, 0.9), (5, 0.5, 81, 0.95), (5.5, 0.5, 79, 0.85),
        (6, 0.5, 77, 0.9), (6.5, 0.5, 76, 0.85), (7, 0.5, 74, 0.9), (7.5, 0.5, 73, 0.85),
        (8, 0.5, 74, 1.0), (8.5, 0.5, 77, 0.9), (9, 0.5, 81, 0.95), (9.5, 0.5, 84, 0.9),
        (10, 0.5, 82, 0.9), (10.5, 0.5, 81, 0.85), (11, 0.5, 79, 0.9), (11.5, 0.5, 77, 0.85),
        (12, 0.5, 76, 0.9), (12.5, 0.5, 74, 0.85), (13, 0.5, 73, 0.9), (13.5, 0.5, 74, 0.9),
        (14, 1.0, 69, 0.9), (15, 1.0, 74, 1.0),
    ]

    for bar in range(bars):
        chord = prog[bar]
        root = ROOTS[chord]
        notes = CHORDS[chord]
        st = bar * 4 * beat
        intro = bar < 4
        build = 4 <= bar < 8
        intense = 8 <= bar < 12
        breakdown = 12 <= bar < 16
        climax = bar >= 16

        # Heavy drums: sparse intro, full build, double-kick assault,
        # stripped breakdown, then the final climax.
        if breakdown:
            for i in range(8):
                add_perc(mix, st + (2.0 + i * 0.25) * beat, "taiko", 0.16 + i * 0.02, 0.0)
                add_perc(mix, st + (2.0 + i * 0.25) * beat, "snare2", 0.06 + i * 0.01, 0.0)
        elif intro:
            for b in (0, 2):
                add_perc(mix, st + b * beat, "kick", 0.68, 0.0)
        else:
            for b in range(4):
                add_perc(mix, st + b * beat, "kick", 0.78, 0.0)
        if intense or climax:
            for b in (0.0, 0.25, 0.5, 0.75, 2.0, 2.25, 2.5, 2.75):
                add_perc(mix, st + b * beat, "kick", 0.25, 0.0)
        if climax:
            for b in (1.0, 1.25, 1.5, 1.75, 3.0, 3.25, 3.5, 3.75):
                add_perc(mix, st + b * beat, "kick", 0.20, 0.0)
        if not intro and not breakdown:
            for b in (1, 3):
                add_perc(mix, st + b * beat, "snare", 0.65, 0.0)
            for b in (0.75, 1.75, 2.75, 3.75):
                add_perc(mix, st + b * beat, "snare2", 0.16, 0.1)
        for b in range(8):
            add_perc(mix, st + b * beat * 0.5, "hat", 0.5 if intro else 0.75, -0.25)
        if (intense or climax) and not breakdown:
            for b in range(16):
                add_perc(mix, st + b * beat * 0.25, "hat2", 0.5, 0.25)
        if bar % 4 == 0:
            add_perc(mix, st, "crash", 0.85, 0.1)
            add_timpani(mix, st, root, 0.65, 0.0)
        if bar % 4 == 2 and not breakdown:
            add_perc(mix, st + 2.0 * beat, "taiko", 0.55, -0.2)
            add_perc(mix, st + 3.5 * beat, "taiko", 0.45, 0.2)
        if bar % 8 == 7 or bar == 15:
            for i in range(8):
                add_perc(mix, st + (2.0 + i * 0.25) * beat, "snare", 0.2 + i * 0.045, 0.0)
                add_perc(mix, st + (2.0 + i * 0.25) * beat, "taiko", 0.25 + i * 0.04, 0.0)

        # Distorted bass.
        offsets = (0, 0, 7, 0, 0, 12, 7, 0, 0, 0, 7, 0, 0, 12, 7, 0)
        if breakdown:
            add_note(mix, st, 4.0 * beat, root, "bass", 0.20, 0.0, drive=1.1)
        else:
            for i, off in enumerate(offsets):
                add_note(mix, st + i * beat * 0.25, 0.22 * beat, root + off, "bass",
                         0.46, 0.0, drive=1.35)
        # Low choir chant.
        if bar >= 4 and not breakdown:
            for b in (0, 1, 2, 3):
                play_chord(mix, st + b * beat, 0.42 * beat, [root + 12, root + 19],
                           "choir", 0.15, spread=0.35, dark=1.0, attack=0.05, release=0.18)
        # High choir pad.
        if bar >= 8:
            play_chord(mix, st, 4.0 * beat, [n + 12 for n in notes], "choir",
                       0.12 if breakdown else 0.13, spread=0.8, attack=0.4, release=0.8)
        # Strings.
        for b, off in ((0, 0), (2, 7)):
            add_note(mix, st + b * beat, 2.0 * beat, root + off, "string",
                     0.14, -0.3, bright=0.3, attack=0.06, release=0.25)
        if intense or climax:
            for b in range(8):
                add_note(mix, st + b * beat * 0.5, 0.35 * beat, root + (0 if b % 2 == 0 else 7),
                         "string", 0.10, 0.35, bright=0.4, attack=0.015, release=0.08)
            for b in range(16):
                midi = notes[b % 3] + 24
                add_note(mix, st + b * beat * 0.25, 0.18 * beat, midi, "string",
                         0.05, -0.55 if b % 2 == 0 else 0.55, bright=0.95,
                         attack=0.01, release=0.05)
        if bar >= 8 and not breakdown:
            play_chord(mix, st, 4.0 * beat, [n + 24 for n in notes], "string",
                       0.08, spread=0.8, bright=0.85, attack=0.12, release=0.3)
        if breakdown:
            play_chord(mix, st, 4.0 * beat, [n + 12 for n in notes], "string",
                       0.08, spread=0.7, bright=0.75, attack=0.4, release=0.8)
        # Brass stabs and low-brass weight.
        if not breakdown:
            for b in (0.0, 1.5, 2.5):
                play_chord(mix, st + b * beat, 0.3 * beat, [n + 12 for n in notes],
                           "brass", 0.18, spread=0.4, attack=0.015, release=0.08)
        if bar % 4 == 0:
            play_chord(mix, st, 1.0 * beat, [n + 12 for n in notes], "brass",
                       0.24, spread=0.35, attack=0.015, release=0.18)
        if breakdown:
            play_chord(mix, st, 4.0 * beat, notes, "brass", 0.12,
                       spread=0.5, attack=0.05, release=0.5)
        # High bell / gong.
        if bar % 4 == 0:
            add_note(mix, st, 1.8, notes[0] + 36, "bell", 0.05, 0.5)
        if bar == 12:
            add_note(mix, st, 2.8, root + 12, "bell", 0.08, -0.4)
        # Harp sparkle during the assault.
        if (intense or climax) and not breakdown:
            arp = [notes[0] + 24, notes[1] + 24, notes[2] + 24, notes[1] + 36,
                   notes[2] + 24, notes[1] + 24, notes[0] + 24, notes[2] + 24]
            for i, midi in enumerate(arp):
                add_note(mix, st + i * beat * 0.5, 0.3 * beat, midi, "harp",
                         0.04, -0.5 if i % 2 == 0 else 0.5)

    breakdown_motif = [
        (0, 2.0, 74, 1.0), (2, 2.0, 72, 0.9), (4, 2.0, 70, 0.95), (6, 2.0, 69, 0.9),
        (8, 2.0, 67, 0.95), (10, 2.0, 65, 0.9), (12, 2.0, 64, 0.9), (14, 2.0, 69, 1.0),
    ]
    # Aggressive lead, doubled in octaves.
    play_notes(mix, 0, beat, motif, "lead", 0.32, 0.0)
    play_notes(mix, 4 * 4 * beat, beat, motif, "lead", 0.34, 0.0)
    play_notes(mix, 8 * 4 * beat, beat, motif, "lead", 0.36, 0.0, transpose=12)
    play_notes(mix, 12 * 4 * beat, beat, breakdown_motif, "lead", 0.24, 0.0)
    play_notes(mix, 16 * 4 * beat, beat, motif, "lead", 0.38, 0.0)
    play_notes(mix, 20 * 4 * beat, beat, motif, "lead", 0.40, 0.0, transpose=12)
    play_notes(mix, 0, beat, motif, "brass", 0.10, -0.2)
    play_notes(mix, 8 * 4 * beat, beat, motif, "brass", 0.12, -0.2, transpose=12)
    play_notes(mix, 16 * 4 * beat, beat, motif, "brass", 0.13, -0.2)
    play_notes(mix, 20 * 4 * beat, beat, motif, "brass", 0.14, -0.2, transpose=12)
    play_notes(mix, 12 * 4 * beat, beat, breakdown_motif, "string", 0.10, -0.15,
               bright=0.4, attack=0.08, release=0.4)

    for bar in (7, 15, 23):
        mix.add(int(SR * (bar * 4 * beat + 2.0 * beat)), riser_voice(2.0, 120.0, 1400.0), 0.15, 0.0)
    finish("music_boss", mix, loop, 3.0, 0.3, 0.92)


if __name__ == "__main__":
    sfx()
    music_dungeon()
    music_boss()
    music_combat()
    print("audio:", len(list(OUT.glob("*.wav"))), "files")
    for f in sorted(OUT.glob("*.wav")):
        print(f.name, round(f.stat().st_size / 1024), "KB")
