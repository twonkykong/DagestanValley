Shader "DagestanValley/Feedback"
{
	SubShader
	{
		Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
		Pass
		{
			Blend SrcAlpha OneMinusSrcAlpha
			ZWrite Off
			Cull Off
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			struct Attributes { float4 positionOS:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
			struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; };
			Varyings Vert(Attributes v)
			{
				Varyings o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.color=v.color;return o;
			}
			half4 Frag(Varyings i):SV_Target { return i.color; }
			ENDHLSL
		}
	}
}
