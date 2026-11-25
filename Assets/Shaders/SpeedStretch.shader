Shader "DualMomentum/SpeedStretch"
{
    Properties
    {
        _BlitTexture ("Blit", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "SpeedStretch"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _SpeedStretch;
            float _SpeedSign;

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float speed = max(_SpeedStretch, 0.0);
                if (speed < 0.04)
                    return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                float2 fromCenter = uv - 0.5;
                float ax = abs(fromCenter.x) * 2.0;
                float ay = abs(fromCenter.y) * 2.0;

                float side = smoothstep(0.18, 1.0, ax);
                float vert = smoothstep(0.42, 1.0, ay);
                float mask = saturate(max(side, vert * 0.75));

                float pull = speed * 0.06 * mask;
                float2 sampleUv = uv - fromCenter * pull * 2.0;
                float smear = _SpeedSign * speed * 0.018 * side;

                half4 a = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, sampleUv);
                half4 b = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, sampleUv - float2(smear, 0.0));
                half4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, sampleUv - float2(smear * 2.2, 0.0));
                half4 color = (a + b + c) * (1.0 / 3.0);

                float kick = saturate((speed - 0.25) / 1.5);
                kick = kick * kick * (3.0 - 2.0 * kick);
                float climb = speed / (speed + 3.0);
                float satMul = 1.0 + kick * 0.7 + climb * 0.85;
                half luma = dot(color.rgb, half3(0.299, 0.587, 0.114));
                color.rgb = lerp(luma.xxx, color.rgb, satMul);
                color.rgb = (color.rgb - 0.5) * (1.0 + kick * 0.22) + 0.5;

                float scroll = _Time.y * _SpeedSign * (0.7 + speed * 1.1);
                float lane = floor(uv.y * 36.0 + uv.x * 3.0);
                float n = frac(sin(lane * 47.13) * 137.31);
                float u = frac(uv.x * (4.0 + speed * 0.2) + n - scroll * 0.08);
                float len = lerp(0.03, 0.16, saturate(speed / 4.0)) * (0.45 + n * 0.4);
                float dash = step(0.94, n) * step(u, len);
                float wind = dash * saturate((speed - 0.55) * 0.4);
                color.rgb = lerp(color.rgb, half3(1.0, 1.0, 1.0), wind * 0.5);
                color.rgb = saturate(color.rgb);
                return color;
            }
            ENDHLSL
        }
    }
}
