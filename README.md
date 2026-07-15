# NiagaraUIButton — 버튼 안에서만 보이는 Niagara 이펙트 (UE 5.7)

Niagara 파티클을 **UMG 버튼 사각형 안에서만** 렌더하고, 밖으로 튀는 파티클은 **잘라내는(Clip to Bounds)** UE 5.7 샘플입니다.

- 마스킹 원리 = **NiagaraUIRenderer 플러그인**으로 CPU 파티클을 UMG에 직접 렌더 + 컨테이너 위젯의 **`Clipping = Clip to Bounds`**.
- 샘플 로직은 **100% Blueprint/UMG**. `Source/`는 플러그인 컴파일용 빈 primary game module 셸(커스텀 C++ 없음).
- 레벨·BP·위젯·**Niagara 시스템·머티리얼까지** 전부 **Monolith MCP로 자동 생성**했습니다(수동 저작 0건).

---

## 요구 환경

| 항목 | 값 |
|---|---|
| 엔진 | **UE 5.7** (`C:\UE\UE_5.7`, HKLM에 "5.7" 등록 → `EngineAssociation "5.7"` 자동 해석) |
| 툴체인 | Visual Studio Community 2022 (Native Game C++) |
| 플러그인 | `Niagara` · `NiagaraUIRenderer`(소스 커밋) · `Monolith`(자동화용, gitignore) |

⚠️ **Target.cs는 `BuildSettingsVersion.V6`** 사용(엔진 기본값과 일치. V5면 `UndefinedIdentifierWarningLevel` 충돌로 빌드 실패).

### 빌드 (에디터 종료 상태에서)
```powershell
& "C:\UE\UE_5.7\Engine\Build\BatchFiles\Build.bat" NiagaraUIButtonEditor Win64 Development `
  -project="D:\Projects\Testing\ue-ui-niagara-button\NiagaraUIButton.uproject" -waitmutex
```

### 에디터 실행
```powershell
& "C:\UE\UE_5.7\Engine\Binaries\Win64\UnrealEditor.exe" "D:\Projects\Testing\ue-ui-niagara-button\NiagaraUIButton.uproject"
```
재오픈 시 `DefaultEngine.ini`의 `EditorStartupMap` 설정으로 **`L_NiagaraButton`이 자동 오픈**됩니다.

---

## 생성된 에셋

| 에셋 | 경로 | 역할 |
|---|---|---|
| `L_NiagaraButton` | `/Game/Maps` | Empty 레벨. World Settings GameMode Override = `BP_SampleGameMode`, PlayerStart 1개 |
| `BP_SampleGameMode` | `/Game/Core` | `AGameModeBase`. `DefaultPawnClass=None`, `PlayerControllerClass=BP_SamplePlayerController` |
| `BP_SamplePlayerController` | `/Game/Core` | `APlayerController`. `bShowMouseCursor=true`. **BeginPlay → Create Widget(WBP_SampleScreen) → Add to Viewport** |
| `NS_ButtonSparkle` | `/Game/NiagaraUI/FX` | **CPU** 스프라이트 Fountain(엔진 `DefaultSystem` 복제). 고정 bounds, **`bLocalSpace=true`**(위젯 중앙 정렬) |
| `M_UIParticle` | `/Game/NiagaraUI/Materials` | **Material Domain = User Interface** + **Vertex Color** 기반. Emissive = VertexColor×2, Opacity = SphereMask 소프트 원형 |
| `WBP_NiagaraButton` | `/Game/NiagaraUI/UI` | SizeBox(300×120) → Button → **Overlay(`Clipping=ClipToBounds`)** → **NiagaraSystemWidget** |
| `WBP_NiagaraButton_NoClip` | `/Game/NiagaraUI/UI` | 위와 동일하나 컨테이너 `Clipping=Inherit`(대조용, 파티클이 버튼 밖으로 넘침) |
| `WBP_SampleScreen` | `/Game/NiagaraUI/UI` | 두 버튼(ON/OFF)을 라벨과 함께 나란히 배치 |

### 위젯 트리 (WBP_NiagaraButton)
```
SizeBox (300×120)
└─ Btn_Root : Button
   └─ Clip_Fx : Overlay        ← Clipping = ClipToBounds  (★ 효과의 핵심)
      └─ NiagaraFx : NiagaraSystemWidget
           NiagaraSystemReference = NS_ButtonSparkle
           AutoActivate = true
           MaterialRemapList = { DefaultSpriteMaterial → M_UIParticle }
           Slot: HAlign=Fill, VAlign=Fill
```

---

## "버튼 안에서만" = Clip to Bounds

- Niagara 파티클을 담는 **컨테이너(Overlay `Clip_Fx`)의 크기가 곧 가시 영역**입니다.
- 컨테이너 `Clipping = ClipToBounds`이면 자식(파티클 위젯)이 컨테이너 사각형 밖으로 그려지지 않습니다.
- `NS_ButtonSparkle`은 중앙에서 위로 분출하므로, 위로 튄 파티클과 옆으로 퍼진 파티클이 **버튼 모서리에서 잘립니다**.
- **대조**: `WBP_NiagaraButton_NoClip`은 `Clipping=Inherit`이라 같은 파티클이 버튼 밖으로 넘쳐 흐릅니다. `WBP_SampleScreen`에서 두 버튼을 나란히 두어 차이를 눈으로 확인할 수 있습니다.

---

## 검증

- 빌드 게이트: 플러그인 링크 컴파일 Succeeded(Phase 1).
- 컴파일: `NS_ButtonSparkle`(에러 0, CPU sim), `M_UIParticle`(에러 0), 모든 WBP/BP(에러 0), `list_errored_blueprints = 0`.
- PIE smoke(`run_pie_smoke`): **ok** — 크래시 없음, `Blueprint Runtime Error 0`, `Accessed None 0`, NiagaraUIRenderer 셋업 경고 없음.
- 위젯 레이아웃: `capture_scene_preview`(widget)로 타이틀·두 버튼 배치 시각 확인.

> ⚠️ 라이브 파티클 클리핑의 스크린샷 대조는 **에디터가 백그라운드(비가시 뷰포트)로 실행 중일 때는 불가**합니다(게임 뷰포트 ReadPixels가 검정 반환). 에디터 창을 띄운 상태에서 PIE를 실행하면 육안으로 확인됩니다. 클리핑 자체는 검증된 `Clipping=ClipToBounds` 속성으로 보장됩니다.

---

## NiagaraUIRenderer 핵심 함정 (반드시 준수)

자세한 내용은 [docs/niagara-ui-reference.md](docs/niagara-ui-reference.md) 참고.

- **CPU Sim Target 전용** — GPU 이미터는 렌더되지 않음.
- 파티클 머티리얼은 **Material Domain = User Interface** + **Vertex Color**(Particle Color 아님). NiagaraUIRenderer가 파티클 색을 vertex color로 전달.
- 원본 Niagara 머티리얼을 고치지 말고 위젯의 **Material Remap List(TMap)**로 원본→UI 머티리얼 매핑(월드/에디터 렌더는 원본 유지).
- **"버튼 안에서만" = 컨테이너 Clip to Bounds** (컨테이너 크기 = 가시 영역).
- **효과 중앙 정렬 = 이미터 `bLocalSpace=true`** — false면 파티클 원점이 위젯 top-left 코너에 매핑됨.

---

## 재현 워크플로 (Monolith MCP)

1. **Phase 1 — 부트스트랩**: `.uproject`/`Source`(V6)/`Config`/플러그인 설치 → 컴파일 게이트 빌드 → `.mcp.json` → 에디터 실행(port 9316) → Claude Code 재시작.
2. **Phase 2 — 에셋 자동 생성**(전부 Monolith): 레벨·GameMode/PC BP → `NS_ButtonSparkle`·`M_UIParticle` → `WBP_NiagaraButton`(+NoClip)·`WBP_SampleScreen` → 표시 배선 → PIE 검증.

프로젝트 지침은 [CLAUDE.md](CLAUDE.md), 상세 자동화 노트는 [docs/niagara-ui-reference.md](docs/niagara-ui-reference.md)에 있습니다.
