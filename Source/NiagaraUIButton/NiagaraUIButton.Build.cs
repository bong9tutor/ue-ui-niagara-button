// primary game module 빌드 규칙.
// 이 샘플은 커스텀 C++ 로직이 없다(모든 로직은 Blueprint/UMG). 최소 의존만 둔다.
// Niagara / NiagaraUIRenderer / Monolith는 .uproject에서 plugin으로 활성화하며,
// BP/에셋에서만 사용하므로 여기 C++ dep으로 넣지 않는다.
using UnrealBuildTool;

public class NiagaraUIButton : ModuleRules
{
	public NiagaraUIButton(ReadOnlyTargetRules Target) : base(Target)
	{
		PCHUsage = PCHUsageMode.UseExplicitOrSharedPCHs;

		PublicDependencyModuleNames.AddRange(new string[] { "Core", "CoreUObject", "Engine" });

		PrivateDependencyModuleNames.AddRange(new string[] { });
	}
}
