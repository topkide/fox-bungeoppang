"""효과음·배경음악 정리: 앞 무음 자르기 + 피크 맞추기 (+ 배경음악은 이음새 없는 반복).

    python tools/prep_audio.py 원본.mp3 audio/sfx/sfx_coin.mp3
    python tools/prep_audio.py 원본.mp3 audio/bgm/bgm_stall_loop.mp3 --loop
    python tools/prep_audio.py 원본.mp3 audio/voice/tut_1.mp3 --voice   # 대사: 앞뒤 무음 자르기

ffmpeg(libmp3lame)과 numpy가 필요하다.
"""
import subprocess, sys, wave
import numpy as np

SR = 44100


def load(path, ch):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', path, '-ac', str(ch), '-ar', str(SR), '-f', 'f32le', '-'],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, ch).copy()


def save(x, path, bitrate):
    tmp = path + '.tmp.wav'
    with wave.open(tmp, 'wb') as w:
        w.setnchannels(x.shape[1]); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', tmp, '-c:a', 'libmp3lame', '-b:a', bitrate, path], check=True)
    subprocess.run(['rm', tmp])


def sfx(x):
    m = np.abs(x[:, 0]); pk = m.max()
    x = x[max(0, int(np.argmax(m > pk * 0.05)) - int(0.005 * SR)):]   # 앞 무음 자르기 (5ms 남김)
    x *= 10 ** (-1 / 20) / pk                                            # 피크 -1 dBFS
    f = int(0.06 * SR); x[-f:] *= np.linspace(1, 0, f)[:, None]          # 끝 60ms 페이드
    return x


def voice(x):
    m = np.abs(x[:, 0]); on = np.flatnonzero(m > m.max() * 0.02)
    x = x[max(0, on[0] - int(0.03 * SR)):on[-1] + int(0.08 * SR)]      # 앞 30ms · 뒤 80ms만 남기고 무음 자르기
    return sfx(x)


def loop(x, cross=3):
    x = x[:len(x) - SR]                                                  # 끝 1초(마무리) 버림
    X = cross * SR; t = np.linspace(0, 1, X)[:, None]
    out = x[X:].copy()
    out[-X:] = x[-X:] * np.sqrt(1 - t) + x[:X] * np.sqrt(t)              # 끝을 처음과 겹쳐서 반복 이음새 없앰
    return out * 10 ** (-1.5 / 20) / np.abs(out).max()


if __name__ == '__main__':
    src, dst = sys.argv[1], sys.argv[2]
    if '--loop' in sys.argv: save(loop(load(src, 2)), dst, '128k')
    elif '--voice' in sys.argv: save(voice(load(src, 1)), dst, '96k')
    else: save(sfx(load(src, 1)), dst, '96k')
