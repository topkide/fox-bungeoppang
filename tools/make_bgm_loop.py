"""배경음악에서 끊김 없이 반복되는 구간을 잘라 게임 형식(Vorbis · 32,000 Hz · 모노 · 품질 0 ≈ 42 kbps)으로 만든다.

  python3 tools/make_bgm_loop.py 입력.mp4|wav|mp3 audio/bgm/bgm_region01_alley --length 26.1731

- 시작: 처음 소리가 나는 곳 5 ms 앞 (--start 초로 직접 지정 가능)
- 반복 길이(--length): 곡이 첫 소절을 다시 시작하는 곳까지. 동네 골목 곡은 9마디 = 26.1731초
- 이음매: 반복 끝에서 이어지는 소리를 처음 --xfade초 동안 처음 소리로 바꿔 줌 (울림이 뚝 끊기지 않게)
- 크기: 가장 큰 소리를 -1 dBFS로
- 결과: <이름>.wav (32 kHz 모노 16비트, 유니티에 넣는 원본) + <이름>.ogg (Vorbis q0)
"""
import argparse, subprocess, wave
import numpy as np

SR, OUT_SR = 48000, 32000
ap = argparse.ArgumentParser()
ap.add_argument('src'); ap.add_argument('out')
ap.add_argument('--length', type=float, required=True)
ap.add_argument('--start', type=float)
ap.add_argument('--xfade', type=float, default=0.15)
a = ap.parse_args()

dec = lambda args, inp=None: subprocess.run(['ffmpeg', '-v', 'error', *args], input=inp, capture_output=True, check=True).stdout
x = np.frombuffer(dec(['-i', a.src, '-vn', '-ac', '1', '-ar', str(SR), '-f', 'f32le', '-']), np.float32).astype(np.float64)
s = int(round(a.start * SR)) if a.start is not None else max(0, int(np.argmax(np.abs(x) > 1e-4)) - SR * 5 // 1000)
L, X = int(round(a.length * SR)), int(round(a.xfade * SR))
assert s + L + X <= len(x), '반복 길이 + 이음매가 파일보다 김'

body = x[s:s + L].copy()
f = np.linspace(0, 1, X)
body[:X] = x[s + L:s + L + X] * (1 - f) + x[s:s + X] * f
body *= 10 ** (-1 / 20) / np.abs(body).max()

# 세 번 이어 붙여 줄인 뒤 가운데 한 바퀴만: 줄이는 필터가 이음매를 끊긴 끝으로 보지 않게
tiled = np.tile(body, 3).astype(np.float32).tobytes()
y = np.frombuffer(dec(['-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', '-', '-af', f'aresample={OUT_SR}:resampler=soxr', '-f', 'f32le', '-'], tiled), np.float32)
n = int(round(L * OUT_SR / SR))
z = np.clip(y[n:2 * n], -1, 1)
assert abs(z[0] - z[-1]) < 0.02, '이음매에서 소리가 튐'

with wave.open(a.out + '.wav', 'wb') as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(OUT_SR); w.writeframes((z * 32767).astype(np.int16).tobytes())
dec(['-y', '-i', a.out + '.wav', '-c:a', 'libvorbis', '-q:a', '0', a.out + '.ogg'])
print(f'시작 {s / SR:.3f}s · 길이 {n / OUT_SR:.3f}s · {a.out}.wav / .ogg')
