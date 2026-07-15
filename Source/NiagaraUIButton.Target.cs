// Game 타깃 규칙. 패키징/스탠드얼론 빌드에 사용된다.
using UnrealBuildTool;
using System.Collections.Generic;

public class NiagaraUIButtonTarget : TargetRules
{
	public NiagaraUIButtonTarget(TargetInfo Target) : base(Target)
	{
		Type = TargetType.Game;
		DefaultBuildSettings = BuildSettingsVersion.V6;
		IncludeOrderVersion = EngineIncludeOrderVersion.Latest;
		ExtraModuleNames.Add("NiagaraUIButton");
	}
}
