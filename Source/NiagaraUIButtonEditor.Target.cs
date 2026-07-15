// Editor 타깃 규칙. 빌드·에디터 실행은 항상 이 타깃(NiagaraUIButtonEditor)을 쓴다.
using UnrealBuildTool;
using System.Collections.Generic;

public class NiagaraUIButtonEditorTarget : TargetRules
{
	public NiagaraUIButtonEditorTarget(TargetInfo Target) : base(Target)
	{
		Type = TargetType.Editor;
		DefaultBuildSettings = BuildSettingsVersion.V6;
		IncludeOrderVersion = EngineIncludeOrderVersion.Latest;
		ExtraModuleNames.Add("NiagaraUIButton");
	}
}
