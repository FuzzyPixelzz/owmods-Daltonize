Shader "Hidden/daltonize"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Mode ("Mode", Int) = 0 //0=Off, 1=Protan, 2=Deuteran, 3 = Tritan, 4=Achroma
        _Str ("Strength", Range(0.0, 2.0)) = 1.0
        _Sev ("Severity", Range(0.0, 1.0)) = 1.0
        _Sim ("Simulate CVD", Int) = 0 //0=Off, 1=On
    }
    
    SubShader
    {
        // No culling or depth
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            #include "UnityCG.cginc"

            int _Mode, _Sim;
            float _Str, _Sev;

            static const float3x3 LMSTORGB = float3x3(
                 5.47221206, -4.64196010,  0.16963708,
                -1.12524190,  2.29317094, -0.16789520,
                 0.02980165, -0.19318073,  1.16364789
            );
            static const float3x3 RGBTOLMS = float3x3(
                0.31399022, 0.63951294, 0.04649755,
                0.15537241, 0.75789446, 0.08670142,
                0.01775239, 0.10944209, 0.87256922
            );

            float3 sim(float3 lms, int m, float s)
            {
                float3x3 _s = float3x3(
                    1.0, 0.0, 0.0,
                    0.0, 1.0, 0.0,
                    0.0, 0.0, 1.0
                );

                if (m == 1) //protan
                    _s = float3x3(
                        0.0, 1.05118294, -0.05116099,
                        0.0, 1.0,         0.0,
                        0.0, 0.0,         1.0
                    );
                else if (m == 2) //deuteran
                    _s = float3x3(
                        1.0,        0.0, 0.0,
                        0.95130920, 0.0, 0.04866992,
                        0.0,        0.0, 1.0
                    );
                else if (m == 3) //tritan
                    _s = float3x3(
                         1.0,        0.0,        0.0,
                         0.0,        1.0,        0.0,
                        -0.86744736, 1.86727089, 0.0
                    );

                float3 full = mul(_s, lms);
                return lerp(lms, full, s);
            }

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            fixed4 frag (v2f_img i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);
                if (_Mode == 0)
                    return col;

                if (_Mode == 4) //achromatic
                {
                    float3 lW = float3(0.2126, 0.7152, 0.0722);
                    float luma = dot(col.rgb, lW);
                    float2 px = _MainTex_TexelSize.xy;

                    float l_up = dot(tex2D(_MainTex, i.uv + float2(0.0, -px.y)).rgb, lW);
                    float l_dn = dot(tex2D(_MainTex, i.uv + float2(0.0,  px.y)).rgb, lW);
                    float l_lt = dot(tex2D(_MainTex, i.uv + float2(-px.x, 0.0)).rgb, lW);
                    float l_rt = dot(tex2D(_MainTex, i.uv + float2( px.x, 0.0)).rgb, lW);

                    float edge = length(float2(l_rt - l_lt, l_dn - l_up)) * 4.0 * _Str;
                    float3 outl = clamp(luma + edge, 0.0, 1.0).xxx;
                    return fixed4(outl, col.a);
                } else
                {
                    float3 lms = mul(RGBTOLMS, col.rgb);
                    float3 sim_lms = sim(lms, _Mode, _Sev);
                    float3 sim_rgb = mul(LMSTORGB, sim_lms);

                    if (_Sim == 1)
                        return fixed4(saturate(sim_rgb), col.a);
                    else
                    {
                        float3 err = col.rgb - sim_rgb;
                        float3x3 shift = float3x3(
                            1.0, 0.0, 0.0,
                            0.0, 1.0, 0.0,
                            0.0, 0.0, 1.0
                        );

                        if (_Mode == 1 || _Mode == 2) //refund reds/greens
                            shift = float3x3(
                                0.0, 0.7, 0.7,
                                0.0, 1.0, 0.0,
                                0.0, 0.0, 1.0
                            );
                        else if (_Mode == 3) //refund blues/yellows
                            shift = float3x3(
                                1.0, 0.0, 0.0,
                                0.0, 1.0, 0.0,
                                0.7, 0.7, 0.0
                            );

                        float3 crc = col.rgb + mul(shift, err) * _Str;
                        return fixed4(saturate(crc), col.a);
                    }
                }
            }
            ENDCG
        }
    }
}
