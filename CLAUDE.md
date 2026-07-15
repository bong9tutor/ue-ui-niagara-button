# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

이 파일은 세션 시작 시 **자동 로드되는 유일한 지시문**이다. 나머지는 필요할 때 열어 읽는다.

## 언어 규칙
- 기본 언어 **한국어**. 문서·설명·커밋·모든 입출력을 한국어로.
- 기술 용어(Niagara, UMG, Clip to Bounds, Material Domain, Vertex Color, Blueprint, PIE 등)는 번역하지 말고 **영어 원문** 사용.

## 프로젝트 개요
**Niagara 이펙트가 UMG 버튼 사각형 안에서만 보이는 UE 5.7 샘플.** 밖으로 튀는 파티클은 잘린다.
- 마스킹 = **NiagaraUIRenderer 플러그인**으로 파티클을 UMG에 렌더 + 컨테이너 위젯 **`Clipping = Clip to Bounds`**.
- **Blueprint/UMG 중심** — 커스텀 C++ 로직 없음. `Source/`는 빈 primary game module 셸(플러그인 컴파일용).
- 에셋(레벨·BP·위젯)은 **Monolith MCP로 자동 생성**한다.

## 머신 환경 (반드시 지킬 것)
- **UE 5.7 = `C:\UE\UE_5.7`**, HKLM에 "5.7" 정식 등록 → `.uproject`의 `EngineAssociation "5.7"` 자동 해석.
- Visual Studio Community 2022 (Native Game C++) · git 2.45.1.
- ⚠️ Target.cs는 **`BuildSettingsVersion.V6`** 사용(엔진 기본값과 일치, V5면 `UndefinedIdentifierWarningLevel` 충돌로 빌드 실패).

```powershell
# 빌드 (에디터 종료 상태에서)
& "C:\UE\UE_5.7\Engine\Build\BatchFiles\Build.bat" NiagaraUIButtonEditor Win64 Development `
  -project="D:\Projects\Testing\ue-ui-niagara-button\NiagaraUIButton.uproject" -waitmutex

# 에디터 실행 (Monolith MCP 서버 port 9316 호스팅)
& "C:\UE\UE_5.7\Engine\Binaries\Win64\UnrealEditor.exe" "D:\Projects\Testing\ue-ui-niagara-button\NiagaraUIButton.uproject"
```
- ⚠️ **에디터 실행 중이면 DLL이 잠겨 빌드 실패**. 재빌드는 `에디터 종료 → Build → 재실행`. 단 **에디터를 끄면 Monolith 서버(9316)도 내려간다.**
- 로그는 `Saved/`가 Read deny라 PowerShell로: `Get-Content Saved/Logs/*.log | Select-String LogMonolith`.

## 프로젝트 구조 (project-at-root)
```
NiagaraUIButton.uproject   # EngineAssociation 5.7 / plugin: Niagara · NiagaraUIRenderer · Monolith
.mcp.json                  # 루트에 위치(워크스페이스 루트만 로드). monolith_proxy.exe 가리킴
Source/                    # 빈 셸 모듈(로직 없음). V6 빌드 세팅
Config/                    # DefaultEngine/Game/Input.ini (에디터가 기본값 자동 채움)
Content/                   # Phase 2에서 Monolith가 /Game/... 에셋 생성
Plugins/
  NiagaraUIRenderer/       # 소스(git 커밋 대상). EngineVersion 핀 제거함(5.7 컴파일 확인)
  Monolith/                # v0.20.3-UE5.7 (gitignore됨, 재설치 대상)
```

## 권한 설정
- **`.claude/settings.json`** (커밋): `deny`(Binaries/Intermediate/DerivedDataCache/Saved/플러그인 Binaries·Intermediate Read 차단 + 파괴적 명령 안전망) + **`enabledMcpjsonServers: ["monolith"]`**(재시작 후 신뢰 프롬프트 없이 로드).
- **`.claude/settings.local.json`** (gitignore, 권한 부여): 자동 모드 분류기가 자기수정으로 차단해 **미생성**. 프롬프트를 줄이려면 사용자가 직접 생성: `{ "permissions": { "allow": ["Bash","PowerShell","Read","Glob","Grep","Edit","Write","mcp__monolith"] } }`. 없어도 진행 가능(매 액션 승인).

## Monolith MCP 사용 규칙
- `monolith_discover()` / `monolith_guide()` 우선 호출, **파라미터 추측 금지**(오류 시 `did_you_mean`).
- 불확실한 값은 `describe_query("action_schema", ...)`로 스키마 확인.
- 파괴적 액션(에셋 삭제) 금지. 자동 불가 항목은 건너뛰지 말고 수동 체크리스트.
- PIE 검증: `editor.list_errored_blueprints`(컴파일 0 확인) → `editor.run_pie_smoke`(async) → `poll_pie_smoke`.

## ★ 이 프로젝트의 핵심 자동화 포인트 (Phase 2 실전 검증 완료)
- **버튼 하위 Clipping**: `ui.set_widget_property(widget_name=<컨테이너>, property_name="Clipping", value="ClipToBounds", raw_mode=true)` — `Clipping`은 curated allowlist에 없어 **`raw_mode=true` 필수**. enum은 `EWidgetClipping.ClipToBounds`(value 1).
- **Niagara 파티클 위젯 배치**: `ui.add_widget(widget_class="/Script/NiagaraUIRenderer.NiagaraSystemWidget", ...)` — **팔레트 미노출이어도 클래스 경로로 바로 추가됨**(add_widget이 reflection으로 임의 UWidget subclass 인스턴스화). run_python 폴백 불필요. WBP 인스턴스도 `.../WBP_Foo.WBP_Foo_C`로 자식 추가 가능.
- **Niagara 위젯 스칼라/오브젝트 속성**: `NiagaraSystemReference`(오브젝트 경로), `AutoActivate` → `ui.set_widget_property(..., raw_mode=true)`(커스텀 위젯이라 allowlist 없음).
- **`MaterialRemapList`(TMap)**: `set_widget_property` **미지원**("no handler for MapProperty") → **`run_python`**: `unreal.load_object(None,'/Game/.../WBP.WBP:WidgetTree.<name>')` 로 위젯 로드(WidgetTree는 protected라 get_editor_property 불가) → `m=unreal.Map(unreal.MaterialInterface,unreal.MaterialInterface); m[orig]=ui; fx.set_editor_property('MaterialRemapList', m)`.
- **효과 중앙 정렬**: 이미터 `bLocalSpace=false`면 파티클 원점이 위젯 top-left로 매핑됨 → **`niagara.set_emitter_property(property="bLocalSpace", value="true")`**로 중앙 정렬.
- ⚠️ **Niagara 저장 함정**: 모듈 스택 편집 후 **`niagara.save_system`은 모달을 띄우며 에디터를 크래시**시킴(재현됨). **`editor.save_packages(packages=["/Game/.../NS_..."])`**로 저장할 것.
- 상세: `docs/niagara-ui-reference.md`.

## ★★ Phase 2 역량 매트릭스 (2026-07-15 probe 완료)
Monolith v0.20.3 / UE 5.7 (CL-51494982) / 1325 actions / 24 namespaces. **niagara(129)·material(64)·ui(138)·editor(49) 전부 활성.** → 원래 "수동 폴백"으로 잡았던 **NS_ButtonSparkle·M_UIParticle 둘 다 자동 저작 가능**으로 확정.

| 항목 | 액션 | 판정 |
|---|---|---|
| Empty 레벨 + World Settings GameMode | `editor.create_empty_map` · `editor.author_map_settings` | ✅ 자동 |
| GameMode/PC BP + CDO 속성 | `blueprint.create_blueprint` · `set_cdo_property` | ✅ 자동 |
| WBP 위젯 트리(Overlay/Button/컨테이너) | `ui.create_widget_blueprint` · `add_widget` | ✅ 자동 |
| 컨테이너 **Clipping = ClipToBounds** | `ui.set_widget_property(property_name="Clipping", value="ClipToBounds")` | ✅ **확정**(EWidgetClipping value 1) |
| **Niagara 파티클 위젯**(`NiagaraSystemWidget`) 배치 | `ui.add_widget` **미지원**(list_widget_types에 28개 빌트인만) → **`editor.run_python`+`unreal.WidgetTree` 폴백** | ✅ 자동(python) |
| NiagaraSystemWidget 속성 + `MaterialRemapList`(TMap) | `ui.set_widget_property` / `run_python` 폴백 | ✅ 자동(TMap는 python 유력) |
| **NS_ButtonSparkle**(Niagara CPU 스프라이트) | `niagara.create_system` · `create_emitter`(sim_target 기본 **cpu**) · `add_module` · `add_renderer` | ✅ **자동**(수동 아님) |
| **M_UIParticle**(UI 머티리얼) | `material.create_material`(material_domain=**"UI"**) · `build_material_graph`(VertexColor→Emissive) | ✅ **자동**(수동 아님) |
| 표시 배선(Create Widget→Add to Viewport) | `blueprint.add_node` · `connect_pins` | ✅ 자동 |
| PIE 검증 | `editor.list_errored_blueprints` → `run_pie_smoke` → `poll_pie_smoke` | ✅ 자동 |

- **add_widget 팔레트**: CanvasPanel/VerticalBox/HorizontalBox/Overlay/ScrollBox/SizeBox/ScaleBox/Border/WrapBox/UniformGridPanel/GridPanel/WidgetSwitcher/BackgroundBlur/NamedSlot/TextBlock/RichTextBlock/Image/ProgressBar/Spacer/Button/CheckBox/Slider/EditableText/EditableTextBox/ComboBoxString/InputKeySelector/ListView/TileView (28개, 커스텀 UWidget 미노출).

## NiagaraUIRenderer 함정
- **CPU Sim Target 전용**(GPU 이미터 불가).
- 파티클 머티리얼은 **Material Domain = User Interface** + **Vertex Color**(Particle Color 아님). 우클릭 `Create Niagara UI Material` 자동 변환 후 검증.
- 원본 머티리얼을 고치지 말고 위젯의 **Material Remap List(TMap)**로 매핑.
- "버튼 안에서만" = 컨테이너 **Clip to Bounds** (컨테이너 크기 = 가시 영역).
- **효과 중앙 정렬**: 이미터 `bLocalSpace=true` 필수(false면 파티클 원점이 위젯 top-left 코너에 매핑됨).

## 세션 재시작 제약 (중요)
`.mcp.json`은 Claude Code **세션 시작 시점에만** 로드된다. **Phase 1→2 경계에서 반드시 Claude Code를 재시작**한 뒤 Phase 2를 진행한다. **에디터는 계속 켜 둔다**(끄면 9316 내려감).

## 진행 상태
- **Phase 1 (부트스트랩) 완료**: 프로젝트 파일 + 플러그인 설치 + 컴파일 게이트 빌드 Succeeded + `.mcp.json` + 에디터 실행(port 9316).
- **Phase 2 (에셋 자동 생성) 완료 (2026-07-15)** — 수동 저작 0건, 전부 Monolith 자동:
  - Stage 0: `L_NiagaraButton` + `BP_SampleGameMode`/`BP_SamplePlayerController` + World Settings GameMode Override + `DefaultEngine.ini` 시작맵.
  - Stage 1: `NS_ButtonSparkle`(DefaultSystem 복제, CPU, bLocalSpace=true, 고정 bounds, 에러 0) + `M_UIParticle`(UI 도메인, VertexColor→Emissive, SphereMask→Opacity, 에러 0).
  - Stage 2: `WBP_NiagaraButton`(SizeBox→Button→Overlay[ClipToBounds]→NiagaraSystemWidget[SystemRef+AutoActivate+Remap]) + `WBP_NiagaraButton_NoClip`(대조, Clipping=Inherit) + `WBP_SampleScreen`(두 버튼+라벨).
  - Stage 3: `BP_SamplePlayerController` BeginPlay→Create Widget(WBP_SampleScreen)→Add to Viewport.
  - Stage 4: `list_errored_blueprints=0`, `run_pie_smoke` ok(런타임 에러 0, 셋업 경고 없음), 위젯 레이아웃 캡처 확인.
  - 문서: `README.md`, `docs/niagara-ui-reference.md`.
- **알려진 제약**: 에디터가 백그라운드(비가시)면 라이브 PIE 게임 뷰포트 캡처가 검정으로 나옴(클리핑 자체는 검증된 속성으로 보장). 육안 대조는 에디터 창을 띄운 상태에서 PIE 실행.
- 상세 플랜: `C:\Users\bong9\.claude\plans\expressive-puzzling-blum.md`.
