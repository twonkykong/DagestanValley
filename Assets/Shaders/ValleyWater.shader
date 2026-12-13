Shader "DagestanValley/Water"
{
	SubShader
	{
		Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+5" "RenderType"="Opaque" }
		Pass
		{
			Cull Off
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			#pragma multi_compile_fog
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			struct Attributes {float4 positionOS:POSITION;};
			struct Varyings {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half fog:TEXCOORD1;};
			Varyings Vert(Attributes v)
			{
				Varyings o;o.world=TransformObjectToWorld(v.positionOS.xyz);
				o.world.y+=sin(o.world.z*3.5+_Time.y*2)*.012;
				o.positionCS=TransformWorldToHClip(o.world);o.fog=ComputeFogFactor(o.positionCS.z);return o;
			}
			half4 Frag(Varyings i):SV_Target
			{
				float wave=sin(i.world.z*11+i.world.x*2-_Time.y*2.8)*.5+.5;
				float ripple=sin(i.world.x*6+i.world.z*3+_Time.y*1.5)*.5+.5;
				float foam=pow(wave*ripple,7);
				half3 c=lerp(half3(.075,.37,.45),half3(.32,.68,.67),wave*.6+ripple*.18);
				c=lerp(c,half3(.82,.94,.86),foam*.65);return half4(MixFog(c,i.fog),1);
			}
			ENDHLSL
		}
	}
}
