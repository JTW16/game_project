// 빛 번짐(밝은 곳만) + 충격 일렁임 + 색 보정(바랜 세상, 강조색만 제 색). 화면 글자·버튼은 이 뒤에 그려져 영향을 받지 않는다.
Shader "Hidden/Survivor/Post"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Bloom;
    float4 _MainTex_TexelSize;
    float _Threshold, _Intensity, _Aspect;
    float _Grade, _GradeSat, _GradeContrast, _GradeVig, _GradeLift;
    float4 _GradeTint;
    float4 _Shock[4], _ShockB[4];
    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    v2f vert (appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
    half4 Box(float2 uv, float2 px)
    {
        return (tex2D(_MainTex, uv + px * float2(-1,-1)) + tex2D(_MainTex, uv + px * float2(1,-1))
              + tex2D(_MainTex, uv + px * float2(-1,1)) + tex2D(_MainTex, uv + px * float2(1,1))) * 0.25;
    }
    half4 fragPre (v2f i) : SV_Target
    {
        half4 c = min(Box(i.uv, _MainTex_TexelSize.xy), 12);
        half b = max(c.r, max(c.g, c.b));
        return half4(c.rgb * (max(0, b - _Threshold) / max(b, 1e-4)), 1);
    }
    half4 fragDown (v2f i) : SV_Target { return (Box(i.uv, _MainTex_TexelSize.xy) + tex2D(_MainTex, i.uv)) * 0.5; }
    half4 fragUp (v2f i) : SV_Target
    {
        float2 p = _MainTex_TexelSize.xy;
        half4 s = tex2D(_MainTex, i.uv + float2(-p.x * 2, 0)) + tex2D(_MainTex, i.uv + float2(p.x * 2, 0))
                + tex2D(_MainTex, i.uv + float2(0, -p.y * 2)) + tex2D(_MainTex, i.uv + float2(0, p.y * 2));
        s += 2 * (tex2D(_MainTex, i.uv + float2(-p.x, p.y)) + tex2D(_MainTex, i.uv + p) + tex2D(_MainTex, i.uv - p) + tex2D(_MainTex, i.uv + float2(p.x, -p.y)));
        return s / 12 * 0.75;
    }
    half4 fragEnd (v2f i) : SV_Target
    {
        float2 uv = i.uv;
        for (int k = 0; k < 4; k++)
        {
            float2 d = uv - _Shock[k].xy;
            d.x *= _Aspect;
            d.y /= max(0.2, _ShockB[k].x);
            float r = length(d);
            float x = (r - _Shock[k].z) / max(0.001, _ShockB[k].y);
            float m = exp(-x * x) * _Shock[k].w;
            float2 n = d / max(r, 1e-4);
            n.x /= _Aspect;
            n.y *= _ShockB[k].x;
            uv -= n * m;
        }
        half3 c = tex2D(_MainTex, uv).rgb + tex2D(_Bloom, uv).rgb * _Intensity;
        // 색 보정: 세상은 차갑고 바래게, 빨간 경고(적)와 옥빛(퇴마사)·밝은 기술 빛만 제 색을 지킨다
        half l = dot(c, half3(0.299, 0.587, 0.114));
        half red = saturate((c.r - max(c.g, c.b)) * 4) * saturate(c.r * 1.5);
        half hot = saturate((max(c.r, max(c.g, c.b)) - 0.95) * 4);
        half jade = saturate((c.g - c.r) * 3) * saturate((c.g - 0.35) * 3);
        half keep = max(max(red, hot), jade);
        half3 g = lerp(l.xxx, c, lerp(_GradeSat, 1.0, keep));
        g *= lerp(half3(1, 1, 1), _GradeTint.rgb, 1 - keep);
        g = max(0, (g - 0.2) * _GradeContrast + 0.2);
        g += _GradeLift * half3(0.8, 0.9, 1.0) * (1 - saturate(l * 3));
        // 가장자리를 눌러 가운데로 시선을 모은다 (밤의 둘레와 별개로 늘 깔린다)
        float2 v = (i.uv - 0.5) * float2(_Aspect, 1) / max(_Aspect, 1);
        g *= 1 - _GradeVig * smoothstep(0.22, 0.72, length(v) * 1.15);
        c = lerp(c, g, _Grade);
        return half4(c, 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragPre
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragDown
            ENDCG
        }
        Pass
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragUp
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragEnd
            ENDCG
        }
    }
}
