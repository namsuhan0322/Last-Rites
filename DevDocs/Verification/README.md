# 자동 검증

| 할 일 | 명령 (Git Bash) | 결과 보기 |
|---|---|---|
| 컴파일 검사 (런타임+에디터) | `cd DevDocs/Verification && dotnet build VerifyAll.csproj -nologo -v q` | 마지막 줄의 `오류 N개` |
| 규칙 테스트 | `cd DevDocs/Verification/Tests && dotnet run -nologo -v q` | `테스트 결과: 통과 N / 실패 M` |
| 참조 목록 다시 만들기 | `cd DevDocs/Verification && python gen_refs.py` | 패키지를 바꾼 뒤, Unity에서 Regenerate project files 후 |
| 검사기 자체 점검 | `cd DevDocs/Verification && dotnet build VerifyAll.csproj -nologo -v q "-p:VerifyExtraFile=$(pwd -W)/SelfCheck/Broken.cs"` | `CS0103` 오류 1개가 나와야 정상 |

- 컴파일 범위: Assets 아래 모든 .cs. 런타임은 Editor 폴더·Wingman 제외(386개), 에디터는 Editor 폴더만(Wingman 제외, 46개). 2026-10-12 기준 Unity csproj와 파일 수 같음.
- 참조 DLL·전처리 기호는 Unity가 만든 `Assembly-CSharp*.csproj`에서 가져온다(`Generated/*.props`, 직접 고치지 말 것).
- 경고는 끄고 오류만 본다.
- 테스트는 `Assets/Scripts/Player/Rules/**/*.cs`를 직접 가져와 net9.0 콘솔로 돌린다(C# 9 문법 강제). 새 테스트 파일은 `Register()`를 만들고 `Program.Main`에서 부른다.
- 첫 빌드 결과(2026-10-12): 오류 0개, 약 7초.
