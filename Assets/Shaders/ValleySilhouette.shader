Shader "DagestanValley/Silhouette"
{
	Properties { _OutlineColor("Outline color", Color)=(1,.76,.22,1) _Width("Width", Float)=.045 }
	SubShader
	{
		Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
		Pass
		{
			Cull Front
			ZWrite Off
			ZTest LEqual
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			CBUFFER_START(UnityPerMaterial)
			float4 _OutlineColor;float _Width;
			CBUFFER_END
			struct Attributes {float4 positionOS:POSITION;float3 normalOS:NORMAL;};
			struct Varyings {float4 positionCS:SV_POSITION;};
			Varyings Vert(Attributes v)
			{
				Varyings o;float3 p=TransformObjectToWorld(v.positionOS.xyz)+TransformObjectToWorldNormal(v.normalOS)*_Width;
				o.positionCS=TransformWorldToHClip(p);return o;
			}
			half4 Frag(Varyings i):SV_Target {return _OutlineColor;}
			ENDHLSL
		}
	}
}
