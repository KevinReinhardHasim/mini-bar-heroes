// Penipis arena Mini Bar Heroes (2026-12-02).
//
// Dipasang pada satu Image di lapisan HUD yang menutup tepat seluas pita arena
// dan selalu digambar paling akhir di lapisan itu. Shader ini tidak menggambar
// warna apa pun: setiap piksel yang sudah tergambar di bawahnya (latar, lantai,
// tokoh, dan HUD) dikalikan dengan alfa warna Image, termasuk kanal alfanya.
// Karena jendela overlay memakai alfa per piksel, hasilnya bagian arena menjadi
// tembus pandang sebanding, sedangkan langit yang alfanya 0 tetap 0.
// Jendela menu digambar di luar pita arena, jadi tidak ikut menipis.
Shader "MiniBarHeroes/Ketebalan"
{
    Properties
    {
        [PerRendererData] _MainTex ("Tekstur", 2D) = "white" {}
        _Color ("Warna", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]

        // hasil = isi lama x alfa sumber, untuk warna dan alfa sekaligus
        Blend Zero SrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color  : COLOR;
            };

            struct v2f
            {
                float4 pos   : SV_POSITION;
                fixed4 color : COLOR;
            };

            fixed4 _Color;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos   = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return fixed4(0, 0, 0, i.color.a);
            }
            ENDCG
        }
    }
}
