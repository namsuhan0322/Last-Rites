# -*- coding: utf-8 -*-
"""
[역할] Unity가 만든 Assembly-CSharp.csproj / Assembly-CSharp-Editor.csproj 에서
       참조 DLL, 전처리 기호, 컴파일 옵션을 뽑아 검증 프로젝트용 .props 로 저장한다.
[이유] 참조 목록을 손으로 관리하면 패키지가 바뀔 때마다 틀어진다. Unity가 계산한 목록을 그대로 쓴다.
[근거] 명세 3.6-1, 프로젝트 설정 결정 4
사용: (DevDocs/Verification 에서) python gen_refs.py
      패키지를 추가·삭제했다면 Unity에서 프로젝트 파일을 다시 만든 뒤(Preferences > External Tools >
      Regenerate project files) 이 스크립트를 다시 돌린다.
"""
import os
import xml.etree.ElementTree as ET
from xml.sax.saxutils import escape

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
OUT = os.path.join(HERE, 'Generated')

# Unity csproj 에서 그대로 가져올 속성 (출력 경로 같은 것은 가져오지 않는다)
COPY_PROPS = ['LangVersion', 'DefineConstants', 'NoStandardLibraries', 'NoStdLib', 'NoConfig',
              'DisableImplicitFrameworkReferences', 'AllowUnsafeBlocks']


def local(tag):
    return tag.split('}')[-1]


def read(csproj_name, skip_project_refs):
    tree = ET.parse(os.path.join(ROOT, csproj_name))
    props, refs, analyzers = {}, [], []
    for el in tree.getroot().iter():
        t = local(el.tag)
        if t in COPY_PROPS and el.text and t not in props:
            props[t] = el.text.strip()
        elif t == 'Reference':
            hint = next((c.text for c in el if local(c.tag) == 'HintPath'), None)
            if hint:
                p = hint if os.path.isabs(hint) else os.path.join(ROOT, hint)
                refs.append((el.get('Include'), os.path.normpath(p)))
        elif t == 'ProjectReference':
            # asmdef 로 따로 컴파일되는 어셈블리(LineworkLite, Wingman 등)는 Unity가 만든 DLL을 참조한다
            name = os.path.splitext(os.path.basename(el.get('Include')))[0]
            if name in skip_project_refs:
                continue
            refs.append((name, os.path.join(ROOT, 'Library', 'ScriptAssemblies', name + '.dll')))
        elif t == 'Analyzer':
            # Unity 자체 소스 생성기만 쓴다 (VS 분석기 경고는 컴파일 검사에 필요 없음)
            a = el.get('Include')
            if 'Unity.SourceGenerators' in a and os.path.exists(a):
                analyzers.append(a)
    return props, refs, analyzers


def write(file_name, props, refs, analyzers):
    os.makedirs(OUT, exist_ok=True)
    lines = ['<Project>', '  <!-- gen_refs.py 가 만든 파일. 직접 고치지 말 것 -->', '  <PropertyGroup>']
    for k in COPY_PROPS:
        if k in props:
            lines.append(f'    <{k}>{escape(props[k])}</{k}>')
    lines += ['  </PropertyGroup>', '  <ItemGroup>']
    missing = 0
    for inc, p in refs:
        if not os.path.exists(p):
            print(f'[gen_refs] 경고: 참조 파일 없음 {p}')
            missing += 1
            continue
        lines.append(f'    <Reference Include="{escape(inc)}"><HintPath>{escape(p)}</HintPath><Private>False</Private></Reference>')
    for a in analyzers:
        lines.append(f'    <Analyzer Include="{escape(a)}" />')
    lines += ['  </ItemGroup>', '</Project>', '']
    with open(os.path.join(OUT, file_name), 'w', encoding='utf-8', newline='\r\n') as f:
        f.write('\n'.join(lines))
    print(f'[gen_refs] {file_name}: 참조 {len(refs) - missing}개, 없음 {missing}개, 분석기 {len(analyzers)}개')


if __name__ == '__main__':
    write('Runtime.props', *read('Assembly-CSharp.csproj', skip_project_refs=set()))
    # 에디터 쪽은 Assembly-CSharp 대신 VerifyRuntime 을 ProjectReference 로 참조한다
    write('Editor.props', *read('Assembly-CSharp-Editor.csproj', skip_project_refs={'Assembly-CSharp'}))
