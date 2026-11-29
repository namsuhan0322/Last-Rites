// [역할] 검증 프로젝트가 실제로 컴파일 오류를 잡는지 확인하는 일부러 틀린 파일. Assets 밖이라 Unity는 읽지 않는다.
public static class VerifySelfCheck
{
    public static int Broken() => undefinedVariable;
}
