# NiagaraUIRenderer + Monolith 자동화 레퍼런스

이 프로젝트에서 검증한 **NiagaraUIRenderer 함정**과 **Monolith MCP 자동 저작 노트**의 정본. (UE 5.7 · NiagaraUIRenderer · Monolith v0.20.3, 2026-07-15)

---

## 1. NiagaraUIRenderer 함정 (엔진/플러그인 레벨)

### 1.1 CPU Sim Target 전용
- NiagaraUIRenderer는 **CPU 시뮬레이션 파티클만** 렌더한다. GPU 이미터는 그려지지 않는다.
- `NS_ButtonSparkle`은 엔진 `DefaultSystem`(Fountain, CPU) 복제 → `sim_target = CPUSim` 확인.

### 1.2 머티리얼: User Interface 도메인 + Vertex Color
- 파티클 머티리얼은 **Material Domain = User Interface** 여야 UMG에서 렌더된다.
- 색은 **Vertex Color** 노드로 받는다(3D 파티클의 `Particle Color`가 아님). NiagaraUIRenderer가 파티클 색을 vertex color로 전달한다.
- `M_UIParticle` 그래프: `VertexColor → (×2) → Emissive Color`, `SphereMask(UV, center 0.5, radius/hardness 0.5) → Opacity`(부드러운 원형 파티클).

### 1.3 Material Remap List (원본 수정 금지)
- 원본 Niagara 스프라이트 머티리얼(`/Niagara/DefaultAssets/DefaultSpriteMaterial`)은 그대로 두고, `NiagaraSystemWidget.MaterialRemapList`(TMap)로 **원본 → UI 머티리얼**을 매핑한다.
- 이렇게 하면 같은 Niagara 시스템이 월드/에디터에서는 원본으로, UI에서는 remap 머티리얼로 렌더된다.

### 1.4 좌표 매핑 & 중앙 정렬 (★ 실전 발견)
`NiagaraUIComponent.cpp` / `SNiagaraUISystemWidget.cpp` 분석 결과:
- 파티클 2D 위치 = `(particle.X, -particle.Z) * ScaleFactor + ParentTopLeft`.
- **이미터 `bLocalSpace = false`** → 원점(0,0,0)이 위젯 **top-left 코너**로 매핑 → 중앙에서 분출하는 시스템이 코너에 몰림.
- **이미터 `bLocalSpace = true`** → `SetTransformationForUIRendering`이 컴포넌트 위치를 위젯 중앙(`GetAbsolutePositionAtCoordinates(0.5,0.5)`)으로 잡아 **원점이 위젯 중앙**으로 매핑.
- ⇒ UMG용 파티클은 **`bLocalSpace=true`로 설정**해야 위젯 중앙에서 자연스럽게 재생된다.

### 1.5 Clip to Bounds = 마스킹
- 파티클 위젯을 담는 **컨테이너의 `Clipping = ClipToBounds`**로 컨테이너 사각형 밖 파티클을 잘라낸다.
- 컨테이너 크기 = 가시 영역. 대조군은 `Clipping = Inherit`(클리핑 없음).

### 1.6 위젯 주요 속성 (`UNiagaraSystemWidget`)
`/Script/NiagaraUIRenderer.NiagaraSystemWidget` (UWidget 파생):
- `NiagaraSystemReference : UNiagaraSystem*`
- `MaterialRemapList : TMap<UMaterialInterface*, UMaterialInterface*>`
- `AutoActivate : bool`(기본 true)
- `DesiredWidgetSize : FVector2D`(기본 256×256) · `ColorAndOpacity : FLinearColor`(파티클 색 곱연산)

---

## 2. Monolith MCP 자동 저작 노트 (재현·재사용용)

### 2.1 Material — `build_material_graph`
- 스펙은 반드시 래퍼로: `{ "graph_spec": { "nodes":[...], "connections":[...], "outputs":[...] } }`.
- 노드: `{id, class(short name 예 "VertexColor"/"SphereMask"/"Multiply"/"Constant"/"TextureCoordinate"), pos, props}`.
- 연결: `{from, from_pin, to, to_pin}`. 출력→머티리얼 프로퍼티는 `outputs:[{from, from_pin, to_property}]`.
- **함정 — VertexColor의 출력 pin은 전부 이름이 "None"**(index 0=RGB, 1~3=R/G/B, 4=A). 이름("RGB"/"A")·인덱스("0"/"4") 둘 다 리졸버가 거부한다. `from_pin: "None"`(기본 출력 = index 0 = RGB)만 연결된다.
  - 알파(index 4)는 이름 기반 리졸버로 접근 불가 → 알파 페이드가 꼭 필요하면 `run_python`으로 별도 처리. 본 샘플은 Opacity를 SphereMask로 대체.
- **함정 — 머티리얼 프로퍼티 직결**: masked 출력(예 VertexColor RGB)을 프로퍼티에 바로 연결하면 `ConnectMaterialProperty returned false`. 중간 노드(Multiply 등)의 기본 출력을 프로퍼티에 연결하면 성공.
- 참고: 기존 머티리얼을 `export_material_graph`로 내보내면 정확한 스펙 형식을 그대로 배울 수 있다(round-trippable).

### 2.2 Niagara — 템플릿 복제가 최선
- 처음부터 모듈을 쌓기보다 **`create_system(save_path, template=<엔진 템플릿>)`**으로 검증된 CPU 스프라이트 시스템을 복제한다.
- 유용한 엔진 템플릿: `/Niagara/DefaultAssets/DefaultSystem`(Fountain, CPU), `/Niagara/DefaultAssets/Templates/Systems/RadialBurst`·`DirectionalBurst`·`SimpleExplosion`. (`Lightweight` 계열은 stateless라 UI 렌더 부적합.)
- 검사: `list_emitters`(sim_target 확인) · `list_renderers`(sprite + 원본 머티리얼 경로) · `get_system_diagnostics`(에러/컴파일).
- 중앙 정렬: `set_emitter_property(property="bLocalSpace", value="true")`.
- 강도 튜닝(대조 강화): `set_module_input_value`로 `SpawnRate.SpawnRate`(밀도), `AddVelocity."Velocity Speed Scale"`(분출 거리), `InitializeParticle."Lifetime Min/Max"`, `"Uniform Sprite Size Min/Max"`(가시성) 조정.
- `set_fixed_bounds`로 고정 bounds 권장.
- ⚠️ **저장 함정 — `niagara.save_system`은 모듈 스택 편집 후 "asset editor has no docked tabs" 모달을 띄우며 에디터를 블록/크래시**시킴(재현됨). **`editor.save_packages(packages=[...])`**(저수준 `UPackage::SavePackage`, 비인터랙티브)로 저장할 것. `run_python`의 `save_loaded_asset`은 dirty여도 False 반환하는 경우가 있어 비권장. `set_module_input_value` 변경은 `close_all_editors_for_asset`로 에디터를 닫아도 UObject에 유지된다.

### 2.3 UMG — `ui.*`
- **`add_widget`는 팔레트에 없는 커스텀 UWidget도 클래스 경로로 추가 가능**: `widget_class="/Script/NiagaraUIRenderer.NiagaraSystemWidget"`. (`list_widget_types`는 빌트인 28종만 노출하지만 add_widget은 reflection으로 임의 UWidget subclass를 인스턴스화한다. run_python 폴백 불필요.)
- 사용자 위젯(WBP) 인스턴스도 자식으로 추가 가능: `widget_class="/Game/.../WBP_Foo.WBP_Foo_C"`.
- **`Clipping`·커스텀 위젯 속성은 curated allowlist에 없어 `raw_mode=true` 필요**: `set_widget_property(property_name="Clipping", value="ClipToBounds", raw_mode=true)`. (`Slot.*`는 빌트인 타입 한정 allowlist. 커스텀 위젯 slot 정렬은 `set_slot_property`(전용 액션) 사용.)
- enum 문자열 확정: `list_widget_property_enums(widget_class, property_name)`. `EWidgetClipping`: Inherit(0)/ClipToBounds(1)/... .
- **TMap 속성은 `set_widget_property` 미지원**("no handler for MapProperty"). `run_python`으로 처리.

### 2.4 run_python — 위젯 서브오브젝트 접근
- `WidgetBlueprint.WidgetTree`는 **protected → `get_editor_property('WidgetTree')` 불가**.
- 트리 내 위젯은 **서브오브젝트 경로로 직접 로드**: `unreal.load_object(None, '/Game/.../WBP_Foo.WBP_Foo:WidgetTree.<WidgetName>')`.
- TMap 세팅: `m = unreal.Map(unreal.MaterialInterface, unreal.MaterialInterface); m[orig] = ui_mat; fx.set_editor_property('MaterialRemapList', m)` → `EditorAssetLibrary.save_asset(path)`.
- 컴파일이 WidgetTree 템플릿에 설정한 값을 유지하므로, run_python으로 세팅 후 `ui.compile_widget` 해도 값이 보존된다(readback으로 확인).

### 2.5 Blueprint 그래프 — 표시 배선
- BeginPlay는 `add_event_node(event_name="BeginPlay")`(이미 있으면 `K2Node_Event_0` 반환).
- Create Widget = `add_node(node_type="CallFunction", function_name="Create", target_class="WidgetBlueprintLibrary")` → pins: `execute/then/WidgetType/OwningPlayer/ReturnValue`(WorldContext 핀 없음, 자동).
- Add to Viewport = `add_node(CallFunction, "AddToViewport", target_class="UserWidget")` → `execute/then/self/ZOrder`.
- `set_pin_default(WidgetType, "/Game/.../WBP_SampleScreen.WBP_SampleScreen_C")`, `connect_pins`로 exec + ReturnValue→self + Self→OwningPlayer.

### 2.6 PIE 검증 & 시각 캡처
- `list_errored_blueprints`(0 확인) → `run_pie_smoke`(async, `on_compile_errors` 기본 refuse) → `poll_pie_smoke`. `grouped_counts.must_absent`의 `Blueprint Runtime Error`/`Accessed None`가 0이고 `ok:true`면 통과.
- **시각 캡처 한계**: 에디터가 **비가시(백그라운드) 상태면 게임 뷰포트 캡처는 검정**(`capture_pie_movement_clip` → "All frames uniform/black", `take_high_res_screenshot`도 3D 씬만·UI 미포함). UMG 정적 레이아웃은 `capture_scene_preview(asset_type="widget")`(FWidgetRenderer, 오프스크린)로 확인 가능하나 라이브 파티클 시뮬은 안 나온다.
