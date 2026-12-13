Shader "Dagestan Valley/Preview Color"
{
	Properties
	{
		_Color ("Color", Color) = (1,1,1,1)
	}
	SubShader
	{
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			fixed4 _Color;
			struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
			struct v2f { float4 pos : SV_POSITION; half shade : TEXCOORD0; };
			v2f vert(appdata v)
			{
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				half3 n = UnityObjectToWorldNormal(v.normal);
				o.shade = 0.6 + 0.4 * saturate(dot(n, normalize(float3(-0.4, 1, -0.5))));
				return o;
			}
			fixed4 frag(v2f i) : SV_Target { return fixed4(_Color.rgb * i.shade, 1); }
			ENDCG
		}
	}
}
