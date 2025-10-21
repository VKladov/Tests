Shader "Custom/ColoredInstances"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }
        
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolodfade nolightprobe nolightmap forcemaxcount:100
            #include "UnityCG.cginc"
            
            struct appdata_t
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
           

            // Основная текстура и ее семплер
            sampler2D _MainTex;
            float4 _MainTex_ST;
            #ifndef UNITY_INSTANCED_ARRAY_SIZE
            #define UNITY_INSTANCED_ARRAY_SIZE 1
            #endif
            #ifndef UNITY_GET_INSTANCE_ID
            #define UNITY_GET_INSTANCE_ID(i) 0
            #endif
            
            
            float4 _Color[UNITY_INSTANCED_ARRAY_SIZE];
            
            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                
                o.uv = v.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                return o;
            }
            
            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                fixed4 texColor = tex2D(_MainTex, i.uv);
                
                return texColor * _Color[UNITY_GET_INSTANCE_ID(i)];
            }
            ENDCG
        }
    }
}