// 로그인 자리 (docs/dev/2026-12-15-first-run.md 5 · 7절). 첫 실행 로그인 화면은 이 함수만 부름
// 지금은 개발용 가짜: 에디터 · 개발 빌드에서만 1초 뒤 (true, "dev-" + kind), 출시 빌드(개발 빌드 아님)는 늘 (false, null) → Pay.cs와 같은 규칙
// shortcut: 진짜 Google(Play 게임즈 v2 또는 Firebase 인증) · Apple(Sign in with Apple) 로그인은 출시 준비 때 이 함수 안만 바꿈
using System;
using System.Collections;
using UnityEngine;

public static class Auth
{
    public static void SignIn(string kind, Action<bool, string> done)
    {
        if (!Debug.isDebugBuild) { done(false, null); return; }
        Game.I.StartCoroutine(Later(kind, done));
    }

    static IEnumerator Later(string kind, Action<bool, string> done)
    {
        yield return new WaitForSecondsRealtime(1);
        done(true, "dev-" + kind);
    }
}
